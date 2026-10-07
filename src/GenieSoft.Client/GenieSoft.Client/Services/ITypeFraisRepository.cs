using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les types de frais (Scolarité,
/// Cantine, Transport…), portée aujourd'hui par
/// <see cref="ServiceTypesFrais"/> (appel HTTP réel).</summary>
public interface ITypeFraisRepository
{
    Task<IReadOnlyList<TypeFraisApiDto>> ObtenirTypesFraisAsync(CancellationToken ct);
    Task<Guid> CreerTypeFraisAsync(CreerTypeFraisApiRequest requete, CancellationToken ct);

    /// <summary>Archive un type de frais personnalisé (2026-10-06, audit dédié) — un type système
    /// ne peut pas être archivé.</summary>
    Task ArchiverTypeFraisAsync(Guid id, CancellationToken ct);
}
