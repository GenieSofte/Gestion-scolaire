using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.LogicalTree;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.Documents;

namespace GenieSoft.Client.Views.Documents;

/// <summary>
/// Enregistre un export de bulletins (RAPPORT.md §117), pour les écrans « Bulletin » et « Notes &amp; bulletins » : sélecteur
/// de fichiers du système (dépendance de plateforme, donc dans le code-behind comme les autres exports, jamais dans le
/// ViewModel), puis écriture du PDF ou du Word. Le fichier est produit en mémoire avant d'être écrit : un échec ne laisse
/// jamais un fichier à moitié écrit. L'écran suit l'avancement et le résultat par <see cref="ISuiviExportBulletins"/>.
/// </summary>
internal static class EnregistrementExportBulletins
{
    public static async Task EnregistrerAsync(Control vue, Panel hote, ExportBulletins export, ISuiviExportBulletins suivi)
    {
        var topLevel = TopLevel.GetTopLevel(vue);
        if (topLevel is null) return;

        try
        {
            var pdf = export.Format == FormatExportBulletin.Pdf;
            var fichier = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = pdf ? "Exporter en PDF" : "Exporter en Word",
                SuggestedFileName = export.NomFichier,
                DefaultExtension = export.Extension,
                ShowOverwritePrompt = true,
                FileTypeChoices =
                [
                    pdf
                        ? new FilePickerFileType("Document PDF")
                        {
                            Patterns = ["*.pdf"], MimeTypes = ["application/pdf"], AppleUniformTypeIdentifiers = ["com.adobe.pdf"],
                        }
                        : new FilePickerFileType("Document Word")
                        {
                            Patterns = ["*.docx"],
                            MimeTypes = ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"],
                            AppleUniformTypeIdentifiers = ["org.openxmlformats.wordprocessingml.document"],
                        },
                ],
            });
            if (fichier is null) return; // Annulation du sélecteur : pas une erreur.

            using var contenu = new MemoryStream();
            if (pdf)
            {
                var total = export.Pages.Count;
                suivi.SignalerAvancement(AvancementPdf(0, total));
                await GenerateurPdfBulletins.EcrireAsync(hote, export.Pages, contenu, export.Titre,
                    faites => suivi.SignalerAvancement(AvancementPdf(faites, total)));
            }
            else
            {
                suivi.SignalerAvancement("Création du document Word…");
                var images = await RenduPageBulletin.AvecPageAsync(hote, export.Pages[0], (page, dessin) => new ImagesBulletinWord(
                    RenduPageBulletin.ZoneEnPng(page, dessin, "ZoneLogo"),
                    RenduPageBulletin.ZoneEnPng(page, dessin, "ZoneCachet")));
                GenerateurWordBulletins.Ecrire(export.Pages, contenu, export.Titre, images);
            }

            await using (var flux = await fichier.OpenWriteAsync())
            {
                if (flux.CanSeek) flux.SetLength(0); // Un fichier remplacé ne garde rien de l'ancien.
                contenu.Position = 0;
                await contenu.CopyToAsync(flux);
            }

            suivi.ConfirmerExport(export.MessageConfirmation(fichier.Name));
        }
        catch (Exception ex)
        {
            // Disque plein, fichier ouvert ailleurs, dossier protégé… : jamais une exception non observée sur le fil de l'écran.
            suivi.SignalerEchecExport(ex switch
            {
                UnauthorizedAccessException =>
                    "Ce dossier est protégé en écriture : choisissez un autre emplacement (Documents, Bureau…) et réessayez.",
                IOException =>
                    "Le fichier n'a pas pu être enregistré. Vérifiez qu'il n'est pas ouvert dans un autre programme (Word, lecteur PDF) "
                    + "et qu'il reste de la place sur le disque, puis réessayez.",
                _ => "L'export n'a pas abouti. Réessayez ; si le problème continue, redémarrez l'application.",
            });
        }
        finally
        {
            suivi.SignalerAvancement(null);
        }
    }

    /// <summary>Referme le menu « Exporter » d'où vient le clic, avant d'ouvrir le sélecteur de fichiers.</summary>
    public static void FermerMenu(object? element)
    {
        if (element is not ILogical logique || logique.FindLogicalAncestorOfType<Popup>() is not { } popup) return;
        if (popup.PlacementTarget is Button { Flyout: { } menu }) menu.Hide();
        else popup.Close();
    }

    private static string AvancementPdf(int faites, int total) => total == 1
        ? "Création du PDF…"
        : $"Création du PDF : {faites} page{(faites > 1 ? "s" : string.Empty)} sur {total}…";
}
