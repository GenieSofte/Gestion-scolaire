using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les paiements de frais scolaires,
/// portée soit par <see cref="ServicePaiements"/> (appel HTTP réel) soit par
/// <see cref="ServicePaiementsLocal"/> (SQLite local, source de vérité
/// hors-ligne).</summary>
public interface IPaiementRepository
{
    Task<IReadOnlyList<PaiementApiDto>> ObtenirPaiementsAsync(CancellationToken ct);
    Task<Guid> CreerPaiementAsync(CreerPaiementApiRequest requete, CancellationToken ct);

    /// <summary>Enregistre plusieurs paiements (un par échéancier sélectionné) pour un
    /// même élève en une fois (Point 13.1 de l'audit) — renvoie les identifiants des
    /// paiements créés.</summary>
    Task<IReadOnlyList<Guid>> CreerPaiementsAsync(CreerPaiementsApiRequest requete, CancellationToken ct);
}
