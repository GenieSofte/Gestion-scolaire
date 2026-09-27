using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfFiliereRepository (Infrastructure) — même contrat.</summary>
public sealed class LocalFiliereRepository : IFiliereRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalFiliereRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Filiere?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Filieres.SingleOrDefaultAsync(f => f.Id == id && f.EtablissementId == etablissementId && !f.EstSupprime, ct);

    public async Task<IReadOnlyList<Filiere>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Filieres.Where(f => f.EtablissementId == etablissementId && !f.EstSupprime).ToListAsync(ct);

    public void Ajouter(Filiere filiere) => _contexte.Filieres.Add(filiere);
}
