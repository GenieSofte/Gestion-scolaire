using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.CreerUtilisateur;

/// <summary>Le mot de passe n'est plus fourni par l'appelant depuis le
/// 2026-10-06 (RAPPORT.md §62) : il est généré par le serveur
/// (<see cref="GenieSoft.Domain.Interfaces.IGenerateurMotDePasse"/>) et rendu
/// une seule fois dans <see cref="CreerUtilisateurResult"/> — un administrateur
/// qui invente un mot de passe pour un tiers produit systématiquement des
/// mots de passe faibles ou réutilisés (NIST 800-63B).</summary>
/// <summary>RoleId ajouté le 2026-10-07 (audit RBAC, RAPPORT.md) : jusqu'ici aucun utilisateur créé
/// via cet écran ne recevait de rôle, donc aucune permission — un compte fonctionnel en apparence
/// (connexion possible) mais inutilisable (chaque action protégée refusée). Obligatoire désormais.</summary>
/// <summary><c>EnseignantId</c> (RAPPORT.md §143) : obligatoire pour le rôle Enseignant, interdit pour les autres ; le compte est lié à
/// cette fiche, un pour un.</summary>
public sealed record CreerUtilisateurCommand(
    Guid EtablissementId, string NomUtilisateur, string NomComplet, Guid RoleId, string? Telephone, string? Email, Guid? CreePar = null,
    Guid? EnseignantId = null)
    : IRequest<CreerUtilisateurResult>;

/// <param name="Id">Identifiant de l'utilisateur créé.</param>
/// <param name="MotDePasseTemporaire">
/// Mot de passe généré en clair — n'est renvoyé qu'ici, jamais stocké en
/// clair ni récupérable ensuite. L'appelant doit le transmettre à
/// l'utilisateur immédiatement ; <see cref="GenieSoft.Domain.Entities.Utilisateur.DoitChangerMotDePasse"/>
/// est posé à vrai, donc le flux "première connexion" déjà existant du client
/// force son remplacement avant tout accès au reste de l'application.
/// </param>
public sealed record CreerUtilisateurResult(Guid Id, string MotDePasseTemporaire);
