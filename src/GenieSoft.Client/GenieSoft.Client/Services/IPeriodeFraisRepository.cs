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
}
