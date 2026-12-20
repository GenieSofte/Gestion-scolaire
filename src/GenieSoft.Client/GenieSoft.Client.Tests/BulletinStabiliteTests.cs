using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.Views.Documents;
using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Regles;
using SkiaSharp;
using Xunit;
using W = DocumentFormat.OpenXml.Wordprocessing;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Des bulletins identiques d'un élève à l'autre, à l'écran, à l'export et à l'impression (RAPPORT.md §238). L'en-tête et le tableau des
/// notes suivent ce qui est saisi ; le bas du bulletin (conduite, tableau d'honneur, travail, assiduité, observations ; appréciation du
/// chef, signature et cachet ; pied) a une hauteur fixe et tombe au même endroit sur chaque page, quels que soient les cases cochées, la
/// longueur de l'appréciation, le cachet ou le nombre de matières.
/// </summary>
public class BulletinStabiliteTests
{
    /// <summary>Une appréciation du chef à la longueur maximale permise.</summary>
    private static readonly string AppreciationLongue = string.Concat(Enumerable.Repeat(
        "Résultats en baisse ce semestre ; des efforts réguliers sont attendus en classe et à la maison. ", 4))[..ReglesConseilClasse.LongueurAppreciationGeneraleMax];

    // =====================================================================================================
    // Écran, export et impression
    // =====================================================================================================

    /// <summary>Le bas du bulletin de collège (blocs, cadre du chef, cachet, pied) et chaque case à cocher tombent au même endroit sur tous
    /// les bulletins, et la page garde la taille d'une feuille A4. La case du cachet fait 4 cm : la place d'un vrai cachet (RAPPORT.md §239).</summary>
    [AvaloniaFact]
    public async Task Le_bas_du_bulletin_college_ne_bouge_pas_d_un_eleve_a_l_autre()
    {
        var mesures = await Lire(Papier(BulletinsCollege()), (page, _) => Mesures(page, "Blocs", "BlocChef", "ZoneCachet", "Pied"));

        Assert.Equal("page : 794 × 1123", mesures[0][0]);
        Assert.EndsWith(", 150 × 150", mesures[0][3]); // ZoneCachet
        Assert.Contains(mesures[0], m => m.StartsWith("case Redouble", StringComparison.Ordinal));
        Assert.All(mesures.Skip(1), m => Assert.Equal(mesures[0], m));
    }

    /// <summary>Même chose pour le bulletin professionnel : cadre des appréciations et du cachet (4 cm), cases, pied.</summary>
    [AvaloniaFact]
    public async Task Le_bas_du_bulletin_professionnel_ne_bouge_pas_d_un_eleve_a_l_autre()
    {
        var mesures = await Lire(Papier(BulletinsPro()), (page, _) => Mesures(page, "BlocChef", "ZoneCachet", "Pied"));

        Assert.Equal("page : 794 × 1123", mesures[0][0]);
        Assert.EndsWith(", 150 × 150", mesures[0][2]); // ZoneCachet
        Assert.Contains(mesures[0], m => m.StartsWith("case Assez bonne", StringComparison.Ordinal));
        Assert.All(mesures.Skip(1), m => Assert.Equal(mesures[0], m));
    }

    /// <summary>Le tableau des notes descend jusqu'aux cadres du bas quel que soit le nombre de matières, même une seule : des lignes vides
    /// entières le prolongent, comme sur un bulletin imprimé, jusqu'à ce qu'il ne reste pas la place d'une de plus ; les lignes touchent
    /// le bas du tableau, et seul l'écart des rangées de la page (8,3 px ; 9 px en professionnel) le sépare des cadres (RAPPORT.md §239).</summary>
    [AvaloniaFact]
    public async Task Le_tableau_descend_jusqu_aux_cadres_du_bas_quel_que_soit_le_nombre_de_matieres()
    {
        var lus = await Lire(Papier(BulletinsCollege().Concat(BulletinsPro())), (page, _) =>
        {
            var panneau = page.GetVisualDescendants().OfType<PanneauLignesRemplies>().Single();
            var montrees = panneau.Children.Where(l => l.Bounds.Top < panneau.Bounds.Height).ToList();
            var tableau = panneau.GetVisualAncestors().OfType<Border>().First(b => Grid.GetRow(b) == 3);
            var cadre = page.FindControl<Control>(page is DocumentBulletinView ? "Blocs" : "BlocChef")!;
            return (Matieres: panneau.LignesReelles, Vides: montrees.Count - panneau.LignesReelles,
                Place: panneau.Bounds.Height - montrees.Sum(l => l.DesiredSize.Height),
                LigneVide: panneau.Children[panneau.LignesReelles].DesiredSize.Height,
                Blanc: panneau.Bounds.Height - montrees[^1].Bounds.Bottom,
                Ecart: cadre.TranslatePoint(default, page)!.Value.Y - tableau.TranslatePoint(new Point(0, tableau.Bounds.Height), page)!.Value.Y);
        });

        Assert.All(lus, l =>
        {
            Assert.True(l.Place >= 0 && l.Place < l.LigneVide, $"{l}"); // pas la place d'une ligne vide de plus
            Assert.InRange(l.Blanc, -1, 1);
            Assert.InRange(l.Ecart, 7, 10);
        });
        Assert.All(lus.Where(l => l.Matieres == 1), l => Assert.True(l.Vides >= 8, $"{l}"));
    }

    /// <summary>Une appréciation de 300 caractères (le maximum) se resserre pour tenir entière dans sa case, sans la grandir ni être coupée.</summary>
    [AvaloniaFact]
    public async Task Une_appreciation_de_300_caracteres_tient_entiere_dans_sa_case()
    {
        var pages = new[] { BulletinsCollege()[0], BulletinsPro()[0] }.Select(p => AvecAppreciation(p, AppreciationLongue));

        var lues = await Lire(Papier(pages), (page, _) =>
        {
            var texte = page.GetVisualDescendants().OfType<TexteAjuste>().Single();
            var lignes = texte.TextLayout.TextLines;
            return (texte.FontSize, Coupee: lignes.Any(l => l.HasCollapsed), Caracteres: lignes.Sum(l => l.Length));
        });

        Assert.All(lues, l =>
        {
            Assert.InRange(l.FontSize, 9.5, 13.2);
            Assert.False(l.Coupee);
            Assert.True(l.Caracteres >= AppreciationLongue.Length, $"{l.Caracteres} caractères posés sur {AppreciationLongue.Length}."); // + la fin de paragraphe
        });
    }

    /// <summary>Le cercle « CACHET de l'établissement » sert de repère à l'écran ; à l'export et à l'impression, la case reste blanche.</summary>
    [AvaloniaFact]
    public async Task Le_repere_du_cachet_est_a_l_ecran_mais_jamais_sur_le_papier()
    {
        DocumentBulletin[] pages = [BulletinsCollege()[0], BulletinsPro()[0]];
        static (bool Repere, bool Dessine) Cachet(UserControl page, SKPicture dessin) =>
            (page.GetVisualDescendants().OfType<Panel>().Single(p => p.Classes.Contains("repere")).IsEffectivelyVisible,
             RenduPageBulletin.ZoneEnPng(page, dessin, "ZoneCachet") is not null);

        Assert.All(await Lire(pages.Select(Ecran), Cachet), c => Assert.Equal((true, true), c));
        Assert.All(await Lire(Papier(pages), Cachet), c => Assert.Equal((false, false), c));
    }

    /// <summary>Le bulletin n'explique aucun calcul et n'a ni visa des parents, ni numéro de version, ni numéro de page ; sans cachet réel,
    /// le mot « CACHET » n'y est pas.</summary>
    [AvaloniaFact]
    public async Task Le_bulletin_imprime_n_a_ni_explication_de_calcul_ni_visa_ni_version_ni_numero_de_page()
    {
        var textes = await Lire(Papier(BulletinsCollege().Concat(BulletinsPro())), (page, _) => Textes(page));

        Assert.All(textes, t =>
        {
            Assert.DoesNotContain(t, x => MentionsRetirees.Any(m => x.Contains(m, StringComparison.Ordinal)));
            Assert.DoesNotContain("CACHET", t);
        });
        Assert.Contains("Fait à Mirriah, le 15/02/2026", textes[0]);
    }

    /// <summary>En-tête : une information par ligne, l'une sous l'autre. Collège : le pays, la devise, le ministère, la direction régionale
    /// et le nom de l'école ; à droite, calés en bas comme le nom de l'école, le lieu puis le téléphone. Professionnel : les lignes du
    /// modèle, le nom de l'école, puis le lieu et le téléphone. Ni e-mail ni agrément, même renseignés (RAPPORT.md §239).</summary>
    [AvaloniaFact]
    public async Task L_en_tete_donne_une_information_par_ligne()
    {
        DocumentBulletin AvecCoordonnees((ApercuBulletinClasse Apercu, Guid Eleve) classe)
        {
            var entree = ConstructeurDocumentBulletinTests.Entree(classe.Apercu, classe.Eleve);
            return ConstructeurDocumentBulletin.Construire(entree with
            {
                Etablissement = entree.Etablissement with { Email = "contact@ces-ibil.ne", NumeroAgrement = "MEP/A-2026-0001" },
            });
        }

        var college = AvecCoordonnees(ConstructeurDocumentBulletinTests.Bulletin1());
        var pro = AvecCoordonnees(ConstructeurDocumentBulletinProfessionnelTests.Bulletin2());
        Assert.All(new[] { college, pro }, d => Assert.Equal(["Mirriah, Zinder", "Tél. +227 20 00 00 00"], d.Entete.Coordonnees));

        await Lire(Papier([college, pro]), (page, _) =>
        {
            var e = ((DocumentBulletin)page.DataContext!).Entete;
            if (page is DocumentBulletinView)
            {
                UneParLigne(page, [e.LignePays, e.LigneDevise, e.LigneMinistere, e.LigneDirection, e.NomEcole]);
                Assert.Equal(Bas(page, e.NomEcole), Bas(page, e.Coordonnees[^1]), 1.0);
            }
            else
            {
                UneParLigne(page, [.. e.Lignes, $"« {e.NomEcole} »"]);
            }

            UneParLigne(page, e.Coordonnees);
            return true;
        });
    }

    // =====================================================================================================
    // Word
    // =====================================================================================================

    /// <summary>Dans le Word aussi, le corps du cadre du chef a une hauteur exacte de 158 px (2 370 twips), la place d'un cachet de 4 cm et
    /// d'une signature (RAPPORT.md §239), sur chaque bulletin : une appréciation longue se resserre au lieu de grandir le cadre.</summary>
    [Fact]
    public void Dans_le_Word_le_cadre_du_chef_garde_sa_hauteur_exacte_sur_chaque_bulletin()
    {
        var pages = BulletinsCollege();
        using var docx = Word(pages);

        var corps = docx.MainDocumentPart!.Document!.Body!.Descendants<W.TableRow>()
            .Where(r => r.InnerText == "APPRÉCIATION DU CHEF D'ÉTABLISSEMENT")
            .Select(r => Hauteur(r.NextSibling<W.TableRow>()!))
            .ToList();

        Assert.Equal(Enumerable.Repeat("2370 exact", pages.Count), corps);
        SansMentionsRetirees(docx);
    }

    /// <summary>Dans le Word professionnel, le cadre des appréciations a les mêmes lignes, de mêmes hauteurs, sur chaque bulletin ; la ligne
    /// OBSERVATION a une hauteur exacte : une appréciation longue se resserre au lieu de pousser le cadre. La case fusionnée du cachet
    /// est calée en haut : calée en bas, LibreOffice la descendait de 13 px sur un bulletin sur deux et coupait la fonction du
    /// signataire. Sans cachet, sa place reste blanche au-dessus du nom.</summary>
    [Fact]
    public void Dans_le_Word_professionnel_le_cadre_des_appreciations_est_le_meme_sur_chaque_bulletin()
    {
        var pages = BulletinsPro();
        using var docx = Word(pages);

        var tables = docx.MainDocumentPart!.Document!.Body!.Descendants<W.Table>()
            .Where(t => t.Elements<W.TableRow>().First().InnerText.StartsWith("APPRÉCIATIONS", StringComparison.Ordinal))
            .ToList();
        var cadres = tables.Select(t => t.Elements<W.TableRow>().Select(Hauteur).ToList()).ToList();

        Assert.Equal(pages.Count, cadres.Count);
        Assert.All(cadres, c => Assert.Equal(cadres[0], c));
        Assert.EndsWith(" exact", cadres[0][^1]); // OBSERVATION

        var cachets = tables.SelectMany(t => t.Descendants<W.TableCell>().Where(c => c.TableCellProperties?.VerticalMerge is not null)).ToList();
        Assert.Equal(pages.Count * 4, cachets.Count); // CONDUITE, TRAVAIL, DÉCISION, OBSERVATION
        Assert.All(cachets, c => Assert.Equal("top", c.TableCellProperties!.TableCellVerticalAlignment?.Val?.InnerText));
        Assert.All(cachets.Where(c => c.TableCellProperties!.VerticalMerge!.Val?.Value == W.MergedCellValues.Restart),
            c => Assert.Equal("", c.Elements<W.Paragraph>().First().InnerText));
        SansMentionsRetirees(docx);
    }

    /// <summary>Dans le Word aussi, des lignes vides prolongent le tableau des notes jusqu'aux cadres du bas : d'autant plus nombreuses
    /// qu'il y a peu de matières, d'une même hauteur exacte sur une page, entre une demi-ligne et une ligne et demie de texte. Sous le
    /// tableau, jamais plus d'une demi-ligne de blanc en plus de l'écart habituel, même avec moins d'une ligne de place (le premier
    /// bulletin pro, 12 matières) (RAPPORT.md §239).</summary>
    [Fact]
    public void Dans_le_Word_des_lignes_vides_prolongent_le_tableau_des_notes()
    {
        static List<(List<int> Vides, int Blanc)> Tableaux(List<DocumentBulletin> pages, string premiereColonne)
        {
            using var docx = Word(pages);
            var tableaux = docx.MainDocumentPart!.Document!.Body!.Descendants<W.Table>()
                .Where(t => t.Elements<W.TableRow>().First().InnerText.StartsWith(premiereColonne, StringComparison.Ordinal))
                .ToList();
            Assert.Equal(pages.Count, tableaux.Count);
            return tableaux.Select(t =>
            {
                var vides = t.Elements<W.TableRow>().Where(r => r.InnerText.Length == 0).Select(Hauteur).ToList();
                Assert.All(vides, h => Assert.EndsWith(" exact", h));
                // Le paragraphe qui suit le tableau : l'écart avant les cadres du bas, en interligne exacte (twips).
                var ecart = Assert.IsType<W.Paragraph>(t.NextSibling());
                return (vides.Select(h => int.Parse(h.Split(' ')[0])).ToList(), int.Parse(ecart.ParagraphProperties!.SpacingBetweenLines!.Line!.Value!));
            }).ToList();
        }

        var college = Tableaux(BulletinsCollege(), "DISCIPLINES");
        var pro = Tableaux(BulletinsPro(), "MATIÈRES");

        // La dernière page a une seule matière ; l'avant-dernière du collège en a cinq.
        Assert.True(college[^1].Vides.Count > college[^2].Vides.Count && college[^2].Vides.Count > 0, $"{college[^1].Vides.Count} puis {college[^2].Vides.Count} lignes vides.");
        Assert.True(pro[^1].Vides.Count >= 8, $"{pro[^1].Vides.Count} lignes vides.");
        Assert.All(college.Concat(pro), t => Assert.All(t.Vides, h => Assert.Equal(t.Vides[0], h)));
        Assert.All(college.SelectMany(t => t.Vides), h => Assert.InRange(h, 168, 506)); // une matière d'une ligne : 22,5 px (337 twips)
        Assert.All(pro.SelectMany(t => t.Vides), h => Assert.InRange(h, 188, 564));     // 25,1 px (376 twips)
        Assert.All(college, t => Assert.InRange(t.Blanc, 124, 293)); // écart de 8,3 px (124 twips) + moins d'une demi-ligne
        Assert.All(pro, t => Assert.InRange(t.Blanc, 135, 323));     // écart de 9 px (135 twips) + moins d'une demi-ligne
    }

    /// <summary>Dans le Word, le lieu puis le téléphone sont dans la case du bas de la colonne de droite, calée en bas : là où étaient
    /// l'e-mail et l'agrément, au niveau du nom de l'école (RAPPORT.md §239).</summary>
    [Fact]
    public void Dans_le_Word_le_lieu_et_le_telephone_sont_en_bas_de_l_en_tete()
    {
        using var docx = Word([BulletinsCollege()[0]]);

        var entete = docx.MainDocumentPart!.Document!.Body!.Descendants<W.Table>().First().Elements<W.TableRow>().ToList();
        var coordonnees = entete[^1].Elements<W.TableCell>().Last();

        Assert.Equal(2, entete.Count);
        Assert.Equal("Mirriah, ZinderTél. +227 20 00 00 00", coordonnees.InnerText);
        Assert.Equal("bottom", coordonnees.TableCellProperties!.TableCellVerticalAlignment?.Val?.InnerText);
    }

    // =====================================================================================================
    // Les bulletins comparés
    // =====================================================================================================

    /// <summary>Des bulletins de collège aussi différents que possible : cases cochées ou non (décision, conduite, travail), fille ou
    /// garçon, ex aequo, appréciation de 300 caractères, signature et cachet numériques, une autre classe de cinq matières, et en dernier
    /// une seule matière.</summary>
    private static List<DocumentBulletin> BulletinsCollege()
    {
        var (apercu, eleve) = ConstructeurDocumentBulletinTests.Bulletin1();
        var camarades = apercu.Resultat.Eleves.Select(e => e.EleveId).Where(id => id != eleve).ToList();
        apercu = apercu with { Conseil = new Dictionary<Guid, DecisionConseilApiDto> { [camarades[3]] = Conseil(camarades[3], "Blâme", "Avertissement", "Redouble") } };
        DocumentBulletin Page(Guid id, string? decision = null, string sexe = "M") =>
            ConstructeurDocumentBulletin.Construire(ConstructeurDocumentBulletinTests.Entree(apercu, id, decision, sexe));

        var premier = Page(eleve, "Passe");
        var seule = Guid.NewGuid();
        var cinqMatieres = ConstructeurDocumentBulletinTests.Apercu(
            [new EleveCalcul(seule, true, "F")],
            [("Français", 3m), ("Mathématiques", 4m), ("Anglais", 2m), ("Histoire-Géographie", 2m), ("Éducation physique et sportive", 1m)],
            [(seule, "Français", 12m), (seule, "Mathématiques", 9.5m), (seule, "Anglais", 14m), (seule, "Histoire-Géographie", 11m), (seule, "Éducation physique et sportive", 15m)]);
        return
        [
            premier,
            Page(camarades[0], sexe: "F"),
            Page(camarades[1], "Exclu"),
            Page(camarades[3]),
            AvecAppreciation(premier, AppreciationLongue),
            AvecVisuels(premier),
            ConstructeurDocumentBulletin.Construire(ConstructeurDocumentBulletinTests.Entree(cinqMatieres, seule, sexe: "F")),
            AvecUneMatiere(premier),
        ];
    }

    /// <summary>Des bulletins professionnels différents : admis, refusé, première période sans moyenne annuelle ni décision, conduite et
    /// travail cochés par le conseil, appréciation de 300 caractères, signature et cachet numériques, et en dernier une seule matière.</summary>
    private static List<DocumentBulletin> BulletinsPro()
    {
        var (apercu, eleve) = ConstructeurDocumentBulletinProfessionnelTests.Bulletin2();
        var (premierePeriode, autre) = ConstructeurDocumentBulletinProfessionnelTests.Bulletin2(numeroPeriode: 1);
        var conseil = apercu with { Conseil = new Dictionary<Guid, DecisionConseilApiDto> { [eleve] = Conseil(eleve, "Assez bonne", "Bon", "Admis(e)") } };
        var admis = ConstructeurDocumentBulletinProfessionnelTests.Document(apercu, eleve, "Admis(e)");
        return
        [
            admis,
            ConstructeurDocumentBulletinProfessionnelTests.Document(apercu, eleve, "Refusé(e)"),
            ConstructeurDocumentBulletinProfessionnelTests.Document(premierePeriode, autre),
            ConstructeurDocumentBulletinProfessionnelTests.Document(conseil, eleve),
            AvecAppreciation(admis, AppreciationLongue),
            AvecVisuels(admis),
            AvecUneMatiere(admis),
        ];
    }

    private static DecisionConseilApiDto Conseil(Guid eleve, string conduite, string travail, string decision) =>
        new(Guid.NewGuid(), eleve, Guid.NewGuid(), Guid.NewGuid(), conduite, travail, null, decision, null, null);

    private static DocumentBulletin AvecAppreciation(DocumentBulletin page, string texte) =>
        page with { Signatures = page.Signatures with { AppreciationChef = texte } };

    private static DocumentBulletin AvecVisuels(DocumentBulletin page) =>
        page with { Signatures = page.Signatures with { Signature = ExportBulletinsTests.CachetEnDataUri(), Cachet = ExportBulletinsTests.CachetEnDataUri() } };

    /// <summary>Le même bulletin réduit à sa première matière (les totaux ne changent pas : seule la mise en page compte ici).</summary>
    private static DocumentBulletin AvecUneMatiere(DocumentBulletin page) =>
        page with { Tableau = page.Tableau with { Lignes = [page.Tableau.Lignes[0]] } };

    /// <summary>Les mentions retirées du bulletin (RAPPORT.md §238) : explications des calculs, visa des parents, version, numéro de page ;
    /// la colonne « VISA du professeur » s'appelle « SIGNATURE du professeur » (RAPPORT.md §239).</summary>
    private static readonly string[] MentionsRetirees = ["par défaut", "fixée au conseil", "somme des", "multipliée", "parents", "PARENTS", "Version", "Page", "VISA"];

    // =====================================================================================================
    // Outils
    // =====================================================================================================

    /// <summary>Pose chaque page dans une fenêtre, comme l'export et l'impression, puis lit ce que <paramref name="lire"/> en tire.</summary>
    private static async Task<List<T>> Lire<T>(IEnumerable<UserControl> pages, Func<UserControl, SKPicture, T> lire)
    {
        var hote = new Canvas { Width = 0, Height = 0, ClipToBounds = true };
        var fenetre = new Window { Width = 400, Height = 300, Content = new Grid { Children = { hote } } };
        fenetre.Show();
        try
        {
            var lus = new List<T>();
            foreach (var page in pages) lus.Add(await RenduPageBulletin.AvecPageAsync(hote, page, lire));
            return lus;
        }
        finally
        {
            fenetre.Close();
        }
    }

    /// <summary>Les pages telles que l'export et l'impression les dessinent (classe « papier »).</summary>
    private static IEnumerable<UserControl> Papier(IEnumerable<DocumentBulletin> pages) => pages.Select(RenduPageBulletin.CreerPage);

    /// <summary>La page telle que l'écran Bulletin la montre.</summary>
    private static UserControl Ecran(DocumentBulletin page) =>
        page.EstProfessionnel ? new DocumentBulletinProView { DataContext = page } : new DocumentBulletinView { DataContext = page };

    /// <summary>Où tombent la page, les zones nommées et chaque case à cocher, au centième de pixel : une ligne par élément.</summary>
    private static List<string> Mesures(UserControl page, params string[] zones) =>
    [
        $"page : {page.Bounds.Width:0.##} × {page.Bounds.Height:0.##}",
        .. zones.Select(z => Position(z, page.FindControl<Control>(z)!, page)),
        .. page.GetVisualDescendants().OfType<ContentPresenter>().Where(c => c.Content is CaseACocher)
            .Select(c => Position("case " + ((CaseACocher)c.Content!).Libelle, c, page)),
    ];

    private static string Position(string nom, Visual element, Visual page)
    {
        var coin = element.TranslatePoint(default, page)!.Value;
        return $"{nom} : {coin.X:0.##}, {coin.Y:0.##}, {element.Bounds.Width:0.##} × {element.Bounds.Height:0.##}";
    }

    /// <summary>Le texte d'un TextBlock, simple ou fait de Run.</summary>
    private static string Texte(TextBlock bloc) =>
        bloc.Inlines is { Count: > 0 } runs ? string.Concat(runs.OfType<Run>().Select(r => r.Text)) : bloc.Text ?? string.Empty;

    /// <summary>Le texte visible de la page, un élément par TextBlock (les copies transparentes des cases sont ignorées).</summary>
    private static List<string> Textes(Visual page) =>
        page.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.Opacity > 0).Select(Texte).ToList();

    /// <summary>Chaque texte attendu est seul dans son TextBlock, tient sur une ligne, et se trouve sous le précédent.</summary>
    private static void UneParLigne(UserControl page, IReadOnlyList<string> attendus)
    {
        var blocs = page.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).ToList();
        var hauts = attendus.Select(a =>
        {
            Assert.False(string.IsNullOrEmpty(a));
            var bloc = Assert.Single(blocs, b => Texte(b) == a);
            Assert.Single(bloc.TextLayout.TextLines);
            return bloc.TranslatePoint(default, page)!.Value.Y;
        }).ToList();
        Assert.True(hauts.Zip(hauts.Skip(1)).All(p => p.First < p.Second), string.Join(" ; ", attendus.Zip(hauts, (a, h) => $"{a} à {h:0.#}")));
    }

    /// <summary>Le bas, dans la page, du seul TextBlock visible qui porte ce texte.</summary>
    private static double Bas(Visual page, string texte)
    {
        var bloc = page.GetVisualDescendants().OfType<TextBlock>().Single(t => t.IsEffectivelyVisible && Texte(t) == texte);
        return bloc.TranslatePoint(new Point(0, bloc.Bounds.Height), page)!.Value.Y;
    }

    /// <summary>Le Word des pages, ouvert en lecture après le validateur Open XML.</summary>
    private static WordprocessingDocument Word(IReadOnlyList<DocumentBulletin> pages)
    {
        var memoire = new MemoryStream();
        GenerateurWordBulletins.Ecrire(pages, memoire, "Bulletins", new ImagesBulletinWord(null, null));
        memoire.Position = 0;
        var docx = WordprocessingDocument.Open(memoire, false);
        var erreurs = new OpenXmlValidator(FileFormatVersions.Office2013).Validate(docx).ToList();
        Assert.True(erreurs.Count == 0, string.Join(Environment.NewLine, erreurs.Select(e => $"{e.Path?.XPath} : {e.Description}")));
        return docx;
    }

    /// <summary>« twips règle » pour une ligne de tableau Word de hauteur imposée, « libre » sinon.</summary>
    private static string Hauteur(W.TableRow ligne) =>
        ligne.TableRowProperties?.GetFirstChild<W.TableRowHeight>() is { } h ? $"{h.Val?.Value} {h.HeightType?.InnerText}" : "libre";

    private static void SansMentionsRetirees(WordprocessingDocument docx)
    {
        var parties = docx.MainDocumentPart!;
        var texte = parties.Document!.Body!.InnerText + string.Concat(parties.FooterParts.Select(f => f.Footer!.InnerText));
        Assert.All(MentionsRetirees, m => Assert.DoesNotContain(m, texte));
        Assert.DoesNotContain("CACHET", texte.Replace("CACHET ET SIGNATURE", string.Empty, StringComparison.Ordinal));
    }
}
