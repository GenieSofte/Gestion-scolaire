using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfPeriodeNotationRepository : IPeriodeNotationRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfPeriodeNotationRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<PeriodeNotation?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.PeriodesNotation.SingleOrDefaultAsync(p => p.Id == id && p.EtablissementId == etablissementId && !p.EstSupprime, ct);

    public async Task<IReadOnlyList<PeriodeNotation>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.PeriodesNotation.Where(p => p.EtablissementId == etablissementId && !p.EstSupprime).ToListAsync(ct);

    public void Ajouter(PeriodeNotation periodeNotation) => _contexte.PeriodesNotation.Add(periodeNotation);
}
