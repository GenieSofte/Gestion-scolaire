using MediatR;

namespace GenieSoft.Application.Evaluations.Commands.ModifierEvaluation;

public sealed record ModifierEvaluationCommand(
    Guid EtablissementId, Guid EvaluationId, string Nom, DateTime DateEvaluation, decimal? NoteMaximale, decimal? Coefficient)
    : IRequest<Unit>;
