using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace GenieSoft.Client.ViewModels.Statistiques;

/// <summary>
/// Classeur Excel des statistiques (.xlsx écrit à la main, comme GenerateurExcelEmploiDuTemps : aucune dépendance). Quatre feuilles
/// (Synthèse, Examens, Âges, Classes) aux couleurs de GénieSchool. Les chiffres sont de vrais nombres et les taux, parts et totaux
/// des formules : le directeur peut trier, filtrer et faire ses propres graphiques sans rien ressaisir.
/// </summary>
public static class GenerateurExcelStatistiques
{
    private static readonly XNamespace S = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace Ct = "http://schemas.openxmlformats.org/package/2006/content-types";
    private const string Police = "Public Sans";

    // Styles de cellule (index dans cellXfs, voir Styles()).
    private const int Titre = 1, SousTitre = 2, Entete = 3, Texte = 4, Entier = 5, Taux = 6, Cycle = 7,
        TotalTexte = 8, TotalEntier = 9, TotalTaux = 10, CleLibelle = 11, CleEntier = 12, CleTaux = 13, Note = 14;

    private sealed record Feuille(string Nom, XElement Contenu);

    public static void Ecrire(RapportStatistiques r, Stream sortie)
    {
        var feuilles = new[]
        {
            new Feuille("Synthèse", Synthese(r)), new Feuille("Examens", Examens(r)), new Feuille("Âges", Ages(r)), new Feuille("Classes", Classes(r)),
        };

        var classeur = new XElement(S + "workbook", new XAttribute(XNamespace.Xmlns + "r", R),
            new XElement(S + "sheets", feuilles.Select((f, i) => new XElement(S + "sheet",
                new XAttribute("name", f.Nom), new XAttribute("sheetId", i + 1), new XAttribute(R + "id", $"rId{i + 1}")))));

        using var zip = new ZipArchive(sortie, ZipArchiveMode.Create, leaveOpen: true);
        Ajouter(zip, "[Content_Types].xml", new XElement(Ct + "Types",
            new XElement(Ct + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
            new XElement(Ct + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
            Surcharge("/xl/workbook.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"),
            feuilles.Select((_, i) => Surcharge($"/xl/worksheets/sheet{i + 1}.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml")),
            Surcharge("/xl/styles.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"),
            Surcharge("/docProps/core.xml", "application/vnd.openxmlformats-package.core-properties+xml")));
        Ajouter(zip, "_rels/.rels", Relations(
            ("rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument", "xl/workbook.xml"),
            ("rId2", "http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties", "docProps/core.xml")));
        Ajouter(zip, "docProps/core.xml", Proprietes(r));
        Ajouter(zip, "xl/workbook.xml", classeur);
        Ajouter(zip, "xl/_rels/workbook.xml.rels", Relations([
            .. feuilles.Select((_, i) => ($"rId{i + 1}", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet", $"worksheets/sheet{i + 1}.xml")),
            ($"rId{feuilles.Length + 1}", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles", "styles.xml")]));
        for (var i = 0; i < feuilles.Length; i++) Ajouter(zip, $"xl/worksheets/sheet{i + 1}.xml", feuilles[i].Contenu);
        Ajouter(zip, "xl/styles.xml", Styles());
    }

    // ---------------------------------------------------------------- feuilles

    private static XElement Synthese(RapportStatistiques r)
    {
        var lignes = new List<XElement>
        {
            Ligne(1, 32, Cel("A1", "Statistiques de l'établissement", Titre), Cel("B1", null, Titre)),
            Ligne(2, 20, Cel("A2", $"{r.Ecole}  ·  Année scolaire {r.Annee}", SousTitre)),
            Ligne(3, 8),
            Ligne(4, 22, Cel("A4", "Filtres appliqués", Entete), Cel("B4", null, Entete)),
            Ligne(5, 20, Cel("A5", "Cycle", CleLibelle), Cel("B5", r.Cycle, Texte)),
            Ligne(6, 20, Cel("A6", "Classe", CleLibelle), Cel("B6", r.Classe, Texte)),
            Ligne(7, 20, Cel("A7", "Sexe", CleLibelle), Cel("B7", r.Sexe, Texte)),
            Ligne(8, 8),
            Ligne(9, 22, Cel("A9", "Chiffres clés", Entete), Cel("B9", null, Entete)),
            Ligne(10, 22, Cel("A10", "Effectif total", CleLibelle), Nb("B10", r.Effectif, CleEntier)),
            Ligne(11, 22, Cel("A11", "Classes avec élèves", CleLibelle), Nb("B11", r.NombreClasses, CleEntier)),
            Ligne(12, 22, Cel("A12", "Filles", CleLibelle), r.Filles is { } f ? Nb("B12", f, CleEntier) : Cel("B12", "Non renseigné", Texte)),
            Ligne(13, 22, Cel("A13", "Garçons", CleLibelle), r.Garcons is { } g ? Nb("B13", g, CleEntier) : Cel("B13", "Non renseigné", Texte)),
            Ligne(14, 22, Cel("A14", "Part des filles", CleLibelle), r.Filles is { } ff && ff + r.Garcons!.Value > 0
                ? Formule("B14", "B12/(B12+B13)", CleTaux, (double)ff / (ff + r.Garcons.Value))
                : Cel("B14", "—", Texte)),
            Ligne(15, 22, Cel("A15", "Admis aux examens", CleLibelle), Nb("B15", r.Admis, CleEntier)),
            Ligne(16, 22, Cel("A16", "Candidats avec un résultat", CleLibelle), Nb("B16", r.AvecResultat, CleEntier)),
            Ligne(17, 22, Cel("A17", "Taux de réussite", CleLibelle), Formule("B17", "IF(B16=0,\"\",B15/B16)", CleTaux, r.TauxReussite)),
            Ligne(18, 8),
            Ligne(19, 18, Cel("A19", $"Édité le {r.EditeLe.ToString("dd/MM/yyyy 'à' HH:mm", CultureInfo.GetCultureInfo("fr-FR"))} par {r.EditePar} · GénieSchool", Note)),
        };
        return FeuilleXml(lignes, [34, 30], fusions: ["A1:B1", "A2:B2", "A19:B19"], gelerLigne: null, filtre: null, r: r);
    }

    private static XElement Examens(RapportStatistiques r)
    {
        var lignes = new List<XElement>
        {
            Ligne(1, 30, [Cel("A1", $"Résultats aux examens — {r.Annee}", Titre), .. "BCDEF".Select(c => Cel($"{c}1", null, Titre))]),
            Ligne(2, 18, Cel("A2", $"{r.Cycle} · {r.Classe} · {r.Sexe}", SousTitre)),
            Ligne(3, 22, Entetes(3, "Examen", "Candidats", "Admis", "Ajournés", "En attente", "Taux de réussite")),
        };
        var n = 4;
        foreach (var e in r.Examens)
        {
            lignes.Add(e.Disponible && e.Inscrits > 0
                ? Ligne(n, 20, Cel($"A{n}", e.Nom, Texte), Formule($"B{n}", $"C{n}+D{n}+E{n}", Entier, e.Inscrits), Nb($"C{n}", e.Admis, Entier),
                    Nb($"D{n}", e.Ajournes, Entier), Nb($"E{n}", e.EnAttente, Entier),
                    Formule($"F{n}", $"IF(C{n}+D{n}=0,\"\",C{n}/(C{n}+D{n}))", Taux, e.Taux))
                : Ligne(n, 20, Cel($"A{n}", e.Nom, Texte), Cel($"B{n}", "Aucun résultat enregistré", Note)));
            n++;
        }

        lignes.Add(Ligne(n, 22, Cel($"A{n}", "Total", TotalTexte), Formule($"B{n}", $"SUM(B4:B{n - 1})", TotalEntier, r.Examens.Sum(e => e.Inscrits)),
            Formule($"C{n}", $"SUM(C4:C{n - 1})", TotalEntier, r.Admis), Formule($"D{n}", $"SUM(D4:D{n - 1})", TotalEntier, r.Examens.Sum(e => e.Ajournes)),
            Formule($"E{n}", $"SUM(E4:E{n - 1})", TotalEntier, r.Examens.Sum(e => e.EnAttente)),
            Formule($"F{n}", $"IF(C{n}+D{n}=0,\"\",C{n}/(C{n}+D{n}))", TotalTaux, r.TauxReussite)));
        return FeuilleXml(lignes, [22, 13, 13, 13, 13, 18], ["A1:F1", "A2:F2"], gelerLigne: 3, filtre: null, r: r);
    }

    private static XElement Ages(RapportStatistiques r)
    {
        var lignes = new List<XElement>
        {
            Ligne(1, 30, Cel("A1", $"Effectif par âge — {r.Annee}", Titre), Cel("B1", null, Titre), Cel("C1", null, Titre)),
            Ligne(2, 18, Cel("A2", $"{r.Cycle} · {r.Classe} · {r.Sexe}", SousTitre)),
            Ligne(3, 22, Entetes(3, "Tranche d'âge", "Effectif", "Part")),
        };
        var n = 4;
        var fin = 3 + r.Ages.Count;
        foreach (var a in r.Ages)
        {
            lignes.Add(Ligne(n, 20, Cel($"A{n}", a.Tranche, Texte), Nb($"B{n}", a.Effectif, Entier),
                Formule($"C{n}", $"IF('Synthèse'!$B$10=0,\"\",B{n}/'Synthèse'!$B$10)", Taux, r.Effectif == 0 ? null : (double)a.Effectif / r.Effectif)));
            n++;
        }

        lignes.Add(Ligne(n, 22, Cel($"A{n}", "Total", TotalTexte), Formule($"B{n}", $"SUM(B4:B{fin})", TotalEntier, r.Ages.Sum(a => a.Effectif)),
            Formule($"C{n}", $"IF('Synthèse'!$B$10=0,\"\",B{n}/'Synthèse'!$B$10)", TotalTaux, r.Effectif == 0 ? null : (double)r.Ages.Sum(a => a.Effectif) / r.Effectif)));
        lignes.Add(Ligne(n + 1, 18, Cel($"A{n + 1}", "Part de l'effectif total. Les élèves sans date de naissance ne sont dans aucune tranche.", Note)));
        return FeuilleXml(lignes, [24, 14, 14], ["A1:C1", "A2:C2", $"A{n + 1}:C{n + 1}"], gelerLigne: 3, filtre: null, r: r);
    }

    private static XElement Classes(RapportStatistiques r)
    {
        var lignes = new List<XElement>
        {
            Ligne(1, 30, [Cel("A1", $"Effectif par classe — {r.Annee}", Titre), .. "BCDEF".Select(c => Cel($"{c}1", null, Titre))]),
            Ligne(2, 18, Cel("A2", $"{r.Cycle} · {r.Classe} · {r.Sexe}", SousTitre)),
            Ligne(3, 22, Entetes(3, "Cycle", "Classe", "Filles", "Garçons", "Effectif", "Part de l'effectif")),
        };
        var n = 4;
        var fin = 3 + r.Classes.Count;
        foreach (var c in r.Classes)
        {
            lignes.Add(Ligne(n, 20, Cel($"A{n}", c.Cycle, Cycle), Cel($"B{n}", c.Classe, Texte), Nb($"C{n}", c.Filles, Entier), Nb($"D{n}", c.Garcons, Entier),
                Nb($"E{n}", c.Effectif, Entier),
                Formule($"F{n}", $"IF(SUM($E$4:$E${fin})=0,\"\",E{n}/SUM($E$4:$E${fin}))", Taux, r.Effectif == 0 ? null : (double)c.Effectif / r.Effectif)));
            n++;
        }

        // SUBTOTAL(109) : le total suit les filtres posés sur la liste (un cycle, une classe…).
        lignes.Add(Ligne(n, 22, Cel($"A{n}", "Total", TotalTexte), Cel($"B{n}", null, TotalTexte),
            Formule($"C{n}", $"SUBTOTAL(109,C4:C{fin})", TotalEntier, r.Classes.Sum(x => x.Filles)),
            Formule($"D{n}", $"SUBTOTAL(109,D4:D{fin})", TotalEntier, r.Classes.Sum(x => x.Garcons)),
            Formule($"E{n}", $"SUBTOTAL(109,E4:E{fin})", TotalEntier, r.Classes.Sum(x => x.Effectif)),
            Formule($"F{n}", $"IF(SUM($E$4:$E${fin})=0,\"\",E{n}/SUM($E$4:$E${fin}))", TotalTaux, r.Classes.Count == 0 ? null : 1)));
        return FeuilleXml(lignes, [16, 26, 12, 12, 12, 18], ["A1:F1", "A2:F2"], gelerLigne: 3,
            filtre: r.Classes.Count == 0 ? null : $"A3:F{fin}", r: r);
    }

    // ---------------------------------------------------------------- assemblage

    private static XElement FeuilleXml(List<XElement> lignes, double[] largeurs, string[] fusions, int? gelerLigne, string? filtre, RapportStatistiques r)
    {
        var vue = new XElement(S + "sheetView", new XAttribute("workbookViewId", 0), new XAttribute("showGridLines", 0));
        if (gelerLigne is { } g)
            vue.Add(new XElement(S + "pane", new XAttribute("ySplit", g), new XAttribute("topLeftCell", $"A{g + 1}"),
                new XAttribute("activePane", "bottomLeft"), new XAttribute("state", "frozen")));

        return new XElement(S + "worksheet", new XAttribute(XNamespace.Xmlns + "r", R),
            new XElement(S + "sheetPr", new XElement(S + "tabColor", new XAttribute("rgb", "FF2D6A4F")), new XElement(S + "pageSetUpPr", new XAttribute("fitToPage", 1))),
            new XElement(S + "sheetViews", vue),
            new XElement(S + "sheetFormatPr", new XAttribute("defaultRowHeight", 15)),
            new XElement(S + "cols", largeurs.Select((l, i) => new XElement(S + "col", new XAttribute("min", i + 1), new XAttribute("max", i + 1),
                new XAttribute("width", l.ToString(CultureInfo.InvariantCulture)), new XAttribute("customWidth", 1)))),
            new XElement(S + "sheetData", lignes),
            filtre is null ? null : new XElement(S + "autoFilter", new XAttribute("ref", filtre)),
            fusions.Length == 0 ? null : new XElement(S + "mergeCells", new XAttribute("count", fusions.Length),
                fusions.Select(f => new XElement(S + "mergeCell", new XAttribute("ref", f)))),
            new XElement(S + "pageMargins", new XAttribute("left", 0.5), new XAttribute("right", 0.5), new XAttribute("top", 0.7),
                new XAttribute("bottom", 0.7), new XAttribute("header", 0.3), new XAttribute("footer", 0.3)),
            new XElement(S + "pageSetup", new XAttribute("paperSize", 9), new XAttribute("orientation", "portrait"),
                new XAttribute("fitToWidth", 1), new XAttribute("fitToHeight", 0)),
            new XElement(S + "headerFooter",
                new XElement(S + "oddHeader", $"&L&9{Echapper(r.Ecole)}&R&9Année scolaire {Echapper(r.Annee)}"),
                new XElement(S + "oddFooter", "&L&8Statistiques · GénieSchool&R&8Page &P / &N")));
    }

    private static XElement[] Entetes(int ligne, params string[] titres) =>
        titres.Select((t, i) => Cel($"{(char)('A' + i)}{ligne}", t, Entete)).ToArray();

    private static XElement Styles()
    {
        XElement Font(double taille, string couleur, bool gras = false, bool italique = false) => new(S + "font",
            gras ? new XElement(S + "b") : null, italique ? new XElement(S + "i") : null, new XElement(S + "sz", new XAttribute("val", taille)),
            new XElement(S + "color", new XAttribute("rgb", "FF" + couleur)),
            new XElement(S + "name", new XAttribute("val", Police)), new XElement(S + "family", new XAttribute("val", 2)));
        XElement Fill(string? couleur) => new(S + "fill", couleur is null
            ? new XElement(S + "patternFill", new XAttribute("patternType", "none"))
            : new XElement(S + "patternFill", new XAttribute("patternType", "solid"), new XElement(S + "fgColor", new XAttribute("rgb", "FF" + couleur))));
        XElement Cote(string nom) => new(S + nom, new XAttribute("style", "thin"), new XElement(S + "color", new XAttribute("rgb", "FFE5E2D9")));
        XElement Xf(int format, int font, int fill, int border, string horizontal) => new(S + "xf",
            new XAttribute("numFmtId", format), new XAttribute("fontId", font), new XAttribute("fillId", fill), new XAttribute("borderId", border),
            new XAttribute("applyNumberFormat", 1), new XAttribute("applyFont", 1), new XAttribute("applyFill", 1), new XAttribute("applyBorder", 1),
            new XAttribute("applyAlignment", 1),
            new XElement(S + "alignment", new XAttribute("horizontal", horizontal), new XAttribute("vertical", "center")));

        const int fEntier = 3, fTaux = 164; // 3 = « # ##0 » (séparateur de milliers de la langue d'Excel) ; 164 = « 0,0 % »
        // Polices : 0 défaut, 1 titre, 2 sous-titre, 3 en-tête, 4 texte, 5 gras, 6 cycle, 7 total (miel), 8 chiffre clé, 9 note.
        var fonts = new[]
        {
            Font(10, "12211B"), Font(16, "FBFAF7", true), Font(10, "5A6B62"), Font(10, "FBFAF7", true), Font(10, "12211B"),
            Font(10, "12211B", true), Font(10, "1E4636", true), Font(10, "5C4415", true), Font(13, "1E4636", true), Font(9, "5A6B62", italique: true),
        };
        // Remplissages : 0 aucun, 1 gray125 (réservé), 2 sauge foncé, 3 sauge teinte, 4 miel teinte, 5 papier.
        var fills = new[]
        {
            Fill(null), new XElement(S + "fill", new XElement(S + "patternFill", new XAttribute("patternType", "gray125"))),
            Fill("1E4636"), Fill("EAF2ED"), Fill("FBF3E0"), Fill("FBFAF7"),
        };
        var borders = new[]
        {
            new XElement(S + "border", new XElement(S + "left"), new XElement(S + "right"), new XElement(S + "top"), new XElement(S + "bottom"), new XElement(S + "diagonal")),
            new XElement(S + "border", Cote("left"), Cote("right"), Cote("top"), Cote("bottom"), new XElement(S + "diagonal")),
        };
        var xfs = new[]
        {
            new XElement(S + "xf", new XAttribute("numFmtId", 0), new XAttribute("fontId", 0), new XAttribute("fillId", 0), new XAttribute("borderId", 0)),
            Xf(0, 1, 2, 0, "left"),        // Titre
            Xf(0, 2, 0, 0, "left"),        // SousTitre
            Xf(0, 3, 2, 1, "center"),      // Entete
            Xf(0, 4, 0, 1, "left"),        // Texte
            Xf(fEntier, 4, 0, 1, "right"), // Entier
            Xf(fTaux, 4, 0, 1, "right"),   // Taux
            Xf(0, 6, 3, 1, "left"),        // Cycle
            Xf(0, 7, 4, 1, "left"),        // TotalTexte
            Xf(fEntier, 7, 4, 1, "right"), // TotalEntier
            Xf(fTaux, 7, 4, 1, "right"),   // TotalTaux
            Xf(0, 5, 3, 1, "left"),        // CleLibelle
            Xf(fEntier, 8, 5, 1, "right"), // CleEntier
            Xf(fTaux, 8, 5, 1, "right"),   // CleTaux
            Xf(0, 9, 0, 0, "left"),        // Note
        };

        return new XElement(S + "styleSheet",
            new XElement(S + "numFmts", new XAttribute("count", 1), new XElement(S + "numFmt", new XAttribute("numFmtId", fTaux), new XAttribute("formatCode", "0.0 %"))),
            new XElement(S + "fonts", new XAttribute("count", fonts.Length), fonts),
            new XElement(S + "fills", new XAttribute("count", fills.Length), fills),
            new XElement(S + "borders", new XAttribute("count", borders.Length), borders),
            new XElement(S + "cellStyleXfs", new XAttribute("count", 1), new XElement(S + "xf", new XAttribute("numFmtId", 0), new XAttribute("fontId", 0), new XAttribute("fillId", 0), new XAttribute("borderId", 0))),
            new XElement(S + "cellXfs", new XAttribute("count", xfs.Length), xfs));
    }

    private static XElement Proprietes(RapportStatistiques r)
    {
        XNamespace cp = "http://schemas.openxmlformats.org/package/2006/metadata/core-properties", dc = "http://purl.org/dc/elements/1.1/",
            dcterms = "http://purl.org/dc/terms/", xsi = "http://www.w3.org/2001/XMLSchema-instance";
        return new XElement(cp + "coreProperties", new XAttribute(XNamespace.Xmlns + "cp", cp), new XAttribute(XNamespace.Xmlns + "dc", dc),
            new XAttribute(XNamespace.Xmlns + "dcterms", dcterms), new XAttribute(XNamespace.Xmlns + "xsi", xsi),
            new XElement(dc + "title", $"Statistiques {r.Annee} — {r.Ecole}"), new XElement(dc + "creator", r.EditePar),
            new XElement(dcterms + "created", new XAttribute(xsi + "type", "dcterms:W3CDTF"), r.EditeLe.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)));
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

    /// <summary>Formule avec sa valeur déjà calculée : le fichier s'affiche juste même dans une visionneuse qui ne recalcule pas.</summary>
    private static XElement Formule(string reference, string formule, int style, double? valeur) => valeur is { } v
        ? new XElement(S + "c", new XAttribute("r", reference), new XAttribute("s", style), new XElement(S + "f", formule),
            new XElement(S + "v", v.ToString(CultureInfo.InvariantCulture)))
        : new XElement(S + "c", new XAttribute("r", reference), new XAttribute("s", style), new XAttribute("t", "str"), new XElement(S + "f", formule),
            new XElement(S + "v", ""));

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
