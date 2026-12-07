using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.ViewModels.Notes;
using GenieSoft.Client.Views.Documents;

namespace GenieSoft.Client.Views.Notes;

/// <summary>Code-behind limité à la mesure et au clavier (RAPPORT.md §110, §114) : sous 760 px les sélecteurs s'empilent, les lignes de saisie passent en cartes et la barre d'actions se range sur deux lignes
/// (même seuil que les fiches Élève et Enseignant), à partir de 1 200 px les évaluations passent en panneau à gauche ; Entrée / ↓ / ↑ et « a » / « n » dans un champ de note ; l'état de la synchronisation est relu pour dire AVANT le clic que la génération des bulletins
/// demande une connexion.</summary>
public partial class NotesView : UserControl
{
    internal const double LargeurCompacteMax = 760;

    /// <summary>À partir de cette largeur, les évaluations forment un panneau vertical à gauche du tableau (RAPPORT.md §114.6.7).</summary>
    internal const double LargeurDeuxPanneauxMin = 1200;

    public NotesView()
    {
        InitializeComponent();
        SizeChanged += (_, e) => MettreAJourModes(e.NewSize.Width);
        AddHandler(KeyDownEvent, SurToucheEnfoncee, RoutingStrategies.Tunnel);
        AddHandler(TextInputEvent, SurTexteSaisi, RoutingStrategies.Tunnel);
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        EtatSynchronisation.Changed += SurEtatSynchronisationChange;
        (DataContext as NotesViewModel)?.ActualiserConnexion();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        EtatSynchronisation.Changed -= SurEtatSynchronisationChange;
        base.OnDetachedFromVisualTree(e);
    }

    private void SurEtatSynchronisationChange(object? expediteur, EventArgs e) =>
        Dispatcher.UIThread.Post(() => (DataContext as NotesViewModel)?.ActualiserConnexion());

    // « Exporter » d'une ligne du tableau « Génération par classe » (RAPPORT.md §117) : le ViewModel prépare les pages de la
    // classe, ce code-behind choisit le fichier et l'écrit (sélecteur de fichiers du système, même séparation que les autres exports).

    private async void SurClicExporterClassePdf(object? expediteur, RoutedEventArgs e) => await ExporterClasseAsync(expediteur, FormatExportBulletin.Pdf);

    private async void SurClicExporterClasseWord(object? expediteur, RoutedEventArgs e) => await ExporterClasseAsync(expediteur, FormatExportBulletin.Word);

    // « Imprimer » (RAPPORT.md §122) : le même PDF, ouvert dans le lecteur du système plutôt qu'enregistré à un endroit choisi.

    private async void SurClicImprimerClasse(object? expediteur, RoutedEventArgs e) => await ExporterClasseAsync(expediteur, FormatExportBulletin.Pdf, imprimer: true);

    private async Task ExporterClasseAsync(object? element, FormatExportBulletin format, bool imprimer = false)
    {
        // La ligne se lit AVANT de refermer le menu : refermé, il n'hérite plus du contexte de la ligne et le clic ne faisait rien (2026-10-30).
        var ligne = (element as Control)?.DataContext as ClasseBulletinLigne;
        EnregistrementExportBulletins.FermerMenu(element);
        if (DataContext is not NotesViewModel viewModel || ligne is null) return;

        var export = await viewModel.PreparerExportClasseAsync(ligne, format);
        if (export is null) return; // La raison est déjà à l'écran.

        var hote = this.FindControl<Panel>("HoteExport")!;
        if (imprimer) await EnregistrementExportBulletins.ImprimerAsync(this, hote, export, viewModel);
        else await EnregistrementExportBulletins.EnregistrerAsync(this, hote, export, viewModel);
    }

    private void MettreAJourModes(double largeur)
    {
        if (DataContext is NotesViewModel viewModel && largeur > 0)
        {
            viewModel.EstCompact = largeur < LargeurCompacteMax;
            viewModel.EstLarge = largeur >= LargeurDeuxPanneauxMin;
        }
    }

    /// <summary>Saisie d'une classe entière au clavier (RAPPORT.md §114, S10) : « Entrée » ou ↓ dans un champ de note passe à l'élève suivant, ↑ au précédent.</summary>
    private void SurToucheEnfoncee(object? expediteur, KeyEventArgs e)
    {
        if (e.Source is not TextBox champ || !champ.Classes.Contains("champ-note"))
        {
            return;
        }

        var direction = e.Key switch
        {
            Key.Enter or Key.Down => NavigationDirection.Down,
            Key.Up => NavigationDirection.Up,
            _ => (NavigationDirection?)null,
        };
        if (direction is { } sens)
        {
            e.Handled = TopLevel.GetTopLevel(this)?.FocusManager?.TryMoveFocus(sens) == true;
        }
    }

    /// <summary>« a » = Absent (compte 0), « n » = Non noté, puis élève suivant : plus besoin d'ouvrir le menu de la ligne (trois clics) pour chaque absent (S10).
    /// Le caractère n'est jamais écrit dans le champ (une note ne contient pas de lettre).</summary>
    private void SurTexteSaisi(object? expediteur, TextInputEventArgs e)
    {
        if (e.Source is not TextBox champ || !champ.Classes.Contains("champ-note") || champ.DataContext is not NoteSaisieLigne ligne || ligne.EstLectureSeule)
        {
            return;
        }

        switch (e.Text?.Trim().ToLowerInvariant())
        {
            case "a":
                ligne.MarquerAbsentCommand.Execute(null);
                break;
            case "n":
                ligne.MarquerNonNoteCommand.Execute(null);
                break;
            default:
                return;
        }

        e.Handled = true;
        TopLevel.GetTopLevel(this)?.FocusManager?.TryMoveFocus(NavigationDirection.Down);
    }

    /// <summary>Travail 21c : « Exporter en PDF / Excel » de la vue d'ensemble. Le fichier est construit, puis l'emplacement choisi.</summary>
    private async void SurClicExporterVueEnsemble(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not NotesViewModel viewModel || TopLevel.GetTopLevel(this) is not { } topLevel) return;
        var excel = (sender as Control)?.Tag as string == "xlsx";
        try
        {
            var export = viewModel.ConstruireExportVueEnsemble();
            using var flux = new System.IO.MemoryStream();
            if (excel) export.EcrireExcel(flux); else export.EcrirePdf(flux);

            var cible = await topLevel.StorageProvider.SaveFilePickerAsync(new Avalonia.Platform.Storage.FilePickerSaveOptions
            {
                Title = excel ? "Enregistrer la vue d'ensemble en Excel" : "Enregistrer la vue d'ensemble en PDF",
                SuggestedFileName = export.NomFichier(excel ? "xlsx" : "pdf"),
                ShowOverwritePrompt = true,
                FileTypeChoices = [excel
                    ? new Avalonia.Platform.Storage.FilePickerFileType("Classeur Excel") { Patterns = ["*.xlsx"] }
                    : new Avalonia.Platform.Storage.FilePickerFileType("Document PDF") { Patterns = ["*.pdf"] }],
            });
            if (cible is null) return;

            await using (var sortie = await cible.OpenWriteAsync())
            {
                if (sortie.CanSeek) sortie.SetLength(0);
                await sortie.WriteAsync(flux.ToArray());
            }

            viewModel.SignalerExportVueEnsemble(true, cible.Name);
        }
        catch (Exception)
        {
            viewModel.SignalerExportVueEnsemble(false);
        }
    }
}
