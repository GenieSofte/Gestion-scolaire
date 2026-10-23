using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Domain.Bulletins;

namespace GenieSoft.Client.Services;

/// <summary>Gestion des modèles de bulletin de l'école (RAPPORT.md §119) : dupliquer un modèle fourni par GénieSchool, le modifier,
/// choisir le modèle par défaut, en retirer un, et affecter un modèle à un niveau. Séparée de la lecture
/// (<see cref="IGabaritBulletinRepository"/>) : la gestion ne se fait que sur le poste (SQLite local, synchronisé comme le reste),
/// il n'y a pas d'équivalent HTTP.</summary>
public interface IModelesBulletinRepository
{
    /// <summary>Copie un modèle (fourni ou propre à l'école) en modèle de l'école, version 1, sous <paramref name="nom"/>.</summary>
    /// <returns>L'identifiant de la copie.</returns>
    Task<Guid> DupliquerAsync(Guid gabaritId, string nom, CancellationToken ct);

    /// <summary>Modifie un modèle de l'école. Si des bulletins l'ont déjà utilisé, ils gardent la version qui les a produits : une
    /// nouvelle version est alors créée (l'ancienne est archivée), le niveau qui l'utilise suit la nouvelle.</summary>
    /// <returns>L'identifiant de la version désormais en service.</returns>
    Task<Guid> ModifierAsync(Guid gabaritId, string nom, DefinitionModeleBulletin definition, CancellationToken ct);

    /// <summary>Fait de ce modèle de l'école le modèle par défaut (les niveaux sans modèle propre l'utilisent).</summary>
    Task DefinirParDefautAsync(Guid gabaritId, CancellationToken ct);

    /// <summary>Retire un modèle de l'école des choix proposés ; refusé tant qu'un niveau l'utilise.</summary>
    Task ArchiverAsync(Guid gabaritId, CancellationToken ct);

    /// <summary>Affecte le modèle de la famille <paramref name="familleId"/> à un niveau ; null : retour au modèle par défaut.</summary>
    Task AffecterAuNiveauAsync(Guid niveauClasseId, Guid? familleId, CancellationToken ct);
}
