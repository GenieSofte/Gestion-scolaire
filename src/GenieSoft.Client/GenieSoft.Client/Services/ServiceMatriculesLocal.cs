using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>État de la numérotation, pour Paramètres et pour l'écran « Nouvel élève ». <paramref name="ProchainMatricule"/> : celui que
/// recevra le prochain élève sur ce poste, ou null si le poste n'a pas de numéro en réserve.</summary>
public sealed record EtatNumerotationMatricule(
    bool Automatique, FormatMatricule Format, bool Verrouille, int? AnneeDebut, string? ProchainMatricule, int NumerosEnReserve, int ElevesSansMatricule = 0);

/// <summary>Numérotation des matricules (RAPPORT.md §139), lue et réglée sur le poste.</summary>
public interface IServiceMatricules
{
    Task<EtatNumerotationMatricule> ObtenirEtatAsync(CancellationToken ct);

    /// <summary>Change le mode ou le modèle. Réservé à l'administrateur ; le retour à la saisie manuelle est refusé une fois des numéros attribués.</summary>
    Task DefinirNumerotationAsync(bool automatique, FormatMatricule format, CancellationToken ct);

    /// <summary>Numérotation automatique : donne un matricule aux élèves qui n'en ont pas (saisis sans, en manuel). Rend leur nombre.</summary>
    Task<int> AttribuerManquantsAsync(CancellationToken ct);
}

/// <summary>
/// Le poste consomme hors ligne des numéros que le serveur lui a réservés (<see cref="PlageMatricule"/>) : deux postes ne produisent jamais
/// le même matricule. Les plages restantes sont gardées dans <see cref="ParametreLocal"/>, propre au poste et jamais synchronisé. Un numéro
/// déjà porté par un élève de ce poste (saisi à la main avant le passage à l'automatique) est sauté. Des numéros peuvent rester inutilisés :
/// les trous dans la suite sont normaux.
/// </summary>
public sealed class ServiceMatriculesLocal : IServiceMatricules
{
    public const string ClePlages = "plages_matricule";

    /// <summary>Demande de plage envoyée mais sans réponse reçue : renvoyée telle quelle, le serveur rend alors la même plage (RAPPORT.md §141).</summary>
    public const string CleDemandeEnCours = "demande_plage_matricule";

    public const string MessageReserveVide =
        "Ce poste n'a plus de matricules disponibles. Connectez-le au réseau une minute pour en recevoir, puis réessayez.";

    /// <summary>Une plage reçue du serveur : <see cref="Prochain"/> est le prochain numéro à utiliser.</summary>
    public sealed record PlageLocale(string Cle, long Prochain, long Fin)
    {
        public long Restants => Math.Max(0, Fin - Prochain + 1);
    }

    public async Task<EtatNumerotationMatricule> ObtenirEtatAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = await EtablissementAsync(contexte, ct);
        var annee = await AnneeDebutCouranteAsync(contexte, ct);
        string? prochain = null;
        var reserve = 0;
        if (etablissement.GenerationMatriculeAutomatique && annee is { } a)
        {
            var cle = ReglesMatricule.Cle(etablissement.FormatMatricule, a);
            var plages = (await LirePlagesAsync(contexte, ct)).Where(p => p.Cle == cle && p.Restants > 0).ToList();
            reserve = (int)plages.Sum(p => p.Restants);
            if (plages.Count > 0)
                prochain = ReglesMatricule.Formater(etablissement.FormatMatricule, a, plages[0].Prochain);
        }

        var sansMatricule = await SansMatricule(contexte, etablissement.Id).CountAsync(ct);
        return new EtatNumerotationMatricule(etablissement.GenerationMatriculeAutomatique, etablissement.FormatMatricule,
            etablissement.MatriculeAutomatiqueVerrouille, annee, prochain, reserve, sansMatricule);
    }

    private static IQueryable<Eleve> SansMatricule(GenieSoftLocalDbContext contexte, Guid etablissementId) =>
        contexte.Eleves.Where(e => e.EtablissementId == etablissementId && !e.EstSupprime && e.NumeroMatricule == null);

    public async Task<int> AttribuerManquantsAsync(CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EtablissementModifier,
            "Seul un administrateur peut attribuer les matricules manquants. Demandez-lui de le faire.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = await EtablissementAsync(contexte, ct);
        if (!etablissement.GenerationMatriculeAutomatique)
            throw new DomainException("La saisie des matricules est manuelle : complétez le matricule depuis la fiche de chaque élève.");

        var eleves = await SansMatricule(contexte, etablissement.Id).OrderBy(e => e.Nom).ThenBy(e => e.Prenom).ToListAsync(ct);
        if (eleves.Count == 0) return 0;

        // Une seule transaction : les numéros réservés et les élèves sont enregistrés ensemble, jamais l'un sans l'autre.
        var numeros = await ReserverPlusieursAsync(contexte, etablissement, eleves.Count, ct);
        var maintenant = DateTime.UtcNow;
        for (var i = 0; i < eleves.Count; i++)
        {
            eleves[i].ChangerMatricule(numeros[i], maintenant);
            JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(Eleve), eleves[i].Id,
                new Dictionary<string, object?> { ["Eleve"] = $"{eleves[i].Prenom} {eleves[i].Nom}", ["Matricule"] = numeros[i], ["Champs"] = "Matricule" },
                new Dictionary<string, object?> { ["Matricule"] = "Sans matricule" }, ModulesAudit.Eleve);
        }

        await contexte.SaveChangesAsync(ct);
        return eleves.Count;
    }

    public async Task DefinirNumerotationAsync(bool automatique, FormatMatricule format, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EtablissementModifier,
            "Seul un administrateur peut changer la numérotation des matricules. Demandez-lui de le faire.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = await contexte.Etablissements.FirstOrDefaultAsync(e => e.Id == ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Établissement introuvable en local — synchronisez d'abord.");

        var avant = Valeurs(etablissement.GenerationMatriculeAutomatique, etablissement.FormatMatricule);
        etablissement.DefinirNumerotationMatricule(automatique, format, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(Etablissement), etablissement.Id,
            Valeurs(etablissement.GenerationMatriculeAutomatique, etablissement.FormatMatricule), avant, ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
    }

    private static Dictionary<string, object?> Valeurs(bool automatique, FormatMatricule format) => new()
    {
        ["NumerotationMatricule"] = automatique ? "Automatique" : "Manuelle",
        ["ModeleMatricule"] = ReglesMatricule.Formater(format, DateTime.Today.Year, format.NumeroDepart),
    };

    /// <summary>
    /// Réserve le prochain matricule dans <paramref name="contexte"/>, sans l'enregistrer : l'appelant enregistre l'élève et la réserve
    /// dans la même transaction, donc un numéro n'est jamais consommé sans élève, ni attribué deux fois.
    /// </summary>
    public static async Task<string> ReserverAsync(GenieSoftLocalDbContext contexte, Etablissement etablissement, CancellationToken ct) =>
        (await ReserverPlusieursAsync(contexte, etablissement, 1, ct))[0];

    /// <summary>Réserve <paramref name="nombre"/> matricules d'un coup (import d'une classe, Travail 19c). Les plages ne sont relues
    /// qu'une fois : réserver en boucle dans un même contexte non enregistré donnerait le même numéro à chaque fois.</summary>
    public static async Task<IReadOnlyList<string>> ReserverPlusieursAsync(GenieSoftLocalDbContext contexte, Etablissement etablissement, int nombre, CancellationToken ct)
    {
        var annee = await AnneeDebutCouranteAsync(contexte, ct)
            ?? throw new DomainException("Aucune année scolaire en cours : créez-la dans Paramètres › Académique avant d'inscrire un élève.");
        var format = etablissement.FormatMatricule;
        var cle = ReglesMatricule.Cle(format, annee);
        var plages = (await LirePlagesAsync(contexte, ct)).Where(p => p.Cle == cle && p.Restants > 0).ToList();

        var existants = new HashSet<string>(
            await contexte.Eleves.AsNoTracking().Where(e => e.EtablissementId == etablissement.Id && e.NumeroMatricule != null).Select(e => e.NumeroMatricule!.ToUpper()).ToListAsync(ct),
            StringComparer.OrdinalIgnoreCase);

        var reserves = new List<string>(nombre);
        for (var i = 0; i < plages.Count && reserves.Count < nombre; i++)
        {
            var plage = plages[i];
            while (plage.Restants > 0 && reserves.Count < nombre)
            {
                var matricule = ReglesMatricule.Formater(format, annee, plage.Prochain);
                plage = plage with { Prochain = plage.Prochain + 1 };
                if (existants.Add(matricule)) reserves.Add(matricule);
            }

            plages[i] = plage;
        }

        if (reserves.Count < nombre) throw new DomainException(MessageReserveVide);
        await EcrirePlagesAsync(contexte, plages, ct);
        return reserves;
    }

    /// <summary>
    /// Appelé après chaque synchronisation réussie : si la numérotation est automatique et qu'il reste moins de
    /// <see cref="ReglesMatricule.SeuilReapprovisionnement"/> numéros, le poste demande une nouvelle plage au serveur. Sans effet sinon.
    /// </summary>
    public static async Task ReapprovisionnerAsync(GenieSoftLocalDbContext contexte, HttpClient client, Guid appareilId, CancellationToken ct)
    {
        var etablissement = await contexte.Etablissements.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == ConfigurationClient.Actuelle.EtablissementId, ct);
        if (etablissement is null || !etablissement.GenerationMatriculeAutomatique) return;
        if (await AnneeDebutCouranteAsync(contexte, ct) is not { } annee) return;

        var cle = ReglesMatricule.Cle(etablissement.FormatMatricule, annee);
        var plages = (await LirePlagesAsync(contexte, ct)).Where(p => p.Cle == cle && p.Restants > 0).ToList();
        if (plages.Sum(p => p.Restants) >= ReglesMatricule.SeuilReapprovisionnement) return;

        // L'identifiant est écrit AVANT l'envoi : si la réponse se perd, le prochain cycle renvoie la même demande.
        var demandeId = await DemandeEnCoursAsync(contexte, cle, ct);
        using var reponse = await client.PostAsJsonAsync("api/matricules/plages", new { AppareilId = appareilId, Cle = cle, DemandeId = demandeId }, ct);
        reponse.EnsureSuccessStatusCode();
        var plage = await reponse.Content.ReadFromJsonAsync<PlageRecue>(ct)
            ?? throw new InvalidOperationException("Réponse vide du serveur pour la plage de matricules.");
        if (plage.Cle != cle || plage.Debut < 1 || plage.Fin < plage.Debut) return;

        // Même transaction : la plage reçue et l'oubli de la demande, pour ne jamais ajouter deux fois la même plage.
        if (plages.All(p => p.Fin != plage.Fin))
            plages.Add(new PlageLocale(plage.Cle, plage.Debut, plage.Fin));
        await EcrirePlagesAsync(contexte, plages, ct);
        if (await contexte.ParametresLocaux.SingleOrDefaultAsync(p => p.Cle == CleDemandeEnCours, ct) is { } demande)
            contexte.ParametresLocaux.Remove(demande);
        await contexte.SaveChangesAsync(ct);
    }

    private sealed record DemandeLocale(string Cle, Guid Id);

    /// <summary>La demande en attente pour ce compteur, ou une nouvelle, enregistrée avant l'envoi.</summary>
    private static async Task<Guid> DemandeEnCoursAsync(GenieSoftLocalDbContext contexte, string cle, CancellationToken ct)
    {
        var parametre = await contexte.ParametresLocaux.SingleOrDefaultAsync(p => p.Cle == CleDemandeEnCours, ct);
        DemandeLocale? existante = null;
        try
        {
            existante = parametre is null ? null : JsonSerializer.Deserialize<DemandeLocale>(parametre.Valeur);
        }
        catch (JsonException)
        {
        }

        if (existante is not null && existante.Cle == cle && existante.Id != Guid.Empty)
            return existante.Id;

        var nouvelle = new DemandeLocale(cle, Guid.NewGuid());
        var valeur = JsonSerializer.Serialize(nouvelle);
        if (parametre is null) contexte.ParametresLocaux.Add(new ParametreLocal(CleDemandeEnCours, valeur));
        else parametre.ChangerValeur(valeur);
        await contexte.SaveChangesAsync(ct);
        return nouvelle.Id;
    }

    private sealed record PlageRecue(string Cle, long Debut, long Fin);

    /// <summary>Année où commence l'année scolaire en cours (2026 pour 2026-2027) : celle qui contient aujourd'hui, sinon la dernière commencée.</summary>
    public static async Task<int?> AnneeDebutCouranteAsync(GenieSoftLocalDbContext contexte, CancellationToken ct)
    {
        var aujourdhui = DateTime.Today;
        var annees = await contexte.AnneesScolaires.AsNoTracking()
            .Where(a => a.EtablissementId == ConfigurationClient.Actuelle.EtablissementId && !a.EstSupprime)
            .Select(a => new { a.DateDebut, a.DateFin })
            .ToListAsync(ct);
        var courante = annees.FirstOrDefault(a => a.DateDebut.Date <= aujourdhui && aujourdhui <= a.DateFin.Date)
            ?? annees.Where(a => a.DateDebut.Date <= aujourdhui).OrderByDescending(a => a.DateDebut).FirstOrDefault();
        return courante?.DateDebut.Year;
    }

    public static async Task<List<PlageLocale>> LirePlagesAsync(GenieSoftLocalDbContext contexte, CancellationToken ct)
    {
        var parametre = await contexte.ParametresLocaux.AsNoTracking().SingleOrDefaultAsync(p => p.Cle == ClePlages, ct);
        if (parametre is null) return [];
        try
        {
            return JsonSerializer.Deserialize<List<PlageLocale>>(parametre.Valeur) ?? [];
        }
        catch (JsonException)
        {
            // Valeur illisible : on repart sans réserve, le poste en redemandera une. Jamais de numéro inventé.
            return [];
        }
    }

    /// <summary>Remplace la réserve, sans enregistrer. Les plages épuisées sont retirées.</summary>
    private static async Task EcrirePlagesAsync(GenieSoftLocalDbContext contexte, IEnumerable<PlageLocale> plages, CancellationToken ct)
    {
        var valeur = JsonSerializer.Serialize(plages.Where(p => p.Restants > 0).ToList());
        var parametre = await contexte.ParametresLocaux.SingleOrDefaultAsync(p => p.Cle == ClePlages, ct);
        if (parametre is null) contexte.ParametresLocaux.Add(new ParametreLocal(ClePlages, valeur));
        else parametre.ChangerValeur(valeur);
    }

    private static async Task<Etablissement> EtablissementAsync(GenieSoftLocalDbContext contexte, CancellationToken ct) =>
        await contexte.Etablissements.AsNoTracking().FirstOrDefaultAsync(e => e.Id == ConfigurationClient.Actuelle.EtablissementId, ct)
        ?? throw new DomainException("Établissement introuvable en local — synchronisez d'abord.");
}
