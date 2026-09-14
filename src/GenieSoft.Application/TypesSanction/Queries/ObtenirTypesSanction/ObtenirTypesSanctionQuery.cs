using MediatR;

namespace GenieSoft.Application.TypesSanction.Queries.ObtenirTypesSanction;

public sealed record ObtenirTypesSanctionQuery(Guid? EtablissementId) : IRequest<IReadOnlyList<TypeSanctionDto>>;
