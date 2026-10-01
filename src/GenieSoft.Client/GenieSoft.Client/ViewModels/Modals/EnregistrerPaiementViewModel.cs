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
/// même politique de simplicité que le reste de ce chantier.</summary>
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
    public partial ModePaiementApiDto? ModeSelectionne { get; set; }

    [ObservableProperty]
    public partial string? ErreurMode { get; set; }

    [ObservableProperty]
    public partial string NouveauModeLibelle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool EstEnCoursAjoutMode { get; set; }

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
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public EnregistrerPaiementViewModel(
        EleveApiDto? eleveInitial, IReadOnlyList<EleveApiDto> elevesDisponibles,
        IReadOnlyList<EcheancierApiDto> tousLesEcheanciers,
        IReadOnlyDictionary<Guid, string> nomsTypeFrais, IReadOnlyDictionary<Guid, string> libellesPeriodeFrais,
        IReadOnlyList<ModePaiementApiDto> modesPaiement, int nombreRecusExistants,
        IModePaiementRepository serviceModesPaiement, IPaiementRepository servicePaiements)
    {
        _eleveVerrouille = eleveInitial is not null;
        _tousLesEcheanciers = tousLesEcheanciers;
        _nomsTypeFrais = nomsTypeFrais;
        _libellesPeriodeFrais = libellesPeriodeFrais;
        _serviceModesPaiement = serviceModesPaiement;
        _servicePaiements = servicePaiements;

        ElevesDisponibles = elevesDisponibles;
        ModesDisponibles = new ObservableCollection<ModePaiementApiDto>(modesPaiement);
        ModeSelectionne = ModesDisponibles.FirstOrDefault();
        NumeroRecu = $"REC-{DateTime.Today.Year}-{nombreRecusExistants + 1:000000}";

        EleveSelectionne = eleveInitial;
        RafraichirEcheanciers();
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

    [RelayCommand]
    private async Task AjouterModeAsync()
    {
        if (string.IsNullOrWhiteSpace(NouveauModeLibelle))
        {
            ErreurMode = "Entrez un libellé avant d'ajouter.";
            return;
        }

        ErreurMode = null;
        EstEnCoursAjoutMode = true;
        try
        {
            var libelle = NouveauModeLibelle.Trim();
            var code = libelle.ToUpperInvariant().Replace(' ', '_');
            var id = await _serviceModesPaiement.CreerModePaiementAsync(new CreerModePaiementApiRequest(code, libelle), CancellationToken.None);

            var nouveau = new ModePaiementApiDto(id, code, libelle, Systeme: false, EtablissementId: null);
            ModesDisponibles.Add(nouveau);
            ModeSelectionne = nouveau;
            NouveauModeLibelle = string.Empty;
        }
        catch (AppelApiEchoueException ex)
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

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        ErreurEleve = EleveSelectionne is null ? "Sélectionnez un élève." : null;
        ErreurEcheancier = EcheancierSelectionne is null ? "Sélectionnez l'échéancier concerné." : null;
        ErreurMode = ModeSelectionne is null ? "Sélectionnez un mode de paiement." : null;
        ErreurNumeroRecu = string.IsNullOrWhiteSpace(NumeroRecu) ? "Le numéro de reçu est obligatoire." : null;
        ErreurMontant = Montant is null or <= 0
            ? "Le montant doit être strictement positif."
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
