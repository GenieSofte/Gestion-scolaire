using System;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Utilisateurs;

/// <summary>
/// Une ligne de la liste des utilisateurs. Depuis le 2026-10-06 (RAPPORT.md
/// §62), porte aussi Id (nécessaire aux actions de la fiche — désactiver,
/// réinitialiser le mot de passe) et Telephone/Email/DerniereConnexion/
/// TentativesEchec/VerrouilleJusquA (désormais réellement exposés par
/// GET /api/utilisateurs, voir UtilisateurResumeDto) — auparavant du texte
/// XAML codé en dur sur la fiche.
/// </summary>
public partial class UtilisateurLigne : ObservableObject
{
    public Guid Id { get; }
    public string Nom { get; }

    /// <summary>Initiales affichées dans l'avatar, calculées à partir du nom complet.</summary>
    public string Initiales { get; }

    /// <summary>Identifiant de connexion affiché dans cell-primary-sub (ex. "amadou.souley").</summary>
    public string Identifiant { get; }

    public string? Telephone { get; }
    public string? Email { get; }
    public DateTime? DerniereConnexion { get; }
    public int TentativesEchec { get; }
    public DateTime? VerrouilleJusquA { get; }

    /// <summary>Ajoutés le 2026-10-07 (audit RBAC) : null tant qu'aucun rôle n'a jamais été attribué
    /// (cas hérité). RoleNom affiché tel quel, pas de traduction supplémentaire nécessaire.</summary>
    public Guid? RoleId { get; }
    public string RoleAffiche { get; }

    public bool Actif { get; }
    public bool EstActif => Actif;
    public bool EstInactif => !Actif;
    public string StatutLibelle => Actif ? "Actif" : "Inactif";

    /// <summary>Vrai si cette ligne représente le compte actuellement connecté
    /// sur ce poste — garde-fou anti-auto-verrouillage (2026-10-06, audit
    /// Liste) : un administrateur ne doit jamais pouvoir se désactiver
    /// lui-même par erreur, ce qui lui couperait l'accès instantanément.</summary>
    public bool EstCompteConnecte { get; }

    /// <summary>"Désactiver"/"Réactiver" (menu de ligne) ne sont proposés que
    /// si l'action a un sens ET que la ligne n'est pas le compte connecté.</summary>
    /// <summary>RAPPORT.md §154 : compte protégé (badge, aucune action de désactivation proposée).</summary>
    public bool EstAdministrateurPrincipal { get; }

    /// <summary>Le mot de passe de l'administrateur principal ne se réinitialise que depuis son propre compte.</summary>
    public bool PeutReinitialiser => !EstAdministrateurPrincipal || EstCompteConnecte;

    public bool PeutDesactiver => EstActif && !EstCompteConnecte && !EstAdministrateurPrincipal && GardeDroits.Autorise(CodesPermission.UtilisateurDesactiver);
    public bool PeutReactiver => EstInactif && !EstCompteConnecte && GardeDroits.Autorise(CodesPermission.UtilisateurDesactiver);

    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    public UtilisateurLigne(
        Guid id, string nomComplet, string identifiant, bool actif,
        string? telephone = null, string? email = null, DateTime? derniereConnexion = null,
        int tentativesEchec = 0, DateTime? verrouilleJusquA = null, Guid? roleId = null, string? roleNom = null,
        bool estAdministrateurPrincipal = false)
    {
        EstAdministrateurPrincipal = estAdministrateurPrincipal;
        Id = id;
        Nom = nomComplet;
        Identifiant = identifiant;
        Actif = actif;
        Telephone = telephone;
        Email = email;
        DerniereConnexion = derniereConnexion;
        TentativesEchec = tentativesEchec;
        VerrouilleJusquA = verrouilleJusquA;
        RoleId = roleId;
        RoleAffiche = estAdministrateurPrincipal ? "Administrateur principal" : roleNom ?? "Aucun rôle";
        EstCompteConnecte = id == SessionUtilisateur.UtilisateurId;
        Initiales = CalculerInitiales(nomComplet);
    }

    private static string CalculerInitiales(string nomComplet)
    {
        var segments = nomComplet.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
        var premiere = segments.Length > 0 && segments[0].Length > 0 ? char.ToUpperInvariant(segments[0][0]) : '?';
        var seconde = segments.Length > 1 && segments[1].Length > 0 ? char.ToUpperInvariant(segments[1][0]) : '?';
        return $"{premiere}{seconde}";
    }
}
