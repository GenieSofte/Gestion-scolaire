using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfEcheancierRepository : IEcheancierRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfEcheancierRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Echeancier?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Echeanciers.SingleOrDefaultAsync(e => e.Id == id && e.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Echeancier>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Echeanciers.Where(e => e.EtablissementId == etablissementId).ToListAsync(ct);

    public async Task<IReadOnlyList<Echeancier>> ObtenirParEleveAsync(Guid eleveId, Guid etablissementId, CancellationToken ct) =>
        await _contexte.Echeanciers.Where(e => e.EleveId == eleveId && e.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Echeancier echeancier) => _contexte.Echeanciers.Add(echeancier);
}
