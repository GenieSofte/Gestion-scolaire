using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfModePaiementRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalModePaiementRepository : IModePaiementRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalModePaiementRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<ModePaiement?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.ModesPaiement.SingleOrDefaultAsync(m => m.Id == id, ct);

    public async Task<IReadOnlyList<ModePaiement>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.ModesPaiement.Where(m => m.EtablissementId == null || m.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(ModePaiement modePaiement) => _contexte.ModesPaiement.Add(modePaiement);
}
