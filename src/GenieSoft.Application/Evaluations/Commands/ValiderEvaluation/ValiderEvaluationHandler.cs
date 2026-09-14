using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Evaluations.Commands.ValiderEvaluation;

public sealed class ValiderEvaluationHandler : IRequestHandler<ValiderEvaluationCommand, Unit>
{
    private readonly IEvaluationRepository _evaluations;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ValiderEvaluationHandler(IEvaluationRepository evaluations, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _evaluations = evaluations;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ValiderEvaluationCommand request, CancellationToken ct)
    {
        var evaluation = await _evaluations.ObtenirParIdAsync(request.EvaluationId, request.EtablissementId, ct);
        if (evaluation is null)
            throw new RessourceReferenceeIntrouvableException("évaluation");

        evaluation.Valider(request.ValidePar, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
