using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfSanctionRepository : ISanctionRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfSanctionRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Sanction?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Sanctions.SingleOrDefaultAsync(s => s.Id == id && s.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Sanction>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Sanctions.Where(s => s.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Sanction sanction) => _contexte.Sanctions.Add(sanction);
}
