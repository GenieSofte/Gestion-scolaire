using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Stages.Commands.ReactiverStage;

/// <summary>Annule un archivage de stage (Point 9.1 de l'audit, mécanisme transverse
/// Archiver/Réactiver) — symétrique d'<see cref="GenieSoft.Application.Stages.Commands.ArchiverStage.ArchiverStageHandler"/>,
/// réutilise la même permission "stage.archiver" (même convention que ReactiverMatiere/
/// ReactiverClasse : aucun rôle ne détient de permission "stage.reactiver" séparée).
/// Jusqu'ici l'archivage d'un stage était une suppression logique définitive en pratique —
/// le socle EntiteBase.Restaurer existait déjà mais n'était câblé à aucun niveau.</summary>
public sealed class ReactiverStageHandler : IRequestHandler<ReactiverStageCommand, Unit>
{
    private readonly IStageRepository _stages;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ReactiverStageHandler(IStageRepository stages, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _stages = stages;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ReactiverStageCommand request, CancellationToken ct)
    {
        var stage = await _stages.ObtenirParIdAsync(request.StageId, request.EtablissementId, ct);
        if (stage is null)
            throw new RessourceReferenceeIntrouvableException("stage");

        stage.Restaurer(_horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
