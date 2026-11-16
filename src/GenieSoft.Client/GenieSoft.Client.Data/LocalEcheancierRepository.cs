using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfEcheancierRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalEcheancierRepository : IEcheancierRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalEcheancierRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Echeancier?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Echeanciers.SingleOrDefaultAsync(e => e.Id == id && e.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Echeancier>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Echeanciers.Where(e => e.EtablissementId == etablissementId).ToListAsync(ct);

    public async Task<IReadOnlyList<Echeancier>> ObtenirParEleveAsync(Guid eleveId, Guid etablissementId, CancellationToken ct) =>
        await _contexte.Echeanciers.Where(e => e.EleveId == eleveId && e.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Echeancier echeancier) => _contexte.Echeanciers.Add(echeancier);
}
