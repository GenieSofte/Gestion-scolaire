using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IUtilisateurRoleRepository
{
    Task<IReadOnlyList<UtilisateurRole>> ObtenirParUtilisateurAsync(Guid utilisateurId, CancellationToken ct);
    void Ajouter(UtilisateurRole utilisateurRole);
    void Retirer(UtilisateurRole utilisateurRole);
}
