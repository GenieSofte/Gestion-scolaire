using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les modes de paiement (Espèces,
/// Chèque, Virement…), portée aujourd'hui par
/// <see cref="ServiceModesPaiement"/> (appel HTTP réel).</summary>
public interface IModePaiementRepository
{
    Task<IReadOnlyList<ModePaiementApiDto>> ObtenirModesPaiementAsync(CancellationToken ct);
    Task<Guid> CreerModePaiementAsync(CreerModePaiementApiRequest requete, CancellationToken ct);
}
