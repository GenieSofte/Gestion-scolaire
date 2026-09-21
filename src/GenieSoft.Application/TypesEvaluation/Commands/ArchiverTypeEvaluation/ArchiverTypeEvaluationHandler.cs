using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.TypesEvaluation.Commands.ArchiverTypeEvaluation;

public sealed class ArchiverTypeEvaluationHandler : IRequestHandler<ArchiverTypeEvaluationCommand, Unit>
{
    private readonly ITypeEvaluationRepository _typesEvaluation;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ArchiverTypeEvaluationHandler(ITypeEvaluationRepository typesEvaluation, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _typesEvaluation = typesEvaluation;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ArchiverTypeEvaluationCommand request, CancellationToken ct)
    {
        // Un type système a EtablissementId==null, qui ne peut jamais égaler
        // request.EtablissementId : cette vérification d'appartenance exclut
        // donc déjà les types système, sans garde supplémentaire nécessaire.
        var typeEvaluation = await _typesEvaluation.ObtenirParIdAsync(request.TypeEvaluationId, ct);
        if (typeEvaluation is null || typeEvaluation.EtablissementId != request.EtablissementId)
            throw new RessourceReferenceeIntrouvableException("type_evaluation");

        typeEvaluation.MarquerSupprime(request.UtilisateurId, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
