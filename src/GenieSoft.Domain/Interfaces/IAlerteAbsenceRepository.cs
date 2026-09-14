using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IAlerteAbsenceRepository
{
    Task<AlerteAbsence?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<AlerteAbsence>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(AlerteAbsence alerteAbsence);
}
