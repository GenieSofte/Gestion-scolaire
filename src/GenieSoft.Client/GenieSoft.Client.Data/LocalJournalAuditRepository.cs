using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfJournalAuditRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalJournalAuditRepository : IJournalAuditRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalJournalAuditRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public void Ajouter(JournalAudit entree) => _contexte.JournauxAudit.Add(entree);

    public async Task<IReadOnlyList<JournalAudit>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.JournauxAudit
            .Where(j => j.EtablissementId == etablissementId)
            .OrderByDescending(j => j.Horodatage)
            .ToListAsync(ct);
}
