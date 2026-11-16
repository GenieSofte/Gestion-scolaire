using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IEcheancierRepository
{
    Task<Echeancier?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Echeancier>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Echeancier>> ObtenirParEleveAsync(Guid eleveId, Guid etablissementId, CancellationToken ct);
    void Ajouter(Echeancier echeancier);
}
