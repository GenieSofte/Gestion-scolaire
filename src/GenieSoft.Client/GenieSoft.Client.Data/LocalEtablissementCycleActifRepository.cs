using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfEtablissementCycleActifRepository (Infrastructure) — même contrat.</summary>
public sealed class LocalEtablissementCycleActifRepository : IEtablissementCycleActifRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalEtablissementCycleActifRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<EtablissementCycleActif?> ObtenirParCycleAsync(Guid etablissementId, Cycle cycle, CancellationToken ct) =>
        _contexte.EtablissementsCyclesActifs.SingleOrDefaultAsync(e => e.EtablissementId == etablissementId && e.Cycle == cycle, ct);

    public async Task<IReadOnlyList<EtablissementCycleActif>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.EtablissementsCyclesActifs.Where(e => e.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(EtablissementCycleActif etablissementCycleActif) => _contexte.EtablissementsCyclesActifs.Add(etablissementCycleActif);
}
