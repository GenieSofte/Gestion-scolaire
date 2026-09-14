using MediatR;

namespace GenieSoft.Application.StatutsEleves.Queries.ObtenirStatutsEleves;

public sealed record ObtenirStatutsElevesQuery(Guid? EtablissementId) : IRequest<IReadOnlyList<StatutEleveDto>>;
