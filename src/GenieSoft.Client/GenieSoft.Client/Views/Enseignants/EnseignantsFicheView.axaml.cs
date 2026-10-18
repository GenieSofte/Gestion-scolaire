using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using GenieSoft.Client.Controls;
using GenieSoft.Client.ViewModels.Enseignants;

namespace GenieSoft.Client.Views.Enseignants;

/// <summary>Code-behind limité à ce que le ViewModel ne peut pas faire (RAPPORT.md §108) : mesurer la largeur (mode compact), relier le fil d'Ariane, copier dans le presse-papiers et parler au
/// sélecteur de fichiers du système (Avalonia.Platform.Storage est une dépendance de plateforme, elle n'a rien à faire dans le ViewModel). Chaque gestionnaire async est PROTÉGÉ : un fichier
/// verrouillé ou supprimé, un disque plein ou un droit refusé donnent un message, jamais une exception non gérée (c'était possible avant : « async void » sans try/catch).</summary>
public partial class EnseignantsFicheView : UserControl
{
    /// <summary>Largeur en dessous de laquelle la fiche se compacte (même seuil que la Fiche Élève et Paramètres).</summary>
    internal const double LargeurCompacteMax = 760;

    private EnseignantsFicheViewModel? _abonne;

    public EnseignantsFicheView()
    {
        InitializeComponent();
        SizeChanged += (_, e) => MettreAJourModeCompact(e.NewSize.Width);
        DataContextChanged += (_, _) => AbonnerAuViewModel();

        var filAriane = this.FindControl<Breadcrumb>("filAriane");
        if (filAriane is not null)
        {
            filAriane.MaillonClique += (_, maillon) => (DataContext as EnseignantsFicheViewModel)?.SurMaillonFilAriane(maillon);
        }
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private void AbonnerAuViewModel()
    {
        if (_abonne is not null)
        {
            _abonne.CopieDemandee -= SurCopieDemandee;
        }

        _abonne = DataContext as EnseignantsFicheViewModel;
        if (_abonne is not null)
        {
            _abonne.CopieDemandee += SurCopieDemandee;
        }
    }

    private void MettreAJourModeCompact(double largeur)
    {
        if (DataContext is EnseignantsFicheViewModel viewModel && largeur > 0)
        {
            viewModel.EstCompact = largeur < LargeurCompacteMax;
        }
    }

    private async void SurCopieDemandee(object? expediteur, string texte)
    {
        var viewModel = _abonne;
        if (viewModel is null)
        {
            return;
        }

        try
        {
            var presse = TopLevel.GetTopLevel(this)?.Clipboard;
            if (presse is null)
            {
                viewModel.SignalerResultatCopie(false, texte);
                return;
            }

            // Avalonia 12 : IClipboard n'a plus SetTextAsync(string) ; SetDataAsync(IAsyncDataTransfer) le remplace.
            using var donnees = new DataTransfer();
            donnees.Add(DataTransferItem.CreateText(texte));
            await presse.SetDataAsync(donnees);
            viewModel.SignalerResultatCopie(true, texte);
        }
        catch (Exception)
        {
            viewModel.SignalerResultatCopie(false, texte);
        }
    }

    // ---------- Documents ----------

    private static readonly FilePickerFileType TypesAcceptes = new("Documents (PDF, JPG, PNG)")
    {
        Patterns = ["*.pdf", "*.jpg", "*.jpeg", "*.png"],
        MimeTypes = ["application/pdf", "image/jpeg", "image/png"],
    };

    private async void SurClicDeposer(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not EnseignantsFicheViewModel viewModel) return;
        if ((sender as Control)?.DataContext is not DocumentCarte carte) return;

        var nomFichier = string.Empty;
        try
        {
            // Droit, puis confirmation du remplacement (l'ancien document est détruit) : AVANT d'ouvrir le sélecteur.
            if (!await viewModel.PreparerDepotAsync(carte)) return;

            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel is null) return;

            var fichiers = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = $"Choisir le document « {carte.Libelle} »",
                AllowMultiple = false,
                FileTypeFilter = [TypesAcceptes],
            });

            var fichier = fichiers.Count > 0 ? fichiers[0] : null;
            if (fichier is null) return;

            nomFichier = fichier.Name;

            // Extension et taille sont vérifiées AVANT de lire le fichier : un fichier trop lourd ou d'un mauvais format n'est jamais chargé en mémoire.
            var proprietes = await fichier.GetBasicPropertiesAsync();
            var taille = proprietes.Size is { } octets ? (long)octets : 1L;
            if (!viewModel.AutoriserLectureFichier(nomFichier, taille)) return;

            await using var flux = await fichier.OpenReadAsync();
            var contenu = await LireAvecLimiteAsync(flux, ValidationDocumentEnseignant.TailleMaxOctets);
            if (contenu is null)
            {
                // La taille annoncée était fausse ou inconnue : le fichier dépasse la limite.
                viewModel.AutoriserLectureFichier(nomFichier, ValidationDocumentEnseignant.TailleMaxOctets + 1L);
                return;
            }

            await viewModel.DeposerDocumentAsync(carte, nomFichier, contenu);
        }
        catch (Exception)
        {
            viewModel.SignalerFichierIllisible(nomFichier);
        }
    }

    /// <summary>Lit le flux sans jamais garder plus de <paramref name="limite"/> octets ; null si le flux la dépasse.</summary>
    private static async Task<byte[]?> LireAvecLimiteAsync(Stream flux, int limite)
    {
        using var memoire = new MemoryStream();
        var tampon = new byte[81920];
        int lu;
        while ((lu = await flux.ReadAsync(tampon)) > 0)
        {
            if (memoire.Length + lu > limite)
            {
                return null;
            }

            memoire.Write(tampon, 0, lu);
        }

        return memoire.ToArray();
    }

    private async void SurClicTelecharger(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not EnseignantsFicheViewModel viewModel) return;
        if ((sender as Control)?.DataContext is not DocumentCarte carte) return;

        try
        {
            var contenu = await viewModel.TelechargerDocumentAsync(carte);
            if (contenu is null) return;

            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel is null) return;

            var cible = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Enregistrer le document",
                SuggestedFileName = ValidationDocumentEnseignant.NettoyerNom(contenu.Value.NomFichier),
            });
            if (cible is null) return;

            try
            {
                await using var flux = await cible.OpenWriteAsync();
                await flux.WriteAsync(contenu.Value.Contenu);
                viewModel.SignalerResultatEnregistrement(true, cible.Name);
            }
            catch (Exception)
            {
                viewModel.SignalerResultatEnregistrement(false, cible.Name);
            }
        }
        catch (Exception)
        {
            viewModel.SignalerResultatEnregistrement(false, carte.NomFichier ?? carte.Libelle);
        }
    }
}
