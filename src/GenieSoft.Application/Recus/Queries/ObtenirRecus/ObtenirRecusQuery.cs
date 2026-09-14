using MediatR;

namespace GenieSoft.Application.Recus.Queries.ObtenirRecus;

public sealed record ObtenirRecusQuery(Guid EtablissementId) : IRequest<IReadOnlyList<RecuDto>>;
