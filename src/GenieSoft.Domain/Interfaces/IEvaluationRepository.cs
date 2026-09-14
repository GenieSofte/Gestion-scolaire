using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IEvaluationRepository
{
    Task<Evaluation?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Evaluation>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Evaluation evaluation);
}
