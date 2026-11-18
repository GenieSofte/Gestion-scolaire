using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Application.Utilisateurs;

/// <summary>RAPPORT.md §154 : l'école garde toujours un administrateur principal. Personne d'autre ne touche à son compte, et lui-même
/// ne quitte ce rôle qu'en le transmettant (TransmettreAdministrationPrincipale), jamais en se rétrogradant ou en se désactivant.</summary>
public static class ProtectionAdministrateurPrincipal
{
    public const string MessageAutreCompte =
        "Ce compte est l'administrateur principal de l'établissement : personne d'autre ne peut changer son rôle, le désactiver ni réinitialiser son mot de passe.";

    public const string MessageLuiMeme =
        "Vous êtes l'administrateur principal : transmettez d'abord ce rôle à un autre administrateur (Utilisateurs › votre fiche).";

    /// <summary>Changement de rôle ou désactivation. <paramref name="acteurId"/> null : appel interne sans auteur, refusé aussi.</summary>
    public static void VerifierRoleOuStatut(Utilisateur cible, Guid? acteurId)
    {
        if (!cible.EstAdministrateurPrincipal) return;
        throw new AdministrateurPrincipalProtegeException(acteurId == cible.Id ? MessageLuiMeme : MessageAutreCompte);
    }

    /// <summary>Réinitialisation du mot de passe par un administrateur : permise sur son propre compte seulement.</summary>
    public static void VerifierReinitialisation(Utilisateur cible, Guid acteurId)
    {
        if (cible.EstAdministrateurPrincipal && acteurId != cible.Id)
            throw new AdministrateurPrincipalProtegeException(MessageAutreCompte);
    }
}
