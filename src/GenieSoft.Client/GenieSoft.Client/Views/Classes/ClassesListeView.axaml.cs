using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.Classes;

namespace GenieSoft.Client.Views.Classes;

public partial class ClassesListeView : UserControl
{
    public ClassesListeView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Ouvre le volet de consultation au clic sur une carte (Border
    /// racine du DataTemplate GabaritCarteClasse, ClassesListeView.axaml).
    /// Un ItemsControl n'a pas de SelectedItem/ICommandSource comme une
    /// ListBox — ce relais en code-behind est donc nécessaire, même patron
    /// déjà utilisé dans ce projet pour relayer un évènement .NET ordinaire
    /// vers le ViewModel. Les clics sur les boutons/la case à cocher
    /// imbriqués (menu "…", "Voir la classe", sélection) ne remontent jamais
    /// jusqu'ici : Button/CheckBox marquent PointerPressed Handled=true en
    /// interne, ce qui arrête la remontée avant ce gestionnaire posé sur le
    /// Border racine, plus haut dans l'arbre visuel.</summary>
    private void SurClicCarte(object? sender, PointerPressedEventArgs e)
    {
        if ((sender as Border)?.DataContext is not ClasseCarte carte) return;
        if (DataContext is not ClassesListeViewModel vm) return;
        vm.CarteConsultee = carte;
    }

    /// <summary>Barre de sélection groupée, "Exporter" (2026-10-04,
    /// RAPPORT.md §43) : même séparation qu'ElevesListeView/EnseignantsListeView
    /// — le sélecteur de fichiers du système (Avalonia.Platform.Storage) est
    /// une dépendance de plateforme, elle n'a rien à faire dans
    /// ClassesListeViewModel.</summary>
    private async void SurClicExporter(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ClassesListeViewModel viewModel) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var (nomFichier, contenu) = viewModel.ConstruireExportCsv();

        var cible = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Exporter la sélection",
            SuggestedFileName = nomFichier,
        });
        if (cible is null) return;

        await using var flux = await cible.OpenWriteAsync();
        await flux.WriteAsync(contenu);
    }
}
