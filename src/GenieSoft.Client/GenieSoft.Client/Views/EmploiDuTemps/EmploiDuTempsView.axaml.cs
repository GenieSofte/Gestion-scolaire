using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.EmploiDuTemps;

namespace GenieSoft.Client.Views.EmploiDuTemps;

public partial class EmploiDuTempsView : UserControl
{
    public EmploiDuTempsView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>"Exporter" (revue d'équipe du 2026-10-05) : même séparation
    /// que MatieresListeView.SurClicExporter — le sélecteur de fichiers du
    /// système (Avalonia.Platform.Storage) est une dépendance de plateforme,
    /// elle n'a rien à faire dans EmploiDuTempsViewModel.</summary>
    private async void SurClicExporter(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not EmploiDuTempsViewModel viewModel) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var (nomFichier, contenu) = viewModel.ConstruireExportCsv();

        var cible = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Exporter l'emploi du temps",
            SuggestedFileName = nomFichier,
        });
        if (cible is null) return;

        await using var flux = await cible.OpenWriteAsync();
        await flux.WriteAsync(contenu);
    }
}
