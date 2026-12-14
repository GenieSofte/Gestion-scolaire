using System;
using System.Collections.Generic;
using System.Linq;

namespace GenieSoft.Client.Services;

/// <summary>
/// Session de l'utilisateur actuellement connecté sur ce poste — remplie par
/// <see cref="ServiceAuthentification"/> après une connexion réussie, et lue
/// par le reste de l'application (permissions, jeton pour les futurs appels
/// Api). Un seul utilisateur peut être connecté à la fois sur un poste.
/// </summary>
public static class SessionUtilisateur
{
    /// <summary>Jeton JWT à joindre aux appels Api authentifiés.</summary>
    public static string? Jeton { get; private set; }

    /// <summary>Identifiant de l'utilisateur connecté.</summary>
    public static Guid? UtilisateurId { get; private set; }

    /// <summary>Nom complet de l'utilisateur connecté.</summary>
    public static string? NomComplet { get; private set; }

    /// <summary>Nom du rôle principal de l'utilisateur connecté (ex. "Secrétariat"),
    /// ou null s'il n'a aucun rôle attribué — affiché dans le badge du pied de
    /// sidebar (Controls/AppShell). Jamais un code technique de permission :
    /// voir AuthentifierUtilisateurResult.RoleNom côté Api.</summary>
    public static string? RoleAffiche { get; private set; }

    /// <summary>Codes de permission accordés à l'utilisateur connecté.</summary>
    public static IReadOnlyList<string> Permissions { get; private set; } = [];

    /// <summary>Vrai si un utilisateur est actuellement connecté sur ce poste.</summary>
    public static bool EstConnecte => UtilisateurId is not null;

    /// <summary>Vrai si l'utilisateur connecté possède la permission <paramref name="code"/>
    /// (ex. <see cref="CodesPermission.EtablissementModifier"/>). Faux si personne n'est connecté.</summary>
    public static bool APermission(string code) => EstConnecte && Permissions.Contains(code);

    /// <summary>Vrai si l'utilisateur connecté doit changer son mot de passe
    /// avant de pouvoir continuer (première connexion, ou réinitialisation
    /// par un administrateur) — reflète <c>Utilisateur.DoitChangerMotDePasse</c>
    /// (domaine) tel que renvoyé par la connexion.</summary>
    public static bool DoitChangerMotDePasse { get; private set; }

    /// <summary>Enregistre la session après une connexion réussie.</summary>
    /// <summary>Si le support GénieSchool a réinitialisé le mot de passe (récupération assistée) : annoncé au titulaire à cette connexion.</summary>
    public static DateTime? ReinitialiseParSupportLe { get; private set; }

    public static void Ouvrir(string? jeton, Guid utilisateurId, string nomComplet, IReadOnlyList<string> permissions, bool doitChangerMotDePasse = false, string? roleAffiche = null,
        DateTime? reinitialiseParSupportLe = null, bool estEnseignant = false)
    {
        EstEnseignant = estEnseignant;
        Perimetre = null;
        ReinitialiseParSupportLe = reinitialiseParSupportLe;
        Jeton = jeton;
        UtilisateurId = utilisateurId;
        GenieSoft.Client.Data.AuteurSaisies.UtilisateurId = utilisateurId;
        NomComplet = nomComplet;
        Permissions = permissions;
        DoitChangerMotDePasse = doitChangerMotDePasse;
        RoleAffiche = roleAffiche;
    }

    /// <summary>Remplace le jeton de la session en cours (changement de son propre mot de passe : le serveur révoque l'ancien et en
    /// renvoie un nouveau). Le mot de passe vient d'être choisi : il n'y a plus de changement en attente.</summary>
    public static void RemplacerJeton(string jeton)
    {
        Jeton = jeton;
        DoitChangerMotDePasse = false;
        ReinitialiseParSupportLe = null;
    }

    /// <summary>Compte du rôle Enseignant (RAPPORT.md §143) : il ne voit que son périmètre (<see cref="PerimetreSession"/>).</summary>
    public static bool EstEnseignant { get; private set; }

    /// <summary>Périmètre calculé pour cette session, ou null s'il n'est pas encore calculé. Remis à zéro à chaque synchronisation.</summary>
    internal static GenieSoft.Domain.Regles.PerimetreEnseignant? Perimetre { get; set; }

    /// <summary>Efface la session (déconnexion).</summary>
    public static void Fermer()
    {
        AnneeActive.Reinitialiser();
        GenieSoft.Client.Controls.AppShell.DefilementMenu = 0; // nouvelle session : menu en haut
        EstEnseignant = false;
        Perimetre = null;
        ReinitialiseParSupportLe = null;
        Jeton = null;
        UtilisateurId = null;
        GenieSoft.Client.Data.AuteurSaisies.UtilisateurId = null;
        NomComplet = null;
        Permissions = [];
        DoitChangerMotDePasse = false;
        RoleAffiche = null;
    }
}
