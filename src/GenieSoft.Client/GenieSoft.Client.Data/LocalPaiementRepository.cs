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

    // Somme faite en mémoire : SQLite ne traduit pas Sum sur un decimal ; un échéancier n'a que quelques paiements.
    public async Task<decimal> SommeValideParEcheancierAsync(Guid echeancierId, Guid etablissementId, CancellationToken ct) =>
        (await _contexte.Paiements
            .Where(p => p.EcheancierId == echeancierId && p.EtablissementId == etablissementId && !p.EstSupprime
                        && (p.RecuId == null || !_contexte.Recus.Any(r => r.Id == p.RecuId && r.Annule)))
            .Select(p => p.Montant)
            .ToListAsync(ct)).Sum();

    public async Task<decimal> SommeRembourseeParEleveAsync(Guid eleveId, Guid etablissementId, CancellationToken ct) =>
        (await _contexte.Remboursements.Where(r => r.EleveId == eleveId && r.EtablissementId == etablissementId && !r.EstSupprime)
            .Select(r => r.Montant).ToListAsync(ct)).Sum();

    public void Ajouter(Paiement paiement) => _contexte.Paiements.Add(paiement);
}
