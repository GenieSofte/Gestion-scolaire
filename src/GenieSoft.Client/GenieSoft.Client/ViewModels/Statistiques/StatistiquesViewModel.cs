using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Controls;

namespace GenieSoft.Client.ViewModels.Statistiques;

/// <summary>
/// Alimente StatistiquesView (Phase F6, P2a) : le contenu de
/// &lt;main class="main-content"&gt; de statistiques.html (lignes 76-241) —
/// en-tête + entry-toolbar de filtres visuels (4 ComboBox, aucun filtrage
/// réel derrière, comme partout ailleurs), 4 StatCard, 2 graphiques
/// (MiniCourbe à 2 séries + Donut) et 2 listes à barres (âge, classe). La
/// sidebar (lignes 16-69) est hors périmètre : cette vue est faite pour être
/// enveloppée dans un AppShell NavActif="statistiques" (voir
/// MainViewModel.Ecrans), jamais affichée seule — même convention que tous
/// les modules précédents.
/// </summary>
public partial class StatistiquesViewModel : ViewModelBase
{
    // ---------- entry-toolbar (:90-138), purement visuel ----------

    /// <summary>"Année scolaire" (:94-98) : "2026-2027" (3e option)
    /// sélectionnée -> index 2.</summary>
    [ObservableProperty]
    public partial int AnneeIndex { get; set; } = 2;

    /// <summary>"Cycle" (:105-109) : "Tous les cycles" -> index 0.</summary>
    [ObservableProperty]
    public partial int CycleIndex { get; set; }

    /// <summary>"Classe" (:116-123) : "Toutes les classes" -> index 0.</summary>
    [ObservableProperty]
    public partial int ClasseIndex { get; set; }

    /// <summary>"Sexe" (:130-134) : "Tous" -> index 0.</summary>
    [ObservableProperty]
    public partial int SexeIndex { get; set; }

    // ---------- dash-charts (:163-205) ----------

    /// <summary>Série primaire (BEPC) de MiniCourbe.Points : points EXACTS du
    /// viewBox SVG source (:169-173, d= du path et polyline), aucun recalcul
    /// — même convention que TableauDeBordViewModel.Points.</summary>
    public IReadOnlyList<Point> Points { get; } =
    [
        new(0, 64),
        new(260, 49.3),
        new(520, 38.3),
    ];

    /// <summary>Série secondaire (BAC) : nouvelle propriété
    /// MiniCourbe.PointsSecondaires (Phase F6) — points EXACTS (:174-177).</summary>
    public IReadOnlyList<Point> PointsSecondaires { get; } =
    [
        new(0, 111.7),
        new(260, 93.3),
        new(520, 78.7),
    ];

    /// <summary>2 segments du donut "Effectif par sexe" (:201-204, dans
    /// l'ORDRE du HTML source) : garçons puis filles.</summary>
    public IReadOnlyList<SegmentDonut> Segments { get; } =
    [
        new(52, Pinceau("Sage600Brush")),
        new(48, Pinceau("InfoBrush")),
    ];

    // ---------- stats-row-2col (:207-239) ----------

    /// <summary>"Effectif par âge" (:211-215), 5 lignes exactes.</summary>
    public IReadOnlyList<EffectifBarLigne> EffectifParAge { get; } =
    [
        new("11-12 ans", 16.4, "210"),
        new("13-14 ans", 26.5, "340"),
        new("15-16 ans", 29.6, "380"),
        new("17-18 ans", 22.6, "290"),
        new("19 ans +", 5, "64"),
    ];

    /// <summary>"Effectif par classe", groupe Collège (:223-230), 8 lignes
    /// exactes.</summary>
    public IReadOnlyList<EffectifBarLigne> EffectifClasseCollege { get; } =
    [
        new("6ème A", 100, "52"),
        new("6ème B", 94.2, "49"),
        new("5ème A", 90.4, "47"),
        new("5ème B", 84.6, "44"),
        new("4ème A", 78.8, "41"),
        new("4ème B", 73.1, "38"),
        new("3ème A", 76.9, "40"),
        new("3ème B", 69.2, "36"),
    ];

    /// <summary>"Effectif par classe", groupe Lycée (:234-236), 3 lignes
    /// exactes.</summary>
    public IReadOnlyList<EffectifBarLigne> EffectifClasseLycee { get; } =
    [
        new("2nde A", 67.3, "35"),
        new("1ère A", 55.8, "29"),
        new("Terminale A", 50, "26"),
    ];

    /// <summary>Même mécanisme de résolution que TableauDeBordViewModel.Pinceau
    /// (et PrimitivesGraphiquesDemoViewModel) : SegmentDonut.Couleur veut un
    /// IBrush déjà résolu, pas une clé de ressource à résoudre plus tard dans
    /// le gabarit.</summary>
    private static IBrush Pinceau(string cle)
        => Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v) && v is IBrush pinceau
            ? pinceau
            : Brushes.Transparent;
}
