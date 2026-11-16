using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Finances;

/// <summary>Les 4 positions du segmented control de statut de paiement — audit équipe
/// pluridisciplinaire dédié à l'interface principale du module Finances (RAPPORT.md) : remplace
/// le chip binaire "En retard ou impayé" (impossible jusqu'ici d'isoler "À jour" seul, ni de
/// distinguer "En retard" d'"Impayé"). Même idiome que FiltreStatutUtilisateur.</summary>
public enum FiltreStatutPaiement { Tous, AJour, EnRetard, Impaye }

/// <summary>Les 3 onglets de FinancesView — "Dépenses" (eau, électricité, travaux…) est nouveau
/// (audit équipe pluridisciplinaire, RAPPORT.md) : jusqu'ici, ce module ne traçait que l'argent
/// qui rentre, jamais celui qui sort. "Assignations" (Point 13.2 de l'audit, traçabilité) répare
/// une impasse réelle du tableau "Paiements" : un élève jamais assigné à aucun frais n'y apparaît
/// dans aucune ligne (ce tableau ne groupe que sur les échéanciers existants), ce qui rendait
/// impossible de repérer les oublis d'assignation en début d'année.</summary>
public enum OngletFinances { Paiements, Depenses, Assignations, Salaires }

/// <summary>
/// Alimente FinancesView : le tableau réel des élèves ayant des frais
/// assignés (échéanciers réels), les cartes de stats et la modale
/// "Enregistrer un paiement" — réécriture complète du 2026-09-20
/// (recommandation UX/UI validée), remplaçant les 10 lignes figées et
/// aucun bouton fonctionnel de la version d'origine.
///
/// Payé/Dû/Solde/Statut sont calculés EN DIRECT depuis les échéanciers
/// réels (GET /api/echeanciers), jamais lus depuis GET /api/syntheses-financieres
/// : cette synthèse n'est mise à jour que par CreerPaiementHandler (au
/// premier paiement), donc un élève tout juste assigné à des frais mais
/// n'ayant encore rien payé n'y apparaîtrait pas encore — même raisonnement
/// que le badge "Délai dépassé" de Présences, calculé depuis une date
/// réelle plutôt que depuis un état potentiellement absent/périmé.
///
/// "Envoyer un rappel" (ligne et barre groupée) est retiré : aucun canal
/// d'envoi (SMS/e-mail) n'existe dans ce projet — l'inventer mentirait à
/// l'écran, même politique que "Imprimer" ailleurs. La gestion complète des
/// types de frais/périodes/modes de paiement (écrans CRUD dédiés) reste en
/// Phase 2 — Paramètres financiers ; cet écran offre juste assez de création
/// à la volée (modales AssignerFraisView/EnregistrerPaiementView) pour ne
/// pas être une impasse sur une installation neuve.
///
/// Réécriture du 2026-10-07 (audit équipe pluridisciplinaire dédié à l'interface principale du
/// module Finances, RAPPORT.md) : (1) pagination réelle 20/page sur le tableau Paiements (même
/// convention qu'Utilisateurs/Enseignants/Élèves), (2) le chip binaire devient un segmented
/// control à 4 positions (<see cref="FiltreStatutPaiement"/>), (3) un filtre de classe dédié
/// apparaît, (4) un nouvel onglet "Dépenses" trace désormais l'argent qui sort (factures d'eau,
/// d'électricité, travaux…), avec sa propre recherche/filtre/pagination, (5) deux nouvelles cartes
/// de stats ("Dépenses" et "Solde net") complètent les 3 déjà réelles.
/// </summary>
public partial class FinancesViewModel : ViewModelBase, IDemandeNavigation
{
    /// <summary>Taille de page de LignesAffichees/LignesDepensesAffichees — la liste complète est
    /// déjà chargée en mémoire (offline-first), paginer n'est qu'une découpe locale — même
    /// convention qu'UtilisateursListeViewModel/EnseignantsListeViewModel.</summary>
    private const int TaillePage = 20;

    private const string ToutesLesClasses = "Toutes les classes";
    private const string ToutesLesCategories = "Toutes les catégories";

    private readonly IEleveRepository _serviceEleves;
    private readonly IClasseRepository _serviceClasses;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly ITypeFraisRepository _serviceTypesFrais;
    private readonly IPeriodeFraisRepository _servicePeriodesFrais;
    private readonly IGrilleTarifaireRepository _serviceGrillesTarifaires;
    private readonly IModePaiementRepository _serviceModesPaiement;
    private readonly IEcheancierRepository _serviceEcheanciers;
    private readonly IPaiementRepository _servicePaiements;
    private readonly IRecuRepository _serviceRecus;
    private readonly ICategorieDepenseRepository _serviceCategoriesDepense;
    private readonly IDepenseRepository _serviceDepenses;
    private readonly ISalairesRepository? _serviceSalaires;
    private readonly IEnseignantRepository? _serviceEnseignants;

    private IReadOnlyList<EleveApiDto> _eleves = [];
    private IReadOnlyList<InscriptionApiDto> _inscriptions = [];
    private IReadOnlyList<TypeFraisApiDto> _typesFrais = [];
    private IReadOnlyList<PeriodeFraisApiDto> _periodesFrais = [];
    private IReadOnlyList<ModePaiementApiDto> _modesPaiement = [];
    private IReadOnlyList<EcheancierApiDto> _echeanciers = [];
    private readonly IAnneeScolaireRepository? _serviceAnnees;
    private Guid? _anneeActiveId;

    /// <summary>RAPPORT.md §153 : la liste des paiements montre l'année scolaire active ; cochée, elle ajoute les années précédentes
    /// (dettes anciennes comprises). Une ligne sans année (ancienne, non rattachée) est toujours montrée.</summary>
    [ObservableProperty]
    public partial bool AfficherAnneesPrecedentes { get; set; }

    [ObservableProperty]
    public partial string TexteAnneesPrecedentes { get; set; } = "Inclure les années précédentes";

    partial void OnAfficherAnneesPrecedentesChanged(bool value)
    {
        PageActuelle = 1;
        RafraichirLignes();
        RecalculerStats();
    }

    private IEnumerable<EcheancierApiDto> EcheanciersAffiches =>
        AfficherAnneesPrecedentes || _anneeActiveId is null
            ? _echeanciers
            : _echeanciers.Where(e => e.AnneeScolaireId is null || e.AnneeScolaireId == _anneeActiveId);
    private IReadOnlyList<RecuApiDto> _recus = [];
    private IReadOnlyList<CategorieDepenseApiDto> _categoriesDepense = [];
    private IReadOnlyList<DepenseApiDto> _depenses = [];
    private IReadOnlyList<AssignationEleveApiDto> _assignationsParEleve = [];
    private List<PaiementLigne> _lignesCompletes = [];
    private List<DepenseLigne> _lignesDepensesCompletes = [];
    private List<AssignationLigne> _lignesAssignationsCompletes = [];

    private string _colonneTri = "nom";
    private bool _triDescendant;

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(EstVide))]
    [NotifyPropertyChangedFor(nameof(TableauVisible))]
    [NotifyPropertyChangedFor(nameof(EstVideDepenses))]
    [NotifyPropertyChangedFor(nameof(TableauDepensesVisible))]
    [NotifyPropertyChangedFor(nameof(EstVideAssignations))]
    [NotifyPropertyChangedFor(nameof(TableauAssignationsVisible))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    [NotifyPropertyChangedFor(nameof(EstVide))]
    [NotifyPropertyChangedFor(nameof(TableauVisible))]
    [NotifyPropertyChangedFor(nameof(EstVideDepenses))]
    [NotifyPropertyChangedFor(nameof(TableauDepensesVisible))]
    [NotifyPropertyChangedFor(nameof(EstVideAssignations))]
    [NotifyPropertyChangedFor(nameof(TableauAssignationsVisible))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;

    // Actions proposées selon les droits (2026-10-28) : le service local et la synchronisation refusent ces écritures sans eux.
    /// <summary>« Enregistrer un paiement » : <c>paiement.creer</c>.</summary>
    public bool PeutEnregistrerPaiement { get; } = GardeDroits.Autorise(CodesPermission.PaiementCreer);

    /// <summary>« Assigner des frais » : <c>echeancier.creer</c>.</summary>
    public bool PeutAssignerFrais { get; } = GardeDroits.Autorise(CodesPermission.EcheancierCreer);

    /// <summary>« Enregistrer une dépense » : <c>depense.creer</c>.</summary>
    public bool PeutEnregistrerDepense { get; } = GardeDroits.Autorise(CodesPermission.DepenseCreer);

    /// <summary>« Annuler » une dépense : <c>depense.annuler</c>.</summary>
    public bool PeutAnnulerDepense { get; } = GardeDroits.Autorise(CodesPermission.DepenseAnnuler);
    public bool AErreur => ErreurChargement is not null;

    // ---------- Onglets ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstOngletPaiements))]
    [NotifyPropertyChangedFor(nameof(EstOngletDepenses))]
    [NotifyPropertyChangedFor(nameof(EstOngletAssignations))]
    [NotifyPropertyChangedFor(nameof(EstOngletSalaires))]
    public partial OngletFinances OngletActif { get; set; } = OngletFinances.Paiements;

    public bool EstOngletPaiements => OngletActif == OngletFinances.Paiements;
    public bool EstOngletDepenses => OngletActif == OngletFinances.Depenses;
    public bool EstOngletAssignations => OngletActif == OngletFinances.Assignations;
    public bool EstOngletSalaires => OngletActif == OngletFinances.Salaires;

    [RelayCommand]
    private void AfficherOngletPaiements() => OngletActif = OngletFinances.Paiements;

    [RelayCommand]
    private void AfficherOngletDepenses() => OngletActif = OngletFinances.Depenses;

    [RelayCommand]
    private void AfficherOngletAssignations() => OngletActif = OngletFinances.Assignations;

    [RelayCommand]
    private void AfficherOngletSalaires() => OngletActif = OngletFinances.Salaires;

    // ---------- Onglet Salaires (spec 2026-11-03) ----------

    /// <summary>Salaires prévus et payés : réservés à qui consulte les dépenses (les autres postes ne reçoivent pas ces lignes).</summary>
    public bool VoitSalaires { get; }

    public bool PeutPayerSalaire { get; }

    private IReadOnlyList<RemunerationApiDto> _remunerations = [];
    private IReadOnlyList<EnseignantSalaire> _enseignantsSalaires = [];

    public ObservableCollection<SalaireLigne> LignesSalaires { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LibelleMoisSalaires))]
    public partial DateTime MoisSalaires { get; set; } = CalculSalaires.Mois(DateTime.Today);

    partial void OnMoisSalairesChanged(DateTime value) => RafraichirLignesSalaires();

    public string LibelleMoisSalaires
    {
        get
        {
            var texte = MoisSalaires.ToString("MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"));
            return char.ToUpperInvariant(texte[0]) + texte[1..];
        }
    }

    [ObservableProperty]
    public partial string TotalPrevuSalaires { get; set; } = SalaireLigne.Fcfa(0);

    [ObservableProperty]
    public partial string TotalPayeSalaires { get; set; } = SalaireLigne.Fcfa(0);

    [ObservableProperty]
    public partial string TotalResteSalaires { get; set; } = SalaireLigne.Fcfa(0);

    [ObservableProperty]
    public partial string? ErreurSalaires { get; set; }

    public bool EstVideSalaires => LignesSalaires.Count == 0;

    [RelayCommand]
    private void MoisPrecedentSalaires() => MoisSalaires = MoisSalaires.AddMonths(-1);

    [RelayCommand]
    private void MoisSuivantSalaires() => MoisSalaires = MoisSalaires.AddMonths(1);

    private async Task ChargerSalairesAsync()
    {
        if (!VoitSalaires) return;
        try
        {
            var tacheRemunerations = _serviceSalaires!.ObtenirRemunerationsAsync(CancellationToken.None);
            var tacheEnseignants = _serviceEnseignants!.ObtenirEnseignantsAsync(CancellationToken.None);
            await Task.WhenAll(tacheRemunerations, tacheEnseignants);
            _remunerations = tacheRemunerations.Result;
            _enseignantsSalaires = tacheEnseignants.Result.Select(e => new EnseignantSalaire(e.Id, $"{e.Prenom} {e.Nom}", e.Actif)).ToList();
            ErreurSalaires = null;
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or GenieSoft.Domain.Exceptions.DomainException or System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurSalaires = ex is AppelApiEchoueException or GenieSoft.Domain.Exceptions.DomainException ? ex.Message : TraducteurErreurs.VersMessageHumain(ex);
        }

        RafraichirLignesSalaires();
    }

    private void RafraichirLignesSalaires()
    {
        if (!VoitSalaires) return;
        var lignes = CalculSalaires.Lignes(MoisSalaires, _enseignantsSalaires, _remunerations, _depenses);
        LignesSalaires.Clear();
        foreach (var ligne in lignes) LignesSalaires.Add(new SalaireLigne(ligne));
        TotalPrevuSalaires = SalaireLigne.Fcfa(lignes.Where(l => l.Remuneration?.Mode == GenieSoft.Domain.Enums.ModeRemuneration.Mensuel).Sum(l => l.Remuneration!.Montant));
        TotalPayeSalaires = SalaireLigne.Fcfa(lignes.Sum(l => l.Paye));
        TotalResteSalaires = SalaireLigne.Fcfa(lignes.Where(l => l.Reste > 0).Sum(l => l.Reste!.Value));
        OnPropertyChanged(nameof(EstVideSalaires));
    }

    [RelayCommand]
    private async Task PayerSalairePourLigneAsync(SalaireLigne ligne)
    {
        if (!PeutPayerSalaire) return;
        var vm = new PayerSalaireViewModel(ligne.Ligne, MoisSalaires, _modesPaiement, _serviceSalaires!);
        if (await ServiceModal.Instance.OuvrirAsync(vm) == true) await RechargerDonneesAsync();
    }

    public ObservableCollection<PaiementLigne> Lignes { get; } = [];
    public ObservableCollection<PaiementLigne> LignesAffichees { get; } = [];

    // ---------- Cartes de stats ----------

    [ObservableProperty]
    public partial string TexteEnRetardEyebrow { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteEnRetardStat { get; set; } = "0 élève";

    [ObservableProperty]
    public partial string TexteEnRetardDelta { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteEncaisseStat { get; set; } = "0 FCFA";

    [ObservableProperty]
    public partial string TexteEncaisseDelta { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteRecusStat { get; set; } = "0";

    /// <summary>Carte "Dépenses" (2026-10-07, audit dédié) : total des dépenses non annulées,
    /// même échelle (cumul depuis le début, pas "ce mois") que la carte "Encaissé" existante.</summary>
    [ObservableProperty]
    public partial string TexteDepensesStat { get; set; } = "0 FCFA";

    [ObservableProperty]
    public partial string TexteDepensesDelta { get; set; } = string.Empty;

    /// <summary>Carte "Solde net" (2026-10-07, audit dédié) : Encaissé − Dépenses, la question à
    /// laquelle aucune des 3 cartes d'origine ne répondait directement.</summary>
    [ObservableProperty]
    public partial string TexteSoldeNetStat { get; set; } = "0 FCFA";

    [ObservableProperty]
    public partial string TexteSoldeNetDelta { get; set; } = string.Empty;

    // ---------- Tableau Paiements ----------

    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    /// <summary>Segmented control à 4 positions (2026-10-07, audit dédié) — remplace le chip
    /// binaire d'origine (voir la remarque de tête de cette classe).</summary>
    [ObservableProperty]
    public partial FiltreStatutPaiement FiltreStatut { get; set; } = FiltreStatutPaiement.Tous;

    partial void OnFiltreStatutChanged(FiltreStatutPaiement value)
    {
        PageActuelle = 1;
        AppliquerFiltreEtTri();
    }

    /// <summary>Filtre de classe dédié (2026-10-07, audit dédié) — jusqu'ici, "classe" n'était
    /// qu'un terme de recherche libre parmi d'autres, sans sélecteur dédié.</summary>
    public ObservableCollection<string> ClassesDisponibles { get; } = [ToutesLesClasses];

    [ObservableProperty]
    public partial string ClasseFiltre { get; set; } = ToutesLesClasses;

    partial void OnClasseFiltreChanged(string value)
    {
        PageActuelle = 1;
        AppliquerFiltreEtTri();
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PagePrecedenteCommand))]
    [NotifyCanExecuteChangedFor(nameof(PageSuivanteCommand))]
    public partial int PageActuelle { get; set; } = 1;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PageSuivanteCommand))]
    public partial int NombreDePages { get; set; } = 1;

    [ObservableProperty]
    public partial string TexteAffichage { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstVide))]
    [NotifyPropertyChangedFor(nameof(TableauVisible))]
    public partial int NombreLignes { get; set; }

    /// <summary>Aucune ligne à afficher alors que le chargement a réussi —
    /// soit personne n'a encore de frais assignés (installation neuve), soit
    /// la recherche/le filtre en cours ne retient rien.</summary>
    public bool EstVide => EstPret && NombreLignes == 0;

    public bool TableauVisible => EstPret && NombreLignes > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    public bool BarreSelectionVisible => NombreSelectionnes > 0;
    public string TexteSelection => $"{NombreSelectionnes} élève(s) sélectionné(s)";

    public bool ToutSelectionne
    {
        get => LignesAffichees.Count > 0 && LignesAffichees.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in LignesAffichees) ligne.EstSelectionne = value;
        }
    }

    [ObservableProperty]
    public partial string StatutAction { get; set; } = string.Empty;

    // ---------- Tableau Dépenses ----------

    public ObservableCollection<DepenseLigne> LignesDepenses { get; } = [];
    public ObservableCollection<DepenseLigne> LignesDepensesAffichees { get; } = [];

    [ObservableProperty]
    public partial string TermeRechercheDepenses { get; set; } = string.Empty;

    partial void OnTermeRechercheDepensesChanged(string value)
    {
        PageActuelleDepenses = 1;
        AppliquerFiltreDepenses();
    }

    public ObservableCollection<string> CategoriesFiltreDisponibles { get; } = [ToutesLesCategories];

    [ObservableProperty]
    public partial string CategorieFiltreDepense { get; set; } = ToutesLesCategories;

    partial void OnCategorieFiltreDepenseChanged(string value)
    {
        PageActuelleDepenses = 1;
        AppliquerFiltreDepenses();
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PagePrecedenteDepensesCommand))]
    [NotifyCanExecuteChangedFor(nameof(PageSuivanteDepensesCommand))]
    public partial int PageActuelleDepenses { get; set; } = 1;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PageSuivanteDepensesCommand))]
    public partial int NombreDePagesDepenses { get; set; } = 1;

    [ObservableProperty]
    public partial string TexteAffichageDepenses { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstVideDepenses))]
    [NotifyPropertyChangedFor(nameof(TableauDepensesVisible))]
    public partial int NombreLignesDepenses { get; set; }

    public bool EstVideDepenses => EstPret && NombreLignesDepenses == 0;
    public bool TableauDepensesVisible => EstPret && NombreLignesDepenses > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionDepensesVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelectionDepenses))]
    public partial int NombreSelectionnesDepenses { get; set; }

    public bool BarreSelectionDepensesVisible => NombreSelectionnesDepenses > 0;
    public string TexteSelectionDepenses => $"{NombreSelectionnesDepenses} dépense(s) sélectionnée(s)";

    public bool ToutSelectionneDepenses
    {
        get => LignesDepensesAffichees.Count > 0 && LignesDepensesAffichees.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in LignesDepensesAffichees) ligne.EstSelectionne = value;
        }
    }

    // ---------- Tableau Assignations (Point 13.2 de l'audit, traçabilité) ----------

    public ObservableCollection<AssignationLigne> LignesAssignations { get; } = [];
    public ObservableCollection<AssignationLigne> LignesAssignationsAffichees { get; } = [];

    [ObservableProperty]
    public partial string TermeRechercheAssignations { get; set; } = string.Empty;

    partial void OnTermeRechercheAssignationsChanged(string value)
    {
        PageActuelleAssignations = 1;
        AppliquerFiltreAssignations();
    }

    /// <summary>Isole les élèves à 0 assignation (sous-rapport (a) de l'audit) — sans ce filtre,
    /// ils seraient noyés dans la liste complète de tous les élèves actifs.</summary>
    [ObservableProperty]
    public partial bool FiltreJamaisAssigneSeulement { get; set; }

    partial void OnFiltreJamaisAssigneSeulementChanged(bool value)
    {
        PageActuelleAssignations = 1;
        AppliquerFiltreAssignations();
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PagePrecedenteAssignationsCommand))]
    [NotifyCanExecuteChangedFor(nameof(PageSuivanteAssignationsCommand))]
    public partial int PageActuelleAssignations { get; set; } = 1;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PageSuivanteAssignationsCommand))]
    public partial int NombreDePagesAssignations { get; set; } = 1;

    [ObservableProperty]
    public partial string TexteAffichageAssignations { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstVideAssignations))]
    [NotifyPropertyChangedFor(nameof(TableauAssignationsVisible))]
    public partial int NombreLignesAssignations { get; set; }

    public bool EstVideAssignations => EstPret && NombreLignesAssignations == 0;
    public bool TableauAssignationsVisible => EstPret && NombreLignesAssignations > 0;

    public FinancesViewModel()
        : this(
            ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<ITypeFraisRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IPeriodeFraisRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IGrilleTarifaireRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IModePaiementRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEcheancierRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IPaiementRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IRecuRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<ICategorieDepenseRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IDepenseRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<ISalairesRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>())
    {
    }

    public FinancesViewModel(
        IEleveRepository serviceEleves, IClasseRepository serviceClasses, IInscriptionRepository serviceInscriptions,
        ITypeFraisRepository serviceTypesFrais, IPeriodeFraisRepository servicePeriodesFrais, IGrilleTarifaireRepository serviceGrillesTarifaires,
        IModePaiementRepository serviceModesPaiement,
        IEcheancierRepository serviceEcheanciers, IPaiementRepository servicePaiements, IRecuRepository serviceRecus,
        ICategorieDepenseRepository serviceCategoriesDepense, IDepenseRepository serviceDepenses,
        ISalairesRepository? serviceSalaires = null, IEnseignantRepository? serviceEnseignants = null,
        IAnneeScolaireRepository? serviceAnnees = null)
    {
        _serviceAnnees = serviceAnnees;
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _serviceInscriptions = serviceInscriptions;
        _serviceTypesFrais = serviceTypesFrais;
        _servicePeriodesFrais = servicePeriodesFrais;
        _serviceGrillesTarifaires = serviceGrillesTarifaires;
        _serviceModesPaiement = serviceModesPaiement;
        _serviceEcheanciers = serviceEcheanciers;
        _servicePaiements = servicePaiements;
        _serviceRecus = serviceRecus;
        _serviceCategoriesDepense = serviceCategoriesDepense;
        _serviceDepenses = serviceDepenses;
        _serviceSalaires = serviceSalaires;
        _serviceEnseignants = serviceEnseignants;
        VoitSalaires = serviceSalaires is not null && serviceEnseignants is not null && GardeDroits.Autorise(CodesPermission.DepenseConsulter);
        PeutPayerSalaire = VoitSalaires && GardeDroits.Autorise(CodesPermission.DepenseCreer);

        _classesParId = [];
        _ = ChargerDonneesInitialesAsync();
    }

    private Dictionary<Guid, ClasseApiDto> _classesParId;

    private async Task ChargerDonneesInitialesAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter les finances.";
            EstChargement = false;
            return;
        }

        if (!GardeDroits.AutoriseUnDe(CodesPermission.PaiementConsulter, CodesPermission.DepenseConsulter))
        {
            ErreurChargement = GardeDroits.MessageRefus("consulter cet écran");
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheEleves = _serviceEleves.ObtenirElevesAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
            var tacheTypesFrais = _serviceTypesFrais.ObtenirTypesFraisAsync(ct);
            var tachePeriodesFrais = _servicePeriodesFrais.ObtenirPeriodesFraisAsync(ct);
            var tacheModesPaiement = _serviceModesPaiement.ObtenirModesPaiementAsync(ct);
            var tacheEcheanciers = _serviceEcheanciers.ObtenirEcheanciersAsync(ct);
            var tacheRecus = _serviceRecus.ObtenirRecusAsync(ct);
            var tacheCategoriesDepense = _serviceCategoriesDepense.ObtenirCategoriesDepenseAsync(ct);
            var tacheDepenses = _serviceDepenses.ObtenirDepensesAsync(ct);
            var tacheAssignationsParEleve = _serviceEcheanciers.ObtenirAssignationsParEleveAsync(ct);
            await Task.WhenAll(
                tacheEleves, tacheClasses, tacheInscriptions, tacheTypesFrais, tachePeriodesFrais,
                tacheModesPaiement, tacheEcheanciers, tacheRecus, tacheCategoriesDepense, tacheDepenses,
                tacheAssignationsParEleve);

            _eleves = tacheEleves.Result;
            _classesParId = tacheClasses.Result.ToDictionary(c => c.Id);
            _inscriptions = tacheInscriptions.Result;
            _typesFrais = tacheTypesFrais.Result;
            _periodesFrais = tachePeriodesFrais.Result;
            _modesPaiement = tacheModesPaiement.Result;
            _echeanciers = tacheEcheanciers.Result;
            _recus = tacheRecus.Result;
            _categoriesDepense = tacheCategoriesDepense.Result;
            _depenses = tacheDepenses.Result;
            _assignationsParEleve = tacheAssignationsParEleve.Result;
            await ChargerAnneeActiveAsync(ct);

            RafraichirLignes();
            RafraichirLignesDepenses();
            RafraichirLignesAssignations();
            RecalculerStats();
            await ChargerSalairesAsync();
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
        }
    }

    /// <summary>Reconstruit _lignesCompletes à partir des échéanciers réels,
    /// groupés par élève — voir la remarque de tête sur le choix de ne
    /// jamais dépendre de GET /api/syntheses-financieres pour cet
    /// écran.</summary>
    private void RafraichirLignes()
    {
        var lignes = new List<PaiementLigne>();

        foreach (var groupe in EcheanciersAffiches.GroupBy(e => e.EleveId))
        {
            var eleve = _eleves.FirstOrDefault(e => e.Id == groupe.Key);
            if (eleve is null) continue;

            var totalReduction = groupe.Sum(e => e.MontantReduction);
            var totalDu = groupe.Sum(e => e.MontantTotal) - totalReduction;
            var totalPaye = groupe.Sum(e => e.MontantPaye);
            var solde = Math.Max(0m, totalDu - totalPaye);
            var echeanceProchaine = groupe.Where(e => e.Solde > 0 && e.Echeance.HasValue).OrderBy(e => e.Echeance).FirstOrDefault()?.Echeance;

            var inscription = _inscriptions.FirstOrDefault(i => i.EleveId == groupe.Key);
            var classe = inscription is not null ? _classesParId.GetValueOrDefault(inscription.ClasseId) : null;

            var dernierRecu = _recus
                .Where(r => r.EleveId == groupe.Key && !r.Annule)
                .OrderByDescending(r => r.DateEmission)
                .FirstOrDefault();

            lignes.Add(new PaiementLigne(
                eleve.Id, $"{eleve.Prenom} {eleve.Nom}", CalculerInitiales(eleve.Prenom, eleve.Nom), eleve.NumeroMatricule,
                classe?.Nom ?? "—", totalDu, totalPaye, solde, echeanceProchaine, dernierRecu?.Id, totalReduction));
        }

        foreach (var ligne in lignes)
        {
            ligne.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(PaiementLigne.EstSelectionne)) RecalculerSelection();
            };
        }

        _lignesCompletes = lignes;

        // Filtre de classe (2026-10-07, audit dédié) : reconstruit la liste des classes
        // distinctes à chaque rechargement — une classe qui n'a plus aucun élève avec des frais
        // disparaît naturellement de la liste plutôt que de laisser un filtre mort sélectionnable.
        var classeSelectionnee = ClasseFiltre;
        ClassesDisponibles.Clear();
        ClassesDisponibles.Add(ToutesLesClasses);
        foreach (var classe in lignes.Select(l => l.Classe).Where(c => c != "—").Distinct().OrderBy(c => c, StringComparer.OrdinalIgnoreCase))
            ClassesDisponibles.Add(classe);
        ClasseFiltre = ClassesDisponibles.Contains(classeSelectionnee) ? classeSelectionnee : ToutesLesClasses;

        Lignes.Clear();
        foreach (var ligne in lignes) Lignes.Add(ligne);

        AppliquerFiltreEtTri();
    }

    private void AppliquerFiltreEtTri()
    {
        IEnumerable<PaiementLigne> requete = Lignes;

        requete = FiltreStatut switch
        {
            FiltreStatutPaiement.AJour => requete.Where(l => l.Statut == StatutPaiementCalcule.AJour),
            FiltreStatutPaiement.EnRetard => requete.Where(l => l.Statut == StatutPaiementCalcule.EnRetard),
            FiltreStatutPaiement.Impaye => requete.Where(l => l.Statut == StatutPaiementCalcule.Impaye),
            _ => requete,
        };

        if (ClasseFiltre != ToutesLesClasses)
            requete = requete.Where(l => l.Classe == ClasseFiltre);

        if (!string.IsNullOrWhiteSpace(TermeRecherche))
        {
            var terme = TermeRecherche.Trim();
            requete = requete.Where(l =>
                l.Nom.Contains(terme, StringComparison.OrdinalIgnoreCase) ||
                l.Matricule.Contains(terme, StringComparison.OrdinalIgnoreCase) ||
                l.Classe.Contains(terme, StringComparison.OrdinalIgnoreCase));
        }

        requete = _colonneTri switch
        {
            "solde" => _triDescendant ? requete.OrderByDescending(l => l.Solde) : requete.OrderBy(l => l.Solde),
            "statut" => _triDescendant ? requete.OrderByDescending(l => l.Statut) : requete.OrderBy(l => l.Statut),
            _ => _triDescendant ? requete.OrderByDescending(l => l.Nom) : requete.OrderBy(l => l.Nom),
        };

        var liste = requete.ToList();
        var total = liste.Count;
        NombreDePages = Math.Max(1, (int)Math.Ceiling(total / (double)TaillePage));
        if (PageActuelle > NombreDePages) PageActuelle = NombreDePages;
        if (PageActuelle < 1) PageActuelle = 1;

        LignesAffichees.Clear();
        foreach (var ligne in liste.Skip((PageActuelle - 1) * TaillePage).Take(TaillePage))
            LignesAffichees.Add(ligne);

        NombreLignes = total;
        TexteAffichage = total == 0
            ? "Aucun élève ne correspond à ces critères"
            : $"Affichage de {(PageActuelle - 1) * TaillePage + 1} à {Math.Min(PageActuelle * TaillePage, total)} sur {total} élève(s)";
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    partial void OnTermeRechercheChanged(string value)
    {
        PageActuelle = 1;
        AppliquerFiltreEtTri();
    }

    [RelayCommand]
    private void TrierPar(string colonne)
    {
        if (_colonneTri == colonne) _triDescendant = !_triDescendant;
        else { _colonneTri = colonne; _triDescendant = colonne is "solde"; }
        AppliquerFiltreEtTri();
    }

    [RelayCommand(CanExecute = nameof(PeutPagePrecedente))]
    private void PagePrecedente()
    {
        PageActuelle--;
        AppliquerFiltreEtTri();
    }

    private bool PeutPagePrecedente() => PageActuelle > 1;

    [RelayCommand(CanExecute = nameof(PeutPageSuivante))]
    private void PageSuivante()
    {
        PageActuelle++;
        AppliquerFiltreEtTri();
    }

    private bool PeutPageSuivante() => PageActuelle < NombreDePages;

    /// <summary>Reconstruit _lignesDepensesCompletes à partir des dépenses réelles (2026-10-07,
    /// audit dédié) — résout catégorie/mode de paiement depuis les listes déjà chargées, même
    /// patron que RafraichirLignes pour les paiements.</summary>
    private void RafraichirLignesDepenses()
    {
        var nomsCategories = _categoriesDepense.ToDictionary(c => c.Id, c => c.Nom);
        var libellesModes = _modesPaiement.ToDictionary(m => m.Id, m => m.Libelle);

        var lignes = _depenses.Select(d => new DepenseLigne(
            d.Id, d.DateDepense, nomsCategories.GetValueOrDefault(d.CategorieDepenseId, "—"), d.Fournisseur,
            libellesModes.GetValueOrDefault(d.ModePaiementId, "—"), d.Montant, d.ReferenceFacture, d.Description,
            d.Annulee, d.MotifAnnulation)).ToList();

        foreach (var ligne in lignes)
        {
            ligne.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(DepenseLigne.EstSelectionne)) RecalculerSelectionDepenses();
            };
        }

        _lignesDepensesCompletes = lignes;

        var categorieSelectionnee = CategorieFiltreDepense;
        CategoriesFiltreDisponibles.Clear();
        CategoriesFiltreDisponibles.Add(ToutesLesCategories);
        foreach (var categorie in lignes.Select(l => l.CategorieNom).Where(c => c != "—").Distinct().OrderBy(c => c, StringComparer.OrdinalIgnoreCase))
            CategoriesFiltreDisponibles.Add(categorie);
        CategorieFiltreDepense = CategoriesFiltreDisponibles.Contains(categorieSelectionnee) ? categorieSelectionnee : ToutesLesCategories;

        LignesDepenses.Clear();
        foreach (var ligne in lignes) LignesDepenses.Add(ligne);

        AppliquerFiltreDepenses();
    }

    private void AppliquerFiltreDepenses()
    {
        IEnumerable<DepenseLigne> requete = LignesDepenses.OrderByDescending(l => l.DateDepense);

        if (CategorieFiltreDepense != ToutesLesCategories)
            requete = requete.Where(l => l.CategorieNom == CategorieFiltreDepense);

        if (!string.IsNullOrWhiteSpace(TermeRechercheDepenses))
        {
            var terme = TermeRechercheDepenses.Trim();
            requete = requete.Where(l =>
                l.Fournisseur.Contains(terme, StringComparison.OrdinalIgnoreCase) ||
                (l.ReferenceFacture is not null && l.ReferenceFacture.Contains(terme, StringComparison.OrdinalIgnoreCase)) ||
                (l.Description is not null && l.Description.Contains(terme, StringComparison.OrdinalIgnoreCase)));
        }

        var liste = requete.ToList();
        var total = liste.Count;
        NombreDePagesDepenses = Math.Max(1, (int)Math.Ceiling(total / (double)TaillePage));
        if (PageActuelleDepenses > NombreDePagesDepenses) PageActuelleDepenses = NombreDePagesDepenses;
        if (PageActuelleDepenses < 1) PageActuelleDepenses = 1;

        LignesDepensesAffichees.Clear();
        foreach (var ligne in liste.Skip((PageActuelleDepenses - 1) * TaillePage).Take(TaillePage))
            LignesDepensesAffichees.Add(ligne);

        NombreLignesDepenses = total;
        TexteAffichageDepenses = total == 0
            ? "Aucune dépense ne correspond à ces critères"
            : $"Affichage de {(PageActuelleDepenses - 1) * TaillePage + 1} à {Math.Min(PageActuelleDepenses * TaillePage, total)} sur {total} dépense(s)";
        OnPropertyChanged(nameof(ToutSelectionneDepenses));
    }

    [RelayCommand(CanExecute = nameof(PeutPagePrecedenteDepenses))]
    private void PagePrecedenteDepenses()
    {
        PageActuelleDepenses--;
        AppliquerFiltreDepenses();
    }

    private bool PeutPagePrecedenteDepenses() => PageActuelleDepenses > 1;

    [RelayCommand(CanExecute = nameof(PeutPageSuivanteDepenses))]
    private void PageSuivanteDepenses()
    {
        PageActuelleDepenses++;
        AppliquerFiltreDepenses();
    }

    private bool PeutPageSuivanteDepenses() => PageActuelleDepenses < NombreDePagesDepenses;

    /// <summary>Reconstruit _lignesAssignationsCompletes à partir de _assignationsParEleve
    /// (Point 13.2 de l'audit) — résout nom/matricule/classe depuis les listes déjà chargées, même
    /// patron que RafraichirLignes/RafraichirLignesDepenses.</summary>
    private void RafraichirLignesAssignations()
    {
        var nombreParEleve = _assignationsParEleve.ToDictionary(a => a.EleveId, a => a.NombreAssignations);

        // Seuls les élèves ACTIFS (même filtre que ObtenirAssignationsParEleveHandler côté
        // serveur) — un élève inactif absent de nombreParEleve ne doit pas apparaître avec
        // NombreAssignations=0, il doit simplement être absent de ce rapport.
        var lignes = _eleves.Where(e => e.Actif).Select(eleve =>
        {
            var inscription = _inscriptions.FirstOrDefault(i => i.EleveId == eleve.Id);
            var classe = inscription is not null ? _classesParId.GetValueOrDefault(inscription.ClasseId) : null;
            return new AssignationLigne(
                eleve.Id, $"{eleve.Prenom} {eleve.Nom}", eleve.NumeroMatricule, classe?.Nom ?? "—",
                nombreParEleve.GetValueOrDefault(eleve.Id, 0));
        }).ToList();

        _lignesAssignationsCompletes = lignes;

        LignesAssignations.Clear();
        foreach (var ligne in lignes) LignesAssignations.Add(ligne);

        AppliquerFiltreAssignations();
    }

    private void AppliquerFiltreAssignations()
    {
        IEnumerable<AssignationLigne> requete = LignesAssignations.OrderBy(l => l.Nom, StringComparer.OrdinalIgnoreCase);

        if (FiltreJamaisAssigneSeulement)
            requete = requete.Where(l => l.JamaisAssigne);

        if (!string.IsNullOrWhiteSpace(TermeRechercheAssignations))
        {
            var terme = TermeRechercheAssignations.Trim();
            requete = requete.Where(l =>
                l.Nom.Contains(terme, StringComparison.OrdinalIgnoreCase) ||
                l.Matricule.Contains(terme, StringComparison.OrdinalIgnoreCase) ||
                l.Classe.Contains(terme, StringComparison.OrdinalIgnoreCase));
        }

        var liste = requete.ToList();
        var total = liste.Count;
        NombreDePagesAssignations = Math.Max(1, (int)Math.Ceiling(total / (double)TaillePage));
        if (PageActuelleAssignations > NombreDePagesAssignations) PageActuelleAssignations = NombreDePagesAssignations;
        if (PageActuelleAssignations < 1) PageActuelleAssignations = 1;

        LignesAssignationsAffichees.Clear();
        foreach (var ligne in liste.Skip((PageActuelleAssignations - 1) * TaillePage).Take(TaillePage))
            LignesAssignationsAffichees.Add(ligne);

        NombreLignesAssignations = total;
        TexteAffichageAssignations = total == 0
            ? "Aucun élève ne correspond à ces critères"
            : $"Affichage de {(PageActuelleAssignations - 1) * TaillePage + 1} à {Math.Min(PageActuelleAssignations * TaillePage, total)} sur {total} élève(s)";
    }

    [RelayCommand(CanExecute = nameof(PeutPagePrecedenteAssignations))]
    private void PagePrecedenteAssignations()
    {
        PageActuelleAssignations--;
        AppliquerFiltreAssignations();
    }

    private bool PeutPagePrecedenteAssignations() => PageActuelleAssignations > 1;

    [RelayCommand(CanExecute = nameof(PeutPageSuivanteAssignations))]
    private void PageSuivanteAssignations()
    {
        PageActuelleAssignations++;
        AppliquerFiltreAssignations();
    }

    private bool PeutPageSuivanteAssignations() => PageActuelleAssignations < NombreDePagesAssignations;

    private void RecalculerStats()
    {
        var enRetardOuImpaye = _lignesCompletes.Where(l => l.Statut != StatutPaiementCalcule.AJour).ToList();
        TexteEnRetardEyebrow = $"{enRetardOuImpaye.Count} élève(s) en retard";
        TexteEnRetardStat = enRetardOuImpaye.Count switch { 0 => "0 élève", 1 => "1 élève", _ => $"{enRetardOuImpaye.Count} élèves" };
        TexteEnRetardDelta = $"{FormaterFcfa(enRetardOuImpaye.Sum(l => l.Solde))} FCFA en attente";

        var totalDu = _lignesCompletes.Sum(l => l.TotalDu);
        var totalPaye = _lignesCompletes.Sum(l => l.TotalPaye);
        TexteEncaisseStat = $"{FormaterFcfa(totalPaye)} FCFA";
        var pourcentage = totalDu > 0 ? (int)Math.Round(totalPaye / totalDu * 100m) : 0;
        TexteEncaisseDelta = totalDu > 0 ? $"{pourcentage} % sur {FormaterFcfa(totalDu)} FCFA attendus" : "Aucun frais assigné pour le moment";

        var recusValides = _recus.Count(r => !r.Annule);
        TexteRecusStat = recusValides.ToString(CultureInfo.InvariantCulture);

        // Cartes "Dépenses"/"Solde net" (2026-10-07, audit dédié) : cumul depuis le début, même
        // échelle que "Encaissé" ci-dessus — les dépenses annulées (traçabilité comptable, jamais
        // supprimées) ne comptent pas dans le total.
        var depensesValides = _depenses.Where(d => !d.Annulee).ToList();
        var totalDepenses = depensesValides.Sum(d => d.Montant);
        TexteDepensesStat = $"{FormaterFcfa(totalDepenses)} FCFA";
        TexteDepensesDelta = depensesValides.Count switch { 0 => "Aucune dépense enregistrée", 1 => "1 dépense enregistrée", _ => $"{depensesValides.Count} dépenses enregistrées" };

        var soldeNet = totalPaye - totalDepenses;
        TexteSoldeNetStat = $"{(soldeNet < 0 ? "-" : string.Empty)}{FormaterFcfa(Math.Abs(soldeNet))} FCFA";
        TexteSoldeNetDelta = "Encaissé − Dépenses";
    }

    private void RecalculerSelection()
    {
        NombreSelectionnes = Lignes.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    private void RecalculerSelectionDepenses()
    {
        NombreSelectionnesDepenses = LignesDepenses.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionneDepenses));
    }

    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var ligne in Lignes) ligne.EstSelectionne = false;
    }

    [RelayCommand]
    private void AnnulerSelectionDepenses()
    {
        foreach (var ligne in LignesDepenses) ligne.EstSelectionne = false;
    }

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }

    private static string FormaterFcfa(decimal montant) => montant.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");

    /// <summary>Même choix d'année active que le tableau de bord : celle qui couvre aujourd'hui, à défaut la plus récente.</summary>
    private async Task ChargerAnneeActiveAsync(CancellationToken ct)
    {
        if (_serviceAnnees is null) return;
        var annees = await _serviceAnnees.ObtenirAnneesScolairesAsync(ct);
        var aujourdHui = DateTime.UtcNow.Date;
        var active = annees.FirstOrDefault(a => a.DateDebut.Date <= aujourdHui && aujourdHui <= a.DateFin.Date)
                     ?? annees.OrderByDescending(a => a.DateDebut).FirstOrDefault();
        _anneeActiveId = active?.Id;
        if (active is not null) TexteAnneesPrecedentes = $"Inclure les années avant {active.Libelle}";
    }

    private async Task RechargerDonneesAsync()
    {
        var ct = CancellationToken.None;
        _echeanciers = await _serviceEcheanciers.ObtenirEcheanciersAsync(ct);
        _recus = await _serviceRecus.ObtenirRecusAsync(ct);
        _depenses = await _serviceDepenses.ObtenirDepensesAsync(ct);
        _assignationsParEleve = await _serviceEcheanciers.ObtenirAssignationsParEleveAsync(ct);
        RafraichirLignes();
        RafraichirLignesDepenses();
        RafraichirLignesAssignations();
        RecalculerStats();
        RafraichirLignesSalaires();
    }

    /// <summary>Bouton d'en-tête "Enregistrer un paiement" : aucun élève
    /// pré-sélectionné, à choisir dans la modale.</summary>
    [RelayCommand]
    private async Task EnregistrerPaiementAsync() => await OuvrirModalePaiementAsync(null);

    /// <summary>"Enregistrer un paiement" du menu d'une ligne : élève déjà
    /// connu, verrouillé dans la modale.</summary>
    [RelayCommand]
    private async Task EnregistrerPaiementPourLigneAsync(PaiementLigne ligne) =>
        await OuvrirModalePaiementAsync(_eleves.FirstOrDefault(e => e.Id == ligne.EleveId));

    private async Task OuvrirModalePaiementAsync(EleveApiDto? eleveInitial)
    {
        var nomsTypeFrais = _typesFrais.ToDictionary(t => t.Id, t => t.Nom);
        var libellesPeriodeFrais = _periodesFrais.ToDictionary(p => p.Id, p => p.Libelle);

        var vm = new EnregistrerPaiementViewModel(
            eleveInitial, _eleves, _echeanciers, nomsTypeFrais, libellesPeriodeFrais, _modesPaiement,
            _serviceModesPaiement, _servicePaiements, _serviceEcheanciers);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        // Recharge depuis le dépôt plutôt que de reprendre vm.ModesDisponibles (2026-10-07, audit
        // dédié) : cette collection n'expose plus que les modes NON archivés (picker de la
        // modale), alors que _modesPaiement doit rester complet — même correctif que celui déjà
        // appliqué à _typesFrais/_periodesFrais le 2026-10-06.
        _modesPaiement = await _serviceModesPaiement.ObtenirModesPaiementAsync(CancellationToken.None);
        if (enregistre == true) await RechargerDonneesAsync();
    }

    /// <summary>Bouton d'en-tête "Enregistrer une dépense" (2026-10-07, audit dédié) — même
    /// patron qu'EnregistrerPaiementAsync.</summary>
    [RelayCommand]
    private async Task EnregistrerDepenseAsync()
    {
        var vm = new EnregistrerDepenseViewModel(_categoriesDepense, _modesPaiement, _serviceCategoriesDepense, _serviceDepenses);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        // Recharge depuis le dépôt (2026-10-07, même raisonnement que les modes de paiement
        // ci-dessus) : _categoriesDepense doit rester complet pour résoudre le nom des dépenses
        // existantes, y compris celles créées avec une catégorie depuis archivée.
        _categoriesDepense = await _serviceCategoriesDepense.ObtenirCategoriesDepenseAsync(CancellationToken.None);
        if (enregistre == true) await RechargerDonneesAsync();
    }

    /// <summary>"Annuler" du menu d'une ligne de dépense (2026-10-07, audit dédié) : motif
    /// obligatoire, jamais de suppression physique — même raisonnement que l'annulation d'un
    /// reçu.</summary>
    [RelayCommand]
    private async Task AnnulerDepensePourLigneAsync(DepenseLigne ligne)
    {
        var recapitulatif = $"{ligne.Fournisseur} — {ligne.MontantAffiche} — {ligne.DateAffichee}";
        var vm = new AnnulerDepenseViewModel(ligne.Id, recapitulatif, _serviceDepenses);
        var annulee = await ServiceModal.Instance.OuvrirAsync(vm);
        if (annulee == true) await RechargerDonneesAsync();
    }

    /// <summary>"Assigner des frais" du menu d'une ligne : élève déjà connu,
    /// préselectionné dans la modale.</summary>
    [RelayCommand]
    private async Task AssignerFraisPourLigneAsync(PaiementLigne ligne) =>
        await OuvrirModaleAssignerFraisAsync(_eleves.FirstOrDefault(e => e.Id == ligne.EleveId));

    /// <summary>"Assigner des frais" d'une ligne de l'onglet Assignations (Point 13.2 de
    /// l'audit) — même patron qu'AssignerFraisPourLigneAsync, mais depuis un AssignationLigne
    /// (qui n'a qu'un EleveId, pas tout le reste d'un PaiementLigne).</summary>
    [RelayCommand]
    private async Task AssignerFraisPourEleveIdAsync(Guid eleveId) =>
        await OuvrirModaleAssignerFraisAsync(_eleves.FirstOrDefault(e => e.Id == eleveId));

    /// <summary>"Assigner des frais" du bandeau d'en-tête et de l'état vide
    /// (2026-09-30, corrige une impasse réelle) : jusqu'ici, "Assigner des
    /// frais" n'existait QUE dans le menu "…" d'une ligne du tableau — un
    /// élève sans aucun échéancier n'a encore aucune ligne, donc aucun moyen
    /// d'atteindre cette action pour la toute première fois (le message de
    /// l'état vide promettait ce parcours sans qu'il existe réellement).
    /// Même patron que EnregistrerPaiementAsync/EnregistrerPaiementPourLigneAsync
    /// juste au-dessus : élève à choisir dans la modale plutôt que
    /// préselectionné.</summary>
    [RelayCommand]
    private async Task AssignerFraisAsync() => await OuvrirModaleAssignerFraisAsync(null);

    /// <summary>Recharge _typesFrais/_periodesFrais depuis le dépôt plutôt que de reprendre
    /// TypesDisponibles/PeriodesDisponibles du ViewModel (2026-10-06, audit dédié) : ces deux
    /// collections n'exposent plus que les types/périodes NON archivés (voir
    /// AssignerFraisViewModel), alors que _typesFrais/_periodesFrais doivent rester complets — ils
    /// servent aussi à résoudre le nom affiché des échéanciers existants (ligne ~381), y compris
    /// ceux créés avec un type/une période depuis archivé.</summary>
    private async Task OuvrirModaleAssignerFraisAsync(EleveApiDto? eleveInitial)
    {
        var vm = new AssignerFraisViewModel(
            eleveInitial, _eleves, _inscriptions, _typesFrais, _periodesFrais, _serviceTypesFrais, _servicePeriodesFrais, _serviceEcheanciers,
            _serviceGrillesTarifaires);
        var assigne = await ServiceModal.Instance.OuvrirAsync(vm);

        var ct = CancellationToken.None;
        _typesFrais = await _serviceTypesFrais.ObtenirTypesFraisAsync(ct);
        _periodesFrais = await _servicePeriodesFrais.ObtenirPeriodesFraisAsync(ct);

        if (assigne == true) await RechargerDonneesAsync();
    }

    /// <summary>"Voir le reçu" du menu d'une ligne : navigue vers le
    /// document Reçu du dernier paiement de cet élève.</summary>
    [RelayCommand]
    private void VoirRecu(PaiementLigne ligne)
    {
        if (ligne.DernierRecuId is not { } recuId) return;
        ContexteRecu.Ouvrir(recuId, new OrigineNavigation("finances", "Finances"));
        NavigationDemandee?.Invoke(this, "recu");
    }

    /// <summary>Barre de sélection groupée, "Exporter" : construit un vrai
    /// CSV des lignes cochées — le code-behind se charge du sélecteur de
    /// fichiers du système (Avalonia.Platform.Storage), qui n'a rien à
    /// faire ici (même séparation que EnseignantsFicheViewModel/
    /// TelechargerDocumentAsync). Dispatché selon l'onglet actif (2026-10-07,
    /// audit dédié) : la barre de sélection n'est jamais visible pour les deux
    /// onglets en même temps, un seul bouton "Exporter" suffit.</summary>
    public (string NomFichier, byte[] Contenu) ConstruireExportCsv()
    {
        var builder = new StringBuilder();
        string nomFichier;

        if (OngletActif == OngletFinances.Depenses)
        {
            var selection = LignesDepenses.Where(l => l.EstSelectionne).ToList();
            builder.AppendLine("Date;Categorie;Fournisseur;ModePaiement;Montant;ReferenceFacture;Statut");
            foreach (var ligne in selection)
            {
                builder.AppendLine($"{ligne.DateDepense:yyyy-MM-dd};{ligne.CategorieNom};{ligne.Fournisseur};{ligne.ModePaiementLibelle};{ligne.Montant};{ligne.ReferenceFacture};{ligne.StatutLibelle}");
            }

            nomFichier = $"depenses-{DateTime.Today:yyyy-MM-dd}.csv";
        }
        else
        {
            var selection = Lignes.Where(l => l.EstSelectionne).ToList();
            builder.AppendLine("Nom;Matricule;Classe;Paye;Du;Solde;Statut");
            foreach (var ligne in selection)
            {
                builder.AppendLine($"{ligne.Nom};{ligne.Matricule};{ligne.Classe};{ligne.TotalPaye};{ligne.TotalDu};{ligne.Solde};{ligne.StatutLibelle}");
            }

            nomFichier = $"finances-{DateTime.Today:yyyy-MM-dd}.csv";
        }

        return (nomFichier, Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray());
    }
}
