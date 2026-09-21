using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les niveaux de classe, portée
/// aujourd'hui par <see cref="ServiceNiveauxClasses"/> (appel HTTP réel) —
/// permet de brancher plus tard un repository local (SQLite) sans changer les
/// ViewModels qui en dépendent.</summary>
public interface INiveauClasseRepository
{
    Task<IReadOnlyList<NiveauClasseApiDto>> ObtenirNiveauxClassesAsync(CancellationToken ct);

    Task<Guid> CreerNiveauClasseAsync(CreerNiveauClasseApiRequest requete, CancellationToken ct);

    Task ModifierNiveauClasseAsync(Guid niveauClasseId, ModifierNiveauClasseApiRequest requete, CancellationToken ct);

    Task ArchiverNiveauClasseAsync(Guid niveauClasseId, CancellationToken ct);
}
