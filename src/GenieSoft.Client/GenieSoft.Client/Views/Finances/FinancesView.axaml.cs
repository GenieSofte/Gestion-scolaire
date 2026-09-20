using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.Finances;

namespace GenieSoft.Client.Views.Finances;

public partial class FinancesView : UserControl
{
    public FinancesView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Chip "Statut : En retard ou impayé". Chip.Retire est un
    /// évènement .NET ordinaire (Controls/Chip.cs), pas un ICommand : le
    /// relais vers FinancesViewModel.RetirerFiltreStatutCommand se fait donc
    /// ici, même patron que PresencesView/ElevesListeView.</summary>
    private void SurRetraitFiltreStatut(object? sender, RoutedEventArgs e)
        => (DataContext as FinancesViewModel)?.RetirerFiltreStatutCommand.Execute(null);

    /// <summary>Barre de sélection groupée, "Exporter" (2026-09-20) : le
    /// sélecteur de fichiers du système (Avalonia.Platform.Storage) est une
    /// dépendance de plateforme, elle n'a rien à faire dans
    /// FinancesViewModel — même séparation que EnseignantsFicheView pour le
    /// dépôt/téléchargement de documents.</summary>
    private async void SurClicExporter(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not FinancesViewModel viewModel) return;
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
