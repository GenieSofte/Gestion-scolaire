using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using GenieSoft.Client.Controls;
using Xunit;
// Avalonia 12.1.2 déclare elle-même Avalonia.Controls.Spinner (classe interne
// abstraite au-dessus de NumericUpDown/DatePicker) : avec les deux `using`
// ci-dessus, « Spinner » nu est ambigu (CS0104). L'alias tranche en faveur du
// nôtre sans toucher au reste du fichier ni à la portée des deux `using`.
using Spinner = GenieSoft.Client.Controls.Spinner;

namespace GenieSoft.Client.Tests;

/// <summary>Compare des pixels aux couleurs du thème courant : séquentiel, sinon un test qui change le thème en parallèle le fait échouer.</summary>
[Collection("État applicatif statique séquentiel")]
public class BoutonTests
{
    private static (Button bouton, Window fenetre) Bouton(params string[] classes)
    {
        var bouton = new Button { Content = "Enregistrer" };
        foreach (var c in classes) bouton.Classes.Add(c);

        var fenetre = new Window { Width = 300, Height = 120, Content = bouton };
        fenetre.Show();
        fenetre.Measure(new Size(300, 120));
        fenetre.Arrange(new Rect(0, 0, 300, 120));
        return (bouton, fenetre);
    }

    // À 6 px du bord gauche, à mi-hauteur : toujours dans le padding, même si un test précédent a laissé un texte plus grand.
    private static Color PixelDeFond(Avalonia.Media.Imaging.WriteableBitmap image, Button bouton, Window fenetre)
    {
        var p = bouton.TranslatePoint(new Point(6, bouton.Bounds.Height / 2), fenetre)!.Value;
        return CaptureHeadless.Pixel(image, (int)p.X, (int)p.Y);
    }

    private static Color CouleurDeRessource(string cle)
    {
        Assert.True(
            Application.Current!.TryGetResource(
                cle, Application.Current.ActualThemeVariant, out var valeur),
            $"Ressource introuvable : {cle}");
        return Assert.IsType<ISolidColorBrush>(valeur, exactMatch: false).Color;
    }

    // Hauteurs relevées dans design-system.css:212 et :243.
    [AvaloniaTheory]
    [InlineData(new string[0], 38d)]
    [InlineData(new[] { "sm" }, 32d)]
    public void LeBoutonPorteLaHauteurDeSaTaille(string[] classes, double hauteurAttendue)
    {
        var (bouton, _) = Bouton(classes);
        Assert.Equal(hauteurAttendue, bouton.Bounds.Height, 1);
    }

    // .btn--icon rend le bouton carré : largeur = hauteur (design-system.css:244).
    [AvaloniaTheory]
    [InlineData(new[] { "icon" }, 38d)]
    [InlineData(new[] { "icon", "sm" }, 32d)]
    public void LeBoutonIconeEstCarre(string[] classes, double coteAttendu)
    {
        var (bouton, _) = Bouton(classes);
        Assert.Equal(coteAttendu, bouton.Bounds.Width, 1);
        Assert.Equal(coteAttendu, bouton.Bounds.Height, 1);
    }

    // Chaque variante peint son fond au repos. Sans cette vérification au
    // pixel, un Setter qui ne s'applique pas passerait inaperçu : le bouton
    // s'afficherait quand même, avec le fond du thème Fluent par défaut.
    [AvaloniaTheory]
    [InlineData("primary", "Sage600Brush")]
    [InlineData("secondary", "SurfaceBrush")]
    [InlineData("destructive", "SurfaceBrush")]
    public void ChaqueVarianteePeintSonFond(string classe, string cleAttendue)
    {
        var (bouton, fenetre) = Bouton(classe);
        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        // Le bouton est centré dans une fenêtre de 300x120 ; son centre est
        // donc au centre de la fenêtre. On y lit le fond, pas le texte : le
        // texte est centré lui aussi, donc on décale de 30 px vers la gauche
        // pour tomber dans la zone de padding, à l'intérieur du bouton.
        var pixel = PixelDeFond(image!, bouton, fenetre);
        Assert.Equal(CouleurDeRessource(cleAttendue), pixel);
    }

    // .btn--ghost n'a pas de fond au repos : il laisse voir la page derrière.
    [AvaloniaFact]
    public void LeBoutonFantomeNaPasDeFondAuRepos()
    {
        var (bouton, fenetre) = Bouton("ghost");
        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        var pixel = PixelDeFond(image!, bouton, fenetre);
        Assert.Equal(CouleurDeRessource("PaperBrush"), pixel);
    }

    // design-system.css:219 — un bouton désactivé prend --disabled-bg et
    // --disabled-ink, quelle que soit sa variante. Testé sur primary, celle
    // dont le fond au repos est le plus éloigné du fond désactivé.
    [AvaloniaFact]
    public void LeBoutonDesactivePrendLesCouleursDesactivees()
    {
        var (bouton, fenetre) = Bouton("primary");
        bouton.IsEnabled = false;
        fenetre.Measure(new Size(300, 120));
        fenetre.Arrange(new Rect(0, 0, 300, 120));

        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        var pixel = PixelDeFond(image!, bouton, fenetre);
        Assert.Equal(CouleurDeRessource("DisabledBgBrush"), pixel);
    }

    // Le rouet autonome de la section 12 mesure CheckboxSize (18), pas 16 :
    // les deux tailles coexistent dans la maquette et ne doivent pas être
    // unifiées. Ce test fige la taille par défaut du contrôle.
    [AvaloniaFact]
    public void LeRouetAutonomeMesureDixHuit()
    {
        var rouet = new Spinner();
        var fenetre = new Window { Width = 100, Height = 100, Content = rouet };
        fenetre.Show();
        fenetre.Measure(new Size(100, 100));
        fenetre.Arrange(new Rect(0, 0, 100, 100));

        Assert.Equal(18d, rouet.Bounds.Width, 1);
        Assert.Equal(18d, rouet.Bounds.Height, 1);
    }

    // L'anneau est OUVERT : un quart environ manque. Un anneau fermé
    // dessinerait la même chose à l'arrêt et personne ne verrait la
    // différence sur une capture ; on compte donc les pixels d'encre le long
    // du cercle plutôt que de vérifier qu'il y a « quelque chose ».
    [AvaloniaFact]
    public void LAnneauDuRouetEstOuvert()
    {
        var rouet = new Spinner { Size = 48 };
        var fenetre = new Window { Width = 100, Height = 100, Content = rouet };
        fenetre.Show();
        fenetre.Measure(new Size(100, 100));
        fenetre.Arrange(new Rect(0, 0, 100, 100));

        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        var fond = CaptureHeadless.Pixel(image!, 5, 5);
        var centre = new Point(50, 50);
        const double rayon = 23;   // 48/2 moins l'épaisseur du trait

        var surLAnneau = 0;
        var vides = 0;
        for (var deg = 0; deg < 360; deg += 2)
        {
            var rad = deg * Math.PI / 180.0;
            var x = (int)Math.Round(centre.X + rayon * Math.Cos(rad));
            var y = (int)Math.Round(centre.Y + rayon * Math.Sin(rad));
            if (CaptureHeadless.Pixel(image!, x, y) == fond) vides++;
            else surLAnneau++;
        }

        Assert.True(surLAnneau > 0, "Aucun trait détecté : le rouet ne se dessine pas.");
        Assert.True(vides > 20,
            $"Seulement {vides} points vides sur 180 le long du cercle : l'anneau " +
            "semble fermé. Le CSS le veut ouvert d'environ un quart de tour.");
        Assert.True(vides < 90,
            $"{vides} points vides sur 180 : le trou dépasse la moitié du tour, " +
            "ce n'est plus l'anneau de la maquette.");
    }

    // design-system.css:224-227 (état .btn.loading) — le libellé s'efface
    // sans quitter la mise en page : Opacity, pas IsVisible, pour que le
    // rouet se centre exactement où était le texte. Le rouet, lui, devient
    // visible. Sans ce test, un Setter d'Opacity ou d'IsVisible qui vise le
    // mauvais élément passerait inaperçu : le bouton continuerait à
    // s'afficher, juste sans jamais montrer d'attente.
    [AvaloniaFact]
    public void LeBoutonEnChargementEffaceLeLibelleEtMontreLeRouet()
    {
        var (bouton, _) = Bouton("primary", "loading");

        var rouet = bouton.GetVisualDescendants().OfType<Spinner>().FirstOrDefault();
        Assert.NotNull(rouet);
        Assert.True(rouet!.IsVisible, "Le rouet devrait être visible en .loading");

        var presentateur = bouton.GetVisualDescendants()
            .OfType<ContentPresenter>()
            .FirstOrDefault(cp => cp.Name == "PART_ContentPresenter");
        Assert.NotNull(presentateur);
        Assert.Equal(0d, presentateur!.Opacity);
    }

    // Hors .loading, le rouet du gabarit reste caché : sa seule présence
    // dans l'arbre visuel ne doit jamais se voir sur un bouton au repos.
    [AvaloniaFact]
    public void LeRouetResteCacheHorsChargement()
    {
        var (bouton, _) = Bouton("primary");
        var rouet = bouton.GetVisualDescendants().OfType<Spinner>().FirstOrDefault();
        Assert.NotNull(rouet);
        Assert.False(rouet!.IsVisible);
    }

    // design-system.css:224-227 — le trait du rouet suit Foreground, mais
    // Foreground lui-même diffère par variante : blanc (PaperBrush) sur un
    // fond plein (.primary), encre atténuée (InkMutedBrush) sur un fond
    // clair (.secondary), pour rester visible dans les deux cas.
    [AvaloniaTheory]
    [InlineData("primary", "PaperBrush")]
    [InlineData("secondary", "InkMutedBrush")]
    public void LeRouetEnChargementSuitLaCouleurDeSaVariante(string classe, string cleAttendue)
    {
        var (bouton, _) = Bouton(classe, "loading");
        var rouet = bouton.GetVisualDescendants().OfType<Spinner>().FirstOrDefault();
        Assert.NotNull(rouet);
        Assert.True(rouet!.IsVisible);

        var couleurRouet = Assert.IsType<ISolidColorBrush>(rouet!.Foreground, exactMatch: false).Color;
        Assert.Equal(CouleurDeRessource(cleAttendue), couleurRouet);
    }
}
