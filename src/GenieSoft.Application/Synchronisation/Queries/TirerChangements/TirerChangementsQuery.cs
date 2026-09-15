using GenieSoft.Contracts.Synchronisation;
using MediatR;

namespace GenieSoft.Application.Synchronisation.Queries.TirerChangements;

public sealed record TirerChangementsQuery(Guid EtablissementId, long Curseur) : IRequest<TirerChangementsReponseDto>;
