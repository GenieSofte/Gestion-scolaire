using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les synthèses financières, portée
/// aujourd'hui par <see cref="ServiceSynthesesFinancieres"/> (appel HTTP
/// réel) — permet de brancher plus tard un repository local (SQLite) sans
/// changer les ViewModels qui en dépendent.</summary>
public interface ISyntheseFinanciereRepository
{
    Task<IReadOnlyList<SyntheseFinanciereApiDto>> ObtenirSynthesesFinancieresAsync(CancellationToken ct);
}
