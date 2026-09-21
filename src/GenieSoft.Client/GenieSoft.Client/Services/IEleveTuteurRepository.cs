using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des relations entre élèves et tuteurs, portée
/// aujourd'hui par <see cref="ServiceElevesTuteurs"/> (appel HTTP réel).</summary>
public interface IEleveTuteurRepository
{
    Task<IReadOnlyList<EleveTuteurApiDto>> ObtenirElevesTuteursAsync(CancellationToken ct);
    Task<Guid> CreerEleveTuteurAsync(CreerEleveTuteurApiRequest requete, CancellationToken ct);
}
