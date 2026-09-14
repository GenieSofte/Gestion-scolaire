using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfEleveTuteurRepository : IEleveTuteurRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfEleveTuteurRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<EleveTuteur?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.ElevesTuteurs.SingleOrDefaultAsync(e => e.Id == id && e.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<EleveTuteur>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.ElevesTuteurs.Where(e => e.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(EleveTuteur eleveTuteur) => _contexte.ElevesTuteurs.Add(eleveTuteur);
}
