using MediatR;

namespace GenieSoft.Application.Presences.Queries.ObtenirPresences;

public sealed record ObtenirPresencesQuery(Guid EtablissementId) : IRequest<IReadOnlyList<PresenceDto>>;
