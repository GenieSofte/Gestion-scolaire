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
using GenieSoft.Client.ViewModels.Classes;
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
/// la source de vérité complète, jamais filtrée elle-même.
///
/// Filtre par classe (2026-09-20) : quand la navigation vient du bouton
/// "Voir les élèves" d'une classe (ClassesListeView/ClassesFicheView), la
/// liste arrive pré-filtrée sur cette classe (<see cref="FiltreClasseActif"/>,
/// résolu via Inscriptions croisées avec ClasseId) — se combine avec
/// <see cref="FiltreStatut"/> plutôt que de le remplacer, et se referme
/// sans recharger depuis l'Api (<see cref="RetirerFiltreClasseCommand"/>).
///
/// Revue d'équipe du 2026-10-02 (RAPPORT.md §39.17) qui rend réels les 5
/// derniers éléments disclosés comme inertes — tous résolus côté client
/// uniquement, sans aucun endpoint nouveau (la liste complète est déjà en
/// mémoire, offline-first) :
/// - Tri de la colonne "Élève" (<see cref="TrierParNomCommand"/>) : même
///   patron que FinancesViewModel/DocumentsViewModel.TrierPar.
/// - Pagination réelle de <see cref="LignesAffichees"/> (20 lignes/page,
///   <see cref="PageActuelle"/>/<see cref="NombreDePages"/>) — simple découpe
///   en mémoire, "Page X sur N" plutôt que la fausse rangée "1 2 3 … 86" qui
///   ne répondait à aucun clic (voir le commentaire de tête d'AppliquerFiltre
///   sur pourquoi une pagination numérotée avec ellipses aurait été une
///   complexité superflue ici).
/// - "Exporter" (barre de sélection groupée) : CSV réel des lignes cochées,
///   même séparation ViewModel/code-behind que FinancesViewModel/FinancesView
///   (voir <see cref="ConstruireExportCsv"/>) — durci par rapport à ce patron
///   (champs échappés si ';'/'"'/retour à la ligne).
/// - "Générer les cartes" : la carte de l'élève coché, ou l'écran des cartes
///   d'une sélection si plusieurs le sont (RAPPORT.md §127.6-C, lot 3).
/// - "Importer" (menu "…") : nouvelle modale <see cref="ImporterElevesViewModel"/>,
///   qui rejoue réellement POST /api/eleves ligne par ligne (aucun endpoint
///   de lot n'existe, inutile d'en créer un) avec un rapport personnalisé
///   par ligne.
///
/// Revue d'équipe du 2026-10-04 (RAPPORT.md §46) sur le flux "Voir les
/// élèves d'une classe" spécifiquement :
/// - <see cref="TexteEnTete"/>/<see cref="TitrePage"/> reflètent désormais le
///   filtre par classe quand il est actif, au lieu d'afficher toujours
///   l'effectif TOTAL de l'établissement en arrivant filtré sur une seule
///   classe.
/// - Un échec de la résolution du filtre par classe (IInscriptionRepository,
///   nécessaire SEULEMENT pour ce filtre) n'échoue plus l'écran entier — la
///   liste complète reste affichée, avec un avertissement dédié
///   (<see cref="AvertissementFiltreClasse"/>) plutôt qu'une perte totale
///   d'accès aux données déjà chargées.
/// - "Retour à {classe}" (<see cref="RetournerVersClasseCommand"/>,
///   <see cref="ClasseOrigineDisponible"/>) : mécanisme de navigation dédié à
///   CE seul flux (pas une pile d'historique générique applicable à tout
///   l'écran, demande explicite de l'utilisateur), survit au retrait du
///   filtre d'affichage — reconstruit une classe réelle à la volée et rouvre
///   sa fiche complète.
/// </summary>
public partial class ElevesListeViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IEleveRepository _serviceEleves;
    private readonly IStatutEleveRepository _serviceStatutsEleves;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IClasseRepository? _serviceClasses;
    private readonly IEtablissementRepository? _serviceEtablissement;

    /// <summary>Classe de chaque élève (sa dernière inscription), pour la colonne Classe de l'export (RAPPORT.md §160).</summary>
    private Dictionary<Guid, string> _classeParEleve = [];

    /// <summary>Les élèves que l'écran montre, tous filtres appliqués, avant pagination : ce que « Tout sélectionner » coche et ce qu'exporte « Exporter ».</summary>
    private List<EleveLigne> _visibles = [];
    private readonly IServiceFicheEleve _serviceFiche;

    /// <summary>Classe sur laquelle filtrer, consommée une seule fois au
    /// constructeur depuis <see cref="ContexteFiltreClasseEleves"/> (même
    /// patron que ContexteFicheEleve) — persiste ensuite dans ce champ pour
    /// survivre aux rechargements déclenchés par Archiver/Réactiver. Remis à
    /// null par <see cref="RetirerFiltreClasse"/>, contrairement à
    /// <see cref="_classeOrigineId"/> ci-dessous.</summary>
    private Guid? _filtreClasseId;

    /// <summary>Identifiants des élèves inscrits dans <see cref="_filtreClasseId"/>,
    /// résolus une fois par ChargerElevesAsync via IInscriptionRepository — null
    /// quand aucun filtre de classe n'est actif (cas courant : pas de coût
    /// supplémentaire).</summary>
    private HashSet<Guid>? _elevesDeLaClasseFiltree;

    /// <summary>Classe d'origine de la navigation (2026-10-04, RAPPORT.md
    /// §46), posée une seule fois au constructeur en même temps que
    /// <see cref="_filtreClasseId"/> mais JAMAIS remise à null par
    /// <see cref="RetirerFiltreClasse"/> : "Retirer" referme seulement le
    /// filtre d'affichage, pas la possibilité de revenir à la classe
    /// d'origine (<see cref="RetournerVersClasseAsync"/>) — ce sont deux
    /// intentions distinctes de l'utilisateur.</summary>
    private Guid? _classeOrigineId;

    /// <summary>Vrai quand la liste arrive filtrée sur une classe (bouton
    /// "Voir les élèves" de ClassesListeView/ClassesFicheView) — pilote le
    /// bandeau "Filtré par classe : X" d'ElevesListeView.axaml.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TitrePage))]
    public partial bool FiltreClasseActif { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TitrePage))]
    public partial string FiltreClasseNom { get; set; } = string.Empty;

    /// <summary>Titre de page (2026-10-04, §46) : mentionne désormais la
    /// classe d'origine quand le filtre est actif, au lieu du générique
    /// "Élèves" affiché même en plein filtrage — voir
    /// controls:PageHeader.Title d'ElevesListeView.axaml.</summary>
    public string TitrePage => FiltreClasseActif ? $"Élèves de {FiltreClasseNom}" : "Élèves";

    /// <summary>Avertissement affiché quand la résolution du filtre par
    /// classe (IInscriptionRepository, nécessaire SEULEMENT pour ce filtre)
    /// échoue APRÈS que les élèves eux-mêmes ont déjà été chargés avec succès
    /// (2026-10-04, §46) : avant cette revue, cette panne faisait échouer
    /// l'écran entier (<see cref="ErreurChargement"/>) et privait
    /// l'utilisateur de la liste complète pour un problème qui ne concernait
    /// que le filtre — ici, la liste complète reste affichée, seul le
    /// filtrage par classe est indisponible.</summary>
    [ObservableProperty]
    public partial string? AvertissementFiltreClasse { get; set; }

    /// <summary>Referme le bandeau de filtre par classe, sans recharger
    /// depuis l'Api : <see cref="_elevesDeLaClasseFiltree"/> est déjà en
    /// mémoire, il suffit de ne plus l'appliquer. Ne touche PAS à
    /// <see cref="_classeOrigineId"/> : revenir à la classe d'origine reste
    /// possible même après avoir retiré le filtre d'affichage.</summary>
    [RelayCommand]
    private void RetirerFiltreClasse()
    {
        _filtreClasseId = null;
        _elevesDeLaClasseFiltree = null;
        FiltreClasseActif = false;
        AvertissementFiltreClasse = null;
        PageActuelle = 1;
        MettreAJourTextesCompteur();
        AppliquerFiltre();
    }

    /// <summary>Vrai dès que la navigation est arrivée depuis une classe
    /// précise (2026-10-04, §46) — pilote la visibilité du bouton "Retour à
    /// {classe}" d'ElevesListeView.axaml, indépendamment de
    /// <see cref="FiltreClasseActif"/> (voir <see cref="_classeOrigineId"/>).</summary>
    [ObservableProperty]
    public partial bool ClasseOrigineDisponible { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RetournerVersClasseCommand))]
    public partial bool EstRetourClasseEnCours { get; set; }

    [ObservableProperty]
    public partial string? ErreurRetourClasse { get; set; }

    /// <summary>"Retour à {classe}" (2026-10-04, §46, demande explicite de
    /// l'utilisateur — "implémenté même pour nouveau mécanisme de navigation
    /// hiérarchique bricolé pour ce seul flux") : reconstruit une
    /// <see cref="ClasseCarte"/> réelle pour <see cref="_classeOrigineId"/>
    /// (même recette que ClassesListeViewModel.ChargerClassesAsync — classe +
    /// titulaire + effectif croisés en mémoire) puis navigue vers
    /// "classes-fiche". Résolution ad hoc des 4 dépôts nécessaires via
    /// <see cref="ConteneurApplication.Fournisseur"/> plutôt qu'une injection
    /// au constructeur : délibérément scopé à ce seul bouton, ce ViewModel
    /// n'a par ailleurs aucun autre besoin de ces dépôts — même patron que
    /// EnseignantsListeViewModel.ModifierEnseignantAsync (RAPPORT.md §42)
    /// pour IMatiereRepository. Aucune pile de navigation générique n'est
    /// introduite : ce bouton reste une solution dédiée à cet unique flux
    /// (voir le commentaire de tête du fichier).</summary>
    [RelayCommand(CanExecute = nameof(PeutRetournerVersClasse))]
    private async Task RetournerVersClasseAsync()
    {
        if (_classeOrigineId is not { } classeId) return;
        var nomOrigine = FiltreClasseNom;

        EstRetourClasseEnCours = true;
        ErreurRetourClasse = null;
        try
        {
            var serviceClasses = ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>();
            var serviceAffectations = ConteneurApplication.Fournisseur.GetRequiredService<IAffectationEnseignantRepository>();
            var serviceMatieres = ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>();
            var serviceEnseignants = ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>();

            var ct = CancellationToken.None;
            var tacheClasses = serviceClasses.ObtenirClassesAsync(ct);
            var tacheAffectations = serviceAffectations.ObtenirAffectationsEnseignantsAsync(ct);
            var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
            var tacheMatieres = serviceMatieres.ObtenirMatieresAsync(ct);
            var tacheEnseignants = serviceEnseignants.ObtenirEnseignantsAsync(ct);
            await Task.WhenAll(tacheClasses, tacheAffectations, tacheInscriptions, tacheMatieres, tacheEnseignants);

            var classe = tacheClasses.Result.FirstOrDefault(c => c.Id == classeId);
            if (classe is null)
            {
                ErreurRetourClasse = $"{nomOrigine} n'existe plus.";
                return;
            }

            var nomsEnseignants = tacheEnseignants.Result.ToDictionary(e => e.Id, e => $"{e.Prenom} {e.Nom}");
            var nomsMatieres = tacheMatieres.Result.ToDictionary(m => m.Id, m => m.Nom);
            var affectation = tacheAffectations.Result.FirstOrDefault(a => a.ProfesseurPrincipal && a.ClasseId == classeId);
            var titulaireNom = affectation is not null ? nomsEnseignants.GetValueOrDefault(affectation.EnseignantId) : null;
            var titulaireMatiere = affectation is not null ? nomsMatieres.GetValueOrDefault(affectation.MatiereId) : null;
            var effectif = tacheInscriptions.Result.Count(i => i.ClasseId == classeId);

            var carte = new ClasseCarte(classe.Id, classe.Nom, classe.Cycle, classe.TypeEnseignement, classe.Capacite, classe.Salle,
                classe.NiveauClasseId, classe.AnneeScolaireId, affectation?.EnseignantId, titulaireNom, affectation?.MatiereId, titulaireMatiere, effectif);

            ContexteFicheClasse.Prochain = carte;
            NavigationDemandee?.Invoke(this, "classes-fiche");
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurRetourClasse = $"Impossible de revenir à {nomOrigine} : {ex.Message}";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurRetourClasse = $"Impossible de revenir à {nomOrigine} : {TraducteurErreurs.VersMessageHumain(ex)}";
        }
        finally
        {
            EstRetourClasseEnCours = false;
        }
    }

    private bool PeutRetournerVersClasse() => _classeOrigineId is not null && !EstRetourClasseEnCours;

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

    partial void OnFiltreStatutChanged(FiltreStatutEleve value)
    {
        PageActuelle = 1;
        AppliquerFiltre();
    }

    /// <summary>Taille de page de <see cref="LignesAffichees"/> (2026-10-02,
    /// RAPPORT.md §39.17) : la liste complète est déjà chargée en mémoire
    /// (offline-first), paginer n'est qu'une découpe locale — pas besoin de
    /// skip/take côté Api.</summary>
    private const int TaillePage = 20;

    /// <summary>Page courante de <see cref="LignesAffichees"/> (1-based).
    /// Recalculée/bornée par <see cref="AppliquerFiltre"/> à chaque
    /// changement de filtre/recherche/tri pour ne jamais pointer au-delà du
    /// nouveau total.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PagePrecedenteCommand))]
    [NotifyCanExecuteChangedFor(nameof(PageSuivanteCommand))]
    public partial int PageActuelle { get; set; } = 1;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PageSuivanteCommand))]
    public partial int NombreDePages { get; set; } = 1;

    /// <summary>Sens du tri de la colonne "Élève" (<see cref="TrierParNomCommand"/>).
    /// Une seule colonne de contenu existe dans ce tableau (Statut n'est pas
    /// triable, c'est un indicateur, pas une donnée ordonnable) — inventer un
    /// second axe de tri n'aurait aucun sens ici.</summary>
    [ObservableProperty]
    public partial bool TriDescendant { get; set; }

    [RelayCommand]
    private void TrierParNom()
    {
        TriDescendant = !TriDescendant;
        PageActuelle = 1;
        AppliquerFiltre();
    }

    [RelayCommand(CanExecute = nameof(PeutPagePrecedente))]
    private void PagePrecedente()
    {
        PageActuelle--;
        AppliquerFiltre();
    }

    private bool PeutPagePrecedente() => PageActuelle > 1;

    [RelayCommand(CanExecute = nameof(PeutPageSuivante))]
    private void PageSuivante()
    {
        PageActuelle++;
        AppliquerFiltre();
    }

    private bool PeutPageSuivante() => PageActuelle < NombreDePages;

    /// <summary>Filtre (statut/classe/recherche), trie, puis pagine —
    /// reconstruit <see cref="LignesAffichees"/> (la page courante) et les
    /// textes de compteur. Pagination volontairement "Page X sur N" plutôt
    /// qu'une rangée de boutons numérotés avec ellipses (1 2 3 … 86) : cette
    /// dernière n'aurait rien apporté de plus ici (aucun besoin de sauter
    /// directement à une page lointaine sur une liste d'élèves) pour une
    /// complexité de génération dynamique bien plus grande.</summary>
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

        visibles = TriDescendant
            ? visibles.OrderByDescending(l => l.Nom, StringComparer.OrdinalIgnoreCase)
            : visibles.OrderBy(l => l.Nom, StringComparer.OrdinalIgnoreCase);

        var visiblesListe = visibles.ToList();
        _visibles = visiblesListe;
        var total = visiblesListe.Count;
        NombreDePages = Math.Max(1, (int)Math.Ceiling(total / (double)TaillePage));
        if (PageActuelle > NombreDePages) PageActuelle = NombreDePages;
        if (PageActuelle < 1) PageActuelle = 1;

        LignesAffichees.Clear();
        foreach (var ligne in visiblesListe.Skip((PageActuelle - 1) * TaillePage).Take(TaillePage))
            LignesAffichees.Add(ligne);

        RecalculerSelection();
        OnPropertyChanged(nameof(TexteExport));
        TexteToolbar = $"{total} sur {Lignes.Count}";
        TexteAffichage = total == 0
            ? "Aucun élève"
            : $"Affichage de {(PageActuelle - 1) * TaillePage + 1} à {Math.Min(PageActuelle * TaillePage, total)} sur {total} élève(s)";
    }

    /// <summary>Élève actuellement consultée dans le volet latéral (Task 6) —
    /// liée en TwoWay à ListBox.SelectedItem (ElevesListeView.axaml) : cliquer
    /// une ligne, ou naviguer au clavier (↑/↓) une fois le focus sur la liste,
    /// met à jour cette propriété et ouvre/déplace le volet. Null referme le
    /// volet (voir <see cref="FermerConsultationCommand"/>).</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OuvrirFicheCompleteCommand))]
    public partial EleveLigne? LigneConsultee { get; set; }

    /// <summary>Faits clés du volet (classe, âge, tuteur principal, situation financière), lus pour la seule ligne consultée (RAPPORT.md §106). Avant, le volet ne montrait que ce que la ligne du tableau
    /// montrait déjà : nom, matricule, statut.</summary>
    public SectionFiche<ApercuVolet> Apercu { get; }

    /// <summary>Dernier chargement du volet (observable par les tests).</summary>
    public Task ChargementApercu { get; private set; } = Task.CompletedTask;

    partial void OnLigneConsulteeChanged(EleveLigne? value)
    {
        if (value is not null)
        {
            ChargementApercu = Apercu.ChargerAsync();
        }
    }

    private async Task<ApercuVolet> ChargerApercuAsync(CancellationToken ct)
    {
        var ligne = LigneConsultee ?? throw new InvalidOperationException("Aucun élève consulté.");
        var aujourdHui = DateTime.Today;

        // Chaque fait est lu indépendamment : l'absence de l'un (tuteur, finances) ne cache pas les autres.
        var scolarite = await Tenter(() => _serviceFiche.ObtenirScolariteAsync(ligne.Id, ct));
        var tuteurs = await Tenter(() => _serviceFiche.ObtenirTuteursAsync(ligne.Id, ct));
        var finances = await Tenter(() => _serviceFiche.ObtenirFinancesAsync(ligne.Id, ct));
        if (scolarite is null && tuteurs is null && finances is null)
        {
            throw new InvalidOperationException("Aucune information lue.");
        }

        var tuteur = tuteurs?.FirstOrDefault();
        var situation = finances is null ? null : PresentationFicheEleve.Finances(finances, aujourdHui);
        return new ApercuVolet(
            scolarite is null ? "—" : scolarite.ClasseNom ?? "Aucune inscription",
            PresentationFicheEleve.Age(ligne.DateNaissance, aujourdHui) is { } age ? $"{age} an{(age > 1 ? "s" : string.Empty)}" : "—",
            tuteurs is null ? "—" : tuteur is null ? "Aucun tuteur enregistré" : $"{tuteur.Prenom} {tuteur.Nom}",
            tuteur?.TelephonePrincipal,
            situation is null ? "—" : finances!.Echeanciers.Count == 0 ? "Aucun frais" : situation.StatutLibelle,
            situation is { EstAJour: true } && finances!.Echeanciers.Count > 0,
            situation is { EstEnRetard: true },
            situation is { EstImpaye: true });
    }

    private static async Task<T?> Tenter<T>(Func<Task<T>> lecture) where T : class
    {
        try
        {
            return await lecture();
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Confirmation de la dernière action réussie (« Le dossier de X a été archivé… »).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AConfirmation))]
    public partial string? MessageConfirmation { get; set; }

    /// <summary>Échec de la dernière action sur un élève, en français. Distinct de <see cref="ErreurChargement"/> : un échec d'action ne remplace plus toute la liste.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AUnEchec))]
    public partial string? MessageEchec { get; set; }

    // Chaque message part aussi en notification flottante (RAPPORT §203) ; les propriétés restent pour les tests.
    partial void OnMessageConfirmationChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); }
    partial void OnMessageEchecChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Echec(value); }

    public bool AConfirmation => MessageConfirmation is not null;

    public bool AUnEchec => MessageEchec is not null;

    /// <summary>Archiver / Réactiver ne sont proposés qu'à qui détient <c>eleve.changer_statut</c> (la consultation, elle, reste ouverte à tous).</summary>
    public bool PeutChangerStatut { get; } = GardeDroits.Autorise(CodesPermission.EleveChangerStatut);
    // Actions affichées selon les droits (RAPPORT.md §148) : un compte en consultation seule (Comptable) ne voit que la liste et les fiches.
    public bool PeutModifier { get; } = GardeDroits.Autorise(CodesPermission.EleveModifier);
    public bool PeutEmettreCarte { get; } = GardeDroits.Autorise(CodesPermission.CarteScolaireEmettre);

    /// <summary>« Nouvel élève » et « Importer » : droit <c>eleve.creer</c> (2026-10-28 ; le service local et la synchronisation refusent
    /// sans lui, inutile de proposer le bouton).</summary>
    public bool PeutCreerEleve { get; } = GardeDroits.Autorise(CodesPermission.EleveCreer);

    /// <summary>« Inscrire un élève » : droit <c>inscription.creer</c>.</summary>
    public bool PeutInscrire { get; } = GardeDroits.Autorise(CodesPermission.InscriptionCreer);

    /// <summary>« Importer des photos » : la photo d'un nouvel élève (<c>eleve.creer</c>) ou celle d'un élève existant (<c>eleve.modifier</c>).</summary>
    public bool PeutImporterPhotos { get; } = GardeDroits.AutoriseUnDe(CodesPermission.EleveCreer, CodesPermission.EleveModifier);

    private ChangementStatutEleve? _changementStatut;

    private ChangementStatutEleve ChangementStatut => _changementStatut ??= new ChangementStatutEleve(_serviceEleves, _serviceStatutsEleves, _serviceFiche);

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
        ContexteFicheEleve.Ouvrir(LigneConsultee, origine: null);
        NavigationDemandee?.Invoke(this, "eleves-fiche");
    }

    private bool PeutOuvrirFicheComplete() => LigneConsultee is not null;

    /// <summary>"Voir la fiche" (menu "…" de chaque ligne) : même
    /// destination que "Ouvrir la fiche complète" du volet, mais depuis le
    /// menu de ligne, sans passer par LigneConsultee.</summary>
    [RelayCommand]
    private void VoirLaFiche(EleveLigne ligne)
    {
        ContexteFicheEleve.Ouvrir(ligne, origine: null);
        NavigationDemandee?.Invoke(this, "eleves-fiche");
    }

    /// <summary>"Modifier" (menu "…" de chaque ligne) : ouvre la modale
    /// "Modifier un élève" (voir ModifierEleveViewModel) et recharge la
    /// liste si elle a été enregistrée.</summary>
    [RelayCommand]
    private async Task ModifierEleveAsync(EleveLigne ligne)
    {
        var vm = new ModifierEleveViewModel(ligne, _serviceEleves, ConteneurApplication.Fournisseur.GetRequiredService<IServicePhotoEleve>(),
            ConteneurApplication.Facultatif<IServiceMatricules>());
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            await ChargerElevesAsync();
            MessageConfirmation = vm.MessageSucces;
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

    /// <summary>"Générer les cartes" (barre de sélection groupée) : un élève coché ouvre sa carte (CarteScolaireViewModel) ; plusieurs ouvrent
    /// l'écran des cartes d'une sélection (CartesClasseViewModel, RAPPORT.md §127.6-C, lot 3), qui les exporte ou les imprime en un fichier.</summary>
    [RelayCommand(CanExecute = nameof(PeutGenererCarte))]
    private void GenererCarte()
    {
        var selection = Lignes.Where(l => l.EstSelectionne).ToList();
        if (selection.Count == 0) return;
        if (selection.Count == 1)
        {
            ContexteDocumentEleve.Prochain = selection[0];
            NavigationDemandee?.Invoke(this, "eleves-carte-scolaire");
            return;
        }

        ContexteCartesClasse.Prochain = new ContexteCartesClasse([.. selection.Select(l => l.Id)], null);
        NavigationDemandee?.Invoke(this, "eleves-cartes-classe");
    }

    private bool PeutGenererCarte() => NombreSelectionnes >= 1;

    /// <summary>"Importer" (menu "…" de l'en-tête, 2026-10-02, RAPPORT.md
    /// §39.17) : ouvre la modale réelle d'import CSV (voir
    /// ImporterElevesViewModel), recharge si au moins 1 ligne a été
    /// importée.</summary>
    [RelayCommand]
    private async Task ImporterAsync()
    {
        var vm = new GenieSoft.Client.ViewModels.ImportClasse.ImporterClasseViewModel(
            ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(), _serviceEleves,
            ConteneurApplication.Facultatif<IServiceMatricules>());
        var auMoinsUnImporte = await ServiceModal.Instance.OuvrirAsync(vm);
        if (auMoinsUnImporte == true)
        {
            await ChargerElevesAsync();
        }
    }

    /// <summary>« Vérifier une carte » (menu « … », RAPPORT.md §127.7, lot 6).</summary>
    [RelayCommand]
    private void VerifierCarte() => NavigationDemandee?.Invoke(this, "eleves-verifier-carte");

    /// <summary>« Importer des photos » (menu « … », RAPPORT.md §127.6, lot 5) : photos nommées par matricule.</summary>
    [RelayCommand]
    private async Task ImporterPhotosAsync() =>
        await ServiceModal.Instance.OuvrirAsync(new ImporterPhotosViewModel(
            _serviceEleves, ConteneurApplication.Fournisseur.GetRequiredService<IServicePhotoEleve>()));

    // ====================================================================================================
    // Export de la liste (RAPPORT.md §160) : exactement ce que l'écran montre
    // ====================================================================================================

    /// <summary>Les élèves exportés : la sélection cochée parmi les visibles s'il y en a une, sinon tous les visibles.</summary>
    public IReadOnlyList<EleveLigne> ElevesAExporter()
    {
        var coches = _visibles.Where(l => l.EstSelectionne).ToList();
        return coches.Count > 0 ? coches : _visibles;
    }

    /// <summary>« Exporter 42 élèves (6ème A) », « Exporter les 3 élèves sélectionnés ».</summary>
    public string TexteExport
    {
        get
        {
            var coches = _visibles.Count(l => l.EstSelectionne);
            if (coches > 0) return coches == 1 ? "Exporter l'élève sélectionné" : $"Exporter les {coches} élèves sélectionnés";
            var n = _visibles.Count;
            var quoi = n == 1 ? "1 élève" : $"{n} élèves";
            return FiltreClasseActif ? $"Exporter {quoi} ({FiltreClasseNom})" : $"Exporter {quoi}";
        }
    }

    public bool PeutExporter => _visibles.Count > 0;

    [ObservableProperty]
    public partial string? MessageExport { get; set; }

    /// <summary>Construit l'export : en-tête de l'école, lignes triées par classe puis nom, filtres écrits en clair.</summary>
    public async Task<ExportListeEleves> ConstruireExportAsync(CancellationToken ct = default)
    {
        EtablissementApiDto? etablissement = null;
        try { if (_serviceEtablissement is not null) etablissement = await _serviceEtablissement.ObtenirEtablissementAsync(ct); }
        catch (Exception) { /* Export sans nom ni logo d'école. */ }
        return ConstruireExport(etablissement?.Nom ?? "Établissement",
            GenieSoft.Client.ViewModels.EmploiDuTemps.IdentiteEcoleEdt.DecoderDataUri(etablissement?.LogoUrl), DateTime.Now);
    }

    public ExportListeEleves ConstruireExport(string ecole, byte[]? logo, DateTime maintenant)
    {
        var eleves = ElevesAExporter();
        var lignes = ExportListeEleves.Lignes(eleves, id => _classeParEleve.GetValueOrDefault(id), maintenant);
        var classes = lignes.Select(l => l.Classe).Distinct().ToList();
        var classeUnique = FiltreClasseActif ? FiltreClasseNom : classes.Count == 1 && classes[0] != ExportListeEleves.NonInscrit ? classes[0] : null;

        var filtres = new List<string>();
        filtres.Add(FiltreClasseActif ? $"Classe : {FiltreClasseNom}" : "Toutes les classes");
        filtres.Add(FiltreStatut switch { FiltreStatutEleve.Actifs => "Élèves actifs", FiltreStatutEleve.Inactifs => "Élèves inactifs", _ => "Actifs et inactifs" });
        if (!string.IsNullOrWhiteSpace(TermeRecherche)) filtres.Add($"Recherche : « {TermeRecherche.Trim()} »");
        if (eleves.Count < _visibles.Count) filtres.Add("Sélection");

        return new ExportListeEleves(ecole, logo, _anneeCourante ?? "—", classeUnique, string.Join("  ·  ", filtres), lignes, maintenant,
            SessionUtilisateur.NomComplet ?? "—");
    }

    /// <summary>Après l'écriture du fichier : message et ligne au journal d'audit (une liste d'élèves est une donnée personnelle).</summary>
    public void SignalerExport(ExportListeEleves export, string format)
    {
        MessageExport = export.Eleves.Count == 1 ? "1 élève exporté." : $"{export.Eleves.Count} élèves exportés.";
        try
        {
            using var contexte = GenieSoft.Client.Data.GenieSoftLocalDbContext.OuvrirBaseParDefaut();
            JournalAuditDecisions.Ajouter(contexte, GenieSoft.Domain.Common.ActionsAudit.Export, "ListeEleves", null,
                new Dictionary<string, object?> { ["format"] = format, ["eleves"] = export.Eleves.Count, ["filtres"] = export.Filtres },
                module: GenieSoft.Domain.Common.ModulesAudit.Eleve);
            contexte.SaveChanges();
        }
        catch (Exception)
        {
            // L'audit ne doit jamais faire échouer un export déjà écrit.
        }
    }

    private string? _anneeCourante;

    /// <summary>Classe de chaque élève = celle de sa dernière inscription. Ne fait jamais échouer la liste : sans classes, la colonne dit « Non inscrit ».</summary>
    private async Task ChargerClassesDesElevesAsync()
    {
        if (_serviceClasses is null) return;
        try
        {
            var inscriptions = await _serviceInscriptions.ObtenirInscriptionsAsync(CancellationToken.None);
            var classes = (await _serviceClasses.ObtenirClassesAsync(CancellationToken.None)).ToDictionary(c => c.Id);
            var dernieres = inscriptions
                .Where(i => classes.ContainsKey(i.ClasseId))
                .GroupBy(i => i.EleveId)
                .Select(g => g.OrderByDescending(i => i.DateCreation ?? DateTime.MinValue).First())
                .ToList();
            _classeParEleve = dernieres.ToDictionary(i => i.EleveId, i => classes[i.ClasseId].Nom);

            var annees = ConteneurApplication.Fournisseur.GetService<IAnneeScolaireRepository>();
            if (annees is not null && dernieres.Count > 0)
            {
                var anneeId = dernieres.GroupBy(i => i.AnneeScolaireId).OrderByDescending(g => g.Count()).First().Key;
                _anneeCourante = (await annees.ObtenirAnneesScolairesAsync(CancellationToken.None)).FirstOrDefault(a => a.Id == anneeId)?.Libelle;
            }
        }
        catch (Exception)
        {
            _classeParEleve = [];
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

    /// <summary>Champ de recherche de la barre d'outils : filtre
    /// <see cref="LignesAffichees"/> par nom/prénom (<see cref="EleveLigne.Nom"/>,
    /// déjà "Prenom Nom" combiné) ou matricule, insensible à la casse — pas
    /// d'aller-retour Api, <see cref="Lignes"/> est déjà chargée en entier
    /// (2026-09-30, corrige #8 : la saisie fonctionnait déjà comme un champ de
    /// texte ordinaire, mais ne filtrait jamais rien).</summary>
    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    partial void OnTermeRechercheChanged(string value)
    {
        PageActuelle = 1;
        AppliquerFiltre();
    }

    /// <summary>Nombre de lignes actuellement cochées. Recalculé par
    /// <see cref="RecalculerSelection"/> à chaque changement de
    /// <see cref="EleveLigne.EstSelectionne"/> sur n'importe quelle ligne.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    [NotifyPropertyChangedFor(nameof(TexteInfoBulleCarte))]
    [NotifyCanExecuteChangedFor(nameof(GenererCarteCommand))]
    public partial int NombreSelectionnes { get; set; }

    /// <summary>Visibilité de la barre de sélection groupée : apparaît dès qu'au moins une ligne est cochée.</summary>
    public bool BarreSelectionVisible => NombreSelectionnes > 0;

    public string TexteSelection => $"{NombreSelectionnes} élève(s) sélectionné(s)";

    /// <summary>Infobulle du bouton "Générer les cartes" : ce qu'il ouvre selon le nombre d'élèves cochés.</summary>
    public string TexteInfoBulleCarte => NombreSelectionnes == 1
        ? "Générer la carte scolaire de cet élève."
        : $"Générer les cartes scolaires des {NombreSelectionnes} élèves sélectionnés, en un fichier.";

    [ObservableProperty]
    public partial string TexteEnTete { get; set; } = "Chargement…";

    [ObservableProperty]
    public partial string TexteToolbar { get; set; } = "…";

    [ObservableProperty]
    public partial string TexteAffichage { get; set; } = string.Empty;

    /// <summary>Case "tout sélectionner" de l'en-tête. Cochée seulement quand TOUTES les lignes le sont.</summary>
    /// <summary>Ne coche que les élèves visibles (filtre de classe, statut, recherche) : avant §160 il cochait toute l'école, et
    /// l'export d'une classe filtrée sortait alors tous les élèves.</summary>
    public bool ToutSelectionne
    {
        get => _visibles.Count > 0 && _visibles.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in _visibles) ligne.EstSelectionne = value;
        }
    }

    public ElevesListeViewModel() : this(ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IStatutEleveRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(),
        serviceClasses: ConteneurApplication.Fournisseur.GetService<IClasseRepository>(), serviceEtablissement: ConteneurApplication.Fournisseur.GetService<IEtablissementRepository>())
    {
    }

    public ElevesListeViewModel(
        IEleveRepository serviceEleves, IStatutEleveRepository serviceStatutsEleves, IInscriptionRepository serviceInscriptions, IServiceFicheEleve? serviceFiche = null,
        IClasseRepository? serviceClasses = null, IEtablissementRepository? serviceEtablissement = null)
    {
        _serviceClasses = serviceClasses;
        _serviceEtablissement = serviceEtablissement;
        _serviceEleves = serviceEleves;
        _serviceStatutsEleves = serviceStatutsEleves;
        _serviceInscriptions = serviceInscriptions;
        _serviceFiche = serviceFiche ?? ConteneurApplication.Fournisseur.GetRequiredService<IServiceFicheEleve>();

        Apercu = new SectionFiche<ApercuVolet>(
            async ct => await ChargerApercuAsync(ct),
            () => string.Empty,
            () => "Les informations de cet élève n'ont pas pu être chargées.");

        if (ContexteFiltreClasseEleves.Prochain is { } filtre)
        {
            ContexteFiltreClasseEleves.Prochain = null;
            _filtreClasseId = filtre.ClasseId;
            _classeOrigineId = filtre.ClasseId;
            FiltreClasseNom = filtre.ClasseNom;
            FiltreClasseActif = true;
            ClasseOrigineDisponible = true;
        }

        _ = ChargerElevesAsync();
    }

    /// <param name="eleveAConserver">Après un archivage ou une réactivation, le volet de cet élève est rouvert une fois la liste relue (sinon il se refermait).</param>
    private async Task ChargerElevesAsync(Guid? eleveAConserver = null)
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

            // Isolé dans son propre bloc (2026-10-04, §46) : ce second appel
            // ne sert QUE le filtre par classe, il ne doit jamais faire
            // échouer l'affichage des élèves eux-mêmes, déjà obtenus avec
            // succès ci-dessus — voir le commentaire de tête
            // d'AvertissementFiltreClasse.
            await ChargerClassesDesElevesAsync();
            if (_filtreClasseId is { } classeId)
            {
                try
                {
                    var inscriptions = await _serviceInscriptions.ObtenirInscriptionsAsync(CancellationToken.None);
                    _elevesDeLaClasseFiltree = inscriptions.Where(i => i.ClasseId == classeId).Select(i => i.EleveId).ToHashSet();
                }
                catch (AppelApiEchoueException ex)
                {
                    DegraderFiltreClasse(ex.Message);
                }
                catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
                {
                    DegraderFiltreClasse(TraducteurErreurs.VersMessageHumain(ex));
                }
            }

            Lignes.Clear();
            foreach (var eleve in eleves)
            {
                var ligne = new EleveLigne(
                    eleve.Id, eleve.Prenom, eleve.Nom, eleve.NumeroMatricule, eleve.Actif, eleve.DateNaissance ?? default, eleve.Sexe,
                    eleve.LieuNaissance, eleve.EtablissementPrecedent, eleve.PhotoNomFichier, eleve.Adresse);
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
            if (eleveAConserver is { } id)
            {
                LigneConsultee = Lignes.FirstOrDefault(l => l.Id == id);
            }
        }
    }

    /// <summary>Referme le filtre par classe suite à l'échec de sa
    /// résolution (2026-10-04, §46) : la liste complète reste affichée
    /// (voir le commentaire d'appel), seul le filtrage est désactivé, avec un
    /// avertissement dédié nommant la classe plutôt qu'un échec muet.</summary>
    private void DegraderFiltreClasse(string raison)
    {
        var nomOrigine = FiltreClasseNom;
        _filtreClasseId = null;
        _elevesDeLaClasseFiltree = null;
        FiltreClasseActif = false;
        AvertissementFiltreClasse = $"Impossible d'afficher uniquement les élèves de {nomOrigine} : {raison}";
    }

    /// <summary>TexteToolbar/TexteAffichage ne sont PLUS calculés ici depuis
    /// le 2026-10-02 (RAPPORT.md §39.17) : ils dépendent désormais du total
    /// filtré/paginé, recalculé par AppliquerFiltre (toujours appelée juste
    /// après cette méthode). TexteEnTete reflète désormais le filtre par
    /// classe quand il est actif (2026-10-04, §46) : avant cette revue, il
    /// affichait toujours l'effectif TOTAL de l'établissement, même en
    /// arrivant filtré sur une seule classe.</summary>
    private void MettreAJourTextesCompteur()
    {
        if (FiltreClasseActif && _elevesDeLaClasseFiltree is { } elevesDeLaClasse)
        {
            var n = elevesDeLaClasse.Count;
            TexteEnTete = n switch
            {
                0 => $"Aucun élève inscrit dans {FiltreClasseNom}",
                1 => $"1 élève inscrit dans {FiltreClasseNom}",
                _ => $"{n} élèves inscrits dans {FiltreClasseNom}",
            };
            return;
        }

        var total = Lignes.Count;
        TexteEnTete = total switch
        {
            0 => "Aucun élève inscrit",
            1 => "1 élève inscrit",
            _ => $"{total} élèves inscrits",
        };
    }

    private void RecalculerSelection()
    {
        NombreSelectionnes = _visibles.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionne));
        OnPropertyChanged(nameof(TexteExport));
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

    /// <summary>Archive un élève (RAPPORT.md §106) : modale avec MOTIF obligatoire et constats (classe, solde restant dû), droit <c>eleve.changer_statut</c>, entrée d'audit, puis message de
    /// succès. Même implémentation que la Fiche Élève (<see cref="ChangementStatutEleve"/>). Le rechargement de la liste se fait APRÈS la modale : un échec de relecture ne se fait plus passer
    /// pour un échec d'archivage.</summary>
    [RelayCommand]
    private async Task ArchiverAsync(EleveLigne ligne)
    {
        MessageConfirmation = null;
        MessageEchec = null;
        var resultat = await ChangementStatut.ArchiverAsync(ligne);
        await AppliquerResultatAsync(resultat, ligne.Id);
        if (resultat.Issue == IssueChangementStatut.Reussi && resultat.Message is not null)
            ServiceNotifications.Instance.Succes(resultat.Message, async () => await AppliquerResultatAsync(await ChangementStatut.ReactiverAsync(ligne), ligne.Id));
    }

    /// <summary>Réactive un élève : sans confirmation (n'est pas destructif), mais avec un message de succès et un message d'échec PROPRE — l'échec ne passe plus par
    /// <see cref="ErreurChargement"/>, dont dépend l'affichage du tableau (une réactivation ratée remplaçait toute la liste par « Impossible de charger les élèves »).</summary>
    [RelayCommand]
    private async Task ReactiverAsync(EleveLigne ligne)
    {
        MessageConfirmation = null;
        MessageEchec = null;
        var resultat = await ChangementStatut.ReactiverAsync(ligne);
        await AppliquerResultatAsync(resultat, ligne.Id);
    }

    private async Task AppliquerResultatAsync(ResultatChangementStatut resultat, Guid eleveId)
    {
        switch (resultat.Issue)
        {
            case IssueChangementStatut.Reussi:
                MessageConfirmation = resultat.Message;
                await ChargerElevesAsync(eleveId);
                break;
            case IssueChangementStatut.Echec:
                MessageEchec = resultat.Message;
                break;
        }
    }

    [RelayCommand]
    private void FermerMessages()
    {
        MessageConfirmation = null;
        MessageEchec = null;
    }
}
