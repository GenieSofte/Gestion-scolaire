using System.Collections.Generic;
using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.ViewModels.Portails;

/// <summary>
/// Alimente PortailEleveView (portail-eleve.html, 191 lignes) — compte élève
/// direct pour la même élève de démonstration qu'ElevesFicheViewModel/
/// PortailParentViewModel (Aminata Souleymane, 3ème A, Complexe Scolaire Le
/// Sahel).
///
/// Une seule liste alimente un ItemsControl : Notes, MÊMES 9 lignes exactes
/// que PortailParentViewModel/ElevesFicheViewModel (portail-eleve.html:
/// 96-104), réutilisant <see cref="NoteLigne"/> (ViewModels/Eleves). Pas de
/// Versements ici : cet écran n'a pas d'onglet Finances (un élève n'a pas
/// accès aux finances — voir le pied de page de PortailEleveView.axaml).
///
/// Le reste (identité, stat-grid, raccourcis, alertes, présences, emploi du
/// temps) est démonstratif et statique, écrit directement dans
/// PortailEleveView.axaml — même choix que pour PortailParentViewModel :
/// l'emploi du temps du jour (4 lignes, contenu irrégulier — matière
/// toujours, enseignant et parfois salle) suit le même précédent que la
/// timeline d'ElevesFicheView (items écrits à la main, pas de collection
/// liée) plutôt qu'un DataTemplate à conditions multiples pour 4 instances
/// seulement.
/// </summary>
public sealed class PortailEleveViewModel : ViewModelBase
{
    /// <summary>Les 9 lignes du relevé de notes (portail-eleve.html:96-104),
    /// identiques à PortailParentViewModel.Notes/ElevesFicheViewModel.Notes.</summary>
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
}
