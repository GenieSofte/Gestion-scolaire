using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfTypeFiliereRepository : ITypeFiliereRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfTypeFiliereRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<TypeFiliere?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.TypesFilieres.SingleOrDefaultAsync(t => t.Id == id, ct);

    public async Task<IReadOnlyList<TypeFiliere>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.TypesFilieres.Where(t => t.EtablissementId == null || t.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(TypeFiliere typeFiliere) => _contexte.TypesFilieres.Add(typeFiliere);
}
