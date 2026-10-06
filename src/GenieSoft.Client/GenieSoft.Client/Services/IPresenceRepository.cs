using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les présences, portée aujourd'hui
/// par <see cref="ServicePresences"/> (appels HTTP réels) — permet de
/// brancher plus tard un repository local (SQLite) sans changer les
/// ViewModels qui en dépendent.</summary>
public interface IPresenceRepository
{
    Task<IReadOnlyList<PresenceApiDto>> ObtenirPresencesAsync(CancellationToken ct);
    Task<Guid> CreerPresenceAsync(CreerPresenceApiRequest requete, CancellationToken ct);
    Task ModifierPresenceAsync(Guid id, ModifierPresenceApiRequest requete, CancellationToken ct);
    Task JustifierAsync(Guid id, JustifierPresenceApiRequest requete, CancellationToken ct);

    /// <summary>Historique (créations/modifications/justifications) d'une présence, le plus récent d'abord.</summary>
    Task<IReadOnlyList<HistoriquePresenceApiDto>> ObtenirHistoriqueAsync(Guid presenceId, CancellationToken ct);
}
