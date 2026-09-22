using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IJournalAuditRepository
{
    void Ajouter(JournalAudit entree);

    Task<IReadOnlyList<JournalAudit>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
}
