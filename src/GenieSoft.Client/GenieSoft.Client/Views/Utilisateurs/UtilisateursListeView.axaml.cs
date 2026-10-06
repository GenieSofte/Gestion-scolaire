using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.Utilisateurs;

namespace GenieSoft.Client.Views.Utilisateurs;

public partial class UtilisateursListeView : UserControl
{
    public UtilisateursListeView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>"Copier" du panneau "mot de passe temporaire" (2026-10-06,
    /// audit dédié) : même code-behind et même API de presse-papiers
    /// (TopLevel.Clipboard, dépendance de plateforme) que
    /// UtilisateursFicheView/UtilisateursNouveauView.</summary>
    private async void SurClicCopierMotDePasse(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not UtilisateursListeViewModel viewModel || viewModel.MotDePasseGenere is not { } motDePasse) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel?.Clipboard is null) return;

        using var donnees = new DataTransfer();
        donnees.Add(DataTransferItem.CreateText(motDePasse));
        await topLevel.Clipboard.SetDataAsync(donnees);
        viewModel.SignalerMotDePasseCopie();
    }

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
