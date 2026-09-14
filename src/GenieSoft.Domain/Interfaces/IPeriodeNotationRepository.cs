using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IPeriodeNotationRepository
{
    Task<PeriodeNotation?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<PeriodeNotation>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(PeriodeNotation periodeNotation);
}
