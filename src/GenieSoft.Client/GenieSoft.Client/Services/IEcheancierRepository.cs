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

    /// <summary>Assigne un même type de frais sur plusieurs périodes en une fois
    /// (Point 13.1 de l'audit) — renvoie les identifiants des échéanciers créés.</summary>
    Task<IReadOnlyList<Guid>> CreerEcheanciersAsync(CreerEcheanciersApiRequest requete, CancellationToken ct);
}
