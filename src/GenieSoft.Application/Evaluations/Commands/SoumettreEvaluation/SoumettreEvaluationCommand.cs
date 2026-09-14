using MediatR;

namespace GenieSoft.Application.Evaluations.Commands.SoumettreEvaluation;

public sealed record SoumettreEvaluationCommand(Guid EtablissementId, Guid EvaluationId, Guid SoumisPar) : IRequest<Unit>;
