using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfPeriodeEdtRepository : IPeriodeEdtRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfPeriodeEdtRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<PeriodeEdt?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.PeriodesEdt.SingleOrDefaultAsync(p => p.Id == id && p.EtablissementId == etablissementId && !p.EstSupprime, ct);

    public async Task<IReadOnlyList<PeriodeEdt>> ObtenirParClasseAsync(Guid classeId, Guid etablissementId, CancellationToken ct) =>
        (await _contexte.PeriodesEdt.Where(p => p.ClasseId == classeId && p.EtablissementId == etablissementId && !p.EstSupprime).ToListAsync(ct))
            .OrderBy(p => p.DateDebut).ToList();

    public void Ajouter(PeriodeEdt periode) => _contexte.PeriodesEdt.Add(periode);
}
