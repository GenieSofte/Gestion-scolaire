using System;
using System.IO;
using Avalonia;
using Avalonia.Media.Imaging;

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
public static class PreparateurLogo
{
    /// <summary>Plus grand côté admis, en pixels.</summary>
    public const int DimensionMax = 512;

    /// <summary>AUDIT W13 : taille maximale du fichier, vérifiée avant tout décodage (une image géante coûtait des centaines de Mo).</summary>
    public const int OctetsMax = 10 * 1024 * 1024;

    public const string MessageTropLourd = "Cette image est trop lourde (10 Mo au plus). Choisissez une image plus petite.";

    /// <summary>Message affiché quand le fichier n'est pas une image lisible.</summary>
    public const string MessageImageIllisible =
        "Ce fichier n'est pas une image lisible. Choisissez une image PNG, JPG ou WEBP valide.";

    /// <summary>Renvoie les octets à utiliser comme logo, ou null (avec <paramref name="erreur"/>) si le fichier n'est pas une image.</summary>
    public static byte[]? Preparer(byte[] contenu, out string? erreur)
    {
        erreur = null;
        if (contenu.Length > OctetsMax)
        {
            erreur = MessageTropLourd;
            return null;
        }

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
