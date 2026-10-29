using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IEnseignantRepository
{
    Task<Enseignant?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Enseignant>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    /// <summary>La fiche liée à ce compte (RAPPORT.md §143), ou null.</summary>
    Task<Enseignant?> ObtenirParUtilisateurAsync(Guid utilisateurId, Guid etablissementId, CancellationToken ct);
    void Ajouter(Enseignant enseignant);
}
