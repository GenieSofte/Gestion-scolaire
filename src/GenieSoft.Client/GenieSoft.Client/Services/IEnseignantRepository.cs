using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les enseignants, portée aujourd'hui
/// par <see cref="ServiceEnseignants"/> (appels HTTP réels) — permet de
/// brancher plus tard un repository local (SQLite) sans changer les
/// ViewModels qui en dépendent.</summary>
public interface IEnseignantRepository
{
    Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct);
    Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct);
    Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct);
    Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct);
}
