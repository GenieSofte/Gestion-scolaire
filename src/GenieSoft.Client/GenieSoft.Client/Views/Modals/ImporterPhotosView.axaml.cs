using System;
using System.Collections.Generic;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Client.ViewModels.Modals;

namespace GenieSoft.Client.Views.Modals;

/// <summary>Code-behind limité au sélecteur de fichiers (dépendance de plateforme), comme ImporterElevesView.</summary>
public partial class ImporterPhotosView : UserControl
{
    public ImporterPhotosView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private async void SurClicChoisirFichiers(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ImporterPhotosViewModel viewModel) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var fichiers = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choisir les photos des élèves",
            AllowMultiple = true,
            FileTypeFilter = [new FilePickerFileType("Photos (JPG, PNG)") { Patterns = ["*.jpg", "*.jpeg", "*.png"] }],
        });
        if (fichiers.Count == 0) return;
        if (fichiers.Count > ImporterPhotosViewModel.FichiersMax)
        {
            await viewModel.AnalyserAsync(new (string, byte[])[fichiers.Count]);
            return;
        }

        var lus = new List<(string Nom, byte[] Contenu)>();
        foreach (var fichier in fichiers)
        {
            try
            {
                var proprietes = await fichier.GetBasicPropertiesAsync();
                if (proprietes.Size is { } taille && taille > (ulong)TraitementPhotoEleve.TailleMaxOctets)
                {
                    lus.Add((fichier.Name, new byte[TraitementPhotoEleve.TailleMaxOctets + 1])); // refusé à l'analyse, avec son message
                    continue;
                }

                await using var flux = await fichier.OpenReadAsync();
                using var memoire = new MemoryStream();
                await flux.CopyToAsync(memoire);
                lus.Add((fichier.Name, memoire.ToArray()));
            }
            catch (Exception)
            {
                lus.Add((fichier.Name, [])); // illisible : refusé à l'analyse
            }
        }

        await viewModel.AnalyserAsync(lus);
    }
}
