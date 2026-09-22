using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les évaluations, portée soit par
/// <see cref="ServiceEvaluations"/> (appels HTTP réels) soit par
/// <see cref="ServiceEvaluationsLocal"/> (SQLite local, source de vérité
/// hors-ligne).</summary>
public interface IEvaluationRepository
{
    Task<IReadOnlyList<EvaluationApiDto>> ObtenirEvaluationsAsync(CancellationToken ct);
    Task<Guid> CreerEvaluationAsync(CreerEvaluationApiRequest requete, CancellationToken ct);
    Task ModifierEvaluationAsync(Guid evaluationId, ModifierEvaluationApiRequest requete, CancellationToken ct);
    Task SoumettreEvaluationAsync(Guid evaluationId, CancellationToken ct);
    Task ValiderEvaluationAsync(Guid evaluationId, CancellationToken ct);
}
