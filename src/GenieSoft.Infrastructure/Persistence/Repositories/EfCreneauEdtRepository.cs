using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfCreneauEdtRepository : ICreneauEdtRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfCreneauEdtRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<CreneauEdt?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.CreneauxEdt.SingleOrDefaultAsync(c => c.Id == id && c.EtablissementId == etablissementId && !c.EstSupprime, ct);

    public async Task<IReadOnlyList<CreneauEdt>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.CreneauxEdt.Where(c => c.EtablissementId == etablissementId && !c.EstSupprime).ToListAsync(ct);

    public void Ajouter(CreneauEdt creneau) => _contexte.CreneauxEdt.Add(creneau);
}
