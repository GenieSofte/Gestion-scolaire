using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Evaluations.Commands.ModifierEvaluation;

public sealed class ModifierEvaluationHandler : IRequestHandler<ModifierEvaluationCommand, Unit>
{
    private readonly IEvaluationRepository _evaluations;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierEvaluationHandler(IEvaluationRepository evaluations, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _evaluations = evaluations;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierEvaluationCommand request, CancellationToken ct)
    {
        var evaluation = await _evaluations.ObtenirParIdAsync(request.EvaluationId, request.EtablissementId, ct);
        if (evaluation is null)
            throw new RessourceReferenceeIntrouvableException("évaluation");

        evaluation.Modifier(request.Nom, request.DateEvaluation, request.NoteMaximale, request.Coefficient, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
