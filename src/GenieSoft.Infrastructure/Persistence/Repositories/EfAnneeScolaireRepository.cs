using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfAnneeScolaireRepository : IAnneeScolaireRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfAnneeScolaireRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<AnneeScolaire?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.AnneesScolaires.SingleOrDefaultAsync(a => a.Id == id && a.EtablissementId == etablissementId && !a.EstSupprime, ct);

    public async Task<IReadOnlyList<AnneeScolaire>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.AnneesScolaires.Where(a => a.EtablissementId == etablissementId && !a.EstSupprime).ToListAsync(ct);

    public void Ajouter(AnneeScolaire anneeScolaire) => _contexte.AnneesScolaires.Add(anneeScolaire);
}
