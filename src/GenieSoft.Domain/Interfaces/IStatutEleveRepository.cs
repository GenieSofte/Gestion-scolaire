using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IStatutEleveRepository
{
    Task<StatutEleve?> ObtenirParIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<StatutEleve>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct);
    void Ajouter(StatutEleve statutEleve);
}
