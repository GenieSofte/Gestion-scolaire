using System;
using System.IO;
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

    /// <summary>"Exporter" (2026-09-20, fiabilisé le 2026-10-06 — audit du
    /// module Statistiques) : le sélecteur de fichiers du système
    /// (Avalonia.Platform.Storage) est une dépendance de plateforme, elle
    /// n'a rien à faire dans StatistiquesViewModel — même séparation que
    /// FinancesView/DocumentsView. L'échec d'écriture (disque plein, droits
    /// refusés) n'était auparavant intercepté par rien et ne produisait
    /// aucun message ; il est maintenant traduit en bannière d'erreur, et le
    /// succès en bannière de confirmation, à la manière de
    /// NouvelleSessionExamenViewModel.EstEnCours.</summary>
    private async void SurClicExporter(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not StatistiquesViewModel viewModel) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        viewModel.DemarrerExport();

        try
        {
            var (nomFichier, contenu) = viewModel.ConstruireExportTexte();

            var cible = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Exporter le rapport",
                SuggestedFileName = nomFichier,
            });
            if (cible is null)
            {
                viewModel.AnnulerExport();
                return;
            }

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
