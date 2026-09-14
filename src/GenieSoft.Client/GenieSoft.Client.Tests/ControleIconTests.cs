using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using GenieSoft.Client.Controls;
using Xunit;

namespace GenieSoft.Client.Tests;

public class ControleIconTests
{
    private static StreamGeometry Geometrie(string cle)
    {
        Assert.True(Application.Current!.TryFindResource(cle, out var valeur),
            $"Géométrie introuvable : {cle}");
        return (StreamGeometry)valeur!;
    }

    private static Window FenetreAvec(Control contenu)
    {
        var fenetre = new Window { Width = 60, Height = 60, Content = contenu };
        fenetre.Show();
        return fenetre;
    }

    [AvaloniaFact]
    public void LaTailleParDefautEstCelleDIconMd()
    {
        var icone = new Icon { Data = Geometrie("IconDashboard") };
        FenetreAvec(icone);

        // tokens.css : --icon-md: 20px
        Assert.Equal(20.0, icone.Size);
        Assert.Equal(20.0, icone.Bounds.Width, 1);
        Assert.Equal(20.0, icone.Bounds.Height, 1);
    }

    [AvaloniaFact]
    public void LaTailleDemandeeEstRespectee()
    {
        var icone = new Icon { Data = Geometrie("IconSearch"), Size = 16 };
        FenetreAvec(icone);

        // tokens.css : --icon-sm: 16px
        Assert.Equal(16.0, icone.Bounds.Width, 1);
        Assert.Equal(16.0, icone.Bounds.Height, 1);
    }

    /// <summary>
    /// Fenêtre 60×60 avec un fond blanc connu, pour les tests qui lisent des
    /// pixels précis. Le fond par défaut d'une Window suit le thème (non garanti
    /// blanc) : on le fixe explicitement pour ne pas dépendre de FluentTheme.
    /// </summary>
    private static Window FenetreBlancheAvec(Control contenu)
    {
        var fenetre = new Window { Width = 60, Height = 60, Background = Brushes.White, Content = contenu };
        fenetre.Show();
        return fenetre;
    }

    /// <summary>
    /// Largeur du trait, en pixels, mesurée le long d'une ligne de balayage
    /// horizontale qui traverse un bord vertical de la géométrie. Compte les
    /// pixels non-fond dans une fenêtre de ±6 px autour du centre attendu du
    /// bord — assez large pour englober le trait à Size=48 (bande mesurée : 4 px)
    /// sans jamais atteindre une autre arête du symbole (vérifié empiriquement :
    /// aucun pixel non-fond au-delà de ±2 px du centre à Size=24, ±2 px à Size=48).
    /// </summary>
    private static int LargeurDeBande(WriteableBitmap image, int y, int xCentre, Color fond)
    {
        var largeur = 0;
        for (var x = xCentre - 6; x <= xCentre + 6; x++)
        {
            if (CaptureHeadless.Pixel(image, x, y) != fond)
                largeur++;
        }
        return largeur;
    }

    [AvaloniaFact]
    public void LIconeSeDessineAuTraitPasEnRemplissage()
    {
        // IconDashboard, Size=48, fenêtre 60×60 centrée : décalage (60-48)/2=6,
        // échelle 48/24=2 (le Viewbox met à l'échelle le canevas 24×24 du symbole).
        // Le premier carré arrondi du symbole occupe [3,11]×[3,11] dans cet espace
        // 24×24 (M4.5,3 H9.5 ... A1.5,1.5 ... jusqu'à 3,9.5 — un carré à coins
        // arrondis de rayon 1.5).
        //   Centre du carré (7,7) -> pixel (6+7*2, 6+7*2) = (20,20) : à 6 px de
        //   toute arête, largement hors du trait (1,75 px de large à l'échelle 1,
        //   3,5 px à l'échelle 2) — doit rester le fond si fill:none est respecté.
        //   Bord haut du carré, loin des coins arrondis : segment droit y=3 pour
        //   x∈[4.5,9.5] -> x=7 (dans ce segment) donne le pixel (6+7*2, 6+3*2) =
        //   (20,12) : doit être le premier plan.
        // Coordonnées vérifiées empiriquement avant d'écrire l'assertion (voir
        // rapport, section "Tour de correction 1") : centre=(255,255,255) blanc,
        // bord=(18,33,27) = #12211B, sans mélange d'antialiasing sur ces deux
        // pixels précis (couverture pleine des deux côtés).
        var couleur = Color.Parse("#12211B");
        var icone = new Icon
        {
            Data = Geometrie("IconDashboard"),
            Size = 48,
            Foreground = new SolidColorBrush(couleur),
        };
        var fenetre = FenetreBlancheAvec(icone);
        var image = fenetre.CaptureRenderedFrame()!;

        var centre = CaptureHeadless.Pixel(image, 20, 20);
        Assert.Equal(Colors.White, centre);

        var bord = CaptureHeadless.Pixel(image, 20, 12);
        Assert.Equal(couleur, bord);
    }

    [AvaloniaFact]
    public void LaCouleurDuTraitVientDuForeground()
    {
        // Couleur distinctive du projet (DangerInk) — ne peut être confondue avec
        // InkBrush (#12211B), donc un Stroke figé dans le gabarit ferait échouer
        // cette assertion. Même point de bord que le test précédent : (20,12).
        var couleur = Color.Parse("#9B2C2C");
        var icone = new Icon
        {
            Data = Geometrie("IconDashboard"),
            Size = 48,
            Foreground = new SolidColorBrush(couleur),
        };
        var fenetre = FenetreBlancheAvec(icone);
        var image = fenetre.CaptureRenderedFrame()!;

        var bord = CaptureHeadless.Pixel(image, 20, 12);
        Assert.Equal(couleur, bord);
    }

    [AvaloniaFact]
    public void LEpaisseurDuTraitSuitLaTaille()
    {
        // Même arête verticale gauche du premier carré (x=3 dans l'espace 24×24,
        // segment droit y∈[4.5,9.5], on prend y=7) mesurée à deux tailles.
        // décalage=(60-Size)/2, échelle=Size/24 :
        //   Size=24 -> décalage=18, échelle=1  -> centre attendu (18+3, 18+7)=(21,25)
        //   Size=48 -> décalage=6,  échelle=2  -> centre attendu (6+6, 6+14)=(12,20)
        // Mesuré empiriquement avant d'écrire l'assertion (voir rapport) : bande de
        // 2 px à Size=24, 4 px à Size=48 — exactement ×2, StrokeThickness=1,75 suit
        // bien l'échelle du Viewbox comme un SVG.
        var couleur = Colors.Black;

        var icone24 = new Icon { Data = Geometrie("IconDashboard"), Size = 24, Foreground = new SolidColorBrush(couleur) };
        var image24 = FenetreBlancheAvec(icone24).CaptureRenderedFrame()!;
        var bande24 = LargeurDeBande(image24, y: 25, xCentre: 21, fond: Colors.White);

        var icone48 = new Icon { Data = Geometrie("IconDashboard"), Size = 48, Foreground = new SolidColorBrush(couleur) };
        var image48 = FenetreBlancheAvec(icone48).CaptureRenderedFrame()!;
        var bande48 = LargeurDeBande(image48, y: 20, xCentre: 12, fond: Colors.White);

        Assert.True(bande24 > 0, "Aucun trait détecté à Size=24 : la sonde a raté l'arête.");

        // Tolérance ±25 % autour de ×2 : encaisse l'antialiasing (qui peut faire
        // basculer un pixel de bord d'un côté ou de l'autre du seuil de détection)
        // sans admettre un trait qui ne suivrait pas l'échelle (ex. un trait à
        // épaisseur fixe en pixels resterait à bande24≈bande48, ratio proche de 1,
        // et échouerait la borne basse ci-dessous).
        Assert.True(bande48 > bande24,
            $"Le trait ne s'épaissit pas avec la taille : bande24={bande24}, bande48={bande48}.");
        Assert.True(bande48 >= bande24 * 1.5 && bande48 <= bande24 * 2.5,
            $"Le trait ne double pas avec la taille (±25 %) : bande24={bande24}, bande48={bande48}.");
    }

    /// <summary>
    /// design-system.css:31 pose « .icon { stroke: currentColor } » et il
    /// n'existe nulle part de règle « .btn .icon { color: … } » : les icônes de
    /// boutons tirent leur couleur UNIQUEMENT de l'héritage
    /// (.btn--primary { color: var(--paper) }, .btn--ghost { color:
    /// var(--ink-muted) }, .btn--destructive { color: var(--danger) }…).
    ///
    /// Un Setter de ControlTheme prime sur une valeur héritée : tant que le
    /// gabarit posait Foreground="{DynamicResource InkBrush}", currentColor
    /// était perdu et une icône sur bouton primaire sortait en #12211B sur
    /// #2D6A4F — 1,9:1, illisible.
    ///
    /// Le test lit un pixel, pas la propriété : le défaut porte sur la valeur
    /// qui GAGNE, et une assertion sur Foreground seule passerait aussi bien
    /// avec un Stroke figé dans le gabarit.
    /// </summary>
    [AvaloniaFact]
    public void LIconeHeriteLaCouleurDeSonParent()
    {
        // Même sonde que LaCouleurDuTraitVientDuForeground — icône 48 centrée
        // dans une fenêtre 60×60, bord haut du premier carré au pixel (20,12) —
        // mais la couleur n'est plus posée sur l'icône : elle est posée sur le
        // parent, et doit descendre par héritage.
        var couleur = Color.Parse("#9B2C2C");
        var icone = new Icon { Data = Geometrie("IconDashboard"), Size = 48 };
        var parent = new Border { Child = icone };
        parent.SetValue(TextElement.ForegroundProperty, new SolidColorBrush(couleur));

        var fenetre = FenetreBlancheAvec(parent);
        var image = fenetre.CaptureRenderedFrame()!;

        Assert.Equal(couleur, CaptureHeadless.Pixel(image, 20, 12));
    }

    [AvaloniaFact]
    public void LIconeDUnBoutonHeriteLaCouleurDuBouton()
    {
        // Le cas réel de .btn--primary : le bouton porte la couleur, l'icône
        // ne porte rien. Bouton dénudé (ni fond, ni bordure, ni marge
        // intérieure) pour que l'icône tombe exactement là où la sonde
        // ci-dessus l'attend.
        var couleur = Color.Parse("#9B2C2C");
        var icone = new Icon { Data = Geometrie("IconDashboard"), Size = 48 };
        var bouton = new Button
        {
            Content = icone,
            Foreground = new SolidColorBrush(couleur),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
        };

        var fenetre = FenetreBlancheAvec(bouton);
        var image = fenetre.CaptureRenderedFrame()!;

        Assert.Equal(couleur, CaptureHeadless.Pixel(image, 20, 12));
    }

    /// <summary>Couleur d'encre du thème clair, lue dans le dictionnaire de
    /// thème plutôt qu'écrite en dur : c'est bien la valeur du thème que ces
    /// tests exigent au pixel, pas une constante recopiée. TryFindResource
    /// échouerait en silence sur une ressource de ThemeDictionaries — d'où
    /// l'appel qui passe la variante.</summary>
    private static Color EncreDuThemeClair()
    {
        Assert.True(
            Application.Current!.TryGetResource("InkBrush", ThemeVariant.Light, out var valeur),
            "InkBrush introuvable dans le thème clair.");
        var encre = ((ISolidColorBrush)valeur!).Color;

        // tokens.css : --ink: #12211B. Sans cette garde, le test passerait tout
        // seul le jour où l'encre vaudrait le noir par défaut de TextElement.
        Assert.Equal(Color.Parse("#12211B"), encre);
        return encre;
    }

    /// <summary>
    /// design-system.css:12 pose « body { color: var(--ink) } » : dans la
    /// maquette, l'encre est donnée UNE fois, globalement, et tout en hérite.
    /// La transposition est un Style d'application sur :is(TopLevel) dans
    /// App.axaml — pas un attribut répété sur chaque racine de vue, qu'il
    /// suffirait d'oublier pour qu'une icône sorte en noir pur (#000000, le
    /// défaut de TextElement.Foreground) au lieu de l'encre #12211B.
    ///
    /// Le test lit un pixel, pas la propriété : le défaut porte sur la valeur
    /// qui GAGNE. Une icône dans une fenêtre nue, sans aucun Foreground posé
    /// nulle part.
    /// </summary>
    [AvaloniaFact]
    public void UneIconeSansAncetreColoreSortEnEncreDuTheme()
    {
        // Variante fixée explicitement : d'autres tests de la suite changent
        // RequestedThemeVariant et ne le restaurent pas.
        Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
        var encre = EncreDuThemeClair();

        // Même sonde que LaCouleurDuTraitVientDuForeground : icône 48 centrée
        // dans une fenêtre 60×60, bord haut du premier carré au pixel (20,12).
        var icone = new Icon { Data = Geometrie("IconDashboard"), Size = 48 };
        var fenetre = FenetreBlancheAvec(icone);
        var image = fenetre.CaptureRenderedFrame()!;

        Assert.Equal(encre, CaptureHeadless.Pixel(image, 20, 12));
    }

    private sealed class FenetreDerivee : Window;

    /// <summary>
    /// Le même contrôle sur une sous-classe de Window, parce que c'est ce que
    /// l'application livre : MainWindow dérive de Window. Un sélecteur de type
    /// nu (« Window ») ne vise que le type exact et laisserait MainWindow en
    /// noir alors que le test ci-dessus passerait — d'où :is(TopLevel), qui
    /// vise aussi les sous-classes, et la racine sans fenêtre des hôtes
    /// mobiles et navigateur.
    /// </summary>
    [AvaloniaFact]
    public void UneIconeDansUneSousClasseDeFenetreSortAussiEnEncre()
    {
        Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
        var encre = EncreDuThemeClair();

        var icone = new Icon { Data = Geometrie("IconDashboard"), Size = 48 };
        var fenetre = new FenetreDerivee
        {
            Width = 60,
            Height = 60,
            Background = Brushes.White,
            Content = icone,
        };
        fenetre.Show();
        var image = fenetre.CaptureRenderedFrame()!;

        Assert.Equal(encre, CaptureHeadless.Pixel(image, 20, 12));
    }

    [AvaloniaFact]
    public void LaTailleResteFixeMemeAvecUnAlignementEtire()
    {
        // Défaut latent visé : HorizontalAlignment/VerticalAlignment="Stretch" posé
        // sur l'instance doit rester sans effet sur la taille de l'icône, qui reste
        // gouvernée par Size — sans quoi une future icône stretchée dans un
        // conteneur plus grand se remettrait à remplir tout l'espace disponible.
        var icone = new Icon
        {
            Data = Geometrie("IconDashboard"),
            Size = 20,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
        };
        FenetreAvec(icone);

        Assert.Equal(20.0, icone.Bounds.Width, 1);
        Assert.Equal(20.0, icone.Bounds.Height, 1);
    }

    [AvaloniaFact]
    public void UneIconeAElementPleinAcceptSaSecondeGeometrie()
    {
        var icone = new Icon
        {
            Data = Geometrie("IconAlertCircle"),
            SolidData = Geometrie("IconAlertCircleSolid"),
            Size = 48,
        };
        FenetreAvec(icone);

        Assert.NotNull(icone.SolidData);
        Assert.Equal(48.0, icone.Bounds.Width, 1);
    }
}
