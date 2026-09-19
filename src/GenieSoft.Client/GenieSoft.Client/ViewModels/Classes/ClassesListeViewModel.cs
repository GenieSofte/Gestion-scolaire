using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Classes;

/// <summary>
/// Alimente ClassesListeView avec les classes réelles de l'établissement du
/// poste (GET /api/classes via <see cref="ServiceClasses"/>), groupées par
/// cycle (Primaire/Collège/Lycée — le vrai enum Cycle, pas les deux
/// collections figées ClassesCollege/ClassesLycee de la première
/// transcription) : un groupe vide reste caché plutôt que d'afficher un
/// titre de section au-dessus d'une grille vide.
///
/// Recherche (classes.html:89-92) non fonctionnelle, comme les listes
/// Élèves/Enseignants : TermeRecherche reste liée pour que la saisie
/// fonctionne comme un champ de texte ordinaire, sans filtrer aucune carte —
/// dans classes.html, le filtrage est exécuté par un script inline propre à
/// cet écran (:489-513), hors périmètre de la transcription Avalonia. Le
/// menu "…" et le bouton "Voir la classe" de chaque carte (purement locaux,
/// jamais liés à une donnée réelle même avant ce câblage) restent eux aussi
/// affichés dans la vue — voir ClassesListeView.axaml.
///
/// Retravaillé le 2026-09-20 pour aligner cet écran sur le patron déjà
/// validé d'ElevesListeViewModel/EnseignantsListeViewModel : cliquer une
/// carte (voir ClassesListeView.axaml.cs, SurClicCarte — un ItemsControl n'a
/// pas de SelectedItem comme une ListBox) ouvre un volet de consultation
/// flottant (<see cref="CarteConsultee"/>) qui donne accès à la fiche
/// complète via <see cref="ContexteFicheClasse"/> et la route
/// "classes-fiche".
///
/// Retravaillé une seconde fois le même jour pour enrichir chaque carte de
/// deux données réelles supplémentaires (voir le commentaire de tête de
/// ClasseCarte pour le détail et le "Salle" volontairement laissé de côté) :
/// titulaire (professeur principal + matière, via
/// IAffectationEnseignantRepository + IEnseignantRepository +
/// IMatiereRepository) et effectif réel (via IInscriptionRepository). Les 4
/// appels sont lancés en parallèle (Task.WhenAll) puis croisés en mémoire —
/// aucun endpoint dédié "classes avec effectif" n'existe côté Api.
/// </summary>
public partial class ClassesListeViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IClasseRepository _serviceClasses;
    private readonly IAffectationEnseignantRepository _serviceAffectations;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IEnseignantRepository _serviceEnseignants;

    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    /// <summary>Classe actuellement consultée dans le volet latéral — posée
    /// par ClassesListeView.axaml.cs (SurClicCarte) au clic sur une carte.
    /// Null referme le volet. Même patron que
    /// ElevesListeViewModel.LigneConsultee/EnseignantsListeViewModel.LigneConsultee.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OuvrirFicheCompleteCommand))]
    public partial ClasseCarte? CarteConsultee { get; set; }

    /// <summary>Referme le volet de consultation (bouton "X" du volet).</summary>
    [RelayCommand]
    private void FermerConsultation() => CarteConsultee = null;

    /// <summary>Bouton "Ouvrir la fiche complète" du volet : transmet
    /// <see cref="CarteConsultee"/> à ClassesFicheViewModel via
    /// <see cref="ContexteFicheClasse"/> puis demande la navigation vers la
    /// route "classes-fiche" enregistrée dans MainViewModel.</summary>
    [RelayCommand(CanExecute = nameof(PeutOuvrirFicheComplete))]
    private void OuvrirFicheComplete()
    {
        if (CarteConsultee is null) return;
        ContexteFicheClasse.Prochain = CarteConsultee;
        NavigationDemandee?.Invoke(this, "classes-fiche");
    }

    private bool PeutOuvrirFicheComplete() => CarteConsultee is not null;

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

    public ObservableCollection<ClasseCarte> ClassesPrimaire { get; } = [];
    public ObservableCollection<ClasseCarte> ClassesCollege { get; } = [];
    public ObservableCollection<ClasseCarte> ClassesLycee { get; } = [];

    [ObservableProperty]
    public partial bool GroupePrimaireVisible { get; set; }

    [ObservableProperty]
    public partial bool GroupeCollegeVisible { get; set; }

    [ObservableProperty]
    public partial bool GroupeLyceeVisible { get; set; }

    public ClassesListeViewModel()
        : this(new ServiceClasses(), new ServiceAffectationsEnseignants(), new ServiceInscriptions(), new ServiceMatieres(), new ServiceEnseignants())
    {
    }

    public ClassesListeViewModel(
        IClasseRepository serviceClasses,
        IAffectationEnseignantRepository serviceAffectations,
        IInscriptionRepository serviceInscriptions,
        IMatiereRepository serviceMatieres,
        IEnseignantRepository serviceEnseignants)
    {
        _serviceClasses = serviceClasses;
        _serviceAffectations = serviceAffectations;
        _serviceInscriptions = serviceInscriptions;
        _serviceMatieres = serviceMatieres;
        _serviceEnseignants = serviceEnseignants;
        _ = ChargerClassesAsync();
    }

    private async Task ChargerClassesAsync()
    {
        EstChargement = true;
        ErreurChargement = null;
        CarteConsultee = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter la liste des classes.";
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheAffectations = _serviceAffectations.ObtenirAffectationsEnseignantsAsync(ct);
            var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            await Task.WhenAll(tacheClasses, tacheAffectations, tacheInscriptions, tacheMatieres, tacheEnseignants);

            var classes = tacheClasses.Result;
            var nomsEnseignants = tacheEnseignants.Result.ToDictionary(e => e.Id, e => $"{e.Prenom} {e.Nom}");
            var nomsMatieres = tacheMatieres.Result.ToDictionary(m => m.Id, m => m.Nom);
            var titulairesParClasse = tacheAffectations.Result
                .Where(a => a.ProfesseurPrincipal)
                .GroupBy(a => a.ClasseId)
                .ToDictionary(g => g.Key, g => g.First());
            var effectifsParClasse = tacheInscriptions.Result
                .GroupBy(i => i.ClasseId)
                .ToDictionary(g => g.Key, g => g.Count());

            ClassesPrimaire.Clear();
            ClassesCollege.Clear();
            ClassesLycee.Clear();

            foreach (var classe in classes)
            {
                string? titulaireNom = null;
                string? titulaireMatiere = null;
                if (titulairesParClasse.TryGetValue(classe.Id, out var affectation))
                {
                    nomsEnseignants.TryGetValue(affectation.EnseignantId, out titulaireNom);
                    nomsMatieres.TryGetValue(affectation.MatiereId, out titulaireMatiere);
                }

                var effectif = effectifsParClasse.GetValueOrDefault(classe.Id, 0);

                var carte = new ClasseCarte(classe.Id, classe.Nom, classe.TypeEnseignement, classe.Capacite,
                    titulaireNom, titulaireMatiere, effectif);
                switch (classe.Cycle)
                {
                    case CycleApi.Primaire: ClassesPrimaire.Add(carte); break;
                    case CycleApi.College: ClassesCollege.Add(carte); break;
                    case CycleApi.Lycee: ClassesLycee.Add(carte); break;
                }
            }

            GroupePrimaireVisible = ClassesPrimaire.Count > 0;
            GroupeCollegeVisible = ClassesCollege.Count > 0;
            GroupeLyceeVisible = ClassesLycee.Count > 0;

            TexteEnTete = classes.Count switch
            {
                0 => "Aucune classe",
                1 => "1 classe",
                _ => $"{classes.Count} classes",
            };
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
        }
        finally
        {
            EstChargement = false;
        }
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void NaviguerVersNouvelleClasse() => NavigationDemandee?.Invoke(this, "classes-nouveau");
}
