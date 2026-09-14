using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfDocumentEleveRepository : IDocumentEleveRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfDocumentEleveRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<DocumentEleve?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.DocumentsEleve.SingleOrDefaultAsync(d => d.Id == id && d.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<DocumentEleve>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.DocumentsEleve.Where(d => d.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(DocumentEleve documentEleve) => _contexte.DocumentsEleve.Add(documentEleve);
}
