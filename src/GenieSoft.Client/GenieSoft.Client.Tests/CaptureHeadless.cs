using System.Runtime.InteropServices;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Lit le contenu réel d'une image capturée en headless.
///
/// La taille du fichier PNG n'est PAS une preuve de rendu : PNG/deflate
/// compresse un aplat de 24 000 pixels à environ 400 octets, que le rendu
/// soit réel ou non. Toute vérification de rendu passe donc par le pixel.
/// </summary>
public static class CaptureHeadless
{
    public static Color Pixel(WriteableBitmap image, int x, int y)
    {
        using var tampon = image.Lock();
        var ligne = new byte[tampon.RowBytes];
        Marshal.Copy(tampon.Address + (y * tampon.RowBytes), ligne, 0, tampon.RowBytes);
        return LirePixel(ligne, x * 4, tampon.Format);
    }

    /// <summary>
    /// Nombre de couleurs distinctes dans l'image. Sert à prouver qu'un tracé
    /// a réellement eu lieu : un fond seul donne 1, un fond plus un trait
    /// antialiasé en donne beaucoup plus.
    /// </summary>
    public static int NombreDeCouleurs(WriteableBitmap image)
    {
        using var tampon = image.Lock();
        var couleurs = new HashSet<uint>();
        var ligne = new byte[tampon.RowBytes];

        for (var y = 0; y < tampon.Size.Height; y++)
        {
            Marshal.Copy(tampon.Address + (y * tampon.RowBytes), ligne, 0, tampon.RowBytes);
            for (var x = 0; x < tampon.Size.Width; x++)
            {
                couleurs.Add(LirePixel(ligne, x * 4, tampon.Format).ToUInt32());
            }
        }

        return couleurs.Count;
    }

    private static Color LirePixel(byte[] ligne, int decalage, PixelFormat format)
    {
        if (format == PixelFormats.Rgba8888)
            return Color.FromArgb(ligne[decalage + 3], ligne[decalage], ligne[decalage + 1], ligne[decalage + 2]);

        if (format == PixelFormats.Bgra8888)
            return Color.FromArgb(ligne[decalage + 3], ligne[decalage + 2], ligne[decalage + 1], ligne[decalage]);

        throw new NotSupportedException(
            $"CaptureHeadless ne sait décoder que les formats 32 bits par pixel Rgba8888 ou " +
            $"Bgra8888. Format réellement rencontré : '{format}' ({format.BitsPerPixel} bits par " +
            "pixel). Ajouter une branche de décodage explicite pour ce format dans " +
            $"{nameof(CaptureHeadless)}.{nameof(LirePixel)} plutôt que de supposer un agencement " +
            "d'octets — un mauvais décodage silencieux invaliderait toutes les assertions de pixel " +
            "de ce projet.");
    }
}
