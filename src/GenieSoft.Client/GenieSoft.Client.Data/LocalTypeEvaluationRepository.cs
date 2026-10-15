using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfTypeEvaluationRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalTypeEvaluationRepository : ITypeEvaluationRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalTypeEvaluationRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<TypeEvaluation?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.TypesEvaluation.SingleOrDefaultAsync(t => t.Id == id && !t.EstSupprime, ct);

    public async Task<IReadOnlyList<TypeEvaluation>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.TypesEvaluation.Where(t => (t.EtablissementId == null || t.EtablissementId == etablissementId) && !t.EstSupprime).ToListAsync(ct);

    public void Ajouter(TypeEvaluation typeEvaluation) => _contexte.TypesEvaluation.Add(typeEvaluation);
}
