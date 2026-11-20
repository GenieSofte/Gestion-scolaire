using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using GenieSoft.Client.ViewModels.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Les fichiers de la liste des élèves (RAPPORT.md §160) : Excel lisible avec ses formules justes, PDF paginé.</summary>
public class ExportListeElevesTests
{
    private static ExportListeEleves Export(int nombre, string? classe = "6ème A") => new(
        "Complexe Le Sahel", null, "2026-2027", classe, "Classe : 6ème A  ·  Élèves actifs",
        Enumerable.Range(1, nombre).Select(i => new EleveExporte($"NE-{i:0000}", $"NOM{i}", $"Prénom {i}", classe ?? "5ème B",
            i % 3 == 0 ? "Masculin" : "Féminin", new DateTime(2013, 3, 1).AddDays(i), 13, "Niamey", i % 7 == 0 ? "Inactif" : "Actif")).ToList(),
        new DateTime(2026, 11, 20, 10, 30, 0), "Aïcha Moussa");

    [Fact]
    public void L_excel_a_la_colonne_classe_des_vraies_dates_les_filtres_et_un_total_juste()
    {
        var export = Export(30);
        using var flux = new MemoryStream();
        GenerateurExcelListeEleves.Ecrire(export, flux);

        using var zip = new ZipArchive(new MemoryStream(flux.ToArray()));
        var feuille = XDocument.Load(zip.GetEntry("xl/worksheets/sheet1.xml")!.Open());
        XNamespace s = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var textes = feuille.Descendants(s + "t").Select(t => t.Value).ToList();

        Assert.Equal(GenerateurExcelListeEleves.Colonnes, textes.Skip(2).Take(10));
        Assert.Contains("Classe", textes);
        Assert.Contains("Liste des élèves — 6ème A", textes);
        Assert.Equal("A4:J34", feuille.Descendants(s + "autoFilter").Single().Attribute("ref")!.Value);
        Assert.Equal("4", feuille.Descendants(s + "pane").Single().Attribute("ySplit")!.Value); // titres figés
        var g5 = feuille.Descendants(s + "c").Single(c => c.Attribute("r")!.Value == "G5");
        Assert.Equal(new DateTime(2013, 3, 2).ToOADate().ToString(System.Globalization.CultureInfo.InvariantCulture), g5.Element(s + "v")!.Value);
        var formules = feuille.Descendants(s + "f").Select(f => f.Value).ToList();
        Assert.Contains("COUNTIF(F5:F34,\"F*\")", formules);
        var filles = feuille.Descendants(s + "c").Single(c => c.Element(s + "f")?.Value == "COUNTIF(F5:F34,\"F*\")");
        Assert.Equal(export.Filles.ToString(), filles.Element(s + "v")!.Value);
        Assert.Equal(20, export.Filles);
        Assert.NotNull(zip.GetEntry("xl/styles.xml"));
        Assert.Contains("_xlnm._FilterDatabase", new StreamReader(zip.GetEntry("xl/workbook.xml")!.Open()).ReadToEnd());
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(20, 1)]
    [InlineData(200, 9)]
    public void Le_pdf_est_en_paysage_et_passe_a_la_page_suivante(int eleves, int pagesMin)
    {
        using var flux = new MemoryStream();
        GenerateurPdfListeEleves.Ecrire(Export(eleves), flux);

        var pdf = Encoding.Latin1.GetString(flux.ToArray());
        Assert.StartsWith("%PDF-", pdf);
        Assert.Contains("/MediaBox [0 0 842 595]", pdf);
        var pages = Regex.Matches(pdf, @"/Type\s*/Page\b").Count;
        Assert.Equal(GenerateurPdfListeEleves.CompterPages(eleves), pages);
        Assert.True(pages >= pagesMin);
    }

    [Fact]
    public void La_pagination_ne_perd_ni_ne_double_aucun_eleve()
    {
        for (var n = 0; n <= 120; n++)
        {
            var pages = GenerateurPdfListeEleves.Paginer(n);
            var suivant = 0;
            foreach (var (debut, nombre) in pages)
            {
                Assert.Equal(suivant, debut);
                suivant += nombre;
            }

            Assert.Equal(n, suivant);
            Assert.All(pages.Skip(1), p => Assert.True(p.Nombre > 0)); // pas de page vide après la première
        }
    }

    [Theory]
    [InlineData("2013-03-10", "2026-03-09", 12)]
    [InlineData("2013-03-10", "2026-03-10", 13)]
    public void L_age_est_revolu_au_jour_de_l_export(string naissance, string jour, int attendu) =>
        Assert.Equal(attendu, ExportListeEleves.Age(DateTime.Parse(naissance), DateTime.Parse(jour)));
}
