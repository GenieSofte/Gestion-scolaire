using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IDepenseRepository
{
    Task<Depense?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Depense>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Depense depense);
}
