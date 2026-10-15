using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les périodes de frais, portée
/// aujourd'hui par <see cref="ServicePeriodesFrais"/> (appel HTTP réel).</summary>
public interface IPeriodeFraisRepository
{
    Task<IReadOnlyList<PeriodeFraisApiDto>> ObtenirPeriodesFraisAsync(CancellationToken ct);
    Task<Guid> CreerPeriodeFraisAsync(CreerPeriodeFraisApiRequest requete, CancellationToken ct);

    /// <summary>Archive une période de frais personnalisée (2026-10-06, audit dédié) — une période
    /// système ne peut pas être archivée.</summary>
    Task ArchiverPeriodeFraisAsync(Guid id, CancellationToken ct);

    /// <summary>Corrige le libellé d'une période de frais personnalisée (RAPPORT.md §100, Phase 1) ; son code ne change jamais. Opération du poste
    /// (hors ligne) ; aucun point d'accès REST n'existe encore (Phase 2).</summary>
    Task RenommerPeriodeFraisAsync(Guid id, string libelle, CancellationToken ct);

    /// <summary>Annule l'archivage d'une période de frais (RAPPORT.md §100, Phase 1). Les tarifs retirés avec elle ne reviennent pas.</summary>
    Task RestaurerPeriodeFraisAsync(Guid id, CancellationToken ct);
}
