using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfDocumentGenereRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalDocumentGenereRepository : IDocumentGenereRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalDocumentGenereRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<DocumentGenere?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.DocumentsGeneres.SingleOrDefaultAsync(d => d.Id == id && d.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<DocumentGenere>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.DocumentsGeneres.Where(d => d.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(DocumentGenere document) => _contexte.DocumentsGeneres.Add(document);

    public void Supprimer(DocumentGenere document) => _contexte.DocumentsGeneres.Remove(document);
}
