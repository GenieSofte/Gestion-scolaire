using MediatR;

namespace GenieSoft.Application.GabaritsBulletin.Queries.ObtenirGabaritsBulletin;

public sealed record ObtenirGabaritsBulletinQuery(Guid? EtablissementId) : IRequest<IReadOnlyList<GabaritBulletinDto>>;
