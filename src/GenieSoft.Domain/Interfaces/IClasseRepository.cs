using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IClasseRepository
{
    Task<Classe?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Classe>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Classe classe);
}
