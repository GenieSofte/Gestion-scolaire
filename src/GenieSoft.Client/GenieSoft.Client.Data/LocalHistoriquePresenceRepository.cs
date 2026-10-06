using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfHistoriquePresenceRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalHistoriquePresenceRepository : IHistoriquePresenceRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalHistoriquePresenceRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<HistoriquePresence>> ObtenirParPresenceAsync(Guid presenceId, Guid etablissementId, CancellationToken ct) =>
        await _contexte.HistoriquesPresence
            .Where(h => h.PresenceId == presenceId && h.EtablissementId == etablissementId && !h.EstSupprime)
            .OrderByDescending(h => h.DateAction)
            .ToListAsync(ct);

    public void Ajouter(HistoriquePresence historique) => _contexte.HistoriquesPresence.Add(historique);
}
