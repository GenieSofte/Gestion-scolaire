using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfStatutEleveRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalStatutEleveRepository : IStatutEleveRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalStatutEleveRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<StatutEleve?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.StatutsEleves.SingleOrDefaultAsync(s => s.Id == id && !s.EstSupprime, ct);

    public async Task<IReadOnlyList<StatutEleve>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.StatutsEleves
            .Where(s => (s.EtablissementId == null || s.EtablissementId == etablissementId) && !s.EstSupprime)
            .ToListAsync(ct);

    public void Ajouter(StatutEleve statutEleve) => _contexte.StatutsEleves.Add(statutEleve);
}
