using System.Net.Http.Json;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Persistence.Commun;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

public sealed record ResultatSynchronisation(int EnvoyesAvecSucces, int Recus, int Conflits, long NouveauCurseur, int Rejetes = 0, int Ignores = 0);

/// <summary>
/// Le cycle complet côté client (spec "Côté serveur — le cycle complet") :
/// pousse l'Outbox, tire les changements distants, les applique
/// localement via FusionChampsHelper et IRegistreEntitesSynchronisables —
/// générique pour toute table listée dans EntitesSynchronisables (feuille
/// de route de synchronisation, étape 5), plus seulement Eleve.
/// </summary>
public sealed class MoteurSynchronisation
{
    /// <summary>3 = poste issu de la réforme Finances (plus d'« Assigner des frais ») ; le serveur peut exiger ce minimum à la bascule.</summary>
    public const int VersionProtocolePoste = 3;

    public const string MessagePosteTropAncien = "Ce poste doit être mis à jour avant de synchroniser. Ses saisies sont conservées.";

    /// <summary>Nombre de rejets serveur après lequel un changement est mis en quarantaine.</summary>
    public const int MaxTentatives = 3;

    private readonly GenieSoftLocalDbContext _contexte;
    private readonly IRegistreEntitesSynchronisables _registre;

    public MoteurSynchronisation(GenieSoftLocalDbContext contexte)
    {
        _contexte = contexte;
        _registre = new RegistreEntitesSynchronisablesEf(contexte);
    }

    /// <param name="utilisateurConnecte">Titulaire du jeton de <paramref name="client"/> : une acceptation des conditions d'une autre personne
    /// reste en file jusqu'à ce que celle-ci synchronise (le serveur la refuserait). Null : aucun filtre.</param>
    public async Task<ResultatSynchronisation> SynchroniserAsync(
        Guid appareilId, HttpClient client, long curseurActuel, CancellationToken ct, Guid? utilisateurConnecte = null)
    {
        // Bookkeeping pour le dashboard de contrôle séparé (RAPPORT.md §84/85) : enregistrement de
        // l'appareil (idempotent côté serveur, voir CreerAppareilHandler) et ouverture d'un journal
        // de synchro — toujours best-effort. Un échec ici (403 si le compte connecté n'est pas
        // Administrateur, serveur de bookkeeping indisponible...) ne doit JAMAIS empêcher le push/pull
        // réel, qui reste l'unique responsabilité critique de cette méthode.
        await EnregistrerAppareilAsync(appareilId, client, ct);
        var journalId = await CommencerJournalAsync(appareilId, client, ct);

        try
        {
            var envoyesAvecSucces = 0;
            var conflits = 0;
            var rejetes = 0;
            HttpRequestException? erreurEnvoi = null;

            // Un échec d'envoi ne doit pas empêcher la réception : on reçoit quand même, puis on relance l'erreur d'envoi.
            try
            {
                (envoyesAvecSucces, conflits, rejetes) = await PousserAsync(appareilId, client, utilisateurConnecte, ct);
            }
            catch (HttpRequestException ex)
            {
                erreurEnvoi = ex;
            }

            var totalRecus = 0;
            var totalIgnores = 0;
            var curseur = curseurActuel;
            var continuer = true;

            while (continuer)
            {
                var reponsePull = await client.GetFromJsonAsync<TirerChangementsReponseDto>($"api/sync/pull?curseur={curseur}", ct)
                    ?? throw new InvalidOperationException("Réponse de /api/sync/pull vide.");

                var ignores = await AppliquerReceptionAsync(reponsePull.Changements, ct);
                await RecalculerEcheanciersTiresAsync(reponsePull.Changements, ct);
                totalRecus += reponsePull.Changements.Count;
                totalIgnores += ignores;

                // Si tout un lot non vide a échoué, le curseur n'avance pas pour cette page :
                // le lot sera retenté au prochain cycle programmé. La boucle doit s'arrêter
                // immédiatement ici plutôt que retenter la même page indéfiniment dans le
                // même cycle (reponsePull.PlusDeChangements resterait vrai sinon).
                var toutIgnore = reponsePull.Changements.Count > 0 && ignores == reponsePull.Changements.Count;
                if (toutIgnore)
                {
                    continuer = false;
                }
                else
                {
                    var curseurPrecedent = curseur;
                    curseur = reponsePull.NouveauCurseur;
                    continuer = reponsePull.PlusDeChangements && curseur > curseurPrecedent;
                }
            }

            if (erreurEnvoi is not null)
            {
                ExceptionDispatchInfo.Capture(erreurEnvoi).Throw();
            }

            if (journalId is { } idJournalReussi)
            {
                await TerminerJournalAsync(idJournalReussi, client, envoyesAvecSucces, totalRecus, ct);
            }

            await PurgerEnvoyesAnciensAsync(_contexte, DateTime.UtcNow, ct);

            return new ResultatSynchronisation(
                envoyesAvecSucces, totalRecus, conflits, curseur, rejetes, totalIgnores);
        }
        catch (Exception) when (journalId is { } idJournalEchoue)
        {
            await EchouerJournalAsync(idJournalEchoue, client, ct);
            throw;
        }
    }

    /// <summary>Travail 13b : un changement envoyé ET accepté par le serveur ne sert plus à rien sur le poste ; au-delà de 30 jours
    /// on le supprime, sinon la base locale grossit sans fin. Jamais un changement en attente ni en quarantaine.</summary>
    public const int JoursConservationEnvoyes = 30;

    public static Task<int> PurgerEnvoyesAnciensAsync(GenieSoftLocalDbContext contexte, DateTime maintenantUtc, CancellationToken ct)
    {
        var limite = maintenantUtc.AddDays(-JoursConservationEnvoyes);
        return contexte.ChangementsSortants
            .Where(c => c.EstEnvoye && !c.EnQuarantaine && c.DateEnregistrement < limite)
            .ExecuteDeleteAsync(ct);
    }

    private sealed record RequeteCreerAppareil(Guid AppareilId, string NomAppareil, string TypeAppareil, string EmpreinteMaterielle);
    private sealed record RequeteCommencerSynchronisation(Guid AppareilId);
    private sealed record RequeteTerminerSynchronisation(int EnregistrementsPousses, int EnregistrementsTires);

    /// <summary>Jamais levée : ces 4 méthodes de bookkeeping avalent systématiquement toute
    /// exception (y compris une annulation) pour ne jamais remplacer/masquer l'erreur réelle du
    /// push/pull, ni empêcher la réponse à une annulation demandée sur la méthode appelante.</summary>
    private static async Task EnregistrerAppareilAsync(Guid appareilId, HttpClient client, CancellationToken ct)
    {
        try
        {
            var reponse = await client.PostAsJsonAsync(
                "api/appareils",
                new RequeteCreerAppareil(appareilId, Environment.MachineName, "Desktop", GestionnaireEmpreinteMaterielle.Calculer()),
                ct);
            reponse.EnsureSuccessStatusCode();
        }
        catch (Exception)
        {
        }
    }

    private static async Task<Guid?> CommencerJournalAsync(Guid appareilId, HttpClient client, CancellationToken ct)
    {
        try
        {
            var reponse = await client.PostAsJsonAsync(
                "api/journaux-synchronisation/commencer", new RequeteCommencerSynchronisation(appareilId), ct);
            reponse.EnsureSuccessStatusCode();
            return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static async Task TerminerJournalAsync(Guid journalId, HttpClient client, int enregistrementsPousses, int enregistrementsTires, CancellationToken ct)
    {
        try
        {
            var reponse = await client.PostAsJsonAsync(
                $"api/journaux-synchronisation/{journalId}/terminer",
                new RequeteTerminerSynchronisation(enregistrementsPousses, enregistrementsTires), ct);
            reponse.EnsureSuccessStatusCode();
        }
        catch (Exception)
        {
        }
    }

    private static async Task EchouerJournalAsync(Guid journalId, HttpClient client, CancellationToken ct)
    {
        try
        {
            var reponse = await client.PostAsync($"api/journaux-synchronisation/{journalId}/echouer", content: null, ct);
            reponse.EnsureSuccessStatusCode();
        }
        catch (Exception)
        {
        }
    }

    private async Task<(int EnvoyesAvecSucces, int Conflits, int Rejetes)> PousserAsync(
        Guid appareilId, HttpClient client, Guid? utilisateurConnecte, CancellationToken ct)
    {
        // Avant le 2026-10-27, un rejet temporaire (serveur pas encore redéployé, jeton d'une autre personne) comptait comme une erreur
        // de la donnée : ces lignes sont parties en quarantaine pour de bon. Elles repartent ; les nouvelles n'y vont plus.
        var bloqueesATort = await _contexte.ChangementsSortants
            .Where(c => c.EnQuarantaine && !c.EstEnvoye && c.DerniereErreur != null)
            .ToListAsync(ct);
        var aRemettre = bloqueesATort.Where(c => MotifsRejetSynchronisation.EstTemporaire(c.DerniereErreur)).ToList();
        foreach (var ligne in aRemettre) ligne.RemettreEnFile();
        if (aRemettre.Count > 0) await _contexte.SaveChangesAsync(ct);

        // Tri en deux passes : d'abord chronologique (date d'enregistrement), puis par
        // ordre de dépendance entre tables (EntitesSynchronisables.ObtenirOrdre) — un tri
        // stable préserve l'ordre chronologique au sein d'une même table. Nécessaire car
        // plusieurs entités créées dans le même SaveChanges (ex. Paiement + Recu qu'il
        // référence via RecuId) peuvent partager le même DateEnregistrement, et l'ordre
        // seul ne garantit pas que Recu soit poussé avant Paiement.
        var enAttente = SansSaisiesRetenues((await _contexte.ChangementsSortants
            .Where(c => !c.EstEnvoye && !c.EnQuarantaine)
            .OrderBy(c => c.DateEnregistrement)
            .ToListAsync(ct))
            .OrderBy(c => EntitesSynchronisables.ObtenirOrdre(c.NomTable))
            .Where(c => utilisateurConnecte is null || !EstAcceptationDUnAutre(c, utilisateurConnecte.Value))
            .ToList(), utilisateurConnecte);
        var envoyesAvecSucces = 0;
        var conflits = 0;
        var rejetes = 0;

        if (enAttente.Count == 0)
        {
            return (0, 0, 0);
        }

        // AUDIT Y9 : le serveur plafonne la taille d'un envoi ; une longue période hors ligne part en plusieurs lots, dans l'ordre.
        // Travail 10e : aussi plafonné en taille (photos, visuels), sous la limite de corps du serveur (SyncController, 16 Mo).
        foreach (var lot in DecouperEnLots(enAttente, TailleLotPush, TailleMaxLotOctets, c => c.ChampsJson.Length + c.HorodatagesChampsJson.Length))
        {
            var changementsDto = lot.Select(c => new ChangementEntrantDto(
                c.Id, c.NomTable, c.EnregistrementId, c.TypeOperation,
                JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(c.ChampsJson)!,
                JsonSerializer.Deserialize<Dictionary<string, DateTime>>(c.HorodatagesChampsJson)!)).ToList();

            var reponsePush = await client.PostAsJsonAsync("api/sync/push", new PousserChangementsRequeteDto(appareilId, changementsDto, VersionProtocole: VersionProtocolePoste), ct);
            // Finances 6d : un poste trop ancien est refusé ; ses saisies restent dans la file d'envoi.
            if (reponsePush.StatusCode == System.Net.HttpStatusCode.UpgradeRequired) throw new InvalidOperationException(MessagePosteTropAncien);
            reponsePush.EnsureSuccessStatusCode();
            var resultatPush = await reponsePush.Content.ReadFromJsonAsync<PousserChangementsReponseDto>(cancellationToken: ct)
                ?? throw new InvalidOperationException("Réponse de /api/sync/push vide.");

            // Chaque ligne est traitée une seule fois ; si le serveur renvoie deux résultats pour un même id, "Rejete" fait foi.
            foreach (var groupe in resultatPush.Resultats.GroupBy(r => r.IdChangementClient))
            {
                var ligne = lot.FirstOrDefault(c => c.Id == groupe.Key);
                if (ligne is null) continue;   // id inattendu : ignoré, jamais une exception

                var rejet = groupe.FirstOrDefault(r => r.Statut == "Rejete");
                var resultat = rejet ?? groupe.First();

                if (rejet is not null && MotifsRejetSynchronisation.EstTemporaire(rejet.Motif))
                {
                    ligne.EnregistrerRefusTemporaire(rejet.Motif!);
                    rejetes++;
                    continue;
                }

                if (rejet is not null)
                {
                    // Travail 12e : une saisie dans une année clôturée ne passera jamais ; inutile de la retenter, elle part
                    // tout de suite en quarantaine (écran des anomalies), avec le message clair du serveur.
                    var definitif = resultat.Motif == GenieSoft.Domain.Entities.AnneeScolaire.MessageAnneeCloturee;
                    ligne.EnregistrerRejet(resultat.Motif ?? "Rejeté par le serveur.", definitif ? 1 : MaxTentatives);
                    rejetes++;
                    continue;
                }

                ligne.MarquerEnvoye();
                if (resultat.Statut == "Conflit") conflits++; else envoyesAvecSucces++;
            }

            await _contexte.SaveChangesAsync(ct);   // un lot suivant en échec ne fait pas renvoyer celui-ci
        }

        return (envoyesAvecSucces, conflits, rejetes);
    }

    /// <summary>AUDIT Y11 : une saisie ne part qu'avec le jeton de son auteur ; elle attend sa reconnexion. Une saisie de la personne
    /// connectée attend avec elle si elle touche une fiche que le serveur ne connaît pas encore : envoyée, elle serait rejetée jusqu'à la
    /// quarantaine. <paramref name="lignes"/> suit l'ordre de dépendance des tables : une fiche retenue est vue avant celles qui la citent.</summary>
    private static List<ChangementSortant> SansSaisiesRetenues(List<ChangementSortant> lignes, Guid? utilisateurConnecte)
    {
        if (utilisateurConnecte is not { } connecte) return lignes;

        bool DUnAutre(ChangementSortant c) => c.AuteurId is { } auteur && auteur != connecte;

        if (!lignes.Any(DUnAutre)) return lignes;

        var creationsRetenues = lignes.Where(c => DUnAutre(c) && c.TypeOperation == "Creation").Select(c => c.EnregistrementId).ToHashSet();
        var aEnvoyer = new List<ChangementSortant>();
        foreach (var ligne in lignes.Where(c => !DUnAutre(c)))
        {
            if (creationsRetenues.Contains(ligne.EnregistrementId) || CiteUneFicheRetenue(ligne, creationsRetenues))
            {
                if (ligne.TypeOperation == "Creation") creationsRetenues.Add(ligne.EnregistrementId);
                continue;
            }

            aEnvoyer.Add(ligne);
        }

        return aEnvoyer;
    }

    private static bool CiteUneFicheRetenue(ChangementSortant ligne, HashSet<Guid> creationsRetenues)
    {
        if (creationsRetenues.Count == 0) return false;
        try
        {
            using var champs = JsonDocument.Parse(ligne.ChampsJson);
            return champs.RootElement.ValueKind == JsonValueKind.Object && champs.RootElement.EnumerateObject().Any(champ =>
                champ.Value.ValueKind == JsonValueKind.String && champ.Value.TryGetGuid(out var id) && creationsRetenues.Contains(id));
        }
        catch (JsonException)
        {
            return false;   // illisible : envoyée telle quelle, le serveur tranchera
        }
    }

    /// <summary>Changements par envoi : sous le plafond du serveur (SyncController.MaxChangementsParEnvoi).</summary>
    private const int TailleLotPush = 500;

    /// <summary>Taille visée d'un envoi (caractères JSON ≈ octets) : 4 Mo, le quart de la limite serveur (16 Mo) par prudence.</summary>
    public const int TailleMaxLotOctets = 4 * 1024 * 1024;

    /// <summary>Lots dans l'ordre, d'au plus <paramref name="maxNombre"/> éléments et <paramref name="maxTaille"/> ; un élément seul plus gros
    /// que la limite part dans son propre lot (jamais bloqué ici : le serveur juge).</summary>
    public static IEnumerable<T[]> DecouperEnLots<T>(IReadOnlyList<T> elements, int maxNombre, long maxTaille, Func<T, long> taille)
    {
        var lot = new List<T>();
        long total = 0;
        foreach (var e in elements)
        {
            var t = taille(e);
            if (lot.Count > 0 && (lot.Count >= maxNombre || total + t > maxTaille))
            {
                yield return lot.ToArray();
                lot.Clear();
                total = 0;
            }
            lot.Add(e);
            total += t;
        }
        if (lot.Count > 0) yield return lot.ToArray();
    }

    private const string TableAcceptationConditions = "acceptationconditions";

    private static bool EstAcceptationDUnAutre(ChangementSortant ligne, Guid utilisateurConnecte)
    {
        if (ligne.NomTable != TableAcceptationConditions) return false;
        try
        {
            using var champs = JsonDocument.Parse(ligne.ChampsJson);
            return !(champs.RootElement.TryGetProperty(nameof(AcceptationConditions.UtilisateurId), out var auteur)
                     && auteur.ValueKind == JsonValueKind.String
                     && auteur.TryGetGuid(out var id)
                     && id == utilisateurConnecte);
        }
        catch (JsonException)
        {
            return false;   // illisible : envoyée telle quelle, le serveur tranchera
        }
    }

    /// <summary>Applique les changements reçus en un lot ; si le lot échoue, reprend élément par élément et ignore les éléments fautifs.</summary>
    private async Task<int> AppliquerReceptionAsync(IReadOnlyList<ChangementEntrantDto> changements, CancellationToken ct)
    {
        // RAPPORT.md §83 (durcissement après revue) : finally englobant, pour qu'une
        // OperationCanceledException levée pendant AppliquerChangementRecuAsync — avant
        // le premier SauvegarderReceptionAsync, donc avant tout Clear() interne — ne
        // laisse jamais l'ensemble peuplé au-delà de cet appel, même si aucun catch
        // interne ne l'intercepte (elle traverse volontairement les deux `when (ex is
        // not OperationCanceledException)` ci-dessous).
        try
        {
            try
            {
                foreach (var changement in changements)
                {
                    await AppliquerChangementRecuAsync(changement, ct);
                }

                await SauvegarderReceptionAsync(ct);
                _contexte.ChangeTracker.Clear();
                return 0;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _contexte.ChangeTracker.Clear();
                // Le lot a échoué avant SauvegarderReceptionAsync (donc avant son Clear()) :
                // vider ici pour ne pas garder la référence d'entités détachées, jamais
                // réutilisées (une relecture après ChangeTracker.Clear() renvoie une nouvelle
                // instance EF, jamais celle déjà dans l'ensemble).
                _contexte.EntitesSynchroniseesEnCours.Clear();
            }

            var ignores = 0;
            foreach (var changement in changements)
            {
                try
                {
                    await AppliquerChangementRecuAsync(changement, ct);
                    await SauvegarderReceptionAsync(ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _contexte.ChangeTracker.Clear();
                    _contexte.EntitesSynchroniseesEnCours.Clear();
                    ignores++;
                }
            }

            return ignores;
        }
        finally
        {
            _contexte.EntitesSynchroniseesEnCours.Clear();
        }
    }

    private async Task SauvegarderReceptionAsync(CancellationToken ct)
    {
        _contexte.ApplicationDistanteEnCours = true;
        try
        {
            await _contexte.SaveChangesAsync(ct);
        }
        finally
        {
            _contexte.ApplicationDistanteEnCours = false;
            // RAPPORT.md §83 : vide l'ensemble précis d'entités que FusionChampsHelper vient
            // de traiter (voir AppliquerChangementRecuAsync) une fois leur sauvegarde terminée.
            _contexte.EntitesSynchroniseesEnCours.Clear();
        }
    }

    /// <summary>Finances, Travail 1a : le payé d'un échéancier se déduit des paiements du poste, y compris ceux pas encore envoyés. La
    /// valeur du serveur ne les compte pas encore : l'adopter afficherait un solde trop haut et inviterait à encaisser deux fois.</summary>
    private async Task RecalculerEcheanciersTiresAsync(IReadOnlyList<ChangementEntrantDto> changements, CancellationToken ct)
    {
        var echeancierIds = changements.Where(c => c.NomTable == "echeancier").Select(c => c.EnregistrementId).ToHashSet();
        var autres = changements.Where(c => c.NomTable is "paiement" or "recu").Select(c => c.EnregistrementId).ToList();
        if (autres.Count > 0)
            echeancierIds.UnionWith(await _contexte.Paiements
                .Where(p => autres.Contains(p.Id) || (p.RecuId != null && autres.Contains(p.RecuId.Value)))
                .Select(p => p.EcheancierId).ToListAsync(ct));
        if (echeancierIds.Count == 0) return;

        var paiements = new LocalPaiementRepository(_contexte);
        var maintenant = DateTime.UtcNow;
        try
        {
            foreach (var echeancier in await _contexte.Echeanciers.Where(e => echeancierIds.Contains(e.Id)).ToListAsync(ct))
            {
                // Valeur dérivée : ni horodatée ni envoyée, le serveur fait son propre calcul.
                if (echeancier.RecalculerPaiements(
                        await paiements.SommeValideParEcheancierAsync(echeancier.Id, echeancier.EtablissementId, ct), maintenant))
                    _contexte.EntitesSynchroniseesEnCours.Add(echeancier);
            }
            await SauvegarderReceptionAsync(ct);
        }
        finally
        {
            _contexte.ChangeTracker.Clear();
        }
    }

    private async Task AppliquerChangementRecuAsync(ChangementEntrantDto changement, CancellationToken ct)
    {
        var typeEntite = EntitesSynchronisables.ObtenirType(changement.NomTable);
        if (typeEntite is null)
        {
            return;
        }

        var entiteLocale = await _registre.ObtenirParIdAsync(changement.NomTable, changement.EnregistrementId, ct);
        if (entiteLocale is null && changement.TypeOperation == "Creation")
        {
            var nouvelleEntite = FusionChampsHelper.CreerEtAppliquer(
                typeEntite, changement.EnregistrementId, changement.Champs, changement.HorodatagesChamps);
            _registre.Ajouter(nouvelleEntite);
            _contexte.EntitesSynchroniseesEnCours.Add(nouvelleEntite);
        }
        else if (entiteLocale is not null)
        {
            FusionChampsHelper.AppliquerChangement(entiteLocale, changement.Champs, changement.HorodatagesChamps);
            _contexte.EntitesSynchroniseesEnCours.Add(entiteLocale);
        }
    }
}
