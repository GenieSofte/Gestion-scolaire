using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.ViewModels.Documents;

namespace GenieSoft.Client.Views.Documents;

public partial class CarteScolaireView : UserControl
{
    /// <summary>À partir de cette largeur, l'aperçu est à gauche et le panneau de la carte à droite (RAPPORT.md §127.6-C) ; en dessous, le panneau
    /// passe au-dessus de l'aperçu.</summary>
    internal const double LargeurDeuxColonnes = 1100;

    /// <summary>Largeur du panneau de la carte, à côté de l'aperçu.</summary>
    internal const double LargeurPanneau = 380;

    /// <summary>Sous cette largeur, « Exporter » et « Imprimer » passent sous « Retour à la fiche » (même seuil que le bulletin).</summary>
    internal const double LargeurEtroiteMax = 760;

    public CarteScolaireView()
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
        var apercu = this.FindControl<Border>("ZoneApercu")!;
        var panneau = this.FindControl<Border>("Panneau")!;

        corps.ColumnDefinitions = deuxColonnes ? new ColumnDefinitions($"*,{LargeurPanneau}") : new ColumnDefinitions("*");
        corps.RowDefinitions = deuxColonnes ? new RowDefinitions("Auto") : new RowDefinitions("Auto,Auto");
        Grid.SetColumn(apercu, 0);
        Grid.SetRow(apercu, deuxColonnes ? 0 : 1);
        Grid.SetColumn(panneau, deuxColonnes ? 1 : 0);
        Grid.SetRow(panneau, 0);
    }

    // « Exporter » et « Imprimer » : le ViewModel établit la carte si besoin et la prépare, ce code-behind choisit le fichier et l'écrit, ou ouvre
    // le PDF dans le lecteur du système (dépendances de plateforme, même séparation que le bulletin et le certificat).

    private async void SurClicExporterPdf(object? sender, RoutedEventArgs e) => await ExporterAsync(sender, FormatExportBulletin.Pdf, imprimer: false);

    private async void SurClicExporterImage(object? sender, RoutedEventArgs e) => await ExporterAsync(sender, FormatExportBulletin.Image, imprimer: false);

    private async void SurClicImprimer(object? sender, RoutedEventArgs e) => await ExporterAsync(sender, FormatExportBulletin.Pdf, imprimer: true);

    private async Task ExporterAsync(object? element, FormatExportBulletin format, bool imprimer)
    {
        EnregistrementExportBulletins.FermerMenu(element);
        if (DataContext is not CarteScolaireViewModel viewModel) return;

        var export = await viewModel.PreparerExportAsync(format);
        if (export is null) return; // Rien d'affiché, ou la raison est déjà à l'écran.

        var hote = this.FindControl<Panel>("HoteExport")!;
        if (imprimer) await EnregistrementExportBulletins.ImprimerAsync(this, hote, export, viewModel);
        else await EnregistrementExportBulletins.EnregistrerAsync(this, hote, export, viewModel);
    }
}
