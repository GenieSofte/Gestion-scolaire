using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfTypeFraisRepository : ITypeFraisRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfTypeFraisRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<TypeFrais?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.TypesFrais.SingleOrDefaultAsync(t => t.Id == id, ct);

    public async Task<IReadOnlyList<TypeFrais>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.TypesFrais.Where(t => t.EtablissementId == null || t.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(TypeFrais typeFrais) => _contexte.TypesFrais.Add(typeFrais);
}
