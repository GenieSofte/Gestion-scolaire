using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IStatutEnseignantRepository
{
    Task<StatutEnseignant?> ObtenirParIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<StatutEnseignant>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct);
    void Ajouter(StatutEnseignant statutEnseignant);
}
