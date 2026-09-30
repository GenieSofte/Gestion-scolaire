using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfBulletinRepository (Infrastructure) —
/// même contrat, même comportement.</summary>
public sealed class LocalBulletinRepository : IBulletinRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalBulletinRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Bulletin?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Bulletins.SingleOrDefaultAsync(b => b.Id == id && b.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Bulletin>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Bulletins.Where(b => b.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Bulletin bulletin) => _contexte.Bulletins.Add(bulletin);
}
