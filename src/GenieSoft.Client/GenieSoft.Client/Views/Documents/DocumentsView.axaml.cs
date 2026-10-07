using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.Documents;

namespace GenieSoft.Client.Views.Documents;

public partial class DocumentsView : UserControl
{
    public DocumentsView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>"Télécharger" d'une ligne Attestation/Certificat/CarteScolaire
    /// (2026-09-20) : le sélecteur de fichiers du système
    /// (Avalonia.Platform.Storage) est une dépendance de plateforme, elle n'a
    /// rien à faire dans DocumentsViewModel — même séparation que
    /// FinancesView/EnseignantsFicheView. Le bouton étant dans le DataTemplate
    /// de la ligne, son DataContext est la DocumentLigne elle-même (pas le
    /// ViewModel de l'écran).</summary>
    private async void SurClicTelechargerLigne(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not DocumentsViewModel viewModel) return;
        if ((sender as Button)?.DataContext is not DocumentLigne ligne) return;

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        viewModel.MessageErreurAction = null;
        var (nomFichier, contenu) = viewModel.ConstruireDocumentTexte(ligne);

        try
        {
            var cible = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Télécharger le document",
                SuggestedFileName = nomFichier,
            });
            if (cible is null) return; // Annulation utilisateur du sélecteur de fichiers, pas une erreur.

            await using var flux = await cible.OpenWriteAsync();
            await flux.WriteAsync(contenu);
            viewModel.MessageConfirmation = $"« {ligne.Nom} » a été téléchargé avec succès.";
        }
        catch (Exception ex)
        {
            // Filet de sécurité (audit 2026-10-07, cet écran n'avait jusqu'ici aucune gestion
            // d'erreur sur le téléchargement) : disque plein, permission refusée, chemin invalide…
            // ne doivent jamais remonter comme exception non observée sur le dispatcher UI.
            viewModel.MessageErreurAction = $"Le téléchargement de « {ligne.Nom} » a échoué : {ex.Message}";
        }
    }

    /// <summary>Barre de sélection groupée, "Télécharger" : un seul CSV
    /// combiné pour toutes les lignes cochées.</summary>
    private async void SurClicTelechargerSelection(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not DocumentsViewModel viewModel) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        viewModel.MessageErreurAction = null;
        var (nomFichier, contenu) = viewModel.ConstruireExportCsv();

        try
        {
            var cible = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Télécharger la sélection",
                SuggestedFileName = nomFichier,
            });
            if (cible is null) return;

            await using var flux = await cible.OpenWriteAsync();
            await flux.WriteAsync(contenu);
            viewModel.MessageConfirmation = "La sélection a été téléchargée avec succès.";
        }
        catch (Exception ex)
        {
            viewModel.MessageErreurAction = $"Le téléchargement de la sélection a échoué : {ex.Message}";
        }
    }
}
