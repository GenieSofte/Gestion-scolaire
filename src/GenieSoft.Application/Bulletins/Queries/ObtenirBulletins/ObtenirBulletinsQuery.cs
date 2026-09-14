using MediatR;

namespace GenieSoft.Application.Bulletins.Queries.ObtenirBulletins;

public sealed record ObtenirBulletinsQuery(Guid EtablissementId, Guid? ClasseId, Guid? PeriodeId, Guid? EleveId) : IRequest<IReadOnlyList<BulletinDto>>;
