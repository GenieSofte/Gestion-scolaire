using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfEtablissementCycleActifRepository : IEtablissementCycleActifRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfEtablissementCycleActifRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<EtablissementCycleActif?> ObtenirParCycleAsync(Guid etablissementId, Cycle cycle, CancellationToken ct) =>
        _contexte.EtablissementsCyclesActifs.SingleOrDefaultAsync(e => e.EtablissementId == etablissementId && e.Cycle == cycle, ct);

    public async Task<IReadOnlyList<EtablissementCycleActif>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.EtablissementsCyclesActifs.Where(e => e.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(EtablissementCycleActif etablissementCycleActif) => _contexte.EtablissementsCyclesActifs.Add(etablissementCycleActif);
}
