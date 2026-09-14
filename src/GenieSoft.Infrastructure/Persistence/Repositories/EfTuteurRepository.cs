using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfTuteurRepository : ITuteurRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfTuteurRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Tuteur?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Tuteurs.SingleOrDefaultAsync(t => t.Id == id && t.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Tuteur>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Tuteurs.Where(t => t.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Tuteur tuteur) => _contexte.Tuteurs.Add(tuteur);
}
