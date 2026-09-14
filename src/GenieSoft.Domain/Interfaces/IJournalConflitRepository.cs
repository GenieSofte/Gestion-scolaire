using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IJournalConflitRepository
{
    Task<JournalConflit?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<JournalConflit>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(JournalConflit journalConflit);
}
