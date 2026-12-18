using System;
using System.Buffers.Binary;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using System.Linq;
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

    /// <summary>La page papier d'un bulletin (export, impression) : la maquette est celle du modèle de bulletin, « Collège / lycée » ou
    /// « Formation professionnelle » (RAPPORT.md §119). La classe « papier » retire les repères de l'écran, comme le cercle
    /// « CACHET de l'établissement » (RAPPORT.md §238).</summary>
    public static UserControl CreerPage(DocumentBulletin document)
    {
        UserControl page = document.EstProfessionnel
            ? new DocumentBulletinProView { DataContext = document }
            : new DocumentBulletinView { DataContext = document };
        page.Classes.Add("papier");
        return page;
    }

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

    /// <summary>La page entière en PNG à <paramref name="ppp"/> points par pouce (la carte scolaire à 300 ppp : 1 011 × 638 px, RAPPORT.md §127.6-G).
    /// La résolution est inscrite dans le fichier (bloc pHYs) : imprimée à 100 %, l'image garde la taille réelle du document. Ce qui déborde des
    /// coins arrondis reste transparent.</summary>
    public static byte[] PageEnPng(UserControl page, SKPicture dessin, int ppp = 300)
    {
        var facteur = ppp / 96f;
        var info = new SKImageInfo(
            (int)Math.Round(page.Bounds.Width * facteur), (int)Math.Round(page.Bounds.Height * facteur), SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        var toile = surface.Canvas;
        toile.Clear(SKColors.Transparent);
        toile.Scale(facteur);
        toile.DrawPicture(dessin);
        using var image = surface.Snapshot();
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        return AvecResolution(png.ToArray(), ppp);
    }

    /// <summary>Insère le bloc pHYs (pixels par mètre) juste après l'en-tête IHDR d'un PNG.</summary>
    private static byte[] AvecResolution(byte[] png, int ppp)
    {
        const int finIhdr = 8 + 4 + 4 + 13 + 4; // signature, longueur, type, données et CRC de l'en-tête
        var parMetre = (uint)Math.Round(ppp / 0.0254);
        var bloc = new byte[4 + 4 + 9 + 4];
        BinaryPrimitives.WriteUInt32BigEndian(bloc, 9);
        "pHYs"u8.CopyTo(bloc.AsSpan(4));
        BinaryPrimitives.WriteUInt32BigEndian(bloc.AsSpan(8), parMetre);
        BinaryPrimitives.WriteUInt32BigEndian(bloc.AsSpan(12), parMetre);
        bloc[16] = 1; // unité : le mètre
        BinaryPrimitives.WriteUInt32BigEndian(bloc.AsSpan(17), Crc32(bloc.AsSpan(4, 13)));
        return [.. png.AsSpan(0, finIhdr), .. bloc, .. png.AsSpan(finIhdr)];
    }

    /// <summary>CRC-32 du format PNG (polynôme 0xEDB88320).</summary>
    private static uint Crc32(ReadOnlySpan<byte> donnees)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var octet in donnees)
        {
            crc ^= octet;
            for (var i = 0; i < 8; i++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
        }

        return ~crc;
    }

    /// <summary>Une zone de la page (par son nom dans DocumentBulletinView) en PNG, à <paramref name="facteur"/> fois la
    /// résolution de l'écran ; null si la zone est absente, masquée ou toute blanche.</summary>
    public static byte[]? ZoneEnPng(UserControl page, SKPicture dessin, string nomZone, int facteur = 4)
    {
        // Une zone placée dans un modèle (le reçu en deux exemplaires) n'est pas dans la portée de noms de la page : la première trouvée suffit.
        var zone = page.FindControl<Control>(nomZone)
            ?? page.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Name == nomZone);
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

        // Rien de dessiné (bulletin sans cachet : le cercle de repère n'est pas sur le papier, RAPPORT.md §238) : pas d'image vide dans le Word.
        using (var pixels = image.PeekPixels())
        {
            if (pixels is not null && !pixels.GetPixelSpan().ContainsAnyExcept((byte)255)) return null;
        }

        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }
}
