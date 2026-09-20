using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Finances;

/// <summary>
/// Alimente FinancesView : le tableau des soldes par élève (reconstruit dans
/// ce lot pour fonctionner réellement, voir la spec
/// 2026-09-20-lot-3d-finances-design.md) et le formulaire "Enregistrer un
/// paiement" (deux points d'entrée : bouton d'en-tête avec sélection
/// d'élève, action de menu par ligne avec élève déjà déterminé).
/// </summary>
public partial class FinancesViewModel : ViewModelBase
{
    private readonly ISyntheseFinanciereRepository _serviceSyntheses;
    private readonly IEleveRepository _serviceEleves;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IClasseRepository _serviceClasses;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IEcheancierRepository _serviceEcheanciers;
    private readonly IModePaiementRepository _serviceModesPaiement;
    private readonly IPaiementRepository _servicePaiements;

    private IReadOnlyList<EleveApiDto> _eleves = [];
    private IReadOnlyList<InscriptionApiDto> _inscriptions = [];
    private IReadOnlyList<ClasseApiDto> _classes = [];
    private IReadOnlyList<AnneeScolaireApiDto> _anneesScolaires = [];
    private IReadOnlyList<EcheancierApiDto> _echeanciers = [];
    private Guid? _eleveCiblePourFormulaire;

    // ---------- Chargement initial ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool AErreur => ErreurChargement is not null;

    // ---------- Tableau principal ----------

    public ObservableCollection<PaiementLigne> Lignes { get; } = [];

    /// <summary>Champ de recherche de la barre d'outils : lié pour que la saisie fonctionne, mais ne filtre aucune ligne (aucun filtrage réel demandé dans ce lot, même limite assumée que sur d'autres écrans liste).</summary>
    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool FiltreStatutVisible { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    public bool BarreSelectionVisible => NombreSelectionnes > 0;

    public string TexteSelection => $"{NombreSelectionnes} élève(s) sélectionné(s)";

    public bool ToutSelectionne
    {
        get => Lignes.Count > 0 && Lignes.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in Lignes) ligne.EstSelectionne = value;
        }
    }

    // ---------- En-tête : eyebrow + StatCard 1/2 (dérivés de Lignes) ----------
    // Card 3 ("Reçus émis") retirée : aucune façade Recu publique dans ce
    // lot (voir FinancesView.axaml). Voir la revue finale du lot 3d — ces
    // valeurs étaient jusqu'ici 100% figées dans le XAML.

    private static readonly System.Globalization.CultureInfo CultureFcfa = System.Globalization.CultureInfo.GetCultureInfo("fr-FR");

    private static string FormaterFcfa(decimal montant) => $"{montant.ToString("N0", CultureFcfa)} FCFA";

    public string EyebrowLibelle
    {
        get
        {
            var nombre = Lignes.Count(l => l.SoldeRestant > 0m);
            return nombre switch
            {
                0 => "Aucun solde restant",
                1 => "1 élève avec un solde restant",
                _ => $"{nombre} élèves avec un solde restant",
            };
        }
    }

    public string NombreElevesEnSoldeLibelle
    {
        get
        {
            var nombre = Lignes.Count(l => l.SoldeRestant > 0m);
            return nombre == 1 ? "1 élève" : $"{nombre} élèves";
        }
    }

    public string SoldeEnAttenteLibelle => $"{FormaterFcfa(Lignes.Sum(l => l.SoldeRestant))} en attente";

    public string MontantEncaisseLibelle => FormaterFcfa(Lignes.Sum(l => l.TotalPaye));

    public string TauxEncaissementLibelle
    {
        get
        {
            var totalDu = Lignes.Sum(l => l.TotalDu);
            if (totalDu <= 0m) return "Aucun montant dû";
            var totalPaye = Lignes.Sum(l => l.TotalPaye);
            var pourcentage = Math.Round(totalPaye / totalDu * 100m, 0);
            return $"{pourcentage:0} % sur {FormaterFcfa(totalDu)} attendus";
        }
    }

    // ---------- Formulaire "Enregistrer un paiement" ----------

    [ObservableProperty]
    public partial bool EstFormulaireOuvert { get; set; }

    /// <summary>true si ouvert via le bouton d'en-tête (le champ Élève est visible et à remplir) ; false si ouvert depuis l'action de menu d'une ligne (l'élève est déjà déterminé).</summary>
    [ObservableProperty]
    public partial bool AffichageChampEleve { get; set; }

    public ObservableCollection<EleveApiDto> ElevesDisponibles { get; } = [];

    [ObservableProperty]
    public partial EleveApiDto? EleveSelectionne { get; set; }

    [ObservableProperty]
    public partial string? EleveErreur { get; set; }

    public ObservableCollection<EcheancierApiDto> EcheanciersDisponibles { get; } = [];

    [ObservableProperty]
    public partial EcheancierApiDto? EcheancierSelectionne { get; set; }

    [ObservableProperty]
    public partial string? EcheancierErreur { get; set; }

    public ObservableCollection<ModePaiementApiDto> ModesPaiementDisponibles { get; } = [];

    [ObservableProperty]
    public partial ModePaiementApiDto? ModePaiementSelectionne { get; set; }

    [ObservableProperty]
    public partial string? ModePaiementErreur { get; set; }

    [ObservableProperty]
    public partial decimal? NouveauMontant { get; set; }

    [ObservableProperty]
    public partial string? MontantErreur { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? NouvelleDatePaiement { get; set; } = DateTimeOffset.Now.Date;

    [ObservableProperty]
    public partial string? DateErreur { get; set; }

    [ObservableProperty]
    public partial string NouvelleReferenceTransaction { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool EstEnregistrementEnCours { get; set; }

    [ObservableProperty]
    public partial string StatutFormulaire { get; set; } = string.Empty;

    partial void OnEleveSelectionneChanged(EleveApiDto? value) => RafraichirEcheanciersDisponibles(value?.Id);

    public FinancesViewModel()
        : this(
            new ServiceSynthesesFinancieresLocal(), new ServiceElevesLocal(), new ServiceInscriptionsLocal(),
            new ServiceClassesLocal(), new ServiceAnneesScolairesLocal(), new ServiceEcheanciersLocal(),
            new ServiceModesPaiementLocal(), new ServicePaiementsLocal())
    {
    }

    public FinancesViewModel(
        ISyntheseFinanciereRepository serviceSyntheses, IEleveRepository serviceEleves, IInscriptionRepository serviceInscriptions,
        IClasseRepository serviceClasses, IAnneeScolaireRepository serviceAnneesScolaires, IEcheancierRepository serviceEcheanciers,
        IModePaiementRepository serviceModesPaiement, IPaiementRepository servicePaiements)
    {
        _serviceSyntheses = serviceSyntheses;
        _serviceEleves = serviceEleves;
        _serviceInscriptions = serviceInscriptions;
        _serviceClasses = serviceClasses;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _serviceEcheanciers = serviceEcheanciers;
        _serviceModesPaiement = serviceModesPaiement;
        _servicePaiements = servicePaiements;
        _ = ChargerDonneesInitialesAsync();
    }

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

        try
        {
            var syntheses = await _serviceSyntheses.ObtenirSynthesesFinancieresAsync(CancellationToken.None);
            _eleves = await _serviceEleves.ObtenirElevesAsync(CancellationToken.None);
            _inscriptions = await _serviceInscriptions.ObtenirInscriptionsAsync(CancellationToken.None);
            _classes = await _serviceClasses.ObtenirClassesAsync(CancellationToken.None);
            _anneesScolaires = await _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(CancellationToken.None);
            _echeanciers = await _serviceEcheanciers.ObtenirEcheanciersAsync(CancellationToken.None);
            var modesPaiement = await _serviceModesPaiement.ObtenirModesPaiementAsync(CancellationToken.None);

            ModesPaiementDisponibles.Clear();
            foreach (var mode in modesPaiement) ModesPaiementDisponibles.Add(mode);

            ElevesDisponibles.Clear();
            foreach (var eleve in _eleves.Where(e => e.Actif)) ElevesDisponibles.Add(eleve);

            ReconstruireLignes(syntheses);

            EstChargement = false;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
            EstChargement = false;
        }
        catch (DomainException ex)
        {
            ErreurChargement = ex.Message;
            EstChargement = false;
        }
    }

    private void ReconstruireLignes(IReadOnlyList<SyntheseFinanciereApiDto> syntheses)
    {
        foreach (var ancienneLigne in Lignes) ancienneLigne.PropertyChanged -= SurChangementLigne;
        Lignes.Clear();

        foreach (var synthese in syntheses)
        {
            var eleve = _eleves.FirstOrDefault(e => e.Id == synthese.EleveId);
            if (eleve is null) continue;

            var classe = ResoudreClasseCourante(eleve.Id);
            var echeanceProche = _echeanciers
                .Where(e => e.EleveId == eleve.Id && e.Statut != StatutEcheancierApi.Solde && e.Echeance.HasValue)
                .OrderBy(e => e.Echeance)
                .Select(e => e.Echeance)
                .FirstOrDefault();

            var ligne = new PaiementLigne(
                eleve.Id, $"{eleve.Prenom} {eleve.Nom}", CalculerInitiales(eleve.Prenom, eleve.Nom), eleve.NumeroMatricule,
                classe?.Nom ?? "—", synthese.TotalPaye, synthese.TotalDu, synthese.SoldeRestant, echeanceProche, synthese.StatutPaiement);
            ligne.PropertyChanged += SurChangementLigne;
            Lignes.Add(ligne);
        }

        RecalculerSelection();
        RecalculerAgregats();
    }

    private void SurChangementLigne(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PaiementLigne.EstSelectionne)) RecalculerSelection();
    }

    /// <summary>Prend l'inscription dont l'année scolaire a la date de début
    /// la plus récente parmi toutes les inscriptions de l'élève — aucun
    /// signal "année en cours" n'existe sur AnneeScolaireApiDto/
    /// InscriptionApiDto (décision 1 du brief de cette tâche).</summary>
    private ClasseApiDto? ResoudreClasseCourante(Guid eleveId)
    {
        var inscriptionRecente = _inscriptions
            .Where(i => i.EleveId == eleveId)
            .Select(i => (Inscription: i, Annee: _anneesScolaires.FirstOrDefault(a => a.Id == i.AnneeScolaireId)))
            .Where(x => x.Annee is not null)
            .OrderByDescending(x => x.Annee!.DateDebut)
            .Select(x => x.Inscription)
            .FirstOrDefault();

        return inscriptionRecente is null ? null : _classes.FirstOrDefault(c => c.Id == inscriptionRecente.ClasseId);
    }

    private void RecalculerSelection()
    {
        NombreSelectionnes = Lignes.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    /// <summary>Recalcule l'eyebrow et les StatCard 1/2 de l'en-tête après
    /// toute reconstruction de Lignes (chargement initial ou paiement
    /// enregistré) — même idiome que RecalculerSelection/ToutSelectionne :
    /// ces libellés dérivent du CONTENU de Lignes, pas d'une seule propriété
    /// observable, donc notifiés manuellement plutôt que via
    /// [NotifyPropertyChangedFor].</summary>
    private void RecalculerAgregats()
    {
        OnPropertyChanged(nameof(EyebrowLibelle));
        OnPropertyChanged(nameof(NombreElevesEnSoldeLibelle));
        OnPropertyChanged(nameof(SoldeEnAttenteLibelle));
        OnPropertyChanged(nameof(MontantEncaisseLibelle));
        OnPropertyChanged(nameof(TauxEncaissementLibelle));
    }

    [RelayCommand]
    private void RetirerFiltreStatut() => FiltreStatutVisible = false;

    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var ligne in Lignes) ligne.EstSelectionne = false;
    }

    [RelayCommand]
    private void OuvrirFormulaireGlobal()
    {
        ReinitialiserChampsFormulaire();
        AffichageChampEleve = true;
        _eleveCiblePourFormulaire = null;
        EstFormulaireOuvert = true;
    }

    [RelayCommand]
    private void OuvrirFormulairePourEleve(PaiementLigne ligne)
    {
        ReinitialiserChampsFormulaire();
        AffichageChampEleve = false;
        _eleveCiblePourFormulaire = ligne.EleveId;
        RafraichirEcheanciersDisponibles(ligne.EleveId);
        EstFormulaireOuvert = true;
    }

    private void RafraichirEcheanciersDisponibles(Guid? eleveId)
    {
        EcheancierSelectionne = null;
        EcheanciersDisponibles.Clear();
        if (eleveId is null) return;

        var echeanciers = _echeanciers
            .Where(e => e.EleveId == eleveId && e.Statut != StatutEcheancierApi.Solde)
            .OrderBy(e => e.Echeance);
        foreach (var echeancier in echeanciers) EcheanciersDisponibles.Add(echeancier);
    }

    [RelayCommand]
    private void FermerFormulaire()
    {
        EstFormulaireOuvert = false;
        ReinitialiserChampsFormulaire();
        _eleveCiblePourFormulaire = null;
    }

    /// <summary>Remet à zéro tous les champs du formulaire "Enregistrer un
    /// paiement" — appelée à CHAQUE ouverture (pas seulement à la fermeture)
    /// pour empêcher qu'une session de formulaire précédente (élève et/ou
    /// échéancier d'une autre ligne) ne survive à la réouverture par l'autre
    /// point d'entrée. Voir le rapport de la revue finale du lot 3d (défaut
    /// critique de machine à états).</summary>
    private void ReinitialiserChampsFormulaire()
    {
        EleveSelectionne = null;
        EcheancierSelectionne = null;
        EcheanciersDisponibles.Clear();
        ModePaiementSelectionne = null;
        NouveauMontant = null;
        NouvelleDatePaiement = DateTimeOffset.Now.Date;
        NouvelleReferenceTransaction = string.Empty;
        EleveErreur = null;
        EcheancierErreur = null;
        ModePaiementErreur = null;
        MontantErreur = null;
        DateErreur = null;
        StatutFormulaire = string.Empty;
    }

    [RelayCommand]
    private async Task EnregistrerPaiement()
    {
        EleveErreur = AffichageChampEleve && EleveSelectionne is null ? "L'élève est obligatoire." : null;
        EcheancierErreur = EcheancierSelectionne is null ? "L'échéancier est obligatoire." : null;
        ModePaiementErreur = ModePaiementSelectionne is null ? "Le mode de paiement est obligatoire." : null;
        MontantErreur = NouveauMontant is null || NouveauMontant <= 0
            ? "Le montant doit être strictement positif."
            : EcheancierSelectionne is not null && NouveauMontant > EcheancierSelectionne.Solde
                ? $"Le montant dépasse le solde restant ({EcheancierSelectionne.Solde:N0} FCFA)."
                : null;
        DateErreur = NouvelleDatePaiement is null ? "La date est obligatoire." : null;

        if (EleveErreur is not null || EcheancierErreur is not null || ModePaiementErreur is not null || MontantErreur is not null || DateErreur is not null)
        {
            StatutFormulaire = "Corrigez les champs en rouge avant d’enregistrer";
            return;
        }

        var eleveId = AffichageChampEleve ? EleveSelectionne!.Id : _eleveCiblePourFormulaire!.Value;

        EstEnregistrementEnCours = true;
        StatutFormulaire = "Enregistrement…";
        try
        {
            var requete = new CreerPaiementApiRequest(
                eleveId, EcheancierSelectionne!.Id, NouveauMontant!.Value, NouvelleDatePaiement!.Value.Date,
                ModePaiementSelectionne!.Id,
                string.IsNullOrWhiteSpace(NouvelleReferenceTransaction) ? null : NouvelleReferenceTransaction,
                MotifRecu: null);
            await _servicePaiements.CreerPaiementAsync(requete, CancellationToken.None);

            var syntheses = await _serviceSyntheses.ObtenirSynthesesFinancieresAsync(CancellationToken.None);
            _echeanciers = await _serviceEcheanciers.ObtenirEcheanciersAsync(CancellationToken.None);
            ReconstruireLignes(syntheses);
            FermerFormulaire();
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = ex.Message;
        }
        catch (DomainException ex)
        {
            StatutFormulaire = ex.Message;
        }
        finally
        {
            EstEnregistrementEnCours = false;
        }
    }

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }
}
