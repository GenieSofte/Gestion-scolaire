using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.Evaluations.Queries.ObtenirEvaluations;

public sealed record EvaluationDto(
    Guid Id, Guid PeriodeId, Guid ClasseId, Guid MatiereId, Guid EnseignantId, Guid TypeEvaluationId,
    string Nom, DateTime DateEvaluation, decimal? NoteMaximale, decimal? Coefficient, StatutEvaluation Statut);
