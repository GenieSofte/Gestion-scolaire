using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IHistoriqueScolaireRepository
{
    Task<HistoriqueScolaire?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<HistoriqueScolaire>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(HistoriqueScolaire historiqueScolaire);
}
