using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ICategorieDepenseRepository
{
    Task<CategorieDepense?> ObtenirParIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<CategorieDepense>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct);
    void Ajouter(CategorieDepense categorieDepense);
}
