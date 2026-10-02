using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.Modals;

namespace GenieSoft.Client.Views.Modals;

/// <summary>Code-behind limité aux dépendances de plateforme (sélecteurs de
/// fichiers) — même séparation que ModifierEleveView pour le dépôt de photo,
/// ou que FinancesView pour son export CSV : ces responsabilités n'ont rien
/// à faire dans ImporterElevesViewModel.</summary>
public partial class ImporterElevesView : UserControl
{
    public ImporterElevesView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private async void SurClicTelechargerModele(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ImporterElevesViewModel viewModel) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var (nomFichier, contenu) = viewModel.ConstruireModeleCsv();

        var cible = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Télécharger le modèle d'import",
            SuggestedFileName = nomFichier,
        });
        if (cible is null) return;

        await using var flux = await cible.OpenWriteAsync();
        await flux.WriteAsync(contenu);
    }

    private async void SurClicChoisirFichier(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ImporterElevesViewModel viewModel) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var fichiers = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choisir un fichier CSV",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("CSV") { Patterns = ["*.csv"] }],
        });

        var fichier = fichiers.Count > 0 ? fichiers[0] : null;
        if (fichier is null) return;

        await using var flux = await fichier.OpenReadAsync();
        using var memoire = new MemoryStream();
        await flux.CopyToAsync(memoire);

        await viewModel.ImporterAsync(memoire.ToArray());
    }
}
