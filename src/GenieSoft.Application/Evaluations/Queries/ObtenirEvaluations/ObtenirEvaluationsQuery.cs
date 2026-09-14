using MediatR;

namespace GenieSoft.Application.Evaluations.Queries.ObtenirEvaluations;

public sealed record ObtenirEvaluationsQuery(Guid EtablissementId) : IRequest<IReadOnlyList<EvaluationDto>>;
