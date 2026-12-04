using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Une échéance à régler dans la modale "Enregistrer un paiement" (Point 13.1, RAPPORT.md §123) : une case à cocher, un
/// montant propre à la ligne (le solde par défaut, modifiable pour un paiement partiel) et son erreur. Habille EcheancierApiDto d'un
/// libellé lisible (type de frais + période), résolu depuis les listes déjà chargées. <see cref="EstModifiable"/> (2026-10-12) :
/// distinct de Solde {'>'} 0 (qui n'exclut qu'un échéancier déjà entièrement réglé) — "Modifier" exige qu'AUCUN paiement n'ait jamais
/// été enregistré, même partiel, même raisonnement qu'Echeancier.Modifier côté domaine. La modale est prévenue de chaque changement
/// (case, montant) pour recalculer le total.</summary>
public sealed partial class EcheancierPaiementLigne : ObservableObject
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");
    private readonly Action _surChangement;

    public EcheancierPaiementLigne(EcheancierApiDto echeancier, string libelle, Action surChangement)
    {
        Echeancier = echeancier;
        Libelle = libelle;
        _surChangement = surChangement;
    }

    public EcheancierApiDto Echeancier { get; }

    public Guid EcheancierId => Echeancier.Id;

    /// <summary>« Scolarité — Trimestre 1 ».</summary>
    public string Libelle { get; }

    public decimal Solde => Echeancier.Solde;

    public bool EstModifiable => Echeancier.MontantPaye == 0m;

    /// <summary>« Reste 40 000 FCFA ».</summary>
    public string SoldeTexte => $"Reste {EnregistrerPaiementViewModel.FormaterFcfa(Solde)} FCFA";

    /// <summary>« Échéance 15 oct. 2026 », ou « Sans date d'échéance ».</summary>
    public string EcheanceTexte => Echeancier.Echeance is { } date ? $"Échéance {date.ToString("d MMM yyyy", Francais)}" : "Sans date d'échéance";

    /// <summary>La date d'échéance est dépassée alors qu'il reste un solde.</summary>
    public bool EstEnRetard => Echeancier.Echeance is { } date && date.Date < DateTime.Today;

    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    [ObservableProperty]
    public partial decimal? Montant { get; set; }

    [ObservableProperty]
    public partial string? ErreurMontant { get; set; }

    partial void OnEstSelectionneChanged(bool value)
    {
        // Cocher propose le solde entier ; un montant déjà saisi (paiement partiel) est conservé.
        if (value && Montant is null or <= 0) Montant = Solde;
        if (!value) ErreurMontant = null;
        _surChangement();
    }

    partial void OnMontantChanged(decimal? value)
    {
        ErreurMontant = null;
        _surChangement();
    }
}

/// <summary>
/// Modale "Enregistrer un paiement" (2026-09-20) — remplace #modal-paiement
/// de la maquette (jusque-là purement visuel). Crée réellement un paiement
/// (POST /api/paiements), qui côté serveur crée aussi le reçu et recalcule la
/// synthèse financière de l'élève (voir CreerPaiementHandler).
///
/// L'élève peut être déjà connu (ouverture depuis le menu d'une ligne du
/// tableau, EleveModifiable=false) ou à choisir (ouverture depuis le bouton
/// d'en-tête "Enregistrer un paiement", sans ligne d'origine).
///
/// Si l'élève choisi n'a aucun échéancier au solde non nul, le formulaire de
/// paiement s'efface au profit d'un message renvoyant vers "Assigner des
/// frais" (menu de la ligne) — cette modale ne chaîne jamais vers une autre,
/// même politique de simplicité que le reste de ce chantier.
///
/// Point 13.1 (2026-10-23, RAPPORT.md §123) — payer une, plusieurs ou toutes les échéances en
/// une fois : la liste déroulante à choix unique devient une LISTE À COCHER des échéances au
/// solde non nul (la plus ancienne d'abord, la première cochée à l'ouverture), chacune avec son
/// montant (le solde, ou moins pour un paiement partiel), et un total à encaisser. Chaque
/// échéance cochée donne son propre Paiement et son propre reçu (un Paiement n'est jamais à
/// cheval sur plusieurs échéanciers, voir Paiement.cs) : le numéro de reçu saisi devient le
/// numéro de base, suivi de « -1 », « -2 »… dès que plusieurs échéances sont cochées. Une seule
/// cochée : appel inchangé (POST /api/paiements) ; plusieurs : POST /api/paiements/lot, tout ou
/// rien, synthèse de l'élève recalculée une seule fois.
///
/// Audit équipe pluridisciplinaire dédié à cette modale (2026-10-07, RAPPORT.md) :
/// - "Élève" : <see cref="ElevesDisponibles"/> est désormais consommé par un
///   AutoCompleteBox (recherche nom/prénom/matricule), même composant que la
///   modale "Assigner des frais".
/// - "Mode de paiement" : doublons désormais rejetés (client + serveur) et
///   une création par erreur peut être archivée sans quitter la modale (voir
///   <see cref="ArchiverModeAsync"/>) — même lacune, même traitement que
///   "Type de frais"/"Période" sur "Assigner des frais".
/// - "Numéro de reçu" : jusqu'ici un compteur naïf (nombre de reçus + 1),
///   fragile sous concurrence et carrément IGNORÉ par le chemin hors-ligne
///   (qui générait son propre numéro, dans un format différent — le numéro
///   affiché n'était alors jamais celui réellement enregistré). Remplacé par
///   un format unique, identique en ligne et hors ligne, résistant aux
///   collisions par construction (horodatage + suffixe aléatoire) — voir
///   <see cref="GenererNumeroRecu"/>. Toujours modifiable pour les cas
///   exceptionnels (reçu papier préimprimé), avec un bouton "Régénérer".
/// - La commande "Enregistrer" catche désormais <see cref="DomainException"/>
///   (manquant jusqu'ici, plantage possible hors ligne) et ne peut plus être
///   déclenchée pendant qu'un "Ajouter"/"Archiver" mode est encore en cours.
/// </summary>
public sealed partial class EnregistrerPaiementViewModel : ModalViewModelBase<bool>
{
    /// <summary>Longueur maximale du numéro de reçu (Recu.NumeroRecu).</summary>
    private const int LongueurNumeroRecuMax = 50;

    private const decimal MontantMax = 9_999_999_999.99m;

    private readonly bool _eleveVerrouille;
    private IReadOnlyList<EcheancierApiDto> _tousLesEcheanciers;
    private readonly IReadOnlyDictionary<Guid, string> _nomsTypeFrais;
    private readonly IReadOnlyDictionary<Guid, string> _libellesPeriodeFrais;
    private readonly IModePaiementRepository _serviceModesPaiement;
    private readonly IPaiementRepository _servicePaiements;
    private readonly IEcheancierRepository _serviceEcheanciers;

    public IReadOnlyList<EleveApiDto> ElevesDisponibles { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AucunEcheancier))]
    public partial EleveApiDto? EleveSelectionne { get; set; }

    [ObservableProperty]
    public partial string? ErreurEleve { get; set; }

    public bool EleveModifiable => !_eleveVerrouille;

    /// <summary>Les échéances au solde non nul de l'élève choisi, la plus ancienne d'abord (sans date : à la fin).</summary>
    public ObservableCollection<EcheancierPaiementLigne> EcheanciersDisponibles { get; } = [];

    [ObservableProperty]
    public partial string? ErreurEcheancier { get; set; }

    public bool AucunEcheancier => EleveSelectionne is not null && EcheanciersDisponibles.Count == 0;

    // =====================================================================================================
    // Sélection et total (Point 13.1)
    // =====================================================================================================

    public int NombreSelectionnes => EcheanciersDisponibles.Count(e => e.EstSelectionne);

    public bool PlusieursSelectionnes => NombreSelectionnes > 1;

    /// <summary>« Tout cocher » n'a de sens qu'à partir de deux échéances.</summary>
    public bool PeutBasculerSelection => EcheanciersDisponibles.Count > 1;

    public bool ToutEstSelectionne => EcheanciersDisponibles.Count > 0 && EcheanciersDisponibles.All(e => e.EstSelectionne);

    public string TexteBasculerSelection => ToutEstSelectionne ? "Tout décocher" : "Tout cocher";

    public decimal TotalAEncaisser => EcheanciersDisponibles.Where(e => e.EstSelectionne).Sum(e => e.Montant ?? 0m);

    /// <summary>« Total à encaisser : 70 000 FCFA (2 échéances) ».</summary>
    public string TexteTotal => NombreSelectionnes switch
    {
        0 => "Aucune échéance cochée.",
        1 => $"Total à encaisser : {FormaterFcfa(TotalAEncaisser)} FCFA",
        var n => $"Total à encaisser : {FormaterFcfa(TotalAEncaisser)} FCFA ({n} échéances)",
    };

    public string TexteBoutonEnregistrer => "Enregistrer le paiement";

    /// <summary>Travail 16 : un seul reçu pour toutes les échéances cochées.</summary>
    public string TexteNumerosRecus => PlusieursSelectionnes
        ? $"Un seul reçu ({NumeroRecu.Trim()}) pour les {NombreSelectionnes.ToString(CultureInfo.InvariantCulture)} échéances."
        : string.Empty;

    /// <summary>Travail 16 : le montant remis par le parent, réparti par « Répartir » de la plus ancienne échéance à la plus récente.</summary>
    [ObservableProperty]
    public partial decimal? MontantRecu { get; set; }

    /// <summary>Le message à montrer une fois la modale fermée sur un succès.</summary>
    public string? MessageSucces { get; private set; }

    [ObservableProperty]
    public partial string? MessageRepartition { get; set; }

    [ObservableProperty]
    public partial bool RepartitionEnErreur { get; set; }

    /// <summary>Remplit chaque échéance jusqu'à son reste dû, la plus ancienne d'abord ; jamais au-delà.
    /// Renvoie ce qui n'a pu être placé (0 si tout est réparti).</summary>
    internal static decimal Repartir(IEnumerable<EcheancierPaiementLigne> lignes, decimal montant)
    {
        var reste = montant;
        foreach (var ligne in lignes)
        {
            var part = Math.Min(reste, ligne.Solde);
            ligne.EstSelectionne = part > 0m;
            ligne.Montant = part > 0m ? part : null;
            reste -= part;
        }
        return reste;
    }

    [RelayCommand]
    private void RepartirMontant()
    {
        RepartitionEnErreur = true;
        if (MontantRecu is not { } montant || montant <= 0m)
        {
            MessageRepartition = "Saisissez le montant remis par le parent.";
            return;
        }
        if (montant != Math.Floor(montant))
        {
            MessageRepartition = "Le montant se saisit en francs entiers.";
            return;
        }
        if (EcheanciersDisponibles.Count == 0)
        {
            MessageRepartition = "Cet élève n'a aucune échéance à régler.";
            return;
        }
        var restant = Repartir(EcheanciersDisponibles, montant);
        RepartitionEnErreur = restant > 0m;
        MessageRepartition = restant > 0m
            ? $"Le montant dépasse ce que l'élève doit : {FormaterFcfa(restant)} FCFA n'ont pas été placés. Rendez la monnaie ou corrigez le montant."
            : $"{FormaterFcfa(montant)} FCFA répartis sur {NombreSelectionnes.ToString(CultureInfo.InvariantCulture)} échéance(s), de la plus ancienne à la plus récente. Vous pouvez corriger chaque ligne.";
    }

    private void SurSelectionChangee()
    {
        OnPropertyChanged(nameof(NombreSelectionnes));
        OnPropertyChanged(nameof(PlusieursSelectionnes));
        OnPropertyChanged(nameof(PeutBasculerSelection));
        OnPropertyChanged(nameof(ToutEstSelectionne));
        OnPropertyChanged(nameof(TexteBasculerSelection));
        OnPropertyChanged(nameof(TotalAEncaisser));
        OnPropertyChanged(nameof(TexteTotal));
        OnPropertyChanged(nameof(TexteBoutonEnregistrer));
        OnPropertyChanged(nameof(TexteNumerosRecus));
        if (NombreSelectionnes > 0) ErreurEcheancier = null;
    }

    /// <summary>« Tout cocher » / « Tout décocher » : toutes les échéances de l'élève, ou aucune.</summary>
    [RelayCommand]
    private void BasculerSelection()
    {
        var cocher = !ToutEstSelectionne;
        foreach (var ligne in EcheanciersDisponibles) ligne.EstSelectionne = cocher;
    }

    public ObservableCollection<ModePaiementApiDto> ModesDisponibles { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ArchiverModeCommand))]
    public partial ModePaiementApiDto? ModeSelectionne { get; set; }

    [ObservableProperty]
    public partial string? ErreurMode { get; set; }

    [ObservableProperty]
    public partial string NouveauModeLibelle { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EnregistrerCommand))]
    [NotifyCanExecuteChangedFor(nameof(ModifierEcheancierCommand))]
    public partial bool EstEnCoursAjoutMode { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EnregistrerCommand))]
    [NotifyCanExecuteChangedFor(nameof(ModifierEcheancierCommand))]
    public partial bool EstEnCoursArchiverMode { get; set; }

    [ObservableProperty]
    public partial string? MessageConfirmationMode { get; set; }

    /// <summary>Confirmation d'archivage INLINE, pas une deuxième modale (2026-10-07, correctif) :
    /// <see cref="Services.ServiceModal"/> n'autorise qu'une seule modale active à la fois (voir
    /// sa remarque de tête) — ouvrir une ConfirmationViewModel alors que CETTE modale est déjà la
    /// modale active levait systématiquement InvalidOperationException dans l'application réelle,
    /// jamais détecté par les tests existants (qui invoquaient la commande sans d'abord ouvrir ce
    /// ViewModel via ServiceModal.OuvrirAsync, laissant ModalActif à null).</summary>
    [ObservableProperty]
    public partial bool DemandeConfirmationArchiverMode { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TexteNumerosRecus))]
    public partial string NumeroRecu { get; set; }

    [ObservableProperty]
    public partial string? ErreurNumeroRecu { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DatePaiement { get; set; } = DateTimeOffset.Now;

    [ObservableProperty]
    public partial string? Motif { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EnregistrerCommand))]
    [NotifyCanExecuteChangedFor(nameof(ModifierEcheancierCommand))]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public EnregistrerPaiementViewModel(
        EleveApiDto? eleveInitial, IReadOnlyList<EleveApiDto> elevesDisponibles,
        IReadOnlyList<EcheancierApiDto> tousLesEcheanciers,
        IReadOnlyDictionary<Guid, string> nomsTypeFrais, IReadOnlyDictionary<Guid, string> libellesPeriodeFrais,
        IReadOnlyList<ModePaiementApiDto> modesPaiement,
        IModePaiementRepository serviceModesPaiement, IPaiementRepository servicePaiements,
        IEcheancierRepository serviceEcheanciers)
    {
        _eleveVerrouille = eleveInitial is not null;
        _tousLesEcheanciers = tousLesEcheanciers;
        _nomsTypeFrais = nomsTypeFrais;
        _libellesPeriodeFrais = libellesPeriodeFrais;
        _serviceModesPaiement = serviceModesPaiement;
        _servicePaiements = servicePaiements;
        _serviceEcheanciers = serviceEcheanciers;

        ElevesDisponibles = elevesDisponibles;
        ModesDisponibles = new ObservableCollection<ModePaiementApiDto>(modesPaiement.Where(m => !m.EstArchive));
        ModeSelectionne = ModesDisponibles.FirstOrDefault();
        NumeroRecu = GenererNumeroRecu();

        EleveSelectionne = eleveInitial;
        RafraichirEcheanciers();
    }

    /// <summary>Format unique, identique en ligne et hors ligne (2026-10-07, audit dédié) :
    /// horodatage à la seconde + 6 caractères aléatoires, résistant aux collisions par
    /// construction (aucune réservation réseau nécessaire), contrairement à un compteur
    /// séquentiel qui exigerait une coordination serveur impossible à garantir hors ligne.</summary>
    private static string GenererNumeroRecu() => $"REC-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

    [RelayCommand]
    private void RegenererNumeroRecu()
    {
        NumeroRecu = GenererNumeroRecu();
        ErreurNumeroRecu = null;
    }

    partial void OnEleveSelectionneChanged(EleveApiDto? value) => RafraichirEcheanciers();

    /// <summary>Reconstruit la liste des échéances de l'élève choisi. À l'ouverture et au changement d'élève, la plus ancienne est cochée
    /// (comme l'ancien choix unique). <paramref name="modifieId"/> (2026-10-12, ajout de "Modifier") : après une modification réussie, les
    /// cases et les montants saisis sont conservés, et l'échéance modifiée est cochée avec son nouveau solde plutôt que de revenir
    /// silencieusement à la première de la liste.</summary>
    private void RafraichirEcheanciers(Guid? modifieId = null)
    {
        var avant = modifieId is null
            ? null
            : EcheanciersDisponibles.Where(e => e.EstSelectionne).ToDictionary(e => e.EcheancierId, e => e.Montant);

        EcheanciersDisponibles.Clear();
        if (EleveSelectionne is not null)
        {
            var lignes = _tousLesEcheanciers
                .Where(e => e.EleveId == EleveSelectionne.Id && e.Solde > 0)
                .Select(e => new EcheancierPaiementLigne(
                    e, $"{_nomsTypeFrais.GetValueOrDefault(e.TypeFraisId, "Frais")} — {_libellesPeriodeFrais.GetValueOrDefault(e.PeriodeFraisId, "—")}", SurSelectionChangee))
                .OrderBy(l => l.Echeancier.Echeance ?? DateTime.MaxValue)
                .ThenBy(l => l.Libelle, StringComparer.Ordinal);
            foreach (var ligne in lignes) EcheanciersDisponibles.Add(ligne);
        }

        if (avant is null)
        {
            if (EcheanciersDisponibles.Count > 0) EcheanciersDisponibles[0].EstSelectionne = true;
        }
        else
        {
            foreach (var ligne in EcheanciersDisponibles)
            {
                if (ligne.EcheancierId == modifieId) ligne.EstSelectionne = true;
                else if (avant.TryGetValue(ligne.EcheancierId, out var montant))
                {
                    ligne.EstSelectionne = true;
                    ligne.Montant = montant is { } saisi ? Math.Min(saisi, ligne.Solde) : ligne.Solde;
                }
            }
        }

        OnPropertyChanged(nameof(AucunEcheancier));
        SurSelectionChangee();
    }

    /// <summary>Espace normal (U+0020) comme séparateur de milliers, même
    /// convention que PaiementLigne.FormaterFcfa (ViewModels/Finances).</summary>
    internal static string FormaterFcfa(decimal montant) => montant.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");

    private static string NormaliserPourComparaison(string valeur) => string.Join(' ', valeur.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    [RelayCommand]
    private async Task AjouterModeAsync()
    {
        if (string.IsNullOrWhiteSpace(NouveauModeLibelle))
        {
            ErreurMode = "Entrez un libellé avant d'ajouter.";
            return;
        }

        var libelle = NouveauModeLibelle.Trim();
        if (ModesDisponibles.Any(m => NormaliserPourComparaison(m.Libelle) == NormaliserPourComparaison(libelle)))
        {
            ErreurMode = $"Un mode de paiement nommé « {libelle} » existe déjà — sélectionnez-le dans la liste.";
            return;
        }

        ErreurMode = null;
        MessageConfirmationMode = null;
        EstEnCoursAjoutMode = true;
        try
        {
            var code = libelle.ToUpperInvariant().Replace(' ', '_');
            var id = await _serviceModesPaiement.CreerModePaiementAsync(new CreerModePaiementApiRequest(code, libelle), CancellationToken.None);

            var nouveau = new ModePaiementApiDto(id, code, libelle, Systeme: false, EtablissementId: null);
            ModesDisponibles.Add(nouveau);
            ModeSelectionne = nouveau;
            NouveauModeLibelle = string.Empty;
            MessageConfirmationMode = $"Mode de paiement « {libelle} » ajouté.";
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurMode = ex.Message;
        }
        catch (DomainException ex)
        {
            ErreurMode = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurMode = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursAjoutMode = false;
        }
    }

    /// <summary>Annule une création par erreur sans quitter la modale (2026-10-07, audit dédié) —
    /// jusqu'ici, aucun recours n'existait pour retirer un mode de paiement mal nommé. Le bouton
    /// "Archiver" (icône corbeille) n'exécute plus l'archivage directement : il demande une
    /// confirmation INLINE (<see cref="DemandeConfirmationArchiverMode"/>), jamais une deuxième
    /// modale (voir sa remarque de tête).</summary>
    private bool PeutArchiverMode => ModeSelectionne is not null && !ModeSelectionne.Systeme;

    [RelayCommand(CanExecute = nameof(PeutArchiverMode))]
    private void ArchiverMode() => DemandeConfirmationArchiverMode = true;

    [RelayCommand]
    private void AnnulerArchiverMode() => DemandeConfirmationArchiverMode = false;

    [RelayCommand(CanExecute = nameof(PeutArchiverMode))]
    private async Task ConfirmerArchiverModeAsync()
    {
        if (ModeSelectionne is not { } mode) return;

        DemandeConfirmationArchiverMode = false;
        EstEnCoursArchiverMode = true;
        try
        {
            await _serviceModesPaiement.ArchiverModePaiementAsync(mode.Id, CancellationToken.None);
            ModesDisponibles.Remove(mode);
            ModeSelectionne = ModesDisponibles.FirstOrDefault();
            MessageConfirmationMode = $"Mode de paiement « {mode.Libelle} » archivé.";
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurMode = ex.Message;
        }
        catch (DomainException ex)
        {
            ErreurMode = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurMode = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursArchiverMode = false;
        }
    }

    /// <summary>"Modifier" d'une échéance jamais payée (2026-10-12) — corrige le bug réel signalé où la seule façon
    /// de corriger un montant mal saisi était d'assigner un nouvel échéancier en plus de l'existant, dépassant
    /// silencieusement le tarif de la grille pour cette période (désormais refusé, voir CreerEcheancierHandler/
    /// ServiceEcheanciersLocal). Depuis le Point 13.1, le bouton « Modifier » est sur chaque ligne de la liste :
    /// <see cref="EcheancierAModifier"/> garde celle qu'on modifie.
    /// INLINE, PAS une deuxième modale (même raisonnement qu'ArchiverMode ci-dessus) :
    /// ServiceModal n'autorise qu'une seule modale active à la fois (voir sa remarque de tête) —
    /// cette modale EST déjà la modale active ; ouvrir une sous-modale pendant qu'elle attend sa
    /// propre fermeture lèverait systématiquement InvalidOperationException ("Une modal est déjà
    /// active"), exactement le piège déjà documenté et corrigé pour la confirmation d'archivage.</summary>
    [ObservableProperty]
    public partial bool DemandeModificationEcheancier { get; set; }

    /// <summary>L'échéance dont le panneau « Modifier » est ouvert.</summary>
    [ObservableProperty]
    public partial EcheancierPaiementLigne? EcheancierAModifier { get; set; }

    [ObservableProperty]
    public partial decimal? MontantModification { get; set; }

    [ObservableProperty]
    public partial string? ErreurMontantModification { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? EcheanceModification { get; set; }

    [ObservableProperty]
    public partial bool AppliquerReductionModification { get; set; }

    partial void OnAppliquerReductionModificationChanged(bool value)
    {
        if (!value)
        {
            MontantReductionModification = null;
            MotifReductionModification = string.Empty;
            ErreurReductionModification = null;
        }
    }

    [ObservableProperty]
    public partial decimal? MontantReductionModification { get; set; }

    [ObservableProperty]
    public partial string MotifReductionModification { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ErreurReductionModification { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EnregistrerCommand))]
    [NotifyCanExecuteChangedFor(nameof(ModifierEcheancierCommand))]
    public partial bool EstEnCoursModification { get; set; }

    [ObservableProperty]
    public partial string? MessageErreurModification { get; set; }

    private bool PeutModifierEcheancier(EcheancierPaiementLigne? ligne) =>
        ligne is { EstModifiable: true } && !EstEnCours && !EstEnCoursAjoutMode && !EstEnCoursArchiverMode && !EstEnCoursModification;

    [RelayCommand(CanExecute = nameof(PeutModifierEcheancier))]
    private void ModifierEcheancier(EcheancierPaiementLigne? ligne)
    {
        if (ligne is null) return;

        EcheancierAModifier = ligne;
        MontantModification = ligne.Echeancier.MontantTotal;
        EcheanceModification = ligne.Echeancier.Echeance;
        AppliquerReductionModification = ligne.Echeancier.MontantReduction > 0;
        MontantReductionModification = ligne.Echeancier.MontantReduction > 0 ? ligne.Echeancier.MontantReduction : null;
        MotifReductionModification = ligne.Echeancier.MotifReduction ?? string.Empty;
        ErreurMontantModification = null;
        ErreurReductionModification = null;
        MessageErreurModification = null;
        DemandeModificationEcheancier = true;
    }

    [RelayCommand]
    private void AnnulerModificationEcheancier()
    {
        DemandeModificationEcheancier = false;
        EcheancierAModifier = null;
    }

    [RelayCommand]
    private async Task ConfirmerModificationEcheancierAsync()
    {
        if (EcheancierAModifier is not { } selection) return;

        ErreurMontantModification = MontantModification is null or <= 0 ? "Le montant doit être strictement positif."
            : MontantModification > MontantMax ? "Le montant total ne peut pas dépasser 9 999 999 999,99."
            : null;

        ErreurReductionModification = !AppliquerReductionModification ? null
            : MontantReductionModification is null or <= 0 ? "Le montant de la réduction doit être strictement positif."
            : ErreurMontantModification is null && MontantReductionModification > MontantModification ? "La réduction ne peut pas dépasser le montant total."
            : string.IsNullOrWhiteSpace(MotifReductionModification) ? "Le motif de la réduction est obligatoire."
            : MotifReductionModification.Trim().Length > 250 ? "Le motif de la réduction ne peut pas dépasser 250 caractères."
            : null;

        if (ErreurMontantModification is not null || ErreurReductionModification is not null)
            return;

        EstEnCoursModification = true;
        MessageErreurModification = null;
        try
        {
            await _serviceEcheanciers.ModifierEcheancierAsync(
                selection.EcheancierId,
                new ModifierEcheancierApiRequest(
                    MontantModification!.Value, EcheanceModification?.DateTime,
                    AppliquerReductionModification ? MontantReductionModification!.Value : 0m,
                    AppliquerReductionModification ? MotifReductionModification.Trim() : null),
                CancellationToken.None);

            _tousLesEcheanciers = await _serviceEcheanciers.ObtenirEcheanciersAsync(CancellationToken.None);
            RafraichirEcheanciers(selection.EcheancierId);
            DemandeModificationEcheancier = false;
            EcheancierAModifier = null;
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreurModification = ex.Message;
        }
        catch (DomainException ex)
        {
            MessageErreurModification = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreurModification = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursModification = false;
        }
    }

    private bool PeutEnregistrer => !EstEnCours && !EstEnCoursAjoutMode && !EstEnCoursArchiverMode && !EstEnCoursModification;

    [RelayCommand(CanExecute = nameof(PeutEnregistrer))]
    private async Task EnregistrerAsync()
    {
        var lignes = EcheanciersDisponibles.Where(e => e.EstSelectionne).ToList();
        var plusieurs = lignes.Count > 1;
        var numero = NumeroRecu?.Trim() ?? string.Empty;

        ErreurEleve = EleveSelectionne is null ? "Sélectionnez un élève." : null;
        ErreurEcheancier = lignes.Count == 0 ? "Cochez au moins une échéance à régler." : null;
        ErreurMode = ModeSelectionne is null ? "Sélectionnez un mode de paiement." : null;
        ErreurNumeroRecu = numero.Length == 0
            ? "Le numéro de reçu est obligatoire."
            : numero.Length > LongueurNumeroRecuMax ? "Le numéro de reçu ne peut pas dépasser 50 caractères." : null;

        var montantsValides = true;
        foreach (var ligne in EcheanciersDisponibles)
        {
            ligne.ErreurMontant = !ligne.EstSelectionne ? null
                : ligne.Montant is null or <= 0 ? "Le montant doit être strictement positif."
                : ligne.Montant > MontantMax ? "Le montant ne peut pas dépasser 9 999 999 999,99."
                : ligne.Montant > ligne.Solde ? "Le montant dépasse le solde de cette échéance."
                : null;
            if (ligne.ErreurMontant is not null) montantsValides = false;
        }

        if (ErreurEleve is not null || ErreurEcheancier is not null || ErreurMode is not null || ErreurNumeroRecu is not null || !montantsValides)
            return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            var date = (DatePaiement ?? DateTimeOffset.Now).DateTime;
            var motif = string.IsNullOrWhiteSpace(Motif) ? null : Motif.Trim();

            if (!plusieurs)
            {
                // Une seule échéance : l'appel d'avant, accepté aussi par un serveur qui ne connaît pas encore le lot.
                await _servicePaiements.CreerPaiementAsync(
                    new CreerPaiementApiRequest(
                        EleveSelectionne!.Id, lignes[0].EcheancierId, lignes[0].Montant!.Value, date, ModeSelectionne!.Id,
                        ReferenceTransaction: null, numero, motif),
                    CancellationToken.None);
            }
            else
            {
                // Plusieurs (Travail 16) : un paiement par échéance, un seul reçu pour tout, tout ou rien.
                await _servicePaiements.CreerPaiementsAsync(
                    new CreerPaiementsApiRequest(
                        EleveSelectionne!.Id, ModeSelectionne!.Id, date,
                        [.. lignes.Select(l => new PaiementLigneApiRequest(
                            l.EcheancierId, l.Montant!.Value, numero, null, motif))]),
                    CancellationToken.None);
            }

            MessageSucces = $"Paiement de {FormaterFcfa(lignes.Sum(l => l.Montant!.Value))} FCFA enregistré : reçu {numero} prêt à imprimer.";
            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (DomainException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours) Fermer(false);
    }
}
