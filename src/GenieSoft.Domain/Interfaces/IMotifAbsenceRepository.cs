using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IMotifAbsenceRepository
{
    Task<MotifAbsence?> ObtenirParIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<MotifAbsence>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct);
    void Ajouter(MotifAbsence motifAbsence);
}
