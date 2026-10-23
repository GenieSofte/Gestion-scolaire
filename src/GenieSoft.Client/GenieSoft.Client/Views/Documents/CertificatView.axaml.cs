using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.ViewModels.Documents;

namespace GenieSoft.Client.Views.Documents;

public partial class CertificatView : UserControl
{
    public CertificatView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    // « Exporter » et « Imprimer » (RAPPORT.md §124) : le ViewModel prépare le document, ce code-behind choisit le fichier et l'écrit, ou
    // ouvre le PDF dans le lecteur du système (dépendances de plateforme, même séparation que l'écran Bulletin).

    private async void SurClicExporterPdf(object? sender, RoutedEventArgs e) => await ExporterAsync(sender, FormatExportBulletin.Pdf, imprimer: false);

    private async void SurClicExporterWord(object? sender, RoutedEventArgs e) => await ExporterAsync(sender, FormatExportBulletin.Word, imprimer: false);

    private async void SurClicImprimer(object? sender, RoutedEventArgs e) => await ExporterAsync(sender, FormatExportBulletin.Pdf, imprimer: true);

    private async Task ExporterAsync(object? element, FormatExportBulletin format, bool imprimer)
    {
        EnregistrementExportBulletins.FermerMenu(element);
        if (DataContext is not CertificatViewModel viewModel) return;

        var export = viewModel.PreparerExport(format);
        if (export is null) return; // Rien d'affiché : la raison est déjà à l'écran.

        var hote = this.FindControl<Panel>("HoteExport")!;
        if (imprimer) await EnregistrementExportBulletins.ImprimerAsync(this, hote, export, viewModel);
        else await EnregistrementExportBulletins.EnregistrerAsync(this, hote, export, viewModel);
    }
}
