using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace GenieSoft.Client.Utilitaires;

/// <summary>Résultat de lecture : les lignes (cellules en texte) ou un message pour l'utilisateur.</summary>
public sealed record TableurLu(IReadOnlyList<string[]> Lignes, string? Erreur)
{
    public static TableurLu Echec(string message) => new([], message);
}

/// <summary>Travail 19a : lit un .xlsx (première feuille) ou un .csv en lignes de texte, sans bibliothèque externe.
/// Gardes : 2 Mo de fichier, 20 Mo décompressés (bombe zip), DTD refusée (entités externes), macros jamais lues.
/// Partagé avec l'import des notes (Travail 20).</summary>
/// <summary>Une feuille d'un classeur : son nom et ses lignes (lignes vides gardées, pour garder les numéros).</summary>
public sealed record FeuilleLue(string Nom, IReadOnlyList<string[]> Lignes);

/// <summary>Toutes les feuilles d'un classeur, ou un message pour l'utilisateur.</summary>
public sealed record ClasseurLu(IReadOnlyList<FeuilleLue> Feuilles, string? Erreur);

public static class LecteurTableur
{
    public const int TailleMaxOctets = 2 * 1024 * 1024;
    public const long TailleMaxDecompressee = 20L * 1024 * 1024;
    public const int NombreMaxLignes = 2000;

    public static TableurLu Lire(string nomFichier, byte[] contenu)
    {
        if (contenu.Length == 0) return TableurLu.Echec("Ce fichier est vide.");
        if (contenu.Length > TailleMaxOctets) return TableurLu.Echec("Ce fichier dépasse 2 Mo : scindez-le en plusieurs imports.");

        var extension = Path.GetExtension(nomFichier).ToLowerInvariant();
        var estZip = contenu.Length > 4 && contenu[0] == 'P' && contenu[1] == 'K';
        var estOle = contenu.Length > 8 && contenu[0] == 0xD0 && contenu[1] == 0xCF && contenu[2] == 0x11 && contenu[3] == 0xE0;
        if (estOle)
            return TableurLu.Echec(extension == ".xlsx"
                ? "Ce fichier est protégé par un mot de passe : ouvrez-le dans Excel et enregistrez-le sans mot de passe."
                : "Ce fichier est au format Excel 97 (.xls) : ouvrez-le dans Excel et enregistrez-le en .xlsx.");
        if (extension is ".xls") return TableurLu.Echec("Ce fichier est au format Excel 97 (.xls) : ouvrez-le dans Excel et enregistrez-le en .xlsx.");

        var resultat = estZip ? LireXlsx(contenu) : LireCsv(contenu);
        if (resultat.Erreur is not null) return resultat;
        var lignes = resultat.Lignes.Where(l => l.Any(c => !string.IsNullOrWhiteSpace(c))).ToList();
        if (lignes.Count == 0) return TableurLu.Echec("Ce fichier ne contient aucune ligne.");
        if (lignes.Count > NombreMaxLignes + 1)
            return TableurLu.Echec($"Ce fichier contient plus de {NombreMaxLignes} lignes : scindez-le en plusieurs imports.");
        return new TableurLu(lignes, null);
    }

    // ---------- CSV ----------

    public static TableurLu LireCsv(byte[] contenu)
    {
        var texte = DecoderTexte(contenu);
        var lignes = texte.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Length > 0).ToList();
        if (lignes.Count == 0) return TableurLu.Echec("Ce fichier ne contient aucune ligne.");
        var separateur = DetecterSeparateur(lignes[0]);
        return new TableurLu(lignes.Select(l => DecouperLigneCsv(l, separateur)).ToList(), null);
    }

    public static char DetecterSeparateur(string ligne) =>
        new[] { ';', ',', '\t' }.OrderByDescending(c => ligne.Count(ch => ch == c)).First();

    /// <summary>UTF-8/UTF-16 selon le BOM, sinon UTF-8 strict, sinon Windows-1252 (CSV « simple » d'Excel).</summary>
    public static string DecoderTexte(byte[] contenu)
    {
        if (contenu.Length >= 3 && contenu[0] == 0xEF && contenu[1] == 0xBB && contenu[2] == 0xBF)
            return Encoding.UTF8.GetString(contenu, 3, contenu.Length - 3);
        if (contenu.Length >= 2 && contenu[0] == 0xFF && contenu[1] == 0xFE)
            return Encoding.Unicode.GetString(contenu, 2, contenu.Length - 2);
        if (contenu.Length >= 2 && contenu[0] == 0xFE && contenu[1] == 0xFF)
            return Encoding.BigEndianUnicode.GetString(contenu, 2, contenu.Length - 2);
        try { return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(contenu); }
        catch (DecoderFallbackException) { return DecoderWindows1252(contenu); }
    }

    private static string DecoderWindows1252(byte[] octets)
    {
        var plage80A9F = new[]
        {
            '€', '\u0081', '‚', 'ƒ', '„', '…', '†', '‡', 'ˆ', '‰', 'Š', '‹', 'Œ', '\u008D', 'Ž', '\u008F',
            '\u0090', '‘', '’', '“', '”', '•', '–', '—', '˜', '™', 'š', '›', 'œ', '\u009D', 'ž', 'Ÿ',
        };
        var caracteres = new char[octets.Length];
        for (var i = 0; i < octets.Length; i++)
            caracteres[i] = octets[i] is >= 0x80 and <= 0x9F ? plage80A9F[octets[i] - 0x80] : (char)octets[i];
        return new string(caracteres);
    }

    public static string[] DecouperLigneCsv(string ligne, char separateur)
    {
        var champs = new List<string>();
        var courant = new StringBuilder();
        var dansGuillemets = false;
        for (var i = 0; i < ligne.Length; i++)
        {
            var c = ligne[i];
            if (dansGuillemets)
            {
                if (c != '"') courant.Append(c);
                else if (i + 1 < ligne.Length && ligne[i + 1] == '"') { courant.Append('"'); i++; }
                else dansGuillemets = false;
            }
            else if (c == '"') dansGuillemets = true;
            else if (c == separateur) { champs.Add(courant.ToString()); courant.Clear(); }
            else courant.Append(c);
        }
        champs.Add(courant.ToString());
        return champs.ToArray();
    }

    // ---------- XLSX ----------

    private const string NsMain = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string NsRel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    public static TableurLu LireXlsx(byte[] contenu)
    {
        try
        {
            using var zip = new ZipArchive(new MemoryStream(contenu), ZipArchiveMode.Read);
            if (zip.Entries.Sum(e => e.Length) > TailleMaxDecompressee)
                return TableurLu.Echec("Ce fichier Excel est anormalement gros une fois ouvert : il a été refusé par sécurité.");

            var partagees = ChainesPartagees(zip);
            var chemin = Feuilles(zip).Select(f => f.Chemin).FirstOrDefault();
            if (chemin is null || zip.GetEntry(chemin) is not { } feuille)
                return TableurLu.Echec("Ce fichier Excel ne contient aucune feuille lisible.");
            return new TableurLu(LireFeuille(feuille, partagees, FormatsDates(zip)), null);
        }
        catch (Exception ex) when (ex is InvalidDataException or XmlException or IOException)
        {
            return TableurLu.Echec(MessageAbime);
        }
    }

    private const string MessageAbime = "Ce fichier Excel est abîmé ou n'est pas un vrai .xlsx : ouvrez-le dans Excel et enregistrez-le à nouveau.";

    /// <summary>Travail 20 : toutes les feuilles d'un .xlsx (masquées comprises), dans l'ordre du classeur. Mêmes gardes que <see cref="Lire"/>.</summary>
    public static ClasseurLu LireClasseur(string nomFichier, byte[] contenu)
    {
        var controle = Lire(nomFichier, contenu);
        if (controle.Erreur is not null) return new ClasseurLu([], controle.Erreur);
        if (!(contenu.Length > 4 && contenu[0] == 'P' && contenu[1] == 'K'))
            return new ClasseurLu([], "Ce fichier n'est pas un classeur Excel (.xlsx) : utilisez le modèle téléchargé depuis GénieSchool.");
        try
        {
            using var zip = new ZipArchive(new MemoryStream(contenu), ZipArchiveMode.Read);
            var partagees = ChainesPartagees(zip);
            var styles = FormatsDates(zip);
            var feuilles = Feuilles(zip).Where(f => zip.GetEntry(f.Chemin) is not null)
                .Select(f => new FeuilleLue(f.Nom, LireFeuille(zip.GetEntry(f.Chemin)!, partagees, styles))).ToList();
            return new ClasseurLu(feuilles, null);
        }
        catch (Exception ex) when (ex is InvalidDataException or XmlException or IOException)
        {
            return new ClasseurLu([], MessageAbime);
        }
    }

    private static List<string> ChainesPartagees(ZipArchive zip)
    {
        var partagees = new List<string>();
        if (zip.GetEntry("xl/sharedStrings.xml") is { } ss)
            using (var r = Ouvrir(ss))
                while (r.ReadToFollowing("si", NsMain)) partagees.Add(TexteDe(r));
        return partagees;
    }

    private static List<string[]> LireFeuille(ZipArchiveEntry feuille, List<string> partagees, HashSet<int> styles)
    {
        var lignes = new List<string[]>();
        using var x = Ouvrir(feuille);
        while (x.ReadToFollowing("row", NsMain))
        {
            var cellules = new SortedDictionary<int, string>();
            using var ligne = x.ReadSubtree();
            ligne.Read();
            while (ligne.ReadToFollowing("c", NsMain))
            {
                var reference = ligne.GetAttribute("r");
                var type = ligne.GetAttribute("t");
                var style = int.TryParse(ligne.GetAttribute("s"), out var s) ? s : -1;
                var colonne = reference is null ? (cellules.Count == 0 ? 0 : cellules.Keys.Max() + 1) : IndexColonne(reference);
                string? valeur = null;
                using (var cel = ligne.ReadSubtree())
                {
                    cel.Read();
                    while (cel.Read())
                    {
                        if (cel.NodeType != XmlNodeType.Element) continue;
                        if (cel.LocalName == "v") valeur = cel.ReadElementContentAsString();
                        else if (cel.LocalName == "is") valeur = TexteDe(cel);
                    }
                }
                if (valeur is null) continue;
                if (type == "s" && int.TryParse(valeur, out var idx)) valeur = idx >= 0 && idx < partagees.Count ? partagees[idx] : "";
                else if (type is null or "n" && styles.Contains(style) && double.TryParse(valeur, NumberStyles.Float, CultureInfo.InvariantCulture, out var serie) && serie is > 0 and < 2958466)
                    valeur = DateTime.FromOADate(serie).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                if (colonne < 200) cellules[colonne] = valeur;
            }
            if (cellules.Count == 0) { lignes.Add([]); continue; }
            var tableau = new string[cellules.Keys.Max() + 1];
            for (var i = 0; i < tableau.Length; i++) tableau[i] = cellules.TryGetValue(i, out var v) ? v : "";
            lignes.Add(tableau);
            if (lignes.Count > NombreMaxLignes + 50) break;
        }
        return lignes;
    }

    private static XmlReader Ouvrir(ZipArchiveEntry entree) => XmlReader.Create(entree.Open(), new XmlReaderSettings
    {
        DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreWhitespace = false, MaxCharactersInDocument = TailleMaxDecompressee,
    });

    /// <summary>Texte d'un &lt;si&gt; ou &lt;is&gt; : concatène les &lt;t&gt;, en sautant les annotations phonétiques.</summary>
    private static string TexteDe(XmlReader r)
    {
        var sb = new StringBuilder();
        using var sous = r.ReadSubtree();
        var profondeurPhonetique = -1;
        while (sous.Read())
        {
            if (sous.NodeType == XmlNodeType.Element && sous.LocalName == "rPh" && !sous.IsEmptyElement) profondeurPhonetique = sous.Depth;
            else if (sous.NodeType == XmlNodeType.EndElement && sous.Depth == profondeurPhonetique) profondeurPhonetique = -1;
            else if (profondeurPhonetique < 0 && sous.NodeType == XmlNodeType.Element && sous.LocalName == "t" && !sous.IsEmptyElement)
                sb.Append(sous.ReadElementContentAsString());
        }
        return sb.ToString();
    }

    /// <summary>(nom, chemin) de chaque feuille, dans l'ordre du classeur, via workbook.xml et ses relations.</summary>
    private static List<(string Nom, string Chemin)> Feuilles(ZipArchive zip)
    {
        var declarees = new List<(string Nom, string Rid)>();
        if (zip.GetEntry("xl/workbook.xml") is { } wb)
            using (var r = Ouvrir(wb))
                while (r.ReadToFollowing("sheet", NsMain))
                    if (r.GetAttribute("id", NsRel) is { } rid) declarees.Add((r.GetAttribute("name") ?? "", rid));
        var cibles = new Dictionary<string, string>();
        if (zip.GetEntry("xl/_rels/workbook.xml.rels") is { } rels)
            using (var r = Ouvrir(rels))
                while (r.ReadToFollowing("Relationship"))
                    if (r.GetAttribute("Id") is { } id && r.GetAttribute("Target") is { } cible)
                        cibles[id] = cible.StartsWith('/') ? cible.TrimStart('/') : "xl/" + cible;
        var feuilles = declarees.Where(d => cibles.ContainsKey(d.Rid)).Select(d => (d.Nom, cibles[d.Rid])).ToList();
        if (feuilles.Count == 0 && zip.GetEntry("xl/worksheets/sheet1.xml") is not null) feuilles.Add(("", "xl/worksheets/sheet1.xml"));
        return feuilles;
    }

    /// <summary>Index des styles de cellule qui sont des dates (formats intégrés 14-22, 45-47, ou un format perso avec j/d, m, a/y).</summary>
    private static HashSet<int> FormatsDates(ZipArchive zip)
    {
        var resultat = new HashSet<int>();
        if (zip.GetEntry("xl/styles.xml") is not { } st) return resultat;
        var persos = new HashSet<int>();
        var xfs = new List<int>();
        using var r = Ouvrir(st);
        var dansCellXfs = false;
        while (r.Read())
        {
            if (r.NodeType == XmlNodeType.Element && r.LocalName == "numFmt" && int.TryParse(r.GetAttribute("numFmtId"), out var id))
            {
                var code = (r.GetAttribute("formatCode") ?? "").ToLowerInvariant();
                if ((code.Contains('d') || code.Contains('j')) && code.Contains('m') && (code.Contains('y') || code.Contains('a'))) persos.Add(id);
            }
            else if (r.NodeType == XmlNodeType.Element && r.LocalName == "cellXfs") dansCellXfs = !r.IsEmptyElement;
            else if (r.NodeType == XmlNodeType.EndElement && r.LocalName == "cellXfs") dansCellXfs = false;
            else if (dansCellXfs && r.NodeType == XmlNodeType.Element && r.LocalName == "xf")
                xfs.Add(int.TryParse(r.GetAttribute("numFmtId"), out var f) ? f : 0);
        }
        for (var i = 0; i < xfs.Count; i++)
            if (xfs[i] is >= 14 and <= 22 or >= 45 and <= 47 || persos.Contains(xfs[i])) resultat.Add(i);
        return resultat;
    }

    private static int IndexColonne(string reference)
    {
        var index = 0;
        foreach (var c in reference)
        {
            if (!char.IsLetter(c)) break;
            index = index * 26 + (char.ToUpperInvariant(c) - 'A' + 1);
        }
        return index - 1;
    }
}
