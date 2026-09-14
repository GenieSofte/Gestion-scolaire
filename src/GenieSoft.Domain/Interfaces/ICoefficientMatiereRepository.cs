using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ICoefficientMatiereRepository
{
    Task<CoefficientMatiere?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<CoefficientMatiere>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(CoefficientMatiere coefficientMatiere);
}
