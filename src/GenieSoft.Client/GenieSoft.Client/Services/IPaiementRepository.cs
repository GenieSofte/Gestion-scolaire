using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les paiements de frais scolaires,
/// portée aujourd'hui par <see cref="ServicePaiements"/> (appel HTTP
/// réel).</summary>
public interface IPaiementRepository
{
    Task<IReadOnlyList<PaiementApiDto>> ObtenirPaiementsAsync(CancellationToken ct);
    Task<Guid> CreerPaiementAsync(CreerPaiementApiRequest requete, CancellationToken ct);
}
