using MediatR;

namespace GenieSoft.Application.TypesFilieres.Queries.ObtenirTypesFilieres;

public sealed record ObtenirTypesFilieresQuery(Guid? EtablissementId) : IRequest<IReadOnlyList<TypeFiliereDto>>;
