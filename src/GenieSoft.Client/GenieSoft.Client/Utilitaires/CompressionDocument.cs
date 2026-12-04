using System;
using SkiaSharp;

namespace GenieSoft.Client.Utilitaires;

/// <summary>Travail 13c : une image numérisée trop grande est redimensionnée avant l'envoi (côté le plus long ≤ 2000 px), dans son
/// format d'origine (l'extension reste juste). Un PDF n'est pas touché : sa validité est déjà contrôlée. Le résultat n'est gardé
/// que s'il est plus petit.</summary>
public static class CompressionDocument
{
    public const int CoteMax = 2000;

    public static byte[] Reduire(byte[] contenu, string? typeContenu)
    {
        if (typeContenu is not ("image/jpeg" or "image/png")) return contenu;
        try
        {
            using var image = SKBitmap.Decode(contenu);
            if (image is null) return contenu;
            var cote = Math.Max(image.Width, image.Height);
            var facteur = cote > CoteMax ? (double)CoteMax / cote : 1d;
            if (facteur >= 1d && contenu.Length <= 1024 * 1024) return contenu; // déjà raisonnable

            using var reduite = facteur < 1d
                ? image.Resize(new SKImageInfo((int)(image.Width * facteur), (int)(image.Height * facteur)), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
                : image.Copy();
            if (reduite is null) return contenu;
            using var donnees = reduite.Encode(typeContenu == "image/png" ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg, 82);
            var resultat = donnees?.ToArray();
            return resultat is { Length: > 0 } && resultat.Length < contenu.Length ? resultat : contenu;
        }
        catch (Exception)
        {
            return contenu; // une image que Skia ne sait pas lire part telle quelle ; le serveur la contrôle
        }
    }

}
