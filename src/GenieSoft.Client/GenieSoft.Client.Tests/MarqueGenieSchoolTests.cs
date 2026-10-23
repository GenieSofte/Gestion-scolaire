using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using GenieSoft.Client.Controls;
using SkiaSharp;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Marque GénieSchool (RAPPORT.md §126) : la variante suit le fond, le logo reste lisible sur le vert de la barre latérale
/// et de la connexion, et plus aucun « G » en texte ne subsiste à la place du logo.</summary>
[Collection("État applicatif statique séquentiel")]
public class MarqueGenieSchoolTests
{
    private static readonly Color FondVert = Color.Parse("#1E4636");

    private static (MarqueGenieSchool Marque, Window Fenetre) Afficher(VarianteMarque variante, bool sombre, double taille = 32)
    {
        var marque = new MarqueGenieSchool { Variante = variante, Taille = taille };
        var fenetre = new Window
        {
            Width = 300,
            Height = 300,
            Content = marque,
            RequestedThemeVariant = sombre ? ThemeVariant.Dark : ThemeVariant.Light,
        };
        fenetre.Show();
        Dispatcher.UIThread.RunJobs();
        return (marque, fenetre);
    }

    [AvaloniaTheory]
    [InlineData(false, VarianteMarque.Couleur)]
    [InlineData(true, VarianteMarque.Inversee)]
    public void LaVarianteAutoSuitLeThemeDeLaFenetre(bool sombre, VarianteMarque attendue)
    {
        var (marque, fenetre) = Afficher(VarianteMarque.Auto, sombre);
        try
        {
            Assert.Equal(attendue, marque.VarianteEffective);
            Assert.NotNull(marque.Source);

            // Le changement de thème en cours de session change aussi l'image affichée.
            var avant = marque.Source;
            fenetre.RequestedThemeVariant = sombre ? ThemeVariant.Light : ThemeVariant.Dark;
            Dispatcher.UIThread.RunJobs();
            Assert.NotEqual(attendue, marque.VarianteEffective);
            Assert.NotSame(avant, marque.Source);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(VarianteMarque.Couleur, false)]
    [InlineData(VarianteMarque.Couleur, true)]
    [InlineData(VarianteMarque.Inversee, false)]
    [InlineData(VarianteMarque.Inversee, true)]
    public void UneVarianteImposeeNeSuitPasLeTheme(VarianteMarque imposee, bool sombre)
    {
        var (marque, fenetre) = Afficher(imposee, sombre);
        try
        {
            Assert.Equal(imposee, marque.VarianteEffective);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public void LaTailleFixeLeCoteDeLaMarque()
    {
        var (marque, fenetre) = Afficher(VarianteMarque.Couleur, sombre: false, taille: 44);
        try
        {
            Assert.Equal(44, marque.Width);
            Assert.Equal(44, marque.Height);
            Assert.Equal(new Size(44, 44), marque.DesiredSize);

            marque.Taille = 72;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(72, marque.Width);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public void LaMarqueNEstPasCliquableEtPorteLeNomDuProduit()
    {
        var (marque, fenetre) = Afficher(VarianteMarque.Inversee, sombre: false);
        try
        {
            Assert.False(marque.IsHitTestVisible);
            Assert.Equal("GénieSchool", Avalonia.Automation.AutomationProperties.GetName(marque));
        }
        finally
        {
            fenetre.Close();
        }
    }

    private static SKBitmap Decoder(string fichier)
    {
        using var flux = AssetLoader.Open(new Uri($"avares://GenieSoft.Client/Assets/Marque/{fichier}"));
        return SKBitmap.Decode(flux)!;
    }

    /// <summary>Couleur moyenne du dessin, sans l'accent jaune ni la transparence.</summary>
    private static Color CouleurDuTrait(SKBitmap image)
    {
        long r = 0, g = 0, b = 0, n = 0;
        for (var y = 0; y < image.Height; y += 2)
        {
            for (var x = 0; x < image.Width; x += 2)
            {
                var p = image.GetPixel(x, y);
                var jaune = p.Red > 200 && p.Green > 120 && p.Blue < 80;
                if (p.Alpha < 250 || jaune)
                {
                    continue;
                }

                r += p.Red;
                g += p.Green;
                b += p.Blue;
                n++;
            }
        }

        Assert.True(n > 1000, "Le dessin n'a pas de trait opaque : le fichier est vide ou entièrement transparent.");
        return Color.FromRgb((byte)(r / n), (byte)(g / n), (byte)(b / n));
    }

    [AvaloniaFact]
    public void LaMarqueInverseeSeDetacheDuVertDeLaBarreEtCelleEnCouleurNonCEstPourQuoiElleExiste()
    {
        using var inversee = Decoder("marque-inversee.png");
        using var couleur = Decoder("marque-couleur.png");

        var ratioInversee = ContrasteWcag.Ratio(CouleurDuTrait(inversee), FondVert);
        var ratioCouleur = ContrasteWcag.Ratio(CouleurDuTrait(couleur), FondVert);

        Assert.True(ratioInversee >= ContrasteWcag.SeuilTresLisible, $"Marque inversée sur le vert : {ratioInversee:F2}:1.");
        Assert.True(ratioCouleur < ContrasteWcag.SeuilForme,
            $"Marque en couleur sur le vert : {ratioCouleur:F2}:1. Si ce ratio devient suffisant, la variante inversée n'a plus de raison d'être.");
    }

    [AvaloniaTheory]
    [InlineData("marque-couleur.png")]
    [InlineData("marque-inversee.png")]
    public void LAccentJauneEstConserveDansLesDeuxVariantes(string fichier)
    {
        using var image = Decoder(fichier);
        var jaunes = 0;
        for (var y = 0; y < image.Height; y += 2)
        {
            for (var x = 0; x < image.Width; x += 2)
            {
                var p = image.GetPixel(x, y);
                if (p.Alpha > 240 && p.Red > 200 && p.Green > 120 && p.Blue < 80)
                {
                    jaunes++;
                }
            }
        }

        Assert.True(jaunes > 300, $"{fichier} : l'accent jaune a disparu ({jaunes} pixels).");
        Assert.Equal(512, image.Width);
        Assert.Equal(512, image.Height);
    }

    /// <summary>Dossier GenieSoft.Client (celui qui porte Views/ et Resources/), retrouvé en remontant depuis le binaire de test.</summary>
    private static string DossierClient()
    {
        var dossier = new DirectoryInfo(AppContext.BaseDirectory);
        while (dossier is not null)
        {
            var candidat = Path.Combine(dossier.FullName, "GenieSoft.Client", "Views", "Auth");
            if (Directory.Exists(candidat))
            {
                return Path.Combine(dossier.FullName, "GenieSoft.Client");
            }

            dossier = dossier.Parent;
        }

        throw new DirectoryNotFoundException("Dossier GenieSoft.Client introuvable depuis " + AppContext.BaseDirectory);
    }

    [Theory]
    [InlineData("Views/Auth/ConnexionView.axaml")]
    [InlineData("Views/Auth/PremiereConnexionView.axaml")]
    [InlineData("Views/Auth/AmorcageView.axaml")]
    [InlineData("Views/Auth/MotDePasseOublieView.axaml")]
    [InlineData("Resources/Controls/AppShell.axaml")]
    [InlineData("Resources/Controls/PortalShell.axaml")]
    public void AucunGEnTexteNeRemplaceLeLogo(string vue)
    {
        var source = File.ReadAllText(Path.Combine(DossierClient(), vue));

        Assert.DoesNotContain("Text=\"G\"", source);
        Assert.Contains("controls:MarqueGenieSchool", source);
    }

    [Theory]
    [InlineData("Views/Auth/ConnexionView.axaml")]
    [InlineData("Views/Auth/PremiereConnexionView.axaml")]
    [InlineData("Views/Auth/AmorcageView.axaml")]
    [InlineData("Views/Auth/MotDePasseOublieView.axaml")]
    public void LePanneauVertDesEcransDAccesPorteLaMarqueInverseeEtSonFiligrane(string vue)
    {
        var source = File.ReadAllText(Path.Combine(DossierClient(), vue));

        // Marque d'en-tête + filigrane : deux marques, toutes deux inversées (le fond du panneau est vert dans les deux thèmes).
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(source, "<controls:MarqueGenieSchool").Count);
        Assert.DoesNotContain("<controls:MarqueGenieSchool Variante=\"Couleur\"", source);
        Assert.Contains("ClipToBounds=\"True\"", source);
        Assert.Contains("AutomationProperties.AccessibilityView=\"Raw\"", source);
    }

    [AvaloniaFact]
    public void LaFenetrePrincipaleNePorteQueLIconeGenieSchool()
    {
        var source = File.ReadAllText(Path.Combine(DossierClient(), "Views/MainWindow.axaml"));

        Assert.Contains("Icon=\"/Assets/Marque/icone-application.png\"", source);
        Assert.DoesNotContain("avalonia-logo", source);

        // L'icône est bien embarquée : sa résolution échoue sinon à l'ouverture de la fenêtre.
        using var flux = AssetLoader.Open(new Uri("avares://GenieSoft.Client/Assets/Marque/icone-application.png"));
        Assert.True(flux.Length > 1000);
    }
}
