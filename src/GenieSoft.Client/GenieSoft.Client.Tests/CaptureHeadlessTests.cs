using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Xunit;

namespace GenieSoft.Client.Tests;

public class CaptureHeadlessTests
{
    private static WriteableBitmap Capturer(Color fond, Control? contenu = null)
    {
        var fenetre = new Window
        {
            Width = 80,
            Height = 40,
            Background = new SolidColorBrush(fond),
            Content = contenu,
        };
        fenetre.Show();
        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);
        return image!;
    }

    // Ce test existe d'abord pour lui-même, mais aussi parce qu'il est le
    // deuxième [AvaloniaFact] de l'assembly : sa seule présence prouve que
    // plusieurs tests headless coexistent.
    [AvaloniaFact]
    public void UnFondUniNeCompteQuUneCouleur()
    {
        var image = Capturer(Color.Parse("#FBFAF7"));
        Assert.Equal(1, CaptureHeadless.NombreDeCouleurs(image));
    }

    [AvaloniaFact]
    public void UnTraceAugmenteLeNombreDeCouleurs()
    {
        var image = Capturer(
            Color.Parse("#FBFAF7"),
            new Border
            {
                Width = 40,
                Height = 20,
                Background = new SolidColorBrush(Color.Parse("#2D6A4F")),
                CornerRadius = new CornerRadius(6),
            });

        // Fond + rectangle + antialiasing des coins arrondis : bien plus d'une teinte.
        Assert.True(CaptureHeadless.NombreDeCouleurs(image) > 2,
            "Le contenu ne s'est pas dessiné : la capture est un aplat.");
    }

    [AvaloniaFact]
    public void LaCouleurLueCorrespondAuFond()
    {
        var bleu = Color.Parse("#2B5F8A");
        Assert.Equal(bleu, CaptureHeadless.Pixel(Capturer(bleu), 40, 20));
    }
}
