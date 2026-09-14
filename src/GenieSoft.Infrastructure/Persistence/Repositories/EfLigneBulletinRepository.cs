using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfLigneBulletinRepository : ILigneBulletinRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfLigneBulletinRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<LigneBulletin>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.LignesBulletin.Where(l => l.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(LigneBulletin ligneBulletin) => _contexte.LignesBulletin.Add(ligneBulletin);
}
