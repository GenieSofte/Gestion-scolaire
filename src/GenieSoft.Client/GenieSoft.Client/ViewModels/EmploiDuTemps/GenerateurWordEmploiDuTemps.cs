using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace GenieSoft.Client.ViewModels.EmploiDuTemps;

/// <summary>
/// Emploi du temps en Word (.docx), page A4 paysage : bandeau de l'école, puis le même tableau que le PDF (un cours = cellules
/// fusionnées verticalement, ombrage Teinte, bordure gauche Accent, texte centré), légende et pied. Paquet écrit à la main
/// (XML + zip), comme GenerateurWordBulletins.
/// </summary>
public static class GenerateurWordEmploiDuTemps
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace Ct = "http://schemas.openxmlformats.org/package/2006/content-types";
    private const string Police = "Public Sans";
    private const int PageL = 16838, PageH = 11906, Marge = 567; // A4 paysage, marges 1 cm.
    private const int Corps = PageL - 2 * Marge;

    public static void Ecrire(DocumentEmploiDuTemps doc, Stream sortie)
    {
        var corps = new XElement(W + "body");

        // Bandeau : un tableau d'une cellule sauge foncé (Word n'a pas de rectangle simple dans le flux).
        corps.Add(Tableau([Corps], null, new XElement(W + "tr",
            Cellule(Corps, "1E4636", null, null,
                Para("center", 0, Run(doc.Ecole.Nom.ToUpperInvariant(), 9, "E9C46A", gras: true)),
                Para("center", 0, Run(doc.Titre, 22, "FBFAF7", gras: true)),
                Para("center", 0, Run(string.Join("  ·  ", new[] { doc.AnneeScolaire, doc.Periode }.Where(t => t is not null)), 9, "FBFAF7"))))));
        corps.Add(Para("left", 120, Run("", 4, "FFFFFF")));

        // Grille.
        var lHeure = 900;
        var lJour = (Corps - lHeure) / doc.Jours.Count;
        var largeurs = new[] { lHeure }.Concat(Enumerable.Repeat(lJour, doc.Jours.Count)).ToArray();
        var parHeure = 60 / doc.PasMinutes;
        var hRang = 900 / parHeure; // Une heure ≈ 1,6 cm : 4 lignes par cours ; les heures vides sont déjà retirées du modèle.
        var debuts = new Dictionary<(int, int), BlocEdt>();
        var couverts = new Dictionary<(int, int), BlocEdt>();
        var supplements = new Dictionary<BlocEdt, List<BlocEdt>>();
        foreach (var b in doc.Blocs.OrderBy(b => b.Voie))
        {
            var proprietaire = Enumerable.Range(b.LigneDebut, b.NombreLignes)
                .Select(l => couverts.GetValueOrDefault((l, b.Colonne))).FirstOrDefault(o => o is not null);
            if (proprietaire is not null) { (supplements.TryGetValue(proprietaire, out var s) ? s : supplements[proprietaire] = []).Add(b); continue; }
            debuts[(b.LigneDebut, b.Colonne)] = b;
            for (var l = b.LigneDebut; l < b.LigneDebut + b.NombreLignes; l++) couverts[(l, b.Colonne)] = b;
        }

        var lignes = new List<XElement>
        {
            new(W + "tr", new XElement(W + "trPr", new XElement(W + "tblHeader"), Hauteur(420)),
                new[] { Cellule(lHeure, "EAF2ED", null, null, Para("center", 0, Run("Heure", 9, "1E4636", gras: true))) }
                    .Concat(doc.Jours.Select((j, i) => Cellule(largeurs[i + 1], "EAF2ED", null, null, Para("center", 0, Run(j.ToUpperInvariant(), 9, "1E4636", gras: true)))))),
        };
        for (var i = 0; i < doc.Plages.Count; i++)
        {
            var cellules = new List<XElement>();
            var plage = doc.Plages[i];
            if (plage.Pause)
            {
                lignes.Add(new XElement(W + "tr", new XElement(W + "trPr", new XElement(W + "cantSplit"), Hauteur(260)),
                    Cellule(lHeure, "FBFAF7", null, null, Para("center", 0, Run("Pause", 8, "5A6B62", gras: true))),
                    Etaler(Cellule(lJour * doc.Jours.Count, "F3F1EC", null, null, Para("center", 0, Run(plage.LibellePause, 8, "5A6B62"))), doc.Jours.Count)));
                continue;
            }

            var fusionHeure = parHeure > 1 ? (plage.DebutHeure ? "restart" : "continue") : null;
            cellules.Add(Cellule(lHeure, "FBFAF7", null, fusionHeure, Para("center", 0, plage.DebutHeure ? Run(plage.Libelle, 9, "5A6B62", gras: true) : null)));
            for (var j = 0; j < doc.Jours.Count; j++)
            {
                if (debuts.TryGetValue((i, j), out var b))
                {
                    var paras = new List<XElement> { ParasBloc(b) };
                    foreach (var autre in supplements.GetValueOrDefault(b) ?? []) { paras.Add(Para("center", 0, Run("—", 8, b.Couleurs.Encre))); paras.Add(ParasBloc(autre)); }
                    cellules.Add(Cellule(largeurs[j + 1], b.Couleurs.Teinte, b.Couleurs.Accent, b.NombreLignes > 1 ? "restart" : null, [.. paras.SelectMany(p => p.Elements())]));
                }
                else if (couverts.TryGetValue((i, j), out var c))
                    cellules.Add(Cellule(largeurs[j + 1], c.Couleurs.Teinte, c.Couleurs.Accent, "continue", Para("center", 0)));
                else cellules.Add(Cellule(largeurs[j + 1], null, null, null, Para("center", 0)));
            }

            lignes.Add(new XElement(W + "tr", new XElement(W + "trPr", new XElement(W + "cantSplit"), Hauteur(hRang)), cellules));
        }

        corps.Add(Tableau(largeurs, "E5E2D9", [.. lignes]));

        // Légende.
        var legende = new XElement(W + "p", new XElement(W + "pPr",
            new XElement(W + "spacing", new XAttribute(W + "before", 160), new XAttribute(W + "after", 0), new XAttribute(W + "line", 320), new XAttribute(W + "lineRule", "auto"))));
        foreach (var l in doc.Legende)
        {
            legende.Add(Run(" ● ", 9, l.Couleurs.Accent, ombre: l.Couleurs.Teinte));
            legende.Add(Run($"{l.Matiere} · {l.Intervenants} · ", 9, l.Couleurs.Encre, ombre: l.Couleurs.Teinte));
            legende.Add(Run($"{l.HeuresAffichees} ", 9, l.Couleurs.Encre, gras: true, ombre: l.Couleurs.Teinte));
            legende.Add(Run("   ", 9, "FFFFFF"));
        }

        legende.Add(Run($" Total : {doc.TotalHeures:0.##} h / semaine ", 9, "FBFAF7", gras: true, ombre: "1E4636"));
        corps.Add(legende);
        if (doc.Ecole.Signataire is { } signataire) corps.Add(Para("right", 0, Run(signataire, 9, "5A6B62")));

        corps.Add(new XElement(W + "sectPr",
            new XElement(W + "footerReference", new XAttribute(W + "type", "default"), new XAttribute(R + "id", "rIdPied")),
            new XElement(W + "pgSz", new XAttribute(W + "w", PageL), new XAttribute(W + "h", PageH), new XAttribute(W + "orient", "landscape")),
            new XElement(W + "pgMar", new XAttribute(W + "top", Marge), new XAttribute(W + "right", Marge), new XAttribute(W + "bottom", Marge),
                new XAttribute(W + "left", Marge), new XAttribute(W + "header", 300), new XAttribute(W + "footer", 300), new XAttribute(W + "gutter", 0))));

        var pied = new XElement(W + "ftr", new XAttribute(XNamespace.Xmlns + "w", W),
            Para("center", 0, Run($"{doc.EditeLeAffiche}  ·  GénieSchool  ·  Page ", 8, "5A6B62"),
                new XElement(W + "fldSimple", new XAttribute(W + "instr", " PAGE "), Run("1", 8, "5A6B62"))));

        using var zip = new ZipArchive(sortie, ZipArchiveMode.Create, leaveOpen: true);
        Ajouter(zip, "[Content_Types].xml", new XElement(Ct + "Types",
            new XElement(Ct + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
            new XElement(Ct + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
            new XElement(Ct + "Override", new XAttribute("PartName", "/word/document.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml")),
            new XElement(Ct + "Override", new XAttribute("PartName", "/word/footer1.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml"))));
        Ajouter(zip, "_rels/.rels", new XElement(Rel + "Relationships", new XElement(Rel + "Relationship", new XAttribute("Id", "rId1"),
            new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"), new XAttribute("Target", "word/document.xml"))));
        Ajouter(zip, "word/_rels/document.xml.rels", new XElement(Rel + "Relationships", new XElement(Rel + "Relationship", new XAttribute("Id", "rIdPied"),
            new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/footer"), new XAttribute("Target", "footer1.xml"))));
        Ajouter(zip, "word/document.xml", new XElement(W + "document", new XAttribute(XNamespace.Xmlns + "w", W), new XAttribute(XNamespace.Xmlns + "r", R), corps));
        Ajouter(zip, "word/footer1.xml", pied);
    }

    /// <summary>Les trois paragraphes d'un cours, regroupés dans un conteneur jetable.</summary>
    private static XElement ParasBloc(BlocEdt b) => new("x",
        Para("center", 0, Run(b.Matiere, 11, b.Couleurs.Encre, gras: true)),
        Para("center", 0, Run(b.Intervenant, 9, b.Couleurs.Encre)),
        Para("center", 0, Run(b.Horaire, 8, b.Couleurs.Encre)),
        string.IsNullOrWhiteSpace(b.Salle) ? null : Para("center", 0, Run(b.Salle, 8, b.Couleurs.Encre)));

    private static XElement Tableau(int[] largeurs, string? bord, params XElement[] lignes)
    {
        XElement B(string nom) => new(W + nom, new XAttribute(W + "val", bord is null ? "nil" : "single"), new XAttribute(W + "sz", 4), new XAttribute(W + "space", 0), new XAttribute(W + "color", bord ?? "auto"));
        return new XElement(W + "tbl",
            new XElement(W + "tblPr", new XElement(W + "tblW", new XAttribute(W + "w", largeurs.Sum()), new XAttribute(W + "type", "dxa")),
                new XElement(W + "jc", new XAttribute(W + "val", "center")),
                new XElement(W + "tblBorders", B("top"), B("left"), B("bottom"), B("right"), B("insideH"), B("insideV")),
                new XElement(W + "tblLayout", new XAttribute(W + "type", "fixed")),
                new XElement(W + "tblCellMar", new XElement(W + "left", new XAttribute(W + "w", 80), new XAttribute(W + "type", "dxa")), new XElement(W + "right", new XAttribute(W + "w", 80), new XAttribute(W + "type", "dxa")))),
            new XElement(W + "tblGrid", largeurs.Select(l => new XElement(W + "gridCol", new XAttribute(W + "w", l)))),
            lignes);
    }

    private static XElement Hauteur(int twips) => new(W + "trHeight", new XAttribute(W + "val", twips), new XAttribute(W + "hRule", "atLeast"));

    private static XElement Cellule(int largeur, string? fond, string? accent, string? fusion, params XElement[] contenu) => new(W + "tc",
        new XElement(W + "tcPr",
            new XElement(W + "tcW", new XAttribute(W + "w", largeur), new XAttribute(W + "type", "dxa")),
            fusion is null ? null : new XElement(W + "vMerge", new XAttribute(W + "val", fusion)),
            accent is null ? null : new XElement(W + "tcBorders", new XElement(W + "left", new XAttribute(W + "val", "single"), new XAttribute(W + "sz", 24), new XAttribute(W + "space", 0), new XAttribute(W + "color", accent.TrimStart('#')))),
            fond is null ? null : new XElement(W + "shd", new XAttribute(W + "val", "clear"), new XAttribute(W + "color", "auto"), new XAttribute(W + "fill", fond.TrimStart('#'))),
            new XElement(W + "vAlign", new XAttribute(W + "val", "center"))),
        contenu.Length == 0 ? Para("center", 0) : contenu);

    /// <summary>Cellule étalée sur plusieurs colonnes (gridSpan, juste après tcW comme l'exige le schéma).</summary>
    private static XElement Etaler(XElement cellule, int colonnes)
    {
        cellule.Element(W + "tcPr")!.Element(W + "tcW")!.AddAfterSelf(new XElement(W + "gridSpan", new XAttribute(W + "val", colonnes)));
        return cellule;
    }

    private static XElement Para(string alignement, int apres, params XElement?[] runs) => new(W + "p",
        new XElement(W + "pPr", new XElement(W + "spacing", new XAttribute(W + "before", 0), new XAttribute(W + "after", apres)), new XElement(W + "jc", new XAttribute(W + "val", alignement))),
        runs);

    private static XElement Run(string texte, double taille, string couleur, bool gras = false, string? ombre = null) => new(W + "r",
        ProprietesRun(taille, couleur, gras, ombre), new XElement(W + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), texte));

    private static XElement ProprietesRun(double taille, string couleur, bool gras, string? ombre) => new(W + "rPr",
        new XElement(W + "rFonts", new XAttribute(W + "ascii", Police), new XAttribute(W + "hAnsi", Police), new XAttribute(W + "cs", Police)),
        gras ? new XElement(W + "b") : null,
        new XElement(W + "color", new XAttribute(W + "val", couleur.TrimStart('#'))),
        new XElement(W + "sz", new XAttribute(W + "val", (int)(taille * 2))),
        ombre is null ? null : new XElement(W + "shd", new XAttribute(W + "val", "clear"), new XAttribute(W + "color", "auto"), new XAttribute(W + "fill", ombre.TrimStart('#'))));

    private static void Ajouter(ZipArchive zip, string nom, XElement racine)
    {
        using var flux = zip.CreateEntry(nom, CompressionLevel.Optimal).Open();
        new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), racine).Save(flux);
    }
}
