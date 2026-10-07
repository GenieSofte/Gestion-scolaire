using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IDocumentGenereRepository
{
    Task<DocumentGenere?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<DocumentGenere>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(DocumentGenere document);
    void Supprimer(DocumentGenere document);
}
