using MediatR;

namespace GenieSoft.Application.Evaluations.Commands.CreerEvaluation;

public sealed record CreerEvaluationCommand(
    Guid EtablissementId,
    Guid PeriodeId,
    Guid ClasseId,
    Guid MatiereId,
    Guid EnseignantId,
    Guid TypeEvaluationId,
    string Nom,
    DateTime DateEvaluation,
    decimal? NoteMaximale,
    decimal? Coefficient) : IRequest<Guid>;
