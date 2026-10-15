using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfPeriodeNotationRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalPeriodeNotationRepository : IPeriodeNotationRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalPeriodeNotationRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<PeriodeNotation?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.PeriodesNotation.SingleOrDefaultAsync(p => p.Id == id && p.EtablissementId == etablissementId && !p.EstSupprime, ct);

    public async Task<IReadOnlyList<PeriodeNotation>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.PeriodesNotation.Where(p => p.EtablissementId == etablissementId && !p.EstSupprime).ToListAsync(ct);

    public void Ajouter(PeriodeNotation periodeNotation) => _contexte.PeriodesNotation.Add(periodeNotation);
}
