using System.Collections.Generic;
using GenieSoft.Client.Controls;

namespace GenieSoft.Client.ViewModels.Enseignants;

/// <summary>
/// Alimente EnseignantsFicheView : la fiche détail d'un enseignant
/// (enseignants-fiche.html, 348 lignes), pour la même enseignante de
/// démonstration que la 4e ligne d'EnseignantsListeViewModel (Zeinabou
/// Moussa, Français, 3ème A/2nde A).
///
/// Comme ElevesFicheViewModel (Phase C), cette fiche est entièrement
/// démonstrative et statique : contrairement à l'écran Élèves, AUCUNE section
/// n'a besoin d'une collection liée (pas d'ItemsControl ici — les listes de
/// notes/versements d'ElevesFicheViewModel n'ont pas d'équivalent sur cet
/// écran, deux onglets seulement). Tout le contenu (informations
/// personnelles, contact, classes et matière, historique, emploi du temps,
/// documents) est donc écrit directement dans EnseignantsFicheView.axaml —
/// cette classe ne porte que le fil d'Ariane, comme le fait ElevesFicheViewModel
/// pour le sien.
///
/// Aucun onglet, aucune action (Modifier, menu "…", téléchargement de
/// document…) n'est câblé : tous hors périmètre de cette tâche, comme
/// documenté dans le brief D1.
/// </summary>
public sealed class EnseignantsFicheViewModel : ViewModelBase
{
    /// <summary>Fil d'Ariane (enseignants-fiche.html:78-82). Le premier
    /// maillon ("Enseignants") navigue vers enseignants.html dans la
    /// maquette ; la vraie navigation entre écrans est hors périmètre de
    /// cette phase, donc EstCourant=false suffit à lui donner le style
    /// "lien" sans jamais rien déclencher au clic — même patron
    /// qu'ElevesFicheViewModel.FilAriane.</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Enseignants", false),
        new("Zeinabou Moussa", true),
    ];
}
