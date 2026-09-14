using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ITypeFraisRepository
{
    Task<TypeFrais?> ObtenirParIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<TypeFrais>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct);
    void Ajouter(TypeFrais typeFrais);
}
