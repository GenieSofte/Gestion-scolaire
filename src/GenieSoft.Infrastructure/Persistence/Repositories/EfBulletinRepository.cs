using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfBulletinRepository : IBulletinRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfBulletinRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Bulletin?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Bulletins.SingleOrDefaultAsync(b => b.Id == id && b.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Bulletin>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Bulletins.Where(b => b.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Bulletin bulletin) => _contexte.Bulletins.Add(bulletin);
}
