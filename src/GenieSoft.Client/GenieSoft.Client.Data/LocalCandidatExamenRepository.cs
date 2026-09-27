using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfCandidatExamenRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalCandidatExamenRepository : ICandidatExamenRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalCandidatExamenRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<CandidatExamen?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.CandidatsExamen.SingleOrDefaultAsync(c => c.Id == id && c.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<CandidatExamen>> ObtenirParSessionAsync(Guid sessionExamenId, Guid etablissementId, CancellationToken ct) =>
        await _contexte.CandidatsExamen.Where(c => c.SessionExamenId == sessionExamenId && c.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(CandidatExamen candidatExamen) => _contexte.CandidatsExamen.Add(candidatExamen);
}
