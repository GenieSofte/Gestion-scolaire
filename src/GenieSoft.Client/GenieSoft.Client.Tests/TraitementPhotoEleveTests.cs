using System;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Domain.Entities;
using SkiaSharp;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Normalisation de la photo d'identité (RAPPORT.md §127.6, lot 5) : 3:4, 600 × 800, JPEG de 120 Ko au plus, recadrage remonté, refus
/// clairs.</summary>
public class TraitementPhotoEleveTests
{
    private static byte[] Image(int largeur, int hauteur, SKEncodedImageFormat format = SKEncodedImageFormat.Jpeg, Action<SKCanvas>? dessin = null)
    {
        using var bitmap = new SKBitmap(largeur, hauteur);
        using (var toile = new SKCanvas(bitmap))
        {
            toile.Clear(new SKColor(200, 210, 230));
            dessin?.Invoke(toile);
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var donnees = image.Encode(format, 95);
        return donnees.ToArray();
    }

    private static SKBitmap Decoder(byte[] jpeg) => SKBitmap.Decode(jpeg);

    [Theory]
    [InlineData(3000, 4000)]
    [InlineData(4000, 3000)]
    [InlineData(1080, 1080)]
    public void Toute_photo_devient_un_JPEG_600_x_800_accepte_par_le_domaine(int largeur, int hauteur)
    {
        var resultat = TraitementPhotoEleve.Traiter(Image(largeur, hauteur));

        Assert.Null(resultat.Erreur);
        Assert.Equal((600, 800), PhotoEleve.Verifier(resultat.Jpeg));
        Assert.True(resultat.Jpeg!.Length <= TraitementPhotoEleve.TailleCibleOctets);
    }

    [Fact]
    public void Un_PNG_est_reencode_en_JPEG()
    {
        var resultat = TraitementPhotoEleve.Traiter(Image(600, 800, SKEncodedImageFormat.Png));

        Assert.Equal(0xFF, resultat.Jpeg![0]);
        Assert.Equal(0xD8, resultat.Jpeg[1]);
    }

    [Fact]
    public void Une_photo_haute_est_recadree_en_gardant_le_haut()
    {
        // 600 × 1600 : 800 px de trop ; le haut (bande rouge de 200 px) doit rester, le bas (bande bleue de 200 px) disparaître.
        var source = Image(600, 1600, dessin: t =>
        {
            using var rouge = new SKPaint { Color = SKColors.Red };
            using var bleu = new SKPaint { Color = SKColors.Blue };
            t.DrawRect(0, 240, 600, 200, rouge);
            t.DrawRect(0, 1400, 600, 200, bleu);
        });

        using var photo = Decoder(TraitementPhotoEleve.Traiter(source).Jpeg!);

        Assert.True(photo.GetPixel(300, 50).Red > 200);
        Assert.True(photo.GetPixel(300, 790).Red > 150); // fond, pas la bande bleue du bas
    }

    [Fact]
    public void Un_fichier_qui_n_est_pas_une_image_est_refuse()
    {
        var resultat = TraitementPhotoEleve.Traiter("MZ exécutable"u8.ToArray());

        Assert.Equal("Ce fichier n'est pas une photo JPEG ou PNG : choisissez la photo de l'élève.", resultat.Erreur);
    }

    [Fact]
    public void Une_photo_trop_petite_est_refusee()
    {
        var resultat = TraitementPhotoEleve.Traiter(Image(100, 120));

        Assert.Equal(
            "La photo est trop petite (100 × 120 pixels) : elle serait floue sur la carte. Il faut au moins 300 × 400 pixels.", resultat.Erreur);
    }

    [Fact]
    public void Une_photo_trop_lourde_est_refusee_avant_d_etre_lue()
    {
        var resultat = TraitementPhotoEleve.Traiter(new byte[TraitementPhotoEleve.TailleMaxOctets + 1]);

        Assert.Equal("La photo est trop lourde : 5 Mo au plus. Réduisez-la, puis réessayez.", resultat.Erreur);
    }
}
