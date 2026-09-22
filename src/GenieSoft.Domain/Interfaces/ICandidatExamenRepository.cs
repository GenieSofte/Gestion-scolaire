using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ICandidatExamenRepository
{
    Task<CandidatExamen?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<CandidatExamen>> ObtenirParSessionAsync(Guid sessionExamenId, Guid etablissementId, CancellationToken ct);
    void Ajouter(CandidatExamen candidatExamen);
}
