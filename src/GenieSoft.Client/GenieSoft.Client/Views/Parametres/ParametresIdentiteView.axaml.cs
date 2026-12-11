using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Client.ViewModels.Parametres;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Onglet « Identité » de Paramètres : informations générales et documents officiels (RAPPORT.md §93).
/// Extrait de <c>ParametresView.axaml</c> (1 813 lignes pour 5 onglets). Son DataContext est un
/// <see cref="ParametresGeneralViewModel"/>.</summary>
public partial class ParametresIdentiteView : UserControl
{
    /// <summary>Au-delà, le fichier n'est même pas lu en mémoire : aucun logo n'a de raison d'atteindre ce poids.</summary>
    private const long TailleLectureMaxOctets = 25L * 1024 * 1024;

    public ParametresIdentiteView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Sélecteur de fichiers du système (dépendance de plateforme, même séparation que
    /// EnseignantsFicheView/DeposerDocumentAsync). Le fichier est décodé et, si besoin, réduit
    /// (<see cref="PreparateurLogo"/>) avant d'être MIS EN ATTENTE dans le ViewModel — il n'est enregistré
    /// qu'avec le reste du formulaire.</summary>
    private async void SurClicChoisirLogo(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ParametresGeneralViewModel viewModel) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var fichiers = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choisir un logo",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Images (PNG, JPG, WEBP, SVG)") { Patterns = ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.svg"] },
            ],
        });

        var fichier = fichiers.Count > 0 ? fichiers[0] : null;
        if (fichier is null) return;

        try
        {
            var proprietes = await fichier.GetBasicPropertiesAsync();
            if (proprietes.Size is { } taille && taille > TailleLectureMaxOctets)
            {
                viewModel.RejeterLogo("Ce fichier est beaucoup trop lourd pour un logo. La taille maximale est de 2 Mo : choisissez une image plus légère.");
                return;
            }

            await using var flux = await fichier.OpenReadAsync();
            using var memoire = new MemoryStream();
            await flux.CopyToAsync(memoire);

            var prepare = PreparateurLogo.Preparer(memoire.ToArray(), out var erreur);
            if (prepare is null)
            {
                viewModel.RejeterLogo(erreur ?? PreparateurLogo.MessageImageIllisible);
                return;
            }

            viewModel.ChoisirLogo(prepare);
        }
        catch (Exception)
        {
            // Fichier supprimé entre-temps, droits insuffisants, disque… : jamais un message technique.
            viewModel.RejeterLogo("Impossible de lire ce fichier. Vérifiez qu'il existe toujours et réessayez.");
        }
    }
}
