using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfEvaluationRepository : IEvaluationRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfEvaluationRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Evaluation?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Evaluations.SingleOrDefaultAsync(e => e.Id == id && e.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Evaluation>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Evaluations.Where(e => e.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Evaluation evaluation) => _contexte.Evaluations.Add(evaluation);
}
