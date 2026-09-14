using MediatR;

namespace GenieSoft.Application.TypesEvaluation.Queries.ObtenirTypesEvaluation;

public sealed record ObtenirTypesEvaluationQuery(Guid? EtablissementId) : IRequest<IReadOnlyList<TypeEvaluationDto>>;
