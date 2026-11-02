using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'<see cref="IServiceFicheEnseignant"/> (RAPPORT.md §108). Chaque méthode ouvre son propre contexte, filtre par établissement ET par enseignant
/// dans la base (jamais « toute la table puis filtrer ») et n'écrit rien. Les entités supprimées logiquement sont ignorées.</summary>
public sealed class ServiceFicheEnseignantLocal : IServiceFicheEnseignant
{
    private static Guid Etablissement => ConfigurationClient.Actuelle.EtablissementId;

    public async Task<IdentiteEnseignant?> ObtenirIdentiteAsync(Guid enseignantId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;
        var e = await contexte.Enseignants.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == enseignantId && x.EtablissementId == etablissementId && !x.EstSupprime, ct);
        if (e is null)
        {
            return null;
        }

        var statut = await contexte.StatutsEnseignants.AsNoTracking().FirstOrDefaultAsync(s => s.Id == e.StatutEnseignantId, ct);
        var matiereIds = await contexte.EnseignantsMatieres.AsNoTracking()
            .Where(m => m.EnseignantId == enseignantId && m.EtablissementId == etablissementId && !m.EstSupprime)
            .Select(m => m.MatiereId).ToListAsync(ct);

        return new IdentiteEnseignant(
            e.Id, e.Prenom, e.Nom, e.StatutEnseignantId, statut?.Libelle, e.Actif, e.CodeEnseignant, e.Sexe, e.Telephone,
            e.Qualification, e.Specialite, e.Email, matiereIds, e.DateCreation, e.NumeroCarteIdentite, e.AnneesExperience);
    }

    public async Task<IReadOnlyList<MatiereEnseignee>> ObtenirMatieresEnseigneesAsync(Guid enseignantId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;
        var matiereIds = await contexte.EnseignantsMatieres.AsNoTracking()
            .Where(m => m.EnseignantId == enseignantId && m.EtablissementId == etablissementId && !m.EstSupprime)
            .Select(m => m.MatiereId).ToListAsync(ct);
        var matieres = await contexte.Matieres.AsNoTracking()
            .Where(m => matiereIds.Contains(m.Id) && !m.EstSupprime).ToListAsync(ct);

        return matieres
            .OrderBy(m => m.Nom, StringComparer.CurrentCultureIgnoreCase)
            .Select(m => new MatiereEnseignee(m.Id, m.Nom))
            .ToList();
    }

    public async Task<IReadOnlyList<AnneeFiche>> ObtenirAnneesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;
        var annees = await contexte.AnneesScolaires.AsNoTracking()
            .Where(a => a.EtablissementId == etablissementId && !a.EstSupprime).ToListAsync(ct);

        return annees.OrderByDescending(a => a.DateDebut).Select(a => new AnneeFiche(a.Id, a.Libelle, a.DateDebut, a.DateFin)).ToList();
    }

    public async Task<IReadOnlyList<AffectationFiche>> ObtenirAffectationsAsync(Guid enseignantId, Guid? anneeId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;

        var requete = contexte.AffectationsEnseignants.AsNoTracking()
            .Where(a => a.EnseignantId == enseignantId && a.EtablissementId == etablissementId && !a.EstSupprime);
        if (anneeId is { } annee)
        {
            requete = requete.Where(a => a.AnneeScolaireId == annee);
        }

        var affectations = await requete.ToListAsync(ct);
        if (affectations.Count == 0)
        {
            return [];
        }

        var classeIds = affectations.Select(a => a.ClasseId).Distinct().ToList();
        var matiereIds = affectations.Select(a => a.MatiereId).Distinct().ToList();
        var anneeIds = affectations.Select(a => a.AnneeScolaireId).Distinct().ToList();
        var classes = await contexte.Classes.AsNoTracking().Where(c => classeIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, ct);
        var matieres = await contexte.Matieres.AsNoTracking().Where(m => matiereIds.Contains(m.Id)).ToDictionaryAsync(m => m.Id, m => m.Nom, ct);
        var annees = await contexte.AnneesScolaires.AsNoTracking().Where(a => anneeIds.Contains(a.Id)).ToDictionaryAsync(a => a.Id, ct);

        // Effectif réel : inscriptions de la classe POUR L'ANNÉE de l'affectation (une classe réaffectée d'une année à l'autre n'a pas le même effectif).
        var effectifs = (await contexte.Inscriptions.AsNoTracking()
                .Where(i => classeIds.Contains(i.ClasseId) && i.EtablissementId == etablissementId && !i.EstSupprime)
                .GroupBy(i => new { i.ClasseId, i.AnneeScolaireId })
                .Select(g => new { g.Key.ClasseId, g.Key.AnneeScolaireId, Nombre = g.Count() })
                .ToListAsync(ct))
            .ToDictionary(x => (x.ClasseId, x.AnneeScolaireId), x => x.Nombre);

        return affectations
            .Select(a =>
            {
                classes.TryGetValue(a.ClasseId, out var classe);
                annees.TryGetValue(a.AnneeScolaireId, out var an);
                return new AffectationFiche(
                    a.Id, a.ClasseId, classe?.Nom ?? "—", classe?.Salle, a.MatiereId, matieres.GetValueOrDefault(a.MatiereId, "—"),
                    a.AnneeScolaireId, an?.Libelle ?? "—", an?.DateDebut ?? a.DateCreation, a.ProfesseurPrincipal, a.HeuresParSemaine,
                    effectifs.GetValueOrDefault((a.ClasseId, a.AnneeScolaireId), 0));
            })
            .OrderByDescending(x => x.AnneeDebut)
            .ThenBy(x => x.Classe, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(x => x.Matiere, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public async Task<IReadOnlyList<CreneauFiche>> ObtenirCreneauxAsync(Guid enseignantId, Guid? anneeId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;

        var requete = contexte.CreneauxEdt.AsNoTracking()
            .Where(c => c.EnseignantId == enseignantId && c.EtablissementId == etablissementId && !c.EstSupprime);
        if (anneeId is { } annee)
        {
            requete = requete.Where(c => c.AnneeScolaireId == annee);
        }

        var creneaux = await requete.ToListAsync(ct);
        if (creneaux.Count == 0)
        {
            return [];
        }

        var classeIds = creneaux.Select(c => c.ClasseId).Distinct().ToList();
        var matiereIds = creneaux.Select(c => c.MatiereId).Distinct().ToList();
        var classes = await contexte.Classes.AsNoTracking().Where(c => classeIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Nom, ct);
        var matieres = await contexte.Matieres.AsNoTracking().Where(m => matiereIds.Contains(m.Id)).ToDictionaryAsync(m => m.Id, m => m.Nom, ct);

        return creneaux
            .OrderBy(c => c.JourSemaine).ThenBy(c => c.HeureDebut)
            .Select(c => new CreneauFiche(
                c.Id, c.ClasseId, classes.GetValueOrDefault(c.ClasseId, "—"), matieres.GetValueOrDefault(c.MatiereId, "—"),
                c.JourSemaine, c.HeureDebut, c.HeureFin, c.Salle))
            .ToList();
    }

    public async Task<SignauxEnseignant> ObtenirSignauxAsync(Guid enseignantId, IReadOnlyCollection<Guid> anneeIds, DateTime aujourdHui, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;
        var toutesAnnees = anneeIds.Count == 0;
        var annees = anneeIds.ToList();

        var affectationsRequete = contexte.AffectationsEnseignants.AsNoTracking()
            .Where(a => a.EnseignantId == enseignantId && a.EtablissementId == etablissementId && !a.EstSupprime);
        if (!toutesAnnees)
        {
            affectationsRequete = affectationsRequete.Where(a => annees.Contains(a.AnneeScolaireId));
        }

        var affectations = await affectationsRequete.Select(a => new { a.ClasseId, a.ProfesseurPrincipal }).ToListAsync(ct);
        var classeIds = affectations.Select(a => a.ClasseId).Distinct().ToList();
        var classesTitulaire = affectations.Where(a => a.ProfesseurPrincipal).Select(a => a.ClasseId).Distinct().Count();

        var creneauxRequete = contexte.CreneauxEdt.AsNoTracking()
            .Where(c => c.EnseignantId == enseignantId && c.EtablissementId == etablissementId && !c.EstSupprime);
        if (!toutesAnnees)
        {
            creneauxRequete = creneauxRequete.Where(c => annees.Contains(c.AnneeScolaireId));
        }

        var creneaux = await creneauxRequete.CountAsync(ct);

        // Évaluations en brouillon de cet enseignant dans les classes de ces années.
        var evaluationsRequete = contexte.Evaluations.AsNoTracking()
            .Where(e => e.EnseignantId == enseignantId && e.EtablissementId == etablissementId && !e.EstSupprime && e.Statut == StatutEvaluation.Brouillon);
        if (!toutesAnnees)
        {
            var classesDesAnnees = contexte.Classes.AsNoTracking().Where(c => annees.Contains(c.AnneeScolaireId)).Select(c => c.Id);
            evaluationsRequete = evaluationsRequete.Where(e => classesDesAnnees.Contains(e.ClasseId));
        }

        var brouillons = await evaluationsRequete.CountAsync(ct);

        // Absences et retards des classes de l'enseignant qui attendent une justification, dans la fenêtre fixée par l'établissement.
        var etablissement = await contexte.Etablissements.AsNoTracking().FirstOrDefaultAsync(e => e.Id == etablissementId, ct);
        var delai = etablissement?.DelaiJustificationAbsenceJours ?? 5;
        var debutFenetre = aujourdHui.Date.AddDays(-delai);

        IReadOnlyList<AbsenceClasse> absences = [];
        if (classeIds.Count > 0)
        {
            var parClasse = await contexte.Presences.AsNoTracking()
                .Where(p => classeIds.Contains(p.ClasseId) && p.EtablissementId == etablissementId && !p.EstSupprime
                            && p.Date >= debutFenetre && p.Statut != StatutPresence.Present
                            && (p.JustificationStatut == null || p.JustificationStatut == StatutJustification.EnAttente))
                .GroupBy(p => p.ClasseId)
                .Select(g => new { ClasseId = g.Key, Nombre = g.Count() })
                .ToListAsync(ct);

            var ids = parClasse.Select(x => x.ClasseId).ToList();
            var noms = await contexte.Classes.AsNoTracking().Where(c => ids.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Nom, ct);
            absences = parClasse
                .Select(x => new AbsenceClasse(x.ClasseId, noms.GetValueOrDefault(x.ClasseId, "—"), x.Nombre))
                .OrderBy(x => x.Classe, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        return new SignauxEnseignant(classesTitulaire, creneaux, brouillons, absences);
    }

    public async Task<ContexteEtablissementEnseignant> ObtenirEtablissementAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;
        var e = await contexte.Etablissements.AsNoTracking().FirstOrDefaultAsync(x => x.Id == etablissementId, ct);
        return new ContexteEtablissementEnseignant(e?.Nom ?? "—", e?.DelaiJustificationAbsenceJours ?? 5);
    }
}
