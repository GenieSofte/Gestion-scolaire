using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les échéanciers de paiement,
/// portée soit par <see cref="ServiceEcheanciers"/> (appel HTTP réel) soit
/// par <see cref="ServiceEcheanciersLocal"/> (SQLite local, source de
/// vérité hors-ligne).</summary>
public interface IEcheancierRepository
{
    Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct);
    Task<Guid> CreerEcheancierAsync(CreerEcheancierApiRequest requete, CancellationToken ct);
    Task ModifierEcheancierAsync(Guid id, ModifierEcheancierApiRequest requete, CancellationToken ct);
}
