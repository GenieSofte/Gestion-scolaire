using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IEleveRepository
{
    Task<Eleve?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Eleve>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Eleve eleve);
}
