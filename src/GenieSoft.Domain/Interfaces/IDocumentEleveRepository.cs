using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IDocumentEleveRepository
{
    Task<DocumentEleve?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<DocumentEleve>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(DocumentEleve documentEleve);
}
