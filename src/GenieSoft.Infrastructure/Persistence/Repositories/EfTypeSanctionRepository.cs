using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfTypeSanctionRepository : ITypeSanctionRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfTypeSanctionRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<TypeSanction?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.TypesSanction.SingleOrDefaultAsync(t => t.Id == id, ct);

    public async Task<IReadOnlyList<TypeSanction>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.TypesSanction.Where(t => t.EtablissementId == null || t.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(TypeSanction typeSanction) => _contexte.TypesSanction.Add(typeSanction);
}
