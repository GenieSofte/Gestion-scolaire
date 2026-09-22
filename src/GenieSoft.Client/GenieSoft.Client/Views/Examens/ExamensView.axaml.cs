using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.Examens;

namespace GenieSoft.Client.Views.Examens;

public partial class ExamensView : UserControl
{
    public ExamensView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>"Exporter la liste des candidats" (2026-09-21) : le CSV est
    /// construit côté client (le backend ne le fait jamais, par design — voir
    /// la bannière UC-023). L'étape ne passe à "Transmise" côté serveur QUE
    /// si l'utilisateur a réellement enregistré le fichier : annuler le
    /// sélecteur de fichiers annule aussi la transmission — même séparation
    /// que FinancesView/StatistiquesView pour Avalonia.Platform.Storage.</summary>
    private async void SurClicExporter(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control controle || controle.Tag is not SessionExamenPanneauViewModel panneau) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var (nomFichier, contenu) = panneau.ConstruireExportCsv();

        var cible = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Exporter la liste des candidats",
            SuggestedFileName = nomFichier,
        });
        if (cible is null) return;

        await using var flux = await cible.OpenWriteAsync();
        await flux.WriteAsync(contenu);

        await panneau.ConfirmerExportAsync();
    }
}
