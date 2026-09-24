using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfTypeFraisRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalTypeFraisRepository : ITypeFraisRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalTypeFraisRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<TypeFrais?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.TypesFrais.SingleOrDefaultAsync(t => t.Id == id, ct);

    public async Task<IReadOnlyList<TypeFrais>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.TypesFrais.Where(t => t.EtablissementId == null || t.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(TypeFrais typeFrais) => _contexte.TypesFrais.Add(typeFrais);
}
