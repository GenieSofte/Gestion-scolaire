using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ISanctionRepository
{
    Task<Sanction?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Sanction>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Sanction sanction);
}
