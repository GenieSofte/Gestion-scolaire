using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfClasseRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalClasseRepository : IClasseRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalClasseRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Classe?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Classes.SingleOrDefaultAsync(c => c.Id == id && c.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Classe>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Classes.Where(c => c.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Classe classe) => _contexte.Classes.Add(classe);
}
