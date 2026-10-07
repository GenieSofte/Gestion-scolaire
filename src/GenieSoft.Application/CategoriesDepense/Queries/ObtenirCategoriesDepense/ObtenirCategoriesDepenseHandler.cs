using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.CategoriesDepense.Queries.ObtenirCategoriesDepense;

public sealed class ObtenirCategoriesDepenseHandler : IRequestHandler<ObtenirCategoriesDepenseQuery, IReadOnlyList<CategorieDepenseDto>>
{
    private readonly ICategorieDepenseRepository _categories;

    public ObtenirCategoriesDepenseHandler(ICategorieDepenseRepository categories) => _categories = categories;

    public async Task<IReadOnlyList<CategorieDepenseDto>> Handle(ObtenirCategoriesDepenseQuery request, CancellationToken ct)
    {
        var categories = await _categories.ObtenirTousAsync(request.EtablissementId, ct);
        return categories.Select(c => new CategorieDepenseDto(c.Id, c.Nom, c.Systeme, c.EtablissementId, c.EstSupprime)).ToList();
    }
}
