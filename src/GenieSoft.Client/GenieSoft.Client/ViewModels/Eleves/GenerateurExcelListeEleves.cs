using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace GenieSoft.Client.ViewModels.Eleves;

/// <summary>
/// Classeur Excel de la liste des élèves (RAPPORT.md §160), écrit à la main comme GenerateurExcelStatistiques (aucune dépendance) :
/// bandeau vert, titres de colonnes figés avec filtres automatiques, une ligne sur deux teintée, statut en couleur, vraies dates
/// (triables), âge en nombre, et une ligne de total en formules (effectif, filles, garçons).
/// </summary>
public static class GenerateurExcelListeEleves
{
    private static readonly XNamespace S = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace Ct = "http://schemas.openxmlformats.org/package/2006/content-types";

    // Styles (index dans cellXfs). Les styles « B » sont ceux des lignes teintées.
    private const int Titre = 1, SousTitre = 2, Entete = 3, Texte = 4, TexteB = 5, Nombre = 6, NombreB = 7, Date = 8, DateB = 9,
        Actif = 10, ActifB = 11, Inactif = 12, InactifB = 13, TotalTexte = 14, TotalNombre = 15, Note = 16, Gras = 17, GrasB = 18;

    public static readonly string[] Colonnes =
        ["N°", "Matricule", "Nom", "Prénom", "Classe", "Sexe", "Date de naissance", "Âge", "Lieu de naissance", "Statut"];

    public static void Ecrire(ExportListeEleves export, Stream sortie)
    {
        const int premiere = 5;
        var lignes = new List<XElement>
        {
            Ligne(1, 34, [Cel("A1", export.Titre, Titre), .. Lettres.Skip(1).Select(c => Cel($"{c}1", null, Titre))]),
            Ligne(2, 20, Cel("A2", $"{export.Ecole}  ·  Année scolaire {export.Annee}  ·  {export.Filtres}", SousTitre)),
            Ligne(3, 6),
            Ligne(4, 24, Colonnes.Select((t, i) => Cel($"{Lettres[i]}4", t, Entete)).ToArray()),
        };

        var n = premiere;
        foreach (var (e, i) in export.Eleves.Select((e, i) => (e, i)))
        {
            var b = i % 2 == 1;
            lignes.Add(Ligne(n, 20,
                Nb($"A{n}", i + 1, b ? NombreB : Nombre),
                Cel($"B{n}", e.Matricule, b ? TexteB : Texte),
                Cel($"C{n}", e.Nom, b ? GrasB : Gras),
                Cel($"D{n}", e.Prenom, b ? TexteB : Texte),
                Cel($"E{n}", e.Classe, b ? TexteB : Texte),
                Cel($"F{n}", e.Sexe, b ? TexteB : Texte),
                e.DateNaissance is { } d ? Nb($"G{n}", d.ToOADate(), b ? DateB : Date) : Cel($"G{n}", "—", b ? TexteB : Texte),
                e.Age is { } a ? Nb($"H{n}", a, b ? NombreB : Nombre) : Cel($"H{n}", "—", b ? TexteB : Texte),
                Cel($"I{n}", e.LieuNaissance, b ? TexteB : Texte),
                Cel($"J{n}", e.Statut, e.Statut == "Actif" ? (b ? ActifB : Actif) : (b ? InactifB : Inactif))));
            n++;
        }

        var fin = n - 1;
        var plage = export.Eleves.Count == 0 ? null : $"{premiere}:{fin}";
        n++;
        lignes.Add(Ligne(n, 22,
            Cel($"A{n}", "Effectif", TotalTexte), Cel($"B{n}", null, TotalTexte),
            plage is null ? Nb($"C{n}", 0, TotalNombre) : Formule($"C{n}", $"SUBTOTAL(103,C{premiere}:C{fin})", TotalNombre, export.Eleves.Count),
            Cel($"D{n}", "Filles", TotalTexte),
            plage is null ? Nb($"E{n}", 0, TotalNombre) : Formule($"E{n}", $"COUNTIF(F{premiere}:F{fin},\"F*\")", TotalNombre, export.Filles),
            Cel($"F{n}", "Garçons", TotalTexte),
            plage is null ? Nb($"G{n}", 0, TotalNombre) : Formule($"G{n}", $"COUNTIF(F{premiere}:F{fin},\"M*\")", TotalNombre, export.Garcons),
            Cel($"H{n}", null, TotalTexte), Cel($"I{n}", null, TotalTexte), Cel($"J{n}", null, TotalTexte)));
        n++;
        lignes.Add(Ligne(n, 18, Cel($"A{n}", $"Édité le {export.EditeLeTexte} par {export.EditePar} · GénieSchool", Note)));

        var feuille = Feuille(lignes, [6, 14, 20, 20, 14, 10, 17, 7, 20, 11], ["A1:J1", "A2:J2", $"A{n}:J{n}"],
            plage is null ? null : $"A4:J{fin}", export);
        Assembler(sortie, feuille, export);
    }

    private static readonly string[] Lettres = ["A", "B", "C", "D", "E", "F", "G", "H", "I", "J"];

    private static XElement Feuille(List<XElement> lignes, double[] largeurs, string[] fusions, string? filtre, ExportListeEleves e) =>
        new(S + "worksheet", new XAttribute(XNamespace.Xmlns + "r", R),
            new XElement(S + "sheetPr", new XElement(S + "tabColor", new XAttribute("rgb", "FF2D6A4F")), new XElement(S + "pageSetUpPr", new XAttribute("fitToPage", 1))),
            new XElement(S + "sheetViews", new XElement(S + "sheetView", new XAttribute("workbookViewId", 0), new XAttribute("showGridLines", 0),
                new XElement(S + "pane", new XAttribute("ySplit", 4), new XAttribute("topLeftCell", "A5"),
                    new XAttribute("activePane", "bottomLeft"), new XAttribute("state", "frozen")))),
            new XElement(S + "sheetFormatPr", new XAttribute("defaultRowHeight", 15)),
            new XElement(S + "cols", largeurs.Select((l, i) => new XElement(S + "col", new XAttribute("min", i + 1), new XAttribute("max", i + 1),
                new XAttribute("width", l.ToString(CultureInfo.InvariantCulture)), new XAttribute("customWidth", 1)))),
            new XElement(S + "sheetData", lignes),
            filtre is null ? null : new XElement(S + "autoFilter", new XAttribute("ref", filtre)),
            new XElement(S + "mergeCells", new XAttribute("count", fusions.Length), fusions.Select(f => new XElement(S + "mergeCell", new XAttribute("ref", f)))),
            new XElement(S + "pageMargins", new XAttribute("left", 0.4), new XAttribute("right", 0.4), new XAttribute("top", 0.6),
                new XAttribute("bottom", 0.6), new XAttribute("header", 0.3), new XAttribute("footer", 0.3)),
            new XElement(S + "pageSetup", new XAttribute("paperSize", 9), new XAttribute("orientation", "landscape"),
                new XAttribute("fitToWidth", 1), new XAttribute("fitToHeight", 0)),
            new XElement(S + "headerFooter",
                new XElement(S + "oddHeader", $"&L&9{Echapper(e.Ecole)}&R&9{Echapper(e.Titre)}"),
                new XElement(S + "oddFooter", "&L&8Liste des élèves · GénieSchool&R&8Page &P / &N")));

    private static void Assembler(Stream sortie, XElement feuille, ExportListeEleves e)
    {
        using var zip = new ZipArchive(sortie, ZipArchiveMode.Create, leaveOpen: true);
        Ajouter(zip, "[Content_Types].xml", new XElement(Ct + "Types",
            new XElement(Ct + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
            new XElement(Ct + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
            Surcharge("/xl/workbook.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"),
            Surcharge("/xl/worksheets/sheet1.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"),
            Surcharge("/xl/styles.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"),
            Surcharge("/docProps/core.xml", "application/vnd.openxmlformats-package.core-properties+xml")));
        Ajouter(zip, "_rels/.rels", Relations(
            ("rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument", "xl/workbook.xml"),
            ("rId2", "http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties", "docProps/core.xml")));
        XNamespace cp = "http://schemas.openxmlformats.org/package/2006/metadata/core-properties", dc = "http://purl.org/dc/elements/1.1/";
        Ajouter(zip, "docProps/core.xml", new XElement(cp + "coreProperties", new XAttribute(XNamespace.Xmlns + "cp", cp), new XAttribute(XNamespace.Xmlns + "dc", dc),
            new XElement(dc + "title", $"{e.Titre} — {e.Ecole}"), new XElement(dc + "creator", e.EditePar)));
        // Le filtre automatique d'Excel exige ce nom défini sur la feuille.
        var classeur = new XElement(S + "workbook", new XAttribute(XNamespace.Xmlns + "r", R),
            new XElement(S + "sheets", new XElement(S + "sheet", new XAttribute("name", "Élèves"), new XAttribute("sheetId", 1), new XAttribute(R + "id", "rId1"))));
        if (feuille.Element(S + "autoFilter")?.Attribute("ref")?.Value is { } filtre)
        {
            var (debut, fin) = (filtre.Split(':')[0], filtre.Split(':')[1]);
            classeur.Add(new XElement(S + "definedNames", new XElement(S + "definedName", new XAttribute("name", "_xlnm._FilterDatabase"),
                new XAttribute("localSheetId", 0), new XAttribute("hidden", 1),
                $"'Élèves'!${debut[0]}${debut[1..]}:${fin[0]}${fin[1..]}")));
        }

        Ajouter(zip, "xl/workbook.xml", classeur);
        Ajouter(zip, "xl/_rels/workbook.xml.rels", Relations(
            ("rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet", "worksheets/sheet1.xml"),
            ("rId2", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles", "styles.xml")));
        Ajouter(zip, "xl/worksheets/sheet1.xml", feuille);
        Ajouter(zip, "xl/styles.xml", Styles());
    }

    private static XElement Styles()
    {
        XElement Font(double taille, string couleur, bool gras = false, bool italique = false) => new(S + "font",
            gras ? new XElement(S + "b") : null, italique ? new XElement(S + "i") : null, new XElement(S + "sz", new XAttribute("val", taille)),
            new XElement(S + "color", new XAttribute("rgb", "FF" + couleur)),
            new XElement(S + "name", new XAttribute("val", "Public Sans")), new XElement(S + "family", new XAttribute("val", 2)));
        XElement Fill(string? couleur) => new(S + "fill", couleur is null
            ? new XElement(S + "patternFill", new XAttribute("patternType", "none"))
            : new XElement(S + "patternFill", new XAttribute("patternType", "solid"), new XElement(S + "fgColor", new XAttribute("rgb", "FF" + couleur))));
        XElement Cote(string nom) => new(S + nom, new XAttribute("style", "thin"), new XElement(S + "color", new XAttribute("rgb", "FFE5E2D9")));
        XElement Xf(int format, int font, int fill, int border, string horizontal) => new(S + "xf",
            new XAttribute("numFmtId", format), new XAttribute("fontId", font), new XAttribute("fillId", fill), new XAttribute("borderId", border),
            new XAttribute("applyNumberFormat", 1), new XAttribute("applyFont", 1), new XAttribute("applyFill", 1), new XAttribute("applyBorder", 1),
            new XAttribute("applyAlignment", 1),
            new XElement(S + "alignment", new XAttribute("horizontal", horizontal), new XAttribute("vertical", "center")));

        const int fDate = 14; // date courte de la langue d'Excel (jj/mm/aaaa en français)
        // Polices : 0 défaut, 1 titre, 2 sous-titre, 3 en-tête, 4 texte, 5 gras, 6 actif (vert), 7 inactif (gris), 8 total (miel), 9 note.
        var fonts = new[]
        {
            Font(10, "12211B"), Font(16, "FBFAF7", true), Font(10, "5A6B62"), Font(10, "FBFAF7", true), Font(10, "12211B"),
            Font(10, "12211B", true), Font(10, "2D6A4F", true), Font(10, "7A8580", true), Font(10, "5C4415", true), Font(9, "5A6B62", italique: true),
        };
        // Remplissages : 0 aucun, 1 gray125, 2 sauge foncé, 3 teinte de ligne, 4 miel teinte.
        var fills = new[]
        {
            Fill(null), new XElement(S + "fill", new XElement(S + "patternFill", new XAttribute("patternType", "gray125"))),
            Fill("1E4636"), Fill("F3F7F4"), Fill("FBF3E0"),
        };
        var borders = new[]
        {
            new XElement(S + "border", new XElement(S + "left"), new XElement(S + "right"), new XElement(S + "top"), new XElement(S + "bottom"), new XElement(S + "diagonal")),
            new XElement(S + "border", Cote("left"), Cote("right"), Cote("top"), Cote("bottom"), new XElement(S + "diagonal")),
        };
        var xfs = new[]
        {
            new XElement(S + "xf", new XAttribute("numFmtId", 0), new XAttribute("fontId", 0), new XAttribute("fillId", 0), new XAttribute("borderId", 0)),
            Xf(0, 1, 2, 0, "left"),      // Titre
            Xf(0, 2, 0, 0, "left"),      // SousTitre
            Xf(0, 3, 2, 1, "center"),    // Entete
            Xf(0, 4, 0, 1, "left"),      // Texte
            Xf(0, 4, 3, 1, "left"),      // TexteB
            Xf(1, 4, 0, 1, "center"),    // Nombre
            Xf(1, 4, 3, 1, "center"),    // NombreB
            Xf(fDate, 4, 0, 1, "center"),// Date
            Xf(fDate, 4, 3, 1, "center"),// DateB
            Xf(0, 6, 0, 1, "center"),    // Actif
            Xf(0, 6, 3, 1, "center"),    // ActifB
            Xf(0, 7, 0, 1, "center"),    // Inactif
            Xf(0, 7, 3, 1, "center"),    // InactifB
            Xf(0, 8, 4, 1, "left"),      // TotalTexte
            Xf(1, 8, 4, 1, "center"),    // TotalNombre
            Xf(0, 9, 0, 0, "left"),      // Note
            Xf(0, 5, 0, 1, "left"),      // Gras
            Xf(0, 5, 3, 1, "left"),      // GrasB
        };

        return new XElement(S + "styleSheet",
            new XElement(S + "fonts", new XAttribute("count", fonts.Length), fonts),
            new XElement(S + "fills", new XAttribute("count", fills.Length), fills),
            new XElement(S + "borders", new XAttribute("count", borders.Length), borders),
            new XElement(S + "cellStyleXfs", new XAttribute("count", 1), new XElement(S + "xf", new XAttribute("numFmtId", 0), new XAttribute("fontId", 0), new XAttribute("fillId", 0), new XAttribute("borderId", 0))),
            new XElement(S + "cellXfs", new XAttribute("count", xfs.Length), xfs));
    }

    private static string Echapper(string texte) => texte.Replace("&", "&&");

    private static XElement Ligne(int n, double hauteur, params XElement[] cellules) => new(S + "row",
        new XAttribute("r", n), new XAttribute("ht", hauteur.ToString("0.##", CultureInfo.InvariantCulture)), new XAttribute("customHeight", 1), cellules);

    private static XElement Cel(string reference, string? texte, int style) => texte is null
        ? new XElement(S + "c", new XAttribute("r", reference), new XAttribute("s", style))
        : new XElement(S + "c", new XAttribute("r", reference), new XAttribute("s", style), new XAttribute("t", "inlineStr"),
            new XElement(S + "is", new XElement(S + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), texte)));

    private static XElement Nb(string reference, double valeur, int style) => new(S + "c",
        new XAttribute("r", reference), new XAttribute("s", style), new XElement(S + "v", valeur.ToString(CultureInfo.InvariantCulture)));

    private static XElement Formule(string reference, string formule, int style, double valeur) => new(S + "c",
        new XAttribute("r", reference), new XAttribute("s", style), new XElement(S + "f", formule), new XElement(S + "v", valeur.ToString(CultureInfo.InvariantCulture)));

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
