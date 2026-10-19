using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les stages, portée aujourd'hui
/// par <see cref="ServiceStages"/> (appels HTTP réels) — permet de brancher
/// plus tard un repository local (SQLite) sans changer les ViewModels qui en
/// dépendent.</summary>
public interface IStageRepository
{
    Task<IReadOnlyList<StageApiDto>> ObtenirStagesAsync(Guid? eleveId, Guid? classeId, Guid? anneeScolaireId, CancellationToken ct);
    Task<Guid> CreerStageAsync(CreerStageApiRequest requete, CancellationToken ct);
    Task ModifierStageAsync(Guid stageId, ModifierStageApiRequest requete, CancellationToken ct);
    Task ArchiverStageAsync(Guid stageId, CancellationToken ct);
    Task ReactiverStageAsync(Guid stageId, CancellationToken ct);
}
