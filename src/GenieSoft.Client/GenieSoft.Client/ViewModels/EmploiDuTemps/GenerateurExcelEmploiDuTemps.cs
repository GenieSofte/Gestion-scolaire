using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace GenieSoft.Client.ViewModels.EmploiDuTemps;

/// <summary>
/// Emploi du temps en Excel (.xlsx) : même mise en page que le PDF (titre fusionné, un cours = cellules fusionnées sur sa
/// durée, fond Teinte, bordure gauche épaisse Accent, texte centré), impression paysage sur une page, plus un onglet
/// « Récapitulatif ». Paquet écrit à la main (XML + zip) comme GenerateurWordBulletins : pas de bibliothèque dans le poste.
/// </summary>
public static class GenerateurExcelEmploiDuTemps
{
    private static readonly XNamespace S = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace Ct = "http://schemas.openxmlformats.org/package/2006/content-types";
    private const string Police = "Public Sans"; // Excel la remplace par une police sans empattement (Calibri) si elle manque.

    // Styles fixes (index dans cellXfs) ; les styles de matières suivent, un par couleur.
    private const int StyleTitre = 1, StyleSousTitre = 2, StyleEntete = 3, StyleHeure = 4, StyleVide = 5, StyleRecapEntete = 6, StyleRecap = 7, StyleTotal = 8;

    public static void Ecrire(DocumentEmploiDuTemps doc, Stream sortie)
    {
        var couleurs = doc.Blocs.Select(b => b.Couleurs).Concat(doc.Legende.Select(l => l.Couleurs)).Distinct().ToList();
        int StyleBloc(Services.CouleurMatiere c) => 9 + couleurs.IndexOf(c);
        var nbCol = doc.Jours.Count + 1;
        var derniere = Colonne(nbCol - 1);
        const int ligneEntete = 4, premiereLigne = 5;

        // Contenu des cellules de la grille ; deux cours qui se chevauchent : le second s'ajoute au texte du premier.
        var cellules = new Dictionary<(int Ligne, int Col), (string Texte, int Style)>();
        var fusions = new List<string> { $"A1:{derniere}1", $"A2:{derniere}2" };
        var occupe = new Dictionary<(int, int), (int, int)>();
        foreach (var b in doc.Blocs.OrderBy(b => b.Voie))
        {
            var (l, col) = (premiereLigne + b.LigneDebut, b.Colonne + 1);
            var texte = string.Join("\n", new[] { b.Matiere, b.Intervenant, b.Horaire, b.Salle }.Where(t => !string.IsNullOrWhiteSpace(t)));
            var proprietaire = Enumerable.Range(l, b.NombreLignes).Select(x => occupe.TryGetValue((x, col), out var o) ? o : ((int, int)?)null)
                .FirstOrDefault(o => o is not null);
            if (proprietaire is { } p)
            {
                cellules[p] = (cellules[p].Texte + "\n—\n" + texte, cellules[p].Style);
                continue;
            }

            cellules[(l, col)] = (texte, StyleBloc(b.Couleurs));
            for (var x = l; x < l + b.NombreLignes; x++) occupe[(x, col)] = (l, col);
            if (b.NombreLignes > 1) fusions.Add($"{Colonne(col)}{l}:{Colonne(col)}{l + b.NombreLignes - 1}");
        }

        var parHeure = 60 / doc.PasMinutes;
        var lignes = new List<XElement>
        {
            Ligne(1, 34, Cellule("A1", doc.Titre, StyleTitre)),
            Ligne(2, 20, Cellule("A2", string.Join("  ·  ", new[] { doc.Ecole.Nom, doc.AnneeScolaire, doc.Periode }.Where(t => t is not null)), StyleSousTitre)),
            Ligne(3, 6),
            Ligne(ligneEntete, 24, [Cellule($"A{ligneEntete}", "Heure", StyleEntete), .. doc.Jours.Select((j, i) => Cellule($"{Colonne(i + 1)}{ligneEntete}", j, StyleEntete))]),
        };
        for (var i = 0; i < doc.Plages.Count; i++)
        {
            var n = premiereLigne + i;
            if (doc.Plages[i].Pause)
            {
                // Bande « Pause » : une ligne fine fusionnée sur tous les jours.
                lignes.Add(Ligne(n, 16, Cellule($"A{n}", "Pause", StyleHeure), Cellule($"B{n}", doc.Plages[i].LibellePause, StyleHeure)));
                fusions.Add($"B{n}:{derniere}{n}");
                continue;
            }

            var contenu = new List<XElement> { Cellule($"A{n}", doc.Plages[i].DebutHeure ? doc.Plages[i].Libelle : null, StyleHeure) };
            if (doc.Plages[i].DebutHeure && parHeure > 1 && i + parHeure <= doc.Plages.Count) fusions.Add($"A{n}:A{n + parHeure - 1}");
            for (var col = 1; col < nbCol; col++)
            {
                var ref_ = $"{Colonne(col)}{n}";
                if (cellules.TryGetValue((n, col), out var c)) contenu.Add(Cellule(ref_, c.Texte, c.Style));
                else contenu.Add(Cellule(ref_, null, occupe.TryGetValue((n, col), out var o) ? cellules[o].Style : StyleVide));
            }

            lignes.Add(Ligne(n, 66.0 / parHeure, [.. contenu])); // 4 lignes (matière, enseignant, horaire, salle) par heure
        }

        var dernierLigne = premiereLigne + doc.Plages.Count - 1;
        var feuille = new XElement(S + "worksheet", new XAttribute(XNamespace.Xmlns + "r", R),
            new XElement(S + "sheetPr", new XElement(S + "pageSetUpPr", new XAttribute("fitToPage", 1))),
            new XElement(S + "dimension", new XAttribute("ref", $"A1:{derniere}{dernierLigne}")),
            new XElement(S + "sheetViews", new XElement(S + "sheetView", new XAttribute("workbookViewId", 0), new XAttribute("showGridLines", 0))),
            new XElement(S + "sheetFormatPr", new XAttribute("defaultRowHeight", 15)),
            new XElement(S + "cols",
                new XElement(S + "col", new XAttribute("min", 1), new XAttribute("max", 1), new XAttribute("width", 9), new XAttribute("customWidth", 1)),
                new XElement(S + "col", new XAttribute("min", 2), new XAttribute("max", nbCol), new XAttribute("width", 24), new XAttribute("customWidth", 1))),
            new XElement(S + "sheetData", lignes),
            new XElement(S + "mergeCells", new XAttribute("count", fusions.Count), fusions.Select(f => new XElement(S + "mergeCell", new XAttribute("ref", f)))),
            MiseEnPage(doc, true));

        // Récapitulatif : heures par matière et intervenant.
        var recap = new List<XElement>
        {
            Ligne(1, 28, Cellule("A1", $"Récapitulatif — {doc.Sujet}", StyleTitre)),
            Ligne(2, 22, Cellule("A2", "Matière", StyleRecapEntete), Cellule("B2", doc.ModeClasse ? "Enseignant(s)" : "Classe(s)", StyleRecapEntete), Cellule("C2", "Heures / semaine", StyleRecapEntete)),
        };
        var r = 3;
        foreach (var l in doc.Legende)
        {
            recap.Add(Ligne(r, 20, Cellule($"A{r}", l.Matiere, StyleBloc(l.Couleurs)), Cellule($"B{r}", l.Intervenants, StyleRecap), Nombre($"C{r}", l.HeuresParSemaine, StyleRecap)));
            r++;
        }

        recap.Add(Ligne(r, 22, Cellule($"A{r}", "Total", StyleTotal), Cellule($"B{r}", null, StyleTotal),
            r > 3 ? new XElement(S + "c", new XAttribute("r", $"C{r}"), new XAttribute("s", StyleTotal), new XElement(S + "f", $"SUM(C3:C{r - 1})"),
                new XElement(S + "v", doc.TotalHeures.ToString(CultureInfo.InvariantCulture))) : Nombre($"C{r}", 0, StyleTotal)));
        var feuilleRecap = new XElement(S + "worksheet", new XAttribute(XNamespace.Xmlns + "r", R),
            new XElement(S + "sheetPr", new XElement(S + "pageSetUpPr", new XAttribute("fitToPage", 1))),
            new XElement(S + "sheetViews", new XElement(S + "sheetView", new XAttribute("workbookViewId", 0), new XAttribute("showGridLines", 0))),
            new XElement(S + "sheetFormatPr", new XAttribute("defaultRowHeight", 15)),
            new XElement(S + "cols",
                new XElement(S + "col", new XAttribute("min", 1), new XAttribute("max", 1), new XAttribute("width", 28), new XAttribute("customWidth", 1)),
                new XElement(S + "col", new XAttribute("min", 2), new XAttribute("max", 2), new XAttribute("width", 44), new XAttribute("customWidth", 1)),
                new XElement(S + "col", new XAttribute("min", 3), new XAttribute("max", 3), new XAttribute("width", 18), new XAttribute("customWidth", 1))),
            new XElement(S + "sheetData", recap),
            new XElement(S + "mergeCells", new XAttribute("count", 1), new XElement(S + "mergeCell", new XAttribute("ref", "A1:C1"))),
            MiseEnPage(doc, false));

        var classeur = new XElement(S + "workbook", new XAttribute(XNamespace.Xmlns + "r", R),
            new XElement(S + "sheets",
                new XElement(S + "sheet", new XAttribute("name", "Emploi du temps"), new XAttribute("sheetId", 1), new XAttribute(R + "id", "rId1")),
                new XElement(S + "sheet", new XAttribute("name", "Récapitulatif"), new XAttribute("sheetId", 2), new XAttribute(R + "id", "rId2"))),
            new XElement(S + "definedNames", new XElement(S + "definedName", new XAttribute("name", "_xlnm.Print_Titles"),
                new XAttribute("localSheetId", 0), $"'Emploi du temps'!${ligneEntete}:${ligneEntete}")));

        using var zip = new ZipArchive(sortie, ZipArchiveMode.Create, leaveOpen: true);
        Ajouter(zip, "[Content_Types].xml", new XElement(Ct + "Types",
            new XElement(Ct + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
            new XElement(Ct + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
            Surcharge("/xl/workbook.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"),
            Surcharge("/xl/worksheets/sheet1.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"),
            Surcharge("/xl/worksheets/sheet2.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"),
            Surcharge("/xl/styles.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml")));
        Ajouter(zip, "_rels/.rels", Relations(("rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument", "xl/workbook.xml")));
        Ajouter(zip, "xl/workbook.xml", classeur);
        Ajouter(zip, "xl/_rels/workbook.xml.rels", Relations(
            ("rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet", "worksheets/sheet1.xml"),
            ("rId2", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet", "worksheets/sheet2.xml"),
            ("rId3", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles", "styles.xml")));
        Ajouter(zip, "xl/worksheets/sheet1.xml", feuille);
        Ajouter(zip, "xl/worksheets/sheet2.xml", feuilleRecap);
        Ajouter(zip, "xl/styles.xml", Styles(couleurs));
    }

    private static XElement[] MiseEnPage(DocumentEmploiDuTemps doc, bool paysage) =>
    [
        new XElement(S + "pageMargins", new XAttribute("left", 0.4), new XAttribute("right", 0.4), new XAttribute("top", 0.6),
            new XAttribute("bottom", 0.6), new XAttribute("header", 0.25), new XAttribute("footer", 0.25)),
        new XElement(S + "pageSetup", new XAttribute("paperSize", 9), new XAttribute("orientation", paysage ? "landscape" : "portrait"),
            new XAttribute("fitToWidth", 1), new XAttribute("fitToHeight", 1)),
        new XElement(S + "headerFooter",
            new XElement(S + "oddHeader", $"&L&\"{Police},Regular\"&9{Echapper(doc.Ecole.Nom)}&R&9{Echapper(doc.AnneeScolaire ?? "")}"),
            new XElement(S + "oddFooter", $"&L&8{Echapper(doc.EditeLeAffiche)}&C&8GénieSchool&R&8Page &P / &N")),
    ];

    private static string Echapper(string texte) => texte.Replace("&", "&&");

    private static XElement Styles(IReadOnlyList<Services.CouleurMatiere> couleurs)
    {
        XElement Font(double taille, string couleur, bool gras = false) => new(S + "font",
            gras ? new XElement(S + "b") : null, new XElement(S + "sz", new XAttribute("val", taille)),
            new XElement(S + "color", new XAttribute("rgb", "FF" + couleur.TrimStart('#'))),
            new XElement(S + "name", new XAttribute("val", Police)), new XElement(S + "family", new XAttribute("val", 2)));
        XElement Fill(string? couleur) => new(S + "fill", couleur is null
            ? new XElement(S + "patternFill", new XAttribute("patternType", "none"))
            : new XElement(S + "patternFill", new XAttribute("patternType", "solid"), new XElement(S + "fgColor", new XAttribute("rgb", "FF" + couleur.TrimStart('#')))));
        XElement Cote(string nom, string? style, string couleur) => style is null ? new XElement(S + nom)
            : new XElement(S + nom, new XAttribute("style", style), new XElement(S + "color", new XAttribute("rgb", "FF" + couleur.TrimStart('#'))));
        XElement Border(string? gauche, string couleurGauche) => new(S + "border",
            Cote("left", gauche, couleurGauche), Cote("right", "thin", "#E5E2D9"), Cote("top", "thin", "#E5E2D9"), Cote("bottom", "thin", "#E5E2D9"), new XElement(S + "diagonal"));
        XElement Xf(int font, int fill, int border, bool centre = true, bool wrap = true) => new(S + "xf",
            new XAttribute("numFmtId", 0), new XAttribute("fontId", font), new XAttribute("fillId", fill), new XAttribute("borderId", border),
            new XAttribute("applyFont", 1), new XAttribute("applyFill", 1), new XAttribute("applyBorder", 1), new XAttribute("applyAlignment", 1),
            new XElement(S + "alignment", new XAttribute("horizontal", centre ? "center" : "left"), new XAttribute("vertical", "center"), new XAttribute("wrapText", wrap ? 1 : 0)));

        // Polices : 0 défaut, 1 titre, 2 sous-titre, 3 en-tête, 4 heure, 5 texte, 6 total (blanc), puis une par matière.
        var fonts = new List<XElement> { Font(10, "#12211B"), Font(18, "#FBFAF7", true), Font(10, "#5A6B62"), Font(10, "#1E4636", true), Font(9, "#5A6B62", true), Font(10, "#12211B"), Font(10, "#FBFAF7", true) };
        fonts.AddRange(couleurs.Select(c => Font(10, c.Encre, true)));
        var fills = new List<XElement> { Fill(null), new(S + "fill", new XElement(S + "patternFill", new XAttribute("patternType", "gray125"))), Fill("#1E4636"), Fill("#EAF2ED"), Fill("#FBFAF7"), Fill("#FFFFFF") };
        fills.AddRange(couleurs.Select(c => Fill(c.Teinte)));
        var borders = new List<XElement> { new(S + "border", new XElement(S + "left"), new XElement(S + "right"), new XElement(S + "top"), new XElement(S + "bottom"), new XElement(S + "diagonal")), Border("thin", "#E5E2D9") };
        borders.AddRange(couleurs.Select(c => Border("thick", c.Accent)));

        var xfs = new List<XElement>
        {
            new(S + "xf", new XAttribute("numFmtId", 0), new XAttribute("fontId", 0), new XAttribute("fillId", 0), new XAttribute("borderId", 0)),
            Xf(1, 2, 0, centre: false, wrap: false), Xf(2, 0, 0, centre: false, wrap: false), Xf(3, 3, 1), Xf(4, 4, 1), Xf(5, 5, 1),
            Xf(3, 3, 1, centre: false), Xf(5, 5, 1, centre: false), Xf(6, 2, 1, centre: false),
        };
        xfs.AddRange(couleurs.Select((_, i) => Xf(7 + i, 6 + i, 2 + i)));

        return new XElement(S + "styleSheet",
            new XElement(S + "fonts", new XAttribute("count", fonts.Count), fonts),
            new XElement(S + "fills", new XAttribute("count", fills.Count), fills),
            new XElement(S + "borders", new XAttribute("count", borders.Count), borders),
            new XElement(S + "cellStyleXfs", new XAttribute("count", 1), new XElement(S + "xf", new XAttribute("numFmtId", 0), new XAttribute("fontId", 0), new XAttribute("fillId", 0), new XAttribute("borderId", 0))),
            new XElement(S + "cellXfs", new XAttribute("count", xfs.Count), xfs));
    }

    private static XElement Ligne(int n, double hauteur, params XElement[] cellules) => new(S + "row",
        new XAttribute("r", n), new XAttribute("ht", hauteur.ToString("0.##", CultureInfo.InvariantCulture)), new XAttribute("customHeight", 1), cellules);

    private static XElement Cellule(string reference, string? texte, int style) => texte is null
        ? new XElement(S + "c", new XAttribute("r", reference), new XAttribute("s", style))
        : new XElement(S + "c", new XAttribute("r", reference), new XAttribute("s", style), new XAttribute("t", "inlineStr"),
            new XElement(S + "is", new XElement(S + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), texte)));

    private static XElement Nombre(string reference, double valeur, int style) => new(S + "c",
        new XAttribute("r", reference), new XAttribute("s", style), new XElement(S + "v", valeur.ToString(CultureInfo.InvariantCulture)));

    internal static string Colonne(int index) => index < 26 ? ((char)('A' + index)).ToString() : Colonne(index / 26 - 1) + (char)('A' + index % 26);

    private static XElement Surcharge(string partie, string type) =>
        new(Ct + "Override", new XAttribute("PartName", partie), new XAttribute("ContentType", type));

    private static XElement Relations(params (string Id, string Type, string Cible)[] relations) => new(Rel + "Relationships",
        relations.Select(r => new XElement(Rel + "Relationship", new XAttribute("Id", r.Id), new XAttribute("Type", r.Type), new XAttribute("Target", r.Cible))));

    private static void Ajouter(ZipArchive zip, string nom, XElement racine)
    {
        using var flux = zip.CreateEntry(nom, CompressionLevel.Optimal).Open();
        new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), racine).Save(flux);
    }
}
