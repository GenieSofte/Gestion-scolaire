using System.Collections.Generic;
using GenieSoft.Client.Controls;

namespace GenieSoft.Client.ViewModels.Matieres;

/// <summary>
/// Alimente MatieresFicheView : la fiche détail d'une matière
/// (matieres-fiche.html, 268 lignes), pour la matière de démonstration
/// "Mathématiques" (Code MATH, Coefficient 4, Collège · Lycée).
///
/// Comme ClassesFicheViewModel (Phase D2) et à la différence
/// d'ElevesFicheViewModel/EnseignantsFicheViewModel : PAS d'onglets —
/// matieres-fiche.html enchaîne .fiche-header puis directement
/// .fiche-columns, sans .tabs (brief D3). Toutes les valeurs affichées sont
/// écrites directement dans MatieresFicheView.axaml (comme ClassesFicheView) :
/// cette classe n'existe que pour porter le fil d'Ariane, seul contenu ayant
/// besoin d'une liaison de données sur cette fiche (aucune liste répétée
/// n'exige d'ItemsControl ici, contrairement aux "Matières"/"Élèves" de
/// ClassesFicheViewModel — les 2 enseignants et les 6 chips de classes sont
/// des comptes fixes, écrits en dur dans la vue).
///
/// Aucune action (Modifier, menu "…", "Voir le bulletin"…) n'est câblée :
/// toutes hors périmètre de cette tâche, comme documenté dans le brief D3.
/// </summary>
public sealed class MatieresFicheViewModel : ViewModelBase
{
    /// <summary>Fil d'Ariane (matieres-fiche.html:78-82). Le premier maillon
    /// ("Matières") navigue vers matieres.html dans la maquette ; la vraie
    /// navigation entre écrans est hors périmètre de cette phase, donc
    /// EstCourant=false suffit à lui donner le style "lien" sans jamais rien
    /// déclencher au clic — même patron que ClassesFicheViewModel.FilAriane.</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Matières", false),
        new("Mathématiques", true),
    ];
}
