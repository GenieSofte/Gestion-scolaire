using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Tâche 2b : anneau de focus global et utilitaires de mise en page
/// (design-system.css:37-57 et :255-299). Voir Resources/Utilitaires.axaml
/// pour le détail des mécanismes et le pourquoi de chaque choix.
/// </summary>
public class UtilitairesTests
{
    // ================= 1. .u-truncate (design-system.css:55) =================

    [AvaloniaFact]
    public void TruncateCoupeEtNeRenvoiePasALaLigne()
    {
        var texteLong = string.Concat(Enumerable.Repeat("Aminata", 30)); // sans espace : rien à quoi s'accrocher pour un retour à la ligne
        var reference = new TextBlock { Text = "A" };
        var cible = new TextBlock { Text = texteLong, Classes = { "truncate" }, Width = 100 };
        var pile = new StackPanel { Children = { reference, cible } };
        var fenetre = new Window { Width = 300, Height = 200, Content = pile };
        fenetre.Show();

        // Les deux propriétés que .u-truncate est censé poser : si l'une
        // manque, ces assertions échouent directement sur la valeur lue.
        Assert.Equal(TextTrimming.CharacterEllipsis, cible.TextTrimming);
        Assert.Equal(TextWrapping.NoWrap, cible.TextWrapping);

        // Preuve par le rendu : dans 100px de large, un texte de 210
        // caractères qui s'enroulerait (comportement par défaut si
        // TextWrapping n'était pas forcé à NoWrap) produirait une hauteur de
        // plusieurs lignes. Ici, elle doit rester celle d'une seule ligne —
        // la même que celle d'un TextBlock d'un caractère, dans la même
        // fenêtre (mêmes métriques de police).
        Assert.True(
            Math.Abs(reference.Bounds.Height - cible.Bounds.Height) < 0.5,
            $"Hauteur attendue d'une seule ligne ({reference.Bounds.Height}), obtenue {cible.Bounds.Height} : le texte s'est enroulé sur plusieurs lignes.");
    }

    // ================= 2. .u-hidden-visually (design-system.css:51-54) =================

    [AvaloniaFact]
    public void HiddenVisuallyResteDansLArbreMaisNOccupeRienVisuellement()
    {
        var cible = new TextBlock { Text = "Réservé aux technologies d'assistance", Classes = { "hidden-visually" } };
        // Canvas plutôt que StackPanel : un panneau qui étire ses enfants sur
        // l'axe transverse masquerait la question posée par ce test (est-ce
        // que Width/Height sont bien réduits à 1px ?) derrière une question
        // de comportement d'étirement du panneau.
        var conteneur = new Canvas { Children = { cible } };
        var fenetre = new Window { Width = 200, Height = 100, Content = conteneur };
        fenetre.Show();

        // Critère 1 : présent parmi les descendants — un lecteur d'écran
        // peut donc l'atteindre.
        Assert.Contains(cible, conteneur.GetVisualDescendants());

        // IsVisible reste vrai : IsVisible=false retirerait aussi le
        // contrôle des lecteurs d'écran, ce qui serait un contresens
        // d'accessibilité pour cette classe précisément.
        Assert.True(cible.IsVisible);

        // Critère 2 : n'occupe aucune surface visible.
        Assert.Equal(1d, cible.Width);
        Assert.Equal(1d, cible.Height);
        Assert.Equal(1d, cible.Bounds.Width);
        Assert.Equal(1d, cible.Bounds.Height);
        Assert.Equal(0d, cible.Opacity);
        Assert.False(cible.IsHitTestVisible);
    }

    // ================= 3. Anneau de focus global (:focus-visible) =================

    private static Color CouleurRessource(string cle)
    {
        Assert.True(
            Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var valeur),
            $"Ressource introuvable : {cle}");
        return Assert.IsType<ISolidColorBrush>(valeur, exactMatch: false).Color;
    }

    // minimum : le lissage coloré du texte donne quelques pixels proches de l'accent ; un anneau de 2px autour du bouton en donne des centaines.
    private static bool ContientLaCouleur(WriteableBitmap image, Color cible, byte tolerance = 12, int minimum = 20)
    {
        var trouves = 0;
        var taille = image.PixelSize;
        for (var y = 0; y < taille.Height; y++)
        {
            for (var x = 0; x < taille.Width; x++)
            {
                var pixel = CaptureHeadless.Pixel(image, x, y);
                if (pixel.A > 200
                    && Math.Abs(pixel.R - cible.R) <= tolerance
                    && Math.Abs(pixel.G - cible.G) <= tolerance
                    && Math.Abs(pixel.B - cible.B) <= tolerance)
                {
                    if (++trouves >= minimum) return true;
                }
            }
        }

        return false;
    }

    private static Window FenetreAvecBouton(out Button bouton)
    {
        bouton = new Button
        {
            Content = "OK",
            Width = 80,
            Height = 32,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var fenetre = new Window
        {
            Width = 200,
            Height = 120,
            Background = Brushes.White,
            Content = bouton,
        };
        fenetre.Show();
        return fenetre;
    }

    [AvaloniaFact]
    public void AnneauDeFocusApparaitAuClavier()
    {
        var couleurAnneau = CouleurRessource("FocusRingBrush");
        var fenetre = FenetreAvecBouton(out _);

        // Rien n'a encore le focus : Tab l'attribue au premier élément
        // focusable (le seul de cette fenêtre) par navigation clavier.
        fenetre.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);

        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);
        Assert.True(
            ContientLaCouleur(image!, couleurAnneau),
            "Aucun pixel à la couleur de FocusRingBrush après une navigation au clavier (Tab) : l'anneau de focus ne s'affiche pas.");
    }

    [AvaloniaFact]
    public void AnneauDeFocusNApparaitPasAuPointeur()
    {
        var couleurAnneau = CouleurRessource("FocusRingBrush");
        var fenetre = FenetreAvecBouton(out _);

        // Le bouton est centré dans une fenêtre de 200x120 : son centre est
        // donc le centre de la fenêtre.
        var centre = new Point(100, 60);
        fenetre.MouseDown(centre, MouseButton.Left, RawInputModifiers.None);
        fenetre.MouseUp(centre, MouseButton.Left, RawInputModifiers.None);

        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);
        Assert.False(
            ContientLaCouleur(image!, couleurAnneau),
            "Des pixels à la couleur de FocusRingBrush apparaissent après un clic pointeur : la distinction :focus / :focus-visible n'est pas respectée.");
    }

    // ================= 4 et 5. .form-grid / .field-full (design-system.css:255-257) =================

    private static (Window Fenetre, Grid Grille, Border Champ1, Border Champ2) FormulaireDeDeuxChamps(double largeur)
    {
        var champ1 = new Border { Height = 20 };
        var champ2 = new Border { Height = 20 };
        Grid.SetColumn(champ1, 0);
        Grid.SetRow(champ1, 0);
        Grid.SetColumn(champ2, 1);
        Grid.SetRow(champ2, 0);

        var grille = new Grid { Classes = { "form-grid" }, Children = { champ1, champ2 } };
        var fenetre = new Window { Width = largeur, Height = 200, Content = grille };
        fenetre.Show();
        return (fenetre, grille, champ1, champ2);
    }

    [AvaloniaFact]
    public void FormGridPlaceLesChampsCoteACoteAuDessusDuSeuil()
    {
        var (_, _, champ1, champ2) = FormulaireDeDeuxChamps(900);

        // Même rangée : les deux champs doivent partager leur position Y.
        Assert.Equal(champ1.Bounds.Y, champ2.Bounds.Y, 1);
        // Côte à côte, pas superposés : champ2 commence après la fin de champ1.
        Assert.True(champ2.Bounds.X >= champ1.Bounds.X + champ1.Bounds.Width,
            $"champ2 (X={champ2.Bounds.X}) chevauche champ1 (X={champ1.Bounds.X}, largeur={champ1.Bounds.Width}) au lieu d'être à côté.");
        // L'écart entre les deux doit être celui du jeton Space4 (16px).
        Assert.Equal(16d, champ2.Bounds.X - (champ1.Bounds.X + champ1.Bounds.Width), 1);
    }

    [AvaloniaFact]
    public void FormGridEmpileLesChampsSousLeSeuilDe640Px()
    {
        var (_, _, champ1, champ2) = FormulaireDeDeuxChamps(500);

        // Rangées différentes : champ2 est sous champ1, pas à côté.
        Assert.True(champ2.Bounds.Y >= champ1.Bounds.Y + champ1.Bounds.Height,
            $"champ2 (Y={champ2.Bounds.Y}) ne se trouve pas sous champ1 (Y={champ1.Bounds.Y}, hauteur={champ1.Bounds.Height}) : le repli à 500px n'a pas eu lieu.");
        // Même colonne (alignés à gauche) : plus de deux colonnes séparées.
        Assert.Equal(champ1.Bounds.X, champ2.Bounds.X, 1);
    }

    [AvaloniaFact]
    public void FieldFullOccupeLaGrilleEntiere()
    {
        var champPlein = new Border { Height = 20, Classes = { "field-full" } };
        Grid.SetColumn(champPlein, 0);
        Grid.SetRow(champPlein, 0);

        var grille = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), Children = { champPlein } };
        var fenetre = new Window { Width = 900, Height = 200, Content = grille };
        fenetre.Show();

        Assert.Equal(2, Grid.GetColumnSpan(champPlein));

        Assert.True(
            Math.Abs(grille.Bounds.Width - champPlein.Bounds.Width) < 1,
            $"field-full occupe {champPlein.Bounds.Width}px alors que la grille en fait {grille.Bounds.Width} : il ne couvre pas les deux colonnes.");
    }

    // ================= prefers-reduced-motion (design-system.css:57-59) =================

    // Avalonia 12.1.2 n'expose aucune préférence système « mouvement réduit »
    // (vérifié par désassemblage de Avalonia.Base.dll : IPlatformSettings ne
    // porte que GetTapSize/GetDoubleTapSize/GetDoubleTapTime/HoldWaitDuration/
    // HotkeyConfiguration/GetColorValues — rien qui approche
    // prefers-reduced-motion, ni sur IPlatformSettings ni ailleurs dans
    // Avalonia.Base.dll ou Avalonia.Controls.dll : aucune trace de
    // "ReducedMotion" dans l'un ou l'autre). Il n'y a donc rien à câbler ici.
    // Report explicite au plan P5 (finition / passe accessibilité), plutôt
    // que de faire disparaître l'exigence sans laisser de trace.
    [AvaloniaFact(Skip = "prefers-reduced-motion : reporté au plan P5, Avalonia 12.1.2 n'expose aucune préférence système de mouvement réduit (voir commentaire ci-dessus).")]
    public void ReduitLesTransitionsSiLeSystemeLeDemande()
    {
    }
}
