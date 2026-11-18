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

    /// <summary>Le mot de passe n'est plus fourni par l'appelant depuis le
    /// 2026-10-06 (RAPPORT.md §62) : il est généré et rendu une seule fois
    /// dans le résultat.</summary>
    Task<CreerUtilisateurResultat> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct);

    /// <summary>Change le mot de passe du compte actuellement connecté (2026-09-21, refonte Paramètres).</summary>
    Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct);

    /// <summary>Réinitialise le mot de passe d'un utilisateur avec un mot de passe temporaire généré par le
    /// serveur (2026-10-06, RAPPORT.md §62) — à transmettre immédiatement à l'utilisateur, non récupérable ensuite.
    /// <paramref name="motDePasseAdministrateur"/> : le mot de passe de l'administrateur connecté, revérifié par le serveur.</summary>
    Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, string motDePasseAdministrateur, CancellationToken ct);

    /// <summary>Active ou désactive un utilisateur (2026-10-06, RAPPORT.md §62).</summary>
    Task ChangerStatutActifAsync(Guid utilisateurId, bool actif, CancellationToken ct);

    /// <summary>Attribue (ou remplace) le rôle principal d'un utilisateur (audit RBAC, 2026-10-07).</summary>
    Task AssignerRoleAsync(Guid utilisateurId, Guid roleId, CancellationToken ct);

    /// <summary>L'administrateur principal connecté transmet son titre à <paramref name="successeurId"/> (RAPPORT.md §154).
    /// Implémentation par défaut pour les doubles de test qui n'en ont pas besoin.</summary>
    Task TransmettreAdministrationPrincipaleAsync(Guid successeurId, string motDePasse, CancellationToken ct) =>
        throw new NotSupportedException();
}
