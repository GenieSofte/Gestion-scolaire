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

    /// <summary>Barre de sélection groupée, "Exporter" (2026-10-02, RAPPORT.md
    /// §39.17) : même séparation que FinancesView.SurClicExporter — le
    /// sélecteur de fichiers du système (Avalonia.Platform.Storage) est une
    /// dépendance de plateforme, elle n'a rien à faire dans
    /// ElevesListeViewModel.</summary>
    private async void SurClicExporter(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ElevesListeViewModel viewModel) return;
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
