using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ISyntheseFinanciereEleveRepository
{
    Task<IReadOnlyList<SyntheseFinanciereEleve>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(SyntheseFinanciereEleve syntheseFinanciereEleve);
}
