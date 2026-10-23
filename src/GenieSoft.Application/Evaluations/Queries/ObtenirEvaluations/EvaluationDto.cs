using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.Evaluations.Queries.ObtenirEvaluations;

/// <summary><paramref name="Annulee"/> : l'évaluation reste visible mais ne compte plus (RAPPORT.md §120), son motif est <paramref name="MotifAnnulation"/>.</summary>
public sealed record EvaluationDto(
    Guid Id, Guid PeriodeId, Guid ClasseId, Guid MatiereId, Guid EnseignantId, Guid TypeEvaluationId,
    string Nom, DateTime DateEvaluation, decimal? NoteMaximale, decimal? Coefficient, StatutEvaluation Statut,
    bool Annulee = false, string? MotifAnnulation = null);
