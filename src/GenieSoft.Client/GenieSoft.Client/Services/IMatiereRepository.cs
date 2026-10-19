using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les matières, portée aujourd'hui
/// par <see cref="ServiceMatieres"/> (appels HTTP réels) — permet de brancher
/// plus tard un repository local (SQLite) sans changer les ViewModels qui en
/// dépendent.</summary>
public interface IMatiereRepository
{
    Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct);
    Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct);
    Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct);
    Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct);
    Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct);
}
