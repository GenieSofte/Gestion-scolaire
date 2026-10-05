using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfCreneauEdtRepository (Infrastructure) — même contrat.</summary>
public sealed class LocalCreneauEdtRepository : ICreneauEdtRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalCreneauEdtRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<CreneauEdt?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.CreneauxEdt.SingleOrDefaultAsync(c => c.Id == id && c.EtablissementId == etablissementId && !c.EstSupprime, ct);

    public async Task<IReadOnlyList<CreneauEdt>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.CreneauxEdt.Where(c => c.EtablissementId == etablissementId && !c.EstSupprime).ToListAsync(ct);

    public void Ajouter(CreneauEdt creneau) => _contexte.CreneauxEdt.Add(creneau);
}
