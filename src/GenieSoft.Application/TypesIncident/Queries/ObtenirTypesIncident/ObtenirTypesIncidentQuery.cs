using MediatR;

namespace GenieSoft.Application.TypesIncident.Queries.ObtenirTypesIncident;

public sealed record ObtenirTypesIncidentQuery(Guid? EtablissementId) : IRequest<IReadOnlyList<TypeIncidentDto>>;
