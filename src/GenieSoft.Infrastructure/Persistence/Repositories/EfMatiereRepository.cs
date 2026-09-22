using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfMatiereRepository : IMatiereRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfMatiereRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Matiere?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Matieres.SingleOrDefaultAsync(m => m.Id == id && m.EtablissementId == etablissementId && !m.EstSupprime, ct);

    public async Task<IReadOnlyList<Matiere>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Matieres.Where(m => m.EtablissementId == etablissementId && !m.EstSupprime).ToListAsync(ct);

    public void Ajouter(Matiere matiere) => _contexte.Matieres.Add(matiere);
}
