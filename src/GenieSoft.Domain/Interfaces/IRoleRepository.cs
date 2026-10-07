using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IRoleRepository
{
    Task<Role?> ObtenirParIdAsync(Guid id, CancellationToken ct);
    Task<Role?> ObtenirParCodeSystemeAsync(string code, CancellationToken ct);

    /// <summary>Rôles utilisables par cet établissement : tous les rôles système (ex. Administrateur,
    /// Enseignant, Secrétariat, Comptable, Vie scolaire) plus les rôles personnalisés propres à cet
    /// établissement (aucun n'existe encore — <see cref="Role.Systeme"/> le permettra sans migration
    /// de schéma le jour où ce besoin apparaît réellement).</summary>
    Task<IReadOnlyList<Role>> ObtenirDisponiblesAsync(Guid etablissementId, CancellationToken ct);

    void Ajouter(Role role);
}
