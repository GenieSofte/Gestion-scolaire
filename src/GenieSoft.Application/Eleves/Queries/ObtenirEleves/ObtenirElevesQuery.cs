using MediatR;

namespace GenieSoft.Application.Eleves.Queries.ObtenirEleves;

public sealed record ObtenirElevesQuery(Guid EtablissementId) : IRequest<IReadOnlyList<EleveDto>>;
