using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Compte, dans la base locale (SQLite), ce qui dépend d'un élément à archiver. Les méthodes statiques reçoivent le contexte de
/// l'appelant : un service local vérifie ET archive dans la même unité de travail, sans fenêtre où une autre saisie se glisserait.</summary>
public sealed class ServiceDependantsLocal : IServiceDependants
{
    public async Task<DependantsArchivage> PourAnneeAsync(Guid anneeScolaireId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await AnneeAsync(contexte, anneeScolaireId, ct);
    }

    public async Task<DependantsArchivage> PourPeriodeAsync(Guid periodeNotationId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await PeriodeAsync(contexte, periodeNotationId, ct);
    }

    public async Task<DependantsArchivage> PourNiveauAsync(Guid niveauClasseId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await NiveauAsync(contexte, niveauClasseId, ct);
    }

    public async Task<DependantsArchivage> PourTypeEvaluationAsync(Guid typeEvaluationId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await TypeEvaluationAsync(contexte, typeEvaluationId, ct);
    }

    public async Task<DependantsArchivage> PourFiliereAsync(Guid filiereId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await FiliereAsync(contexte, filiereId, ct);
    }

    public async Task<DependantsFrais> PourTypeFraisAsync(Guid typeFraisId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await TypeFraisAsync(contexte, typeFraisId, ct);
    }

    public async Task<DependantsFrais> PourPeriodeFraisAsync(Guid periodeFraisId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await PeriodeFraisAsync(contexte, periodeFraisId, ct);
    }

    public async Task<IReadOnlyDictionary<Guid, DependantsFrais>> UsagesTypesFraisAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etab = Etablissement;
        var tarifs = await contexte.GrillesTarifaires.Where(x => x.EtablissementId == etab && !x.EstSupprime)
            .GroupBy(x => x.TypeFraisId).Select(g => new { Id = g.Key, N = g.Count() }).ToListAsync(ct);
        var echeanciers = await contexte.Echeanciers.Where(x => x.EtablissementId == etab && !x.EstSupprime)
            .GroupBy(x => x.TypeFraisId).Select(g => new { Id = g.Key, N = g.Count() }).ToListAsync(ct);

        return Assembler(tarifs.ToDictionary(t => t.Id, t => t.N), echeanciers.ToDictionary(e => e.Id, e => e.N));
    }

    public async Task<IReadOnlyDictionary<Guid, DependantsFrais>> UsagesPeriodesFraisAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etab = Etablissement;
        var tarifs = await contexte.GrillesTarifaires.Where(x => x.EtablissementId == etab && !x.EstSupprime)
            .GroupBy(x => x.PeriodeFraisId).Select(g => new { Id = g.Key, N = g.Count() }).ToListAsync(ct);
        var echeanciers = await contexte.Echeanciers.Where(x => x.EtablissementId == etab && !x.EstSupprime)
            .GroupBy(x => x.PeriodeFraisId).Select(g => new { Id = g.Key, N = g.Count() }).ToListAsync(ct);

        return Assembler(tarifs.ToDictionary(t => t.Id, t => t.N), echeanciers.ToDictionary(e => e.Id, e => e.N));
    }

    private static Dictionary<Guid, DependantsFrais> Assembler(Dictionary<Guid, int> tarifs, Dictionary<Guid, int> echeanciers) =>
        tarifs.Keys.Union(echeanciers.Keys).ToDictionary(id => id, id => new DependantsFrais(tarifs.GetValueOrDefault(id), echeanciers.GetValueOrDefault(id)));

    private static Guid Etablissement => ConfigurationClient.Actuelle.EtablissementId;

    /// <summary>Une année contenant des classes, des inscriptions, des évaluations (via ses périodes) ou d'autres données propres à
    /// l'année ne s'archive pas. Ses périodes, elles, sont archivées avec elle quand elle est vide.</summary>
    public static async Task<DependantsArchivage> AnneeAsync(GenieSoftLocalDbContext c, Guid anneeId, CancellationToken ct)
    {
        var etab = Etablissement;
        var classes = await c.Classes.CountAsync(x => x.EtablissementId == etab && x.AnneeScolaireId == anneeId && !x.EstSupprime, ct);
        var inscriptions = await c.Inscriptions.CountAsync(x => x.EtablissementId == etab && x.AnneeScolaireId == anneeId && !x.EstSupprime, ct);
        var periodes = c.PeriodesNotation.Where(x => x.EtablissementId == etab && x.AnneeScolaireId == anneeId && !x.EstSupprime).Select(x => x.Id);
        var evaluations = await c.Evaluations.CountAsync(x => x.EtablissementId == etab && periodes.Contains(x.PeriodeId) && !x.EstSupprime, ct);

        var autres =
            await c.CoefficientsMatiere.CountAsync(x => x.EtablissementId == etab && x.AnneeScolaireId == anneeId && !x.EstSupprime, ct)
            + await c.AffectationsEnseignants.CountAsync(x => x.EtablissementId == etab && x.AnneeScolaireId == anneeId && !x.EstSupprime, ct)
            + await c.CreneauxEdt.CountAsync(x => x.EtablissementId == etab && x.AnneeScolaireId == anneeId && !x.EstSupprime, ct)
            + await c.SessionsExamen.CountAsync(x => x.EtablissementId == etab && x.AnneeScolaireId == anneeId && !x.EstSupprime, ct)
            + await c.Stages.CountAsync(x => x.EtablissementId == etab && x.AnneeScolaireId == anneeId && !x.EstSupprime, ct);

        return new DependantsArchivage(
        [
            new ElementDependant("classe", "classes", classes),
            new ElementDependant("inscription", "inscriptions", inscriptions),
            new ElementDependant("évaluation", "évaluations", evaluations),
            new ElementDependant("autre élément (coefficients, affectations, emploi du temps, examens, stages)",
                "autres éléments (coefficients, affectations, emploi du temps, examens, stages)", autres),
        ]);
    }

    public static async Task<DependantsArchivage> PeriodeAsync(GenieSoftLocalDbContext c, Guid periodeId, CancellationToken ct)
    {
        var evaluations = await c.Evaluations.CountAsync(x => x.EtablissementId == Etablissement && x.PeriodeId == periodeId && !x.EstSupprime, ct);
        return new DependantsArchivage([new ElementDependant("évaluation", "évaluations", evaluations)]);
    }

    public static async Task<DependantsArchivage> NiveauAsync(GenieSoftLocalDbContext c, Guid niveauId, CancellationToken ct)
    {
        var etab = Etablissement;
        var classes = await c.Classes.CountAsync(x => x.EtablissementId == etab && x.NiveauClasseId == niveauId && !x.EstSupprime, ct);
        var coefficients = await c.CoefficientsMatiere.CountAsync(x => x.EtablissementId == etab && x.NiveauClasseId == niveauId && !x.EstSupprime, ct);
        var grilles = await c.GrillesTarifaires.CountAsync(x => x.EtablissementId == etab && x.NiveauClasseId == niveauId && !x.EstSupprime, ct);

        return new DependantsArchivage(
        [
            new ElementDependant("classe", "classes", classes),
            new ElementDependant("coefficient de matière", "coefficients de matière", coefficients),
            new ElementDependant("grille tarifaire", "grilles tarifaires", grilles),
        ]);
    }

    public static async Task<DependantsArchivage> TypeEvaluationAsync(GenieSoftLocalDbContext c, Guid typeId, CancellationToken ct)
    {
        var evaluations = await c.Evaluations.CountAsync(x => x.EtablissementId == Etablissement && x.TypeEvaluationId == typeId && !x.EstSupprime, ct);
        return new DependantsArchivage([new ElementDependant("évaluation", "évaluations", evaluations)]);
    }

    public static async Task<DependantsArchivage> FiliereAsync(GenieSoftLocalDbContext c, Guid filiereId, CancellationToken ct)
    {
        var classes = await c.Classes.CountAsync(x => x.EtablissementId == Etablissement && x.FiliereId == filiereId && !x.EstSupprime, ct);
        return new DependantsArchivage([new ElementDependant("classe", "classes", classes)]);
    }

    /// <summary>Tarifs actifs et échéanciers d'un type de frais (RAPPORT.md §100, Phase 1) : informatif, jamais bloquant.</summary>
    public static async Task<DependantsFrais> TypeFraisAsync(GenieSoftLocalDbContext c, Guid typeFraisId, CancellationToken ct)
    {
        var etab = Etablissement;
        var tarifs = await c.GrillesTarifaires.CountAsync(x => x.EtablissementId == etab && x.TypeFraisId == typeFraisId && !x.EstSupprime, ct);
        var echeanciers = await c.Echeanciers.CountAsync(x => x.EtablissementId == etab && x.TypeFraisId == typeFraisId && !x.EstSupprime, ct);
        return new DependantsFrais(tarifs, echeanciers);
    }

    /// <summary>Tarifs actifs et échéanciers d'une période de frais (RAPPORT.md §100, Phase 1) : informatif, jamais bloquant.</summary>
    public static async Task<DependantsFrais> PeriodeFraisAsync(GenieSoftLocalDbContext c, Guid periodeFraisId, CancellationToken ct)
    {
        var etab = Etablissement;
        var tarifs = await c.GrillesTarifaires.CountAsync(x => x.EtablissementId == etab && x.PeriodeFraisId == periodeFraisId && !x.EstSupprime, ct);
        var echeanciers = await c.Echeanciers.CountAsync(x => x.EtablissementId == etab && x.PeriodeFraisId == periodeFraisId && !x.EstSupprime, ct);
        return new DependantsFrais(tarifs, echeanciers);
    }
}
