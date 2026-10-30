using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.Documents;

namespace GenieSoft.Client.Views.Documents;

public partial class DocumentsView : UserControl
{
    public DocumentsView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    // Certificat de scolarité (Point 14.4, RAPPORT.md §124) : PDF, Word ou impression par le moteur du bulletin. Le ViewModel prépare le document,
    // ce code-behind choisit le fichier et l'écrit, ou ouvre le PDF dans le lecteur du système. Les boutons sont dans le menu de la ligne : leur
    // DataContext est la DocumentLigne elle-même.

    private async void SurClicCertificatPdf(object? sender, RoutedEventArgs e) => await ExporterCertificatAsync(sender, FormatExportBulletin.Pdf, imprimer: false);

    private async void SurClicCertificatWord(object? sender, RoutedEventArgs e) => await ExporterCertificatAsync(sender, FormatExportBulletin.Word, imprimer: false);

    private async void SurClicCertificatImprimer(object? sender, RoutedEventArgs e) => await ExporterCertificatAsync(sender, FormatExportBulletin.Pdf, imprimer: true);

    private async Task ExporterCertificatAsync(object? element, FormatExportBulletin format, bool imprimer)
    {
        // La ligne se lit AVANT de refermer le menu : refermé, il n'hérite plus du contexte de la ligne et le clic ne faisait rien (2026-10-30).
        var ligne = (element as Control)?.DataContext as DocumentLigne;
        EnregistrementExportBulletins.FermerMenu(element);
        if (DataContext is not DocumentsViewModel viewModel || ligne is null) return;

        var export = await viewModel.PreparerExportCertificatAsync(ligne, format);
        if (export is null) return; // La raison est déjà à l'écran.

        var hote = this.FindControl<Panel>("HoteExport")!;
        if (imprimer) await EnregistrementExportBulletins.ImprimerAsync(this, hote, export, viewModel);
        else await EnregistrementExportBulletins.EnregistrerAsync(this, hote, export, viewModel);
    }

    /// <summary>Barre de sélection groupée, "Télécharger" : un seul CSV
    /// combiné pour toutes les lignes cochées.</summary>
    private async void SurClicTelechargerSelection(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not DocumentsViewModel viewModel) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        viewModel.MessageErreurAction = null;
        var (nomFichier, contenu) = viewModel.ConstruireExportCsv();

        try
        {
            var cible = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Télécharger la sélection",
                SuggestedFileName = nomFichier,
            });
            if (cible is null) return;

            await using var flux = await cible.OpenWriteAsync();
            await flux.WriteAsync(contenu);
            viewModel.MessageConfirmation = "La sélection a été téléchargée avec succès.";
        }
        catch (Exception ex)
        {
            viewModel.MessageErreurAction = $"Le téléchargement de la sélection a échoué : {ex.Message}";
        }
    }
}
