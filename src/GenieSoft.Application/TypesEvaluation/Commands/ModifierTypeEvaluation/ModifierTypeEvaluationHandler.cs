using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.TypesEvaluation.Commands.ModifierTypeEvaluation;

public sealed class ModifierTypeEvaluationHandler : IRequestHandler<ModifierTypeEvaluationCommand, Unit>
{
    private readonly ITypeEvaluationRepository _typesEvaluation;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierTypeEvaluationHandler(ITypeEvaluationRepository typesEvaluation, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _typesEvaluation = typesEvaluation;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierTypeEvaluationCommand request, CancellationToken ct)
    {
        var typeEvaluation = await _typesEvaluation.ObtenirParIdAsync(request.TypeEvaluationId, ct);
        if (typeEvaluation is null || typeEvaluation.EtablissementId != request.EtablissementId)
            throw new RessourceReferenceeIntrouvableException("type_evaluation");

        typeEvaluation.Modifier(request.Code, request.Libelle, _horloge.Maintenant);
        if (request.Categorie is { } categorie)
            typeEvaluation.DefinirCategorie(categorie, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
