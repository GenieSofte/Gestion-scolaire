using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Statut d'une évaluation. L'ordre DOIT rester identique à
/// GenieSoft.Domain.Enums.StatutEvaluation (vérifié : Brouillon, Soumise, Validee).</summary>
public enum StatutEvaluationApi
{
    Brouillon,
    Soumise,
    Validee,
}

/// <summary>Une évaluation telle que renvoyée par GET /api/evaluations (voir GenieSoft.Api.Controllers.EvaluationsController).</summary>
public sealed record EvaluationApiDto(
    Guid Id, Guid PeriodeId, Guid ClasseId, Guid MatiereId, Guid EnseignantId, Guid TypeEvaluationId,
    string Nom, DateTime DateEvaluation, decimal? NoteMaximale, decimal? Coefficient, StatutEvaluationApi Statut);

/// <summary>Corps de la requête de création d'une évaluation (voir CreerEvaluationRequeteApi côté serveur).</summary>
public sealed record CreerEvaluationApiRequest(
    Guid PeriodeId, Guid ClasseId, Guid MatiereId, Guid EnseignantId, Guid TypeEvaluationId,
    string Nom, DateTime DateEvaluation, decimal? NoteMaximale, decimal? Coefficient);

/// <summary>Abstraction des opérations sur les évaluations — création uniquement dans ce lot (pas de soumission/validation).</summary>
public interface IEvaluationRepository
{
    Task<IReadOnlyList<EvaluationApiDto>> ObtenirEvaluationsAsync(CancellationToken ct);
    Task<Guid> CreerEvaluationAsync(CreerEvaluationApiRequest requete, CancellationToken ct);
}
