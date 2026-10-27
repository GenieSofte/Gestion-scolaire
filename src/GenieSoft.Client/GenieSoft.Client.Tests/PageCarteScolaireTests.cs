using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.Views.Documents;
using SkiaSharp;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>La page de la carte scolaire au format CR80 (RAPPORT.md §127.6-G, lot 2) : ses dimensions, le PDF au format de la carte, l'image PNG à
/// 300 ppp, les couleurs du filet et du bandeau, et des valeurs de la maquette dessinées sans réduction.</summary>
public class PageCarteScolaireTests
{
    private static (Canvas Hote, Window Fenetre) Hote()
    {
        var hote = new Canvas { Width = 0, Height = 0, ClipToBounds = true };
        var fenetre = new Window { Width = 400, Height = 300, Content = new Grid { Children = { hote } } };
        fenetre.Show();
        return (hote, fenetre);
    }

    private static DocumentCarteScolaireView Page(DocumentCarteScolaire? carte = null) =>
        new() { DataContext = carte ?? ConstructeurCarteScolaireTests.Carte() };

    [AvaloniaFact]
    public async Task La_page_mesure_85_6_sur_54_mm()
    {
        var (hote, fenetre) = Hote();

        var taille = await RenduPageBulletin.AvecPageAsync(hote, Page(), (page, _) => page.Bounds.Size);

        Assert.Equal(85.6, taille.Width * 25.4 / 96, 1);
        Assert.Equal(54.0, taille.Height * 25.4 / 96, 1);
        fenetre.Close();
    }

    [AvaloniaFact]
    public async Task Le_PDF_de_la_carte_a_une_page_au_format_CR80()
    {
        var (hote, fenetre) = Hote();
        using var memoire = new MemoryStream();

        await GenerateurPdfBulletins.EcrirePagesAsync(hote, [() => Page()], memoire, "Carte scolaire", format: FormatPagePdf.CarteCR80);

        var pdf = Encoding.Latin1.GetString(memoire.ToArray());
        Assert.Single(Regex.Matches(pdf, @"/Type\s*/Page\b"));
        Assert.Single(Regex.Matches(pdf, @"/MediaBox\s*\[0 0 243 153\]")); // 85,6 × 54 mm, arrondi au point par Skia
        Assert.Empty(hote.Children);
        fenetre.Close();
    }

    [AvaloniaFact]
    public async Task L_image_de_la_carte_fait_1011_sur_638_pixels_a_300_ppp()
    {
        var (hote, fenetre) = Hote();

        var png = await RenduPageBulletin.AvecPageAsync(hote, Page(), (page, dessin) => RenduPageBulletin.PageEnPng(page, dessin));

        using var image = SKBitmap.Decode(png);
        Assert.Equal((1011, 638), (image.Width, image.Height));
        var phys = png.AsSpan().IndexOf("pHYs"u8);
        Assert.True(phys > 0, "La résolution de l'image n'est pas inscrite dans le fichier.");
        Assert.Equal(11811u, BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(phys + 4)));
        Assert.Equal(11811u, BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(phys + 8)));
        fenetre.Close();
    }

    [AvaloniaFact]
    public async Task Le_filet_porte_les_couleurs_du_pays_et_le_bandeau_celle_de_l_ecole()
    {
        var (hote, fenetre) = Hote();

        var png = await RenduPageBulletin.AvecPageAsync(hote, Page(), (page, dessin) => RenduPageBulletin.PageEnPng(page, dessin));

        using var image = SKBitmap.Decode(png);
        static string Hexa(SKColor c) => $"#{c.Red:X2}{c.Green:X2}{c.Blue:X2}";
        // Filet : 0,93 mm (11 px à 300 ppp) ; bandeau : 17,94 à 23,75 mm (212 à 280 px), relevés au milieu de chaque zone.
        Assert.Equal("#E05206", Hexa(image.GetPixel(200, 5)));
        Assert.Equal("#FFFFFF", Hexa(image.GetPixel(505, 5)));
        Assert.Equal("#0DB02B", Hexa(image.GetPixel(800, 5)));
        Assert.Equal("#1F4D3A", Hexa(image.GetPixel(505, 215)));
        fenetre.Close();
    }

    [AvaloniaFact]
    public async Task Les_valeurs_de_la_maquette_sont_dessinees_a_leur_taille_sans_reduction()
    {
        var (hote, fenetre) = Hote();

        var echelles = await RenduPageBulletin.AvecPageAsync(hote, Page(), (page, _) => page.GetVisualDescendants().OfType<Viewbox>()
            .Where(v => v.IsEffectivelyVisible && v.Child is { } enfant && enfant.Bounds.Width > 0)
            .Select(v => (Echelle: Math.Min(v.Bounds.Width / v.Child!.Bounds.Width, v.Bounds.Height / v.Child.Bounds.Height),
                Texte: (v.Child as TextBlock)?.Inlines?.Text ?? (v.Child as TextBlock)?.Text ?? v.Child.GetType().Name))
            .ToList());

        Assert.NotEmpty(echelles);
        Assert.All(echelles, e => Assert.True(e.Echelle >= 0.999,
            $"« {e.Texte} » est réduit (échelle {e.Echelle:0.000}) : l'estimation de sa largeur est trop juste."));
        fenetre.Close();
    }
}
