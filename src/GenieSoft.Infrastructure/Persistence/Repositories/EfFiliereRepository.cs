using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfFiliereRepository : IFiliereRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfFiliereRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Filiere?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Filieres.SingleOrDefaultAsync(f => f.Id == id && f.EtablissementId == etablissementId && !f.EstSupprime, ct);

    public async Task<IReadOnlyList<Filiere>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Filieres.Where(f => f.EtablissementId == etablissementId && !f.EstSupprime).ToListAsync(ct);

    public void Ajouter(Filiere filiere) => _contexte.Filieres.Add(filiere);
}
