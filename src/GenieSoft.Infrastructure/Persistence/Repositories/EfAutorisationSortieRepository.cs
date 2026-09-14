using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfAutorisationSortieRepository : IAutorisationSortieRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfAutorisationSortieRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<AutorisationSortie?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.AutorisationsSortie.SingleOrDefaultAsync(a => a.Id == id && a.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<AutorisationSortie>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.AutorisationsSortie.Where(a => a.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(AutorisationSortie autorisationSortie) => _contexte.AutorisationsSortie.Add(autorisationSortie);
}
