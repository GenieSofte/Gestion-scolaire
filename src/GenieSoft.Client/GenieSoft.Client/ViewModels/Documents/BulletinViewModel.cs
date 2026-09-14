using System.Collections.Generic;
using GenieSoft.Client.Controls;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>
/// Alimente BulletinView : le bulletin de notes d'Aminata Souleymane
/// (bulletin.html, 294 lignes, tâche G2 — PREMIER vrai document imprimable
/// de la Phase G, documents.html/G1 n'étant que le répertoire). Même élève
/// de démonstration que ElevesFicheViewModel/NoteLigne (Aminata Souleymane,
/// NE-LSA-2026-0107, 3ème A) et mêmes 9 lignes de notes — le bulletin est le
/// document imprimable correspondant à l'onglet "Notes" de la fiche élève,
/// enrichi de la colonne Points et du pied de page à signatures.
///
/// Comme EmploiDuTempsViewModel (tâche F1, 1er consommateur de DocSheet),
/// tout le contenu de l'en-tête (doc-info-grid) et du résultat chiffré
/// (bulletin-result) est démonstratif et statique, écrit directement dans
/// BulletinView.axaml : seules 2 collections nécessitent une propriété
/// liée ici — le fil d'Ariane (patron déjà établi par ElevesFicheViewModel/
/// EmploiDuTempsViewModel) et les 9 lignes du tableau de notes (le brief G2
/// demande explicitement un ItemsControl, pas un Grid fixe, pour ce
/// tableau — contrairement à la grille horaire de F1).
/// </summary>
public sealed class BulletinViewModel : ViewModelBase
{
    /// <summary>Fil d'Ariane (bulletin.html:78-83). "Élèves" navigue vers
    /// eleves.html et "Aminata Souleymane" vers eleves-fiche.html dans la
    /// maquette ; la vraie navigation entre écrans est hors périmètre de
    /// cette phase, donc EstCourant=false sur les 2 premiers maillons
    /// suffit à leur donner le style "lien" sans jamais rien déclencher au
    /// clic — voir Controls/Breadcrumb.cs.</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Élèves", false),
        new("Aminata Souleymane", false),
        new("Bulletin", true),
    ];

    /// <summary>Les 9 lignes de démonstration du tableau de notes
    /// (bulletin.html:127-189), dans le même ordre. Aucune donnée
    /// inventée — identiques à ElevesFicheViewModel.Notes, plus la colonne
    /// Points (Note × Coefficient).</summary>
    public IReadOnlyList<MatiereNoteLigne> Lignes { get; } =
    [
        new("Mathématiques", "4", "14", "56", "Bon trimestre"),
        new("Français", "4", "13", "52", "Ensemble satisfaisant"),
        new("Sciences (SVT)", "2", "15", "30", "Très bon niveau"),
        new("Physique-Chimie", "3", "12", "36", "Peut mieux faire"),
        new("Histoire-Géographie", "2", "11", "22", "Manque de régularité"),
        new("Informatique", "1", "16", "16", "Excellent travail"),
        new("Anglais", "2", "14", "28", "Bonne participation"),
        new("Éducation physique et sportive", "1", "15", "15", "Très bon esprit"),
        new("Éducation islamique", "1", "17", "17", "Excellents résultats"),
    ];
}
