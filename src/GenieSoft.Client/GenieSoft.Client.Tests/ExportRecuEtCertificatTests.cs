using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.Views.Documents;
using SkiaSharp;
using Xunit;
using AvaloniaRun = Avalonia.Controls.Documents.Run;

namespace GenieSoft.Client.Tests;

/// <summary>Le reçu de paiement et le certificat de scolarité en PDF et en Word (Points 14.5 et 14.4, RAPPORT.md §124) : le même moteur que le bulletin
/// (§117). Le PDF est la page de l'écran dessinée en vectoriel ; le Word refait la même page en tableaux et paragraphes, et doit rester un fichier que
/// Word ouvre sans réparation (validateur Open XML).</summary>
public class ExportRecuEtCertificatTests
{
    private static byte[] Png(int cote)
    {
        using var surface = SKSurface.Create(new SKImageInfo(cote, cote));
        surface.Canvas.Clear(SKColors.White);
        using var image = surface.Snapshot();
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }

    private static WordprocessingDocument Ouvrir(MemoryStream memoire)
    {
        memoire.Position = 0;
        var docx = WordprocessingDocument.Open(memoire, false);
        var erreurs = new OpenXmlValidator(FileFormatVersions.Office2013).Validate(docx).ToList();
        Assert.True(erreurs.Count == 0, string.Join(Environment.NewLine, erreurs.Select(e => $"{e.Path?.XPath} : {e.Description}")));
        return docx;
    }

    // =====================================================================================================
    // Word : reçu
    // =====================================================================================================

    [Fact]
    public void Le_Word_du_recu_est_conforme_et_reprend_la_page_de_l_ecran()
    {
        var recu = DocumentsAdministratifsTests.UnRecu();
        using var memoire = new MemoryStream();

        GenerateurWordBulletins.EcrireRecu(recu, memoire, "Reçu n° REC-2026-000042", new ImagesBulletinWord(Png(272), null));

        using var docx = Ouvrir(memoire);
        var corps = docx.MainDocumentPart!.Document.Body!;
        var texte = corps.InnerText;
        Assert.Contains("COMPLEXE SCOLAIRE LE SAHEL", texte);
        Assert.Contains("REÇU DE PAIEMENT", texte);
        Assert.Contains("N° REC-2026-000042 · 2 septembre 2026", texte);
        Assert.Contains("Aminata Souleymane", texte);
        Assert.Contains("NE-0107", texte);
        Assert.Contains("3ème A", texte);
        Assert.Contains("Airtel Money", texte);
        Assert.Contains("Frais de scolarité — Trimestre 1", texte);
        Assert.Contains("TOTAL RÉGLÉ", texte);
        Assert.Contains("Reste à payer sur l'année : 40 000 FCFA", texte);
        Assert.Contains("Arrêté à la somme de : Soixante mille francs CFA", texte);
        Assert.Contains("DÉCOUPER ICI", texte);
        // Deux exemplaires sur la même page, signés par le seul comptable.
        Assert.True(texte.IndexOf("EXEMPLAIRE ÉCOLE", StringComparison.Ordinal) < texte.IndexOf("EXEMPLAIRE PARENT", StringComparison.Ordinal));
        Assert.Equal(2, Regex.Matches(texte, "Le Comptable").Count);
        Assert.DoesNotContain("Secrétariat", texte);
        Assert.DoesNotContain("tuteur", texte);
        Assert.DoesNotContain("Directeur", texte);
        Assert.Equal(4, Regex.Matches(texte, "60 000 FCFA").Count); // ligne du paiement et total réglé, dans chaque exemplaire
        Assert.DoesNotContain("REÇU ANNULÉ", texte);
        Assert.Single(corps.Descendants<SectionProperties>());

        var pied = docx.MainDocumentPart.FooterParts.Single().Footer.InnerText;
        Assert.Contains("Fait à Niamey, le 02/09/2026", pied);
        Assert.Contains("Reçu n° REC-2026-000042", pied);
        Assert.Contains("Page 1 / 1", pied);

        Assert.Single(docx.MainDocumentPart.ImageParts); // le logo ; un reçu n'a pas de cachet
        Assert.Equal("Reçu n° REC-2026-000042", docx.PackageProperties.Title);
    }

    [Fact]
    public void Le_Word_d_un_recu_annule_le_dit_en_rouge()
    {
        using var memoire = new MemoryStream();

        GenerateurWordBulletins.EcrireRecu(DocumentsAdministratifsTests.UnRecu(annule: true), memoire, "Reçu", new ImagesBulletinWord(null, null));

        using var docx = Ouvrir(memoire);
        var corps = docx.MainDocumentPart!.Document.Body!;
        Assert.Contains("REÇU ANNULÉ — ce reçu n'a plus de valeur.", corps.InnerText);
        var rouges = corps.Descendants<Run>().Where(r => r.InnerText.StartsWith("REÇU ANNULÉ", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, rouges.Count); // sur les deux exemplaires
        Assert.All(rouges, r => Assert.Equal("9B2C2C", r.RunProperties!.Color!.Val!.Value));
    }

    [Fact]
    public void Sans_logo_le_Word_du_recu_garde_l_emplacement_en_texte()
    {
        using var memoire = new MemoryStream();

        GenerateurWordBulletins.EcrireRecu(DocumentsAdministratifsTests.UnRecu(), memoire, "Reçu", new ImagesBulletinWord(null, null));

        using var docx = Ouvrir(memoire);
        Assert.Empty(docx.MainDocumentPart!.ImageParts);
        Assert.Contains("LOGO", docx.MainDocumentPart.Document.Body!.InnerText);
    }

    // =====================================================================================================
    // Word : certificat
    // =====================================================================================================

    [Fact]
    public void Le_Word_du_certificat_est_conforme_et_reprend_la_page_de_l_ecran()
    {
        var certificat = DocumentsAdministratifsTests.UnCertificat();
        using var memoire = new MemoryStream();

        GenerateurWordBulletins.EcrireCertificat(certificat, memoire, "Certificat de scolarité", new ImagesBulletinWord(Png(272), Png(560)));

        using var docx = Ouvrir(memoire);
        var corps = docx.MainDocumentPart!.Document.Body!;
        var texte = corps.InnerText;
        Assert.Contains("CERTIFICAT DE SCOLARITÉ", texte);
        Assert.Contains("Année scolaire 2026-2027", texte);
        foreach (var paragraphe in certificat.Paragraphes) Assert.Contains(paragraphe.Texte, texte);
        Assert.Contains("Directeur", texte);
        Assert.Contains("Amadou Sahel", texte);
        Assert.Single(corps.Descendants<SectionProperties>());

        // Les noms propres sont en gras, le reste du texte non.
        var nom = corps.Descendants<Run>().First(r => r.InnerText == "SOULEYMANE Aminata");
        Assert.NotNull(nom.RunProperties!.Bold);
        var phrase = corps.Descendants<Run>().First(r => r.InnerText.StartsWith("En foi de quoi", StringComparison.Ordinal));
        Assert.Null(phrase.RunProperties!.Bold);

        var pied = docx.MainDocumentPart.FooterParts.Single().Footer.InnerText;
        Assert.Contains("Complexe Scolaire Le Sahel", pied);
        Assert.Contains("Page 1 / 1", pied);

        Assert.Equal(2, docx.MainDocumentPart.ImageParts.Count()); // le logo et le cachet
    }

    [Fact]
    public void Sans_images_le_Word_du_certificat_garde_l_emplacement_du_logo_et_du_cachet()
    {
        using var memoire = new MemoryStream();

        GenerateurWordBulletins.EcrireCertificat(DocumentsAdministratifsTests.UnCertificat(), memoire, "Certificat", new ImagesBulletinWord(null, null));

        using var docx = Ouvrir(memoire);
        Assert.Empty(docx.MainDocumentPart!.ImageParts);
        var texte = docx.MainDocumentPart.Document.Body!.InnerText;
        Assert.Contains("LOGO", texte);
        Assert.Contains("CACHET", texte);
    }

    /// <summary>Un caractère invisible collé dans un nom (saut de ligne vertical, caractère de contrôle) n'empêche pas l'écriture du Word : il est
    /// retiré, le reste du texte est gardé.</summary>
    [Fact]
    public void Un_caractere_invisible_dans_un_nom_ne_bloque_pas_le_Word()
    {
        var eleve = DocumentsAdministratifsTests.Aminata with { Prenom = "Amina\u000Bta", LieuNaissance = "Nia\u0001mey" };
        using var memoire = new MemoryStream();

        GenerateurWordBulletins.EcrireCertificat(DocumentsAdministratifsTests.UnCertificat(eleve), memoire, "Certificat", new ImagesBulletinWord(null, null));

        using var docx = Ouvrir(memoire);
        Assert.Contains("SOULEYMANE Aminata", docx.MainDocumentPart!.Document.Body!.InnerText);
        Assert.Contains("Niamey", docx.MainDocumentPart.Document.Body.InnerText);
    }

    // =====================================================================================================
    // PDF
    // =====================================================================================================

    private static (Canvas Hote, Window Fenetre) Hote()
    {
        var hote = new Canvas { Width = 0, Height = 0, ClipToBounds = true };
        var fenetre = new Window { Width = 400, Height = 300, Content = new Grid { Children = { hote } } };
        fenetre.Show();
        return (hote, fenetre);
    }

    [AvaloniaFact]
    public async Task Le_PDF_du_recu_a_une_page_A4_et_son_titre()
    {
        var (hote, fenetre) = Hote();
        var recu = DocumentsAdministratifsTests.UnRecu();
        var avancement = new List<int>();
        using var memoire = new MemoryStream();

        await GenerateurPdfBulletins.EcrirePagesAsync(
            hote, [() => new DocumentRecuView { DataContext = recu }], memoire, "Recu REC-2026-000042", avancement.Add);

        var pdf = Encoding.Latin1.GetString(memoire.ToArray());
        Assert.StartsWith("%PDF-", pdf);
        Assert.Single(Regex.Matches(pdf, @"/Type\s*/Page\b"));
        Assert.Single(Regex.Matches(pdf, @"/MediaBox\s*\[0 0 595 842\]")); // A4
        Assert.Contains("Recu REC-2026-000042", pdf); // le titre du document, dans les propriétés du fichier
        Assert.Equal(new[] { 1 }, avancement);
        Assert.Empty(hote.Children); // La page est retirée de l'hôte après son dessin.
        fenetre.Close();
    }

    [AvaloniaFact]
    public async Task Le_PDF_du_certificat_a_une_page_A4()
    {
        var (hote, fenetre) = Hote();
        var certificat = DocumentsAdministratifsTests.UnCertificat();
        using var memoire = new MemoryStream();

        await GenerateurPdfBulletins.EcrirePagesAsync(
            hote, [() => new DocumentCertificatView { DataContext = certificat }], memoire, "Certificat de scolarité");

        var pdf = Encoding.Latin1.GetString(memoire.ToArray());
        Assert.Single(Regex.Matches(pdf, @"/Type\s*/Page\b"));
        Assert.Single(Regex.Matches(pdf, @"/MediaBox\s*\[0 0 595 842\]"));
        Assert.Empty(hote.Children);
        fenetre.Close();
    }

    /// <summary>Le PDF des bulletins passe par le même chemin qu'avant : <c>EcrireAsync</c> délègue à <c>EcrirePagesAsync</c>.</summary>
    [AvaloniaFact]
    public async Task Plusieurs_pages_donnent_plusieurs_pages_A4()
    {
        var (hote, fenetre) = Hote();
        var recu = DocumentsAdministratifsTests.UnRecu();
        var certificat = DocumentsAdministratifsTests.UnCertificat();
        using var memoire = new MemoryStream();

        await GenerateurPdfBulletins.EcrirePagesAsync(
            hote, [() => new DocumentRecuView { DataContext = recu }, () => new DocumentCertificatView { DataContext = certificat }], memoire, "Deux documents");

        var pdf = Encoding.Latin1.GetString(memoire.ToArray());
        Assert.Equal(2, Regex.Matches(pdf, @"/Type\s*/Page\b").Count);
        fenetre.Close();
    }

    // =====================================================================================================
    // Images du Word prises sur la page de l'écran
    // =====================================================================================================

    private static (int Largeur, int Hauteur, int Encre) Lire(byte[]? png)
    {
        using var image = SKBitmap.Decode(png);
        return (image.Width, image.Height, image.Pixels.Count(p => p.Red < 200 || p.Green < 200 || p.Blue < 200));
    }

    [AvaloniaFact]
    public async Task Le_Word_du_certificat_prend_le_logo_et_le_cachet_sur_la_page()
    {
        var (hote, fenetre) = Hote();
        var certificat = DocumentsAdministratifsTests.UnCertificat();

        var images = await RenduPageBulletin.AvecPageAsync(hote, new DocumentCertificatView { DataContext = certificat }, (page, dessin) =>
            new ImagesBulletinWord(RenduPageBulletin.ZoneEnPng(page, dessin, "ZoneLogo"), RenduPageBulletin.ZoneEnPng(page, dessin, "ZoneCachet")));

        var logo = Lire(images.Logo);
        var cachet = Lire(images.Cachet);
        Assert.Equal((272, 272), (logo.Largeur, logo.Hauteur)); // 68 px × 4
        Assert.Equal((560, 560), (cachet.Largeur, cachet.Hauteur)); // 140 px × 4
        Assert.True(logo.Encre > 500, $"Emplacement du logo vide : {logo.Encre} pixels dessinés.");
        Assert.True(cachet.Encre > 300, $"Emplacement du cachet vide : {cachet.Encre} pixels dessinés.");
        fenetre.Close();
    }

    [AvaloniaFact]
    public async Task Le_Word_du_recu_prend_le_logo_sur_la_page_et_n_a_pas_de_cachet()
    {
        var (hote, fenetre) = Hote();
        var recu = DocumentsAdministratifsTests.UnRecu();

        var images = await RenduPageBulletin.AvecPageAsync(hote, new DocumentRecuView { DataContext = recu }, (page, dessin) =>
            new ImagesBulletinWord(RenduPageBulletin.ZoneEnPng(page, dessin, "ZoneLogo"), RenduPageBulletin.ZoneEnPng(page, dessin, "ZoneCachet")));

        Assert.NotNull(images.Logo);
        Assert.Null(images.Cachet);
        fenetre.Close();
    }

    // =====================================================================================================
    // Rendu des pages
    // =====================================================================================================

    private static string TexteDe(TextBlock texte) =>
        texte.Inlines is { Count: > 0 } inlines ? string.Concat(inlines.OfType<AvaloniaRun>().Select(r => r.Text)) : texte.Text ?? string.Empty;

    [AvaloniaFact]
    public void La_page_du_recu_se_dessine_avec_les_donnees_et_sans_litteral_en_dur()
    {
        var recu = DocumentsAdministratifsTests.UnRecu();
        var vue = new DocumentRecuView { DataContext = recu };
        var fenetre = new Window { Width = 900, Height = 1200, Content = vue };
        fenetre.Show();

        var textes = vue.GetVisualDescendants().OfType<TextBlock>().Select(TexteDe).ToList();

        Assert.Contains("COMPLEXE SCOLAIRE LE SAHEL", textes);
        Assert.Contains("REÇU DE PAIEMENT", textes);
        Assert.Contains("Aminata Souleymane", textes);
        Assert.Equal(2, textes.Count(t => t == "Le Comptable")); // une seule signature, sur chaque exemplaire
        Assert.Contains("EXEMPLAIRE ÉCOLE", textes);
        Assert.Contains("EXEMPLAIRE PARENT", textes);
        Assert.Contains("DÉCOUPER ICI", textes);
        Assert.Contains("Reste à payer sur l'année : 40 000 FCFA", textes);
        Assert.DoesNotContain(textes, t => t.Contains("Directeur", StringComparison.Ordinal) || t.Contains("tuteur", StringComparison.Ordinal));
        Assert.DoesNotContain(textes, t => t.Contains("Halima Garba", StringComparison.Ordinal));
        Assert.DoesNotContain(textes, t => t.Contains("NE-NIA-00214", StringComparison.Ordinal));
        Assert.Equal(794, vue.Bounds.Width);
        Assert.Equal(1123, ((Avalonia.Controls.Control)vue.Content!).Bounds.Height); // une feuille A4, pas plus
        var visibles = vue.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(TexteDe);
        Assert.DoesNotContain(visibles, t => t.StartsWith("REÇU ANNULÉ", StringComparison.Ordinal)); // pas de bandeau sur un reçu valide
        fenetre.Close();
    }

    [AvaloniaFact]
    public void La_page_d_un_recu_annule_montre_le_bandeau_rouge()
    {
        var vue = new DocumentRecuView { DataContext = DocumentsAdministratifsTests.UnRecu(annule: true) };
        var fenetre = new Window { Width = 900, Height = 1000, Content = vue };
        fenetre.Show();

        var textes = vue.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(TexteDe).ToList();

        Assert.Contains("REÇU ANNULÉ — ce reçu n'a plus de valeur.", textes);
        fenetre.Close();
    }

    [AvaloniaFact]
    public void La_page_du_certificat_se_dessine_avec_les_noms_en_gras()
    {
        var certificat = DocumentsAdministratifsTests.UnCertificat();
        var vue = new DocumentCertificatView { DataContext = certificat };
        var fenetre = new Window { Width = 900, Height = 1300, Content = vue };
        fenetre.Show();

        var blocs = vue.GetVisualDescendants().OfType<TextBlock>().ToList();
        var textes = blocs.Select(TexteDe).ToList();

        Assert.Contains("CERTIFICAT DE SCOLARITÉ", textes);
        foreach (var paragraphe in certificat.Paragraphes) Assert.Contains(paragraphe.Texte, textes);
        var gras = blocs.SelectMany(b => b.Inlines?.OfType<AvaloniaRun>() ?? []).Where(r => r.FontWeight == FontWeight.Bold).Select(r => r.Text).ToList();
        Assert.Contains("SOULEYMANE Aminata", gras);
        Assert.Contains("3ème A", gras);
        Assert.Equal(794, vue.Bounds.Width);
        Assert.True(vue.Bounds.Height >= 1123);
        fenetre.Close();
    }

    [AvaloniaFact]
    public void Les_morceaux_de_phrase_se_reconstruisent_quand_la_liste_change()
    {
        var texte = new TextBlock();

        SegmentsTexte.SetSegments(texte, [new SegmentTexte("Bonjour "), new SegmentTexte("Aminata", true)]);

        Assert.Equal("Bonjour Aminata", TexteDe(texte));
        Assert.Equal([FontWeight.Normal, FontWeight.Bold], texte.Inlines!.OfType<AvaloniaRun>().Select(r => r.FontWeight));

        SegmentsTexte.SetSegments(texte, [new SegmentTexte("Au revoir")]);
        Assert.Equal("Au revoir", TexteDe(texte));

        SegmentsTexte.SetSegments(texte, null);
        Assert.Empty(texte.Inlines!);
    }
}
