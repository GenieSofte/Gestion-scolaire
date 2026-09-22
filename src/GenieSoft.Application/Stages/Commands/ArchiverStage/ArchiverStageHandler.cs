using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Stages.Commands.ArchiverStage;

public sealed class ArchiverStageHandler : IRequestHandler<ArchiverStageCommand, Unit>
{
    private readonly IStageRepository _stages;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ArchiverStageHandler(IStageRepository stages, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _stages = stages;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ArchiverStageCommand request, CancellationToken ct)
    {
        var stage = await _stages.ObtenirParIdAsync(request.StageId, request.EtablissementId, ct);
        if (stage is null)
            throw new RessourceReferenceeIntrouvableException("stage");

        stage.MarquerSupprime(request.UtilisateurId, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
