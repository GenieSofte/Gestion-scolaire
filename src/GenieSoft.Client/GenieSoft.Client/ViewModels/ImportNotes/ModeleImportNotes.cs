using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.ImportNotes;

/// <summary>Travail 20a : le modèle Excel des notes d'une classe pour une période. Une feuille par matière (élèves en lignes, une colonne par
/// évaluation, notes déjà saisies pré-remplies), plus une feuille « GenieSchool » très masquée qui porte les identifiants signés
/// (<see cref="SignatureImportNotes"/>). Les feuilles de notes ne sont pas protégées, pour que l'enseignant puisse trier : l'élève est reconnu
/// par son identifiant (colonne A masquée), jamais par son nom, et la signature refuse toute ligne ou colonne inventée.</summary>
public static class ModeleImportNotes
{
    public const string FeuilleTechnique = "GenieSchool";
    public const string MarqueIds = "#ids";
    public const int LigneEntete = 3;
    public const int PremiereColonneNote = 4;

    public const string Aide = "Codes : un nombre (12,5 ou 12.5 ; 14/20 accepté) · ABS = absent, compte 0 · NN ou DISP = non noté, ne compte pas · case vide = rien n'est enregistré.";

    private static readonly XNamespace S = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace Ct = "http://schemas.openxmlformats.org/package/2006/content-types";

    private const int StyleEntete = 1, StyleAide = 2, StyleNote = 3, StyleVerrou = 4, StyleIdentite = 5;

    /// <summary>Les noms de feuille : nom de la matière nettoyé (caractères interdits par Excel retirés, 31 caractères), rendu unique.</summary>
    public static IReadOnlyList<string> NomsFeuilles(IEnumerable<MatiereImport> matieres)
    {
        var pris = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { FeuilleTechnique };
        var noms = new List<string>();
        foreach (var m in matieres)
        {
            var baseNom = new string(m.Nom.Where(c => !"[]:*?/\\'".Contains(c) && !char.IsControl(c)).ToArray()).Trim();
            if (baseNom.Length == 0) baseNom = "Matière";
            if (baseNom.Length > 28) baseNom = baseNom[..28].Trim();
            var nom = baseNom;
            for (var i = 2; !pris.Add(nom); i++) nom = $"{baseNom} {i}";
            noms.Add(nom);
        }
        return noms;
    }

    public static EnteteImportNotes Entete(DonneesImportNotes d)
    {
        var noms = NomsFeuilles(d.Matieres);
        return new EnteteImportNotes(d.EtablissementId, d.ClasseId, d.Classe, d.PeriodeId, d.Periode,
            d.Matieres.Select((m, i) => (noms[i], m.Id, (IReadOnlyList<Guid>)m.Evaluations.Select(e => e.Id).ToList())).ToList(),
            d.Eleves.Select(e => e.Id).ToList());
    }

    public static string NomFichier(DonneesImportNotes d) =>
        Documents.ExportDocuments.NommerFichier($"notes {d.Classe} {d.Periode} {(d.Matieres.Count == 1 ? d.Matieres[0].Nom : "toutes matieres")}", "xlsx");

    public static byte[] Construire(DonneesImportNotes d, byte[] cle)
    {
        if (d.Matieres.Count == 0) throw new InvalidOperationException("Aucune matière à mettre dans le modèle.");
        var entete = Entete(d);
        var eleves = d.Eleves.OrderBy(e => e.Nom, StringComparer.Create(CultureInfo.GetCultureInfo("fr-FR"), true))
            .ThenBy(e => e.Prenom, StringComparer.Create(CultureInfo.GetCultureInfo("fr-FR"), true)).ToList();

        var feuilles = d.Matieres.Select((m, i) => FeuilleNotes(m, eleves, d.Notes)).ToList();
        var technique = new List<string[]>
        {
            new[] { FeuilleTechnique, "modele-notes", "1" },
            new[] { "etablissement", d.EtablissementId.ToString() },
            new[] { "classe", d.ClasseId.ToString(), d.Classe },
            new[] { "periode", d.PeriodeId.ToString(), d.Periode },
        };
        technique.AddRange(entete.Feuilles.Select(f => new[] { "feuille", f.Feuille, f.MatiereId.ToString(), string.Join(',', f.Evaluations) }));
        technique.Add(["eleves", string.Join(',', entete.Eleves)]);
        technique.Add(["signature", SignatureImportNotes.Signer(entete, cle)]);
        var feuilleTechnique = new XElement(S + "worksheet",
            new XElement(S + "sheetData", technique.Select((l, i) => Ligne(i + 1, l.Select(v => Texte(v, 0)).ToArray()))));

        var toutes = entete.Feuilles.Select((f, i) => (Nom: f.Feuille, Xml: feuilles[i], Masquee: false)).Append((Nom: FeuilleTechnique, Xml: feuilleTechnique, Masquee: true)).ToList();
        using var flux = new MemoryStream();
        using (var zip = new ZipArchive(flux, ZipArchiveMode.Create, leaveOpen: true))
        {
            Ajouter(zip, "[Content_Types].xml", new XElement(Ct + "Types",
                new XElement(Ct + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                new XElement(Ct + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
                Surcharge("/xl/workbook.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"),
                toutes.Select((_, i) => Surcharge($"/xl/worksheets/sheet{i + 1}.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml")),
                Surcharge("/xl/styles.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml")));
            Ajouter(zip, "_rels/.rels", Relations([("rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument", "xl/workbook.xml")]));
            Ajouter(zip, "xl/workbook.xml", new XElement(S + "workbook", new XAttribute(XNamespace.Xmlns + "r", R),
                new XElement(S + "sheets", toutes.Select((f, i) => new XElement(S + "sheet", new XAttribute("name", f.Nom), new XAttribute("sheetId", i + 1),
                    f.Masquee ? new XAttribute("state", "veryHidden") : null, new XAttribute(R + "id", $"rId{i + 1}"))))));
            Ajouter(zip, "xl/_rels/workbook.xml.rels", Relations(toutes
                .Select((_, i) => ($"rId{i + 1}", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet", $"worksheets/sheet{i + 1}.xml"))
                .Append(($"rId{toutes.Count + 1}", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles", "styles.xml")).ToArray()));
            for (var i = 0; i < toutes.Count; i++) Ajouter(zip, $"xl/worksheets/sheet{i + 1}.xml", toutes[i].Xml);
            Ajouter(zip, "xl/styles.xml", Styles());
        }
        return flux.ToArray();
    }

    private static XElement FeuilleNotes(MatiereImport m, IReadOnlyList<EleveImport> eleves, IReadOnlyDictionary<(Guid, Guid), NoteActuelle> notes)
    {
        var derniere = PremiereColonneNote + m.Evaluations.Count - 1;
        var derniereLigne = LigneEntete + Math.Max(eleves.Count, 1);
        var lignes = new List<XElement>
        {
            Ligne(1, [Texte(MarqueIds, 0), null, null, null, .. m.Evaluations.Select(e => Texte(e.Id.ToString(), 0))], cachee: true),
            Ligne(2, [null, Texte(Aide, StyleAide)]),
            Ligne(LigneEntete, [Texte("Id élève", StyleEntete), Texte("Matricule", StyleEntete), Texte("Nom", StyleEntete), Texte("Prénom(s)", StyleEntete),
                .. m.Evaluations.Select(e => Texte($"{e.Nom} (/{ReglesNote.FormaterNombre(e.Bareme)})" + (e.Verrou is null ? "" : " 🔒"), StyleEntete))]),
        };
        lignes.AddRange(eleves.Select((el, i) => Ligne(LigneEntete + 1 + i,
            [Texte(el.Id.ToString(), StyleIdentite), Texte(el.Matricule, StyleIdentite), Texte(el.Nom, StyleIdentite), Texte(el.Prenom, StyleIdentite),
             .. m.Evaluations.Select(e => Cellule(notes.TryGetValue((e.Id, el.Id), out var n) ? n : null, e.Verrou is null ? StyleNote : StyleVerrou))])));

        return new XElement(S + "worksheet",
            new XElement(S + "sheetViews", new XElement(S + "sheetView", new XAttribute("workbookViewId", 0),
                new XElement(S + "pane", new XAttribute("xSplit", PremiereColonneNote), new XAttribute("ySplit", LigneEntete),
                    new XAttribute("topLeftCell", $"{Col(PremiereColonneNote)}{LigneEntete + 1}"), new XAttribute("activePane", "bottomRight"), new XAttribute("state", "frozen")))),
            new XElement(S + "cols",
                new XElement(S + "col", new XAttribute("min", 1), new XAttribute("max", 1), new XAttribute("width", 10), new XAttribute("hidden", 1), new XAttribute("customWidth", 1)),
                new XElement(S + "col", new XAttribute("min", 2), new XAttribute("max", 2), new XAttribute("width", 14), new XAttribute("customWidth", 1)),
                new XElement(S + "col", new XAttribute("min", 3), new XAttribute("max", 4), new XAttribute("width", 22), new XAttribute("customWidth", 1)),
                new XElement(S + "col", new XAttribute("min", PremiereColonneNote + 1), new XAttribute("max", Math.Max(derniere + 1, PremiereColonneNote + 1)),
                    new XAttribute("width", 18), new XAttribute("customWidth", 1))),
            new XElement(S + "sheetData", lignes),
            new XElement(S + "autoFilter", new XAttribute("ref", $"A{LigneEntete}:{Col(Math.Max(derniere, PremiereColonneNote))}{derniereLigne}")),
            m.Evaluations.Any(e => e.Verrou is null)
                ? new XElement(S + "dataValidations", m.Evaluations.Select((e, i) => (e, i)).Where(x => x.e.Verrou is null).Select(x =>
                {
                    var c = $"{Col(PremiereColonneNote + x.i)}{LigneEntete + 1}";
                    var max = x.e.Bareme.ToString(CultureInfo.InvariantCulture);
                    return new XElement(S + "dataValidation", new XAttribute("type", "custom"), new XAttribute("allowBlank", 1),
                        new XAttribute("showErrorMessage", 1), new XAttribute("errorTitle", "Note non valide"),
                        new XAttribute("error", $"Tapez une note entre 0 et {ReglesNote.FormaterNombre(x.e.Bareme)}, ou ABS, NN, DISP."),
                        new XAttribute("sqref", $"{c}:{Col(PremiereColonneNote + x.i)}{derniereLigne}"),
                        new XElement(S + "formula1",
                            $"OR(AND(ISNUMBER({c}),{c}>=0,{c}<={max}),UPPER(TRIM({c}))=\"ABS\",UPPER(TRIM({c}))=\"NN\",UPPER(TRIM({c}))=\"DISP\")"));
                }))
                : null);
    }

    /// <summary>Note déjà saisie : « ABS », un nombre, ou rien.</summary>
    private static XElement? Cellule(NoteActuelle? n, int style) => n switch
    {
        { Absent: true } => Texte("ABS", style),
        { Valeur: { } v } => new XElement(S + "c", new XAttribute("s", style), new XElement(S + "v", v.ToString(CultureInfo.InvariantCulture))),
        _ => new XElement(S + "c", new XAttribute("s", style)),
    };

    private static XElement Texte(string v, int style) =>
        new(S + "c", new XAttribute("s", style), new XAttribute("t", "inlineStr"), new XElement(S + "is", new XElement(S + "t", v)));

    private static XElement Ligne(int n, XElement?[] cellules, bool cachee = false)
    {
        var ligne = new XElement(S + "row", new XAttribute("r", n), cachee ? new XAttribute("hidden", 1) : null);
        for (var i = 0; i < cellules.Length; i++)
            if (cellules[i] is { } c) { c.SetAttributeValue("r", $"{Col(i)}{n}"); ligne.Add(c); }
        return ligne;
    }

    /// <summary>0 → A, 25 → Z, 26 → AA.</summary>
    public static string Col(int index)
    {
        var s = "";
        for (index++; index > 0; index = (index - 1) / 26) s = (char)('A' + (index - 1) % 26) + s;
        return s;
    }

    private static XElement Styles()
    {
        XElement Police(bool gras, bool italique, string? couleur) => new(S + "font", gras ? new XElement(S + "b") : null, italique ? new XElement(S + "i") : null,
            new XElement(S + "sz", new XAttribute("val", 11)), couleur is null ? null : new XElement(S + "color", new XAttribute("rgb", couleur)));
        XElement Fond(string? couleur) => couleur is null
            ? new XElement(S + "fill", new XElement(S + "patternFill", new XAttribute("patternType", "none")))
            : new XElement(S + "fill", new XElement(S + "patternFill", new XAttribute("patternType", "solid"), new XElement(S + "fgColor", new XAttribute("rgb", couleur))));
        XElement Xf(int police, int fond) => new(S + "xf", new XAttribute("fontId", police), new XAttribute("fillId", fond),
            new XAttribute("applyFont", 1), new XAttribute("applyFill", 1));
        return new XElement(S + "styleSheet",
            new XElement(S + "fonts", new XAttribute("count", 4), Police(false, false, null), Police(true, false, "FFFFFFFF"), Police(false, true, "FF5E6A64"), Police(false, false, "FF7A8580")),
            new XElement(S + "fills", new XAttribute("count", 5), Fond(null), new XElement(S + "fill", new XElement(S + "patternFill", new XAttribute("patternType", "gray125"))),
                Fond("FF1E4636"), Fond("FFEDEFEE"), Fond("FFF6F7F6")),
            new XElement(S + "borders", new XAttribute("count", 1), new XElement(S + "border")),
            new XElement(S + "cellStyleXfs", new XAttribute("count", 1), new XElement(S + "xf")),
            new XElement(S + "cellXfs", new XAttribute("count", 6), Xf(0, 0), Xf(1, 2), Xf(2, 0), Xf(0, 0), Xf(3, 3), Xf(0, 4)));
    }

    private static XElement Surcharge(string partie, string type) => new(Ct + "Override", new XAttribute("PartName", partie), new XAttribute("ContentType", type));

    private static XElement Relations((string Id, string Type, string Cible)[] relations) => new(Rel + "Relationships",
        relations.Select(r => new XElement(Rel + "Relationship", new XAttribute("Id", r.Id), new XAttribute("Type", r.Type), new XAttribute("Target", r.Cible))));

    private static void Ajouter(ZipArchive zip, string nom, XElement racine)
    {
        using var flux = zip.CreateEntry(nom, CompressionLevel.Optimal).Open();
        new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), racine).Save(flux);
    }
}
