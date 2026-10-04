using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IEnseignantMatiereRepository
{
    Task<IReadOnlyList<EnseignantMatiere>> ObtenirParEnseignantAsync(Guid enseignantId, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<EnseignantMatiere>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(EnseignantMatiere enseignantMatiere);
    void Supprimer(EnseignantMatiere enseignantMatiere);
}
