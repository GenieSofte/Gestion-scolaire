using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IUtilisateurRepository
{
    Task<Utilisateur?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<Utilisateur?> ObtenirParNomUtilisateurAsync(string nomUtilisateur, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Utilisateur>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Utilisateur utilisateur);
}
