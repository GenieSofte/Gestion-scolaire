using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfJournalConflitRepository : IJournalConflitRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfJournalConflitRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<JournalConflit?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.JournauxConflit.SingleOrDefaultAsync(c => c.Id == id && c.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<JournalConflit>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.JournauxConflit.Where(c => c.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(JournalConflit journalConflit) => _contexte.JournauxConflit.Add(journalConflit);
}
