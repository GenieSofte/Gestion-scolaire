using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfHistoriquePresenceRepository : IHistoriquePresenceRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfHistoriquePresenceRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<HistoriquePresence>> ObtenirParPresenceAsync(Guid presenceId, Guid etablissementId, CancellationToken ct) =>
        await _contexte.HistoriquesPresence
            .Where(h => h.PresenceId == presenceId && h.EtablissementId == etablissementId && !h.EstSupprime)
            .OrderByDescending(h => h.DateAction)
            .ToListAsync(ct);

    public void Ajouter(HistoriquePresence historique) => _contexte.HistoriquesPresence.Add(historique);
}
