using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfSyntheseBulletinRepository : ISyntheseBulletinRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfSyntheseBulletinRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<SyntheseBulletin>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.SynthesesBulletin.Where(s => s.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(SyntheseBulletin syntheseBulletin) => _contexte.SynthesesBulletin.Add(syntheseBulletin);
}
