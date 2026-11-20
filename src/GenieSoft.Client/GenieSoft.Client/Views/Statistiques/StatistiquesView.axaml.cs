using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.Statistiques;

namespace GenieSoft.Client.Views.Statistiques;

public partial class StatistiquesView : UserControl
{
    public StatistiquesView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Chiffres relus d'eux-mêmes après chaque synchronisation, tant que la page est affichée.</summary>
    protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        (DataContext as StatistiquesViewModel)?.SuivreSynchronisation();
    }

    protected override void OnDetachedFromVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
    {
        (DataContext as StatistiquesViewModel)?.ArreterSuiviSynchronisation();
        base.OnDetachedFromVisualTree(e);
    }

    /// <summary>« Exporter » › Rapport PDF ou Classeur Excel : la vue filtrée courante (StatistiquesViewModel.ConstruireRapportAsync).
    /// Le sélecteur de fichiers est une dépendance de plateforme, il reste ici ; les erreurs d'écriture deviennent une bannière.</summary>
    private async void SurClicExporter(object? sender, RoutedEventArgs e)
    {
        Documents.EnregistrementExportBulletins.FermerMenu(sender);
        if (DataContext is not StatistiquesViewModel viewModel) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;
        var excel = (sender as Control)?.Tag as string == "xlsx";

        viewModel.DemarrerExport();
        try
        {
            var rapport = await viewModel.ConstruireRapportAsync();
            using var flux = new MemoryStream();
            if (excel) GenerateurExcelStatistiques.Ecrire(rapport, flux);
            else GenerateurPdfStatistiques.Ecrire(rapport, flux);

            var cible = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = excel ? "Enregistrer le classeur Excel" : "Enregistrer le rapport PDF",
                SuggestedFileName = rapport.NomFichier(excel ? "xlsx" : "pdf"),
                ShowOverwritePrompt = true,
                FileTypeChoices = [excel
                    ? new FilePickerFileType("Classeur Excel") { Patterns = ["*.xlsx"] }
                    : new FilePickerFileType("Document PDF") { Patterns = ["*.pdf"] }],
            });
            if (cible is null)
            {
                viewModel.AnnulerExport();
                return;
            }

            await using (var sortie = await cible.OpenWriteAsync())
            {
                if (sortie.CanSeek) sortie.SetLength(0);
                await sortie.WriteAsync(flux.ToArray());
            }

            viewModel.SignalerExportReussi(cible.Name);
        }
        catch (Exception ex)
        {
            viewModel.SignalerExportEchoue(ex switch
            {
                UnauthorizedAccessException => "ce dossier est protégé en écriture. Choisissez un autre emplacement (Documents, Bureau…).",
                IOException => "le fichier est peut-être ouvert dans un autre programme, ou le disque est plein. Fermez-le, puis réessayez.",
                _ => "l'export n'a pas abouti. Réessayez ; si le problème continue, redémarrez l'application.",
            });
        }
    }
}
