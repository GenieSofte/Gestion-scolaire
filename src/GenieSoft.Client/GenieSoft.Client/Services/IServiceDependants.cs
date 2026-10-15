using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Interroge ce qui dépend d'un élément avant de l'archiver (RAPPORT.md §96, Phase 1), pour que l'interface refuse AVANT
/// d'afficher une confirmation qui n'aboutirait pas. Les services locaux appliquent la MÊME règle au moment d'archiver : cette
/// interface n'est qu'une commodité d'affichage, jamais la seule protection.</summary>
public interface IServiceDependants
{
    Task<DependantsArchivage> PourAnneeAsync(Guid anneeScolaireId, CancellationToken ct);

    Task<DependantsArchivage> PourPeriodeAsync(Guid periodeNotationId, CancellationToken ct);

    Task<DependantsArchivage> PourNiveauAsync(Guid niveauClasseId, CancellationToken ct);

    Task<DependantsArchivage> PourTypeEvaluationAsync(Guid typeEvaluationId, CancellationToken ct);

    Task<DependantsArchivage> PourFiliereAsync(Guid filiereId, CancellationToken ct);

    /// <summary>Tarifs actifs et échéanciers qui se rattachent à un type de frais (RAPPORT.md §100, Phase 1). Informatif : n'interdit jamais l'archivage.</summary>
    Task<DependantsFrais> PourTypeFraisAsync(Guid typeFraisId, CancellationToken ct);

    /// <summary>Tarifs actifs et échéanciers qui se rattachent à une période de frais (RAPPORT.md §100, Phase 1). Informatif : n'interdit jamais l'archivage.</summary>
    Task<DependantsFrais> PourPeriodeFraisAsync(Guid periodeFraisId, CancellationToken ct);

    /// <summary>Usage de TOUS les types de frais de l'établissement en une lecture (RAPPORT.md §100, Phase 1) : pour afficher « 12 tarifs et 340 échéanciers » sur
    /// chaque ligne d'une liste sans une requête par ligne. Un type absent du résultat n'a aucun usage.</summary>
    Task<IReadOnlyDictionary<Guid, DependantsFrais>> UsagesTypesFraisAsync(CancellationToken ct);

    /// <summary>Même chose pour les périodes de frais. Une période absente du résultat n'a aucun usage.</summary>
    Task<IReadOnlyDictionary<Guid, DependantsFrais>> UsagesPeriodesFraisAsync(CancellationToken ct);
}
