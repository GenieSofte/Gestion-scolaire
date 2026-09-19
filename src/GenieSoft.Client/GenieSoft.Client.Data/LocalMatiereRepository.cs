using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfMatiereRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalMatiereRepository : IMatiereRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalMatiereRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Matiere?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Matieres.SingleOrDefaultAsync(m => m.Id == id && m.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Matiere>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Matieres.Where(m => m.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Matiere matiere) => _contexte.Matieres.Add(matiere);
}
