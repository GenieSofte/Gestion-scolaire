using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Carte « Signature et cachet » de Paramètres › Identité (RAPPORT.md §127.5, lot 4). Le fichier choisi est traité ici
/// (<see cref="TraitementVisuelOfficiel"/> : fond transparent, recadrage, PNG) puis seulement MONTRÉ par le ViewModel : il n'est enregistré
/// qu'après le mot de passe.</summary>
public partial class ParametresSignatureView : UserControl
{
    private const long TailleLectureMaxOctets = 25L * 1024 * 1024;

    public ParametresSignatureView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private async void SurClicChoisirImage(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ParametresSignatureViewModel viewModel || sender is not Button { Tag: TypeVisuelOfficiel type }) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var fichiers = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = type == TypeVisuelOfficiel.Signature ? "Choisir l'image de la signature" : "Choisir l'image du cachet",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("Images (PNG, JPG)") { Patterns = ["*.png", "*.jpg", "*.jpeg"] }],
        });
        var fichier = fichiers.Count > 0 ? fichiers[0] : null;
        if (fichier is null) return;

        try
        {
            var proprietes = await fichier.GetBasicPropertiesAsync();
            if (proprietes.Size is { } taille && taille > TailleLectureMaxOctets)
            {
                viewModel.RejeterFichier("Ce fichier est beaucoup trop lourd : photographiez ou scannez à nouveau, puis choisissez une image plus légère.");
                return;
            }

            await using var flux = await fichier.OpenReadAsync();
            using var memoire = new MemoryStream();
            await flux.CopyToAsync(memoire);

            var contenu = memoire.ToArray();
            var resultat = TraitementVisuelOfficiel.Traiter(contenu, type);
            if (resultat.Png is null)
            {
                viewModel.RejeterFichier(resultat.Erreur ?? "Cette image n'a pas pu être lue.");
                return;
            }

            viewModel.PreparerDepot(type, resultat.Png, TraitementVisuelOfficiel.ApercuOriginal(contenu));
        }
        catch (Exception)
        {
            viewModel.RejeterFichier("Impossible de lire ce fichier. Vérifiez qu'il existe toujours et réessayez.");
        }
    }
}
