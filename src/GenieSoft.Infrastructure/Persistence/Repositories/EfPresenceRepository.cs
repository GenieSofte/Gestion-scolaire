using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfPresenceRepository : IPresenceRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfPresenceRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Presence?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Presences.SingleOrDefaultAsync(p => p.Id == id && p.EtablissementId == etablissementId && !p.EstSupprime, ct);

    public async Task<IReadOnlyList<Presence>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Presences.Where(p => p.EtablissementId == etablissementId && !p.EstSupprime).ToListAsync(ct);

    public void Ajouter(Presence presence) => _contexte.Presences.Add(presence);
}
