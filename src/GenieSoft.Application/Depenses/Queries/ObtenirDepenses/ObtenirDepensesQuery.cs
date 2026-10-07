using MediatR;

namespace GenieSoft.Application.Depenses.Queries.ObtenirDepenses;

public sealed record ObtenirDepensesQuery(Guid EtablissementId) : IRequest<IReadOnlyList<DepenseDto>>;
