using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ITypeFiliereRepository
{
    Task<TypeFiliere?> ObtenirParIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<TypeFiliere>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct);
    void Ajouter(TypeFiliere typeFiliere);
}
