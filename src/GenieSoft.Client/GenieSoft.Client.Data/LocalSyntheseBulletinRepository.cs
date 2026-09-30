using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfSyntheseBulletinRepository (Infrastructure) —
/// même contrat, même comportement.</summary>
public sealed class LocalSyntheseBulletinRepository : ISyntheseBulletinRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalSyntheseBulletinRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<SyntheseBulletin>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.SynthesesBulletin.Where(s => s.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(SyntheseBulletin syntheseBulletin) => _contexte.SynthesesBulletin.Add(syntheseBulletin);
}
