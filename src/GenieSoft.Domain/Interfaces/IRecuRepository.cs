using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IRecuRepository
{
    Task<Recu?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Recu>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Recu recu);
}
