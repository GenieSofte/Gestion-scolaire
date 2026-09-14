using MediatR;

namespace GenieSoft.Application.TypesFrais.Queries.ObtenirTypesFrais;

public sealed record ObtenirTypesFraisQuery(Guid? EtablissementId) : IRequest<IReadOnlyList<TypeFraisDto>>;
