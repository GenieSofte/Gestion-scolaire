using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfCoefficientMatiereRepository (Infrastructure) —
/// même contrat, même comportement.</summary>
public sealed class LocalCoefficientMatiereRepository : ICoefficientMatiereRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalCoefficientMatiereRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<CoefficientMatiere?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.CoefficientsMatiere.SingleOrDefaultAsync(c => c.Id == id && c.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<CoefficientMatiere>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.CoefficientsMatiere.Where(c => c.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(CoefficientMatiere coefficientMatiere) => _contexte.CoefficientsMatiere.Add(coefficientMatiere);
}
