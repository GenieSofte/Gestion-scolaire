using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Enseignants;

/// <summary>Les 3 positions du segmented control de statut, même idiome que
/// FiltreStatutEleve (Eleves/ElevesListeViewModel) — remplace la chip
/// décorative "Statut : Titulaire" et le bouton "Filtrer", tous deux
/// inertes, retirés le 2026-09-19 pour la même raison de cohérence qui a
/// justifié le reste de ce passage (voir le commentaire de tête
/// d'EnseignantsListeView.axaml).</summary>
public enum FiltreStatutEnseignant { Tous, Actifs, Inactifs }

/// <summary>
/// Alimente EnseignantsListeView avec les enseignants réels de
/// l'établissement du poste (GET /api/enseignants via
/// <see cref="ServiceEnseignants"/>). Retravaillé le 2026-09-19 pour aligner
/// cet écran sur le patron déjà validé d'ElevesListeViewModel : filtre
/// segmenté réel (<see cref="FiltreStatut"/>) qui pilote
/// <see cref="LignesAffichees"/> plutôt que la chip décorative d'origine, et
/// volet de consultation flottant (<see cref="LigneConsultee"/>) qui ouvre
/// EnseignantsFicheView avec l'identité réelle via
/// <see cref="ContexteFicheEnseignant"/>.
///
/// PAS d'Archiver/Réactiver ici, à la différence d'ElevesListeViewModel :
/// IEnseignantRepository n'expose aucun ChangerStatutAsync aujourd'hui
/// (contrainte factuelle, pas un choix de conception) — le badge Actif/Inactif
/// reste donc en lecture seule.
///
/// Recherche, tri de colonne et pagination restent VISUELS SEULEMENT : aucun
/// endpoint ne les prend en charge encore (voir backend/README.md — aucune
/// liste n'est paginée). Les comportements câblés de bout en bout sont :
/// chargement, filtre, sélection multiple -> barre de sélection groupée,
/// "Nouvel enseignant" et le volet de consultation.
/// </summary>
public partial class EnseignantsListeViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IEnseignantRepository _serviceEnseignants;

    public ObservableCollection<EnseignantLigne> Lignes { get; } = [];

    /// <summary>Sous-ensemble de <see cref="Lignes"/> retenu par
    /// <see cref="FiltreStatut"/> — c'est cette collection, et non
    /// <see cref="Lignes"/>, que l'ItemsSource de la ListBox lie désormais.</summary>
    public ObservableCollection<EnseignantLigne> LignesAffichees { get; } = [];

    /// <summary>Position du segmented control de statut. Recalcule
    /// <see cref="LignesAffichees"/> à chaque changement.</summary>
    [ObservableProperty]
    public partial FiltreStatutEnseignant FiltreStatut { get; set; } = FiltreStatutEnseignant.Tous;

    partial void OnFiltreStatutChanged(FiltreStatutEnseignant value) => AppliquerFiltre();

    private void AppliquerFiltre()
    {
        var visibles = FiltreStatut switch
        {
            FiltreStatutEnseignant.Actifs => Lignes.Where(l => l.Actif),
            FiltreStatutEnseignant.Inactifs => Lignes.Where(l => !l.Actif),
            _ => Lignes.AsEnumerable(),
        };

        LignesAffichees.Clear();
        foreach (var ligne in visibles) LignesAffichees.Add(ligne);
    }

    /// <summary>Enseignant actuellement consultée dans le volet latéral —
    /// liée en TwoWay à ListBox.SelectedItem (EnseignantsListeView.axaml) :
    /// cliquer une ligne met à jour cette propriété et ouvre/déplace le
    /// volet. Null referme le volet. Même patron qu'ElevesListeViewModel.LigneConsultee.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OuvrirFicheCompleteCommand))]
    public partial EnseignantLigne? LigneConsultee { get; set; }

    /// <summary>Referme le volet de consultation (bouton "X" du volet).</summary>
    [RelayCommand]
    private void FermerConsultation() => LigneConsultee = null;

    /// <summary>Bouton "Ouvrir la fiche complète" du volet : transmet
    /// <see cref="LigneConsultee"/> à EnseignantsFicheViewModel via
    /// <see cref="ContexteFicheEnseignant"/> puis demande la navigation vers
    /// la route "enseignants-fiche" enregistrée dans MainViewModel.</summary>
    [RelayCommand(CanExecute = nameof(PeutOuvrirFicheComplete))]
    private void OuvrirFicheComplete()
    {
        if (LigneConsultee is null) return;
        ContexteFicheEnseignant.Prochain = LigneConsultee;
        NavigationDemandee?.Invoke(this, "enseignants-fiche");
    }

    private bool PeutOuvrirFicheComplete() => LigneConsultee is not null;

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

    public EnseignantsListeViewModel() : this(new ServiceEnseignants())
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
        LigneConsultee = null;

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
        finally
        {
            EstChargement = false;
            MettreAJourTextesCompteur();
            OnPropertyChanged(nameof(ToutSelectionne));
            AppliquerFiltre();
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
