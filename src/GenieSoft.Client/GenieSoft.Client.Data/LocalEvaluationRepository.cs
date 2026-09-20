using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfEvaluationRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalEvaluationRepository : IEvaluationRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalEvaluationRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Evaluation?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Evaluations.SingleOrDefaultAsync(e => e.Id == id && e.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Evaluation>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Evaluations.Where(e => e.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Evaluation evaluation) => _contexte.Evaluations.Add(evaluation);
}
