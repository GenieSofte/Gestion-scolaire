using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Utilisateurs;

/// <summary>
/// Une ligne de la liste des utilisateurs, réduite aux champs réellement
/// renvoyés par GET /api/utilisateurs (NomUtilisateur, NomComplet, Actif) —
/// Rôle et Dernière connexion de la maquette d'origine retirés : aucune des
/// deux données n'existe côté Api aujourd'hui (UtilisateurResumeDto ne porte
/// que Id/NomUtilisateur/NomComplet/Actif), même politique que
/// ClasseCarte/EleveLigne/EnseignantLigne. Actif, lui, EST réel — contrairement
/// à Matières/Classes, ce badge de statut est donc conservé et branché,
/// pas retiré (voir [[feedback_conformite_maquette]] en mémoire : ne pas
/// retirer plus que nécessaire).
/// </summary>
public partial class UtilisateurLigne : ObservableObject
{
    public string Nom { get; }

    /// <summary>Initiales affichées dans l'avatar, calculées à partir du nom complet.</summary>
    public string Initiales { get; }

    /// <summary>Identifiant de connexion affiché dans cell-primary-sub (ex. "amadou.souley").</summary>
    public string Identifiant { get; }

    public bool Actif { get; }
    public bool EstActif => Actif;
    public bool EstInactif => !Actif;
    public string StatutLibelle => Actif ? "Actif" : "Inactif";

    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    public UtilisateurLigne(string nomComplet, string identifiant, bool actif)
    {
        Nom = nomComplet;
        Identifiant = identifiant;
        Actif = actif;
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
