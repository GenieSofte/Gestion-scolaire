using System;
using System.IO;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Client.ViewModels.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre la préparation du logo avant enregistrement (RAPPORT.md §93, F4) : décodage réel, réduction à
/// <see cref="PreparateurLogo.DimensionMax"/> pixels en conservant les proportions, refus de tout fichier qui n'est pas
/// une image lisible. Utilise de VRAIES images (rendu Skia des tests), pas des octets simulés.</summary>
public class PreparateurLogoTests
{
    private static byte[] CreerPng(int largeur, int hauteur)
    {
        using var image = new WriteableBitmap(new PixelSize(largeur, hauteur), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        using var flux = new MemoryStream();
        image.Save(flux, PngBitmapEncoderOptions.Default);
        return flux.ToArray();
    }

    private static PixelSize Dimensions(byte[] contenu)
    {
        using var flux = new MemoryStream(contenu);
        using var image = new Bitmap(flux);
        return image.PixelSize;
    }

    [AvaloniaFact]
    public void Une_grande_image_est_reduite_a_512_pixels_au_plus_en_conservant_ses_proportions()
    {
        var origine = CreerPng(1200, 800);

        var resultat = PreparateurLogo.Preparer(origine, out var erreur);

        Assert.NotNull(resultat);
        Assert.Null(erreur);
        var taille = Dimensions(resultat!);
        Assert.Equal(512, taille.Width);
        Assert.InRange(taille.Height, 340, 342); // 800 × 512 / 1200 = 341,3
        Assert.True(resultat!.Length < origine.Length || resultat.Length < 2 * 1024 * 1024);
    }

    [AvaloniaFact]
    public void Une_image_en_hauteur_est_reduite_sur_sa_plus_grande_dimension()
    {
        var resultat = PreparateurLogo.Preparer(CreerPng(600, 1500), out _);

        var taille = Dimensions(resultat!);
        Assert.Equal(512, taille.Height);
        Assert.InRange(taille.Width, 204, 206); // 600 × 512 / 1500 = 204,8
    }

    [AvaloniaFact]
    public void Une_image_deja_assez_petite_est_renvoyee_telle_quelle_sans_recompression()
    {
        var origine = CreerPng(300, 200);

        var resultat = PreparateurLogo.Preparer(origine, out var erreur);

        Assert.Null(erreur);
        Assert.Same(origine, resultat);
    }

    [AvaloniaFact]
    public void Une_image_de_exactement_512_pixels_n_est_pas_modifiee()
    {
        var origine = CreerPng(512, 512);

        var resultat = PreparateurLogo.Preparer(origine, out _);

        Assert.Same(origine, resultat);
    }

    [AvaloniaFact]
    public void Le_resultat_reduit_est_reconnu_comme_un_png_par_le_ViewModel()
    {
        var resultat = PreparateurLogo.Preparer(CreerPng(2000, 2000), out _);

        Assert.Equal("image/png", ParametresGeneralViewModel.DetecterTypeImage(resultat!));
    }

    [AvaloniaFact]
    public void Un_fichier_texte_renomme_en_image_est_refuse_avec_un_message_clair()
    {
        var resultat = PreparateurLogo.Preparer("ceci n'est pas une image"u8.ToArray(), out var erreur);

        Assert.Null(resultat);
        Assert.Equal(PreparateurLogo.MessageImageIllisible, erreur);
    }

    [AvaloniaFact]
    public void Un_fichier_vide_est_refuse()
    {
        var resultat = PreparateurLogo.Preparer([], out var erreur);

        Assert.Null(resultat);
        Assert.NotNull(erreur);
    }

    [AvaloniaFact]
    public void Un_png_tronque_est_refuse_au_lieu_d_etre_accepte_d_apres_son_seul_en_tete()
    {
        var complet = CreerPng(800, 800);
        var tronque = complet[..(complet.Length / 3)];
        Assert.Equal("image/png", ParametresGeneralViewModel.DetecterTypeImage(tronque)); // l'en-tête seul ne prouve rien

        var resultat = PreparateurLogo.Preparer(tronque, out var erreur);

        Assert.Null(resultat);
        Assert.Equal(PreparateurLogo.MessageImageIllisible, erreur);
    }

    [AvaloniaFact]
    public void Le_message_d_erreur_ne_contient_aucun_detail_technique()
    {
        PreparateurLogo.Preparer([1, 2, 3, 4], out var erreur);

        Assert.DoesNotContain("Exception", erreur);
        Assert.DoesNotContain("Skia", erreur);
        Assert.DoesNotContain("Stream", erreur);
    }

    [Theory]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 0x49, 0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82 }, true)]      // PNG terminé par IEND
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D, 0x49, 0x48, 0x44, 0x52, 1, 2, 3, 4 }, false)]            // PNG coupé après IHDR
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4, 0xFF, 0xD9 }, true)]                                                                   // JPEG terminé par FFD9
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4, 5, 6 }, false)]                                                                         // JPEG sans marqueur de fin
    [InlineData(new byte[] { 0x52, 0x49, 0x46, 0x46, 0x08, 0, 0, 0, 0x57, 0x45, 0x42, 0x50, 1, 2, 3, 4 }, true)]                                          // WEBP : annonce 8 + 8 = 16 octets
    [InlineData(new byte[] { 0x52, 0x49, 0x46, 0x46, 0x64, 0, 0, 0, 0x57, 0x45, 0x42, 0x50, 1, 2, 3, 4 }, false)]                                         // WEBP : annonce 108 octets, en contient 16
    [InlineData(new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61 }, true)]                                                                                // format inconnu : laissé au décodeur
    public void La_completude_d_un_fichier_se_lit_dans_sa_fin(byte[] contenu, bool attendu)
    {
        Assert.Equal(attendu, PreparateurLogo.ContenuComplet(contenu));
    }

    // ---------- Logo SVG (RAPPORT.md §208) ----------

    private static byte[] Svg(string corps) => System.Text.Encoding.UTF8.GetBytes(
        $"<?xml version=\"1.0\"?><svg xmlns=\"http://www.w3.org/2000/svg\" width=\"100\" height=\"50\" viewBox=\"0 0 100 50\">{corps}</svg>");

    [AvaloniaFact]
    public void Un_logo_SVG_simple_est_converti_en_PNG_redimensionne()
    {
        var png = PreparateurLogo.Preparer(Svg("<rect width=\"100\" height=\"50\" fill=\"#1F4D3A\"/>"), out var erreur);

        Assert.Null(erreur);
        Assert.Equal("image/png", ParametresGeneralViewModel.DetecterTypeImage(png));
        using var image = new Bitmap(new MemoryStream(png!));
        Assert.Equal(new PixelSize(512, 256), image.PixelSize); // proportions gardées, plus grand côté à 512
    }

    [Theory]
    [InlineData("<script>alert(1)</script><rect width=\"10\" height=\"10\"/>")]
    [InlineData("<image href=\"http://exemple.org/x.png\" width=\"10\" height=\"10\"/>")]
    [InlineData("<image xlink:href=\"file:///etc/passwd\" width=\"10\" height=\"10\"/>")]
    [InlineData("<rect onload=\"x()\" width=\"10\" height=\"10\"/>")]
    [InlineData("<style>@import url(http://exemple.org/a.css);</style>")]
    [InlineData("<rect style=\"fill:url(http://exemple.org/#g)\" width=\"10\" height=\"10\"/>")]
    [InlineData("<foreignObject><p>x</p></foreignObject>")]
    public void Un_SVG_avec_script_ou_lien_externe_est_refuse_avec_un_message_clair(string corps)
    {
        Assert.Null(PreparateurLogo.Preparer(Svg(corps), out var erreur));
        Assert.Equal(PreparateurLogo.MessageSvgRefuse, erreur);
    }

    [Fact]
    public void Un_SVG_avec_entite_XML_est_refuse()
    {
        var contenu = System.Text.Encoding.UTF8.GetBytes(
            "<?xml version=\"1.0\"?><!DOCTYPE svg [<!ENTITY x SYSTEM \"file:///etc/passwd\">]><svg xmlns=\"http://www.w3.org/2000/svg\">&x;</svg>");

        Assert.Null(PreparateurLogo.Preparer(contenu, out var erreur));
        Assert.Equal(PreparateurLogo.MessageSvgRefuse, erreur);
    }
}
