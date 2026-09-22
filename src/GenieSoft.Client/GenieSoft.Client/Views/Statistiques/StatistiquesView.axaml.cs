using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.Statistiques;

namespace GenieSoft.Client.Views.Statistiques;

public partial class StatistiquesView : UserControl
{
    public StatistiquesView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>"Exporter" (2026-09-20) : le sélecteur de fichiers du
    /// système (Avalonia.Platform.Storage) est une dépendance de
    /// plateforme, elle n'a rien à faire dans StatistiquesViewModel — même
    /// séparation que FinancesView/DocumentsView.</summary>
    private async void SurClicExporter(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not StatistiquesViewModel viewModel) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var (nomFichier, contenu) = viewModel.ConstruireExportTexte();

        var cible = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Exporter le rapport",
            SuggestedFileName = nomFichier,
        });
        if (cible is null) return;

        await using var flux = await cible.OpenWriteAsync();
        await flux.WriteAsync(contenu);
    }
}
