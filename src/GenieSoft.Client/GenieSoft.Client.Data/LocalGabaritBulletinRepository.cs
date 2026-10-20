using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfGabaritBulletinRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalGabaritBulletinRepository : IGabaritBulletinRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalGabaritBulletinRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<GabaritBulletin?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.GabaritsBulletin.SingleOrDefaultAsync(g => g.Id == id, ct);

    public async Task<IReadOnlyList<GabaritBulletin>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.GabaritsBulletin.Where(g => g.EtablissementId == null || g.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(GabaritBulletin gabaritBulletin) => _contexte.GabaritsBulletin.Add(gabaritBulletin);
}
