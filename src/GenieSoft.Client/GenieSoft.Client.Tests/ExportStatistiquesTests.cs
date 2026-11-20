using System.IO.Compression;
using System.Xml.Linq;
using GenieSoft.Client.ViewModels.Statistiques;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Rapport PDF et classeur Excel des statistiques.</summary>
public class ExportStatistiquesTests
{
    private static readonly XNamespace S = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    internal static RapportStatistiques Rapport(int nombreClasses = 6) => new(
        "Complexe Scolaire Le Sahel", null, "2026-2027", "Tous les cycles", "Toutes les classes", "Tous", new DateTime(2026, 11, 19, 9, 30, 0), "Aminata Souleymane",
        Effectif: Enumerable.Range(0, nombreClasses).Sum(i => 30 + i), NombreClasses: nombreClasses, Filles: Enumerable.Range(0, nombreClasses).Sum(i => 14 + i % 3),
        Garcons: Enumerable.Range(0, nombreClasses).Sum(i => 16 + i - i % 3),
        Examens: [new("BEPC", true, 42, 18, 3), new("Baccalauréat", false, 0, 0, 0)],
        Ages: [new("≤ 10 ans", 40), new("11–13 ans", 60), new("14–16 ans", 50), new("17–19 ans", 25), new("20 ans et +", 5)],
        Classes: Enumerable.Range(0, nombreClasses).Select(i => new LigneClasseRapport(i < nombreClasses / 2 ? "Collège" : "Lycée", $"Classe {i + 1}",
            30 + i, 14 + i % 3, 16 + i - i % 3)).ToList());

    [Fact]
    public void Le_pdf_est_valide_et_le_tableau_des_classes_passe_sur_plusieurs_pages_quand_il_est_long()
    {
        using var flux = new MemoryStream();
        GenerateurPdfStatistiques.Ecrire(Rapport(14), flux);

        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(flux.ToArray(), 0, 4));
        Assert.Equal(2, GenerateurPdfStatistiques.CompterPages(Rapport(4)));
        Assert.True(GenerateurPdfStatistiques.CompterPages(Rapport(60)) >= 3);

        // GENIESOFT_APERCU_STATS=<dossier> : garde un exemple PDF et Excel pour le regarder.
        if (Environment.GetEnvironmentVariable("GENIESOFT_APERCU_STATS") is { Length: > 0 } dossier)
        {
            File.WriteAllBytes(Path.Combine(dossier, "apercu.pdf"), flux.ToArray());
            using var excel = File.Create(Path.Combine(dossier, "apercu.xlsx"));
            GenerateurExcelStatistiques.Ecrire(Rapport(14), excel);
        }
    }

    [Fact]
    public void Un_rapport_sans_eleve_ni_examen_sort_quand_meme()
    {
        var vide = Rapport(0) with { Filles = null, Garcons = null, Examens = [new("BEPC", false, 0, 0, 0)], Ages = [] };
        using var flux = new MemoryStream();
        GenerateurPdfStatistiques.Ecrire(vide, flux);
        GenerateurExcelStatistiques.Ecrire(vide, new MemoryStream());
        Assert.True(flux.Length > 1000);
        Assert.Null(vide.TauxReussite);
    }

    [Theory]
    [InlineData(1234, "1 234")]
    [InlineData(0, "0")]
    public void Les_nombres_ont_une_espace_entre_les_milliers(int n, string attendu) =>
        Assert.Equal(attendu, GenerateurPdfStatistiques.Nombre(n));

    [Fact]
    public void Les_pourcentages_sont_au_format_francais() =>
        Assert.Equal("70 %", GenerateurPdfStatistiques.Pourcent(0.7));

    [Fact]
    public void Le_classeur_a_quatre_feuilles_des_nombres_et_des_formules()
    {
        using var flux = new MemoryStream();
        GenerateurExcelStatistiques.Ecrire(Rapport(), flux);
        flux.Position = 0;
        using var zip = new ZipArchive(flux);

        var classeur = XDocument.Load(zip.GetEntry("xl/workbook.xml")!.Open());
        Assert.Equal(["Synthèse", "Examens", "Âges", "Classes"], classeur.Descendants(S + "sheet").Select(f => (string)f.Attribute("name")!));

        var classes = XDocument.Load(zip.GetEntry("xl/worksheets/sheet4.xml")!.Open());
        var cellules = classes.Descendants(S + "c").ToDictionary(c => (string)c.Attribute("r")!);
        Assert.Null(cellules["E4"].Attribute("t")); // effectif : un vrai nombre, pas du texte
        Assert.Equal("30", cellules["E4"].Element(S + "v")!.Value);
        Assert.Equal("SUBTOTAL(109,E4:E9)", cellules["E10"].Element(S + "f")!.Value);
        Assert.Equal(Rapport().Effectif.ToString(), cellules["E10"].Element(S + "v")!.Value);
        Assert.NotNull(classes.Descendants(S + "autoFilter").SingleOrDefault());

        var examens = XDocument.Load(zip.GetEntry("xl/worksheets/sheet2.xml")!.Open()).Descendants(S + "c").ToDictionary(c => (string)c.Attribute("r")!);
        Assert.Equal("IF(C4+D4=0,\"\",C4/(C4+D4))", examens["F4"].Element(S + "f")!.Value); // taux = admis / (admis + ajournés)
    }

    [Fact]
    public void Le_nom_du_fichier_dit_l_ecole_l_annee_et_la_date() =>
        Assert.Equal("Statistiques_Complexe-Scolaire-Le-Sahel_2026-2027_2026-11-19.xlsx", Rapport().NomFichier("xlsx"));
}
