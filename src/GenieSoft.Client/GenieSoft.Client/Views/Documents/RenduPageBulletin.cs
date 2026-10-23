using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Skia.Helpers;
using GenieSoft.Client.ViewModels.Documents;
using SkiaSharp;

namespace GenieSoft.Client.Views.Documents;

/// <summary>
/// Dessine la page A4 d'un bulletin (<see cref="DocumentBulletinView"/> ou <see cref="DocumentBulletinProView"/>) hors de l'écran, pour les exports (RAPPORT.md §117).
/// La page est posée dans un hôte de 0 × 0 px rogné, attaché à la fenêtre : thème, police et ressources s'y appliquent comme
/// à l'écran, mais rien n'apparaît. Elle est mise en page puis enregistrée en dessin vectoriel Skia (texte et traits gardent
/// leur netteté à toute échelle), et retirée de l'hôte. Public : aucun InternalsVisibleTo n'existe vers les tests.
/// </summary>
public static class RenduPageBulletin
{
    /// <summary>Pose la page de <paramref name="document"/> dans <paramref name="hote"/>, l'enregistre, puis passe la vue et
    /// son dessin à <paramref name="utiliser"/> avant de la retirer.</summary>
    public static Task<T> AvecPageAsync<T>(Panel hote, DocumentBulletin document, Func<UserControl, SKPicture, T> utiliser) =>
        AvecPageAsync(hote, CreerPage(document), utiliser);

    /// <summary>La page de l'écran d'un bulletin : la maquette est celle du modèle de bulletin, « Collège / lycée » ou « Formation
    /// professionnelle » (RAPPORT.md §119).</summary>
    public static UserControl CreerPage(DocumentBulletin document) => document.EstProfessionnel
        ? new DocumentBulletinProView { DataContext = document }
        : new DocumentBulletinView { DataContext = document };

    /// <summary>Même chose pour toute autre page de document (reçu, certificat de scolarité : RAPPORT.md §124) : le moteur d'export
    /// du bulletin sert à tous les documents, seule la page change.</summary>
    public static async Task<T> AvecPageAsync<T>(Panel hote, UserControl page, Func<UserControl, SKPicture, T> utiliser)
    {
        hote.Children.Add(page);
        try
        {
            hote.UpdateLayout();
            var taille = page.Bounds.Size;
            using var enregistreur = new SKPictureRecorder();
            var toile = enregistreur.BeginRecording(new SKRect(0, 0, (float)taille.Width, (float)taille.Height));

            // Avalonia pose ses propres matrices sur la toile : on enregistre à l'échelle 1 (px), l'échelle du papier ne
            // s'applique qu'en rejouant le dessin.
            await DrawingContextHelper.RenderAsync(toile, page, new Rect(taille), new Vector(96, 96));
            using var dessin = enregistreur.EndRecording();
            return utiliser(page, dessin);
        }
        finally
        {
            hote.Children.Remove(page);
        }
    }

    /// <summary>Une zone de la page (par son nom dans DocumentBulletinView) en PNG, à <paramref name="facteur"/> fois la
    /// résolution de l'écran ; null si la zone est absente ou masquée.</summary>
    public static byte[]? ZoneEnPng(UserControl page, SKPicture dessin, string nomZone, int facteur = 4)
    {
        var zone = page.FindControl<Control>(nomZone);
        if (zone is null || !zone.IsEffectivelyVisible || zone.Bounds.Width <= 0 || zone.Bounds.Height <= 0
            || zone.TranslatePoint(new Point(0, 0), page) is not { } origine)
        {
            return null;
        }

        var info = new SKImageInfo(
            (int)Math.Ceiling(zone.Bounds.Width * facteur), (int)Math.Ceiling(zone.Bounds.Height * facteur), SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        var toile = surface.Canvas;
        toile.Clear(SKColors.White);
        toile.Scale(facteur);
        toile.Translate((float)-origine.X, (float)-origine.Y);
        toile.DrawPicture(dessin);
        using var image = surface.Snapshot();
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }
}
