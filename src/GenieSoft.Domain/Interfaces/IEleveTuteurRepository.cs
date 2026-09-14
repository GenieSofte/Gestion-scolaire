using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IEleveTuteurRepository
{
    Task<EleveTuteur?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<EleveTuteur>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(EleveTuteur eleveTuteur);
}
