using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.Views.Documents;
using SkiaSharp;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Les cartes d'une classe en un fichier (RAPPORT.md §127.6-C et G, lot 3) : un PDF d'une carte par page au format CR80, une planche A4 de
/// dix cartes jointives avec traits de coupe, un ZIP d'images PNG à 300 ppp ; noms de fichiers et messages (§127.6-F).</summary>
public class ExportCartesScolairesTests
{
    private static DocumentCarteScolaire[] Cartes(int nombre) => Enumerable.Range(1, nombre)
        .Select(i => ConstructeurCarteScolaireTests.Carte(
            ConstructeurCarteScolaireTests.Aichatou(prenom: $"Élève{i}", matricule: $"CSB-{i:0000}"), numero: $"CSB-{i:0000} · 26 · 1"))
        .ToArray();

    private static (Canvas Hote, Window Fenetre) Hote()
    {
        var hote = new Canvas { Width = 0, Height = 0, ClipToBounds = true };
        var fenetre = new Window { Width = 400, Height = 300, Content = new Grid { Children = { hote } } };
        fenetre.Show();
        return (hote, fenetre);
    }

    [Fact]
    public void Les_noms_de_fichiers_disent_la_classe_l_annee_et_la_disposition()
    {
        var cartes = Cartes(3);

        Assert.Equal("cartes-scolaires-4e-b-2026-2027.pdf",
            ExportsCartesScolaires.Pour(FormatExportBulletin.Pdf, DispositionCartes.UneParPage, cartes, "4e B").NomFichier);
        Assert.Equal("planche-cartes-scolaires-4e-b-2026-2027.pdf",
            ExportsCartesScolaires.Pour(FormatExportBulletin.Pdf, DispositionCartes.PlancheA4, cartes, "4e B").NomFichier);
        Assert.Equal("cartes-scolaires-4e-b-2026-2027.zip",
            ExportsCartesScolaires.Pour(FormatExportBulletin.Archive, DispositionCartes.UneParPage, cartes, "4e B").NomFichier);
        Assert.Equal("cartes-scolaires-selection-2026-2027.pdf",
            ExportsCartesScolaires.Pour(FormatExportBulletin.Pdf, DispositionCartes.UneParPage, cartes, null).NomFichier);
    }

    [Fact]
    public void Les_messages_comptent_les_cartes()
    {
        var classe = ExportsCartesScolaires.Pour(FormatExportBulletin.Pdf, DispositionCartes.UneParPage, Cartes(42), "4e B");
        var selection = ExportsCartesScolaires.Pour(FormatExportBulletin.Pdf, DispositionCartes.PlancheA4, Cartes(5), null);
        var une = ExportsCartesScolaires.Pour(FormatExportBulletin.Pdf, DispositionCartes.UneParPage, Cartes(1), "4e B");
        var images = ExportsCartesScolaires.Pour(FormatExportBulletin.Archive, DispositionCartes.UneParPage, Cartes(42), "4e B");

        Assert.Equal("Les 42 cartes de 4e B sont enregistrées : cartes.pdf.", classe.MessageConfirmation("cartes.pdf"));
        Assert.Equal("Les 5 cartes de la sélection sont enregistrées : planche.pdf.", selection.MessageConfirmation("planche.pdf"));
        Assert.Equal("La carte de Élève1 MAHAMADOU IBRAHIM est enregistrée : carte.pdf.", une.MessageConfirmation("carte.pdf"));
        Assert.Equal("42 images enregistrées dans cartes.zip.", images.MessageConfirmation("cartes.zip"));
        Assert.Equal("Les 42 cartes de 4e B sont ouvertes dans votre lecteur PDF : imprimez à 100 %, sans « Ajuster à la page ».",
            classe.MessageImpression());
        // §233 : la planche compte ses feuilles et renvoie au trait de contrôle de 5 cm.
        Assert.Equal("Les 5 cartes de la sélection sont ouvertes dans votre lecteur PDF sur 1 feuille A4 : imprimez en « Taille réelle » (100 %), "
                     + "puis vérifiez que le trait du bas mesure 5 cm.", selection.MessageImpression());
        Assert.Equal("Les 23 cartes de 4e B sont ouvertes dans votre lecteur PDF sur 3 feuilles A4 : imprimez en « Taille réelle » (100 %), "
                     + "puis vérifiez que le trait du bas mesure 5 cm.",
            ExportsCartesScolaires.Pour(FormatExportBulletin.Pdf, DispositionCartes.PlancheA4, Cartes(23), "4e B").MessageImpression());
    }

    [Fact]
    public void Une_planche_porte_dix_cartes_au_plus()
    {
        var export = ExportsCartesScolaires.Pour(FormatExportBulletin.Pdf, DispositionCartes.PlancheA4, Cartes(23), "4e B");

        Assert.Equal([10, 10, 3], export.Planches.Select(p => p.Count));
    }

    [Fact]
    public void La_planche_place_dix_cartes_jointives_centrees_sur_la_feuille()
    {
        var positions = GeometriePlanche.Positions;

        Assert.Equal(10, positions.Count);
        Assert.Equal((GeometriePlanche.Gauche, GeometriePlanche.Haut), (positions[0].X, positions[0].Y));
        Assert.Equal(GeometriePlanche.Gauche + GeometriePlanche.LargeurCarte, positions[1].X, 3);
        Assert.Equal(GeometriePlanche.Haut + GeometriePlanche.HauteurCarte, positions[2].Y, 3);
        // Les marges gauche et droite sont égales, comme le haut et le bas : la planche est centrée.
        Assert.Equal(GeometriePlanche.LargeurPage - GeometriePlanche.Gauche - 2 * GeometriePlanche.LargeurCarte, GeometriePlanche.Gauche, 3);
        Assert.Equal(GeometriePlanche.HauteurPage - GeometriePlanche.Haut - 5 * GeometriePlanche.HauteurCarte, GeometriePlanche.Haut, 3);
        // Assez de marge pour les traits de coupe (5 mm et 1 mm d'écart) et les imprimantes de bureau.
        Assert.True(GeometriePlanche.Haut * 25.4 / 96 > 6.5);
    }

    [Fact]
    public void Les_traits_de_coupe_marquent_chaque_ligne_de_coupe_hors_des_cartes()
    {
        var traits = GeometriePlanche.TraitsDeCoupe;

        // 3 lignes de coupe verticales (gauche, milieu, droite) et 6 horizontales, chacune marquée aux deux bords : 18 traits.
        Assert.Equal(18, traits.Count);
        var gauche = GeometriePlanche.Gauche;
        var droite = GeometriePlanche.Gauche + 2 * GeometriePlanche.LargeurCarte;
        var haut = GeometriePlanche.Haut;
        var bas = GeometriePlanche.Haut + 5 * GeometriePlanche.HauteurCarte;
        Assert.All(traits, t =>
        {
            var dansLaZone = Math.Max(t.X1, t.X2) > gauche + 0.01 && Math.Min(t.X1, t.X2) < droite - 0.01
                             && Math.Max(t.Y1, t.Y2) > haut + 0.01 && Math.Min(t.Y1, t.Y2) < bas - 0.01;
            Assert.False(dansLaZone, "Un trait de coupe empiète sur les cartes.");
        });
    }

    /// <summary>§233 : le trait de contrôle mesure 5 cm, dans la marge du bas, entre deux traits de coupe ; l'en-tête et la consigne tiennent dans la
    /// marge du haut sans croiser un trait de coupe.</summary>
    [Fact]
    public void Le_trait_de_controle_et_les_textes_de_marge_restent_hors_des_cartes_et_des_traits_de_coupe()
    {
        const double mm = 96 / 25.4;
        var trait = GeometriePlanche.TraitDeControle;
        var bas = GeometriePlanche.Haut + GeometriePlanche.Rangees * GeometriePlanche.HauteurCarte;

        Assert.Equal(trait.Y1, trait.Y2);
        Assert.Equal(50 * mm, trait.X2 - trait.X1, 6);
        Assert.InRange(trait.Y1, bas + 2 * mm, GeometriePlanche.HauteurPage - 5 * mm);
        Assert.True(trait.X1 > GeometriePlanche.Gauche + mm && trait.X2 < GeometriePlanche.Gauche + GeometriePlanche.LargeurCarte - mm);
        var legende = GeometriePlanche.ZoneLegendeControle;
        Assert.True(legende.Y > bas && legende.Bottom < trait.Y1 - mm, "La légende « 5 cm » doit être entre les cartes et le trait.");

        var coupesVerticales = GeometriePlanche.TraitsDeCoupe.Where(t => t.X1 == t.X2).Select(t => t.X1).Distinct().ToList();
        Assert.Equal(3, coupesVerticales.Count);
        Assert.All(new[] { GeometriePlanche.ZoneEnTete, GeometriePlanche.ZoneConsigne, legende }, zone =>
            Assert.DoesNotContain(coupesVerticales, x => x > zone.X - 0.5 * mm && x < zone.Right + 0.5 * mm));
        Assert.All(new[] { GeometriePlanche.ZoneEnTete, GeometriePlanche.ZoneConsigne }, zone =>
        {
            Assert.True(zone.Y >= 5 * mm, "Le texte du haut tomberait dans la zone non imprimable.");
            Assert.True(zone.Bottom <= GeometriePlanche.Haut - 0.5 * mm, "Le texte du haut touche les cartes.");
        });
    }

    [AvaloniaFact]
    public async Task Le_PDF_d_une_carte_par_page_a_autant_de_pages_CR80_que_de_cartes()
    {
        var (hote, fenetre) = Hote();
        var export = ExportsCartesScolaires.Pour(FormatExportBulletin.Pdf, DispositionCartes.UneParPage, Cartes(3), "4e B");
        var plan = PlanExport.Depuis(export);
        using var memoire = new MemoryStream();

        await GenerateurPdfBulletins.EcrirePagesAsync(hote, plan.Pages, memoire, plan.Titre, format: plan.FormatPage);

        var pdf = Encoding.Latin1.GetString(memoire.ToArray());
        Assert.Equal(3, Regex.Matches(pdf, @"/Type\s*/Page\b").Count);
        Assert.Equal(3, Regex.Matches(pdf, @"/MediaBox\s*\[0 0 243 153\]").Count);
        fenetre.Close();
    }

    [AvaloniaFact]
    public async Task La_planche_A4_garde_les_cartes_a_leur_taille_reelle()
    {
        var (hote, fenetre) = Hote();
        var export = ExportsCartesScolaires.Pour(FormatExportBulletin.Pdf, DispositionCartes.PlancheA4, Cartes(12), "4e B");
        var plan = PlanExport.Depuis(export);
        using var memoire = new MemoryStream();

        Assert.Equal(2, plan.NombrePages);
        var taille = await RenduPageBulletin.AvecPageAsync(hote, plan.Pages[0](), (page, _) =>
        {
            var cartes = page.GetLogicalDescendants().OfType<DocumentCarteScolaireView>().ToList();
            Assert.Equal(10, cartes.Count);
            return page.Bounds.Size;
        });
        await GenerateurPdfBulletins.EcrirePagesAsync(hote, plan.Pages, memoire, plan.Titre, format: plan.FormatPage);

        // La page est la feuille A4 du PDF (595 × 842 pt) à 96 ppp : rejouée à l'échelle 0,75 exactement, la carte garde 85,6 × 54 mm.
        Assert.Equal(FormatPagePdf.A4.Largeur * 4 / 3, taille.Width, 2);
        Assert.Equal(FormatPagePdf.A4.Hauteur * 4 / 3, taille.Height, 2);
        var pdf = Encoding.Latin1.GetString(memoire.ToArray());
        Assert.Equal(2, Regex.Matches(pdf, @"/MediaBox\s*\[0 0 595 842\]").Count);
        fenetre.Close();
    }

    /// <summary>§233 : chaque feuille dit l'école, la classe et son numéro en haut à gauche, la consigne « Taille réelle » en haut à droite, et porte
    /// le trait de 5 cm légendé. Avec un nom d'école très long, l'en-tête est raccourci, mais le numéro de la feuille reste entier dans la marge.
    /// Les rendus vont dans CAPTURES_CARTE si la variable est posée.</summary>
    [AvaloniaFact]
    public async Task La_feuille_dit_l_ecole_la_classe_son_numero_et_la_consigne_meme_avec_un_nom_d_ecole_tres_long()
    {
        var (hote, fenetre) = Hote();
        var plan = PlanExport.Depuis(ExportsCartesScolaires.Pour(FormatExportBulletin.Pdf, DispositionCartes.PlancheA4, Cartes(12), "4e B"));

        // Les textes de la feuille, hors des cartes.
        static System.Collections.Generic.List<TextBlock> Marges(UserControl page) => page.GetLogicalDescendants().OfType<TextBlock>()
            .Where(t => !t.GetLogicalAncestors().OfType<DocumentCarteScolaireView>().Any()).ToList();

        var (textes, png) = await RenduPageBulletin.AvecPageAsync(hote, plan.Pages[1](), (page, dessin) =>
            (Marges(page).Select(t => t.Text).ToList(), RenduPageBulletin.PageEnPng(page, dessin, 150)));

        Assert.Equal([Cartes(1)[0].NomEcole, " · 4e B · feuille 2 sur 2", PlancheCartesView.Consigne, "5 cm"], textes);

        const string nomLong = "COMPLEXE SCOLAIRE PRIVÉ LAÏC BILINGUE LES ÉTOILES DU SAHEL DE NIAMEY ET DE SA RÉGION";
        var longues = Cartes(3).Select(c => c with { NomEcole = nomLong }).ToArray();
        var planLong = PlanExport.Depuis(ExportsCartesScolaires.Pour(FormatExportBulletin.Pdf, DispositionCartes.PlancheA4, longues, "Terminale D2"));
        var pngLong = await RenduPageBulletin.AvecPageAsync(hote, planLong.Pages[0](), (page, dessin) =>
        {
            var marges = Marges(page);
            var numero = marges.Single(t => t.Text == " · Terminale D2 · feuille 1 sur 1");
            var enTete = marges.Single(t => t.Text == nomLong);
            var zone = GeometriePlanche.ZoneEnTete;
            var gaucheNumero = numero.TranslatePoint(new Point(0, 0), page)!.Value.X;
            var gaucheEnTete = enTete.TranslatePoint(new Point(0, 0), page)!.Value.X;

            Assert.True(numero.Bounds.Width >= numero.DesiredSize.Width - 0.5, "La classe et le numéro de la feuille sont raccourcis.");
            Assert.True(gaucheNumero + numero.Bounds.Width <= zone.Right + 0.5,
                $"Le numéro de la feuille sort de la marge : {gaucheNumero + numero.Bounds.Width} > {zone.Right}.");
            Assert.True(gaucheEnTete >= zone.X - 0.5 && gaucheEnTete + enTete.Bounds.Width <= gaucheNumero + 0.5,
                "L'en-tête déborde de la marge ou chevauche le numéro de la feuille.");
            return RenduPageBulletin.PageEnPng(page, dessin, 150);
        });

        var dossier = Environment.GetEnvironmentVariable("CAPTURES_CARTE");
        if (!string.IsNullOrEmpty(dossier))
        {
            Directory.CreateDirectory(dossier);
            await File.WriteAllBytesAsync(Path.Combine(dossier, "planche-a4-feuille-2.png"), png);
            await File.WriteAllBytesAsync(Path.Combine(dossier, "planche-a4-nom-long.png"), pngLong);
        }

        fenetre.Close();
    }

    [AvaloniaFact]
    public async Task Le_ZIP_contient_une_image_PNG_par_carte_aux_noms_distincts()
    {
        var (hote, fenetre) = Hote();
        var cartes = Cartes(2).Append(Cartes(1)[0]).ToArray(); // deux fois le même élève : les noms restent distincts
        var export = ExportsCartesScolaires.Pour(FormatExportBulletin.Archive, DispositionCartes.UneParPage, cartes, "4e B");
        var plan = PlanExport.Depuis(export);
        var avancements = new System.Collections.Generic.List<string>();
        using var memoire = new MemoryStream();

        await plan.EcrireImage!(hote, memoire, avancements.Add);

        memoire.Position = 0;
        using var zip = new ZipArchive(memoire, ZipArchiveMode.Read);
        Assert.Equal(3, zip.Entries.Count);
        Assert.Equal(3, zip.Entries.Select(e => e.FullName).Distinct().Count());
        Assert.All(zip.Entries, e => Assert.EndsWith(".png", e.FullName));
        await using (var flux = zip.Entries[0].Open())
        using (var copie = new MemoryStream())
        {
            await flux.CopyToAsync(copie);
            using var image = SKBitmap.Decode(copie.ToArray());
            Assert.Equal((1011, 638), (image.Width, image.Height));
        }

        Assert.Equal("Création des images : 3 sur 3…", avancements[^1]);
        fenetre.Close();
    }

    /// <summary>§208 : une classe de 50 élèves sort en entier, chaque carte au même format exact (CR80 par page, 10 par planche A4) ; les images
    /// restent à 300 ppp (1 011 × 638 px) : nettes à l'impression.</summary>
    [AvaloniaFact]
    public async Task Une_classe_de_50_eleves_sort_en_entier_au_meme_format()
    {
        var (hote, fenetre) = Hote();
        var cartes = Cartes(50);

        var parPage = PlanExport.Depuis(ExportsCartesScolaires.Pour(FormatExportBulletin.Pdf, DispositionCartes.UneParPage, cartes, "4e B"));
        using var pdf1 = new MemoryStream();
        await GenerateurPdfBulletins.EcrirePagesAsync(hote, parPage.Pages, pdf1, parPage.Titre, format: parPage.FormatPage);
        var texte1 = Encoding.Latin1.GetString(pdf1.ToArray());
        Assert.Equal(50, Regex.Matches(texte1, @"/Type\s*/Page\b").Count);
        Assert.Equal(50, Regex.Matches(texte1, @"/MediaBox\s*\[0 0 243 153\]").Count); // toutes identiques

        var planches = PlanExport.Depuis(ExportsCartesScolaires.Pour(FormatExportBulletin.Pdf, DispositionCartes.PlancheA4, cartes, "4e B"));
        using var pdf2 = new MemoryStream();
        await GenerateurPdfBulletins.EcrirePagesAsync(hote, planches.Pages, pdf2, planches.Titre, format: planches.FormatPage);
        Assert.Equal(5, Regex.Matches(Encoding.Latin1.GetString(pdf2.ToArray()), @"/MediaBox\s*\[0 0 595 842\]").Count);

        var images = PlanExport.Depuis(ExportsCartesScolaires.Pour(FormatExportBulletin.Archive, DispositionCartes.UneParPage, cartes, "4e B"));
        using var zip = new MemoryStream();
        await images.EcrireImage!(hote, zip, _ => { });
        zip.Position = 0;
        using var archive = new ZipArchive(zip, ZipArchiveMode.Read);
        Assert.Equal(50, archive.Entries.Count);
        foreach (var entree in archive.Entries)
        {
            await using var flux = entree.Open();
            using var copie = new MemoryStream();
            await flux.CopyToAsync(copie);
            using var image = SKBitmap.Decode(copie.ToArray());
            Assert.Equal((1011, 638), (image.Width, image.Height));
        }

        fenetre.Close();
    }
}
