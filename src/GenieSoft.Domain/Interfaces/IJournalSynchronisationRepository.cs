using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IJournalSynchronisationRepository
{
    Task<JournalSynchronisation?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<JournalSynchronisation>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(JournalSynchronisation journalSynchronisation);
}
