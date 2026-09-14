using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IAppareilRepository
{
    Task<Appareil?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Appareil>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Appareil appareil);
}
