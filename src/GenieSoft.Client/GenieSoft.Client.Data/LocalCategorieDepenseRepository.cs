using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfCategorieDepenseRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalCategorieDepenseRepository : ICategorieDepenseRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalCategorieDepenseRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<CategorieDepense?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.CategoriesDepense.SingleOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<CategorieDepense>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.CategoriesDepense.Where(c => c.EtablissementId == null || c.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(CategorieDepense categorieDepense) => _contexte.CategoriesDepense.Add(categorieDepense);
}
