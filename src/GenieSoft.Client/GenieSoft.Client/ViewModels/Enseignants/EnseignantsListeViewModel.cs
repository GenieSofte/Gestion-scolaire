using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Enseignants;

/// <summary>
/// Alimente EnseignantsListeView avec les enseignants réels de
/// l'établissement du poste (GET /api/enseignants via
/// <see cref="ServiceEnseignants"/>) — fusion du câblage Api réel avec la
/// chip de filtre visuelle (enseignants.html:100) déjà construite : purement
/// locale, jamais liée à une donnée réelle même avant ce câblage, donc rien
/// ne justifiait de la retirer en même temps que les données en dur (même
/// raisonnement qu'ElevesListeViewModel, Phase C, commit 6a78c5f).
///
/// Recherche, tri de colonne, densité et pagination restent VISUELS
/// SEULEMENT : aucun endpoint ne les prend en charge encore (voir
/// backend/README.md — aucune liste n'est paginée). Le seul comportement
/// câblé de bout en bout, en plus du chargement, est la sélection multiple
/// -> barre de sélection groupée — et, maintenant, le bouton "Nouvel
/// enseignant" (<see cref="IDemandeNavigation"/>, même contrat
/// qu'AppShell.NavigationDemandee).
/// </summary>
public partial class EnseignantsListeViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IEnseignantRepository _serviceEnseignants;

    public ObservableCollection<EnseignantLigne> Lignes { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? ErreurChargement { get; set; }

    /// <summary>Vrai quand le chargement est terminé et n'a pas échoué — condition d'affichage du tableau.</summary>
    public bool EstPret => !EstChargement && ErreurChargement is null;

    /// <summary>Vrai quand le chargement a échoué — condition d'affichage du message d'erreur.</summary>
    public bool AErreur => ErreurChargement is not null;

    /// <summary>Champ de recherche de la barre d'outils (enseignants.html:92,
    /// data-table-search) : lié pour que la saisie fonctionne comme un champ
    /// de texte ordinaire, mais ne filtre aucune ligne (aucun endpoint de
    /// recherche encore).</summary>
    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    /// <summary>Chip "Statut : Titulaire" (enseignants.html:100). Purement
    /// locale et sans rapport avec l'Api : son retrait reste visuel, comme
    /// avant le câblage réel de la liste elle-même.</summary>
    [ObservableProperty]
    public partial bool FiltreStatutVisible { get; set; } = true;

    /// <summary>Nombre de lignes actuellement cochées. Recalculé par
    /// <see cref="RecalculerSelection"/> à chaque changement de
    /// <see cref="EnseignantLigne.EstSelectionne"/> sur n'importe quelle ligne.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    /// <summary>Visibilité de la barre de sélection groupée (enseignants.html:323,
    /// data-bulk-bar hidden au départ) : apparaît dès qu'au moins une ligne est cochée.</summary>
    public bool BarreSelectionVisible => NombreSelectionnes > 0;

    /// <summary>Texte de la barre (enseignants.html:324, bulk-bar-count).</summary>
    public string TexteSelection => $"{NombreSelectionnes} enseignant(s) sélectionné(s)";

    [ObservableProperty]
    public partial string TexteEnTete { get; set; } = "Chargement…";

    [ObservableProperty]
    public partial string TexteToolbar { get; set; } = "…";

    [ObservableProperty]
    public partial string TexteAffichage { get; set; } = string.Empty;

    /// <summary>Case "tout sélectionner" de l'en-tête (enseignants.html:107,
    /// data-select-all), même simplification qu'ElevesListeViewModel.ToutSelectionne
    /// (pas d'état indéterminé).</summary>
    public bool ToutSelectionne
    {
        get => Lignes.Count > 0 && Lignes.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in Lignes) ligne.EstSelectionne = value;
        }
    }

    public EnseignantsListeViewModel() : this(new ServiceEnseignantsLocal())
    {
    }

    public EnseignantsListeViewModel(IEnseignantRepository serviceEnseignants)
    {
        _serviceEnseignants = serviceEnseignants;
        _ = ChargerEnseignantsAsync();
    }

    private async Task ChargerEnseignantsAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter la liste des enseignants.";
            EstChargement = false;
            MettreAJourTextesCompteur();
            return;
        }

        try
        {
            var enseignants = await _serviceEnseignants.ObtenirEnseignantsAsync(CancellationToken.None);

            Lignes.Clear();
            foreach (var enseignant in enseignants)
            {
                var ligne = new EnseignantLigne(enseignant.Id, enseignant.Prenom, enseignant.Nom, enseignant.Actif);
                ligne.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(EnseignantLigne.EstSelectionne)) RecalculerSelection();
                };
                Lignes.Add(ligne);
            }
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
            MettreAJourTextesCompteur();
            OnPropertyChanged(nameof(ToutSelectionne));
        }
    }

    private void MettreAJourTextesCompteur()
    {
        var n = Lignes.Count;
        TexteEnTete = n switch
        {
            0 => "Aucun enseignant",
            1 => "1 enseignant",
            _ => $"{n} enseignants",
        };
        TexteToolbar = $"{n} sur {n}";
        TexteAffichage = n == 0 ? "Aucun enseignant" : $"Affichage de 1 à {n} sur {n} enseignants";
    }

    private void RecalculerSelection()
    {
        NombreSelectionnes = Lignes.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    [RelayCommand]
    private void RetirerFiltreStatut() => FiltreStatutVisible = false;

    /// <summary>enseignants.html:327, data-bulk-clear : décoche toutes les
    /// lignes, ce qui referme la barre par le même chemin que n'importe quel
    /// décochage individuel (RecalculerSelection, via l'abonnement posé dans
    /// ChargerEnseignantsAsync).</summary>
    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var ligne in Lignes) ligne.EstSelectionne = false;
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void NaviguerVersNouvelEnseignant() => NavigationDemandee?.Invoke(this, "enseignants-nouveau");
}
