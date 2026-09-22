using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les utilisateurs, portée
/// aujourd'hui par <see cref="ServiceUtilisateurs"/> (appels HTTP réels) —
/// permet de brancher plus tard un repository local (SQLite) sans changer les
/// ViewModels qui en dépendent.</summary>
public interface IUtilisateurRepository
{
    Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct);
    Task<Guid> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct);

    /// <summary>Change le mot de passe du compte actuellement connecté (2026-09-21, refonte Paramètres).</summary>
    Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct);
}
