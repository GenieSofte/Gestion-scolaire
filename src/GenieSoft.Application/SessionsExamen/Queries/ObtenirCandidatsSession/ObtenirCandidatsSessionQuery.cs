using MediatR;

namespace GenieSoft.Application.SessionsExamen.Queries.ObtenirCandidatsSession;

public sealed record ObtenirCandidatsSessionQuery(Guid EtablissementId, Guid SessionExamenId) : IRequest<IReadOnlyList<CandidatExamenDto>>;
