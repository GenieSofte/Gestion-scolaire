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
        var pages = BulletinsCollege();
        var mesures = await Lire(Papier(pages), (page, _) => Mesures(page, "Blocs", "BlocChef", "ZoneCachet", "Pied"));

        Assert.Equal("page : 794 × 1123", mesures[0][0]);
        Assert.EndsWith(", 150 × 150", mesures[0][3]); // ZoneCachet
        Assert.Contains(mesures[0], m => m.StartsWith("case Redouble", StringComparison.Ordinal));
        MemeBasAMatieresEgales(pages, mesures);
    }

    /// <summary>Même chose pour le bulletin professionnel : cadre des appréciations et du cachet (4 cm), cases, pied.</summary>
    [AvaloniaFact]
    public async Task Le_bas_du_bulletin_professionnel_ne_bouge_pas_d_un_eleve_a_l_autre()
    {
        var pages = BulletinsPro();
        var mesures = await Lire(Papier(pages), (page, _) => Mesures(page, "BlocChef", "ZoneCachet", "Pied"));

        Assert.Equal("page : 794 × 1123", mesures[0][0]);
        Assert.EndsWith(", 150 × 150", mesures[0][2]); // ZoneCachet
        Assert.Contains(mesures[0], m => m.StartsWith("case Assez bonne", StringComparison.Ordinal));
        MemeBasAMatieresEgales(pages, mesures);
    }

    /// <summary>Sans ligne vide, quel que soit le nombre de matières : le tableau n'a que les matières, la page reste une feuille A4, et
    /// seul un écart court (l'espace des rangées, aéré selon la place) sépare le tableau des cadres du bas (RAPPORT.md §244).</summary>
    [AvaloniaFact]
    public async Task Le_tableau_n_a_que_les_matieres_et_touche_presque_les_cadres_du_bas()
    {
        var lus = await Lire(Papier(BulletinsCollege().Concat(BulletinsPro())), (page, _) =>
        {
            var lignes = page.GetVisualDescendants().OfType<ItemsControl>().Single(i => ReferenceEquals(i.ItemsSource, ((DocumentBulletin)page.DataContext!).Tableau.Lignes));
            var tableau = lignes.GetVisualAncestors().OfType<Border>().First(b => Grid.GetRow(b) == 3);
            var cadre = page.FindControl<Control>(page is DocumentBulletinView ? "Blocs" : "BlocChef")!;
            return (Matieres: ((DocumentBulletin)page.DataContext!).Tableau.Lignes.Count, Lignes: lignes.ItemCount, page.Bounds.Height,
                Ecart: cadre.TranslatePoint(default, page)!.Value.Y - tableau.TranslatePoint(new Point(0, tableau.Bounds.Height), page)!.Value.Y);
        });

        Assert.All(lus, l =>
        {
            Assert.Equal(l.Matieres, l.Lignes);
            Assert.Equal(1123, l.Height);
            Assert.InRange(l.Ecart, 4.9, 32); // espace des rangées (5 à 21 px) + 3 px de sécurité
        });
        Assert.Contains(lus, l => l.Matieres == 1);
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

        // Au moins 158 px ; identique à nombre de matières égal (une classe), plus haut avec peu de matières (RAPPORT.md §244).
        Assert.Equal(pages.Count, corps.Count);
        Assert.All(corps, c => Assert.True(int.Parse(c.Split(' ')[0]) >= 2370 && c.EndsWith(" exact", StringComparison.Ordinal), c));
        Assert.All(pages.Select((d, i) => (d.Tableau.Lignes.Count, corps[i])).GroupBy(x => x.Count), g => Assert.Single(g.Select(x => x.Item2).Distinct()));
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
        Assert.All(pages.Select((d, i) => (d.Tableau.Lignes.Count, string.Join("|", cadres[i]))).GroupBy(x => x.Count),
            g => Assert.Single(g.Select(x => x.Item2).Distinct())); // le même à nombre de matières égal (RAPPORT.md §244)
        Assert.EndsWith(" exact", cadres[0][^1]); // OBSERVATION

        var cachets = tables.SelectMany(t => t.Descendants<W.TableCell>().Where(c => c.TableCellProperties?.VerticalMerge is not null)).ToList();
        Assert.Equal(pages.Count * 4, cachets.Count); // CONDUITE, TRAVAIL, DÉCISION, OBSERVATION
        Assert.All(cachets, c => Assert.Equal("top", c.TableCellProperties!.TableCellVerticalAlignment?.Val?.InnerText));
        Assert.All(cachets.Where(c => c.TableCellProperties!.VerticalMerge!.Val?.Value == W.MergedCellValues.Restart),
            c => Assert.Equal("", c.Elements<W.Paragraph>().First().InnerText));
        SansMentionsRetirees(docx);
    }

    /// <summary>Dans le Word, aucune ligne vide sous les matières, et seul l'écart habituel (8,3 px ; 9 px en professionnel) sépare le
    /// tableau des cadres du bas : la place libre aère les matières et agrandit le cadre du bas (RAPPORT.md §244).</summary>
    [Fact]
    public void Dans_le_Word_le_tableau_n_a_aucune_ligne_vide()
    {
        static List<(int Vides, int Ecart)> Tableaux(List<DocumentBulletin> pages, string premiereColonne)
        {
            using var docx = Word(pages);
            var tableaux = docx.MainDocumentPart!.Document!.Body!.Descendants<W.Table>()
                .Where(t => t.Elements<W.TableRow>().First().InnerText.StartsWith(premiereColonne, StringComparison.Ordinal))
                .ToList();
            Assert.Equal(pages.Count, tableaux.Count);
            return tableaux.Select(t => (t.Elements<W.TableRow>().Count(r => r.InnerText.Length == 0),
                int.Parse(Assert.IsType<W.Paragraph>(t.NextSibling()).ParagraphProperties!.SpacingBetweenLines!.Line!.Value!))).ToList();
        }

        Assert.All(Tableaux(BulletinsCollege(), "DISCIPLINES"), t => Assert.Equal((0, 125), t));
        Assert.All(Tableaux(BulletinsPro(), "MATIÈRES"), t => Assert.Equal((0, 135), t));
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
    /// <summary>Le bas est le même à nombre de matières égal (une classe) ; d'une classe à l'autre seul le pied reste en place (RAPPORT.md §244).</summary>
    private static void MemeBasAMatieresEgales(List<DocumentBulletin> pages, List<List<string>> mesures)
    {
        var parMatieres = pages.Select((d, i) => (d.Tableau.Lignes.Count, mesures[i])).GroupBy(x => x.Count).ToList();
        Assert.Contains(parMatieres, g => g.Count() > 1);
        Assert.All(parMatieres, g => Assert.All(g, m => Assert.Equal(g.First().Item2, m.Item2)));
        Assert.All(mesures, m => Assert.Equal(mesures[0].Single(z => z.StartsWith("Pied", StringComparison.Ordinal)), m.Single(z => z.StartsWith("Pied", StringComparison.Ordinal))));
    }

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
