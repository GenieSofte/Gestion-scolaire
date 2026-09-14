using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ITypeEvaluationRepository
{
    Task<TypeEvaluation?> ObtenirParIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<TypeEvaluation>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct);
    void Ajouter(TypeEvaluation typeEvaluation);
}
