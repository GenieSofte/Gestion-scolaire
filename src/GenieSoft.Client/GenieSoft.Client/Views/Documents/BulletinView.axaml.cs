using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.ViewModels.Documents;

namespace GenieSoft.Client.Views.Documents;

public partial class BulletinView : UserControl
{
    /// <summary>Sous cette largeur, les actions passent sous « Retour » (même seuil que Notes et les fiches Élève et Enseignant).</summary>
    internal const double LargeurEtroiteMax = 760;

    public BulletinView()
    {
        InitializeComponent();
        SizeChanged += (_, e) => this.FindControl<Grid>("BarreActions")?.Classes.Set("etroit", e.NewSize.Width < LargeurEtroiteMax);
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    // « Exporter » (RAPPORT.md §117) : le ViewModel prépare les pages, ce code-behind choisit le fichier et l'écrit (sélecteur de
    // fichiers du système : dépendance de plateforme, même séparation que les autres exports).

    private async void SurClicExporterElevePdf(object? sender, RoutedEventArgs e) => await ExporterAsync(sender, FormatExportBulletin.Pdf, false);

    private async void SurClicExporterEleveWord(object? sender, RoutedEventArgs e) => await ExporterAsync(sender, FormatExportBulletin.Word, false);

    private async void SurClicExporterClassePdf(object? sender, RoutedEventArgs e) => await ExporterAsync(sender, FormatExportBulletin.Pdf, true);

    private async void SurClicExporterClasseWord(object? sender, RoutedEventArgs e) => await ExporterAsync(sender, FormatExportBulletin.Word, true);

    // « Imprimer » (RAPPORT.md §122) : le même PDF, ouvert dans le lecteur du système plutôt qu'enregistré à un endroit choisi.

    private async void SurClicImprimerEleve(object? sender, RoutedEventArgs e) => await ExporterAsync(sender, FormatExportBulletin.Pdf, false, imprimer: true);

    private async void SurClicImprimerClasse(object? sender, RoutedEventArgs e) => await ExporterAsync(sender, FormatExportBulletin.Pdf, true, imprimer: true);

    private async Task ExporterAsync(object? element, FormatExportBulletin format, bool classeEntiere, bool imprimer = false)
    {
        EnregistrementExportBulletins.FermerMenu(element);
        if (DataContext is not BulletinViewModel viewModel) return;

        var export = classeEntiere ? await viewModel.PreparerExportClasseAsync(format) : viewModel.PreparerExportEleve(format);
        if (export is null) return; // Rien d'affiché, ou la raison est déjà à l'écran.

        var hote = this.FindControl<Panel>("HoteExport")!;
        if (imprimer) await EnregistrementExportBulletins.ImprimerAsync(this, hote, export, viewModel);
        else await EnregistrementExportBulletins.EnregistrerAsync(this, hote, export, viewModel);
    }
}
