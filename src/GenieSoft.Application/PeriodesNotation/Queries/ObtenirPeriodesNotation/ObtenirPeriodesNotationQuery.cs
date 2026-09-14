using MediatR;

namespace GenieSoft.Application.PeriodesNotation.Queries.ObtenirPeriodesNotation;

public sealed record ObtenirPeriodesNotationQuery(Guid EtablissementId) : IRequest<IReadOnlyList<PeriodeNotationDto>>;
