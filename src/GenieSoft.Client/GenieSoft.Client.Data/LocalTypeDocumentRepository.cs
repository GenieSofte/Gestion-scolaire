using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfTypeDocumentRepository (Infrastructure) —
/// même contrat, même comportement (y compris le filtre système + établissement
/// courant sur <see cref="ObtenirTousAsync"/>).</summary>
public sealed class LocalTypeDocumentRepository : ITypeDocumentRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalTypeDocumentRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<TypeDocument?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.TypesDocument.SingleOrDefaultAsync(t => t.Id == id, ct);

    public async Task<IReadOnlyList<TypeDocument>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.TypesDocument.Where(t => !t.EstSupprime && (t.EtablissementId == null || t.EtablissementId == etablissementId)).ToListAsync(ct);

    public void Ajouter(TypeDocument typeDocument) => _contexte.TypesDocument.Add(typeDocument);
}
