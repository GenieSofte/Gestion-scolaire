using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les évaluations, portée
/// aujourd'hui par <see cref="ServiceEvaluations"/> (appels HTTP réels) —
/// permet de brancher plus tard un repository local (SQLite) sans changer
/// les ViewModels qui en dépendent.</summary>
public interface IEvaluationRepository
{
    Task<IReadOnlyList<EvaluationApiDto>> ObtenirEvaluationsAsync(CancellationToken ct);
    Task<Guid> CreerEvaluationAsync(CreerEvaluationApiRequest requete, CancellationToken ct);
    Task ModifierEvaluationAsync(Guid evaluationId, ModifierEvaluationApiRequest requete, CancellationToken ct);
    Task SoumettreEvaluationAsync(Guid evaluationId, CancellationToken ct);
    Task ValiderEvaluationAsync(Guid evaluationId, CancellationToken ct);
}
