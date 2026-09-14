using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Sanctions.Commands.ChangerStatutSanction;

public sealed class ChangerStatutSanctionHandler : IRequestHandler<ChangerStatutSanctionCommand, Unit>
{
    private readonly ISanctionRepository _sanctions;
    private readonly IUnitOfWork _uow;

    public ChangerStatutSanctionHandler(ISanctionRepository sanctions, IUnitOfWork uow)
    {
        _sanctions = sanctions;
        _uow = uow;
    }

    public async Task<Unit> Handle(ChangerStatutSanctionCommand request, CancellationToken ct)
    {
        var sanction = await _sanctions.ObtenirParIdAsync(request.SanctionId, request.EtablissementId, ct);
        if (sanction is null)
            throw new RessourceReferenceeIntrouvableException("sanction");

        sanction.ChangerStatut(request.NouveauStatut, DateTime.UtcNow, request.ValidePar, request.MotifAnnulation);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
