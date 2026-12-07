using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.IO.Compression;
using System.Xml.Linq;

namespace GenieSoft.Client.ViewModels.ImportClasse;

/// <summary>Modèle .xlsx à remplir (Travail 19a) : en-tête vert figé, une ligne d'exemple en gris, colonnes larges. Sans dépendance.</summary>
public static class ModeleImportClasse
{
    public static readonly string[] Entetes =
        ["Matricule", "Nom", "Prénom(s)", "Sexe", "Date de naissance", "Lieu de naissance", "Nom du parent", "Téléphone du parent", "Établissement précédent"];
    private static readonly string[] Exemple =
        ["(laisser vide si numérotation automatique)", "SOULEY", "Fatima", "F", "15/03/2012", "Niamey", "SOULEY Moussa", "+227 90 00 00 00", "École primaire de Zinder"];

    private static readonly XNamespace S = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace Ct = "http://schemas.openxmlformats.org/package/2006/content-types";

    public static byte[] Construire()
    {
        static string Col(int i) => ((char)('A' + i)).ToString();
        XElement Ligne(int n, string[] valeurs, int style) => new(S + "row", new XAttribute("r", n),
            valeurs.Select((v, i) => new XElement(S + "c", new XAttribute("r", $"{Col(i)}{n}"), new XAttribute("s", style), new XAttribute("t", "inlineStr"),
                new XElement(S + "is", new XElement(S + "t", v)))));
        var feuille = new XElement(S + "worksheet",
            new XElement(S + "sheetViews", new XElement(S + "sheetView", new XAttribute("workbookViewId", 0),
                new XElement(S + "pane", new XAttribute("ySplit", 1), new XAttribute("topLeftCell", "A2"), new XAttribute("activePane", "bottomLeft"), new XAttribute("state", "frozen")))),
            new XElement(S + "cols", Entetes.Select((_, i) => new XElement(S + "col", new XAttribute("min", i + 1), new XAttribute("max", i + 1),
                new XAttribute("width", i == 0 ? 22 : 20), new XAttribute("customWidth", 1)))),
            new XElement(S + "sheetData", Ligne(1, Entetes, 1), Ligne(2, Exemple, 2)));

        var styles = new XElement(S + "styleSheet",
            new XElement(S + "fonts", new XAttribute("count", 3),
                new XElement(S + "font", new XElement(S + "sz", new XAttribute("val", 11))),
                new XElement(S + "font", new XElement(S + "b"), new XElement(S + "sz", new XAttribute("val", 11)), new XElement(S + "color", new XAttribute("rgb", "FFFFFFFF"))),
                new XElement(S + "font", new XElement(S + "i"), new XElement(S + "sz", new XAttribute("val", 11)), new XElement(S + "color", new XAttribute("rgb", "FF7A8580")))),
            new XElement(S + "fills", new XAttribute("count", 3),
                new XElement(S + "fill", new XElement(S + "patternFill", new XAttribute("patternType", "none"))),
                new XElement(S + "fill", new XElement(S + "patternFill", new XAttribute("patternType", "gray125"))),
                new XElement(S + "fill", new XElement(S + "patternFill", new XAttribute("patternType", "solid"), new XElement(S + "fgColor", new XAttribute("rgb", "FF1E4636"))))),
            new XElement(S + "borders", new XAttribute("count", 1), new XElement(S + "border")),
            new XElement(S + "cellStyleXfs", new XAttribute("count", 1), new XElement(S + "xf")),
            new XElement(S + "cellXfs", new XAttribute("count", 3),
                new XElement(S + "xf", new XAttribute("fontId", 0), new XAttribute("fillId", 0)),
                new XElement(S + "xf", new XAttribute("fontId", 1), new XAttribute("fillId", 2), new XAttribute("applyFont", 1), new XAttribute("applyFill", 1)),
                new XElement(S + "xf", new XAttribute("fontId", 2), new XAttribute("fillId", 0), new XAttribute("applyFont", 1))));

        using var flux = new MemoryStream();
        using (var zip = new ZipArchive(flux, ZipArchiveMode.Create, leaveOpen: true))
        {
            Ajouter(zip, "[Content_Types].xml", new XElement(Ct + "Types",
                new XElement(Ct + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                new XElement(Ct + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
                Surcharge("/xl/workbook.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"),
                Surcharge("/xl/worksheets/sheet1.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"),
                Surcharge("/xl/styles.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml")));
            Ajouter(zip, "_rels/.rels", Relations(("rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument", "xl/workbook.xml")));
            Ajouter(zip, "xl/workbook.xml", new XElement(S + "workbook", new XAttribute(XNamespace.Xmlns + "r", R),
                new XElement(S + "sheets", new XElement(S + "sheet", new XAttribute("name", "Élèves"), new XAttribute("sheetId", 1), new XAttribute(R + "id", "rId1")))));
            Ajouter(zip, "xl/_rels/workbook.xml.rels", Relations(
                ("rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet", "worksheets/sheet1.xml"),
                ("rId2", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles", "styles.xml")));
            Ajouter(zip, "xl/worksheets/sheet1.xml", feuille);
            Ajouter(zip, "xl/styles.xml", styles);
        }
        return flux.ToArray();
    }

    private static XElement Surcharge(string partie, string type) => new(Ct + "Override", new XAttribute("PartName", partie), new XAttribute("ContentType", type));

    private static XElement Relations(params (string Id, string Type, string Cible)[] relations) => new(Rel + "Relationships",
        relations.Select(r => new XElement(Rel + "Relationship", new XAttribute("Id", r.Id), new XAttribute("Type", r.Type), new XAttribute("Target", r.Cible))));

    private static void Ajouter(ZipArchive zip, string nom, XElement racine)
    {
        using var flux = zip.CreateEntry(nom, CompressionLevel.Optimal).Open();
        new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), racine).Save(flux);
    }
}
