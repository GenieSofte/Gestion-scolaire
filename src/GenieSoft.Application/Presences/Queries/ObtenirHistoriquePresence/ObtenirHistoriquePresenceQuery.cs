using MediatR;

namespace GenieSoft.Application.Presences.Queries.ObtenirHistoriquePresence;

public sealed record ObtenirHistoriquePresenceQuery(Guid EtablissementId, Guid PresenceId) : IRequest<IReadOnlyList<HistoriquePresenceDto>>;
