using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Bulletins.Commands.PublierBulletin;

public sealed class PublierBulletinHandler : IRequestHandler<PublierBulletinCommand, Unit>
{
    private readonly IBulletinRepository _bulletins;
    private readonly ISyntheseBulletinRepository _synthesesBulletin;
    private readonly IUnitOfWork _uow;

    public PublierBulletinHandler(IBulletinRepository bulletins, ISyntheseBulletinRepository synthesesBulletin, IUnitOfWork uow)
    {
        _bulletins = bulletins;
        _synthesesBulletin = synthesesBulletin;
        _uow = uow;
    }

    public async Task<Unit> Handle(PublierBulletinCommand request, CancellationToken ct)
    {
        var bulletin = await _bulletins.ObtenirParIdAsync(request.BulletinId, request.EtablissementId, ct);
        if (bulletin is null)
            throw new RessourceReferenceeIntrouvableException("bulletin");

        var maintenant = DateTime.UtcNow;
        bulletin.Publier(maintenant);

        var syntheseBulletin = (await _synthesesBulletin.ObtenirTousAsync(request.EtablissementId, ct))
            .SingleOrDefault(s => s.BulletinId == bulletin.Id);
        syntheseBulletin?.RenseignerDecision(request.CommentaireDirection, request.Decision, maintenant);

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
