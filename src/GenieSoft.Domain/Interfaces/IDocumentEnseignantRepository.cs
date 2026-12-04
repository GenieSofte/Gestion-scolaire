using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IDocumentEnseignantRepository
{
    Task<DocumentEnseignant?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<DocumentEnseignant?> ObtenirParTypeAsync(Guid enseignantId, string type, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<DocumentEnseignant>> ObtenirParEnseignantAsync(Guid enseignantId, Guid etablissementId, CancellationToken ct);
    /// <summary>Travail 13c : octets occupés par les documents de l'école (quota).</summary>
    Task<long> TailleTotaleAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(DocumentEnseignant document);
    void Supprimer(DocumentEnseignant document);
}
