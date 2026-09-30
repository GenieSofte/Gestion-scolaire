using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfTuteurRepository (Infrastructure) —
/// même contrat, même comportement.</summary>
public sealed class LocalTuteurRepository : ITuteurRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalTuteurRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Tuteur?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Tuteurs.SingleOrDefaultAsync(t => t.Id == id && t.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Tuteur>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Tuteurs.Where(t => t.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Tuteur tuteur) => _contexte.Tuteurs.Add(tuteur);
}
