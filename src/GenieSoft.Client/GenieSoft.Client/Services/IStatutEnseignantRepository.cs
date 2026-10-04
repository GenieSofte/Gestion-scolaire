using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les statuts d'enseignant, portée
/// aujourd'hui par <see cref="ServiceStatutsEnseignants"/> (appels HTTP
/// réels) — permet de brancher plus tard un repository local (SQLite) sans
/// changer les ViewModels qui en dépendent.</summary>
public interface IStatutEnseignantRepository
{
    Task<IReadOnlyList<StatutEnseignantApiDto>> ObtenirStatutsEnseignantsAsync(CancellationToken ct);
    Task<Guid> CreerStatutEnseignantAsync(CreerStatutEnseignantApiRequest requete, CancellationToken ct);
}
