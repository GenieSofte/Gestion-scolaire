using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IAnneeScolaireRepository
{
    Task<AnneeScolaire?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<AnneeScolaire>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(AnneeScolaire anneeScolaire);
}
