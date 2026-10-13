using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Appareils.Commands.ChangerStatutLicenceAppareil;

public sealed class ChangerStatutLicenceAppareilHandler : IRequestHandler<ChangerStatutLicenceAppareilCommand, Unit>
{
    private readonly IAppareilRepository _appareils;
    private readonly IUnitOfWork _uow;

    public ChangerStatutLicenceAppareilHandler(IAppareilRepository appareils, IUnitOfWork uow)
    {
        _appareils = appareils;
        _uow = uow;
    }

    public async Task<Unit> Handle(ChangerStatutLicenceAppareilCommand request, CancellationToken ct)
    {
        var appareil = await _appareils.ObtenirParIdAsync(request.AppareilId, request.EtablissementId, ct);
        if (appareil is null)
            throw new RessourceReferenceeIntrouvableException("appareil");

        var maintenant = DateTime.UtcNow;
        if (request.Autoriser)
        {
            appareil.Valider(maintenant);
        }
        else
        {
            appareil.Refuser(maintenant);
        }

        await _uow.EnregistrerAsync(ct);
        return Unit.Value;
    }
}
