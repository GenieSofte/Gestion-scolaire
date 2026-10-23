using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.TypesEvaluation.Queries.ObtenirTypesEvaluation;

public sealed class ObtenirTypesEvaluationHandler : IRequestHandler<ObtenirTypesEvaluationQuery, IReadOnlyList<TypeEvaluationDto>>
{
    private readonly ITypeEvaluationRepository _typesEvaluation;

    public ObtenirTypesEvaluationHandler(ITypeEvaluationRepository typesEvaluation) => _typesEvaluation = typesEvaluation;

    public async Task<IReadOnlyList<TypeEvaluationDto>> Handle(ObtenirTypesEvaluationQuery request, CancellationToken ct)
    {
        var types = await _typesEvaluation.ObtenirTousAsync(request.EtablissementId, ct);
        return types
            .Select(t => new TypeEvaluationDto(t.Id, t.Code, t.Libelle, t.Systeme, t.Categorie))
            .ToList();
    }
}
