using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfJournalSynchronisationRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalJournalSynchronisationRepository : IJournalSynchronisationRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalJournalSynchronisationRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<JournalSynchronisation?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.JournauxSynchronisation.SingleOrDefaultAsync(j => j.Id == id && j.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<JournalSynchronisation>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.JournauxSynchronisation.Where(j => j.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(JournalSynchronisation journalSynchronisation) => _contexte.JournauxSynchronisation.Add(journalSynchronisation);
}
