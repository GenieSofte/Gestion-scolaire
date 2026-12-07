using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security;
using System.Text;
using GenieSoft.Client.ViewModels.Documents;
using SkiaSharp;
using P = GenieSoft.Client.ViewModels.Statistiques.GenerateurPdfStatistiques;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>Travail 21c : la vue d'ensemble d'une matière telle que l'écran la montre (notes, moyennes du moteur, synthèse par évaluation),
/// prête à être écrite en PDF ou en Excel.</summary>
public sealed record ExportVueEnsembleNotes(
    string Titre, string SousTitre, IReadOnlyList<string> Evaluations, IReadOnlyList<LigneVueEnsemble> Lignes,
    IReadOnlyList<StatistiqueEvaluation> Statistiques, string MoyenneClasse, DateTime EditeLe)
{
    public static readonly string[] LibellesSynthese = ["Moyenne", "Plus forte", "Plus faible", "Notes ≥ 10/20"];

    public string NomFichier(string extension) => ExportDocuments.NommerFichier($"notes {SousTitre} {EditeLe:yyyy-MM-dd}", extension);

    /// <summary>Le tableau à plat, titres compris : la même grille sert au PDF et à l'Excel. Une note qui ne compte pas est entre parenthèses.</summary>
    public List<string[]> Tableau()
    {
        string[] titres = ["Élève", .. Evaluations, "Moy. provisoire", "Moy. officielle"];
        var t = new List<string[]> { titres };
        t.AddRange(Lignes.Select(l => (string[])[l.Nom, .. l.Cellules.Select(c => c.NeComptePas ? $"({c.Texte})" : c.Texte), l.MoyenneProvisoire, l.MoyenneOfficielle]));
        for (var i = 0; i < LibellesSynthese.Length; i++)
        {
            var k = i;
            t.Add([LibellesSynthese[i], .. Statistiques.Select(s => k switch { 0 => s.Moyenne, 1 => s.PlusForte, 2 => s.PlusFaible, _ => s.Reussite }), "", ""]);
        }

        return t;
    }

    /// <summary>Classeur Excel minimal (une feuille ; les nombres restent des nombres) : s'ouvre dans Excel et LibreOffice.</summary>
    public void EcrireExcel(Stream sortie)
    {
        var lignes = Tableau();
        var feuille = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");
        void Ligne(int n, IEnumerable<string> cellules)
        {
            feuille.Append($"<row r=\"{n}\">");
            var col = 0;
            foreach (var texte in cellules)
            {
                var reference = $"{ImportNotes.ModeleImportNotes.Col(col++)}{n}";
                feuille.Append(decimal.TryParse(texte, NumberStyles.Number, CultureInfo.GetCultureInfo("fr-FR"), out var nombre)
                    ? $"<c r=\"{reference}\"><v>{nombre.ToString(CultureInfo.InvariantCulture)}</v></c>"
                    : $"<c r=\"{reference}\" t=\"inlineStr\"><is><t>{SecurityElement.Escape(texte)}</t></is></c>");
            }

            feuille.Append("</row>");
        }

        Ligne(1, [Titre]);
        Ligne(2, [SousTitre]);
        for (var i = 0; i < lignes.Count; i++)
        {
            Ligne(i + 4, lignes[i]);
        }

        feuille.Append("</sheetData></worksheet>");

        using var zip = new ZipArchive(sortie, ZipArchiveMode.Create, leaveOpen: true);
        void Entree(string nom, string contenu)
        {
            using var w = new StreamWriter(zip.CreateEntry(nom).Open(), new UTF8Encoding(false));
            w.Write(contenu);
        }

        Entree("[Content_Types].xml", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/></Types>");
        Entree("_rels/.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
        Entree("xl/workbook.xml", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"Notes\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
        Entree("xl/_rels/workbook.xml.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/></Relationships>");
        Entree("xl/worksheets/sheet1.xml", feuille.ToString());
    }

    /// <summary>PDF A4 paysage : titres de colonnes répétés sur chaque page, synthèse teintée en fin de tableau, « Page n / N ».</summary>
    public void EcrirePdf(Stream sortie)
    {
        const float W = 842f, H = 595f, M = 32f, HL = 18f;
        var encre = SKColor.Parse("#12211B");
        var muted = SKColor.Parse("#5A6B62");
        var teinte = SKColor.Parse("#EAF2ED");
        var lignes = Tableau();
        var titres = lignes[0];
        var corps = lignes.Skip(1).ToList();
        const float largeurNom = 150f;
        var largeurCol = Math.Min(70f, (W - 2 * M - largeurNom) / (titres.Length - 1));
        var parPage = (int)((H - 2 * M - 60f - HL) / HL);
        var pages = Math.Max(1, (int)Math.Ceiling(corps.Count / (double)parPage));
        var premiereSynthese = Lignes.Count;

        using var polices = new P.Polices();
        using var pdf = SKDocument.CreatePdf(sortie, new SKDocumentPdfMetadata { Title = $"{Titre} — {SousTitre}", Creator = "GénieSchool", Producer = "GénieSchool", Creation = EditeLe, Modified = EditeLe });
        for (var p = 0; p < pages; p++)
        {
            var c = pdf.BeginPage(W, H);
            using (var fond = new SKPaint { Color = SKColors.White }) c.DrawRect(0, 0, W, H, fond);
            P.Texte(c, Titre, M, M + 14, polices.Bold, 14f, encre);
            P.Texte(c, SousTitre, M, M + 32, polices.Regular, 9.5f, muted);
            var y = M + 60f;
            P.Remplir(c, new SKRect(M, y - 12, W - M, y + HL - 12), teinte);
            Ligne(c, titres, y, polices.SemiBold);
            y += HL;
            for (var i = p * parPage; i < Math.Min(corps.Count, (p + 1) * parPage); i++)
            {
                if (i >= premiereSynthese)
                {
                    P.Remplir(c, new SKRect(M, y - 12, W - M, y + HL - 12), teinte);
                }

                Ligne(c, corps[i], y, i >= premiereSynthese ? polices.Medium : polices.Regular);
                y += HL;
            }

            P.Texte(c, $"Édité le {EditeLe:dd/MM/yyyy à HH:mm} · Moyenne de la classe : {MoyenneClasse}", M, H - 20, polices.Regular, 8f, muted);
            P.Texte(c, $"Page {p + 1} / {pages}", W - M, H - 20, polices.Regular, 8f, muted, SKTextAlign.Right);
            pdf.EndPage();
        }

        pdf.Close();

        void Ligne(SKCanvas c, string[] cellules, float y, SKTypeface police)
        {
            P.Texte(c, cellules[0], M + 4, y, police, 8.5f, encre, SKTextAlign.Left, largeurNom - 8);
            for (var k = 1; k < cellules.Length; k++)
            {
                var x = M + largeurNom + (k - 1) * largeurCol + largeurCol / 2;
                P.Texte(c, cellules[k], x, y, police, 8.5f, encre, SKTextAlign.Center, largeurCol - 4);
            }
        }
    }
}
