using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.Matieres;

namespace GenieSoft.Client.Views.Matieres;

public partial class MatieresListeView : UserControl
{
    public MatieresListeView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Barre de sélection groupée, "Exporter" (2026-10-05, RAPPORT.md
    /// §53) : même séparation que StagesListeView.SurClicExporter — le
    /// sélecteur de fichiers du système (Avalonia.Platform.Storage) est une
    /// dépendance de plateforme, elle n'a rien à faire dans
    /// MatieresListeViewModel.</summary>
    private async void SurClicExporter(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MatieresListeViewModel viewModel) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var (nomFichier, contenu) = viewModel.ConstruireExportCsv();

        var cible = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Exporter la sélection",
            SuggestedFileName = nomFichier,
        });
        if (cible is null) return;

        await using var flux = await cible.OpenWriteAsync();
        await flux.WriteAsync(contenu);
    }
}
