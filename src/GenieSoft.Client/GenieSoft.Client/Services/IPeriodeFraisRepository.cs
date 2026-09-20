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
}
