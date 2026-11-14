using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DocumentFormat.OpenXml.Packaging;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.EmploiDuTemps;
using Xunit;
using S = DocumentFormat.OpenXml.Spreadsheet;
using Wd = DocumentFormat.OpenXml.Wordprocessing;

namespace GenieSoft.Client.Tests;

/// <summary>Exports PDF / Excel / Word de l'emploi du temps : modèle commun, puis chaque fichier relu.</summary>
public class ExportEmploiDuTempsTests
{
    private static readonly Guid Classe = Guid.NewGuid();
    private static readonly Guid Annee = Guid.NewGuid();

    private static CreneauEdtApiDto Cours(Guid matiere, Guid prof, int jour, double debut, double fin, string? salle = "Salle 4") =>
        new(Guid.NewGuid(), Classe, matiere, prof, Annee, jour, TimeSpan.FromHours(debut), TimeSpan.FromHours(fin), salle);

    /// <summary>Démo : 6 jours, 8 matières, une semaine de 6e plausible.</summary>
    internal static DocumentEmploiDuTemps Demo()
    {
        string[] matieres = ["Mathématiques", "Français", "Anglais", "Histoire-Géographie", "Sciences de la vie et de la Terre", "Physique-Chimie", "Éducation physique et sportive", "Arts plastiques"];
        string[] profs = ["M. Diallo", "Mme Traoré", "Mrs Johnson", "M. Ouédraogo", "Mme Koné", "M. Sawadogo", "M. Kaboré", "Mme Zongo"];
        var mIds = matieres.Select(_ => Guid.NewGuid()).ToArray();
        var pIds = profs.Select(_ => Guid.NewGuid()).ToArray();
        var plan = new (int M, int J, double D, double F, string? S)[]
        {
            (0, 1, 8, 10, "Salle 12"), (1, 1, 10, 12, "Salle 12"), (2, 1, 14, 15, "Labo langues"), (3, 1, 15, 17, "Salle 12"),
            (4, 2, 8, 10, "Labo SVT"), (0, 2, 10, 11, "Salle 12"), (6, 2, 14, 16, "Terrain"),
            (1, 3, 8, 10, "Salle 12"), (5, 3, 10, 12, "Labo physique"),
            (0, 4, 8, 10, "Salle 12"), (2, 4, 10, 11, "Labo langues"), (7, 4, 11, 12, "Atelier"), (3, 4, 14, 16, "Salle 12"), (1, 4, 16, 17, "Salle 12"),
            (5, 5, 8, 9.5, "Labo physique"), (4, 5, 9.5, 11, "Labo SVT"), (0, 5, 11, 12, "Salle 12"), (6, 5, 15, 17, "Terrain"),
            (1, 6, 8, 10, "Salle 12"), (2, 6, 10, 11, null),
        };
        var cours = plan.Select(p => Cours(mIds[p.M], pIds[p.M], p.J, p.D, p.F, p.S)).ToList();
        return DocumentEmploiDuTemps.Construire("6e A", true, cours,
            mIds.Select((id, i) => (id, matieres[i])).ToDictionary(x => x.id, x => x.Item2),
            pIds.Select((id, i) => (id, profs[i])).ToDictionary(x => x.id, x => x.Item2),
            new IdentiteEcoleEdt("Collège Les Flamboyants de Ouagadougou", Signataire: "Le Directeur"),
            new AnneeScolaireApiDto(Annee, "2026-2027", new DateTime(2026, 10, 1), new DateTime(2027, 6, 30)),
            new DateTime(2026, 11, 14));
    }

    [Fact]
    public void Modele_place_les_blocs_et_fusionne_sur_la_duree()
    {
        var doc = Demo();
        Assert.Equal(6, doc.Jours.Count);
        Assert.Equal(30, doc.PasMinutes); // un cours à 9h30
        Assert.Equal(20, doc.Plages.Count); // 8h–18h par demi-heure
        var maths = doc.Blocs.First(b => b.Matiere == "Mathématiques" && b.Colonne == 0);
        Assert.Equal((0, 4), (maths.LigneDebut, maths.NombreLignes));
        Assert.Equal("Salle 12 · 08h00 – 10h00", maths.Details);
        Assert.Equal("Emploi du temps — 6e A", doc.Titre);
        Assert.Equal("Année scolaire 2026-2027", doc.AnneeScolaire);
    }

    [Fact]
    public void Modele_legende_et_chevauchements()
    {
        var doc = Demo();
        Assert.Equal(8, doc.Legende.Count);
        Assert.Equal(6, doc.Legende.Single(l => l.Matiere == "Mathématiques").HeuresParSemaine);
        Assert.Equal(doc.Blocs.Sum(b => (b.Fin - b.Debut).TotalHours), doc.TotalHeures);
        Assert.Equal(doc.Blocs.Select(b => b.Couleurs).Distinct().Count(), doc.Legende.Count); // une couleur par matière

        var m = Guid.NewGuid();
        var deux = DocumentEmploiDuTemps.Construire("X", true, [Cours(m, Guid.NewGuid(), 1, 8, 10), Cours(m, Guid.NewGuid(), 1, 9, 11)],
            new Dictionary<Guid, string>(), new Dictionary<Guid, string>(), new IdentiteEcoleEdt("É"), null, DateTime.Today);
        Assert.All(deux.Blocs, b => Assert.Equal(2, b.NombreVoies));
        Assert.Equal([0, 1], deux.Blocs.Select(b => b.Voie).Order());
    }

    private static string Dossier()
    {
        var d = Environment.GetEnvironmentVariable("EDT_EXEMPLES") ?? Path.Combine(Path.GetTempPath(), "edt-exemples-tests");
        Directory.CreateDirectory(d);
        return d;
    }

    [Theory]
    [InlineData(FormatFeuilleEdt.A4, "exemple-a4.pdf")]
    [InlineData(FormatFeuilleEdt.A3, "exemple-a3.pdf")]
    public void Pdf_est_ecrit(FormatFeuilleEdt format, string nom)
    {
        using var flux = new MemoryStream();
        GenerateurPdfEmploiDuTemps.Ecrire([Demo(), Demo()], flux, format);
        var octets = flux.ToArray();
        Assert.True(octets.Length > 5000);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(octets, 0, 4));
        File.WriteAllBytes(Path.Combine(Dossier(), nom), octets);
    }

    [Fact]
    public void Excel_est_relu_avec_fusions_couleurs_et_paysage()
    {
        var doc = Demo();
        var chemin = Path.Combine(Dossier(), "exemple.xlsx");
        using (var f = File.Create(chemin)) GenerateurExcelEmploiDuTemps.Ecrire(doc, f);

        using var xlsx = SpreadsheetDocument.Open(chemin, false);
        var classeur = xlsx.WorkbookPart!;
        Assert.Equal(["Emploi du temps", "Récapitulatif"], classeur.Workbook.Sheets!.Elements<S.Sheet>().Select(s => s.Name!.Value!));
        var feuille = ((WorksheetPart)classeur.GetPartById("rId1")).Worksheet;
        var fusions = feuille.Descendants<S.MergeCell>().Select(m => m.Reference!.Value).ToList();
        Assert.Contains("B5:B8", fusions); // Maths lundi 8h–10h : 4 demi-heures
        Assert.Equal(S.OrientationValues.Landscape, feuille.Descendants<S.PageSetup>().Single().Orientation!.Value);
        var fonds = classeur.WorkbookStylesPart!.Stylesheet.Descendants<S.ForegroundColor>().Select(c => c.Rgb!.Value).ToList();
        Assert.Contains("FF" + doc.Blocs[0].Couleurs.Teinte.TrimStart('#'), fonds);
        Assert.Empty(new DocumentFormat.OpenXml.Validation.OpenXmlValidator().Validate(xlsx));
    }

    [Fact]
    public void Word_est_relu_avec_fusions_couleurs_et_paysage()
    {
        var doc = Demo();
        var chemin = Path.Combine(Dossier(), "exemple.docx");
        using (var f = File.Create(chemin)) GenerateurWordEmploiDuTemps.Ecrire(doc, f);

        using var docx = WordprocessingDocument.Open(chemin, false);
        var corps = docx.MainDocumentPart!.Document.Body!;
        Assert.Equal(Wd.PageOrientationValues.Landscape, corps.Descendants<Wd.PageSize>().Single().Orient!.Value);
        Assert.Contains(corps.Descendants<Wd.VerticalMerge>(), v => v.Val?.Value == Wd.MergedCellValues.Restart);
        Assert.Contains(corps.Descendants<Wd.Shading>(), s => s.Fill?.Value == doc.Blocs[0].Couleurs.Teinte.TrimStart('#'));
        Assert.Contains("Mathématiques", corps.InnerText);
        Assert.Empty(new DocumentFormat.OpenXml.Validation.OpenXmlValidator().Validate(docx));
    }
}
