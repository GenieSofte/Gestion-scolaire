using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using GenieSoft.Client.ViewModels.Documents;
using SkiaSharp;

namespace GenieSoft.Client.Views.Documents;

/// <summary>
/// Écrit des bulletins en PDF (RAPPORT.md §117) : chaque page PDF est la page A4 de l'écran (<see cref="DocumentBulletinView"/>),
/// dessinée en vectoriel par Skia, une page par élève dans l'ordre reçu. L'aperçu à l'écran et le PDF sont donc le même
/// document (§114). Une page plus haute qu'une feuille (beaucoup de matières) est réduite pour tenir sur la feuille.
/// </summary>
public static class GenerateurPdfBulletins
{
    /// <summary>Écrit le PDF dans <paramref name="sortie"/>. <paramref name="hote"/> : panneau attaché à la fenêtre, où chaque
    /// page est mise en page le temps de son dessin. <paramref name="pageEcrite"/> reçoit le nombre de pages déjà écrites.</summary>
    public static Task EcrireAsync(
        Panel hote, IReadOnlyList<DocumentBulletin> pages, Stream sortie, string titre, Action<int>? pageEcrite = null) =>
        EcrirePagesAsync(hote, [.. pages.Select(p => (Func<UserControl>)(() => RenduPageBulletin.CreerPage(p)))], sortie, titre, pageEcrite);

    /// <summary>Le même PDF pour n'importe quelles pages (reçu, certificat de scolarité : RAPPORT.md §124) : chaque fabrique crée la page
    /// de l'écran au moment de la dessiner. Une page plus basse qu'une feuille (un reçu) reste en haut de la feuille.
    /// <paramref name="format"/> : la feuille, A4 par défaut ; la carte scolaire a la sienne (CR80, RAPPORT.md §127.6-G).</summary>
    public static async Task EcrirePagesAsync(
        Panel hote, IReadOnlyList<Func<UserControl>> pages, Stream sortie, string titre, Action<int>? pageEcrite = null,
        FormatPagePdf? format = null)
    {
        var feuille = format ?? FormatPagePdf.A4;
        var maintenant = DateTime.Now;
        using var pdf = SKDocument.CreatePdf(sortie, new SKDocumentPdfMetadata
        {
            Title = titre,
            Creator = "GenieSoft",
            Producer = "GenieSoft",
            Creation = maintenant,
            Modified = maintenant,
        });

        for (var i = 0; i < pages.Count; i++)
        {
            await RenduPageBulletin.AvecPageAsync(hote, pages[i](), (page, dessin) =>
            {
                var largeur = (float)page.Bounds.Width;
                var hauteur = (float)page.Bounds.Height;
                var echelle = Math.Min(feuille.Largeur / largeur, feuille.Hauteur / hauteur);
                var toile = pdf.BeginPage(feuille.Largeur, feuille.Hauteur);
                toile.Translate((feuille.Largeur - largeur * echelle) / 2, 0);
                toile.Scale(echelle);
                toile.DrawPicture(dessin);
                pdf.EndPage();
                return true;
            });

            pageEcrite?.Invoke(i + 1);

            // Laisse l'écran respirer entre deux pages : l'avancement s'affiche, la fenêtre reste réactive.
            await Dispatcher.UIThread.InvokeAsync(static () => { }, DispatcherPriority.Background);
        }

        pdf.Close();
    }
}

/// <summary>Une feuille du PDF, en points (1/72 de pouce).</summary>
public sealed record FormatPagePdf(float Largeur, float Hauteur)
{
    /// <summary>A4 (210 × 297 mm), arrondi au point comme Skia l'écrit dans le fichier.</summary>
    public static readonly FormatPagePdf A4 = new(595f, 842f);

    /// <summary>Carte CR80 (85,6 × 54 mm, ISO/IEC 7810 ID-1, soit 242,6 × 153,1 pt). Skia arrondit la feuille au point : 243 × 153 pt ; la carte y
    /// est dessinée à 0,7497 pt par px, 0,04 mm plus petite que le format, ce qui ne se voit pas à l'impression.</summary>
    public static readonly FormatPagePdf CarteCR80 = new(243f, 153f);
}
