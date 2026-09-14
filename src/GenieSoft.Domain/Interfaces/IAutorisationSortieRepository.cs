using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IAutorisationSortieRepository
{
    Task<AutorisationSortie?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<AutorisationSortie>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(AutorisationSortie autorisationSortie);
}
