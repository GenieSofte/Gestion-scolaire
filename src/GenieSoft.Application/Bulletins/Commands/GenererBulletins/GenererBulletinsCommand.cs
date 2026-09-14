using MediatR;

namespace GenieSoft.Application.Bulletins.Commands.GenererBulletins;

public sealed record GenererBulletinsCommand(Guid EtablissementId, Guid ClasseId, Guid PeriodeId, Guid? GenerePar) : IRequest<Unit>;
