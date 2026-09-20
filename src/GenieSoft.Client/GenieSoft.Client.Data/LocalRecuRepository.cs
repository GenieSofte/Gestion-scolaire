using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfRecuRepository (Infrastructure) — même contrat, même comportement. Composé uniquement en interne par ServicePaiementsLocal : aucune façade Client.Services publique n'existe pour Recu dans ce lot (aucun écran ne lit de reçu).</summary>
public sealed class LocalRecuRepository : IRecuRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalRecuRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Recu?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Recus.SingleOrDefaultAsync(r => r.Id == id && r.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Recu>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Recus.Where(r => r.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Recu recu) => _contexte.Recus.Add(recu);
}
