using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IEnseignantRepository
{
    Task<Enseignant?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Enseignant>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Enseignant enseignant);
}
