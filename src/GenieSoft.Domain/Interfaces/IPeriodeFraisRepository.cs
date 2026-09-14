using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IPeriodeFraisRepository
{
    Task<PeriodeFrais?> ObtenirParIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<PeriodeFrais>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct);
    void Ajouter(PeriodeFrais periodeFrais);
}
