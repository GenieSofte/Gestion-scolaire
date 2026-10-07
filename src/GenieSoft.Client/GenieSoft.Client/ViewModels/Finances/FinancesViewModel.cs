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
/// </summary>
public partial class FinancesViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IEleveRepository _serviceEleves;
    private readonly IClasseRepository _serviceClasses;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly ITypeFraisRepository _serviceTypesFrais;
    private readonly IPeriodeFraisRepository _servicePeriodesFrais;
    private readonly IModePaiementRepository _serviceModesPaiement;
    private readonly IEcheancierRepository _serviceEcheanciers;
    private readonly IPaiementRepository _servicePaiements;
    private readonly IRecuRepository _serviceRecus;

    private IReadOnlyList<EleveApiDto> _eleves = [];
    private IReadOnlyList<InscriptionApiDto> _inscriptions = [];
    private IReadOnlyList<TypeFraisApiDto> _typesFrais = [];
    private IReadOnlyList<PeriodeFraisApiDto> _periodesFrais = [];
    private IReadOnlyList<ModePaiementApiDto> _modesPaiement = [];
    private IReadOnlyList<EcheancierApiDto> _echeanciers = [];
    private IReadOnlyList<RecuApiDto> _recus = [];
    private List<PaiementLigne> _lignesCompletes = [];

    private string _colonneTri = "nom";
    private bool _triDescendant;

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(EstVide))]
    [NotifyPropertyChangedFor(nameof(TableauVisible))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    [NotifyPropertyChangedFor(nameof(EstVide))]
    [NotifyPropertyChangedFor(nameof(TableauVisible))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool AErreur => ErreurChargement is not null;

    public ObservableCollection<PaiementLigne> Lignes { get; } = [];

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

    // ---------- Tableau ----------

    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    /// <summary>Chip "Statut : En retard" — contrairement à la maquette
    /// d'origine (purement visuelle), filtre réellement le tableau aux
    /// lignes non "À jour" quand il est visible : le statut est désormais
    /// une vraie donnée calculée, autant s'en servir.</summary>
    [ObservableProperty]
    public partial bool FiltreStatutVisible { get; set; } = true;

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
        get => Lignes.Count > 0 && Lignes.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in Lignes) ligne.EstSelectionne = value;
        }
    }

    [ObservableProperty]
    public partial string StatutAction { get; set; } = string.Empty;

    public FinancesViewModel()
        : this(
            ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<ITypeFraisRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IPeriodeFraisRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IModePaiementRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEcheancierRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IPaiementRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IRecuRepository>())
    {
    }

    public FinancesViewModel(
        IEleveRepository serviceEleves, IClasseRepository serviceClasses, IInscriptionRepository serviceInscriptions,
        ITypeFraisRepository serviceTypesFrais, IPeriodeFraisRepository servicePeriodesFrais, IModePaiementRepository serviceModesPaiement,
        IEcheancierRepository serviceEcheanciers, IPaiementRepository servicePaiements, IRecuRepository serviceRecus)
    {
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _serviceInscriptions = serviceInscriptions;
        _serviceTypesFrais = serviceTypesFrais;
        _servicePeriodesFrais = servicePeriodesFrais;
        _serviceModesPaiement = serviceModesPaiement;
        _serviceEcheanciers = serviceEcheanciers;
        _servicePaiements = servicePaiements;
        _serviceRecus = serviceRecus;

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
            await Task.WhenAll(
                tacheEleves, tacheClasses, tacheInscriptions, tacheTypesFrais, tachePeriodesFrais,
                tacheModesPaiement, tacheEcheanciers, tacheRecus);

            _eleves = tacheEleves.Result;
            _classesParId = tacheClasses.Result.ToDictionary(c => c.Id);
            _inscriptions = tacheInscriptions.Result;
            _typesFrais = tacheTypesFrais.Result;
            _periodesFrais = tachePeriodesFrais.Result;
            _modesPaiement = tacheModesPaiement.Result;
            _echeanciers = tacheEcheanciers.Result;
            _recus = tacheRecus.Result;

            RafraichirLignes();
            RecalculerStats();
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

        foreach (var groupe in _echeanciers.GroupBy(e => e.EleveId))
        {
            var eleve = _eleves.FirstOrDefault(e => e.Id == groupe.Key);
            if (eleve is null) continue;

            var totalDu = groupe.Sum(e => e.MontantTotal);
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
                classe?.Nom ?? "—", totalDu, totalPaye, solde, echeanceProchaine, dernierRecu?.Id));
        }

        foreach (var ligne in lignes)
        {
            ligne.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(PaiementLigne.EstSelectionne)) RecalculerSelection();
            };
        }

        _lignesCompletes = lignes;
        AppliquerFiltreEtTri();
    }

    private void AppliquerFiltreEtTri()
    {
        IEnumerable<PaiementLigne> requete = _lignesCompletes;

        if (FiltreStatutVisible)
            requete = requete.Where(l => l.Statut != StatutPaiementCalcule.AJour);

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

        Lignes.Clear();
        foreach (var ligne in requete) Lignes.Add(ligne);

        NombreLignes = Lignes.Count;
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    partial void OnTermeRechercheChanged(string value) => AppliquerFiltreEtTri();
    partial void OnFiltreStatutVisibleChanged(bool value) => AppliquerFiltreEtTri();

    [RelayCommand]
    private void RetirerFiltreStatut() => FiltreStatutVisible = false;

    [RelayCommand]
    private void TrierPar(string colonne)
    {
        if (_colonneTri == colonne) _triDescendant = !_triDescendant;
        else { _colonneTri = colonne; _triDescendant = colonne is "solde"; }
        AppliquerFiltreEtTri();
    }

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
    }

    private void RecalculerSelection()
    {
        NombreSelectionnes = Lignes.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var ligne in Lignes) ligne.EstSelectionne = false;
    }

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }

    private static string FormaterFcfa(decimal montant) => montant.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");

    private async Task RechargerDonneesAsync()
    {
        var ct = CancellationToken.None;
        _echeanciers = await _serviceEcheanciers.ObtenirEcheanciersAsync(ct);
        _recus = await _serviceRecus.ObtenirRecusAsync(ct);
        RafraichirLignes();
        RecalculerStats();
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
            _serviceModesPaiement, _servicePaiements);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        // Recharge depuis le dépôt plutôt que de reprendre vm.ModesDisponibles (2026-10-07, audit
        // dédié) : cette collection n'expose plus que les modes NON archivés (picker de la
        // modale), alors que _modesPaiement doit rester complet — même correctif que celui déjà
        // appliqué à _typesFrais/_periodesFrais le 2026-10-06.
        _modesPaiement = await _serviceModesPaiement.ObtenirModesPaiementAsync(CancellationToken.None);
        if (enregistre == true) await RechargerDonneesAsync();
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

    /// <summary>Recharge _typesFrais/_periodesFrais depuis le dépôt plutôt que de reprendre
    /// TypesDisponibles/PeriodesDisponibles du ViewModel (2026-10-06, audit dédié) : ces deux
    /// collections n'exposent plus que les types/périodes NON archivés (voir
    /// AssignerFraisViewModel), alors que _typesFrais/_periodesFrais doivent rester complets — ils
    /// servent aussi à résoudre le nom affiché des échéanciers existants (ligne ~381), y compris
    /// ceux créés avec un type/une période depuis archivé.</summary>
    private async Task OuvrirModaleAssignerFraisAsync(EleveApiDto? eleveInitial)
    {
        var vm = new AssignerFraisViewModel(
            eleveInitial, _eleves, _inscriptions, _typesFrais, _periodesFrais, _serviceTypesFrais, _servicePeriodesFrais, _serviceEcheanciers);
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
        ContexteRecu.Prochain = recuId;
        NavigationDemandee?.Invoke(this, "recu");
    }

    /// <summary>Barre de sélection groupée, "Exporter" : construit un vrai
    /// CSV des lignes cochées — le code-behind se charge du sélecteur de
    /// fichiers du système (Avalonia.Platform.Storage), qui n'a rien à
    /// faire ici (même séparation que EnseignantsFicheViewModel/
    /// TelechargerDocumentAsync).</summary>
    public (string NomFichier, byte[] Contenu) ConstruireExportCsv()
    {
        var selection = Lignes.Where(l => l.EstSelectionne).ToList();
        var builder = new StringBuilder();
        builder.AppendLine("Nom;Matricule;Classe;Paye;Du;Solde;Statut");
        foreach (var ligne in selection)
        {
            builder.AppendLine($"{ligne.Nom};{ligne.Matricule};{ligne.Classe};{ligne.TotalPaye};{ligne.TotalDu};{ligne.Solde};{ligne.StatutLibelle}");
        }

        var nomFichier = $"finances-{DateTime.Today:yyyy-MM-dd}.csv";
        return (nomFichier, Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray());
    }
}
