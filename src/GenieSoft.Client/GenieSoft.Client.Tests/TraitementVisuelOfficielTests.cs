using System;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Domain.Enums;
using SkiaSharp;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Le traitement d'une signature ou d'un cachet photographiés ou scannés sur une feuille blanche (RAPPORT.md §127.5, lot 4) : type reconnu
/// d'après les octets, fichier complet et taille bornée avant tout décodage, fond blanc rendu transparent, recadrage au trait, 600 px au plus,
/// réencodage en PNG. Chaque refus a son message.</summary>
public class TraitementVisuelOfficielTests
{
    /// <summary>Une feuille blanche de <paramref name="largeur"/> × <paramref name="hauteur"/> avec un trait d'encre bleu foncé au milieu.</summary>
    private static byte[] FeuilleAvecTrait(int largeur = 1200, int hauteur = 800, SKEncodedImageFormat format = SKEncodedImageFormat.Png, bool trait = true)
    {
        using var bitmap = new SKBitmap(largeur, hauteur);
        using (var toile = new SKCanvas(bitmap))
        {
            toile.Clear(new SKColor(250, 250, 248));
            if (trait)
            {
                using var encre = new SKPaint { Color = new SKColor(20, 30, 90), StrokeWidth = 12, IsAntialias = true, Style = SKPaintStyle.Stroke };
                toile.DrawLine(largeur * 0.3f, hauteur * 0.4f, largeur * 0.7f, hauteur * 0.6f, encre);
            }
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var donnees = image.Encode(format, 95);
        return donnees.ToArray();
    }

    [Fact]
    public void Le_fond_blanc_devient_transparent_et_l_image_est_recadree_au_trait()
    {
        var resultat = TraitementVisuelOfficiel.Traiter(FeuilleAvecTrait(), TypeVisuelOfficiel.Signature);

        Assert.Null(resultat.Erreur);
        using var image = SKBitmap.Decode(resultat.Png);
        // Le trait occupe 40 % × 20 % de la feuille : l'image recadrée est bien plus petite que la feuille, et garde ses proportions.
        Assert.InRange(image.Width, 480, 520);
        Assert.InRange(image.Height, 160, 200);
        Assert.Equal(0, image.GetPixel(0, 0).Alpha); // le coin, du fond, est transparent
        Assert.Equal(255, image.GetPixel(image.Width / 2, image.Height / 2).Alpha); // le milieu du trait est opaque
        Assert.Equal((byte)0x89, resultat.Png![0]);
    }

    [Fact]
    public void Une_grande_image_est_ramenee_a_600_pixels_de_cote()
    {
        var resultat = TraitementVisuelOfficiel.Traiter(FeuilleAvecTrait(4000, 3000), TypeVisuelOfficiel.Cachet);

        Assert.Null(resultat.Erreur);
        using var image = SKBitmap.Decode(resultat.Png);
        Assert.Equal(600, Math.Max(image.Width, image.Height));
    }

    [Fact]
    public void Une_photo_JPEG_est_acceptee_et_rendue_en_PNG()
    {
        var resultat = TraitementVisuelOfficiel.Traiter(FeuilleAvecTrait(format: SKEncodedImageFormat.Jpeg), TypeVisuelOfficiel.Signature);

        Assert.Null(resultat.Erreur);
        Assert.Equal((byte)0x89, resultat.Png![0]);
    }

    [Fact]
    public void Une_feuille_sans_trait_est_refusee()
    {
        var resultat = TraitementVisuelOfficiel.Traiter(FeuilleAvecTrait(trait: false), TypeVisuelOfficiel.Signature);

        Assert.Null(resultat.Png);
        Assert.Equal("Aucun trait n'a été trouvé sur l'image de la signature : photographiez-la nettement, sur une feuille blanche, puis réessayez.",
            resultat.Erreur);
    }

    [Fact]
    public void Un_fichier_qui_n_est_pas_une_image_est_refuse()
    {
        var texte = "Ceci n'est pas une image, juste du texte."u8.ToArray();

        var resultat = TraitementVisuelOfficiel.Traiter(texte, TypeVisuelOfficiel.Cachet);

        Assert.Equal("Ce fichier n'est pas une image PNG ou JPEG : photographiez ou scannez le cachet, puis choisissez l'image obtenue.",
            resultat.Erreur);
    }

    [Fact]
    public void Une_image_tronquee_est_refusee_avant_decodage()
    {
        var complet = FeuilleAvecTrait();

        var resultat = TraitementVisuelOfficiel.Traiter(complet[..(complet.Length / 2)], TypeVisuelOfficiel.Signature);

        Assert.Equal("L'image de la signature est incomplète (copie interrompue ?) : choisissez de nouveau le fichier.", resultat.Erreur);
    }

    [Fact]
    public void Une_image_trop_lourde_est_refusee()
    {
        var lourd = new byte[TraitementVisuelOfficiel.TailleMaxOctets + 1];
        FeuilleAvecTrait().CopyTo(lourd, 0);

        var resultat = TraitementVisuelOfficiel.Traiter(lourd, TypeVisuelOfficiel.Cachet);

        Assert.Equal("L'image du cachet est trop lourde : 5 Mo au plus. Réduisez-la ou scannez-la à 300 ppp.", resultat.Erreur);
    }

    [Fact]
    public void Une_image_aux_dimensions_demesurees_est_refusee_sans_etre_decodee()
    {
        var png = FeuilleAvecTrait(200, 100);
        // On réécrit les dimensions de l'en-tête IHDR : 50 000 × 50 000 pixels annoncés.
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(16), 50_000);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(20), 50_000);

        var resultat = TraitementVisuelOfficiel.Traiter(png, TypeVisuelOfficiel.Signature);

        Assert.NotNull(resultat.Erreur);
        Assert.Null(resultat.Png);
    }
}
