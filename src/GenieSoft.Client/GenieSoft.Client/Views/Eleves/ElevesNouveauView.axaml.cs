using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.Views.Eleves;

/// <summary>Code-behind limité aux dépendances de plateforme (sélecteur de
/// fichiers) et au relais d'un évènement d'un contrôle nommé — même
/// séparation que EnseignantsFicheView pour le dépôt de documents : ces
/// deux responsabilités n'ont rien à faire dans ElevesNouveauViewModel.</summary>
public partial class ElevesNouveauView : UserControl
{
    public ElevesNouveauView()
    {
        InitializeComponent();
        FilArianeControle.MaillonClique += (_, _) =>
        {
            if (DataContext is ElevesNouveauViewModel viewModel) viewModel.RetournerVersListe();
        };
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private async void SurClicChoisirPhoto(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ElevesNouveauViewModel viewModel) return;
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
