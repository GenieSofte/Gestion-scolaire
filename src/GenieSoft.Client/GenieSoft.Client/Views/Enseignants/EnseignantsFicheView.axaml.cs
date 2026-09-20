using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.Enseignants;

namespace GenieSoft.Client.Views.Enseignants;

/// <summary>Code-behind du dépôt/téléchargement de documents (2026-09-20) :
/// le sélecteur de fichiers du système (Avalonia.Platform.Storage) est une
/// dépendance de plateforme, elle n'a rien à faire dans EnseignantsFicheViewModel
/// (voir son commentaire de tête sur DeposerDocumentAsync/TelechargerDocumentAsync,
/// qui ne prennent/rendent que des octets bruts).</summary>
public partial class EnseignantsFicheView : UserControl
{
    public EnseignantsFicheView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private async void SurClicDeposerDiplome(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => await DeposerAsync("diplome");

    private async void SurClicDeposerContrat(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => await DeposerAsync("contrat_travail");

    private async Task DeposerAsync(string type)
    {
        if (DataContext is not EnseignantsFicheViewModel viewModel) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var fichiers = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Sélectionner un fichier",
            AllowMultiple = false,
        });

        var fichier = fichiers.Count > 0 ? fichiers[0] : null;
        if (fichier is null) return;

        await using var flux = await fichier.OpenReadAsync();
        using var memoire = new MemoryStream();
        await flux.CopyToAsync(memoire);

        await viewModel.DeposerDocumentAsync(type, fichier.Name, DevinerTypeContenu(fichier.Name), memoire.ToArray());
    }

    /// <summary>Avalonia.Platform.Storage.IStorageFile n'expose pas de type MIME
    /// directement (12.1.2) : déduit du seul indice disponible, l'extension du
    /// nom de fichier — suffisant pour les deux types de documents attendus ici
    /// (PDF/image), avec un repli générique sinon.</summary>
    private static string DevinerTypeContenu(string nomFichier) => Path.GetExtension(nomFichier).ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        _ => "application/octet-stream",
    };

    private async void SurClicTelecharger(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not EnseignantsFicheViewModel viewModel) return;
        if ((sender as Control)?.DataContext is not DocumentEnseignantLigne document) return;

        var contenu = await viewModel.TelechargerDocumentAsync(document);
        if (contenu is null) return;

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var cible = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Enregistrer le document",
            SuggestedFileName = contenu.Value.NomFichier,
        });
        if (cible is null) return;

        await using var flux = await cible.OpenWriteAsync();
        await flux.WriteAsync(contenu.Value.Contenu);
    }
}
