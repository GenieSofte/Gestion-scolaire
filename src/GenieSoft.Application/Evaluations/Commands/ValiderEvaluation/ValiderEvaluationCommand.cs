using MediatR;

namespace GenieSoft.Application.Evaluations.Commands.ValiderEvaluation;

public sealed record ValiderEvaluationCommand(Guid EtablissementId, Guid EvaluationId, Guid ValidePar) : IRequest<Unit>;
