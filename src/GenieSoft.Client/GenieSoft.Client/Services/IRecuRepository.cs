using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction de lecture des reçus de paiement, portée aujourd'hui
/// par <see cref="ServiceRecus"/> (appel HTTP réel). L'annulation d'un reçu
/// relève des Paramètres financiers, hors périmètre de l'écran Finances
/// (Phase 2).</summary>
public interface IRecuRepository
{
    Task<IReadOnlyList<RecuApiDto>> ObtenirRecusAsync(CancellationToken ct);
}
