using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfPaiementRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalPaiementRepository : IPaiementRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalPaiementRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Paiement?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Paiements.SingleOrDefaultAsync(p => p.Id == id && p.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Paiement>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Paiements.Where(p => p.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Paiement paiement) => _contexte.Paiements.Add(paiement);
}
