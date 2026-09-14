using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfCoefficientMatiereRepository : ICoefficientMatiereRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfCoefficientMatiereRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<CoefficientMatiere?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.CoefficientsMatiere.SingleOrDefaultAsync(c => c.Id == id && c.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<CoefficientMatiere>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.CoefficientsMatiere.Where(c => c.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(CoefficientMatiere coefficientMatiere) => _contexte.CoefficientsMatiere.Add(coefficientMatiere);
}
