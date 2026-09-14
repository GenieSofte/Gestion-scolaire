using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IAffectationEnseignantRepository
{
    Task<AffectationEnseignant?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<AffectationEnseignant>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(AffectationEnseignant affectationEnseignant);
}
