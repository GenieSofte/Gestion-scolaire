using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Classes;

/// <summary>Les 3 positions du filtre de statut (Point 7.5 de l'audit, mécanisme transverse
/// Archiver/Réactiver) — même idiome que FiltreStatutEleve.</summary>
public enum FiltreStatutClasse { Tous, Actives, Archivees }

/// <summary>
/// Alimente ClassesListeView avec les classes réelles de l'établissement du
/// poste (GET /api/classes via <see cref="ServiceClasses"/>), groupées par
/// cycle (Primaire/Collège/Lycée — le vrai enum Cycle, pas les deux
/// collections figées ClassesCollege/ClassesLycee de la première
/// transcription) : un groupe vide reste caché plutôt que d'afficher un
/// titre de section au-dessus d'une grille vide.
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
///
/// Revue d'équipe du 2026-10-04 (RAPPORT.md §43, même audit qu'Élèves/
/// Enseignants — §39.17/§40) qui rend réels 4 éléments jusqu'ici inertes ou
/// absents, tous résolus côté client, sans aucun endpoint nouveau (la liste
/// complète est déjà en mémoire, offline-first) :
/// - Recherche (<see cref="TermeRecherche"/>) : filtre réel sur
///   nom/salle/titulaire, insensible à la casse, appliqué dans les 3 groupes.
/// - Tri (<see cref="TrierParNomCommand"/>) : alphabétique sur le nom, au
///   sein de chaque cycle.
/// - Sélection + "Exporter" (barre de sélection groupée) : CSV réel des
///   cartes cochées (voir <see cref="ConstruireExportCsv"/>) — cette capacité
///   n'existait pas du tout sur cet écran (ni même désactivée), contrairement
///   à Élèves/Enseignants.
/// - Message de succès après "Modifier" (<see cref="MessageConfirmation"/>) :
///   la liste se rechargeait jusqu'alors silencieusement.
///
/// "Dupliquer 2025-2026" reste délibérément inerte (voir ClassesListeView.axaml) :
/// suppose un système d'années scolaires de premier plan qui n'existe pas
/// encore — chantier futur dédié, hors périmètre de cette revue.
/// </summary>
public partial class ClassesListeViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IClasseRepository _serviceClasses;
    private readonly IAffectationEnseignantRepository _serviceAffectations;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IEnseignantRepository _serviceEnseignants;

    /// <summary>Enseignants/matières chargés par ChargerClassesAsync, réutilisés
    /// tels quels par ModifierClasseAsync pour peupler les ComboBox de la
    /// modale — pas de second appel réseau pour ces mêmes données.</summary>
    private IReadOnlyList<EnseignantApiDto> _enseignantsDisponibles = [];
    private IReadOnlyList<MatiereApiDto> _matieresDisponibles = [];

    /// <summary>Toutes les classes chargées, non filtrées — c'est à partir de
    /// cette liste que <see cref="AppliquerFiltre"/> reconstruit
    /// ClassesPrimaire/ClassesCollege/ClassesLycee (les collections
    /// effectivement affichées) à chaque changement de recherche/tri.</summary>
    private readonly List<ClasseCarte> _toutesLesClasses = [];

    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    partial void OnTermeRechercheChanged(string value) => AppliquerFiltre();

    /// <summary>Position du segmented control de statut (Tous/Actives/Archivées), même idiome
    /// qu'ElevesListeViewModel.FiltreStatut.</summary>
    [ObservableProperty]
    public partial FiltreStatutClasse FiltreStatut { get; set; } = FiltreStatutClasse.Tous;

    partial void OnFiltreStatutChanged(FiltreStatutClasse value) => AppliquerFiltre();

    /// <summary>Sens du tri alphabétique par nom, appliqué au sein de chaque
    /// cycle — même idiome qu'EnseignantsListeViewModel.TriDescendant.</summary>
    [ObservableProperty]
    public partial bool TriDescendant { get; set; }

    [RelayCommand]
    private void TrierParNom()
    {
        TriDescendant = !TriDescendant;
        AppliquerFiltre();
    }

    /// <summary>Filtre (recherche sur nom/salle/titulaire) puis trie —
    /// reconstruit les 3 collections affichées à partir de
    /// <see cref="_toutesLesClasses"/>. Les cases cochées (EstSelectionne)
    /// sont des propriétés des cartes elles-mêmes : filtrer/trier ne les
    /// perd jamais, contrairement à une reconstruction depuis l'Api.</summary>
    private void AppliquerFiltre()
    {
        IEnumerable<ClasseCarte> visibles = FiltreStatut switch
        {
            FiltreStatutClasse.Actives => _toutesLesClasses.Where(c => c.EstActive),
            FiltreStatutClasse.Archivees => _toutesLesClasses.Where(c => c.EstArchivee),
            _ => _toutesLesClasses,
        };

        if (!string.IsNullOrWhiteSpace(TermeRecherche))
        {
            visibles = visibles.Where(c =>
                c.Nom.Contains(TermeRecherche, StringComparison.OrdinalIgnoreCase) ||
                (c.Salle is not null && c.Salle.Contains(TermeRecherche, StringComparison.OrdinalIgnoreCase)) ||
                (c.TitulaireNom is not null && c.TitulaireNom.Contains(TermeRecherche, StringComparison.OrdinalIgnoreCase)));
        }

        visibles = TriDescendant
            ? visibles.OrderByDescending(c => c.Nom, StringComparer.OrdinalIgnoreCase)
            : visibles.OrderBy(c => c.Nom, StringComparer.OrdinalIgnoreCase);

        var visiblesListe = visibles.ToList();

        ClassesPrimaire.Clear();
        ClassesCollege.Clear();
        ClassesLycee.Clear();
        foreach (var carte in visiblesListe)
        {
            switch (carte.Cycle)
            {
                case CycleApi.Primaire: ClassesPrimaire.Add(carte); break;
                case CycleApi.College: ClassesCollege.Add(carte); break;
                case CycleApi.Lycee: ClassesLycee.Add(carte); break;
            }
        }

        GroupePrimaireVisible = ClassesPrimaire.Count > 0;
        GroupeCollegeVisible = ClassesCollege.Count > 0;
        GroupeLyceeVisible = ClassesLycee.Count > 0;
    }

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

    /// <summary>Bouton "Voir la classe" de la carte (classes.css:15) :
    /// raccourci direct vers la fiche complète, sans passer par le volet —
    /// prend la carte en paramètre (CommandParameter="{Binding}") plutôt que
    /// de dépendre de CarteConsultee, puisqu'il vit dans le DataTemplate de
    /// la carte, pas dans le volet.</summary>
    [RelayCommand]
    private void OuvrirFicheDepuisCarte(ClasseCarte carte)
    {
        ContexteFicheClasse.Prochain = carte;
        NavigationDemandee?.Invoke(this, "classes-fiche");
    }

    /// <summary>"Voir les élèves" (menu "…" de la carte) : navigation réelle
    /// vers l'écran Élèves, filtrée sur cette classe — voir
    /// ContexteFiltreClasseEleves, consommé par ElevesListeViewModel.</summary>
    [RelayCommand]
    private void VoirElevesDeLaClasse(ClasseCarte carte)
    {
        ContexteFiltreClasseEleves.Prochain = (carte.Id, carte.Nom);
        NavigationDemandee?.Invoke(this, "eleves");
    }

    /// <summary>"Emploi du temps" (menu "…" de la carte) : navigation réelle
    /// vers l'écran Emploi du temps, pour cette classe — voir
    /// ContexteEmploiDuTempsClasse, consommé par EmploiDuTempsViewModel.</summary>
    [RelayCommand]
    private void VoirEmploiDuTemps(ClasseCarte carte)
    {
        ContexteEmploiDuTempsClasse.Prochain = (carte.Id, carte.Nom);
        NavigationDemandee?.Invoke(this, "classes-emploi-du-temps");
    }

    /// <summary>"Modifier" (menu "…" de la carte) : ouvre la modale
    /// "Modifier une classe" (Modals/ModifierClasseViewModel), pré-remplie
    /// avec les données réelles de la carte. EnseignantsDisponibles/
    /// MatieresDisponibles réutilisent les listes déjà chargées par
    /// ChargerClassesAsync (aucun nouvel appel réseau). Recharge la liste
    /// entière après une sauvegarde réussie — même patron que
    /// ElevesListeViewModel.ArchiverAsync/ReactiverAsync (jamais de patch en
    /// mémoire d'une carte isolée). Affiche une bannière de succès nommant la
    /// classe (2026-10-04, RAPPORT.md §43) — jusqu'alors la liste se
    /// rechargeait silencieusement, sans aucune confirmation visible.</summary>
    [RelayCommand]
    private async Task ModifierClasseAsync(ClasseCarte carte)
    {
        var vm = new ModifierClasseViewModel(carte, _enseignantsDisponibles, _matieresDisponibles, _serviceClasses, _serviceAffectations);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            var nom = carte.Nom;
            await ChargerClassesAsync();
            MessageConfirmation = $"{nom} a été modifiée avec succès.";
        }
    }

    /// <summary>"Archiver la classe" (menu "…" de la carte, Point 7.5 de l'audit) : jusqu'ici
    /// inerte — aucune commande Archiver/Réactiver n'existait pour Classe (voir le commentaire
    /// de tête d'ArchiverClasseHandler). Même patron que MatieresListeViewModel.ArchiverAsync.</summary>
    [RelayCommand]
    private async Task ArchiverClasseAsync(ClasseCarte carte)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Archiver cette classe ?",
            $"{carte.Nom} sera archivée et ne sera plus visible dans la liste des classes actives.",
            ct => _serviceClasses.ArchiverClasseAsync(carte.Id, ct),
            texteConfirmer: "Archiver",
            destructif: true);

        if (confirme)
        {
            var nom = carte.Nom;
            await ChargerClassesAsync();
            MessageConfirmation = $"La classe {nom} a été archivée.";
        }
    }

    /// <summary>"Réactiver" (menu "…" de la carte, visible seulement sur une classe archivée) :
    /// même permission que l'archivage (CodesPermission.ClasseArchiver).</summary>
    [RelayCommand]
    private async Task ReactiverClasseAsync(ClasseCarte carte)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Réactiver cette classe ?",
            $"{carte.Nom} redeviendra visible dans la liste des classes actives.",
            ct => _serviceClasses.ReactiverClasseAsync(carte.Id, ct),
            texteConfirmer: "Réactiver");

        if (confirme)
        {
            var nom = carte.Nom;
            await ChargerClassesAsync();
            MessageConfirmation = $"La classe {nom} est de nouveau active.";
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool AErreur => ErreurChargement is not null;

    /// <summary>Bannière de succès (2026-10-04, RAPPORT.md §43) affichée après
    /// un "Enregistrer les modifications" réussi dans la modale "Modifier" —
    /// même mécanisme qu'EnseignantsListeViewModel.MessageConfirmation (§42).
    /// Remise à <c>null</c> au rechargement suivant pour ne pas persister
    /// indéfiniment.</summary>
    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }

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

    /// <summary>Nombre de cartes actuellement cochées. Recalculé par
    /// <see cref="RecalculerSelection"/> à chaque changement de
    /// <see cref="ClasseCarte.EstSelectionne"/> sur n'importe quelle carte —
    /// même idiome qu'EnseignantsListeViewModel.NombreSelectionnes.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    /// <summary>Visibilité de la barre de sélection groupée : apparaît dès
    /// qu'au moins une carte est cochée.</summary>
    public bool BarreSelectionVisible => NombreSelectionnes > 0;

    public string TexteSelection => $"{NombreSelectionnes} classe(s) sélectionnée(s)";

    /// <summary>ServiceAffectationsEnseignants reste en ligne (HTTP) : pas encore
    /// d'équivalent SQLite local pour ce domaine — écart connu (voir la même
    /// remarque sur FinancesViewModel).</summary>
    public ClassesListeViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IAffectationEnseignantRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>())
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
        MessageConfirmation = null;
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
            _enseignantsDisponibles = tacheEnseignants.Result;
            _matieresDisponibles = tacheMatieres.Result;
            var nomsEnseignants = tacheEnseignants.Result.ToDictionary(e => e.Id, e => $"{e.Prenom} {e.Nom}");
            var nomsMatieres = tacheMatieres.Result.ToDictionary(m => m.Id, m => m.Nom);
            var titulairesParClasse = tacheAffectations.Result
                .Where(a => a.ProfesseurPrincipal)
                .GroupBy(a => a.ClasseId)
                .ToDictionary(g => g.Key, g => g.First());
            var effectifsParClasse = tacheInscriptions.Result
                .GroupBy(i => i.ClasseId)
                .ToDictionary(g => g.Key, g => g.Count());

            _toutesLesClasses.Clear();

            foreach (var classe in classes)
            {
                Guid? titulaireEnseignantId = null;
                string? titulaireNom = null;
                Guid? titulaireMatiereId = null;
                string? titulaireMatiere = null;
                Guid? titulaireAffectationId = null;
                if (titulairesParClasse.TryGetValue(classe.Id, out var affectation))
                {
                    titulaireEnseignantId = affectation.EnseignantId;
                    nomsEnseignants.TryGetValue(affectation.EnseignantId, out titulaireNom);
                    titulaireMatiereId = affectation.MatiereId;
                    nomsMatieres.TryGetValue(affectation.MatiereId, out titulaireMatiere);
                    titulaireAffectationId = affectation.Id;
                }

                var effectif = effectifsParClasse.GetValueOrDefault(classe.Id, 0);

                var carte = new ClasseCarte(classe.Id, classe.Nom, classe.Cycle, classe.TypeEnseignement, classe.Capacite, classe.Salle,
                    classe.NiveauClasseId, classe.AnneeScolaireId, titulaireEnseignantId, titulaireNom, titulaireMatiereId, titulaireMatiere, effectif,
                    classe.EstSupprime, titulaireAffectationId);
                carte.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(ClasseCarte.EstSelectionne)) RecalculerSelection();
                };
                _toutesLesClasses.Add(carte);
            }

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
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurChargement = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargement = false;
            RecalculerSelection();
            AppliquerFiltre();
        }
    }

    private void RecalculerSelection() => NombreSelectionnes = _toutesLesClasses.Count(c => c.EstSelectionne);

    /// <summary>Barre de sélection groupée, "Annuler" : décoche toutes les
    /// cartes — même patron qu'EnseignantsListeViewModel.AnnulerSelection.</summary>
    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var carte in _toutesLesClasses) carte.EstSelectionne = false;
    }

    /// <summary>"Exporter" (barre de sélection groupée, 2026-10-04) : construit
    /// un vrai CSV des cartes cochées — même séparation ViewModel/code-behind
    /// qu'ElevesListeViewModel/EnseignantsListeViewModel (le sélecteur de
    /// fichiers du système n'a rien à faire ici). Champs échappés s'ils
    /// contiennent ';'/'"'/un retour à la ligne.</summary>
    public (string NomFichier, byte[] Contenu) ConstruireExportCsv()
    {
        var selection = _toutesLesClasses.Where(c => c.EstSelectionne).ToList();
        var builder = new StringBuilder();
        builder.AppendLine("Nom;Cycle;TypeEnseignement;Capacite;Salle;Titulaire;Effectif");
        foreach (var carte in selection)
        {
            builder.AppendLine(string.Join(';',
                ChamperCsv(carte.Nom),
                carte.CycleLibelle,
                carte.TypeEnseignementLibelle,
                carte.Capacite?.ToString() ?? string.Empty,
                ChamperCsv(carte.Salle ?? string.Empty),
                ChamperCsv(carte.TitulaireNom ?? string.Empty),
                carte.EffectifActuel.ToString()));
        }

        var nomFichier = $"classes-{DateTime.Today:yyyy-MM-dd}.csv";
        return (nomFichier, Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray());
    }

    private static string ChamperCsv(string valeur) =>
        valeur.Contains(';') || valeur.Contains('"') || valeur.Contains('\n')
            ? $"\"{valeur.Replace("\"", "\"\"")}\""
            : valeur;

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void NaviguerVersNouvelleClasse() => NavigationDemandee?.Invoke(this, "classes-nouveau");
}
