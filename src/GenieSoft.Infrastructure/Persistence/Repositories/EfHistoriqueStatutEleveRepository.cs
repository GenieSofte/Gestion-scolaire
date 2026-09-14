using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfHistoriqueStatutEleveRepository : IHistoriqueStatutEleveRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfHistoriqueStatutEleveRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<HistoriqueStatutEleve>> ObtenirTousAsync(Guid eleveId, Guid etablissementId, CancellationToken ct) =>
        await _contexte.HistoriquesStatutsEleves
            .Where(h => h.EleveId == eleveId && h.EtablissementId == etablissementId)
            .OrderBy(h => h.DateCreation)
            .ToListAsync(ct);

    public void Ajouter(HistoriqueStatutEleve historiqueStatutEleve) => _contexte.HistoriquesStatutsEleves.Add(historiqueStatutEleve);
}
