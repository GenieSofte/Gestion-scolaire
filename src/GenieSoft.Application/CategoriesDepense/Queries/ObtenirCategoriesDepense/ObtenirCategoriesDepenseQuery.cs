using MediatR;

namespace GenieSoft.Application.CategoriesDepense.Queries.ObtenirCategoriesDepense;

public sealed record ObtenirCategoriesDepenseQuery(Guid? EtablissementId) : IRequest<IReadOnlyList<CategorieDepenseDto>>;
