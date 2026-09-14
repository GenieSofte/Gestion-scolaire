using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfBaremeNotationRepository : IBaremeNotationRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfBaremeNotationRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<BaremeNotation?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.BaremesNotation.SingleOrDefaultAsync(b => b.Id == id, ct);

    public async Task<IReadOnlyList<BaremeNotation>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.BaremesNotation.Where(b => b.EtablissementId == null || b.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(BaremeNotation baremeNotation) => _contexte.BaremesNotation.Add(baremeNotation);
}
