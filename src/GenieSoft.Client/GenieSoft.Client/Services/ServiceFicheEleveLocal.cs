using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'<see cref="IServiceFicheEleve"/> (RAPPORT.md §106). Chaque méthode ouvre son propre contexte, filtre par établissement ET par élève dans la base
/// (jamais « toute la table puis filtrer ») et n'écrit rien. Les entités supprimées logiquement sont ignorées.</summary>
public sealed class ServiceFicheEleveLocal : IServiceFicheEleve
{
    private const int NombreMaxTuteursLiables = 30;

    private static Guid Etablissement => ConfigurationClient.Actuelle.EtablissementId;

    public async Task<EleveApiDto?> ObtenirEleveAsync(Guid eleveId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        await PerimetreSession.ExigerEleveAsync(contexte, eleveId, ct);
        var e = await contexte.Eleves.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == eleveId && x.EtablissementId == Etablissement && !x.EstSupprime, ct);

        return e is null
            ? null
            : new EleveApiDto(e.Id, e.NumeroMatricule, e.Prenom, e.Nom, e.StatutEleveId, e.Actif, e.Sexe, e.DateNaissance,
                e.LieuNaissance, e.EtablissementPrecedent, e.PhotoNomFichier, e.Adresse);
    }

    public async Task<ScolariteEleve> ObtenirScolariteAsync(Guid eleveId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;
        var aujourdHui = DateTime.UtcNow.Date;

        var inscriptions = await contexte.Inscriptions.AsNoTracking()
            .Where(i => i.EleveId == eleveId && i.EtablissementId == etablissementId && !i.EstSupprime).ToListAsync(ct);
        var anneeIds = inscriptions.Select(i => i.AnneeScolaireId).Distinct().ToList();
        var classeIds = inscriptions.Select(i => i.ClasseId).Distinct().ToList();
        var annees = await contexte.AnneesScolaires.AsNoTracking().Where(a => anneeIds.Contains(a.Id)).ToDictionaryAsync(a => a.Id, ct);
        var classes = await contexte.Classes.AsNoTracking().Where(c => classeIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, ct);

        var parcours = new List<LigneParcours>();
        foreach (var inscription in inscriptions)
        {
            annees.TryGetValue(inscription.AnneeScolaireId, out var annee);
            classes.TryGetValue(inscription.ClasseId, out var classe);
            var enCours = annee is not null && annee.DateDebut.Date <= aujourdHui && aujourdHui <= annee.DateFin.Date;
            parcours.Add(new LigneParcours(
                annee?.Libelle ?? "—", classe?.Nom ?? "—", null, inscription.TypeInscription, enCours, null, null, null,
                annee?.DateDebut ?? inscription.DateCreation));
        }

        var anterieurs = await contexte.HistoriquesScolaires.AsNoTracking()
            .Where(h => h.EleveId == eleveId && h.EtablissementId == etablissementId && !h.EstSupprime).ToListAsync(ct);
        foreach (var h in anterieurs)
        {
            parcours.Add(new LigneParcours(
                h.AnneeScolaire, h.NiveauClasse, h.NomEtablissement, null, false, h.MoyenneGenerale, h.Rang, h.Decision, TriDepuisLibelle(h.AnneeScolaire, h.DateCreation)));
        }

        var recente = inscriptions
            .OrderByDescending(i => annees.TryGetValue(i.AnneeScolaireId, out var a) ? a.DateDebut : i.DateCreation)
            .ThenByDescending(i => i.DateCreation)
            .FirstOrDefault();
        classes.TryGetValue(recente?.ClasseId ?? Guid.Empty, out var classeRecente);
        annees.TryGetValue(recente?.AnneeScolaireId ?? Guid.Empty, out var anneeRecente);

        return new ScolariteEleve(
            recente?.ClasseId, classeRecente?.Nom, anneeRecente?.Libelle, recente?.DateCreation,
            parcours.OrderByDescending(p => p.TriDebut).ToList());
    }

    /// <summary>« 2023-2024 » → 1er septembre 2023 pour ordonner les scolarités antérieures ; à défaut, la date d'enregistrement.</summary>
    private static DateTime TriDepuisLibelle(string libelle, DateTime repli)
    {
        var debut = libelle.Length >= 4 ? libelle[..4] : string.Empty;
        return int.TryParse(debut, out var annee) && annee is > 1900 and < 2200 ? new DateTime(annee, 9, 1, 0, 0, 0, DateTimeKind.Utc) : repli;
    }

    public async Task<IReadOnlyList<TuteurFiche>> ObtenirTuteursAsync(Guid eleveId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;
        var liens = await contexte.ElevesTuteurs.AsNoTracking()
            .Where(l => l.EleveId == eleveId && l.EtablissementId == etablissementId && !l.EstSupprime).ToListAsync(ct);
        var tuteurIds = liens.Select(l => l.TuteurId).ToList();
        var tuteurs = await contexte.Tuteurs.AsNoTracking().Where(t => tuteurIds.Contains(t.Id) && !t.EstSupprime).ToDictionaryAsync(t => t.Id, ct);

        return liens
            .Where(l => tuteurs.ContainsKey(l.TuteurId))
            .OrderByDescending(l => l.ContactUrgence).ThenBy(l => l.OrdrePriorite ?? int.MaxValue).ThenBy(l => tuteurs[l.TuteurId].Nom)
            .Select(l =>
            {
                var t = tuteurs[l.TuteurId];
                return new TuteurFiche(t.Id, t.Prenom, t.Nom, t.LienParente, l.ContactUrgence, t.EstPayeur, t.TelephonePrincipal, t.TelephoneSecondaire, l.OrdrePriorite);
            })
            .ToList();
    }

    public async Task<IReadOnlyList<TuteurLiable>> ObtenirTuteursLiablesAsync(Guid eleveId, string? terme, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;
        var dejaLies = await contexte.ElevesTuteurs.AsNoTracking()
            .Where(l => l.EleveId == eleveId && l.EtablissementId == etablissementId && !l.EstSupprime).Select(l => l.TuteurId).ToListAsync(ct);
        var tuteurs = await contexte.Tuteurs.AsNoTracking()
            .Where(t => t.EtablissementId == etablissementId && !t.EstSupprime && !dejaLies.Contains(t.Id)).ToListAsync(ct);

        // Comparaison sans casse ni accents, faite en mémoire : SQLite ne sait comparer sans accents que pour l'ASCII.
        var cle = TexteNormalise.Cle(terme ?? string.Empty);
        var chiffres = new string((terme ?? string.Empty).Where(char.IsDigit).ToArray());
        return tuteurs
            .Where(t => cle.Length == 0
                || TexteNormalise.Cle($"{t.Prenom} {t.Nom}").Contains(cle, StringComparison.Ordinal)
                || (chiffres.Length >= 3 && Chiffres(t.TelephonePrincipal).Contains(chiffres, StringComparison.Ordinal)))
            .OrderBy(t => t.Nom, StringComparer.CurrentCultureIgnoreCase).ThenBy(t => t.Prenom, StringComparer.CurrentCultureIgnoreCase)
            .Take(NombreMaxTuteursLiables)
            .Select(t => new TuteurLiable(t.Id, t.Prenom, t.Nom, t.LienParente, t.TelephonePrincipal))
            .ToList();
    }

    private static string Chiffres(string texte) => new(texte.Where(char.IsDigit).ToArray());

    public async Task<IReadOnlyList<DocumentFiche>> ObtenirDocumentsAsync(Guid eleveId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;

        // Un type est visible s'il est du système ou propre à l'établissement. Si l'école a déjà sa propre pièce du même nom qu'une pièce
        // du système (« Certificat de nationalité » créé à la main avant §159), seule la sienne s'affiche : pas de doublon.
        var types = await contexte.TypesDocument.AsNoTracking()
            .Where(t => !t.EstSupprime && (t.EtablissementId == null || t.EtablissementId == etablissementId)).ToListAsync(ct);
        var nomsEcole = types.Where(t => !t.Systeme).Select(t => NomPiece(t.Nom)).ToHashSet();
        var documents = (await contexte.DocumentsEleve.AsNoTracking()
                .Where(d => d.EleveId == eleveId && d.EtablissementId == etablissementId && !d.EstSupprime && d.Fourni)
                .ToListAsync(ct))
            .GroupBy(d => d.TypeDocumentId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(d => d.DateFourniture ?? d.DateCreation).First());

        return types
            .Where(t => !t.Systeme || !nomsEcole.Contains(NomPiece(t.Nom)))
            .OrderByDescending(t => t.Obligatoire).ThenBy(t => t.Nom, StringComparer.CurrentCultureIgnoreCase)
            .Select(t => documents.TryGetValue(t.Id, out var d)
                ? new DocumentFiche(t.Id, t.Nom, t.Obligatoire, true, d.DateFourniture ?? d.DateCreation, d.FourniPar)
                : new DocumentFiche(t.Id, t.Nom, t.Obligatoire, false))
            .ToList();
    }

    private static string NomPiece(string nom) => string.Join(' ', nom.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    public async Task DefinirPieceFournieAsync(Guid eleveId, Guid typeDocumentId, bool fournie, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.DocumentEleveCreer, GardeDroits.MessageRefus("enregistrer une pièce du dossier"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;
        var maintenant = DateTime.UtcNow;

        var eleve = await contexte.Eleves.FirstOrDefaultAsync(e => e.Id == eleveId && e.EtablissementId == etablissementId && !e.EstSupprime, ct)
            ?? throw new DomainException("Élève introuvable.");
        var type = await contexte.TypesDocument.FirstOrDefaultAsync(
                t => t.Id == typeDocumentId && !t.EstSupprime && (t.EtablissementId == null || t.EtablissementId == etablissementId), ct)
            ?? throw new DomainException("Cette pièce n'existe plus dans la liste de l'école.");

        // Une seule ligne par élève et par pièce : on réutilise celle qui existe (même non fournie) au lieu d'en créer une seconde.
        var document = await contexte.DocumentsEleve
            .Where(d => d.EleveId == eleve.Id && d.TypeDocumentId == type.Id && d.EtablissementId == etablissementId && !d.EstSupprime)
            .OrderByDescending(d => d.Fourni).FirstOrDefaultAsync(ct);

        if (fournie)
        {
            if (document is null)
            {
                document = new DocumentEleve(etablissementId, eleve.Id, type.Id);
                contexte.DocumentsEleve.Add(document);
            }
            else if (document.Fourni)
            {
                return; // déjà fournie (double clic, autre poste) : rien à faire
            }

            document.MarquerFourni(maintenant, SessionUtilisateur.NomComplet);
        }
        else
        {
            if (document is not { Fourni: true }) return;
            document.RetirerFourniture(maintenant);
        }

        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(DocumentEleve), document.Id,
            new Dictionary<string, object?> { ["piece"] = type.Nom, ["fournie"] = fournie, ["eleve_id"] = eleve.Id },
            module: ModulesAudit.Eleve);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task<FinancesEleve> ObtenirFinancesAsync(Guid eleveId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;

        var echeanciers = await contexte.Echeanciers.AsNoTracking()
            .Where(e => e.EleveId == eleveId && e.EtablissementId == etablissementId && !e.EstSupprime).ToListAsync(ct);
        var paiements = await contexte.Paiements.AsNoTracking()
            .Where(p => p.EleveId == eleveId && p.EtablissementId == etablissementId && !p.EstSupprime).ToListAsync(ct);

        var typeIds = echeanciers.Select(e => e.TypeFraisId).Distinct().ToList();
        var periodeIds = echeanciers.Select(e => e.PeriodeFraisId).Distinct().ToList();
        var modeIds = paiements.Select(p => p.ModePaiementId).Distinct().ToList();
        var recuIds = paiements.Where(p => p.RecuId != null).Select(p => p.RecuId!.Value).Distinct().ToList();
        var types = await contexte.TypesFrais.AsNoTracking().Where(t => typeIds.Contains(t.Id)).ToDictionaryAsync(t => t.Id, t => t.Nom, ct);
        var periodes = await contexte.PeriodesFrais.AsNoTracking().Where(p => periodeIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Libelle, ct);
        var modes = await contexte.ModesPaiement.AsNoTracking().Where(m => modeIds.Contains(m.Id)).ToDictionaryAsync(m => m.Id, m => m.Libelle, ct);
        var recus = await contexte.Recus.AsNoTracking().Where(r => recuIds.Contains(r.Id)).ToDictionaryAsync(r => r.Id, ct);
        var annules = recus.Values.Where(r => r.Annule).Select(r => r.Id).ToHashSet();
        var paiementIds = paiements.Select(p => p.Id).ToList();
        var envois = await contexte.ChangementsSortants.AsNoTracking().Where(c => paiementIds.Contains(c.EnregistrementId))
            .Select(c => new { c.EnregistrementId, c.EstEnvoye }).ToListAsync(ct);
        var impressions = (await contexte.JournauxAudit.AsNoTracking()
                .Where(j => j.Action == ActionsAudit.ImpressionRecu && j.EntiteId != null && recuIds.Contains(j.EntiteId.Value))
                .Select(j => new { RecuId = j.EntiteId!.Value, j.Horodatage, j.UtilisateurId }).ToListAsync(ct))
            .ToLookup(j => j.RecuId);
        // RAPPORT.md §153 : un frais d'une autre année que l'année active porte le libellé de son année (« Trimestre 1 · 2025-2026 »).
        var anneesEcole = await contexte.AnneesScolaires.AsNoTracking().Where(a => a.EtablissementId == etablissementId).ToListAsync(ct);
        var anneeActiveId = AnneeScolaire.Active(anneesEcole, DateTime.UtcNow)?.Id;
        string Periode(Echeancier e)
        {
            var libelle = periodes.GetValueOrDefault(e.PeriodeFraisId, "—");
            return e.AnneeScolaireId is { } annee && annee != anneeActiveId && anneesEcole.FirstOrDefault(a => a.Id == annee) is { } autre
                ? $"{libelle} · {autre.Libelle}"
                : libelle;
        }

        var auteurIds = echeanciers.Where(e => e.EtatChangePar != null).Select(e => e.EtatChangePar!.Value).Distinct().ToList();
        var auteurs = await contexte.Utilisateurs.AsNoTracking().Where(u => auteurIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.NomComplet, ct);
        var remboursements = await contexte.Remboursements.AsNoTracking()
            .Where(r => r.EleveId == eleveId && r.EtablissementId == etablissementId && !r.EstSupprime).ToListAsync(ct);
        var rembourse = remboursements.Sum(r => r.Montant);
        var personnes = auteurIds.Concat(paiements.Where(p => p.EnregistrePar != null).Select(p => p.EnregistrePar!.Value))
            .Concat(remboursements.Where(r => r.EffectuePar != null).Select(r => r.EffectuePar!.Value)).Distinct().ToList();
        var noms = await contexte.Utilisateurs.AsNoTracking().Where(u => personnes.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.NomComplet, ct);
        string? Nom(Guid? id) => id is { } i ? noms.GetValueOrDefault(i) : null;

        var echeancierParId = echeanciers.ToDictionary(e => e.Id);
        var historique = paiements
            .OrderByDescending(p => p.DatePaiement)
            .Select(p =>
            {
                var recu = p.RecuId is { } rid ? recus.GetValueOrDefault(rid) : null;
                var frais = echeancierParId.GetValueOrDefault(p.EcheancierId);
                var envoi = envois.Where(c => c.EnregistrementId == p.Id).ToList();
                return new PaiementFiche(
                    p.Id, p.DatePaiement, p.Montant, frais is null ? "Frais" : types.GetValueOrDefault(frais.TypeFraisId, "Frais"),
                    modes.GetValueOrDefault(p.ModePaiementId, "—"), p.RecuId, recu?.Annule == true)
                {
                    NumeroRecu = recu?.NumeroRecu, DateSaisie = p.DateCreation, SaisiPar = Nom(p.EnregistrePar), Reference = p.ReferenceTransaction,
                    FraisDetail = frais is null ? null : $"{types.GetValueOrDefault(frais.TypeFraisId, "Frais")}, {Periode(frais)}",
                    SaisiSurCePoste = envoi.Count > 0, EnAttenteSynchronisation = envoi.Any(c => !c.EstEnvoye),
                    MotifAnnulation = recu?.Annule == true ? recu.MotifAnnulation : null,
                    AnnuleLe = recu?.Annule == true ? recu.DateModification : null,
                    Impressions = recu is null ? [] : impressions[recu.Id].OrderBy(i => i.Horodatage).Select(i => (i.Horodatage, Nom(i.UtilisateurId))).ToList(),
                };
            })
            .ToList();

        var lignes = echeanciers
            .OrderBy(e => e.Echeance.HasValue ? 0 : 1).ThenBy(e => e.Echeance)
            .Select(e =>
            {
                var dernier = paiements
                    .Where(p => p.EcheancierId == e.Id && !(p.RecuId is { } r && annules.Contains(r)))
                    .OrderByDescending(p => p.DatePaiement).FirstOrDefault();
                return new EcheancierFiche(
                    e.Id, types.GetValueOrDefault(e.TypeFraisId, "Frais"), Periode(e),
                    e.MontantTotal, e.MontantReduction, e.MontantPaye, e.Solde, e.Echeance, dernier?.DatePaiement, dernier?.RecuId)
                {
                    Etat = e.Etat, MotifEtat = e.MotifEtat, EtatChangeLe = e.EtatChangeLe, TypeFraisId = e.TypeFraisId,
                    EtatChangePar = e.EtatChangePar is { } par ? auteurs.GetValueOrDefault(par) : null,
                };
            })
            .ToList();



        // Travail 4e : la frise, lue dans les données déjà enregistrées ; rien n'est saisi deux fois.
        var frise = new List<EvenementFinance>();
        foreach (var e in echeanciers)
        {
            var nomFrais = $"{types.GetValueOrDefault(e.TypeFraisId, "Frais")} · {Periode(e)}";
            frise.Add(new EvenementFinance(e.DateCreation, $"Frais facturé : {nomFrais}", null, e.MontantTotal));
            if (e.MontantReduction > 0)
                frise.Add(new EvenementFinance(e.DateModification ?? e.DateCreation, $"Réduction sur {nomFrais}", null, -e.MontantReduction, e.MotifReduction));
            if (e.Etat != EtatEcheancier.Actif && e.EtatChangeLe is { } le)
                frise.Add(new EvenementFinance(le, $"{(e.Etat == EtatEcheancier.Exonere ? "Exonération" : "Annulation")} : {nomFrais}", Nom(e.EtatChangePar), null, e.MotifEtat));
        }

        frise.AddRange(paiements.Select(p => new EvenementFinance(p.DatePaiement,
            $"Paiement{(p.RecuId is { } r && annules.Contains(r) ? " (reçu annulé)" : "")} : {(echeancierParId.TryGetValue(p.EcheancierId, out var e) ? types.GetValueOrDefault(e.TypeFraisId, "Frais") : "Frais")} · {modes.GetValueOrDefault(p.ModePaiementId, "—")}",
            Nom(p.EnregistrePar), p.Montant)));
        frise.AddRange(remboursements.Select(r => new EvenementFinance(r.DateRemboursement, "Remboursement du crédit", Nom(r.EffectuePar), -r.Montant, r.Motif)));

        return new FinancesEleve(lignes, historique) { DejaRembourse = rembourse, Historique = frise.OrderByDescending(f => f.Date).ToList() };
    }

    public async Task<IReadOnlyList<PeriodeFiche>> ObtenirPeriodesAsync(Guid eleveId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;

        // Année de l'inscription la plus récente ; sans inscription, toutes les périodes de l'établissement.
        var inscriptions = await contexte.Inscriptions.AsNoTracking()
            .Where(i => i.EleveId == eleveId && i.EtablissementId == etablissementId && !i.EstSupprime).ToListAsync(ct);
        var anneeIds = inscriptions.Select(i => i.AnneeScolaireId).Distinct().ToList();
        Guid? anneeCible = null;
        if (anneeIds.Count > 0)
        {
            var annees = await contexte.AnneesScolaires.AsNoTracking().Where(a => anneeIds.Contains(a.Id)).ToListAsync(ct);
            anneeCible = annees.OrderByDescending(a => a.DateDebut).FirstOrDefault()?.Id;
        }

        var requete = contexte.PeriodesNotation.AsNoTracking().Where(p => p.EtablissementId == etablissementId && !p.EstSupprime);
        if (anneeCible is { } annee)
        {
            requete = requete.Where(p => p.AnneeScolaireId == annee);
        }

        // Le drapeau PeriodeNotation.EnCours n'est jamais positionné par aucun code (RAPPORT.md §96) : « en cours » se CALCULE d'après les dates, comme le fait le tableau de bord.
        var aujourdHui = DateTime.Today;
        var periodes = await requete.ToListAsync(ct);
        return periodes.OrderBy(p => p.DateDebut).Select(p => new PeriodeFiche(p.Id, p.Nom, p.DateDebut, p.DateFin, p.EstEnCoursLe(aujourdHui))).ToList();
    }

    public async Task<NotesEleve> ObtenirNotesAsync(Guid eleveId, Guid periodeId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;

        var bulletins = await contexte.Bulletins.AsNoTracking()
            .Where(b => b.EleveId == eleveId && b.PeriodeId == periodeId && b.EtablissementId == etablissementId && !b.EstSupprime).ToListAsync(ct);
        var bulletin = bulletins.OrderByDescending(b => b.Version).FirstOrDefault();

        BulletinFiche? bulletinFiche = null;
        if (bulletin is not null)
        {
            var lignes = await contexte.LignesBulletin.AsNoTracking().Where(l => l.BulletinId == bulletin.Id && !l.EstSupprime).ToListAsync(ct);
            var synthese = await contexte.SynthesesBulletin.AsNoTracking().FirstOrDefaultAsync(s => s.BulletinId == bulletin.Id && !s.EstSupprime, ct);
            bulletinFiche = new BulletinFiche(
                bulletin.Id, bulletin.Statut,
                lignes.OrderBy(l => l.NomMatiere, StringComparer.CurrentCultureIgnoreCase)
                    .Select(l => new LigneBulletinFiche(l.NomMatiere, l.Coefficient, l.MoyenneEleve, l.MoyenneClasse, l.RangMatiere, l.Appreciation)).ToList(),
                synthese?.MoyenneGenerale, synthese?.MoyenneClasse, synthese?.Rang, synthese?.EffectifClasse, synthese?.Decision, synthese?.CommentaireDirection);
        }

        // Notes saisies de la période (affichées seulement tant qu'aucun bulletin n'existe).
        var notesSaisies = new List<NoteSaisieFiche>();
        if (bulletinFiche is null)
        {
            var evaluations = await contexte.Evaluations.AsNoTracking()
                .Where(e => e.PeriodeId == periodeId && e.EtablissementId == etablissementId && !e.EstSupprime).ToListAsync(ct);
            var evaluationIds = evaluations.Select(e => e.Id).ToList();
            var notes = await contexte.Notes.AsNoTracking()
                .Where(n => n.EleveId == eleveId && evaluationIds.Contains(n.EvaluationId) && !n.EstSupprime).ToListAsync(ct);
            var matiereIds = evaluations.Select(e => e.MatiereId).Distinct().ToList();
            var matieres = await contexte.Matieres.AsNoTracking().Where(m => matiereIds.Contains(m.Id)).ToDictionaryAsync(m => m.Id, m => m.Nom, ct);
            var evaluationParId = evaluations.ToDictionary(e => e.Id);

            notesSaisies = notes
                .Select(n => (Note: n, Evaluation: evaluationParId[n.EvaluationId]))
                .OrderBy(x => matieres.GetValueOrDefault(x.Evaluation.MatiereId, "—"), StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.Evaluation.DateEvaluation)
                .Select(x => new NoteSaisieFiche(
                    matieres.GetValueOrDefault(x.Evaluation.MatiereId, "—"), x.Evaluation.Nom, x.Evaluation.DateEvaluation,
                    x.Note.Valeur, x.Evaluation.NoteMaximale, x.Evaluation.Coefficient, x.Note.Absent))
                .ToList();
        }

        return new NotesEleve(bulletinFiche, notesSaisies);
    }

    public async Task<PresencesEleve> ObtenirPresencesAsync(Guid eleveId, PeriodeFiche? periode, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;

        var requete = contexte.Presences.AsNoTracking().Where(p => p.EleveId == eleveId && p.EtablissementId == etablissementId && !p.EstSupprime);
        if (periode is not null)
        {
            var debut = periode.Debut.Date;
            var finExclue = periode.Fin.Date.AddDays(1);
            requete = requete.Where(p => p.Date >= debut && p.Date < finExclue);
        }

        var presences = await requete.ToListAsync(ct);
        var motifIds = presences.Where(p => p.MotifAbsenceId != null).Select(p => p.MotifAbsenceId!.Value).Distinct().ToList();
        var motifs = await contexte.MotifsAbsence.AsNoTracking().Where(m => motifIds.Contains(m.Id)).ToDictionaryAsync(m => m.Id, m => m.Libelle, ct);

        var evenements = presences
            .Where(p => p.Statut != StatutPresence.Present)
            .OrderByDescending(p => p.Date)
            .Select(p => new EvenementPresenceFiche(
                p.Id, p.Date, p.Statut, p.MotifAbsenceId is { } m ? motifs.GetValueOrDefault(m) : null, p.JustificationStatut))
            .ToList();

        var alertes = await ObtenirAlertesActivesAsync(contexte, eleveId, etablissementId, ct);

        return new PresencesEleve(
            presences.Count,
            presences.Count(p => p.Statut == StatutPresence.Present),
            presences.Count(p => p.Statut == StatutPresence.Absent),
            presences.Count(p => p.Statut == StatutPresence.Retard),
            evenements.Count(e => e.Justification == StatutJustification.EnAttente),
            evenements, alertes);
    }

    private static async Task<IReadOnlyList<AlerteAbsenceFiche>> ObtenirAlertesActivesAsync(GenieSoftLocalDbContext contexte, Guid eleveId, Guid etablissementId, CancellationToken ct)
    {
        var alertes = await contexte.AlertesAbsence.AsNoTracking()
            .Where(a => a.EleveId == eleveId && a.EtablissementId == etablissementId && !a.EstSupprime && a.Statut == StatutAlerte.Active).ToListAsync(ct);
        return alertes.Select(a => new AlerteAbsenceFiche(a.TypeAlerte, a.SeuilAtteint, a.Message)).ToList();
    }

    public async Task<StatutDossier> ObtenirStatutAsync(Guid eleveId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;

        var eleve = await contexte.Eleves.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == eleveId && e.EtablissementId == etablissementId && !e.EstSupprime, ct)
            ?? throw new GenieSoft.Domain.Exceptions.DomainException("Élève introuvable.");
        var statuts = await contexte.StatutsEleves.AsNoTracking()
            .Where(s => s.EtablissementId == null || s.EtablissementId == etablissementId).ToListAsync(ct);
        var libellesParCode = statuts.GroupBy(s => s.Code).ToDictionary(g => g.Key, g => g.First().Libelle);
        var statut = statuts.FirstOrDefault(s => s.Id == eleve.StatutEleveId);

        var changements = await contexte.HistoriquesStatutsEleves.AsNoTracking()
            .Where(h => h.EleveId == eleveId && h.EtablissementId == etablissementId && !h.EstSupprime).ToListAsync(ct);
        var auteurIds = changements.Where(h => h.ChangePar != null).Select(h => h.ChangePar!.Value).Distinct().ToList();
        var auteurs = await contexte.Utilisateurs.AsNoTracking().Where(u => auteurIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.NomComplet, ct);

        var historique = changements
            .OrderByDescending(h => h.DateCreation)
            .Take(5)
            .Select(h => new ChangementStatutFiche(
                h.DateCreation, libellesParCode.GetValueOrDefault(h.AncienStatut, h.AncienStatut), libellesParCode.GetValueOrDefault(h.NouveauStatut, h.NouveauStatut),
                h.ChangePar is { } a ? auteurs.GetValueOrDefault(a) : null))
            .ToList();

        return new StatutDossier(
            eleve.StatutEleveId, statut?.Libelle ?? (eleve.Actif ? "Actif" : "Inactif"), eleve.Actif,
            historique.Count > 0 ? historique[0].QuandUtc : null, historique);
    }

    public async Task<SignauxEleve> ObtenirSignauxAsync(Guid eleveId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;
        var aujourdHui = DateTime.UtcNow.Date;

        var aJustifier = await contexte.Presences.AsNoTracking().CountAsync(
            p => p.EleveId == eleveId && p.EtablissementId == etablissementId && !p.EstSupprime && p.JustificationStatut == StatutJustification.EnAttente, ct);
        var alertes = await ObtenirAlertesActivesAsync(contexte, eleveId, etablissementId, ct);

        // « Année en cours » = toute année dont les dates contiennent aujourd'hui (AnneeScolaire n'a pas de drapeau « courante », et deux années peuvent se chevaucher) : l'élève est inscrit
        // s'il l'est dans l'une d'elles.
        var anneesEnCours = await contexte.AnneesScolaires.AsNoTracking()
            .Where(a => a.EtablissementId == etablissementId && !a.EstSupprime && a.DateDebut <= aujourdHui && a.DateFin >= aujourdHui)
            .Select(a => a.Id).ToListAsync(ct);
        var inscritCetteAnnee = anneesEnCours.Count == 0
            || await contexte.Inscriptions.AsNoTracking().AnyAsync(
                i => i.EleveId == eleveId && i.EtablissementId == etablissementId && !i.EstSupprime && anneesEnCours.Contains(i.AnneeScolaireId), ct);

        return new SignauxEleve(aJustifier, alertes, !inscritCetteAnnee);
    }

    public async Task<ResumeAvantArchivage> ObtenirResumeAvantArchivageAsync(Guid eleveId, CancellationToken ct)
    {
        var scolarite = await ObtenirScolariteAsync(eleveId, ct);
        var finances = await ObtenirFinancesAsync(eleveId, ct);
        return new ResumeAvantArchivage(scolarite.ClasseNom, finances.Echeanciers.Sum(e => Math.Max(0m, e.Solde)));
    }
}
