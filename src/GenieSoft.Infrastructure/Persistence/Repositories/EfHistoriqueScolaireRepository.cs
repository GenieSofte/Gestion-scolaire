using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfHistoriqueScolaireRepository : IHistoriqueScolaireRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfHistoriqueScolaireRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<HistoriqueScolaire?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.HistoriquesScolaires.SingleOrDefaultAsync(h => h.Id == id && h.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<HistoriqueScolaire>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.HistoriquesScolaires.Where(h => h.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(HistoriqueScolaire historiqueScolaire) => _contexte.HistoriquesScolaires.Add(historiqueScolaire);
}
