using MediatR;

namespace GenieSoft.Application.Bulletins.Commands.PublierBulletin;

public sealed record PublierBulletinCommand(Guid EtablissementId, Guid BulletinId, string? CommentaireDirection, string? Decision) : IRequest<Unit>;
