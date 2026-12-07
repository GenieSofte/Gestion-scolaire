using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.ImportNotes;

namespace GenieSoft.Client.Views.ImportNotes;

/// <summary>Code-behind limité aux sélecteurs de fichiers.</summary>
public partial class ImporterNotesView : UserControl
{
    public ImporterNotesView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private async void SurClicTelechargerModele(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ImporterNotesViewModel vm || TopLevel.GetTopLevel(this) is not { } top) return;
        if (await vm.ConstruireModeleAsync() is not { } modele) return;
        var cible = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = "Enregistrer le modèle", SuggestedFileName = modele.Nom });
        if (cible is null) return;
        try
        {
            await using var flux = await cible.OpenWriteAsync();
            await flux.WriteAsync(modele.Contenu);
        }
        catch (IOException)
        {
            vm.Message = "Le modèle n'a pas pu être enregistré : ce fichier est peut-être ouvert dans Excel. Fermez-le puis réessayez.";
        }
    }

    private async void SurClicChoisirFichier(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ImporterNotesViewModel vm || TopLevel.GetTopLevel(this) is not { } top) return;
        var fichiers = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choisir le fichier de notes rempli",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("Excel") { Patterns = ["*.xlsx"] }],
        });
        if (fichiers.Count == 0) return;
        try
        {
            await using var flux = await fichiers[0].OpenReadAsync();
            using var memoire = new MemoryStream();
            await flux.CopyToAsync(memoire);
            await vm.ChargerFichierAsync(fichiers[0].Name, memoire.ToArray());
        }
        catch (IOException)
        {
            vm.Message = "Ce fichier est ouvert dans un autre logiciel ou illisible : fermez-le dans Excel puis réessayez.";
        }
    }
}
