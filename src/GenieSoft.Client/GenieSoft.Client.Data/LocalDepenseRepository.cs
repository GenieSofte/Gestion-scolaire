using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfDepenseRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalDepenseRepository : IDepenseRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalDepenseRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Depense?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Depenses.SingleOrDefaultAsync(d => d.Id == id && d.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Depense>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Depenses.Where(d => d.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Depense depense) => _contexte.Depenses.Add(depense);
}
