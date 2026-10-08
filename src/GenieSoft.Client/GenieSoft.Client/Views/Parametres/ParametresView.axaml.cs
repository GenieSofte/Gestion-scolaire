using System.IO;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.Parametres;

namespace GenieSoft.Client.Views.Parametres;

public partial class ParametresView : UserControl
{
    public ParametresView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Sélecteur de fichiers du système (Avalonia.Platform.Storage,
    /// dépendance de plateforme — même séparation que EnseignantsFicheView/
    /// DeposerDocumentAsync, voir son commentaire de tête) pour le logo de
    /// l'établissement, onglet Identité (RAPPORT.md §73).</summary>
    private async void SurClicChoisirLogo(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if ((sender as Control)?.DataContext is not ParametresGeneralViewModel viewModel) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var fichiers = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choisir un logo",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Images (PNG, JPG, WEBP)") { Patterns = ["*.png", "*.jpg", "*.jpeg", "*.webp"] },
            ],
        });

        var fichier = fichiers.Count > 0 ? fichiers[0] : null;
        if (fichier is null) return;

        await using var flux = await fichier.OpenReadAsync();
        using var memoire = new MemoryStream();
        await flux.CopyToAsync(memoire);

        await viewModel.DefinirLogoAsync(memoire.ToArray(), DevinerTypeContenu(fichier.Name));
    }

    private static string DevinerTypeContenu(string nomFichier) => Path.GetExtension(nomFichier).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".webp" => "image/webp",
        _ => "application/octet-stream",
    };
}
