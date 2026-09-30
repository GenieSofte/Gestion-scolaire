using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfDocumentEleveRepository (Infrastructure) —
/// même contrat, même comportement.</summary>
public sealed class LocalDocumentEleveRepository : IDocumentEleveRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalDocumentEleveRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<DocumentEleve?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.DocumentsEleve.SingleOrDefaultAsync(d => d.Id == id && d.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<DocumentEleve>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.DocumentsEleve.Where(d => d.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(DocumentEleve documentEleve) => _contexte.DocumentsEleve.Add(documentEleve);
}
