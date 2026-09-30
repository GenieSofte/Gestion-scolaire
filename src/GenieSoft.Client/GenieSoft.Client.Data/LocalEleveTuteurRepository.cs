using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfEleveTuteurRepository (Infrastructure) —
/// même contrat, même comportement.</summary>
public sealed class LocalEleveTuteurRepository : IEleveTuteurRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalEleveTuteurRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<EleveTuteur?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.ElevesTuteurs.SingleOrDefaultAsync(e => e.Id == id && e.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<EleveTuteur>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.ElevesTuteurs.Where(e => e.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(EleveTuteur eleveTuteur) => _contexte.ElevesTuteurs.Add(eleveTuteur);
}
