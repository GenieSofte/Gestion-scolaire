using System;
using GenieSoft.Client.Utilitaires;
using SkiaSharp;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Logos dessinés pour les tests de la carte (§230) : jamais le logo d'une vraie école.</summary>
internal static class LogosDeTest
{
    /// <summary>Un PNG en data URI, une couleur par ligne de pixels.</summary>
    public static string Png(int largeur, int hauteur, Func<int, SKColor> couleurDeLaLigne)
    {
        using var image = new SKBitmap(largeur, hauteur);
        for (var y = 0; y < hauteur; y++)
            for (var x = 0; x < largeur; x++)
                image.SetPixel(x, y, couleurDeLaLigne(y));
        using var donnees = image.Encode(SKEncodedImageFormat.Png, 100);
        return "data:image/png;base64," + Convert.ToBase64String(donnees.ToArray());
    }

    /// <summary>40 × 40 px : 60 % vert #1F6F4A, 30 % rouge #C0392B, 10 % blanc. Sous 48 px rien n'est réduit : les couleurs restent exactes.</summary>
    public static string DeuxCouleurs() =>
        Png(40, 40, y => y < 24 ? new SKColor(0x1F, 0x6F, 0x4A) : y < 36 ? new SKColor(0xC0, 0x39, 0x2B) : SKColors.White);

    /// <summary>Un écusson pour les captures : disque vert cerclé d'or, livre ouvert blanc, sur fond transparent.</summary>
    public static string Ecusson()
    {
        using var image = new SKBitmap(240, 240);
        using (var toile = new SKCanvas(image))
        {
            toile.Clear(SKColors.Transparent);
            using var pinceau = new SKPaint { IsAntialias = true };
            pinceau.Color = new SKColor(0xF2, 0xB7, 0x05);
            toile.DrawCircle(120, 120, 116, pinceau);
            pinceau.Color = new SKColor(0x1F, 0x6F, 0x4A);
            toile.DrawCircle(120, 120, 96, pinceau);
            pinceau.Color = SKColors.White;
            using var livre = new SKPath();
            livre.MoveTo(60, 95); livre.LineTo(117, 110); livre.LineTo(117, 165); livre.LineTo(60, 150); livre.Close();
            livre.MoveTo(180, 95); livre.LineTo(123, 110); livre.LineTo(123, 165); livre.LineTo(180, 150); livre.Close();
            toile.DrawPath(livre, pinceau);
        }

        using var donnees = image.Encode(SKEncodedImageFormat.Png, 100);
        return "data:image/png;base64," + Convert.ToBase64String(donnees.ToArray());
    }
}

/// <summary>Les couleurs proposées d'après le logo (§230) : les franches seulement, la plus présente d'abord.</summary>
public class CouleursLogoTests
{
    [Fact]
    public void Les_couleurs_franches_sortent_la_plus_presente_d_abord_et_le_blanc_est_ignore()
    {
        Assert.Equal(["#1F6F4A", "#C0392B"], CouleursLogo.Extraire(LogosDeTest.DeuxCouleurs()));
    }

    [Fact]
    public void Un_logo_gris_absent_ou_illisible_ne_propose_rien()
    {
        Assert.Empty(CouleursLogo.Extraire(LogosDeTest.Png(40, 40, y => y < 20 ? new SKColor(0x80, 0x80, 0x80) : SKColors.Black)));
        Assert.Empty(CouleursLogo.Extraire(null));
        Assert.Empty(CouleursLogo.Extraire("data:image/png;base64,pas-du-base64!"));
        Assert.Empty(CouleursLogo.Extraire("data:image/png;base64,AAAA"));
    }

    [Fact]
    public void Un_grand_logo_est_reduit_et_ses_deux_couleurs_principales_sortent_d_abord()
    {
        var couleurs = CouleursLogo.Extraire(LogosDeTest.Ecusson());

        // Les bords lissés peuvent donner une 3e teinte (mélange) : jamais avant les deux vraies.
        Assert.InRange(couleurs.Count, 2, 3);
        Assert.All(couleurs, c => Assert.Matches("^#[0-9A-F]{6}$", c));
        Assert.True(Proche(couleurs[0], 0x1F, 0x6F, 0x4A), couleurs[0]);
        Assert.True(Proche(couleurs[1], 0xF2, 0xB7, 0x05), couleurs[1]);
    }

    private static bool Proche(string couleur, int r, int g, int b) =>
        Math.Abs(Convert.ToInt32(couleur[1..3], 16) - r) <= 24 && Math.Abs(Convert.ToInt32(couleur[3..5], 16) - g) <= 24
        && Math.Abs(Convert.ToInt32(couleur[5..7], 16) - b) <= 24;
}
