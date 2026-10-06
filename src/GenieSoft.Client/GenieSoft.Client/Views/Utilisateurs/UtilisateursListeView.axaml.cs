using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.Utilisateurs;

namespace GenieSoft.Client.Views.Utilisateurs;

public partial class UtilisateursListeView : UserControl
{
    public UtilisateursListeView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Chip "Statut : Actif" (utilisateurs.html:100). Chip.Retire est
    /// un évènement .NET ordinaire (Controls/Chip.cs), pas un ICommand : le
    /// relais vers UtilisateursListeViewModel.RetirerFiltreStatutCommand se
    /// fait donc ici, même patron que MatieresListeView.axaml.cs.</summary>
    private void SurRetraitFiltreStatut(object? sender, RoutedEventArgs e)
        => (DataContext as UtilisateursListeViewModel)?.RetirerFiltreStatutCommand.Execute(null);

    /// <summary>"Exporter" (barre de sélection, 2026-10-06 §62) : le
    /// sélecteur de fichiers du système (Avalonia.Platform.Storage) est une
    /// dépendance de plateforme, elle n'a rien à faire dans
    /// UtilisateursListeViewModel — même séparation que Statistiques/Matières.</summary>
    private async void SurClicExporter(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not UtilisateursListeViewModel viewModel) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        viewModel.DemarrerExport();

        try
        {
            var (nomFichier, contenu) = viewModel.ConstruireExportCsv();

            var cible = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Exporter la sélection",
                SuggestedFileName = nomFichier,
            });
            if (cible is null) return;

            await using var flux = await cible.OpenWriteAsync();
            await flux.WriteAsync(contenu);

            viewModel.SignalerExportReussi(cible.Name);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            viewModel.SignalerExportEchoue(ex.Message);
        }
    }
}
