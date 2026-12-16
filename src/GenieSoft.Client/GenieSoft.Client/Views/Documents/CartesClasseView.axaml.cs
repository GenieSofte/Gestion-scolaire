using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.ViewModels.Documents;

namespace GenieSoft.Client.Views.Documents;

public partial class CartesClasseView : UserControl
{
    /// <summary>À partir de cette largeur, le panneau de choix est à gauche et l'aperçu à droite ; en dessous, le panneau passe au-dessus.</summary>
    internal const double LargeurDeuxColonnes = 1100;

    /// <summary>Largeur du panneau de choix, à côté de l'aperçu.</summary>
    internal const double LargeurPanneau = 440;

    /// <summary>Sous cette largeur, « Exporter » et « Imprimer » passent sous « Retour aux élèves » (même seuil que la carte d'un élève).</summary>
    internal const double LargeurEtroiteMax = 760;

    public CartesClasseView()
    {
        InitializeComponent();
        Disposer(deuxColonnes: false);
        SizeChanged += (_, e) =>
        {
            Disposer(e.NewSize.Width >= LargeurDeuxColonnes);
            this.FindControl<Grid>("BarreActions")?.Classes.Set("etroit", e.NewSize.Width < LargeurEtroiteMax);
        };
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private void Disposer(bool deuxColonnes)
    {
        var corps = this.FindControl<Grid>("Corps")!;
        var panneau = this.FindControl<Border>("Panneau")!;
        var apercu = this.FindControl<Border>("ZoneApercu")!;

        corps.ColumnDefinitions = deuxColonnes ? new ColumnDefinitions($"{LargeurPanneau},*") : new ColumnDefinitions("*");
        corps.RowDefinitions = deuxColonnes ? new RowDefinitions("Auto") : new RowDefinitions("Auto,Auto");
        Grid.SetColumn(panneau, 0);
        Grid.SetRow(panneau, 0);
        Grid.SetColumn(apercu, deuxColonnes ? 1 : 0);
        Grid.SetRow(apercu, deuxColonnes ? 0 : 1);
    }

    // « Exporter » et « Imprimer » : le ViewModel établit les cartes manquantes et les prépare, ce code-behind choisit le fichier et l'écrit, ou ouvre
    // le PDF dans le lecteur du système (même séparation que la carte d'un élève, le bulletin et le certificat).

    private async void SurClicExporterCartes(object? sender, RoutedEventArgs e) =>
        await ExporterAsync(sender, FormatExportBulletin.Pdf, DispositionCartes.UneParPage, imprimer: false);

    private async void SurClicExporterPlanche(object? sender, RoutedEventArgs e) =>
        await ExporterAsync(sender, FormatExportBulletin.Pdf, DispositionCartes.PlancheA4, imprimer: false);

    private async void SurClicExporterImages(object? sender, RoutedEventArgs e) =>
        await ExporterAsync(sender, FormatExportBulletin.Archive, DispositionCartes.UneParPage, imprimer: false);

    private async void SurClicImprimerPlanche(object? sender, RoutedEventArgs e) => await ImprimerAsync(sender, DispositionCartes.PlancheA4);

    private async void SurClicImprimerCartes(object? sender, RoutedEventArgs e) => await ImprimerAsync(sender, DispositionCartes.UneParPage);

    // Avant d'imprimer (RAPPORT.md §233) : si des élèves cochés n'ont pas de photo, la question s'affiche et l'impression attend la réponse.
    private async Task ImprimerAsync(object? element, DispositionCartes disposition)
    {
        EnregistrementExportBulletins.FermerMenu(element);
        if (DataContext is CartesClasseViewModel viewModel && viewModel.VerifierAvantImpression(disposition))
            await ExporterAsync(element, FormatExportBulletin.Pdf, disposition, imprimer: true);
    }

    private async void SurClicImprimerSansEux(object? sender, RoutedEventArgs e)
    {
        if (DataContext is CartesClasseViewModel viewModel && viewModel.ImprimerSansEux() is { } disposition)
            await ExporterAsync(sender, FormatExportBulletin.Pdf, disposition, imprimer: true);
    }

    private async void SurClicImprimerQuandMeme(object? sender, RoutedEventArgs e)
    {
        if (DataContext is CartesClasseViewModel viewModel && viewModel.ImprimerQuandMeme() is { } disposition)
            await ExporterAsync(sender, FormatExportBulletin.Pdf, disposition, imprimer: true);
    }

    private async Task ExporterAsync(object? element, FormatExportBulletin format, DispositionCartes disposition, bool imprimer)
    {
        EnregistrementExportBulletins.FermerMenu(element);
        if (DataContext is not CartesClasseViewModel viewModel) return;

        var export = await viewModel.PreparerExportAsync(format, disposition);
        if (export is null) return; // La raison est déjà à l'écran.

        var hote = this.FindControl<Panel>("HoteExport")!;
        if (imprimer) await EnregistrementExportBulletins.ImprimerAsync(this, hote, export, viewModel);
        else await EnregistrementExportBulletins.EnregistrerAsync(this, hote, export, viewModel);
    }
}
