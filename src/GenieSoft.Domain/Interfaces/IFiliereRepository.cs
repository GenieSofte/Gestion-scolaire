using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IFiliereRepository
{
    Task<Filiere?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Filiere>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Filiere filiere);
}
