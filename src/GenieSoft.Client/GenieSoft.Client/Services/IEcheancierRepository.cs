using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les échéanciers de paiement,
/// portée aujourd'hui par <see cref="ServiceEcheanciers"/> (appel HTTP
/// réel).</summary>
public interface IEcheancierRepository
{
    Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct);
    Task<Guid> CreerEcheancierAsync(CreerEcheancierApiRequest requete, CancellationToken ct);
}
