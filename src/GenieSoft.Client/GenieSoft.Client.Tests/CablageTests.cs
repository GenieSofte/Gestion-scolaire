using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using GenieSoft.Client;
using Xunit;

namespace GenieSoft.Client.Tests;

public class CablageTests
{
    [Fact]
    public void LAssemblyClientEstReferencee()
    {
        Assert.Equal("GenieSoft.Client", typeof(App).Assembly.GetName().Name);
    }

    [AvaloniaFact]
    public void UneFenetreHeadlessSeRendReellement()
    {
        var vert = Color.Parse("#2D6A4F");
        var fenetre = new Window
        {
            Width = 200,
            Height = 120,
            Background = new SolidColorBrush(vert),
        };
        fenetre.Show();

        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);
        Assert.Equal(200, image!.PixelSize.Width);
        Assert.Equal(120, image.PixelSize.Height);

        // La preuve du rendu est le pixel, jamais le poids du PNG : deflate
        // compresse un aplat de 24 000 pixels à ~400 octets, rendu réel ou non.
        Assert.Equal(vert, CaptureHeadless.Pixel(image, 100, 60));
        Assert.Equal(vert, CaptureHeadless.Pixel(image, 0, 0));
        Assert.Equal(1, CaptureHeadless.NombreDeCouleurs(image));

        // Le fichier s'écrit quand même : les tâches suivantes exportent des
        // images destinées à être regardées.
        var chemin = Path.Combine(Path.GetTempPath(), "geniesoft-cablage.png");
        image.Save(chemin, PngBitmapEncoderOptions.Default);
        Assert.True(new FileInfo(chemin).Length > 0, "Aucun PNG écrit sur le disque.");
    }
}
