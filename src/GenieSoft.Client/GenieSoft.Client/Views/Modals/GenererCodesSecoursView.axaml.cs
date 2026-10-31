using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.Views.Documents;
using GenieSoft.Client.Views.Parametres;

namespace GenieSoft.Client.Views.Modals;

/// <summary>Actions qui dépendent de la plateforme (presse-papiers, fichier, lecteur PDF) : faites ici, puis signalées au ViewModel, qui affiche
/// le message de réussite ou d'échec. Le PDF est la feuille A4 <see cref="FeuilleCodesSecoursView"/>, dessinée par le moteur des documents.</summary>
public partial class GenererCodesSecoursView : UserControl
{
    /// <summary>Le PDF à imprimer contient les codes en clair : dossier à part, effacé bien plus tôt que les bulletins.</summary>
    public static readonly TimeSpan DureeDeVieImpression = TimeSpan.FromMinutes(10);

    public static string DossierImpression => Path.Combine(FichiersImpressionBulletins.DossierRacine, "impressions-secours");

    public GenererCodesSecoursView()
    {
        InitializeComponent();
        // Un PDF de codes laissé par une impression précédente part dès qu'on revient ici.
        try
        {
            FichiersImpressionBulletins.Purger(DossierImpression, DateTimeOffset.UtcNow, DureeDeVieImpression);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Rien à faire : la purge ne doit jamais empêcher d'ouvrir la fenêtre.
        }
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private GenererCodesSecoursViewModel? Vm => DataContext as GenererCodesSecoursViewModel;

    private async void Copier(object? sender, RoutedEventArgs e)
    {
        if (Vm is not { } vm) return;
        var pressePapiers = TopLevel.GetTopLevel(this)?.Clipboard;
        if (pressePapiers is null)
        {
            vm.SignalerEchecAction("Le presse-papiers n'est pas disponible : utilisez « Imprimer » ou « Enregistrer en PDF ».");
            return;
        }

        try
        {
            using var donnees = new DataTransfer();
            donnees.Add(DataTransferItem.CreateText(vm.TexteACopier));
            await pressePapiers.SetDataAsync(donnees);
            vm.SignalerCopie();
        }
        catch (Exception)
        {
            vm.SignalerEchecAction("La copie n'a pas abouti : utilisez « Imprimer » ou « Enregistrer en PDF ».");
        }
    }

    private async void EnregistrerPdf(object? sender, RoutedEventArgs e)
    {
        if (Vm is not { } vm || TopLevel.GetTopLevel(this) is not { } topLevel) return;

        try
        {
            var fichier = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Enregistrer les codes de secours",
                SuggestedFileName = "codes-de-secours-genieschool.pdf",
                DefaultExtension = "pdf",
                ShowOverwritePrompt = true,
                FileTypeChoices =
                [
                    new FilePickerFileType("Document PDF") { Patterns = ["*.pdf"], MimeTypes = ["application/pdf"], AppleUniformTypeIdentifiers = ["com.adobe.pdf"] },
                ],
            });
            if (fichier is null) return; // Sélecteur fermé : pas une erreur.

            using var contenu = await EcrirePdfAsync(vm);
            await using var flux = await fichier.OpenWriteAsync();
            await contenu.CopyToAsync(flux);
            vm.SignalerEnregistrement(fichier.Name);
        }
        catch (Exception ex)
        {
            vm.SignalerEchecAction(ex is UnauthorizedAccessException or IOException
                ? "Le PDF n'a pas pu être enregistré à cet endroit. Choisissez un autre emplacement (clé USB, Documents) et réessayez."
                : "L'enregistrement n'a pas abouti. Réessayez, ou utilisez « Imprimer ».");
        }
    }

    private async void Imprimer(object? sender, RoutedEventArgs e)
    {
        if (Vm is not { } vm || TopLevel.GetTopLevel(this) is not { } topLevel) return;

        try
        {
            using var contenu = await EcrirePdfAsync(vm);
            var chemin = await FichiersImpressionBulletins.EcrireAsync(contenu, "codes-de-secours.pdf", DossierImpression, dureeDeVie: DureeDeVieImpression);
            if (await topLevel.Launcher.LaunchFileInfoAsync(new FileInfo(chemin))) vm.SignalerImpression();
            else vm.SignalerEchecAction("Aucun lecteur PDF n'a pu ouvrir la feuille. Utilisez « Enregistrer en PDF » ou recopiez les codes à la main.");
        }
        catch (Exception ex)
        {
            vm.SignalerEchecAction(ex is UnauthorizedAccessException or IOException
                ? "La feuille à imprimer n'a pas pu être préparée. Vérifiez qu'il reste de la place sur le disque, puis réessayez."
                : "L'impression n'a pas abouti. Utilisez « Enregistrer en PDF » ou recopiez les codes à la main.");
        }
    }

    private async Task<MemoryStream> EcrirePdfAsync(GenererCodesSecoursViewModel vm)
    {
        var hote = this.FindControl<Canvas>("HoteExport")!;
        var contenu = new MemoryStream();
        await GenerateurPdfBulletins.EcrirePagesAsync(hote, [() => new FeuilleCodesSecoursView { DataContext = vm }], contenu, "Codes de secours GénieSchool");
        contenu.Position = 0;
        return contenu;
    }
}
