using System;
using GenieSoft.Domain.Common;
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

/// <summary>Une pastille de filtre actif (Travail 5b).</summary>
public sealed record FiltreActif(string Cle, string Libelle);

/// <summary>Les 3 onglets de FinancesView — "Dépenses" (eau, électricité, travaux…) est nouveau
/// (audit équipe pluridisciplinaire, RAPPORT.md) : jusqu'ici, ce module ne traçait que l'argent
/// qui rentre, jamais celui qui sort. L'onglet « Assignations » est retiré (Travail 7a) :
/// les frais obligatoires s'appliquent seuls et la frise du panneau élève montre chaque frais facturé.</summary>
public enum OngletFinances { Paiements, Encaissements, Depenses, Salaires }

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
        (AfficherAnneesPrecedentes || _anneeActiveId is null
            ? _echeanciers
            : _echeanciers.Where(e => e.AnneeScolaireId is null || e.AnneeScolaireId == _anneeActiveId))
        // Travail 5a : le type de frais est un paramètre du calcul unique, pas un second calcul.
        .Where(e => TypeFiltreId is not { } type || e.TypeFraisId == type);
    private IReadOnlyList<RecuApiDto> _recus = [];
    private IReadOnlyList<CategorieDepenseApiDto> _categoriesDepense = [];
    private IReadOnlyList<DepenseApiDto> _depenses = [];
    private List<PaiementLigne> _lignesCompletes = [];
    /// <summary>Les lignes que les filtres retiennent (toutes pages) : les totaux du haut s'y appliquent (Travail 5a).</summary>
    private List<PaiementLigne>? _lignesFiltrees;
    private List<DepenseLigne> _lignesDepensesCompletes = [];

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
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    [NotifyPropertyChangedFor(nameof(EstVide))]
    [NotifyPropertyChangedFor(nameof(TableauVisible))]
    [NotifyPropertyChangedFor(nameof(EstVideDepenses))]
    [NotifyPropertyChangedFor(nameof(TableauDepensesVisible))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;

    // Actions proposées selon les droits (2026-10-28) : le service local et la synchronisation refusent ces écritures sans eux.
    /// <summary>« Enregistrer un paiement » : <c>paiement.creer</c>.</summary>
    public bool PeutEnregistrerPaiement { get; } = GardeDroits.Autorise(CodesPermission.PaiementCreer);

    /// <summary>« Assigner des frais » : <c>echeancier.creer</c>.</summary>
    public bool PeutAssignerFrais { get; } = GardeDroits.Autorise(CodesPermission.FraisParametrer);

    /// <summary>« Enregistrer une dépense » : <c>depense.creer</c>.</summary>
    public bool PeutEnregistrerDepense { get; } = GardeDroits.Autorise(CodesPermission.DepenseCreer);

    /// <summary>« Annuler » une dépense : <c>depense.annuler</c>.</summary>
    public bool PeutAnnulerDepense { get; } = GardeDroits.Autorise(CodesPermission.DepenseAnnuler);
    public bool AErreur => ErreurChargement is not null;

    // ---------- Onglets ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstOngletPaiements))]
    [NotifyPropertyChangedFor(nameof(EstOngletEncaissements))]
    [NotifyPropertyChangedFor(nameof(EstOngletDepenses))]
    [NotifyPropertyChangedFor(nameof(EstOngletSalaires))]
    public partial OngletFinances OngletActif { get; set; } = OngletFinances.Paiements;

    public bool EstOngletPaiements => OngletActif == OngletFinances.Paiements;
    public bool EstOngletDepenses => OngletActif == OngletFinances.Depenses;
    public bool EstOngletEncaissements => OngletActif == OngletFinances.Encaissements;
    public bool EstOngletSalaires => OngletActif == OngletFinances.Salaires;

    [RelayCommand]
    private void AfficherOngletPaiements() => OngletActif = OngletFinances.Paiements;

    [RelayCommand]
    private void AfficherOngletDepenses() => OngletActif = OngletFinances.Depenses;

    [RelayCommand]
    private void AfficherOngletSalaires() => OngletActif = OngletFinances.Salaires;

    // ---------- Travail 17b : onglet Encaissements (un reçu par ligne, du plus récent au plus ancien) ----------

    public const string TousLesModes = "Tous les modes";
    private const int LignesParPageEncaissements = 50;
    private const int LongueurMaxRechercheEncaissements = 50;

    /// <summary>Onglet à rouvrir au retour d'un reçu ouvert depuis Encaissements (la vue Finances est recréée à la navigation).</summary>
    private static OngletFinances? _ongletAuRetour;

    private IReadOnlyList<PaiementApiDto> _paiements = [];
    private List<LigneEncaissement> _encaissements = [];
    private DateTime _debutAnnee = new(DateTime.Today.Year, 1, 1);
    private DateTime _finAnnee = new(DateTime.Today.Year, 12, 31);
    private bool _moisEncaissementsInitialises;

    public bool VoitEncaissements { get; } = GardeDroits.Autorise(CodesPermission.PaiementConsulter);

    public IReadOnlyList<string> PeriodesEncaissements { get; } = ["Aujourd'hui", "Cette semaine", "Ce mois", "Mois précis", "Toute l'année", "Dates…"];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstMoisPrecisEncaissements), nameof(EstDatesEncaissements))]
    public partial int PeriodeEncaissementsIndex { get; set; } = (int)PeriodeEncaissements.Mois;

    public bool EstMoisPrecisEncaissements => PeriodeEncaissementsIndex == (int)PeriodeEncaissements.MoisPrecis;
    public bool EstDatesEncaissements => PeriodeEncaissementsIndex == (int)PeriodeEncaissements.Dates;

    public ObservableCollection<string> MoisEncaissements { get; } = [];

    [ObservableProperty]
    public partial string? MoisEncaissementsChoisi { get; set; }

    [ObservableProperty]
    public partial DateTime? DebutEncaissements { get; set; }

    [ObservableProperty]
    public partial DateTime? FinEncaissements { get; set; }

    public ObservableCollection<string> ModesEncaissements { get; } = [TousLesModes];

    [ObservableProperty]
    public partial string ModeEncaissements { get; set; } = TousLesModes;

    [ObservableProperty]
    public partial string RechercheEncaissements { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TexteOrdreEncaissements))]
    public partial bool EncaissementsRecentsEnHaut { get; set; } = true;

    public string TexteOrdreEncaissements => EncaissementsRecentsEnHaut ? "Plus récents en haut" : "Plus anciens en haut";

    public ObservableCollection<GroupeEncaissements> GroupesEncaissements { get; } = [];

    [ObservableProperty]
    public partial string TexteTotalEncaissements { get; set; } = string.Empty;

    /// <summary>Dates invalides ou affichage impossible : message clair, jamais d'erreur technique.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AMessageEncaissements))]
    public partial string? MessageEncaissements { get; set; }

    public bool AMessageEncaissements => MessageEncaissements is not null;

    [ObservableProperty]
    public partial bool AucunEncaissement { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PageEncaissementsPrecedenteCommand), nameof(PageEncaissementsSuivanteCommand))]
    public partial int PageEncaissements { get; set; } = 1;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PageEncaissementsSuivanteCommand))]
    public partial int NombrePagesEncaissements { get; set; } = 1;

    public string TextePageEncaissements => $"Page {PageEncaissements} sur {NombrePagesEncaissements}";

    partial void OnPeriodeEncaissementsIndexChanged(int value) => RafraichirEncaissementsDepuisPage1();
    partial void OnMoisEncaissementsChoisiChanged(string? value) => RafraichirEncaissementsDepuisPage1();
    partial void OnDebutEncaissementsChanged(DateTime? value) => RafraichirEncaissementsDepuisPage1();
    partial void OnFinEncaissementsChanged(DateTime? value) => RafraichirEncaissementsDepuisPage1();
    partial void OnModeEncaissementsChanged(string value) => RafraichirEncaissementsDepuisPage1();
    partial void OnEncaissementsRecentsEnHautChanged(bool value) => RafraichirEncaissements();
    partial void OnPageEncaissementsChanged(int value) => OnPropertyChanged(nameof(TextePageEncaissements));
    partial void OnNombrePagesEncaissementsChanged(int value) => OnPropertyChanged(nameof(TextePageEncaissements));

    partial void OnRechercheEncaissementsChanged(string value)
    {
        if (value.Length > LongueurMaxRechercheEncaissements)
        {
            RechercheEncaissements = value[..LongueurMaxRechercheEncaissements];
            return;
        }
        RafraichirEncaissementsDepuisPage1();
    }

    [RelayCommand]
    private void InverserOrdreEncaissements() => EncaissementsRecentsEnHaut = !EncaissementsRecentsEnHaut;

    [RelayCommand(CanExecute = nameof(PeutPageEncaissementsPrecedente))]
    private void PageEncaissementsPrecedente() { PageEncaissements--; RafraichirEncaissements(); }

    private bool PeutPageEncaissementsPrecedente() => PageEncaissements > 1;

    [RelayCommand(CanExecute = nameof(PeutPageEncaissementsSuivante))]
    private void PageEncaissementsSuivante() { PageEncaissements++; RafraichirEncaissements(); }

    private bool PeutPageEncaissementsSuivante() => PageEncaissements < NombrePagesEncaissements;

    /// <summary>Ouvre le reçu (réimpression DUPLICATA, annulation selon le rôle) ; le retour rouvre cet onglet.</summary>
    [RelayCommand]
    private void OuvrirEncaissement(LigneEncaissement? ligne)
    {
        if (ligne is null) return;
        ContexteRecu.Ouvrir(ligne.RecuId, new OrigineNavigation("finances", "Finances", () => _ongletAuRetour = OngletFinances.Encaissements));
        NavigationDemandee?.Invoke(this, "recu");
    }

    private void ConstruireEncaissements()
    {
        var modes = _modesPaiement.ToDictionary(m => m.Id, m => m.Libelle);
        var eleves = _eleves.ToDictionary(e => e.Id);
        _encaissements = JournalEncaissements.Construire(_recus, _paiements.ToList(), modes, id =>
        {
            if (!eleves.TryGetValue(id, out var e)) return ("Élève supprimé", "—");
            var inscription = _inscriptions.FirstOrDefault(i => i.EleveId == id);
            var classe = inscription is not null ? _classesParId.GetValueOrDefault(inscription.ClasseId)?.Nom : null;
            return ($"{e.Prenom} {e.Nom}", classe ?? "—");
        });

        var modeChoisi = ModeEncaissements;
        ModesEncaissements.Clear();
        ModesEncaissements.Add(TousLesModes);
        foreach (var m in _encaissements.Select(l => l.Mode).Where(m => m != "—").Distinct().OrderBy(m => m, StringComparer.CurrentCultureIgnoreCase))
            ModesEncaissements.Add(m);
        ModeEncaissements = ModesEncaissements.Contains(modeChoisi) ? modeChoisi : TousLesModes;

        var moisChoisi = MoisEncaissementsChoisi;
        MoisEncaissements.Clear();
        for (var m = new DateTime(_debutAnnee.Year, _debutAnnee.Month, 1); m <= _finAnnee; m = m.AddMonths(1))
            MoisEncaissements.Add(LibelleMois(m));
        if (!_moisEncaissementsInitialises || moisChoisi is null || !MoisEncaissements.Contains(moisChoisi))
            moisChoisi = MoisEncaissements.Contains(LibelleMois(DateTime.Today)) ? LibelleMois(DateTime.Today) : MoisEncaissements.FirstOrDefault();
        _moisEncaissementsInitialises = true;
        MoisEncaissementsChoisi = moisChoisi;
        RafraichirEncaissements();
    }

    private static string LibelleMois(DateTime mois)
    {
        var texte = mois.ToString("MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"));
        return char.ToUpper(texte[0], System.Globalization.CultureInfo.GetCultureInfo("fr-FR")) + texte[1..];
    }

    private void RafraichirEncaissementsDepuisPage1()
    {
        PageEncaissements = 1;
        RafraichirEncaissements();
    }

    private void RafraichirEncaissements()
    {
        try
        {
            GroupesEncaissements.Clear();
            var periode = (PeriodeEncaissements)Math.Clamp(PeriodeEncaissementsIndex, 0, (int)PeriodeEncaissements.Dates);
            if (periode == PeriodeEncaissements.Dates
                && JournalEncaissements.VerifierDates(DebutEncaissements, FinEncaissements, _debutAnnee, _finAnnee) is { } erreur)
            {
                MessageEncaissements = erreur;
                TexteTotalEncaissements = string.Empty;
                AucunEncaissement = false;
                NombrePagesEncaissements = 1;
                return;
            }

            var mois = MoisEncaissements.IndexOf(MoisEncaissementsChoisi ?? "") is var i and >= 0
                ? new DateTime(_debutAnnee.Year, _debutAnnee.Month, 1).AddMonths(i)
                : DateTime.Today;
            var (debut, fin) = JournalEncaissements.Bornes(periode, DateTime.Today, mois, _debutAnnee, _finAnnee, DebutEncaissements, FinEncaissements);
            var lignes = JournalEncaissements.Filtrer(_encaissements, debut, fin,
                ModeEncaissements == TousLesModes ? null : ModeEncaissements, RechercheEncaissements).ToList();

            var valides = lignes.Count(l => !l.Annule);
            TexteTotalEncaissements = $"Total des lignes affichées : {JournalEncaissements.Fcfa(JournalEncaissements.Total(lignes))} · {valides} reçu{(valides > 1 ? "s" : "")}";
            NombrePagesEncaissements = Math.Max(1, (int)Math.Ceiling(lignes.Count / (double)LignesParPageEncaissements));
            if (PageEncaissements > NombrePagesEncaissements) PageEncaissements = NombrePagesEncaissements;

            var triees = EncaissementsRecentsEnHaut ? lignes.OrderByDescending(l => l.Date) : lignes.OrderBy(l => l.Date);
            var page = triees.Skip((PageEncaissements - 1) * LignesParPageEncaissements).Take(LignesParPageEncaissements);
            foreach (var groupe in JournalEncaissements.Grouper(page, DateTime.Today, EncaissementsRecentsEnHaut))
                GroupesEncaissements.Add(groupe);
            AucunEncaissement = lignes.Count == 0;
            MessageEncaissements = null;
        }
        catch (Exception)
        {
            GroupesEncaissements.Clear();
            AucunEncaissement = false;
            MessageEncaissements = "Impossible d'afficher les encaissements. Réessayez ou relancez GénieSchool.";
        }
    }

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
        if (await ServiceModal.Instance.OuvrirAsync(vm) == true)
        {
            ServiceNotifications.Instance.Succes($"Le salaire de {ligne.Nom} a été enregistré.");
            await RechargerDonneesAsync();
        }
    }

    public ObservableCollection<PaiementLigne> Lignes { get; } = [];
    public ObservableCollection<PaiementLigne> LignesAffichees { get; } = [];

    // ---------- Cartes de stats ----------

    [ObservableProperty]
    public partial string TexteEnRetardEyebrow { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteEnRetardStat { get; set; } = Indisponible;

    [ObservableProperty]
    public partial string TexteEnRetardDelta { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteEncaisseStat { get; set; } = Indisponible;

    [ObservableProperty]
    public partial string TexteEncaisseDelta { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteRecusStat { get; set; } = Indisponible;

    /// <summary>Carte "Dépenses" (2026-10-07, audit dédié) : total des dépenses non annulées,
    /// même échelle (cumul depuis le début, pas "ce mois") que la carte "Encaissé" existante.</summary>
    [ObservableProperty]
    public partial string TexteDepensesStat { get; set; } = Indisponible;

    [ObservableProperty]
    public partial string TexteDepensesDelta { get; set; } = string.Empty;

    /// <summary>Carte "Solde net" (2026-10-07, audit dédié) : Encaissé − Dépenses, la question à
    /// laquelle aucune des 3 cartes d'origine ne répondait directement.</summary>
    [ObservableProperty]
    public partial string TexteSoldeNetStat { get; set; } = Indisponible;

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

    // ---------- Travail 5b : filtre « Type de frais », pastilles des filtres actifs ----------

    public const string TousLesTypes = "Tous les types";

    public ObservableCollection<string> TypesDisponibles { get; } = [TousLesTypes];

    [ObservableProperty]
    public partial string TypeFiltre { get; set; } = TousLesTypes;

    private Guid? TypeFiltreId => TypeFiltre == TousLesTypes ? null : _typesFrais.FirstOrDefault(t => t.Nom == TypeFiltre)?.Id;

    partial void OnTypeFiltreChanged(string value)
    {
        PageActuelle = 1;
        RafraichirLignes();
    }

    // ---------- Travail 17a : élèves aidés (réduction ou exonération), ouvert depuis la ligne « Accordé aux familles » ----------

    public const string AccordReductions = "Avec réduction";
    public const string AccordExonerations = "Exonérés";

    [ObservableProperty]
    public partial string? FiltreAccord { get; set; }

    partial void OnFiltreAccordChanged(string? value)
    {
        PageActuelle = 1;
        AppliquerFiltreEtTri();
    }

    [RelayCommand]
    private void FiltrerAccord(string? accord) =>
        FiltreAccord = accord is AccordReductions or AccordExonerations ? accord : null;

    private HashSet<Guid> ElevesAccord() => _echeanciers
        .Where(e => (_anneeActiveId is null || e.AnneeScolaireId is null || e.AnneeScolaireId == _anneeActiveId)
            && (FiltreAccord == AccordExonerations
                ? e.Etat == GenieSoft.Domain.Enums.EtatEcheancier.Exonere
                : e.Etat == GenieSoft.Domain.Enums.EtatEcheancier.Actif && e.MontantReduction > 0))
        .Select(e => e.EleveId).ToHashSet();

    /// <summary>Une pastille par filtre actif ; la croix appelle <see cref="RetirerFiltreCommand"/> avec <see cref="FiltreActif.Cle"/>.</summary>
    public ObservableCollection<FiltreActif> FiltresActifs { get; } = [];

    public bool AFiltresActifs => FiltresActifs.Count > 0;

    [ObservableProperty]
    public partial string TotauxPour { get; set; } = "Totaux pour : tous les élèves";

    /// <summary>« Aucun paiement pour Cantine en 6e A. » quand les filtres ne retiennent rien.</summary>
    [ObservableProperty]
    public partial string MessageAucunResultat { get; set; } = string.Empty;

    public bool AucunResultatFiltre => EstPret && NombreLignes == 0 && AFiltresActifs;

    public bool EstVideSansFiltre => EstVide && !AFiltresActifs;

    [RelayCommand]
    private void RetirerFiltre(string? cle)
    {
        switch (cle)
        {
            case "type": TypeFiltre = TousLesTypes; break;
            case "classe": ClasseFiltre = ToutesLesClasses; break;
            case "statut": FiltreStatut = FiltreStatutPaiement.Tous; break;
            case "recherche": TermeRecherche = string.Empty; break;
            case "accord": FiltreAccord = null; break;
        }
    }

    [RelayCommand]
    private void EffacerFiltres()
    {
        TermeRecherche = string.Empty;
        FiltreStatut = FiltreStatutPaiement.Tous;
        ClasseFiltre = ToutesLesClasses;
        TypeFiltre = TousLesTypes;
        FiltreAccord = null;
    }

    private void MettreAJourFiltresActifs()
    {
        FiltresActifs.Clear();
        if (TypeFiltre != TousLesTypes) FiltresActifs.Add(new FiltreActif("type", TypeFiltre));
        if (ClasseFiltre != ToutesLesClasses) FiltresActifs.Add(new FiltreActif("classe", ClasseFiltre));
        if (FiltreStatut != FiltreStatutPaiement.Tous)
            FiltresActifs.Add(new FiltreActif("statut", FiltreStatut switch
            {
                FiltreStatutPaiement.AJour => "À jour",
                FiltreStatutPaiement.EnRetard => "En retard",
                _ => "Impayé",
            }));
        if (FiltreAccord is not null) FiltresActifs.Add(new FiltreActif("accord", FiltreAccord));
        if (!string.IsNullOrWhiteSpace(TermeRecherche)) FiltresActifs.Add(new FiltreActif("recherche", $"« {TermeRecherche.Trim()} »"));

        TotauxPour = "Totaux pour : " + (FiltresActifs.Count == 0 ? "tous les élèves" : string.Join(" · ", FiltresActifs.Select(f => f.Libelle)));
        var pour = TypeFiltre != TousLesTypes ? $" pour {TypeFiltre}" : "";
        var en = ClasseFiltre != ToutesLesClasses ? $" en {ClasseFiltre}" : "";
        MessageAucunResultat = $"Aucun paiement{pour}{en}{(pour.Length + en.Length == 0 ? " ne correspond à ces filtres" : "")}.";
        OnPropertyChanged(nameof(AFiltresActifs));
        OnPropertyChanged(nameof(AucunResultatFiltre));
        OnPropertyChanged(nameof(EstVideSansFiltre));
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
        if (_ongletAuRetour is { } onglet) { OngletActif = onglet; _ongletAuRetour = null; }
        PeutPayerSalaire = VoitSalaires && GardeDroits.Autorise(CodesPermission.DepenseCreer);

        _classesParId = [];
        _ = ChargerDonneesInitialesAsync();
    }

    private Dictionary<Guid, ClasseApiDto> _classesParId;

    /// <summary>Défaut H1 (audit §165, Travail 6b) : tant que rien n'est lu, et après une panne, les tuiles disent « — », jamais « 0 FCFA »
    /// (qui ferait croire qu'un élève ne doit rien et pousserait à refacturer).</summary>
    public const string Indisponible = "—";

    public const string MessageMontantsIndisponibles = "Montants indisponibles pour le moment. Réessayez dans un instant.";

    /// <summary>Travail 7b : le bandeau « À encaisser cette année ». Null (affiché « — ») tant que rien n'est lu ou si la lecture échoue :
    /// jamais un faux 0 FCFA.</summary>
    [ObservableProperty]
    public partial BilanAnnee? Bilan { get; set; }

    [ObservableProperty]
    public partial string TexteBilanAnnee { get; set; } = "À encaisser cette année";

    private string _titreBilanAnnee = "À encaisser cette année";

    /// <summary>Travail 9a : vrai quand le bandeau montre la sélection filtrée et non toute l'année.</summary>
    [ObservableProperty]
    public partial bool BilanEstFiltre { get; set; }

    /// <summary>« 12 % du total de l'année (4 500 000 FCFA) ».</summary>
    [ObservableProperty]
    public partial string TextePartAnnee { get; set; } = string.Empty;

    internal static string PartDe(decimal partie, decimal total) => total <= 0
        ? "Aucun montant dû cette année"
        : $"{Math.Floor(partie / total * 100m).ToString(CultureInfo.InvariantCulture)} % du total de l'année ({total.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ")} FCFA)";

    partial void OnErreurChargementChanged(string? value)
    {
        if (value is null) return;
        Bilan = null;
        TexteEnRetardStat = TexteEncaisseStat = TexteRecusStat = TexteDepensesStat = TexteSoldeNetStat = Indisponible;
        TexteEnRetardDelta = TexteEncaisseDelta = TexteDepensesDelta = TexteSoldeNetDelta = string.Empty;
        TexteEncaisseDelta = MessageMontantsIndisponibles;
    }

    [RelayCommand]
    private Task ReessayerAsync() => ChargerDonneesInitialesAsync();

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
            var tachePaiements = VoitEncaissements ? _servicePaiements.ObtenirPaiementsAsync(ct) : Task.FromResult<IReadOnlyList<PaiementApiDto>>([]);
            var tacheCategoriesDepense = _serviceCategoriesDepense.ObtenirCategoriesDepenseAsync(ct);
            var tacheDepenses = _serviceDepenses.ObtenirDepensesAsync(ct);
            await Task.WhenAll(
                tacheEleves, tacheClasses, tacheInscriptions, tacheTypesFrais, tachePeriodesFrais,
                tacheModesPaiement, tacheEcheanciers, tacheRecus, tachePaiements, tacheCategoriesDepense, tacheDepenses);

            _eleves = tacheEleves.Result;
            _classesParId = tacheClasses.Result.ToDictionary(c => c.Id);
            _inscriptions = tacheInscriptions.Result;
            _typesFrais = tacheTypesFrais.Result;
            var typeChoisi = TypeFiltre;
            TypesDisponibles.Clear();
            TypesDisponibles.Add(TousLesTypes);
            foreach (var nom in _typesFrais.Select(t => t.Nom).Distinct().OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase))
                TypesDisponibles.Add(nom);
            TypeFiltre = TypesDisponibles.Contains(typeChoisi) ? typeChoisi : TousLesTypes;
            _periodesFrais = tachePeriodesFrais.Result;
            _modesPaiement = tacheModesPaiement.Result;
            _echeanciers = tacheEcheanciers.Result;
            _recus = tacheRecus.Result;
            _paiements = tachePaiements.Result;
            _categoriesDepense = tacheCategoriesDepense.Result;
            _depenses = tacheDepenses.Result;
            await ChargerAnneeActiveAsync(ct);

            RafraichirLignes();
            RafraichirLignesDepenses();
            RecalculerStats();
            ConstruireEncaissements();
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
            var (totalDu, totalPaye, solde) = SituationPaiement.Totaux(groupe.Select(e => (e.NetDu, e.MontantPaye)));
            var echeanceProchaine = groupe.Where(e => e.Solde > 0 && e.Echeance.HasValue).OrderBy(e => e.Echeance).FirstOrDefault()?.Echeance;

            var inscription = _inscriptions.FirstOrDefault(i => i.EleveId == groupe.Key);
            var classe = inscription is not null ? _classesParId.GetValueOrDefault(inscription.ClasseId) : null;

            var dernierRecu = _recus
                .Where(r => r.EleveId == groupe.Key && !r.Annule)
                .OrderByDescending(r => r.DateEmission)
                .FirstOrDefault();

            lignes.Add(new PaiementLigne(
                eleve.Id, $"{eleve.Prenom} {eleve.Nom}", CalculerInitiales(eleve.Prenom, eleve.Nom), eleve.MatriculeAffiche,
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

        if (FiltreAccord is not null)
        {
            var aides = ElevesAccord();
            requete = requete.Where(l => aides.Contains(l.EleveId));
        }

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
        _lignesFiltrees = liste;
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
        MettreAJourFiltresActifs();
        RecalculerStats();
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

    private void RecalculerStats()
    {
        // Toute l'année active, quels que soient les filtres et la case « années précédentes » ; élèves supprimés exclus, comme la liste.
        var elevesConnus = _eleves.Select(e => e.Id).ToHashSet();
        var annee = _echeanciers.Where(e => elevesConnus.Contains(e.EleveId)
            && (_anneeActiveId is null || e.AnneeScolaireId is null || e.AnneeScolaireId == _anneeActiveId)).ToList();
        var bilanAnnee = BilanAnnee.Calculer(annee, DateTime.Today);
        // Travail 9a : avec des filtres, le bandeau suit exactement les lignes visibles (élèves retenus × type de frais choisi).
        BilanEstFiltre = AFiltresActifs && _lignesFiltrees is not null;
        if (BilanEstFiltre)
        {
            var eleves = _lignesFiltrees!.Select(l => l.EleveId).ToHashSet();
            Bilan = BilanAnnee.Calculer(annee.Where(e => eleves.Contains(e.EleveId) && (TypeFiltreId is not { } t || e.TypeFraisId == t)), DateTime.Today);
            TextePartAnnee = PartDe(Bilan.Global, bilanAnnee.Global);
        }
        else
        {
            Bilan = bilanAnnee;
            TextePartAnnee = string.Empty;
        }
        TexteBilanAnnee = BilanEstFiltre ? "Sélection filtrée — à encaisser" : _titreBilanAnnee;

        var lignesStats = _lignesFiltrees ?? _lignesCompletes;
        var enRetardOuImpaye = lignesStats.Where(l => l.Statut != StatutPaiementCalcule.AJour).ToList();
        TexteEnRetardEyebrow = $"{enRetardOuImpaye.Count} élève(s) en retard";
        TexteEnRetardStat = enRetardOuImpaye.Count switch { 0 => "0 élève", 1 => "1 élève", _ => $"{enRetardOuImpaye.Count} élèves" };
        TexteEnRetardDelta = $"{FormaterFcfa(enRetardOuImpaye.Sum(l => l.Solde))} FCFA en attente";

        var totalDu = lignesStats.Sum(l => l.TotalDu);
        var totalPaye = lignesStats.Sum(l => l.TotalPaye);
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
        var active = annees.FirstOrDefault(a => a.Id == AnneeActive.Selectionnee?.Id) // Travail 12b : l'année choisie dans la barre latérale
                     ?? annees.FirstOrDefault(a => a.DateDebut.Date <= aujourdHui && aujourdHui <= a.DateFin.Date)
                     ?? annees.OrderByDescending(a => a.DateDebut).FirstOrDefault();
        _anneeActiveId = active?.Id;
        if (active is not null)
        {
            _debutAnnee = active.DateDebut.Date;
            _finAnnee = active.DateFin.Date;
            TexteAnneesPrecedentes = $"Inclure les années avant {active.Libelle}";
            _titreBilanAnnee = TexteBilanAnnee = $"À encaisser cette année ({active.Libelle})";
        }
    }

    private async Task RechargerDonneesAsync()
    {
        var ct = CancellationToken.None;
        _echeanciers = await _serviceEcheanciers.ObtenirEcheanciersAsync(ct);
        _recus = await _serviceRecus.ObtenirRecusAsync(ct);
        if (VoitEncaissements) _paiements = await _servicePaiements.ObtenirPaiementsAsync(ct);
        _depenses = await _serviceDepenses.ObtenirDepensesAsync(ct);
        RafraichirLignes();
        RafraichirLignesDepenses();
        RecalculerStats();
        ConstruireEncaissements();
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
        if (enregistre == true)
        {
            ServiceNotifications.Instance.Succes(vm.MessageSucces ?? "Le paiement a été enregistré.");
            await RechargerDonneesAsync();
        }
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
        if (enregistre == true)
        {
            ServiceNotifications.Instance.Succes("La dépense a été enregistrée.");
            await RechargerDonneesAsync();
        }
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
        if (annulee == true)
        {
            ServiceNotifications.Instance.Succes($"La dépense « {ligne.Fournisseur} » a été annulée.");
            await RechargerDonneesAsync();
        }
    }

    /// <summary>"Assigner des frais" du menu d'une ligne : élève déjà connu,
    /// préselectionné dans la modale.</summary>
    [RelayCommand]
    private async Task AssignerFraisPourLigneAsync(PaiementLigne ligne) =>
        await OuvrirModaleAssignerFraisAsync(_eleves.FirstOrDefault(e => e.Id == ligne.EleveId));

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

    /// <summary>Finances, Travail 3c : « Assigner des frais » est remplacé par l'ajout d'un frais facultatif, par le moteur de la facturation
    /// automatique (les obligatoires s'appliquent seuls). Sans élève : une classe ou toute l'école.</summary>
    private async Task OuvrirModaleAssignerFraisAsync(EleveApiDto? eleveInitial)
    {
        var vm = new AjouterFraisFacultatifViewModel(new ServiceFraisFacultatifsLocal(),
            eleveInitial is null ? null : [eleveInitial.Id], eleveInitial is null ? null : $"{eleveInitial.Prenom} {eleveInitial.Nom}");
        await vm.ChargerAsync();
        if (await ServiceModal.Instance.OuvrirAsync(vm) == true)
        {
            ServiceNotifications.Instance.Succes(vm.Resultat ?? "Le frais a été ajouté.");
            await RechargerDonneesAsync();
        }
    }

    // ====================================================================================================
    // Finances 5c : la situation d'un élève dans un volet, sans quitter la liste. Même service et même mise en forme que sa fiche :
    // les totaux ne peuvent pas différer.
    // ====================================================================================================

    public GenieSoft.Client.Services.IServiceFicheEleve ServiceFiche { get; set; } = new GenieSoft.Client.Services.ServiceFicheEleveLocal();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PanneauOuvert))]
    public partial GenieSoft.Client.ViewModels.Eleves.FinancesAffichage? Panneau { get; set; }

    [ObservableProperty]
    public partial string? PanneauNom { get; set; }

    [ObservableProperty]
    public partial string? PanneauErreur { get; set; }

    public bool PanneauOuvert => Panneau is not null || PanneauErreur is not null;

    [RelayCommand]
    private async Task VoirSituationAsync(PaiementLigne ligne)
    {
        PanneauNom = ligne.Nom;
        PanneauErreur = null;
        try
        {
            var brutes = await ServiceFiche.ObtenirFinancesAsync(ligne.EleveId, CancellationToken.None);
            Panneau = GenieSoft.Client.ViewModels.Eleves.PresentationFicheEleve.Finances(brutes, DateTime.Today);
        }
        catch (Exception)
        {
            Panneau = null;
            PanneauErreur = "La situation de cet élève n'a pas pu être lue sur ce poste.";
            OnPropertyChanged(nameof(PanneauOuvert));
        }
    }

    [RelayCommand]
    private void FermerPanneau()
    {
        Panneau = null;
        PanneauErreur = null;
        OnPropertyChanged(nameof(PanneauOuvert));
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
