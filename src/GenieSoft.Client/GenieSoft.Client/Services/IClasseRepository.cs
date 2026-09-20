using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les classes, portée aujourd'hui par
/// <see cref="ServiceClasses"/> (appels HTTP réels) — permet de brancher plus
/// tard un repository local (SQLite) sans changer les ViewModels qui en
/// dépendent.</summary>
public interface IClasseRepository
{
    Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct);
    Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct);
    Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct);
}
