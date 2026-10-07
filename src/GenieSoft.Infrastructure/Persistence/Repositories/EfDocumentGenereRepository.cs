using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfDocumentGenereRepository : IDocumentGenereRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfDocumentGenereRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<DocumentGenere?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.DocumentsGeneres.SingleOrDefaultAsync(d => d.Id == id && d.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<DocumentGenere>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.DocumentsGeneres.Where(d => d.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(DocumentGenere document) => _contexte.DocumentsGeneres.Add(document);

    public void Supprimer(DocumentGenere document) => _contexte.DocumentsGeneres.Remove(document);
}
