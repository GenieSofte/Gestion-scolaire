using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Evaluations.Commands.SoumettreEvaluation;

public sealed class SoumettreEvaluationHandler : IRequestHandler<SoumettreEvaluationCommand, Unit>
{
    private readonly IEvaluationRepository _evaluations;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public SoumettreEvaluationHandler(IEvaluationRepository evaluations, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _evaluations = evaluations;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(SoumettreEvaluationCommand request, CancellationToken ct)
    {
        var evaluation = await _evaluations.ObtenirParIdAsync(request.EvaluationId, request.EtablissementId, ct);
        if (evaluation is null)
            throw new RessourceReferenceeIntrouvableException("évaluation");

        evaluation.Soumettre(request.SoumisPar, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
