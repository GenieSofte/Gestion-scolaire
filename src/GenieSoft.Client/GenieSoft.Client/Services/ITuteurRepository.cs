using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des tuteurs (parents ou responsables légaux),
/// portée aujourd'hui par <see cref="ServiceTuteurs"/> (appel HTTP réel).</summary>
public interface ITuteurRepository
{
    Task<IReadOnlyList<TuteurApiDto>> ObtenirTuteursAsync(CancellationToken ct);
    Task<Guid> CreerTuteurAsync(CreerTuteurApiRequest requete, CancellationToken ct);
}
