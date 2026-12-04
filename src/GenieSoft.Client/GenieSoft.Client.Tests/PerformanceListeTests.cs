using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Sonde du verrou D2. La décision D2 écarte DataGrid au profit d'un tableau
/// maison sur ItemsRepeater, parce que DataGrid ne sait pas basculer en cartes
/// sur mobile.
///
/// **IMPORTANT :** ItemsRepeater n'existe pas dans Avalonia 12.1.2 (confirmé par inspection
/// runtime sur les 12 assemblies Avalonia restaurées — zéro type "Repeater" trouvé).
/// Cette sonde mesure donc ListBox (virtualisé par VirtualizingStackPanel), le contrôle
/// réel disponible, qui valide le même concept. P2b doit construire le tableau maison
/// sur ListBox, pas sur un ItemsRepeater inexistant.
///
/// Cette sonde vérifie que le contrôle virtualisé disponible fonctionne réellement,
/// seule propriété qui rende 500 lignes tenables.
/// Elle reste dans la suite après P2a, comme garde anti-régression.
/// </summary>
public class PerformanceListeTests
{
    private const int NombreDeLignes = 500;
    private const double HauteurDeLigne = 48;   // RowHeightComfortable
    private const double HauteurDeVue = 600;    // ~12,5 lignes visibles

    private sealed record Ligne(int Numero, string Nom);

    private static IReadOnlyList<Ligne> Donnees() =>
        Enumerable.Range(1, NombreDeLignes)
            .Select(i => new Ligne(i, $"Élève numéro {i}"))
            .ToList();

    /// <summary>
    /// Count realized item containers in the ListBox's items presenter.
    /// The hierarchy is typically: ListBox -> [Border/ScrollViewer] -> ScrollContentPresenter -> ItemsPresenter -> Panel -> Items
    /// </summary>
    private static int CountRealizedItemsInPresenter(ListBox listBox)
    {
        // Find the ItemsPresenter by traversing the visual tree
        var itemsPresenter = FindItemsPresenter(listBox);
        if (itemsPresenter == null) return 0;

        // The ItemsPresenter's child is usually the panel that contains the items
        var itemsPanel = itemsPresenter.GetVisualChildren().FirstOrDefault();
        if (itemsPanel == null) return 0;

        // Count the realized items in the panel
        return itemsPanel.GetVisualChildren().Count();
    }

    private static Visual? FindItemsPresenter(Visual v, int depth = 0)
    {
        if (depth > 10) return null;  // Prevent infinite recursion

        if (v.GetType().Name == "ItemsPresenter")
            return v;

        foreach (var child in v.GetVisualChildren())
        {
            var found = FindItemsPresenter(child, depth + 1);
            if (found != null) return found;
        }

        return null;
    }

    private static (ListBox repeteur, Window fenetre) ConstruireListe()
    {
        var repeteur = new ListBox
        {
            ItemsSource = Donnees(),
            ItemTemplate = new FuncDataTemplate<Ligne>((_, _) =>
                new Border
                {
                    Height = HauteurDeLigne,
                    Child = new TextBlock { VerticalAlignment = VerticalAlignment.Center }
                }, supportsRecycling: true),
        };

        var defileur = new ScrollViewer { Content = repeteur, Height = HauteurDeVue };
        var fenetre = new Window { Width = 800, Height = HauteurDeVue, Content = defileur };
        fenetre.Show();
        return (repeteur, fenetre);
    }

    [AvaloniaFact]
    public void LeRepeteurNeMaterialisePasLesCinqCentsLignes()
    {
        var (repeteur, fenetre) = ConstruireListe();
        fenetre.Measure(new Size(800, HauteurDeVue));
        fenetre.Arrange(new Rect(0, 0, 800, HauteurDeVue));

        // Count realized item containers in the items presenter
        var realises = CountRealizedItemsInPresenter(repeteur);

        // Une vue de 600 px sur des lignes de 48 px en montre ~13. Avalonia
        // garde une marge de réalisation autour ; 60 laisse largement la place
        // à cette marge tout en restant très loin des 500. Un chiffre proche
        // de 500 signifierait que rien n'est virtualisé.
        Assert.True(realises < 60,
            $"ListBox a matérialisé {realises} conteneurs sur {NombreDeLignes}. " +
            "La virtualisation ne fonctionne pas : le verrou D2 ne tient pas, et la " +
            "conception du tableau de P2b doit être revue. Ne pas relever ce seuil.");
        Assert.True(realises > 0, "Aucun conteneur réalisé : la liste ne s'est pas construite.");
    }

    [AvaloniaFact]
    public void LaPremiereMiseEnPageDeCinqCentsLignesEstRapide()
    {
        // Travail 11b : meilleur de 3 essais. Un seul essai échouait quand la machine était chargée (compilation
        // en parallèle) ; une vraie absence de virtualisation reste lente à CHAQUE essai, donc toujours détectée.
        var meilleur = long.MaxValue;
        for (var essai = 0; essai < 3; essai++)
        {
            var c = Stopwatch.StartNew();
            var (_, f) = ConstruireListe();
            f.Measure(new Size(800, HauteurDeVue));
            f.Arrange(new Rect(0, 0, 800, HauteurDeVue));
            meilleur = Math.Min(meilleur, c.ElapsedMilliseconds);
            f.Close();
        }
        var chrono = new { ElapsedMilliseconds = meilleur };

        // Seuil large et volontairement grossier : on cherche l'ordre de
        // grandeur, pas la milliseconde. Une matérialisation complète des 500
        // lignes se compterait en secondes.
        Assert.True(chrono.ElapsedMilliseconds < 500,
            $"La première mise en page a pris {chrono.ElapsedMilliseconds} ms pour " +
            $"{NombreDeLignes} lignes. Attendu : moins de 500 ms.");
    }

    [AvaloniaFact]
    public void DefilerJusquAuMilieuNeMaterialisePasDavantage()
    {
        var (repeteur, fenetre) = ConstruireListe();
        var defileur = (ScrollViewer)fenetre.Content!;

        defileur.Offset = new Vector(0, NombreDeLignes * HauteurDeLigne / 2);
        fenetre.Measure(new Size(800, HauteurDeVue));
        fenetre.Arrange(new Rect(0, 0, 800, HauteurDeVue));

        var realises = CountRealizedItemsInPresenter(repeteur);

        // Le recyclage est le cœur du sujet : après défilement, le nombre de
        // conteneurs doit rester constant. S'il croît avec la distance
        // parcourue, rien n'est recyclé et la mémoire enfle en défilant.
        Assert.True(realises < 60,
            $"Après défilement au milieu, {realises} conteneurs sont réalisés. " +
            "Les conteneurs ne sont pas recyclés : le verrou D2 ne tient pas.");
    }
}
