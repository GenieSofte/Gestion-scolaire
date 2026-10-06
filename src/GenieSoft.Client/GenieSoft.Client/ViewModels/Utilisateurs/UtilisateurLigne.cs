using System;
using CommunityToolkit.Mvvm.ComponentModel;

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

    public bool Actif { get; }
    public bool EstActif => Actif;
    public bool EstInactif => !Actif;
    public string StatutLibelle => Actif ? "Actif" : "Inactif";

    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    public UtilisateurLigne(
        Guid id, string nomComplet, string identifiant, bool actif,
        string? telephone = null, string? email = null, DateTime? derniereConnexion = null,
        int tentativesEchec = 0, DateTime? verrouilleJusquA = null)
    {
        Id = id;
        Nom = nomComplet;
        Identifiant = identifiant;
        Actif = actif;
        Telephone = telephone;
        Email = email;
        DerniereConnexion = derniereConnexion;
        TentativesEchec = tentativesEchec;
        VerrouilleJusquA = verrouilleJusquA;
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
