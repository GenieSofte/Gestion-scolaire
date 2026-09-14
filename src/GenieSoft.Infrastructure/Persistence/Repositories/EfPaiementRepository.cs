using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfPaiementRepository : IPaiementRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfPaiementRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Paiement?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Paiements.SingleOrDefaultAsync(p => p.Id == id && p.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Paiement>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Paiements.Where(p => p.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Paiement paiement) => _contexte.Paiements.Add(paiement);
}
