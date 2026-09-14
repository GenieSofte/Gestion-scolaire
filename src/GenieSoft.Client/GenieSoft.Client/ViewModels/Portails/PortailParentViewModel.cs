using System.Collections.Generic;
using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.ViewModels.Portails;

/// <summary>
/// Alimente PortailParentView (portail-parent.html, 209 lignes), pour la même
/// élève de démonstration que ElevesFicheViewModel (Aminata Souleymane,
/// 3ème A, Complexe Scolaire Le Sahel) — le portail parent est la vue que ses
/// tuteurs consultent, données identiques.
///
/// Seules deux listes alimentent un ItemsControl (même raison qu'
/// ElevesFicheViewModel : le gabarit .simple-table le demande) : Notes et
/// Versements, MÊMES 9/3 lignes exactes que l'onglet Notes/Finances
/// d'ElevesFicheView (portail-parent.html:106-114, :167-182), réutilisant
/// directement <see cref="NoteLigne"/>/<see cref="VersementLigne"/>
/// (ViewModels/Eleves) plutôt que d'introduire des types dupliqués pour la
/// même forme de données. Recopiées ici en dur (pas une référence à
/// l'instance d'ElevesFicheViewModel) : les deux écrans sont indépendants,
/// aucun lien de composition entre une fiche admin et un portail.
///
/// Le reste de l'écran (identité, stat-grid, raccourcis, alertes, présences)
/// est démonstratif et statique, écrit directement dans PortailParentView.axaml
/// — même choix qu'ElevesFicheViewModel/TableauDeBordEnseignantViewModel pour
/// tout ce qui n'a pas besoin d'un ItemsControl. Aucune action (bascule de
/// thème, déconnexion, raccourcis, "Bulletin imprimable"…) n'est câblée :
/// toutes hors périmètre, comme documenté dans le brief E4.
/// </summary>
public sealed class PortailParentViewModel : ViewModelBase
{
    /// <summary>Les 9 lignes du relevé de notes (portail-parent.html:106-114),
    /// identiques à ElevesFicheViewModel.Notes.</summary>
    public IReadOnlyList<NoteLigne> Notes { get; } =
    [
        new("Mathématiques", "4", "14", "Bon trimestre"),
        new("Français", "4", "13", "Ensemble satisfaisant"),
        new("Sciences (SVT)", "2", "15", "Très bon niveau"),
        new("Physique-Chimie", "3", "12", "Peut mieux faire"),
        new("Histoire-Géographie", "2", "11", "Manque de régularité"),
        new("Informatique", "1", "16", "Excellent travail"),
        new("Anglais", "2", "14", "Bonne participation"),
        new("Éducation physique et sportive", "1", "15", "Très bon esprit"),
        new("Éducation islamique", "1", "17", "Excellents résultats"),
    ];

    /// <summary>Les 3 lignes de l'échéancier (portail-parent.html:167-182),
    /// identiques à ElevesFicheViewModel.Versements.</summary>
    public IReadOnlyList<VersementLigne> Versements { get; } =
    [
        new("Versement 1 sur 3", "60 000 FCFA", "Réglé le 20 août 2026", AvecRecu: false, AVenir: false, Echeance: null),
        new("Versement 2 sur 3", "60 000 FCFA", "Réglé le 2 sept. 2026", AvecRecu: true, AVenir: false, Echeance: null),
        new("Versement 3 sur 3", "60 000 FCFA", "", AvecRecu: false, AVenir: true, Echeance: "échéance 15 déc. 2026"),
    ];
}
