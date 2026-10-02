using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfStatutEleveRepository : IStatutEleveRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfStatutEleveRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<StatutEleve?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.StatutsEleves.SingleOrDefaultAsync(s => s.Id == id && !s.EstSupprime, ct);

    public async Task<IReadOnlyList<StatutEleve>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.StatutsEleves
            .Where(s => (s.EtablissementId == null || s.EtablissementId == etablissementId) && !s.EstSupprime)
            .ToListAsync(ct);

    public void Ajouter(StatutEleve statutEleve) => _contexte.StatutsEleves.Add(statutEleve);
}
