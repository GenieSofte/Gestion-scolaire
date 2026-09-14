using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.GabaritsBulletin.Commands.CreerGabaritBulletin;

public sealed class CreerGabaritBulletinHandler : IRequestHandler<CreerGabaritBulletinCommand, Guid>
{
    private readonly IGabaritBulletinRepository _gabarits;
    private readonly IUnitOfWork _uow;

    public CreerGabaritBulletinHandler(IGabaritBulletinRepository gabarits, IUnitOfWork uow)
    {
        _gabarits = gabarits;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerGabaritBulletinCommand request, CancellationToken ct)
    {
        var gabarit = new GabaritBulletin(
            request.Nom, request.EnteteHtml, request.PiedPageHtml, request.ConfigurationMisePage,
            request.ParDefaut, request.Systeme, request.EtablissementId, request.ValidationAvantPublication);

        _gabarits.Ajouter(gabarit);
        await _uow.EnregistrerAsync(ct);

        return gabarit.Id;
    }
}
