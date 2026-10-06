using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfPresenceRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalPresenceRepository : IPresenceRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalPresenceRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Presence?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Presences.SingleOrDefaultAsync(p => p.Id == id && p.EtablissementId == etablissementId && !p.EstSupprime, ct);

    public async Task<IReadOnlyList<Presence>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Presences.Where(p => p.EtablissementId == etablissementId && !p.EstSupprime).ToListAsync(ct);

    public void Ajouter(Presence presence) => _contexte.Presences.Add(presence);
}
