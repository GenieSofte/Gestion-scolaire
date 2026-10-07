using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les modes de paiement (Espèces,
/// Chèque, Virement…), portée soit par <see cref="ServiceModesPaiement"/>
/// (appel HTTP réel) soit par <see cref="ServiceModesPaiementLocal"/>
/// (SQLite local, source de vérité hors-ligne).</summary>
public interface IModePaiementRepository
{
    Task<IReadOnlyList<ModePaiementApiDto>> ObtenirModesPaiementAsync(CancellationToken ct);
    Task<Guid> CreerModePaiementAsync(CreerModePaiementApiRequest requete, CancellationToken ct);
    Task ArchiverModePaiementAsync(Guid id, CancellationToken ct);
}
