using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfLigneBulletinRepository (Infrastructure) —
/// même contrat, même comportement.</summary>
public sealed class LocalLigneBulletinRepository : ILigneBulletinRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalLigneBulletinRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<LigneBulletin>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.LignesBulletin.Where(l => l.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(LigneBulletin ligneBulletin) => _contexte.LignesBulletin.Add(ligneBulletin);
}
