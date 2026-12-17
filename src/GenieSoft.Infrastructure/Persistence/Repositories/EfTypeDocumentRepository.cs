using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfTypeDocumentRepository : ITypeDocumentRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfTypeDocumentRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<TypeDocument?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.TypesDocument.SingleOrDefaultAsync(t => t.Id == id, ct);

    public async Task<IReadOnlyList<TypeDocument>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.TypesDocument.Where(t => !t.EstSupprime && (t.EtablissementId == null || t.EtablissementId == etablissementId)).ToListAsync(ct);

    public void Ajouter(TypeDocument typeDocument) => _contexte.TypesDocument.Add(typeDocument);
}
