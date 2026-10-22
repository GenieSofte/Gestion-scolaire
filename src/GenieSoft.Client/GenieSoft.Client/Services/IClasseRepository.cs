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

    /// <summary>Archive (supprime logiquement) une classe (Point 7.5 de l'audit, mécanisme
    /// transverse Archiver/Réactiver).</summary>
    Task ArchiverClasseAsync(Guid classeId, CancellationToken ct);

    /// <summary>Annule l'archivage d'une classe.</summary>
    Task ReactiverClasseAsync(Guid classeId, CancellationToken ct);

    /// <summary>Duplique la structure de classes (et leurs affectations titulaires) d'une
    /// année scolaire source vers une année scolaire cible, déjà existante (Point 7.4 de
    /// l'audit) — renvoie les identifiants des classes effectivement créées.</summary>
    Task<IReadOnlyList<Guid>> DupliquerAnneeAsync(Guid anneeSourceId, Guid anneeCibleId, CancellationToken ct);
}
