using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfDepenseRepository : IDepenseRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfDepenseRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Depense?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Depenses.SingleOrDefaultAsync(d => d.Id == id && d.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Depense>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Depenses.Where(d => d.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Depense depense) => _contexte.Depenses.Add(depense);
}
