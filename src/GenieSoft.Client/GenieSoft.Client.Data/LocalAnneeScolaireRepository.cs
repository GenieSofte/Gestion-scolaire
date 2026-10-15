using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfAnneeScolaireRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalAnneeScolaireRepository : IAnneeScolaireRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalAnneeScolaireRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<AnneeScolaire?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.AnneesScolaires.SingleOrDefaultAsync(a => a.Id == id && a.EtablissementId == etablissementId && !a.EstSupprime, ct);

    public async Task<IReadOnlyList<AnneeScolaire>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.AnneesScolaires.Where(a => a.EtablissementId == etablissementId && !a.EstSupprime).ToListAsync(ct);

    public void Ajouter(AnneeScolaire anneeScolaire) => _contexte.AnneesScolaires.Add(anneeScolaire);
}
