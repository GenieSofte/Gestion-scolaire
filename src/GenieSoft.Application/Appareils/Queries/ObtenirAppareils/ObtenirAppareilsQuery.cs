using MediatR;

namespace GenieSoft.Application.Appareils.Queries.ObtenirAppareils;

public sealed record ObtenirAppareilsQuery(Guid EtablissementId) : IRequest<IReadOnlyList<AppareilDto>>;
