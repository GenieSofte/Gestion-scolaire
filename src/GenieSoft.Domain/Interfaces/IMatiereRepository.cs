using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IMatiereRepository
{
    Task<Matiere?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Matiere>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Matiere matiere);
}
