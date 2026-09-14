using MediatR;

namespace GenieSoft.Application.BaremesNotation.Queries.ObtenirBaremesNotation;

public sealed record ObtenirBaremesNotationQuery(Guid? EtablissementId) : IRequest<IReadOnlyList<BaremeNotationDto>>;
