using System;
using GenieSoft.Domain.Entities;
using SkiaSharp;

namespace GenieSoft.Client.Utilitaires;

/// <summary>Une photo d'élève prête à enregistrer (JPEG 600 × 800), ou la raison claire du refus.</summary>
public sealed record ResultatPhotoEleve(byte[]? Jpeg, string? Erreur)
{
    public static ResultatPhotoEleve Refuse(string erreur) => new(null, erreur);
}

/// <summary>
/// Normalise la photo d'identité d'un élève (RAPPORT.md §127.6, lot 5), avant qu'elle n'atteigne la base :
/// <list type="bullet">
/// <item>5 Mo au plus, type reconnu d'après les octets (JPEG ou PNG), fichier complet ;</item>
/// <item>dimensions lues dans l'en-tête et bornées AVANT le décodage ;</item>
/// <item>orientation du téléphone appliquée (EXIF), sinon la photo sortirait couchée ;</item>
/// <item>recadrage 3:4, centré en largeur et légèrement remonté (le visage est dans le haut d'une photo d'identité), puis 600 × 800 px ;</item>
/// <item>réencodage en JPEG de 120 Ko au plus : métadonnées (EXIF, position GPS) et tout contenu caché disparaissent.</item>
/// </list>
/// Vit dans le projet Client parce que le décodage d'image est une dépendance de plateforme (même raison que <see cref="TraitementVisuelOfficiel"/>).
/// </summary>
public static class TraitementPhotoEleve
{
    public const int TailleMaxOctets = 5 * 1024 * 1024;

    /// <summary>Poids visé de la photo enregistrée.</summary>
    public const int TailleCibleOctets = 120 * 1024;

    private const long PixelsMax = 60_000_000;

    /// <summary>En dessous, la photo serait floue sur la carte imprimée à 300 ppp.</summary>
    private const int LargeurMin = 150;
    private const int HauteurMin = 200;

    /// <summary>Part de la hauteur en trop retirée en haut : 30 %, le reste en bas.</summary>
    private const double PartHaut = 0.3;

    public static ResultatPhotoEleve Traiter(byte[] contenu)
    {
        if (contenu.Length > TailleMaxOctets)
            return ResultatPhotoEleve.Refuse("La photo est trop lourde : 5 Mo au plus. Réduisez-la, puis réessayez.");
        if (!EstPngOuJpeg(contenu))
            return ResultatPhotoEleve.Refuse("Ce fichier n'est pas une photo JPEG ou PNG : choisissez la photo de l'élève.");
        if (!PreparateurLogo.ContenuComplet(contenu))
            return ResultatPhotoEleve.Refuse("La photo est incomplète (copie interrompue ?) : choisissez de nouveau le fichier.");

        try
        {
            using var codec = SKCodec.Create(new SKMemoryStream(contenu));
            if (codec is null)
                return ResultatPhotoEleve.Refuse("La photo est illisible : choisissez une image JPEG ou PNG valide.");
            if ((long)codec.Info.Width * codec.Info.Height > PixelsMax)
                return ResultatPhotoEleve.Refuse("La photo est trop grande : réduisez-la à moins de 60 millions de pixels, puis réessayez.");

            var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
            using var decodee = new SKBitmap(info);
            var etat = codec.GetPixels(info, decodee.GetPixels());
            if (etat is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
                return ResultatPhotoEleve.Refuse("La photo est illisible : choisissez une image JPEG ou PNG valide.");

            using var orientee = Orienter(decodee, codec.EncodedOrigin);
            if (orientee.Width < LargeurMin || orientee.Height < HauteurMin)
                return ResultatPhotoEleve.Refuse(
                    $"La photo est trop petite ({orientee.Width} × {orientee.Height} pixels) : elle serait floue sur la carte. Il faut au moins {LargeurMin} × {HauteurMin} pixels.");

            using var finale = Recadrer(orientee);
            using var image = SKImage.FromBitmap(finale);
            for (var qualite = 90; qualite >= 40; qualite -= 10)
            {
                using var jpeg = image.Encode(SKEncodedImageFormat.Jpeg, qualite);
                if (jpeg.Size <= TailleCibleOctets || qualite == 40)
                    return jpeg.Size <= PhotoEleve.TailleMaxOctets
                        ? new ResultatPhotoEleve(jpeg.ToArray(), null)
                        : ResultatPhotoEleve.Refuse("La photo n'a pas pu être réduite assez : choisissez une photo moins chargée en détails.");
            }

            return ResultatPhotoEleve.Refuse("La photo n'a pas pu être préparée : réessayez.");
        }
        catch (Exception)
        {
            return ResultatPhotoEleve.Refuse("La photo est illisible : choisissez une image JPEG ou PNG valide.");
        }
    }

    private static bool EstPngOuJpeg(ReadOnlySpan<byte> contenu) =>
        (contenu.Length >= 8 && contenu[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        || (contenu.Length >= 3 && contenu[0] == 0xFF && contenu[1] == 0xD8 && contenu[2] == 0xFF);

    /// <summary>Redresse la photo selon l'orientation EXIF (les 8 cas : rotations et miroirs).</summary>
    private static SKBitmap Orienter(SKBitmap source, SKEncodedOrigin origine)
    {
        var tourne = origine is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var (l, h) = tourne ? (source.Height, source.Width) : (source.Width, source.Height);
        var resultat = new SKBitmap(new SKImageInfo(l, h, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var toile = new SKCanvas(resultat);
        switch (origine)
        {
            case SKEncodedOrigin.TopRight: toile.Scale(-1, 1, l / 2f, 0); break;
            case SKEncodedOrigin.BottomRight: toile.RotateDegrees(180, l / 2f, h / 2f); break;
            case SKEncodedOrigin.BottomLeft: toile.Scale(1, -1, 0, h / 2f); break;
            case SKEncodedOrigin.LeftTop: toile.Translate(0, 0); toile.RotateDegrees(90); toile.Scale(1, -1); break;
            case SKEncodedOrigin.RightTop: toile.Translate(l, 0); toile.RotateDegrees(90); break;
            case SKEncodedOrigin.RightBottom: toile.Translate(l, h); toile.RotateDegrees(90); toile.Scale(-1, 1); toile.Translate(0, 0); break;
            case SKEncodedOrigin.LeftBottom: toile.Translate(0, h); toile.RotateDegrees(-90); break;
        }

        toile.DrawBitmap(source, 0, 0);
        return resultat;
    }

    /// <summary>Le plus grand cadre 3:4 de la photo (centré en largeur, remonté en hauteur), ramené à 600 × 800 px.</summary>
    private static SKBitmap Recadrer(SKBitmap source)
    {
        SKRect cadre;
        if (source.Width * 4 > source.Height * 3)
        {
            var largeur = source.Height * 3f / 4f;
            var x = (source.Width - largeur) / 2f;
            cadre = new SKRect(x, 0, x + largeur, source.Height);
        }
        else
        {
            var hauteur = source.Width * 4f / 3f;
            var y = (float)((source.Height - hauteur) * PartHaut);
            cadre = new SKRect(0, y, source.Width, y + hauteur);
        }

        var resultat = new SKBitmap(new SKImageInfo(PhotoEleve.LargeurPhoto, PhotoEleve.HauteurPhoto, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var toile = new SKCanvas(resultat);
        toile.Clear(SKColors.White);
        using var image = SKImage.FromBitmap(source);
        toile.DrawImage(image, cadre, new SKRect(0, 0, PhotoEleve.LargeurPhoto, PhotoEleve.HauteurPhoto),
            new SKSamplingOptions(SKCubicResampler.Mitchell));
        return resultat;
    }
}
