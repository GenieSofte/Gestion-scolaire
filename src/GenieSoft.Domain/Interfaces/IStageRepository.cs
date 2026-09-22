using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IStageRepository
{
    Task<Stage?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Stage>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Stage stage);
}
