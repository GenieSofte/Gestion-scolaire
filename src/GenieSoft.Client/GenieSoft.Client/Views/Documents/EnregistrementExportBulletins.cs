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
/// Enregistre ou imprime un export (RAPPORT.md §117, §122, §124), pour les écrans « Bulletin », « Notes &amp; bulletins », « Reçu », « Certificat » et
/// « Documents » : sélecteur de fichiers du système (dépendance de plateforme, donc dans le code-behind comme les autres exports, jamais dans le
/// ViewModel), puis écriture du PDF ou du Word. Le fichier est produit en mémoire avant d'être écrit : un échec ne laisse jamais un fichier à moitié
/// écrit. L'écran suit l'avancement et le résultat par <see cref="ISuiviExportBulletins"/>. Le chemin d'écriture est unique : les bulletins, le reçu et
/// le certificat passent tous par le même moteur (voir <see cref="PlanExport"/>).
/// </summary>
internal static class EnregistrementExportBulletins
{
    public static Task EnregistrerAsync(Control vue, Panel hote, ExportBulletins export, ISuiviExportBulletins suivi) =>
        EnregistrerAsync(vue, hote, PlanExport.Depuis(export), suivi);

    public static Task EnregistrerAsync(Control vue, Panel hote, ExportDocument export, ISuiviExportBulletins suivi) =>
        EnregistrerAsync(vue, hote, PlanExport.Depuis(export), suivi);

    public static Task EnregistrerAsync(Control vue, Panel hote, ExportCartesScolaires export, ISuiviExportBulletins suivi) =>
        EnregistrerAsync(vue, hote, PlanExport.Depuis(export), suivi);

    /// <summary>« Imprimer » (RAPPORT.md §122) : le même PDF que l'export, déposé dans le dossier temporaire puis ouvert dans le lecteur
    /// PDF du système, qui imprime (Ctrl+P). Aucun sélecteur de fichier : rien n'est enregistré à l'endroit de l'utilisateur.</summary>
    public static Task ImprimerAsync(Control vue, Panel hote, ExportBulletins export, ISuiviExportBulletins suivi) =>
        ImprimerAsync(vue, hote, PlanExport.Depuis(export), suivi);

    public static Task ImprimerAsync(Control vue, Panel hote, ExportDocument export, ISuiviExportBulletins suivi) =>
        ImprimerAsync(vue, hote, PlanExport.Depuis(export), suivi);

    public static Task ImprimerAsync(Control vue, Panel hote, ExportCartesScolaires export, ISuiviExportBulletins suivi) =>
        ImprimerAsync(vue, hote, PlanExport.Depuis(export), suivi);

    private static async Task EnregistrerAsync(Control vue, Panel hote, PlanExport plan, ISuiviExportBulletins suivi)
    {
        var topLevel = TopLevel.GetTopLevel(vue);
        if (topLevel is null) return;

        try
        {
            var fichier = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = plan.Format switch
                {
                    FormatExportBulletin.Pdf => "Exporter en PDF",
                    FormatExportBulletin.Image => "Exporter en image",
                    FormatExportBulletin.Archive => "Exporter les images",
                    _ => "Exporter en Word",
                },
                SuggestedFileName = plan.NomFichier,
                DefaultExtension = plan.Extension,
                ShowOverwritePrompt = true,
                FileTypeChoices =
                [
                    plan.Format switch
                    {
                        FormatExportBulletin.Pdf => new FilePickerFileType("Document PDF")
                        {
                            Patterns = ["*.pdf"], MimeTypes = ["application/pdf"], AppleUniformTypeIdentifiers = ["com.adobe.pdf"],
                        },
                        FormatExportBulletin.Image => new FilePickerFileType("Image PNG")
                        {
                            Patterns = ["*.png"], MimeTypes = ["image/png"], AppleUniformTypeIdentifiers = ["public.png"],
                        },
                        FormatExportBulletin.Archive => new FilePickerFileType("Archive ZIP")
                        {
                            Patterns = ["*.zip"], MimeTypes = ["application/zip"], AppleUniformTypeIdentifiers = ["public.zip-archive"],
                        },
                        _ => new FilePickerFileType("Document Word")
                        {
                            Patterns = ["*.docx"],
                            MimeTypes = ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"],
                            AppleUniformTypeIdentifiers = ["org.openxmlformats.wordprocessingml.document"],
                        },
                    },
                ],
            });
            if (fichier is null) return; // Annulation du sélecteur : pas une erreur.

            using var contenu = new MemoryStream();
            if (plan.Format == FormatExportBulletin.Pdf)
            {
                var total = plan.NombrePages;
                suivi.SignalerAvancement(AvancementPdf(0, total));
                await GenerateurPdfBulletins.EcrirePagesAsync(hote, plan.Pages, contenu, plan.Titre,
                    faites => suivi.SignalerAvancement(AvancementPdf(faites, total)), plan.FormatPage);
            }
            else if (plan.Format is FormatExportBulletin.Image or FormatExportBulletin.Archive && plan.EcrireImage is { } ecrireImage)
            {
                suivi.SignalerAvancement("Création de l'image…");
                await ecrireImage(hote, contenu, suivi.SignalerAvancement);
            }
            else
            {
                suivi.SignalerAvancement("Création du document Word…");
                await plan.EcrireWord(hote, contenu);
            }

            await using (var flux = await fichier.OpenWriteAsync())
            {
                if (flux.CanSeek) flux.SetLength(0); // Un fichier remplacé ne garde rien de l'ancien.
                contenu.Position = 0;
                await contenu.CopyToAsync(flux);
            }

            suivi.ConfirmerExport(plan.MessageConfirmation(fichier.Name));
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

    private static async Task ImprimerAsync(Control vue, Panel hote, PlanExport plan, ISuiviExportBulletins suivi)
    {
        var topLevel = TopLevel.GetTopLevel(vue);
        if (topLevel is null) return;

        try
        {
            using var contenu = new MemoryStream();
            var total = plan.NombrePages;
            suivi.SignalerAvancement(AvancementPdf(0, total));
            await GenerateurPdfBulletins.EcrirePagesAsync(hote, plan.Pages, contenu, plan.Titre,
                faites => suivi.SignalerAvancement(AvancementPdf(faites, total)), plan.FormatPage);

            contenu.Position = 0;
            var nomPdf = Path.ChangeExtension(plan.NomFichier, "pdf");
            var chemin = await FichiersImpressionBulletins.EcrireAsync(contenu, nomPdf);

            if (await topLevel.Launcher.LaunchFileInfoAsync(new FileInfo(chemin))) suivi.ConfirmerExport(plan.MessageImpression());
            else
            {
                suivi.SignalerEchecExport("Le PDF est prêt, mais aucun lecteur PDF n'a pu l'ouvrir. Installez-en un (ou utilisez « Exporter »), "
                    + $"puis ouvrez le fichier : {chemin}");
            }
        }
        catch (Exception ex)
        {
            suivi.SignalerEchecExport(ex switch
            {
                UnauthorizedAccessException or IOException =>
                    "Le PDF n'a pas pu être préparé. Vérifiez qu'il reste de la place sur le disque, puis réessayez.",
                _ => "L'impression n'a pas abouti. Réessayez ; si le problème continue, redémarrez l'application.",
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
