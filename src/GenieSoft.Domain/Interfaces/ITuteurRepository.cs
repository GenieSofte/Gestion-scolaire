using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ITuteurRepository
{
    Task<Tuteur?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Tuteur>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Tuteur tuteur);
}
