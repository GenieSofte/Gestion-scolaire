using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using GenieSoft.Client.ViewModels.Documents;

namespace GenieSoft.Client.Views.Documents;

/// <summary>Tout ce qu'il faut pour écrire un export, quel que soit le document (bulletins d'une classe, reçu de paiement, certificat de scolarité :
/// RAPPORT.md §124) : ses pages (une fabrique par page de l'écran, pour le PDF), la façon d'écrire son Word, son nom de fichier et ses messages.
/// <see cref="EnregistrementExportBulletins"/> n'a ainsi qu'un seul chemin d'écriture, celui du bulletin, pour les trois documents.</summary>
public sealed record PlanExport(
    FormatExportBulletin Format,
    string NomFichier,
    string Extension,
    string Titre,
    IReadOnlyList<Func<UserControl>> Pages,
    Func<Panel, Stream, Task> EcrireWord,
    Func<string, string> MessageConfirmation,
    Func<string> MessageImpression,
    FormatPagePdf? FormatPage = null,
    Func<Panel, Stream, Action<string>, Task>? EcrireImage = null)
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
        ExportCarteScolaire carte => CreerCarte(carte),
        _ => throw new ArgumentOutOfRangeException(nameof(export), export, "Document inconnu."),
    };

    /// <summary>La carte scolaire (RAPPORT.md §127.6-G) : un PDF au format de la carte (CR80) ou une image PNG à 300 ppp, le même dessin ; pas de
    /// Word.</summary>
    private static PlanExport CreerCarte(ExportCarteScolaire export)
    {
        UserControl Page() => new DocumentCarteScolaireView { DataContext = export.Document };
        return new PlanExport(
            export.Format, export.NomFichier, export.Extension, export.Titre,
            [Page],
            (_, _) => throw new NotSupportedException("La carte scolaire ne s'exporte pas en Word."),
            export.MessageConfirmation,
            export.MessageImpression,
            FormatPagePdf.CarteCR80,
            async (hote, sortie, _) => await sortie.WriteAsync(await RenduPageBulletin.AvecPageAsync(hote, Page(), (page, dessin) =>
                RenduPageBulletin.PageEnPng(page, dessin))));
    }

    /// <summary>Les cartes d'une classe ou d'une sélection (RAPPORT.md §127.6-C, lot 3) : un PDF d'une carte par page (CR80) ou de planches A4 de dix
    /// cartes avec traits de coupe, ou les images PNG à 300 ppp dans un ZIP, chacune sous le nom de fichier de sa carte.</summary>
    public static PlanExport Depuis(ExportCartesScolaires export)
    {
        var planches = export.Planches;
        IReadOnlyList<Func<UserControl>> pages = export.Disposition == DispositionCartes.PlancheA4
            ? [.. planches.Select((planche, i) => (Func<UserControl>)(() => new PlancheCartesView(
                planche, planche[0].NomEcole, $" · {export.Groupe} · feuille {i + 1} sur {planches.Count}")))]
            : [.. export.Cartes.Select(carte => (Func<UserControl>)(() => new DocumentCarteScolaireView { DataContext = carte }))];
        return new PlanExport(
            export.Format, export.NomFichier, export.Extension, export.Titre,
            pages,
            (_, _) => throw new NotSupportedException("La carte scolaire ne s'exporte pas en Word."),
            export.MessageConfirmation,
            export.MessageImpression,
            export.Disposition == DispositionCartes.PlancheA4 ? FormatPagePdf.A4 : FormatPagePdf.CarteCR80,
            (hote, sortie, avancement) => EcrireArchiveAsync(hote, sortie, export.Cartes, avancement));
    }

    private static async Task EcrireArchiveAsync(Panel hote, Stream sortie, IReadOnlyList<DocumentCarteScolaire> cartes, Action<string> avancement)
    {
        using var zip = new ZipArchive(sortie, ZipArchiveMode.Create, leaveOpen: true);
        var noms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < cartes.Count; i++)
        {
            avancement($"Création des images : {i} sur {cartes.Count}…");
            var png = await RenduPageBulletin.AvecPageAsync(hote, new DocumentCarteScolaireView { DataContext = cartes[i] }, (page, dessin) =>
                RenduPageBulletin.PageEnPng(page, dessin));
            var entree = zip.CreateEntry(NomUnique(noms, ConstructeurCarteScolaire.NomFichier(cartes[i], "png")), CompressionLevel.Optimal);
            await using (var flux = entree.Open())
            {
                await flux.WriteAsync(png);
            }

            // Laisse l'écran respirer entre deux cartes : l'avancement s'affiche, la fenêtre reste réactive.
            await Dispatcher.UIThread.InvokeAsync(static () => { }, DispatcherPriority.Background);
        }

        avancement($"Création des images : {cartes.Count} sur {cartes.Count}…");
    }

    /// <summary>« carte-….png », puis « carte-…-2.png » si le même nom revient (deux cartes du même élève).</summary>
    private static string NomUnique(HashSet<string> noms, string nom)
    {
        var candidat = nom;
        for (var n = 2; !noms.Add(candidat); n++) candidat = $"{Path.GetFileNameWithoutExtension(nom)}-{n}{Path.GetExtension(nom)}";
        return candidat;
    }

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
