using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.AlertesAbsence.Commands.ChangerStatutAlerteAbsence;

public sealed class ChangerStatutAlerteAbsenceHandler : IRequestHandler<ChangerStatutAlerteAbsenceCommand, Unit>
{
    private readonly IAlerteAbsenceRepository _alertes;
    private readonly IUnitOfWork _uow;

    public ChangerStatutAlerteAbsenceHandler(IAlerteAbsenceRepository alertes, IUnitOfWork uow)
    {
        _alertes = alertes;
        _uow = uow;
    }

    public async Task<Unit> Handle(ChangerStatutAlerteAbsenceCommand request, CancellationToken ct)
    {
        var alerte = await _alertes.ObtenirParIdAsync(request.AlerteId, request.EtablissementId, ct);
        if (alerte is null)
            throw new RessourceReferenceeIntrouvableException("alerte d'absence");

        alerte.ChangerStatut(request.NouveauStatut, DateTime.UtcNow);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
