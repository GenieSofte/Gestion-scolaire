using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfTypeEvaluationRepository : ITypeEvaluationRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfTypeEvaluationRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<TypeEvaluation?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.TypesEvaluation.SingleOrDefaultAsync(t => t.Id == id && !t.EstSupprime, ct);

    public async Task<IReadOnlyList<TypeEvaluation>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.TypesEvaluation.Where(t => (t.EtablissementId == null || t.EtablissementId == etablissementId) && !t.EstSupprime).ToListAsync(ct);

    public void Ajouter(TypeEvaluation typeEvaluation) => _contexte.TypesEvaluation.Add(typeEvaluation);
}
