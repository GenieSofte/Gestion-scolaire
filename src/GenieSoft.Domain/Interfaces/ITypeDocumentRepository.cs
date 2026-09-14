using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ITypeDocumentRepository
{
    Task<TypeDocument?> ObtenirParIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<TypeDocument>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct);
    void Ajouter(TypeDocument typeDocument);
}
