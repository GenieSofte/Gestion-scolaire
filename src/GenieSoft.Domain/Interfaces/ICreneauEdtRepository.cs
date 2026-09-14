using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ICreneauEdtRepository
{
    Task<CreneauEdt?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<CreneauEdt>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(CreneauEdt creneau);
}
