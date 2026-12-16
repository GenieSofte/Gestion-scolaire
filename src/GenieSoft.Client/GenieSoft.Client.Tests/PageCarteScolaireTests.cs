using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia;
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
    public async Task Plus_de_filet_aux_couleurs_du_pays_le_bandeau_garde_celle_de_l_ecole()
    {
        var (hote, fenetre) = Hote();

        var png = await RenduPageBulletin.AvecPageAsync(hote, Page(), (page, dessin) => RenduPageBulletin.PageEnPng(page, dessin));

        using var image = SKBitmap.Decode(png);
        static string Hexa(SKColor c) => $"#{c.Red:X2}{c.Green:X2}{c.Blue:X2}";
        // RAPPORT.md §150 : le haut de la carte est blanc (plus de filet aux couleurs du pays) ; bandeau : 17,94 à 23,75 mm (212 à 280 px).
        Assert.Equal("#FFFFFF", Hexa(image.GetPixel(200, 5)));
        Assert.Equal("#FFFFFF", Hexa(image.GetPixel(800, 5)));
        Assert.Equal("#1F4D3A", Hexa(image.GetPixel(505, 215)));
        fenetre.Close();
    }

    [AvaloniaFact]
    public async Task Les_valeurs_de_la_maquette_sont_dessinees_a_leur_taille_sans_reduction()
    {
        var (hote, fenetre) = Hote();

        var echelles = await RenduPageBulletin.AvecPageAsync(hote, Page(), (page, _) => Reductions(page));

        Assert.NotEmpty(echelles);
        Assert.All(echelles, e => Assert.True(e.Echelle >= 0.999,
            $"« {e.Texte} » est réduit (échelle {e.Echelle:0.000}) : l'estimation de sa largeur est trop juste."));
        fenetre.Close();
    }

    /// <summary>2026-12-15 : nom long, né à Guidan Roumdji, matricule « WZF-2026-0003 ». Avant, ses lignes en trop faisaient réduire tout le bloc à
    /// côté de la photo (jusqu'à 72 %, étiquettes à 3,2 pt) ; maintenant la vue ne réduit rien, et aucune valeur ne passe sous le cachet.</summary>
    [AvaloniaFact]
    public async Task A_cote_de_la_photo_rien_n_est_reduit_pour_un_nom_long_et_un_matricule_long()
    {
        var (hote, fenetre) = Hote();
        var eleve = ConstructeurCarteScolaireTests.Aichatou(nom: "Abdourahamane Mahamadou", prenom: "Fatima Zahra", lieu: "Guidan Roumdji",
            matricule: "WZF-2026-0003");
        var carte = ConstructeurCarteScolaire.Construire(new EntreeCarteScolaire(eleve, ConstructeurCarteScolaireTests.Classe(),
            ConstructeurCarteScolaireTests.Annee, ConstructeurCarteScolaireTests.Babari(), "WZF-2026-0003-26-1", null)).Document!;

        var (echelles, sousLeCachet) = await RenduPageBulletin.AvecPageAsync(hote, Page(carte), (page, _) =>
        {
            var cachet = page.GetVisualDescendants().OfType<Control>().Single(c => c.Name == "ZoneCachet");
            var zone = new Rect(cachet.TranslatePoint(new Point(0, 0), page)!.Value, cachet.Bounds.Size);
            // L'étendue du texte lui-même (DesiredSize), pas celle de sa case.
            var textes = page.GetVisualDescendants().OfType<Viewbox>().Single(v => v.Name == "Donnees").GetVisualDescendants().OfType<TextBlock>()
                .Where(t => t.IsEffectivelyVisible && !string.IsNullOrEmpty(t.Text ?? t.Inlines?.Text))
                .Where(t => new Rect(t.TranslatePoint(new Point(0, 0), page)!.Value,
                    t.TranslatePoint(new Point(t.DesiredSize.Width, t.DesiredSize.Height), page)!.Value).Intersects(zone))
                .Select(t => t.Text ?? t.Inlines!.Text).ToList();
            return (Reductions(page), textes);
        });

        Assert.Contains(echelles, e => e.Texte == nameof(ItemsControl)); // le bloc des données est bien mesuré
        Assert.All(echelles, e => Assert.True(e.Echelle >= 0.999, $"« {e.Texte} » est réduit (échelle {e.Echelle:0.000})."));
        Assert.Empty(sousLeCachet);
        fenetre.Close();
    }

    /// <summary>L'échelle de chaque Viewbox visible de la carte (1 : rien de réduit), avec son texte ou le type de son contenu.</summary>
    private static System.Collections.Generic.List<(double Echelle, string Texte)> Reductions(Control page) =>
        page.GetVisualDescendants().OfType<Viewbox>()
            .Where(v => v.IsEffectivelyVisible && v.Child is { } enfant && enfant.Bounds.Width > 0)
            .Select(v => (Echelle: Math.Min(v.Bounds.Width / v.Child!.Bounds.Width, v.Bounds.Height / v.Child.Bounds.Height),
                Texte: (v.Child as TextBlock)?.Inlines?.Text ?? (v.Child as TextBlock)?.Text ?? v.Child.GetType().Name))
            .ToList();

    // ---------- Cas limites de la nouvelle maquette (RAPPORT.md §208) ----------

    private const string LogoPng =
        "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

    /// <summary>Nom de 40 caractères, en-tête très long, sans photo : dans une couleur très claire et une très foncée ; sans logo (pastille aux
    /// initiales), logo en haut à gauche avec filigrane, ou sans filigrane (§230). Rien ne sort de la carte, l'en-tête reste centré, le logo est en
    /// haut à gauche dès qu'il existe. Les rendus vont dans CAPTURES_CARTE si la variable est posée.</summary>
    [AvaloniaTheory]
    [InlineData("#FFF59D", null, "claire-sans-logo")]
    [InlineData("#0B1A2E", "filigrane", "foncee-filigrane")]
    [InlineData("#1F4D3A", "en-tete", "vert-logo-en-tete")]
    public async Task Une_carte_extreme_reste_entiere_et_centree(string couleur, string? logo, string nom)
    {
        var (hote, fenetre) = Hote();
        var ecole = ConstructeurCarteScolaireTests.Babari(couleur: couleur) with
        {
            Nom = "Complexe Scolaire Privé Bilingue Excellence et Réussite de Maradi",
            MinistereGeneral = "Ministère de l'Éducation Nationale, de l'Alphabétisation, de l'Enseignement Professionnel et de la Promotion des Langues Nationales",
            LogoUrl = logo is null ? null : LogoPng,
            LogoCarteEnTete = logo == "en-tete",
        };
        var eleve = ConstructeurCarteScolaireTests.Aichatou(nom: "Abdourahamane Mahamadou Ibrahim Boubacar", lieu: "Madarounfa");
        Assert.Equal(40, eleve.Nom.Length);
        var carte = ConstructeurCarteScolaire.Construire(new EntreeCarteScolaire(eleve, ConstructeurCarteScolaireTests.Classe(),
            ConstructeurCarteScolaireTests.Annee, ecole, "CSB-0142-26-1", null)).Document!;

        var (debordements, centreEntete, png, logoEnHaut, pastille, filigrane) = await RenduPageBulletin.AvecPageAsync(hote, Page(carte), (page, dessin) =>
        {
            var hors = page.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && !string.IsNullOrEmpty(t.Text ?? t.Inlines?.Text))
                .Select(t => (Texte: t.Text ?? t.Inlines!.Text, Haut: t.TranslatePoint(new Avalonia.Point(0, 0), page)!.Value,
                    Bas: t.TranslatePoint(new Avalonia.Point(t.Bounds.Width, t.Bounds.Height), page)!.Value))
                .Where(t => t.Haut.X < -0.5 || t.Haut.Y < -0.5 || t.Bas.X > page.Bounds.Width + 0.5 || t.Bas.Y > page.Bounds.Height + 0.5)
                .Select(t => t.Texte).ToList();
            // Le centre du texte lui-même (le bloc réduit en dernier recours compris), pas celui de son cadre.
            var bloc = page.GetVisualDescendants().OfType<Viewbox>().Single(v => v.Name == "Entete").Child!;
            var centre = bloc.TranslatePoint(new Avalonia.Point(bloc.Bounds.Width / 2, 0), page)!.Value.X;
            var zoneLogo = page.GetVisualDescendants().OfType<Panel>().Single(p => p.Name == "ZoneLogo");
            return (hors, centre, RenduPageBulletin.PageEnPng(page, dessin),
                zoneLogo.GetVisualDescendants().OfType<Image>().Any(i => i.IsEffectivelyVisible),
                zoneLogo.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Ellipse>().Any(e => e.IsEffectivelyVisible),
                page.GetVisualDescendants().OfType<Image>().Single(i => i.Name == "Filigrane").IsEffectivelyVisible);
        });

        Assert.Empty(debordements);
        Assert.Equal(323.53 / 2, centreEntete, 0); // en-tête centré sur la carte, au pixel près
        Assert.Equal(logo is not null, logoEnHaut);
        Assert.Equal(logo is null, pastille);
        Assert.Equal(logo == "filigrane", filigrane);
        Assert.DoesNotContain(carte.Lignes, l => l.Premier.Etiquette.StartsWith("Contact"));
        var dossier = Environment.GetEnvironmentVariable("CAPTURES_CARTE");
        if (!string.IsNullOrEmpty(dossier))
        {
            Directory.CreateDirectory(dossier);
            await File.WriteAllBytesAsync(Path.Combine(dossier, $"carte-{nom}.png"), png);
        }

        fenetre.Close();
    }
}
