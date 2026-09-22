using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ISessionExamenRepository
{
    Task<SessionExamen?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<SessionExamen>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(SessionExamen sessionExamen);
}
