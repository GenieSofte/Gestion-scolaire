using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IBulletinRepository
{
    Task<Bulletin?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Bulletin>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Bulletin bulletin);
}
