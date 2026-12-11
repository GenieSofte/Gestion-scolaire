using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Media.Imaging;
using SkiaSharp;
using Svg.Skia;

namespace GenieSoft.Client.Utilitaires;

/// <summary>
/// Prépare le fichier choisi comme logo AVANT qu'il n'atteigne le ViewModel (RAPPORT.md §93, F4) :
/// <list type="bullet">
/// <item>vérifie qu'il est COMPLET (marqueur de fin PNG/JPEG, taille WEBP) : le décodeur d'image accepte un fichier
/// tronqué en décodant ce qu'il peut, ce qui ferait enregistrer un logo abîmé ;</item>
/// <item>le décode réellement — un fichier renommé en .png mais qui n'est pas une image échoue ici, au lieu d'être
/// accepté d'après son seul nom ;</item>
/// <item>ramène toute image dépassant <see cref="DimensionMax"/> px de côté à cette taille (proportions conservées) :
/// un logo n'a aucun besoin de millions de pixels, et son poids est renvoyé à chaque synchronisation de l'identité.</item>
/// </list>
/// Une image déjà assez petite est renvoyée telle quelle (format d'origine conservé, aucune recompression inutile).
/// Vit dans le projet Client (et non dans le ViewModel) parce que le décodage d'image est une dépendance de plateforme :
/// le ViewModel, lui, ne reçoit jamais de type Avalonia.
/// </summary>
public static partial class PreparateurLogo
{
    /// <summary>Plus grand côté admis, en pixels.</summary>
    public const int DimensionMax = 512;

    /// <summary>AUDIT W13 : taille maximale du fichier, vérifiée avant tout décodage (une image géante coûtait des centaines de Mo).</summary>
    public const int OctetsMax = 10 * 1024 * 1024;

    public const string MessageTropLourd = "Cette image est trop lourde (10 Mo au plus). Choisissez une image plus petite.";

    /// <summary>Message affiché quand le fichier n'est pas une image lisible.</summary>
    public const string MessageImageIllisible =
        "Ce fichier n'est pas une image lisible. Choisissez une image PNG, JPG, WEBP ou SVG valide.";

    public const string MessageSvgRefuse =
        "Ce fichier SVG contient des éléments non autorisés (script, lien externe). Enregistrez votre logo en PNG ou dans un SVG simple.";

    /// <summary>Renvoie les octets à utiliser comme logo, ou null (avec <paramref name="erreur"/>) si le fichier n'est pas une image.</summary>
    public static byte[]? Preparer(byte[] contenu, out string? erreur)
    {
        erreur = null;
        if (contenu.Length > OctetsMax)
        {
            erreur = MessageTropLourd;
            return null;
        }

        if (EstSvg(contenu)) return DepuisSvg(contenu, out erreur);

        if (!ContenuComplet(contenu))
        {
            erreur = MessageImageIllisible;
            return null;
        }

        try
        {
            using var entree = new MemoryStream(contenu);
            using var image = new Bitmap(entree);

            var taille = image.PixelSize;
            if (taille.Width <= DimensionMax && taille.Height <= DimensionMax)
            {
                return contenu;
            }

            var ratio = Math.Min((double)DimensionMax / taille.Width, (double)DimensionMax / taille.Height);
            var cible = new PixelSize(
                Math.Max(1, (int)Math.Round(taille.Width * ratio)),
                Math.Max(1, (int)Math.Round(taille.Height * ratio)));

            using var reduite = image.CreateScaledBitmap(cible, BitmapInterpolationMode.HighQuality);
            using var sortie = new MemoryStream();
            reduite.Save(sortie, PngBitmapEncoderOptions.Default);
            return sortie.ToArray();
        }
        catch (Exception)
        {
            erreur = MessageImageIllisible;
            return null;
        }
    }

    /// <summary>Un SVG est du texte qui commence (après un éventuel BOM et des blancs) par « &lt;?xml » ou « &lt;svg ».</summary>
    public static bool EstSvg(ReadOnlySpan<byte> contenu)
    {
        var debut = Encoding.UTF8.GetString(contenu[..Math.Min(contenu.Length, 512)]).TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
        return debut.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase) && debut.Contains("<svg", StringComparison.OrdinalIgnoreCase)
               || debut.StartsWith("<svg", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Un SVG peut porter du script, des entités XML ou des liens vers d'autres fichiers ou le réseau : refusés d'emblée. Le reste est
    /// dessiné puis enregistré en PNG (au plus <see cref="DimensionMax"/> px de côté) : le logo stocké n'est jamais du SVG.</summary>
    private static byte[]? DepuisSvg(byte[] contenu, out string? erreur)
    {
        erreur = null;
        var texte = Encoding.UTF8.GetString(contenu);
        if (SvgDangereux().IsMatch(texte) || LienExterne().IsMatch(texte))
        {
            erreur = MessageSvgRefuse;
            return null;
        }

        try
        {
            using var svg = new SKSvg();
            using var flux = new MemoryStream(contenu);
            var image = svg.Load(flux);
            var cadre = image?.CullRect ?? SKRect.Empty;
            if (image is null || cadre.Width <= 0 || cadre.Height <= 0)
            {
                erreur = MessageImageIllisible;
                return null;
            }

            var echelle = DimensionMax / Math.Max(cadre.Width, cadre.Height);
            var largeur = Math.Max(1, (int)Math.Round(cadre.Width * echelle));
            var hauteur = Math.Max(1, (int)Math.Round(cadre.Height * echelle));
            using var bitmap = new SKBitmap(new SKImageInfo(largeur, hauteur, SKColorType.Rgba8888, SKAlphaType.Premul));
            using (var toile = new SKCanvas(bitmap))
            {
                toile.Clear(SKColors.Transparent);
                toile.Scale(echelle);
                toile.Translate(-cadre.Left, -cadre.Top);
                toile.DrawPicture(image);
            }

            using var png = bitmap.Encode(SKEncodedImageFormat.Png, 100);
            return png.ToArray();
        }
        catch (Exception)
        {
            erreur = MessageImageIllisible;
            return null;
        }
    }

    [GeneratedRegex(@"<\s*(script|foreignObject|iframe|embed|object)\b|<!ENTITY|<!DOCTYPE|javascript:|\bon[a-z]+\s*=|@import|url\(\s*[""']?\s*(?!#)", RegexOptions.IgnoreCase)]
    private static partial Regex SvgDangereux();

    // Seuls les liens internes (« #id ») et les images incluses (« data:image/… ») sont admis.
    [GeneratedRegex(@"\bhref\s*=\s*[""'](?!#|data:image/)", RegexOptions.IgnoreCase)]
    private static partial Regex LienExterne();

    /// <summary>Faux si le fichier est reconnaissable comme PNG, JPEG ou WEBP mais se termine trop tôt (téléchargement
    /// interrompu, copie abîmée). Vrai pour tout autre contenu : c'est alors au décodeur de trancher.</summary>
    public static bool ContenuComplet(ReadOnlySpan<byte> contenu)
    {
        // PNG : signature de 8 octets, puis la dernière « chunk » doit être IEND.
        if (contenu.Length >= 8 && contenu[0] == 0x89 && contenu[1] == 0x50 && contenu[2] == 0x4E && contenu[3] == 0x47)
        {
            return DerniersOctetsContiennent(contenu, "IEND"u8, 64);
        }

        // JPEG : un marqueur de fin d'image FF D9 doit se trouver tout au bout (un peu de remplissage est toléré).
        if (contenu.Length >= 3 && contenu[0] == 0xFF && contenu[1] == 0xD8 && contenu[2] == 0xFF)
        {
            return DerniersOctetsContiennent(contenu, [0xFF, 0xD9], 1024);
        }

        // WEBP : « RIFF », taille du contenu sur 4 octets (little-endian), « WEBP » — le fichier ne peut pas être plus court que ce qu'il annonce.
        if (contenu.Length >= 12 && contenu[..4].SequenceEqual("RIFF"u8) && contenu.Slice(8, 4).SequenceEqual("WEBP"u8))
        {
            var annonce = (long)BitConverter.ToUInt32(contenu.Slice(4, 4)) + 8;
            return annonce <= contenu.Length;
        }

        return true;
    }

    private static bool DerniersOctetsContiennent(ReadOnlySpan<byte> contenu, ReadOnlySpan<byte> motif, int fenetre) =>
        contenu[Math.Max(0, contenu.Length - fenetre)..].IndexOf(motif) >= 0;
}
