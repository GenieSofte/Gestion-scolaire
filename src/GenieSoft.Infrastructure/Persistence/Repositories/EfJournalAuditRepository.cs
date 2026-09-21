using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfJournalAuditRepository : IJournalAuditRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfJournalAuditRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public void Ajouter(JournalAudit entree) => _contexte.JournauxAudit.Add(entree);

    public async Task<IReadOnlyList<JournalAudit>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.JournauxAudit
            .Where(j => j.EtablissementId == etablissementId)
            .OrderByDescending(j => j.Horodatage)
            .ToListAsync(ct);
}
