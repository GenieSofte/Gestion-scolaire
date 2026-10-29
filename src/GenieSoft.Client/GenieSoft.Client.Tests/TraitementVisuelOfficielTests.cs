using System;
using System.Linq;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Domain.Enums;
using SkiaSharp;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Le traitement d'une signature ou d'un cachet photographiés ou scannés sur une feuille blanche (RAPPORT.md §127.5, lot 4) : type reconnu
/// d'après les octets, fichier complet et taille bornée avant tout décodage, fond blanc rendu transparent, recadrage au trait, 600 px au plus,
/// réencodage en PNG ; éclairage égalisé, encre reconnue à sa couleur, poussières et papier ligné traités (§149). Chaque refus a son message.</summary>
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
    public void Une_grande_photo_reste_nette_mais_ne_depasse_jamais_la_taille_maximale()
    {
        var resultat = TraitementVisuelOfficiel.Traiter(FeuilleAvecTrait(4000, 3000), TypeVisuelOfficiel.Cachet);

        Assert.Null(resultat.Erreur);
        using var image = SKBitmap.Decode(resultat.Png);
        // Bien plus que les 600 px d'avant (net à 300 ppp), jamais au-delà du plafond accepté par le serveur.
        Assert.InRange(Math.Max(image.Width, image.Height), 900, GenieSoft.Domain.Entities.VisuelOfficiel.DimensionMax);
    }

    // ---------- Cas réels (RAPPORT.md §149) ----------

    /// <summary>Une photo de téléphone : papier gris, ombre en dégradé sur un côté, trait de la couleur demandée, quelques poussières.</summary>
    private static byte[] Photo(SKColor encre, SKColor papier, bool ombre = false, bool poussieres = false, bool cachet = false, bool ligne = false,
        int largeur = 1200, int hauteur = 800)
    {
        using var bitmap = new SKBitmap(largeur, hauteur);
        using (var toile = new SKCanvas(bitmap))
        {
            toile.Clear(papier);
            if (ligne)
            {
                using var bleuLigne = new SKPaint { Color = new SKColor(150, 180, 220), StrokeWidth = 2 };
                for (var y = 60; y < hauteur; y += 60) toile.DrawLine(0, y, largeur, y, bleuLigne);
            }

            using var trait = new SKPaint { Color = encre, StrokeWidth = 10, IsAntialias = true, Style = SKPaintStyle.Stroke };
            if (cachet) toile.DrawCircle(largeur / 2f, hauteur / 2f, hauteur * 0.3f, trait);
            else toile.DrawLine(largeur * 0.3f, hauteur * 0.4f, largeur * 0.7f, hauteur * 0.6f, trait);

            if (poussieres)
            {
                using var point = new SKPaint { Color = new SKColor(90, 90, 90) };
                foreach (var (x, y) in new[] { (100, 100), (1100, 120), (150, 700), (1050, 690) }) toile.DrawRect(x, y, 2, 2, point);
            }

            if (ombre)
            {
                using var degrade = new SKPaint
                {
                    Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(largeur, 0),
                        [new SKColor(0, 0, 0, 0), new SKColor(0, 0, 0, 110)], SKShaderTileMode.Clamp),
                };
                toile.DrawRect(0, 0, largeur, hauteur, degrade);
            }
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var donnees = image.Encode(SKEncodedImageFormat.Jpeg, 92);
        return donnees.ToArray();
    }

    /// <summary>Part des pixels visibles (opacité ≥ 32) : du fond resté visible la fait grimper.</summary>
    private static double PartVisible(SKBitmap image)
    {
        var visibles = 0;
        foreach (var p in image.Pixels) if (p.Alpha >= 32) visibles++;
        return (double)visibles / image.Pixels.Length;
    }

    private static SKBitmap TraiterEtDecoder(byte[] photo, TypeVisuelOfficiel type = TypeVisuelOfficiel.Signature)
    {
        var resultat = TraitementVisuelOfficiel.Traiter(photo, type);
        Assert.Null(resultat.Erreur);
        return SKBitmap.Decode(resultat.Png);
    }

    [Fact]
    public void Une_ombre_et_un_papier_gris_ne_laissent_aucun_voile()
    {
        using var image = TraiterEtDecoder(Photo(new SKColor(20, 30, 90), new SKColor(175, 172, 165), ombre: true));

        // Le trait seul reste : avec un voile gris, presque tout le cadre serait visible.
        Assert.InRange(PartVisible(image), 0.02, 0.35);
        Assert.Equal(0, image.GetPixel(0, image.Height - 1).Alpha);
    }

    [Fact]
    public void Un_stylo_bleu_clair_reste_plein_et_garde_sa_couleur()
    {
        using var image = TraiterEtDecoder(Photo(new SKColor(110, 150, 230), new SKColor(245, 245, 240)));

        var milieu = image.GetPixel(image.Width / 2, image.Height / 2);
        Assert.True(milieu.Alpha >= 230, $"opacité {milieu.Alpha}");
        Assert.True(milieu.Blue > milieu.Red + 40, "le bleu reste bleu");
    }

    [Fact]
    public void Un_cachet_violet_pale_reste_plein()
    {
        using var image = TraiterEtDecoder(Photo(new SKColor(185, 130, 215), new SKColor(240, 238, 232), cachet: true), TypeVisuelOfficiel.Cachet);

        var visibles = image.Pixels.Where(p => p.Alpha >= 32).ToList();
        Assert.NotEmpty(visibles);
        Assert.True(visibles.Average(p => p.Alpha) >= 200, "le cachet n'est pas délavé");
    }

    [Fact]
    public void Les_poussieres_sont_retirees_et_ne_faussent_pas_le_recadrage()
    {
        using var image = TraiterEtDecoder(Photo(new SKColor(20, 30, 90), new SKColor(245, 245, 240), poussieres: true));

        // Recadré au trait (40 % × 20 % de la feuille), pas aux poussières des coins.
        Assert.InRange(image.Width, 480, 530);
        Assert.InRange(image.Height, 160, 210);
    }

    [Fact]
    public void Une_image_deja_transparente_repasse_sans_perdre_son_trait()
    {
        var premiere = TraitementVisuelOfficiel.Traiter(FeuilleAvecTrait(), TypeVisuelOfficiel.Signature).Png!;

        var seconde = TraitementVisuelOfficiel.Traiter(premiere, TypeVisuelOfficiel.Signature);

        Assert.Null(seconde.Erreur);
        using var avant = SKBitmap.Decode(premiere);
        using var apres = SKBitmap.Decode(seconde.Png);
        Assert.Equal(255, apres.GetPixel(apres.Width / 2, apres.Height / 2).Alpha);
        Assert.InRange(PartVisible(apres), PartVisible(avant) * 0.8, PartVisible(avant) * 1.2);
    }

    [Fact]
    public void Le_papier_ligne_est_refuse_avec_un_message_clair()
    {
        var resultat = TraitementVisuelOfficiel.Traiter(Photo(new SKColor(20, 30, 90), new SKColor(245, 245, 240), ligne: true), TypeVisuelOfficiel.Signature);

        Assert.Equal("Le papier ligné ou quadrillé gêne le nettoyage : signez sur une feuille blanche unie, puis reprenez la photo.", resultat.Erreur);
    }

    [Fact]
    public void Un_cachet_coupe_par_le_bord_est_refuse_avec_un_message_clair()
    {
        var resultat = TraitementVisuelOfficiel.Traiter(
            Photo(new SKColor(30, 30, 140), new SKColor(245, 245, 240), cachet: true, largeur: 500, hauteur: 300), TypeVisuelOfficiel.Cachet);

        // Un rayon de 30 % de la hauteur tient dans 500 × 300 : on décale le cachet en le dessinant hors cadre.
        var coupe = TraitementVisuelOfficiel.Traiter(CachetDecale(), TypeVisuelOfficiel.Cachet);
        Assert.Null(resultat.Erreur);
        Assert.Equal("Le cachet touche le bord de la photo : il est sans doute coupé. Reprenez la photo en laissant une marge tout autour.", coupe.Erreur);
    }

    private static byte[] CachetDecale()
    {
        using var bitmap = new SKBitmap(600, 400);
        using (var toile = new SKCanvas(bitmap))
        {
            toile.Clear(new SKColor(245, 245, 240));
            using var trait = new SKPaint { Color = new SKColor(30, 30, 140), StrokeWidth = 10, IsAntialias = true, Style = SKPaintStyle.Stroke };
            toile.DrawCircle(560, 200, 150, trait);
        }

        using var image = SKImage.FromBitmap(bitmap);
        return image.Encode(SKEncodedImageFormat.Png, 100).ToArray();
    }

    [Fact]
    public void Une_photo_trop_sombre_est_refusee_avec_un_message_clair()
    {
        // Une moitié de la feuille noire (main ou table devant l'objectif) : le fond n'est pas uni.
        using var bitmap = new SKBitmap(800, 600);
        using (var toile = new SKCanvas(bitmap))
        {
            toile.Clear(new SKColor(240, 240, 235));
            using var noir = new SKPaint { Color = new SKColor(25, 25, 25) };
            toile.DrawRect(40, 40, 720, 520, noir);
        }

        using var image = SKImage.FromBitmap(bitmap);
        var resultat = TraitementVisuelOfficiel.Traiter(image.Encode(SKEncodedImageFormat.Png, 100).ToArray(), TypeVisuelOfficiel.Signature);

        Assert.Equal("La photo est trop sombre ou le fond n'est pas uni : la signature n'a pas pu être séparée du papier. Reprenez-la à la lumière du jour, sans ombre sur la feuille.",
            resultat.Erreur);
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
