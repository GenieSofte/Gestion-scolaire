using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les élèves, portée aujourd'hui par
/// <see cref="ServiceEleves"/> (appels HTTP réels) — permet de brancher plus
/// tard un repository local (SQLite) sans changer les ViewModels qui en
/// dépendent.</summary>
public interface IEleveRepository
{
    Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct);
    Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct);
    /// <summary>Change le statut d'un élève (POST /api/eleves/{id}/changer-statut).</summary>
    Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct);
    /// <summary>Modifie l'identité d'un élève (PUT /api/eleves/{id}).</summary>
    Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct);
}
