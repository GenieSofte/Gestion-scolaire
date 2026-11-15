using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.ViewModels.EmploiDuTemps;

namespace GenieSoft.Client.Views.EmploiDuTemps;

public partial class EmploiDuTempsView : UserControl
{
    public EmploiDuTempsView()
    {
        InitializeComponent();
        // Les couleurs de matières ont une variante sombre : le ViewModel la choisit selon le thème réel.
        ActualThemeVariantChanged += (_, _) => SynchroniserTheme();
        DataContextChanged += (_, _) => SynchroniserTheme();
        SynchroniserTheme();
    }

    private void SynchroniserTheme()
    {
        if (DataContext is EmploiDuTempsViewModel viewModel)
            viewModel.ThemeSombre = ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark;
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Referme le menu « Dupliquer ce jour vers… » dès qu'un jour est choisi : la commande
    /// s'exécute ensuite normalement (Point 8.4).</summary>
    private void SurClicCibleDuplication(object? sender, RoutedEventArgs e) =>
        Documents.EnregistrementExportBulletins.FermerMenu(sender);

    /// <summary>Menu « Exporter » : PDF A4/A3 (mural), Excel, Word ou CSV. Le sélecteur de fichiers est une dépendance de
    /// plateforme, il reste ici ; le fichier est produit en mémoire avant d'être écrit (un échec ne laisse rien à moitié écrit).</summary>
    private async void SurClicExporter(object? sender, RoutedEventArgs e)
    {
        Documents.EnregistrementExportBulletins.FermerMenu(sender);
        if (DataContext is not EmploiDuTempsViewModel viewModel) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;
        var choix = (sender as Control)?.Tag as string ?? "csv";
        viewModel.MessageConfirmation = null;
        viewModel.MessageProbleme = null;

        try
        {
            string nomFichier;
            byte[] contenu;
            if (choix == "csv")
            {
                (nomFichier, contenu) = viewModel.ConstruireExportCsv();
            }
            else
            {
                var documents = await viewModel.PreparerDocumentsAsync(choix == "pdf-toutes", choix == "pdf-4-semaines" ? 4 : 1);
                if (documents.Count == 0)
                {
                    viewModel.MessageProbleme = "Aucun emploi du temps à exporter : aucune classe n'a encore de cours.";
                    return;
                }

                using var flux = new MemoryStream();
                var extension = choix switch { "xlsx" => "xlsx", "docx" => "docx", _ => "pdf" };
                switch (choix)
                {
                    case "xlsx": GenerateurExcelEmploiDuTemps.Ecrire(documents[0], flux); break;
                    case "docx": GenerateurWordEmploiDuTemps.Ecrire(documents[0], flux); break;
                    default: GenerateurPdfEmploiDuTemps.Ecrire(documents, flux, choix == "pdf-a3" ? FormatFeuilleEdt.A3 : FormatFeuilleEdt.A4); break;
                }

                nomFichier = choix == "pdf-4-semaines" ? documents[0].NomFichier("4-semaines.pdf")
                    : choix == "pdf-toutes"
                    ? $"emplois-du-temps-toutes-les-classes-{DateTime.Today:yyyy-MM-dd}.pdf"
                    : documents[0].NomFichier(choix == "pdf-a3" ? "a3.pdf" : extension);
                contenu = flux.ToArray();
            }

            var cible = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Exporter l'emploi du temps",
                SuggestedFileName = nomFichier,
                ShowOverwritePrompt = true,
            });
            if (cible is null) return; // Annulation : pas une erreur.

            await using (var sortie = await cible.OpenWriteAsync())
            {
                if (sortie.CanSeek) sortie.SetLength(0);
                await sortie.WriteAsync(contenu);
            }

            viewModel.MessageConfirmation = $"L'emploi du temps a été enregistré : {cible.Name}.";
        }
        catch (Exception ex)
        {
            viewModel.MessageProbleme = ex switch
            {
                UnauthorizedAccessException =>
                    "Ce dossier est protégé en écriture : choisissez un autre emplacement (Documents, Bureau…) et réessayez.",
                IOException =>
                    "Le fichier n'a pas pu être enregistré. Vérifiez qu'il n'est pas ouvert dans un autre programme et qu'il reste de la place sur le disque, puis réessayez.",
                _ => "L'export n'a pas abouti. Réessayez ; si le problème continue, redémarrez l'application.",
            };
        }
    }
}
