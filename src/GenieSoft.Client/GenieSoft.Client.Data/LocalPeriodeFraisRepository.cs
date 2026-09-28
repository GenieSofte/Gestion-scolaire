using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfPeriodeFraisRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalPeriodeFraisRepository : IPeriodeFraisRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalPeriodeFraisRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<PeriodeFrais?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.PeriodesFrais.SingleOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<PeriodeFrais>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.PeriodesFrais.Where(p => p.EtablissementId == null || p.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(PeriodeFrais periodeFrais) => _contexte.PeriodesFrais.Add(periodeFrais);
}
