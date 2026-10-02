using System;
using System.Collections.Generic;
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

namespace GenieSoft.Client.ViewModels.Eleves;

/// <summary>Les 3 positions du segmented control de statut (Task 3) : Tous,
/// Actifs, Inactifs — remplace les 2 chips décoratives "Cycle : Secondaire" /
/// "Statut : Actif" qui ne filtraient jamais rien.</summary>
public enum FiltreStatutEleve { Tous, Actifs, Inactifs }

/// <summary>
/// Alimente ElevesListeView avec les élèves réels de l'établissement du
/// poste (GET /api/eleves via <see cref="ServiceEleves"/>). Task 3 a retiré
/// les 2 chips décoratives "Cycle : Secondaire" / "Statut : Actif" (aucune
/// ne filtrait quoi que ce soit) au profit d'un vrai filtre à 3 positions
/// (<see cref="FiltreStatut"/>) qui pilote <see cref="LignesAffichees"/>,
/// la collection réellement liée par la ListBox — <see cref="Lignes"/> reste
/// la source de vérité complète, jamais filtrée elle-même. Recherche, tri de
/// colonne, densité et pagination restent VISUELS SEULEMENT : aucun endpoint
/// ne les prend en charge encore (voir backend/README.md — aucune liste
/// n'est paginée). Le seul autre comportement câblé de bout en bout, en plus
/// du chargement et du filtre, est la sélection multiple -> barre de
/// sélection groupée — et le bouton "Nouvel élève"
/// (<see cref="IDemandeNavigation"/>, même contrat qu'AppShell.NavigationDemandee).
///
/// Filtre par classe (2026-09-20) : quand la navigation vient du bouton
/// "Voir les élèves" d'une classe (ClassesListeView/ClassesFicheView), la
/// liste arrive pré-filtrée sur cette classe (<see cref="FiltreClasseActif"/>,
/// résolu via Inscriptions croisées avec ClasseId) — se combine avec
/// <see cref="FiltreStatut"/> plutôt que de le remplacer, et se referme
/// sans recharger depuis l'Api (<see cref="RetirerFiltreClasseCommand"/>).
/// </summary>
public partial class ElevesListeViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IEleveRepository _serviceEleves;
    private readonly IStatutEleveRepository _serviceStatutsEleves;
    private readonly IInscriptionRepository _serviceInscriptions;

    /// <summary>Classe sur laquelle filtrer, consommée une seule fois au
    /// constructeur depuis <see cref="ContexteFiltreClasseEleves"/> (même
    /// patron que ContexteFicheEleve) — persiste ensuite dans ce champ pour
    /// survivre aux rechargements déclenchés par Archiver/Réactiver.</summary>
    private Guid? _filtreClasseId;

    /// <summary>Identifiants des élèves inscrits dans <see cref="_filtreClasseId"/>,
    /// résolus une fois par ChargerElevesAsync via IInscriptionRepository — null
    /// quand aucun filtre de classe n'est actif (cas courant : pas de coût
    /// supplémentaire).</summary>
    private HashSet<Guid>? _elevesDeLaClasseFiltree;

    /// <summary>Vrai quand la liste arrive filtrée sur une classe (bouton
    /// "Voir les élèves" de ClassesListeView/ClassesFicheView) — pilote le
    /// bandeau "Filtré par classe : X" d'ElevesListeView.axaml.</summary>
    [ObservableProperty]
    public partial bool FiltreClasseActif { get; set; }

    [ObservableProperty]
    public partial string FiltreClasseNom { get; set; } = string.Empty;

    /// <summary>Referme le bandeau de filtre par classe, sans recharger
    /// depuis l'Api : <see cref="_elevesDeLaClasseFiltree"/> est déjà en
    /// mémoire, il suffit de ne plus l'appliquer.</summary>
    [RelayCommand]
    private void RetirerFiltreClasse()
    {
        _filtreClasseId = null;
        _elevesDeLaClasseFiltree = null;
        FiltreClasseActif = false;
        AppliquerFiltre();
    }

    public ObservableCollection<EleveLigne> Lignes { get; } = [];

    /// <summary>Sous-ensemble de <see cref="Lignes"/> retenu par
    /// <see cref="FiltreStatut"/> — c'est cette collection, et non
    /// <see cref="Lignes"/>, qu'ItemsSource de la ListBox lie désormais.</summary>
    public ObservableCollection<EleveLigne> LignesAffichees { get; } = [];

    /// <summary>Position du segmented control de statut (Tous/Actifs/Inactifs,
    /// eleves.html:103-106 revu Task 3). Recalcule <see cref="LignesAffichees"/>
    /// à chaque changement.</summary>
    [ObservableProperty]
    public partial FiltreStatutEleve FiltreStatut { get; set; } = FiltreStatutEleve.Tous;

    partial void OnFiltreStatutChanged(FiltreStatutEleve value) => AppliquerFiltre();

    private void AppliquerFiltre()
    {
        var visibles = FiltreStatut switch
        {
            FiltreStatutEleve.Actifs => Lignes.Where(l => l.Actif),
            FiltreStatutEleve.Inactifs => Lignes.Where(l => !l.Actif),
            _ => Lignes.AsEnumerable(),
        };

        if (_elevesDeLaClasseFiltree is { } elevesDeLaClasse)
        {
            visibles = visibles.Where(l => elevesDeLaClasse.Contains(l.Id));
        }

        if (!string.IsNullOrWhiteSpace(TermeRecherche))
        {
            visibles = visibles.Where(l =>
                l.Nom.Contains(TermeRecherche, StringComparison.OrdinalIgnoreCase) ||
                l.Matricule.Contains(TermeRecherche, StringComparison.OrdinalIgnoreCase));
        }

        LignesAffichees.Clear();
        foreach (var ligne in visibles) LignesAffichees.Add(ligne);

        // Bloc "Élèves archivés récemment" (Task 5) : INDÉPENDANT de
        // FiltreStatut à dessein — toujours les (jusqu'à 5) derniers élèves
        // inactifs de Lignes, même quand FiltreStatut ne montre que les
        // actifs, pour que l'utilisateur puisse réactiver un élève sans
        // changer de filtre (voir
        // LeBlocAttentionMontreLesInactifsQuelQueSoitLeFiltreActif).
        ElevesArchivesRecemment.Clear();
        foreach (var ligne in Lignes.Where(l => !l.Actif).Take(5)) ElevesArchivesRecemment.Add(ligne);
    }

    /// <summary>Élèves inactifs les plus récents (jusqu'à 5), recalculés à
    /// chaque <see cref="AppliquerFiltre"/> — visible quel que soit
    /// <see cref="FiltreStatut"/>, pour permettre une réactivation en un clic
    /// (<see cref="ReactiverCommand"/>) sans quitter la vue "Actifs".</summary>
    public ObservableCollection<EleveLigne> ElevesArchivesRecemment { get; } = [];

    /// <summary>Replié/déplié du bloc "Élèves archivés récemment" —
    /// <see cref="BasculerBlocAttentionCommand"/> l'inverse.</summary>
    [ObservableProperty]
    public partial bool BlocAttentionDeplie { get; set; }

    /// <summary>Élève actuellement consultée dans le volet latéral (Task 6) —
    /// liée en TwoWay à ListBox.SelectedItem (ElevesListeView.axaml) : cliquer
    /// une ligne, ou naviguer au clavier (↑/↓) une fois le focus sur la liste,
    /// met à jour cette propriété et ouvre/déplace le volet. Null referme le
    /// volet (voir <see cref="FermerConsultationCommand"/>).</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OuvrirFicheCompleteCommand))]
    public partial EleveLigne? LigneConsultee { get; set; }

    /// <summary>Referme le volet de consultation (bouton "X" du volet).</summary>
    [RelayCommand]
    private void FermerConsultation() => LigneConsultee = null;

    /// <summary>Bouton "Ouvrir la fiche complète" du volet : transmet
    /// <see cref="LigneConsultee"/> à ElevesFicheViewModel via
    /// <see cref="ContexteFicheEleve"/> (lu une seule fois par son
    /// constructeur) puis demande la navigation vers la route
    /// "eleves-fiche" déjà enregistrée dans MainViewModel.</summary>
    [RelayCommand(CanExecute = nameof(PeutOuvrirFicheComplete))]
    private void OuvrirFicheComplete()
    {
        if (LigneConsultee is null) return;
        ContexteFicheEleve.Prochain = LigneConsultee;
        NavigationDemandee?.Invoke(this, "eleves-fiche");
    }

    private bool PeutOuvrirFicheComplete() => LigneConsultee is not null;

    /// <summary>"Voir la fiche" (menu "…" de chaque ligne) : même
    /// destination que "Ouvrir la fiche complète" du volet, mais depuis le
    /// menu de ligne, sans passer par LigneConsultee.</summary>
    [RelayCommand]
    private void VoirLaFiche(EleveLigne ligne)
    {
        ContexteFicheEleve.Prochain = ligne;
        NavigationDemandee?.Invoke(this, "eleves-fiche");
    }

    /// <summary>"Modifier" (menu "…" de chaque ligne) : ouvre la modale
    /// "Modifier un élève" (voir ModifierEleveViewModel) et recharge la
    /// liste si elle a été enregistrée.</summary>
    [RelayCommand]
    private async Task ModifierEleveAsync(EleveLigne ligne)
    {
        var vm = new ModifierEleveViewModel(ligne, _serviceEleves, ConteneurApplication.Fournisseur.GetRequiredService<IServicePhotoEleve>());
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            await ChargerElevesAsync();
        }
    }

    /// <summary>"Carte scolaire" (menu "…" de chaque ligne) : navigue vers
    /// la carte scolaire réelle de cet élève (voir CarteScolaireViewModel).</summary>
    [RelayCommand]
    private void VoirCarteScolaire(EleveLigne ligne)
    {
        ContexteDocumentEleve.Prochain = ligne;
        NavigationDemandee?.Invoke(this, "eleves-carte-scolaire");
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

    /// <summary>Champ de recherche de la barre d'outils : filtre
    /// <see cref="LignesAffichees"/> par nom/prénom (<see cref="EleveLigne.Nom"/>,
    /// déjà "Prenom Nom" combiné) ou matricule, insensible à la casse — pas
    /// d'aller-retour Api, <see cref="Lignes"/> est déjà chargée en entier
    /// (2026-09-30, corrige #8 : la saisie fonctionnait déjà comme un champ de
    /// texte ordinaire, mais ne filtrait jamais rien).</summary>
    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    partial void OnTermeRechercheChanged(string value) => AppliquerFiltre();

    /// <summary>Nombre de lignes actuellement cochées. Recalculé par
    /// <see cref="RecalculerSelection"/> à chaque changement de
    /// <see cref="EleveLigne.EstSelectionne"/> sur n'importe quelle ligne.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    /// <summary>Visibilité de la barre de sélection groupée : apparaît dès qu'au moins une ligne est cochée.</summary>
    public bool BarreSelectionVisible => NombreSelectionnes > 0;

    public string TexteSelection => $"{NombreSelectionnes} élève(s) sélectionné(s)";

    [ObservableProperty]
    public partial string TexteEnTete { get; set; } = "Chargement…";

    [ObservableProperty]
    public partial string TexteToolbar { get; set; } = "…";

    [ObservableProperty]
    public partial string TexteAffichage { get; set; } = string.Empty;

    /// <summary>Case "tout sélectionner" de l'en-tête. Cochée seulement quand TOUTES les lignes le sont.</summary>
    public bool ToutSelectionne
    {
        get => Lignes.Count > 0 && Lignes.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in Lignes) ligne.EstSelectionne = value;
        }
    }

    public ElevesListeViewModel() : this(ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IStatutEleveRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>())
    {
    }

    public ElevesListeViewModel(IEleveRepository serviceEleves, IStatutEleveRepository serviceStatutsEleves, IInscriptionRepository serviceInscriptions)
    {
        _serviceEleves = serviceEleves;
        _serviceStatutsEleves = serviceStatutsEleves;
        _serviceInscriptions = serviceInscriptions;

        if (ContexteFiltreClasseEleves.Prochain is { } filtre)
        {
            ContexteFiltreClasseEleves.Prochain = null;
            _filtreClasseId = filtre.ClasseId;
            FiltreClasseNom = filtre.ClasseNom;
            FiltreClasseActif = true;
        }

        _ = ChargerElevesAsync();
    }

    private async Task ChargerElevesAsync()
    {
        EstChargement = true;
        ErreurChargement = null;
        LigneConsultee = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter la liste des élèves.";
            EstChargement = false;
            MettreAJourTextesCompteur();
            return;
        }

        try
        {
            var eleves = await _serviceEleves.ObtenirElevesAsync(CancellationToken.None);

            if (_filtreClasseId is { } classeId)
            {
                var inscriptions = await _serviceInscriptions.ObtenirInscriptionsAsync(CancellationToken.None);
                _elevesDeLaClasseFiltree = inscriptions.Where(i => i.ClasseId == classeId).Select(i => i.EleveId).ToHashSet();
            }

            Lignes.Clear();
            foreach (var eleve in eleves)
            {
                var ligne = new EleveLigne(
                    eleve.Id, eleve.Prenom, eleve.Nom, eleve.NumeroMatricule, eleve.Actif, eleve.DateNaissance ?? default, eleve.Sexe,
                    eleve.LieuNaissance, eleve.EtablissementPrecedent, eleve.PhotoNomFichier);
                ligne.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(EleveLigne.EstSelectionne)) RecalculerSelection();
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
            0 => "Aucun élève inscrit",
            1 => "1 élève inscrit",
            _ => $"{n} élèves inscrits",
        };
        TexteToolbar = $"{n} sur {n}";
        TexteAffichage = n == 0 ? "Aucun élève" : $"Affichage de 1 à {n} sur {n} élèves";
    }

    private void RecalculerSelection()
    {
        NombreSelectionnes = Lignes.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    /// <summary>eleves.html:395, data-bulk-clear : décoche toutes les lignes,
    /// ce qui referme la barre par le même chemin que n'importe quel
    /// décochage individuel (RecalculerSelection, via l'abonnement du
    /// constructeur).</summary>
    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var ligne in Lignes) ligne.EstSelectionne = false;
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void NaviguerVersNouvelEleve() => NavigationDemandee?.Invoke(this, "eleves-nouveau");

    [RelayCommand]
    private void NaviguerVersNouvelleInscription() => NavigationDemandee?.Invoke(this, "eleves-inscription");

    /// <summary>Archive un élève : demande confirmation (docs/superpowers/specs/
    /// 2026-09-18-modal-host-avalonia-design.md), puis appelle réellement
    /// POST /api/eleves/{id}/changer-statut vers le statut de code "INACTIF".
    /// Ces statuts sont des données de référence propres à chaque
    /// établissement — si aucun n'a ce code, l'action échoue avec un message
    /// explicite plutôt qu'une supposition silencieuse.</summary>
    [RelayCommand]
    private async Task ArchiverAsync(EleveLigne ligne)
    {
        await ServiceModal.Instance.ConfirmerAsync(
            "Archiver cet élève ?",
            // Reformulé (revue finale, Fix 6) : la formulation précédente
            // ("… peut être annulée plus tard depuis sa fiche") promettait un
            // chemin d'UI concret qui n'existe pas encore — ElevesFicheViewModel
            // n'a aujourd'hui AUCUNE commande câblée, donc aucun moyen réel
            // de réactiver un élève depuis cet écran. Le message ci-dessous
            // ne promet plus qu'un état ("restera consultable") et une
            // possibilité future ("pourra être réactivé plus tard"), sans
            // pointer vers un écran précis.
            $"{ligne.Nom} ({ligne.Matricule}) sera marqué comme inactif. Il restera consultable et pourra être réactivé plus tard.",
            async ct =>
            {
                var statuts = await _serviceStatutsEleves.ObtenirStatutsElevesAsync(ct);
                var statutInactif = statuts.FirstOrDefault(s => s.Code == "INACTIF");
                if (statutInactif is null)
                {
                    throw new AppelApiEchoueException(
                        "Aucun statut « Inactif » n'est configuré pour cet établissement — impossible d'archiver.");
                }

                await _serviceEleves.ChangerStatutAsync(ligne.Id, statutInactif.Id, ct);
                await ChargerElevesAsync();
            },
            texteConfirmer: "Archiver",
            destructif: true);
    }

    /// <summary>Ouvre/ferme le bloc "Élèves archivés récemment" (aucun état
    /// persisté, purement visuel — se referme si la vue est recréée).</summary>
    [RelayCommand]
    private void BasculerBlocAttention() => BlocAttentionDeplie = !BlocAttentionDeplie;

    /// <summary>Réactive un élève : appelle réellement POST
    /// /api/eleves/{id}/changer-statut vers le statut de code "ACTIF" — SANS
    /// confirmation (contrairement à <see cref="ArchiverAsync"/>) : réactiver
    /// n'est pas destructif (contraintes globales du plan SDD), donc pas de
    /// ServiceModal.ConfirmerAsync ici.</summary>
    [RelayCommand]
    private async Task ReactiverAsync(EleveLigne ligne)
    {
        ligne.EstEnCoursDeReactivation = true;
        try
        {
            var statuts = await _serviceStatutsEleves.ObtenirStatutsElevesAsync(CancellationToken.None);
            var statutActif = statuts.FirstOrDefault(s => s.Code == "ACTIF");
            if (statutActif is null)
            {
                ErreurChargement = "Aucun statut « Actif » n'est configuré pour cet établissement — impossible de réactiver.";
                return;
            }

            await _serviceEleves.ChangerStatutAsync(ligne.Id, statutActif.Id, CancellationToken.None);
            await ChargerElevesAsync();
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
            ligne.EstEnCoursDeReactivation = false;
        }
    }
}
