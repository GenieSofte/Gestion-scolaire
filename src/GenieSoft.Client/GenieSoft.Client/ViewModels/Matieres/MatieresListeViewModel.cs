using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Matieres;

/// <summary>
/// Alimente MatieresListeView avec les matières réelles de l'établissement du
/// poste (GET /api/matieres via <see cref="ServiceMatieres"/>).
///
/// Recherche (matieres.html:92, data-table-search), tri de colonne et chip de
/// filtre "Cycle : Collège" (matieres.html:100) sont VISUELS SEULEMENT, comme
/// pour EnseignantsListeViewModel/ElevesListeViewModel : ce sont des
/// comportements purement client, jamais liés à une donnée réelle même avant
/// le câblage Api (app.js hors périmètre de la transcription Avalonia), donc
/// aucune régression à corriger en les gardant. Sélection multiple -> barre
/// de sélection groupée conservée de même.
/// </summary>
public partial class MatieresListeViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IMatiereRepository _serviceMatieres;

    public ObservableCollection<MatiereLigne> Lignes { get; } = [];

    /// <summary>Champ de recherche de la barre d'outils (matieres.html:92,
    /// data-table-search) : lié pour que la saisie fonctionne comme un champ
    /// de texte ordinaire, mais ne filtre aucune ligne.</summary>
    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    /// <summary>Chip "Cycle : Collège" (matieres.html:100). Un seul filtre
    /// actif sur cet écran, comme EnseignantsListeViewModel.FiltreStatutVisible.
    /// Purement local : Cycle n'existe pas côté Api (MatiereDto), mais ce
    /// chip ne prétend afficher aucune donnée d'une matière en particulier —
    /// contrairement aux colonnes Cycle/Coefficient/Enseignants du tableau
    /// (voir MatiereLigne), retirées, lui n'affiche jamais rien de "faux" :
    /// son retrait n'a donc aucun rapport avec cette limite Api, restauré.</summary>
    [ObservableProperty]
    public partial bool FiltreCycleVisible { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool AErreur => ErreurChargement is not null;

    [ObservableProperty]
    public partial string TexteEnTete { get; set; } = "Chargement…";

    [ObservableProperty]
    public partial string TexteToolbar { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteTotal { get; set; } = string.Empty;

    /// <summary>Nombre de lignes actuellement cochées. Recalculé par
    /// <see cref="RecalculerSelection"/> à chaque changement de
    /// <see cref="MatiereLigne.EstSelectionne"/> sur n'importe quelle ligne.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    /// <summary>Visibilité de la barre de sélection groupée (matieres.html:285,
    /// data-bulk-bar hidden au départ) : apparaît dès qu'au moins une ligne
    /// est cochée.</summary>
    public bool BarreSelectionVisible => NombreSelectionnes > 0;

    /// <summary>Texte de la barre (matieres.html:286, bulk-bar-count).</summary>
    public string TexteSelection => $"{NombreSelectionnes} matière(s) sélectionnée(s)";

    /// <summary>Case "tout sélectionner" de l'en-tête (matieres.html:107,
    /// data-select-all), même simplification qu'EnseignantsListeViewModel.ToutSelectionne
    /// (pas d'état indéterminé).</summary>
    public bool ToutSelectionne
    {
        get => Lignes.Count > 0 && Lignes.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in Lignes) ligne.EstSelectionne = value;
        }
    }

    public MatieresListeViewModel() : this(new ServiceMatieresLocal())
    {
    }

    public MatieresListeViewModel(IMatiereRepository serviceMatieres)
    {
        _serviceMatieres = serviceMatieres;
        _ = ChargerMatieresAsync();
    }

    private async Task ChargerMatieresAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter la liste des matières.";
            EstChargement = false;
            return;
        }

        try
        {
            var matieres = await _serviceMatieres.ObtenirMatieresAsync(CancellationToken.None);

            Lignes.Clear();
            foreach (var matiere in matieres)
            {
                var ligne = new MatiereLigne(matiere.Nom, matiere.Code);
                ligne.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(MatiereLigne.EstSelectionne)) RecalculerSelection();
                };
                Lignes.Add(ligne);
            }

            TexteEnTete = matieres.Count switch
            {
                0 => "Aucune matière",
                1 => "1 matière",
                _ => $"{matieres.Count} matières",
            };
            TexteToolbar = $"{matieres.Count} sur {matieres.Count}";
            TexteTotal = matieres.Count switch
            {
                0 => "Aucune matière au total",
                1 => "1 matière au total",
                _ => $"{matieres.Count} matières au total",
            };
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
        }
        catch (DomainException ex)
        {
            ErreurChargement = ex.Message;
        }
        finally
        {
            EstChargement = false;
        }
    }

    private void RecalculerSelection()
    {
        NombreSelectionnes = Lignes.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    [RelayCommand]
    private void RetirerFiltreCycle() => FiltreCycleVisible = false;

    /// <summary>matieres.html:289, data-bulk-clear : décoche toutes les
    /// lignes, ce qui referme la barre par le même chemin que n'importe quel
    /// décochage individuel (RecalculerSelection, via l'abonnement posé au
    /// chargement).</summary>
    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var ligne in Lignes) ligne.EstSelectionne = false;
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void NaviguerVersNouvelleMatiere() => NavigationDemandee?.Invoke(this, "matieres-nouveau");
}
