using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IPresenceRepository
{
    Task<Presence?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Presence>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Presence presence);
}
