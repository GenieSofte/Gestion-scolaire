using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.ImportClasse;

namespace GenieSoft.Client.Views.ImportClasse;

/// <summary>Code-behind limité aux sélecteurs de fichiers.</summary>
public partial class ImporterClasseView : UserControl
{
    public ImporterClasseView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private async void SurClicTelechargerModele(object? sender, RoutedEventArgs e)
    {
        if (DataContext is ImporterClasseViewModel vm) await EnregistrerAsync("modele-import-classe.xlsx", vm.ConstruireModele());
    }

    private async void SurClicTelechargerNonImportees(object? sender, RoutedEventArgs e)
    {
        if (DataContext is ImporterClasseViewModel vm) await EnregistrerAsync("lignes-non-importees.csv", vm.ConstruireLignesNonImportees());
    }

    private async System.Threading.Tasks.Task EnregistrerAsync(string nom, byte[] contenu)
    {
        if (TopLevel.GetTopLevel(this) is not { } top) return;
        var cible = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = "Enregistrer", SuggestedFileName = nom });
        if (cible is null) return;
        await using var flux = await cible.OpenWriteAsync();
        await flux.WriteAsync(contenu);
    }

    private async void SurClicChoisirFichier(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ImporterClasseViewModel vm || TopLevel.GetTopLevel(this) is not { } top) return;
        var fichiers = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choisir le fichier de la classe",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("Excel ou CSV") { Patterns = ["*.xlsx", "*.csv", "*.xls"] }],
        });
        if (fichiers.Count == 0) return;
        try
        {
            await using var flux = await fichiers[0].OpenReadAsync();
            using var memoire = new MemoryStream();
            await flux.CopyToAsync(memoire);
            vm.ChargerFichier(fichiers[0].Name, memoire.ToArray());
        }
        catch (IOException)
        {
            vm.Message = "Ce fichier est ouvert dans un autre logiciel ou illisible : fermez-le dans Excel puis réessayez.";
        }
    }
}
