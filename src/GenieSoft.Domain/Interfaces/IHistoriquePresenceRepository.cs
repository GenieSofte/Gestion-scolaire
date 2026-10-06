using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IHistoriquePresenceRepository
{
    Task<IReadOnlyList<HistoriquePresence>> ObtenirParPresenceAsync(Guid presenceId, Guid etablissementId, CancellationToken ct);
    void Ajouter(HistoriquePresence historique);
}
