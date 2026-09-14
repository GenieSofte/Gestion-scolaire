using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IGabaritBulletinRepository
{
    Task<GabaritBulletin?> ObtenirParIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<GabaritBulletin>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct);
    void Ajouter(GabaritBulletin gabaritBulletin);
}
