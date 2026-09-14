using System.Collections.Generic;
using GenieSoft.Client.Controls;

namespace GenieSoft.Client.ViewModels.Utilisateurs;

/// <summary>
/// Alimente UtilisateursFicheView : la fiche détail d'un utilisateur
/// (utilisateurs-fiche.html, 298 lignes), pour le même utilisateur de
/// démonstration que la 1ère ligne d'UtilisateursListeViewModel (Amadou
/// Souley, Directeur).
///
/// Comme MatieresFicheViewModel/EnseignantsFicheViewModel, cette fiche est
/// entièrement démonstrative et statique : aucune section n'a besoin d'une
/// collection liée (le composant role-list ne porte que 2 lignes fixes,
/// brief D4) — tout le contenu (identité, rôles, sécurité du compte) est
/// donc écrit directement dans UtilisateursFicheView.axaml. Cette classe ne
/// porte que le fil d'Ariane, comme le font déjà les fiches précédentes.
///
/// Aucune action (Modifier les rôles -> modal-roles, menu "…" -> Désactiver
/// ce compte) n'est câblée : toutes hors périmètre de cette tâche, comme
/// documenté dans le brief D4.
/// </summary>
public sealed class UtilisateursFicheViewModel : ViewModelBase
{
    /// <summary>Fil d'Ariane (utilisateurs-fiche.html:78-82). Le premier
    /// maillon ("Utilisateurs") navigue vers utilisateurs.html dans la
    /// maquette ; la vraie navigation entre écrans est hors périmètre de
    /// cette phase, donc EstCourant=false suffit à lui donner le style
    /// "lien" sans jamais rien déclencher au clic — même patron que les
    /// fiches précédentes.</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Utilisateurs", false),
        new("Amadou Souley", true),
    ];
}
