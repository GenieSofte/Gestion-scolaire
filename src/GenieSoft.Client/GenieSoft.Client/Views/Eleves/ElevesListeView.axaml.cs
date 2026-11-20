using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.Views.Eleves;

public partial class ElevesListeView : UserControl
{
    public ElevesListeView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Chip "Filtré par classe : X" (2026-09-20, bandeau de
    /// ContexteFiltreClasseEleves). Chip.Retire est un évènement .NET
    /// ordinaire (Controls/Chip.cs), pas un ICommand : le relais vers
    /// ElevesListeViewModel.RetirerFiltreClasseCommand se fait donc ici,
    /// même patron qu'EnseignantsListeView.axaml.cs pour sa chip de statut
    /// (aujourd'hui retirée, remplacée par le filtre segmenté réel).</summary>
    private void SurRetraitFiltreClasse(object? sender, RoutedEventArgs e)
        => (DataContext as ElevesListeViewModel)?.RetirerFiltreClasseCommand.Execute(null);

    /// <summary>« Exporter » (RAPPORT.md §160) : PDF ou Excel de la liste affichée. Le fichier est construit avant le choix
    /// de l'emplacement (le sélecteur de fichiers reste ici, hors du ViewModel).</summary>
    private async void SurClicExporter(object? sender, RoutedEventArgs e)
    {
        Documents.EnregistrementExportBulletins.FermerMenu(sender);
        if (DataContext is not ElevesListeViewModel viewModel) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;
        var excel = (sender as Control)?.Tag as string == "xlsx";

        try
        {
            var export = await viewModel.ConstruireExportAsync();
            using var flux = new MemoryStream();
            if (excel) GenerateurExcelListeEleves.Ecrire(export, flux);
            else GenerateurPdfListeEleves.Ecrire(export, flux);

            var cible = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = excel ? "Enregistrer la liste en Excel" : "Enregistrer la liste en PDF",
                SuggestedFileName = export.NomFichier(excel ? "xlsx" : "pdf"),
                ShowOverwritePrompt = true,
                FileTypeChoices = [excel
                    ? new FilePickerFileType("Classeur Excel") { Patterns = ["*.xlsx"] }
                    : new FilePickerFileType("Document PDF") { Patterns = ["*.pdf"] }],
            });
            if (cible is null) return;

            await using (var sortie = await cible.OpenWriteAsync())
            {
                if (sortie.CanSeek) sortie.SetLength(0);
                await sortie.WriteAsync(flux.ToArray());
            }

            viewModel.SignalerExport(export, excel ? "xlsx" : "pdf");
        }
        catch (Exception)
        {
            viewModel.MessageExport = null;
            await GenieSoft.Client.Services.ServiceModal.Instance.ConfirmerAsync("Export impossible",
                "Le fichier n'a pas pu être enregistré. Vérifiez qu'il n'est pas ouvert dans un autre programme, puis réessayez.",
                _ => System.Threading.Tasks.Task.CompletedTask, texteConfirmer: "Compris", texteAnnuler: "Fermer");
        }
    }
}
