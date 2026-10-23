using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using GenieSoft.Client.ViewModels.Documents;

namespace GenieSoft.Client.Views.Documents;

/// <summary>Tout ce qu'il faut pour écrire un export, quel que soit le document (bulletins d'une classe, reçu de paiement, certificat de scolarité :
/// RAPPORT.md §124) : ses pages (une fabrique par page de l'écran, pour le PDF), la façon d'écrire son Word, son nom de fichier et ses messages.
/// <see cref="EnregistrementExportBulletins"/> n'a ainsi qu'un seul chemin d'écriture, celui du bulletin, pour les trois documents.</summary>
internal sealed record PlanExport(
    FormatExportBulletin Format,
    string NomFichier,
    string Extension,
    string Titre,
    IReadOnlyList<Func<UserControl>> Pages,
    Func<Panel, Stream, Task> EcrireWord,
    Func<string, string> MessageConfirmation,
    Func<string> MessageImpression)
{
    public int NombrePages => Pages.Count;

    public static PlanExport Depuis(ExportBulletins export) => new(
        export.Format, export.NomFichier, export.Extension, export.Titre,
        [.. export.Pages.Select(page => (Func<UserControl>)(() => RenduPageBulletin.CreerPage(page)))],
        async (hote, sortie) =>
        {
            // Le logo et le cachet de la première page servent à tous les bulletins : même école.
            var images = await RenduPageBulletin.AvecPageAsync(hote, export.Pages[0], ImagesDe);
            GenerateurWordBulletins.Ecrire(export.Pages, sortie, export.Titre, images);
        },
        export.MessageConfirmation,
        export.MessageImpression);

    public static PlanExport Depuis(ExportDocument export) => export switch
    {
        ExportRecu recu => Creer(
            export,
            () => new DocumentRecuView { DataContext = recu.Document },
            (sortie, images) => GenerateurWordBulletins.EcrireRecu(recu.Document, sortie, recu.Titre, images)),
        ExportCertificat certificat => Creer(
            export,
            () => new DocumentCertificatView { DataContext = certificat.Document },
            (sortie, images) => GenerateurWordBulletins.EcrireCertificat(certificat.Document, sortie, certificat.Titre, images)),
        _ => throw new ArgumentOutOfRangeException(nameof(export), export, "Document inconnu."),
    };

    /// <summary>Un document d'une seule page : le PDF est cette page ; le Word reprend le logo et le cachet dessinés sur elle.</summary>
    private static PlanExport Creer(ExportDocument export, Func<UserControl> page, Action<Stream, ImagesBulletinWord> ecrireWord) => new(
        export.Format, export.NomFichier, export.Extension, export.Titre,
        [page],
        async (hote, sortie) => ecrireWord(sortie, await RenduPageBulletin.AvecPageAsync(hote, page(), ImagesDe)),
        export.MessageConfirmation,
        export.MessageImpression);

    /// <summary>Le logo et le cachet de la page, en PNG : Word ne sait pas les dessiner seul.</summary>
    private static ImagesBulletinWord ImagesDe(UserControl page, SkiaSharp.SKPicture dessin) => new(
        RenduPageBulletin.ZoneEnPng(page, dessin, "ZoneLogo"),
        RenduPageBulletin.ZoneEnPng(page, dessin, "ZoneCachet"));
}
