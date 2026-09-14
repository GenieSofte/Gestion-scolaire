using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfRecuRepository : IRecuRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfRecuRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Recu?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Recus.SingleOrDefaultAsync(r => r.Id == id && r.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Recu>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Recus.Where(r => r.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Recu recu) => _contexte.Recus.Add(recu);
}
