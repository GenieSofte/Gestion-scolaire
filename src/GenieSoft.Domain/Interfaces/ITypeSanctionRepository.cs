using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ITypeSanctionRepository
{
    Task<TypeSanction?> ObtenirParIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<TypeSanction>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct);
    void Ajouter(TypeSanction typeSanction);
}
