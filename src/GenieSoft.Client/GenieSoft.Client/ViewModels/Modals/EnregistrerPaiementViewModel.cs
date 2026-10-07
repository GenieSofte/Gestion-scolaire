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

/// <summary>Une option du sélecteur d'échéancier de la modale "Enregistrer
/// un paiement" — habille EcheancierApiDto d'un libellé lisible (type de
/// frais + période + solde), résolu depuis les listes déjà chargées.</summary>
public sealed record EcheancierOptionLigne(Guid EcheancierId, string Libelle, decimal Solde);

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
    private readonly bool _eleveVerrouille;
    private readonly IReadOnlyList<EcheancierApiDto> _tousLesEcheanciers;
    private readonly IReadOnlyDictionary<Guid, string> _nomsTypeFrais;
    private readonly IReadOnlyDictionary<Guid, string> _libellesPeriodeFrais;
    private readonly IModePaiementRepository _serviceModesPaiement;
    private readonly IPaiementRepository _servicePaiements;

    public IReadOnlyList<EleveApiDto> ElevesDisponibles { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AucunEcheancier))]
    public partial EleveApiDto? EleveSelectionne { get; set; }

    [ObservableProperty]
    public partial string? ErreurEleve { get; set; }

    public bool EleveModifiable => !_eleveVerrouille;

    public ObservableCollection<EcheancierOptionLigne> EcheanciersDisponibles { get; } = [];

    [ObservableProperty]
    public partial EcheancierOptionLigne? EcheancierSelectionne { get; set; }

    [ObservableProperty]
    public partial string? ErreurEcheancier { get; set; }

    /// <summary>Solde restant de l'échéancier sélectionné, affiché en texte
    /// clair juste sous le sélecteur — corrige un bug signalé par
    /// l'utilisateur (2026-10-01) : le solde n'était visible que noyé dans
    /// le libellé du menu déroulant (ex. "Frais de scolarité — Trimestre 1
    /// — Solde 60 000 FCFA"), alors que le reçu d'un paiement (RecuView.axaml,
    /// "Solde restant sur l'année scolaire") l'affiche en gras et bien
    /// visible — incohérence remontée directement. Vide si aucun échéancier
    /// n'est sélectionné (IsVisible le masque alors côté vue).</summary>
    [ObservableProperty]
    public partial string TexteSoldeEcheancierSelectionne { get; set; } = string.Empty;

    public bool AucunEcheancier => EleveSelectionne is not null && EcheanciersDisponibles.Count == 0;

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
    public partial bool EstEnCoursAjoutMode { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EnregistrerCommand))]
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
    public partial decimal? Montant { get; set; }

    [ObservableProperty]
    public partial string? ErreurMontant { get; set; }

    [ObservableProperty]
    public partial string NumeroRecu { get; set; }

    [ObservableProperty]
    public partial string? ErreurNumeroRecu { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DatePaiement { get; set; } = DateTimeOffset.Now;

    [ObservableProperty]
    public partial string? Motif { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EnregistrerCommand))]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public EnregistrerPaiementViewModel(
        EleveApiDto? eleveInitial, IReadOnlyList<EleveApiDto> elevesDisponibles,
        IReadOnlyList<EcheancierApiDto> tousLesEcheanciers,
        IReadOnlyDictionary<Guid, string> nomsTypeFrais, IReadOnlyDictionary<Guid, string> libellesPeriodeFrais,
        IReadOnlyList<ModePaiementApiDto> modesPaiement,
        IModePaiementRepository serviceModesPaiement, IPaiementRepository servicePaiements)
    {
        _eleveVerrouille = eleveInitial is not null;
        _tousLesEcheanciers = tousLesEcheanciers;
        _nomsTypeFrais = nomsTypeFrais;
        _libellesPeriodeFrais = libellesPeriodeFrais;
        _serviceModesPaiement = serviceModesPaiement;
        _servicePaiements = servicePaiements;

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

    partial void OnEcheancierSelectionneChanged(EcheancierOptionLigne? value)
    {
        Montant = value?.Solde;
        TexteSoldeEcheancierSelectionne = value is not null
            ? $"Reste à payer sur cet échéancier : {FormaterFcfa(value.Solde)} FCFA"
            : string.Empty;
    }

    private void RafraichirEcheanciers()
    {
        EcheanciersDisponibles.Clear();
        if (EleveSelectionne is not null)
        {
            foreach (var echeancier in _tousLesEcheanciers.Where(e => e.EleveId == EleveSelectionne.Id && e.Solde > 0))
            {
                var typeNom = _nomsTypeFrais.GetValueOrDefault(echeancier.TypeFraisId, "Frais");
                var periodeLibelle = _libellesPeriodeFrais.GetValueOrDefault(echeancier.PeriodeFraisId, "—");
                EcheanciersDisponibles.Add(new EcheancierOptionLigne(echeancier.Id, $"{typeNom} — {periodeLibelle} — Solde {FormaterFcfa(echeancier.Solde)} FCFA", echeancier.Solde));
            }
        }

        EcheancierSelectionne = EcheanciersDisponibles.FirstOrDefault();
        OnPropertyChanged(nameof(AucunEcheancier));
    }

    /// <summary>Espace normal (U+0020) comme séparateur de milliers, même
    /// convention que PaiementLigne.FormaterFcfa (ViewModels/Finances).</summary>
    private static string FormaterFcfa(decimal montant) => montant.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");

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

    private bool PeutEnregistrer => !EstEnCours && !EstEnCoursAjoutMode && !EstEnCoursArchiverMode;

    [RelayCommand(CanExecute = nameof(PeutEnregistrer))]
    private async Task EnregistrerAsync()
    {
        ErreurEleve = EleveSelectionne is null ? "Sélectionnez un élève." : null;
        ErreurEcheancier = EcheancierSelectionne is null ? "Sélectionnez l'échéancier concerné." : null;
        ErreurMode = ModeSelectionne is null ? "Sélectionnez un mode de paiement." : null;
        ErreurNumeroRecu = string.IsNullOrWhiteSpace(NumeroRecu)
            ? "Le numéro de reçu est obligatoire."
            : NumeroRecu.Trim().Length > 50 ? "Le numéro de reçu ne peut pas dépasser 50 caractères." : null;
        ErreurMontant = Montant is null or <= 0
            ? "Le montant doit être strictement positif."
            : Montant > 9_999_999_999.99m
                ? "Le montant ne peut pas dépasser 9 999 999 999,99."
                : EcheancierSelectionne is not null && Montant > EcheancierSelectionne.Solde
                    ? "Le montant dépasse le solde de cet échéancier."
                    : null;

        if (ErreurEleve is not null || ErreurEcheancier is not null || ErreurMode is not null || ErreurNumeroRecu is not null || ErreurMontant is not null)
            return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _servicePaiements.CreerPaiementAsync(
                new CreerPaiementApiRequest(
                    EleveSelectionne!.Id, EcheancierSelectionne!.EcheancierId, Montant!.Value,
                    (DatePaiement ?? DateTimeOffset.Now).DateTime, ModeSelectionne!.Id,
                    ReferenceTransaction: null, NumeroRecu.Trim(), string.IsNullOrWhiteSpace(Motif) ? null : Motif.Trim()),
                CancellationToken.None);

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
