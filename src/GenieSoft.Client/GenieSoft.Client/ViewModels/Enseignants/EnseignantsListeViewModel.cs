using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Enseignants;

/// <summary>Les 3 positions du segmented control de statut, même idiome que
/// FiltreStatutEleve (Eleves/ElevesListeViewModel).</summary>
public enum FiltreStatutEnseignant { Tous, Actifs, Inactifs }

/// <summary>
/// Alimente EnseignantsListeView avec les enseignants réels de
/// l'établissement du poste (GET /api/enseignants via
/// <see cref="ServiceEnseignants"/>).
///
/// Retravaillé le 2026-09-20 (recommandation UX/UI validée) : le volet
/// latéral flottant précédent (LigneConsultee + OuvrirFicheCompleteCommand)
/// est remplacé par une vraie modale autonome (<see cref="EnseignantApercuViewModel"/>,
/// via le ModalHost) — voir son commentaire de tête. "Modifier", "Emploi du
/// temps" et "Désactiver/Réactiver" deviennent réellement fonctionnels : la
/// modale "Modifier" (PUT /api/enseignants/{id}), la navigation vers
/// l'emploi du temps réel de l'enseignant (ContexteEmploiDuTempsEnseignant),
/// et le changement de statut actif/inactif (PUT /api/enseignants/{id}/statut,
/// confirmé via ServiceModal.ConfirmerAsync).
///
/// Recherche, tri de colonne et pagination restent VISUELS SEULEMENT : aucun
/// endpoint ne les prend en charge encore.
/// </summary>
public partial class EnseignantsListeViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IStatutEnseignantRepository _serviceStatutsEnseignants;

    private System.Collections.Generic.IReadOnlyList<StatutEnseignantApiDto> _statutsDisponibles = [];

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

    /// <summary>Ligne sélectionnée dans la ListBox (TwoWay sur
    /// ListBox.SelectedItem, EnseignantsListeView.axaml) : sélectionner une
    /// ligne ouvre la modale d'aperçu autonome (<see cref="OuvrirApercuAsync"/>),
    /// remise à null par cette même méthode une fois la modale refermée, pour
    /// qu'une resélection de la même ligne rouvre bien la modale.</summary>
    [ObservableProperty]
    public partial EnseignantLigne? LigneConsultee { get; set; }

    partial void OnLigneConsulteeChanged(EnseignantLigne? value)
    {
        if (value is not null) _ = OuvrirApercuAsync(value);
    }

    /// <summary>Ouvre la modale d'aperçu autonome (2026-09-20, remplace le
    /// volet latéral non-modal précédent). Si l'utilisateur clique "Ouvrir la
    /// fiche complète" depuis la modale (Fermer(true)), transmet l'identité
    /// via ContexteFicheEnseignant et demande la navigation — même patron que
    /// l'ancien OuvrirFicheCompleteCommand, déclenché ici après fermeture de
    /// la modale plutôt que par une commande séparée.</summary>
    private async Task OuvrirApercuAsync(EnseignantLigne ligne)
    {
        var vm = new EnseignantApercuViewModel(ligne);
        var ouvrirFiche = await ServiceModal.Instance.OuvrirAsync(vm);
        LigneConsultee = null;

        if (ouvrirFiche == true)
        {
            ContexteFicheEnseignant.Prochain = ligne;
            NavigationDemandee?.Invoke(this, "enseignants-fiche");
        }
    }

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

    public EnseignantsListeViewModel() : this(ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IStatutEnseignantRepository>())
    {
    }

    public EnseignantsListeViewModel(IEnseignantRepository serviceEnseignants, IStatutEnseignantRepository serviceStatutsEnseignants)
    {
        _serviceEnseignants = serviceEnseignants;
        _serviceStatutsEnseignants = serviceStatutsEnseignants;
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
            var ct = CancellationToken.None;
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            var tacheStatuts = _serviceStatutsEnseignants.ObtenirStatutsEnseignantsAsync(ct);
            await Task.WhenAll(tacheEnseignants, tacheStatuts);

            _statutsDisponibles = tacheStatuts.Result;

            Lignes.Clear();
            foreach (var enseignant in tacheEnseignants.Result)
            {
                var ligne = new EnseignantLigne(
                    enseignant.Id, enseignant.Prenom, enseignant.Nom, enseignant.StatutEnseignantId, enseignant.Actif,
                    enseignant.CodeEnseignant, enseignant.Sexe, enseignant.Telephone, enseignant.Qualification, enseignant.Specialite);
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
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurChargement = TraducteurErreurs.VersMessageHumain(ex);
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

    /// <summary>"Modifier" (menu "…" de chaque ligne) : ouvre la modale
    /// "Modifier un enseignant" (voir ModifierEnseignantViewModel) et
    /// recharge la liste si elle a été enregistrée.</summary>
    [RelayCommand]
    private async Task ModifierEnseignantAsync(EnseignantLigne ligne)
    {
        var vm = new ModifierEnseignantViewModel(ligne, _statutsDisponibles, _serviceEnseignants);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            await ChargerEnseignantsAsync();
        }
    }

    /// <summary>"Emploi du temps" (menu "…" de chaque ligne) : navigue vers
    /// l'emploi du temps réel de cet enseignant.</summary>
    [RelayCommand]
    private void VoirEmploiDuTemps(EnseignantLigne ligne)
    {
        ContexteEmploiDuTempsEnseignant.Prochain = (ligne.Id, ligne.Nom);
        NavigationDemandee?.Invoke(this, "enseignants-emploi-du-temps");
    }

    /// <summary>"Désactiver l'enseignant" / "Réactiver" (menu "…" de chaque
    /// ligne) : bascule Enseignant.Actif via PUT /api/enseignants/{id}/statut,
    /// avec confirmation (ServiceModal.ConfirmerAsync, même patron
    /// qu'ElevesListeViewModel.ArchiverAsync), puis recharge la liste.</summary>
    [RelayCommand]
    private async Task BasculerActifAsync(EnseignantLigne ligne)
    {
        var nouvelActif = !ligne.Actif;
        var titre = nouvelActif ? "Réactiver cet enseignant ?" : "Désactiver cet enseignant ?";
        var message = nouvelActif
            ? $"{ligne.Nom} redeviendra actif et apparaîtra de nouveau parmi les enseignants actifs."
            : $"{ligne.Nom} sera marqué comme inactif. Il restera consultable et pourra être réactivé plus tard.";

        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            titre, message,
            ct => _serviceEnseignants.ChangerStatutActifEnseignantAsync(ligne.Id, nouvelActif, ct),
            texteConfirmer: nouvelActif ? "Réactiver" : "Désactiver",
            destructif: !nouvelActif);

        if (confirme)
        {
            await ChargerEnseignantsAsync();
        }
    }
}
