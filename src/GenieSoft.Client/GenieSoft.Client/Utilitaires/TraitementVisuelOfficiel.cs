using System;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using SkiaSharp;

namespace GenieSoft.Client.Utilitaires;

/// <summary>Une signature ou un cachet prêts à enregistrer (PNG au fond transparent), ou la raison claire du refus.</summary>
public sealed record ResultatVisuelOfficiel(byte[]? Png, string? Erreur)
{
    public static ResultatVisuelOfficiel Refuse(string erreur) => new(null, erreur);
}

/// <summary>
/// Prépare la signature ou le cachet photographiés ou scannés sur une feuille blanche (RAPPORT.md §127.5, lot 4), avant qu'ils n'atteignent le
/// ViewModel :
/// <list type="bullet">
/// <item>5 Mo au plus, type reconnu d'après les octets (PNG ou JPEG), fichier complet (piège du §93 : le décodeur accepte un fichier tronqué) ;</item>
/// <item>dimensions lues dans l'en-tête et bornées AVANT le décodage (une image de quelques Ko peut annoncer des milliards de pixels) ;</item>
/// <item>le fond clair devient transparent, l'encre garde sa couleur (le cachet violet reste violet) ;</item>
/// <item>recadrage au trait, puis 600 px au plus de côté ;</item>
/// <item>réencodage en PNG : métadonnées (EXIF, position GPS) et tout contenu caché dans le fichier disparaissent.</item>
/// </list>
/// Vit dans le projet Client parce que le décodage d'image est une dépendance de plateforme (même raison que <see cref="PreparateurLogo"/>).
/// </summary>
public static class TraitementVisuelOfficiel
{
    /// <summary>Poids maximal du fichier choisi : 5 Mo.</summary>
    public const int TailleMaxOctets = 5_000_000;

    /// <summary>Au-delà, l'image n'est pas décodée (une photo de téléphone fait 12 à 50 millions de pixels).</summary>
    private const long PixelsMax = 60_000_000;

    /// <summary>Plus clair que ce seuil (luminance sur 255), un pixel est du papier : transparent. Plus foncé que <see cref="SeuilEncre"/>, de l'encre :
    /// opaque. Entre les deux, la transparence est progressive, pour garder des bords de trait doux.</summary>
    private const double SeuilPapier = 215;
    private const double SeuilEncre = 140;

    /// <summary>Un pixel compte dans le recadrage dès cette opacité (sur 255).</summary>
    private const byte AlphaTrait = 32;

    public static ResultatVisuelOfficiel Traiter(byte[] contenu, TypeVisuelOfficiel type)
    {
        var de = type == TypeVisuelOfficiel.Cachet ? "du cachet" : "de la signature";
        var le = VisuelOfficiel.Designation(type);
        if (contenu.Length > TailleMaxOctets)
            return ResultatVisuelOfficiel.Refuse($"L'image {de} est trop lourde : 5 Mo au plus. Réduisez-la ou scannez-la à 300 ppp.");
        if (!EstPngOuJpeg(contenu))
            return ResultatVisuelOfficiel.Refuse(
                $"Ce fichier n'est pas une image PNG ou JPEG : photographiez ou scannez {le}, puis choisissez l'image obtenue.");
        if (!PreparateurLogo.ContenuComplet(contenu))
            return ResultatVisuelOfficiel.Refuse($"L'image {de} est incomplète (copie interrompue ?) : choisissez de nouveau le fichier.");

        try
        {
            using var codec = SKCodec.Create(new SKMemoryStream(contenu));
            if (codec is null)
                return ResultatVisuelOfficiel.Refuse($"L'image {de} est illisible : choisissez une image PNG ou JPEG valide.");
            if ((long)codec.Info.Width * codec.Info.Height > PixelsMax)
                return ResultatVisuelOfficiel.Refuse($"L'image {de} est trop grande : réduisez-la à moins de 60 millions de pixels, puis réessayez.");

            var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
            using var source = new SKBitmap(info);
            var etat = codec.GetPixels(info, source.GetPixels());
            if (etat is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
                return ResultatVisuelOfficiel.Refuse($"L'image {de} est illisible : choisissez une image PNG ou JPEG valide.");

            var cadre = RetirerFond(source);
            if (cadre is not { } rect)
                return ResultatVisuelOfficiel.Refuse(
                    $"Aucun trait n'a été trouvé sur l'image {de} : photographiez-la nettement, sur une feuille blanche, puis réessayez.");

            using var recadree = new SKBitmap(new SKImageInfo(rect.Width, rect.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul));
            if (!source.ExtractSubset(recadree, rect))
                return ResultatVisuelOfficiel.Refuse($"L'image {de} n'a pas pu être préparée : réessayez.");

            using var finale = Reduire(recadree);
            using var image = SKImage.FromBitmap(finale);
            using var png = image.Encode(SKEncodedImageFormat.Png, 100);
            return new ResultatVisuelOfficiel(png.ToArray(), null);
        }
        catch (Exception)
        {
            return ResultatVisuelOfficiel.Refuse($"L'image {de} est illisible : choisissez une image PNG ou JPEG valide.");
        }
    }

    private static bool EstPngOuJpeg(ReadOnlySpan<byte> contenu) =>
        (contenu.Length >= 8 && contenu[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        || (contenu.Length >= 3 && contenu[0] == 0xFF && contenu[1] == 0xD8 && contenu[2] == 0xFF);

    /// <summary>Rend le papier transparent (opacité d'après la luminance, la couleur de l'encre est gardée) ; renvoie le cadre du trait, avec une
    /// petite marge, ou null s'il n'y a aucun trait.</summary>
    private static SKRectI? RetirerFond(SKBitmap bitmap)
    {
        int gauche = int.MaxValue, haut = int.MaxValue, droite = -1, bas = -1;
        var pixels = bitmap.Pixels;
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                var i = y * bitmap.Width + x;
                var p = pixels[i];
                var luminance = 0.299 * p.Red + 0.587 * p.Green + 0.114 * p.Blue;
                var opacite = Math.Clamp((SeuilPapier - luminance) / (SeuilPapier - SeuilEncre), 0, 1) * (p.Alpha / 255.0);
                var alpha = (byte)Math.Round(opacite * 255);
                pixels[i] = p.WithAlpha(alpha);
                if (alpha < AlphaTrait) continue;
                gauche = Math.Min(gauche, x);
                droite = Math.Max(droite, x);
                haut = Math.Min(haut, y);
                bas = Math.Max(bas, y);
            }
        }

        bitmap.Pixels = pixels;
        if (droite < 0) return null;

        const int marge = 4;
        return new SKRectI(
            Math.Max(0, gauche - marge), Math.Max(0, haut - marge), Math.Min(bitmap.Width, droite + 1 + marge), Math.Min(bitmap.Height, bas + 1 + marge));
    }

    /// <summary>600 px au plus de côté, proportions gardées ; une copie à l'identique si l'image est déjà assez petite.</summary>
    private static SKBitmap Reduire(SKBitmap bitmap)
    {
        var cote = Math.Max(bitmap.Width, bitmap.Height);
        var ratio = cote > VisuelOfficiel.DimensionMax ? (double)VisuelOfficiel.DimensionMax / cote : 1.0;
        var cible = new SKImageInfo(
            Math.Max(1, (int)Math.Round(bitmap.Width * ratio)), Math.Max(1, (int)Math.Round(bitmap.Height * ratio)),
            SKColorType.Rgba8888, SKAlphaType.Unpremul);
        return bitmap.Resize(cible, new SKSamplingOptions(SKCubicResampler.Mitchell));
    }
}
