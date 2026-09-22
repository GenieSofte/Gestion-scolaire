using MediatR;

namespace GenieSoft.Application.SessionsExamen.Queries.ObtenirSessionsExamen;

public sealed record ObtenirSessionsExamenQuery(Guid EtablissementId) : IRequest<IReadOnlyList<SessionExamenDto>>;
