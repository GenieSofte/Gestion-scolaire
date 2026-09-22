using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfNiveauClasseRepository : INiveauClasseRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfNiveauClasseRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<NiveauClasse?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.NiveauxClasses.SingleOrDefaultAsync(n => n.Id == id && n.EtablissementId == etablissementId && !n.EstSupprime, ct);

    public async Task<IReadOnlyList<NiveauClasse>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.NiveauxClasses.Where(n => n.EtablissementId == etablissementId && !n.EstSupprime).ToListAsync(ct);

    public void Ajouter(NiveauClasse niveauClasse) => _contexte.NiveauxClasses.Add(niveauClasse);
}
