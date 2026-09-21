using MediatR;

namespace GenieSoft.Application.TypesEvaluation.Commands.ModifierTypeEvaluation;

public sealed record ModifierTypeEvaluationCommand(Guid EtablissementId, Guid TypeEvaluationId, string Code, string Libelle) : IRequest<Unit>;
