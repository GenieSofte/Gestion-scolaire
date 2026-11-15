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
        Assert.Equal(15, doc.Plages.Count); // 8h–12h et 14h–17h par demi-heure, plus une bande « Pause » 12h–14h
        var maths = doc.Blocs.First(b => b.Matiere == "Mathématiques" && b.Colonne == 0);
        Assert.Equal((0, 4), (maths.LigneDebut, maths.NombreLignes));
        Assert.Equal("08h00 – 10h00", maths.Horaire);
        Assert.Equal("Emploi du temps — 6e A", doc.Titre);
        Assert.Equal("Année scolaire 2026-2027", doc.AnneeScolaire);
    }

    /// <summary>Période courte : en-tête « Semaine du … » et jours datés ; période longue : « Valable du … au … » et jours sans date.</summary>
    [Fact]
    public void Modele_semaine_datee_ou_periode_longue()
    {
        var m = Guid.NewGuid();
        var cours = new[] { Cours(m, Guid.NewGuid(), 1, 8, 10) };
        var noms = new Dictionary<Guid, string> { [m] = "Maths" };
        var semaine = DocumentEmploiDuTemps.Construire("6e A", true, cours, noms, new Dictionary<Guid, string>(), new IdentiteEcoleEdt("É"), null, DateTime.Today,
            new PeriodeEdtApiDto(Guid.NewGuid(), Classe, Annee, new DateTime(2026, 11, 16), new DateTime(2026, 11, 21), null));
        Assert.Equal("Semaine du 16 au 21 novembre 2026", semaine.Periode);
        Assert.Equal("Lundi 16/11", semaine.Jours[0]);
        Assert.Equal("Samedi 21/11", semaine.Jours[5]);
        Assert.Equal("Semaine du 30 novembre au 5 décembre 2026", DocumentEmploiDuTemps.LibelleSemaine(new DateTime(2026, 11, 30), new DateTime(2026, 12, 5)));

        var trimestre = DocumentEmploiDuTemps.Construire("6e A", true, cours, noms, new Dictionary<Guid, string>(), new IdentiteEcoleEdt("É"), null, DateTime.Today,
            new PeriodeEdtApiDto(Guid.NewGuid(), Classe, Annee, new DateTime(2026, 10, 1), new DateTime(2026, 12, 18), "Trimestre 1"));
        Assert.Equal("Valable du 1 octobre 2026 au 18 décembre 2026", trimestre.Periode);
        Assert.Equal("Lundi", trimestre.Jours[0]);

        using var flux = new MemoryStream();
        var demo = Demo();
        GenerateurPdfEmploiDuTemps.Ecrire([demo with { Periode = semaine.Periode, Jours = [.. semaine.Jours] }], flux, FormatFeuilleEdt.A4);
        File.WriteAllBytes(Path.Combine(Dossier(), "exemple-semaine.pdf"), flux.ToArray());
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

    /// <summary>Le vrai export remonté par l'utilisateur : 1ère A, 2026-2027.</summary>
    public static DocumentEmploiDuTemps PremiereA()
    {
        var m = new Dictionary<string, Guid>();
        var e = new Dictionary<string, Guid>();
        Guid M(string n) => m.TryGetValue(n, out var g) ? g : m[n] = Guid.NewGuid();
        Guid E(string n) => e.TryGetValue(n, out var g) ? g : e[n] = Guid.NewGuid();
        const string svt = "Sciences de la Vie et de la Terre", pc = "Physique-Chimie", eps = "Éducation Physique et Sportive",
            hg = "Histoire-Géographie", maths = "Mathématiques", philo = "Philosophie", fr = "Français", ang = "Anglais";
        // Les cours sans salle ni enseignant cités reprennent l'enseignant de la matière (une matière = un enseignant).
        var prof = new Dictionary<string, string>
        {
            [svt] = "Sahara Adamou", [fr] = "Abdoulaye Boubacar", [pc] = "Balkissa Garba", [eps] = "Yahaya Moumouni", [hg] = "Seydou Sani",
            [maths] = "Zara Tahirou", [philo] = "Rahila Adamou", [ang] = "Fati Seyni",
        };
        var plan = new (string Mat, int J, int D, int F, string? S)[]
        {
            (svt, 1, 8, 9, null), (fr, 1, 9, 11, "Salle 9"),
            (pc, 2, 9, 10, "Salle 62"), (svt, 2, 10, 11, null),
            (eps, 3, 8, 9, null), (hg, 3, 9, 10, "Salle 122"), (maths, 3, 10, 11, "Salle 4"), (hg, 3, 11, 12, "Salle 5"), (philo, 3, 14, 15, "Salle 21"), (pc, 3, 15, 16, "Salle 23"),
            (eps, 4, 14, 15, null),
            (ang, 5, 8, 9, "Salle 7"), (maths, 5, 9, 10, "Salle 2"), (fr, 5, 10, 11, null), (maths, 5, 11, 12, "Salle 17"), (ang, 5, 14, 15, "Salle 22"), (philo, 5, 15, 16, "Salle 21"),
            (fr, 6, 9, 10, null),
        };
        var cours = plan.Select(x => Cours(M(x.Mat), E(prof[x.Mat]), x.J, x.D, x.F, x.S)).ToList();
        return DocumentEmploiDuTemps.Construire("1ère A", true, cours, m.ToDictionary(x => x.Value, x => x.Key), e.ToDictionary(x => x.Value, x => x.Key),
            new IdentiteEcoleEdt("Complexe scolaire Génie de Niamey", Signataire: "Le Proviseur"),
            new AnneeScolaireApiDto(Annee, "2026-2027", new DateTime(2026, 10, 1), new DateTime(2027, 6, 30)), new DateTime(2026, 11, 14));
    }

    [Fact]
    public void Heures_vides_compressees_de_la_premiere_a_la_derniere_heure_avec_pause()
    {
        var doc = PremiereA();
        Assert.Equal(60, doc.PasMinutes);
        Assert.Equal(["8h", "9h", "10h", "11h", "Pause", "14h", "15h"], doc.Plages.Select(p => p.Libelle));
        var pause = doc.Plages.Single(p => p.Pause);
        Assert.Equal((TimeSpan.FromHours(12), TimeSpan.FromHours(14)), (pause.Debut, pause.Fin));
        var philo = doc.Blocs.First(b => b.Matiere == "Philosophie");
        Assert.Equal((5, 1), (philo.LigneDebut, philo.NombreLignes)); // 14h : juste après la bande Pause
    }

    [Fact]
    public void Une_heure_vide_isolee_reste_une_heure()
    {
        var m = Guid.NewGuid();
        var doc = DocumentEmploiDuTemps.Construire("X", true, [Cours(m, Guid.NewGuid(), 1, 8, 9), Cours(m, Guid.NewGuid(), 1, 10, 11)],
            new Dictionary<Guid, string>(), new Dictionary<Guid, string>(), new IdentiteEcoleEdt("É"), null, DateTime.Today);
        Assert.Equal(["8h", "9h", "10h"], doc.Plages.Select(p => p.Libelle));
    }

    [Theory]
    [InlineData("Sciences de la Vie et de la Terre", "SVT")]
    [InlineData("Éducation physique et sportive", "EPS")]
    [InlineData("Histoire-Géographie", "Hist-Géo")]
    [InlineData("Français", "Français")]
    public void Abreviations_des_matieres(string nom, string attendu) => Assert.Equal(attendu, AbreviationsEdt.Matiere(nom));

    [Theory]
    [InlineData("Abdoulaye Boubacar", "A. Boubacar")]
    [InlineData("Mme Traoré", "Mme Traoré")]
    [InlineData("Zara", "Zara")]
    public void Abreviation_des_enseignants(string nom, string attendu) => Assert.Equal(attendu, AbreviationsEdt.Personne(nom));

    [Fact]
    public void Pdf_A4_cours_d_une_heure_tout_visible_sans_ellipse_dans_l_ordre_de_l_ecran()
    {
        var doc = PremiereA();
        var journal = new List<(BlocEdt Bloc, string[] Lignes)>();
        using (var f = File.Create(Path.Combine(Dossier(), "1ere-a-a4.pdf")))
            GenerateurPdfEmploiDuTemps.Ecrire([doc], f, FormatFeuilleEdt.A4, journal);

        Assert.Equal(doc.Blocs.Count, journal.Count);
        foreach (var (b, lignes) in journal)
        {
            Assert.DoesNotContain(lignes, l => l.Contains('…'));
            var attendu = new[] { b.Horaire, b.Salle }.Where(t => t is not null).ToList();
            Assert.Equal(attendu, lignes[^attendu.Count..]); // horaire puis salle, en dernier
            var nom = b.Intervenant.Split(' ')[^1];
            Assert.Contains(lignes, l => l.EndsWith(nom)); // enseignant présent (éventuellement « A. Boubacar »)
        }
    }

    [Fact]
    public void Exports_exemples_premiere_a()
    {
        var doc = PremiereA();
        using (var f = File.Create(Path.Combine(Dossier(), "1ere-a-a3.pdf"))) GenerateurPdfEmploiDuTemps.Ecrire([doc], f, FormatFeuilleEdt.A3);
        var xlsx = Path.Combine(Dossier(), "1ere-a.xlsx");
        using (var f = File.Create(xlsx)) GenerateurExcelEmploiDuTemps.Ecrire(doc, f);
        var docx = Path.Combine(Dossier(), "1ere-a.docx");
        using (var f = File.Create(docx)) GenerateurWordEmploiDuTemps.Ecrire(doc, f);
        using var x = SpreadsheetDocument.Open(xlsx, false);
        Assert.Empty(new DocumentFormat.OpenXml.Validation.OpenXmlValidator().Validate(x));
        using var w = WordprocessingDocument.Open(docx, false);
        Assert.Empty(new DocumentFormat.OpenXml.Validation.OpenXmlValidator().Validate(w));
        Assert.Contains("Pause · 12h – 14h", w.MainDocumentPart!.Document.Body!.InnerText);
    }
}
