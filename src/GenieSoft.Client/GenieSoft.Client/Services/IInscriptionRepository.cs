using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les inscriptions, portée
/// aujourd'hui par <see cref="ServiceInscriptions"/> (appels HTTP réels) —
/// permet de brancher plus tard un repository local (SQLite) sans changer les
/// ViewModels qui en dépendent.</summary>
public interface IInscriptionRepository
{
    Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct);
    Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct);
}
