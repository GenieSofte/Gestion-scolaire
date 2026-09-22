using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les bulletins, portée aujourd'hui
/// par <see cref="ServiceBulletins"/> (appels HTTP réels) — permet de
/// brancher plus tard un repository local (SQLite) sans changer les
/// ViewModels qui en dépendent.</summary>
public interface IBulletinRepository
{
    Task<IReadOnlyList<BulletinApiDto>> ObtenirBulletinsAsync(Guid? classeId, Guid? periodeId, Guid? eleveId, CancellationToken ct);
    Task GenererBulletinsAsync(Guid classeId, Guid periodeId, CancellationToken ct);
    Task PublierBulletinAsync(Guid bulletinId, string? commentaireDirection, string? decision, CancellationToken ct);
}
