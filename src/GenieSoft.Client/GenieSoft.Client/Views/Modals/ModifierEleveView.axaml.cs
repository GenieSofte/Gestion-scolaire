using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.Modals;

namespace GenieSoft.Client.Views.Modals;

/// <summary>Code-behind limité à la dépendance de plateforme (sélecteur de
/// fichiers) — même séparation que ElevesNouveauView pour le dépôt de
/// photo (2026-10-02, RAPPORT.md §39.16) : cette responsabilité n'a rien à
/// faire dans ModifierEleveViewModel.</summary>
public partial class ModifierEleveView : UserControl
{
    public ModifierEleveView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private async void SurClicChoisirPhoto(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ModifierEleveViewModel viewModel) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var fichiers = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choisir une photo",
            AllowMultiple = false,
            FileTypeFilter = [FilePickerFileTypes.ImageJpg, FilePickerFileTypes.ImagePng],
        });

        var fichier = fichiers.Count > 0 ? fichiers[0] : null;
        if (fichier is null) return;

        await using var flux = await fichier.OpenReadAsync();
        using var memoire = new MemoryStream();
        await flux.CopyToAsync(memoire);

        await viewModel.DefinirPhotoAsync(fichier.Name, memoire.ToArray());
    }
}
