using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfDecisionConseilClasseRepository : IDecisionConseilClasseRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfDecisionConseilClasseRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<DecisionConseilClasse>> ObtenirParClassePeriodeAsync(Guid etablissementId, Guid classeId, Guid periodeId, CancellationToken ct) =>
        await _contexte.DecisionsConseilClasse.AsNoTracking()
            .Where(d => d.EtablissementId == etablissementId && d.ClasseId == classeId && d.PeriodeId == periodeId && !d.EstSupprime)
            .ToListAsync(ct);
}
