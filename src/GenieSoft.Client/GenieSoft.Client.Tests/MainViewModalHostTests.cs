using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Views;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Point 6 de l'audit (PLAN/RECOMMANDATIONS.md, 2026-10-19) : la plupart des
/// modales (ModifierEnseignantView, ModifierEleveView, ModifierClasseView,
/// CreneauEdtView — StageView était la seule exception) n'avaient ni
/// MaxHeight ni ScrollViewer propre, et pouvaient pousser leurs boutons hors
/// écran sur une fenêtre peu haute. Corrigé à l'hôte (MainView.axaml) plutôt
/// que dans chaque modale individuellement, pour que toutes en héritent.
///
/// Test structurel plutôt que comportemental (mesure réelle d'un débordement
/// visuel) : aucun outil de rendu GUI n'est disponible dans cet environnement
/// pour vérifier le rendu pixel par pixel à 1366×768/1024×600/largeur
/// téléphone (voir le plan de tests de l'audit) — ce test vérifie que le
/// ScrollViewer existe à l'endroit attendu de l'arbre LOGIQUE (Border scrim
/// → ScrollViewer → ContentControl lié à ModalActif, pas celui lié à
/// EcranActuel) et porte les propriétés qui permettent à Avalonia de borner
/// son étendue de défilement sur la taille de la fenêtre plutôt que sur
/// celle de son contenu. Navigation sur l'arbre LOGIQUE (Content/Children),
/// pas visuel (GetVisualDescendants) : ces objets sont posés directement par
/// des propriétés de contenu XAML, pas matérialisés par un template — leur
/// présence ne dépend donc ni d'un passage de layout (Measure/Arrange) ni de
/// l'évaluation réelle d'un binding (IsVisible du scrim, lié à ModalActif,
/// resterait indéterminé sans DataContext). Le mécanisme de défilement/
/// débordement lui-même est un comportement standard d'Avalonia, pas une
/// logique propre à ce projet qu'il faudrait reproduire ici pour la prouver.
/// </summary>
public class MainViewModalHostTests
{
    [AvaloniaFact]
    public void LeScrollViewerDeLHoteEnvelopeLeContentControlDeLaModaleAvecUneEtendueBorneeALaFenetre()
    {
        var vue = new MainView();

        // Grille intérieure : la racine porte aussi l'écran de verrouillage, posé par-dessus l'écran et la modale.
        var grille = Assert.IsType<Grid>(vue.Content).Children.OfType<Grid>().Single();
        var contentControls = grille.Children.OfType<ContentControl>().ToList();
        var contentControlEcran = Assert.Single(contentControls);

        var scrim = Assert.IsType<Border>(grille.Children.Single(c => c is Border));
        var scrollViewer = Assert.IsType<ScrollViewer>(scrim.Child);
        var contentControlModale = Assert.IsType<ContentControl>(scrollViewer.Content);

        // Jamais le même ContentControl que celui lié à EcranActuel (hors du
        // scrim) — sans quoi le test passerait même si le correctif avait
        // été posé au mauvais endroit.
        Assert.NotSame(contentControlEcran, contentControlModale);

        // Les deux axes sont bornés au scrim (donc à la fenêtre, puisque le
        // scrim occupe toute la Grid racine) : un contenu plus grand que la
        // fenêtre voit son étendue de défilement suivre sa propre taille,
        // pas celle de la fenêtre — exactement l'inverse du bug d'origine.
        Assert.Equal(Avalonia.Layout.HorizontalAlignment.Stretch, scrollViewer.HorizontalAlignment);
        Assert.Equal(Avalonia.Layout.VerticalAlignment.Stretch, scrollViewer.VerticalAlignment);
        Assert.Equal(ScrollBarVisibility.Disabled, scrollViewer.HorizontalScrollBarVisibility);
        Assert.Equal(ScrollBarVisibility.Auto, scrollViewer.VerticalScrollBarVisibility);
    }
}
