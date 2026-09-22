using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Stages.Commands.ModifierStage;

public sealed class ModifierStageHandler : IRequestHandler<ModifierStageCommand, Unit>
{
    private readonly IStageRepository _stages;
    private readonly IEnseignantRepository _enseignants;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierStageHandler(IStageRepository stages, IEnseignantRepository enseignants, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _stages = stages;
        _enseignants = enseignants;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierStageCommand request, CancellationToken ct)
    {
        var stage = await _stages.ObtenirParIdAsync(request.StageId, request.EtablissementId, ct);
        if (stage is null)
            throw new RessourceReferenceeIntrouvableException("stage");

        var enseignant = await _enseignants.ObtenirParIdAsync(request.EnseignantTuteurId, request.EtablissementId, ct);
        if (enseignant is null)
            throw new RessourceReferenceeIntrouvableException("tuteur pédagogique");

        stage.Modifier(
            request.NomEntreprise, request.AdresseEntreprise, request.ThemeStage, request.EnseignantTuteurId,
            request.NomMaitreStage, request.TelephoneMaitreStage, request.EmailMaitreStage,
            request.DateDebut, request.DateFin, request.NoteFinale, request.Appreciation, _horloge.Maintenant);

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
