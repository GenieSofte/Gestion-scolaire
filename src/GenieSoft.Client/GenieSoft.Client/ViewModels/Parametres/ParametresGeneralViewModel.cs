using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Onglet « Général » de Paramètres (parametres.html:96-153), extrait de
/// ParametresViewModel (découpage du 2026-09-28) : identité de
/// l'établissement, secteur (lecture seule), cycles proposés et types
/// d'enseignement actifs. Contenu déplacé tel quel — aucun comportement
/// changé, voir RAPPORT.md pour l'historique de conception.
/// </summary>
public partial class ParametresGeneralViewModel : ViewModelBase
{
    private readonly IEtablissementRepository _serviceEtablissement;
    private readonly IEtablissementTypeEnseignementRepository _serviceTypesEnseignement;

    public ParametresGeneralViewModel(
        IEtablissementRepository serviceEtablissement, IEtablissementTypeEnseignementRepository serviceTypesEnseignement)
    {
        _serviceEtablissement = serviceEtablissement;
        _serviceTypesEnseignement = serviceTypesEnseignement;

        _ = ChargerEtablissementAsync();
        _ = ChargerTypesEnseignementAsync();
    }

    // ---------- Identité de l'établissement (parametres.html:96-153) ----------
    //
    // Logo (avatar-upload, :102-111), les 4 cases "Afficher le logo sur"
    // (:113-119) et le champ "Code établissement" désactivé (:126) sont
    // INERTES par décision explicite du brief (même traitement que la photo
    // élève de C4/ElevesNouveauView) : aucune propriété ici, littéraux
    // directement dans la vue. Tous les autres champs SONT liés, même sans
    // validation (aucun bouton de soumission sur cet écran, contrairement à
    // ElevesNouveauView) : conserver la valeur tapée par l'utilisateur d'une
    // interaction à l'autre est le comportement attendu d'un formulaire de
    // réglages, même patron que les champs sans erreur de C4 (ex.
    // EtablissementPrecedent).

    [ObservableProperty]
    public partial string NumeroAgrement { get; set; } = string.Empty;

    /// <summary>Vrai dès que le numéro d'agrément a été enregistré une
    /// première fois (valeur chargée depuis le serveur, pas la saisie en
    /// cours) — pilote le verrouillage du champ (2026-09-30) : c'est une
    /// référence légale/officielle, la changer après coup rendrait
    /// incohérents les documents déjà émis qui s'y réfèrent implicitement.
    /// Même patron que TypeGeneralActif/TypeProfessionnelActif ci-dessous
    /// (verrou définitif une fois posé, jamais une case à décocher).</summary>
    [ObservableProperty]
    public partial bool NumeroAgrementDejaDefini { get; set; }

    [ObservableProperty]
    public partial string NomEtablissement { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Ville { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Telephone { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Signataire { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string FonctionSignataire { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool EstEnCoursChargementIdentite { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursEnregistrementIdentite { get; set; }

    [ObservableProperty]
    public partial string? MessageIdentite { get; set; }

    /// <summary>Charge l'identité réelle de l'établissement (GET /api/etablissement) au démarrage.</summary>
    private async Task ChargerEtablissementAsync()
    {
        EstEnCoursChargementIdentite = true;
        try
        {
            var etablissement = await _serviceEtablissement.ObtenirEtablissementAsync(CancellationToken.None);
            NumeroAgrement = etablissement.NumeroAgrement ?? string.Empty;
            NumeroAgrementDejaDefini = !string.IsNullOrWhiteSpace(etablissement.NumeroAgrement);
            NomEtablissement = etablissement.Nom;
            Ville = etablissement.Ville ?? string.Empty;
            Telephone = etablissement.Telephone ?? string.Empty;
            Email = etablissement.Email ?? string.Empty;
            Signataire = etablissement.NomSignataire ?? string.Empty;
            FonctionSignataire = etablissement.FonctionSignataire ?? string.Empty;
            _logoUrlCharge = etablissement.LogoUrl;

            _secteur = etablissement.Secteur;
            OnPropertyChanged(nameof(SecteurEstPublic));
            OnPropertyChanged(nameof(SecteurLibelle));
        }
        catch (AppelApiEchoueException ex)
        {
            MessageIdentite = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageIdentite = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursChargementIdentite = false;
        }
    }

    [RelayCommand]
    private async Task EnregistrerIdentiteAsync()
    {
        EstEnCoursEnregistrementIdentite = true;
        MessageIdentite = null;
        try
        {
            await _serviceEtablissement.ModifierIdentiteAsync(
                new ModifierIdentiteEtablissementApiRequest(
                    NomEtablissement, Ville, null, Telephone, Email, _logoUrlCharge, Signataire, FonctionSignataire, NumeroAgrement),
                CancellationToken.None);
            NumeroAgrementDejaDefini = !string.IsNullOrWhiteSpace(NumeroAgrement);
            MessageIdentite = "Identité enregistrée.";
        }
        catch (AppelApiEchoueException ex)
        {
            MessageIdentite = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageIdentite = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursEnregistrementIdentite = false;
        }
    }

    // ---------- Secteur ----------
    //
    // Fixé une seule fois, à la création de l'établissement (Amorçage) :
    // jamais modifiable depuis Paramètres, affiché en lecture seule.

    private SecteurApi _secteur;
    private string? _logoUrlCharge;

    public bool SecteurEstPublic => _secteur == SecteurApi.Public;
    public string SecteurLibelle => _secteur == SecteurApi.Public ? "Public" : "Privé";

    // ---------- Cycles proposés (parametres.html:143-151, JS :737-753) ----------
    //
    // Interaction locale uniquement (aucun endpoint de désactivation
    // n'existe côté serveur) : pilote l'état activé/désactivé des 3 groupes
    // de niveaux de l'onglet Académique (H2, UC-017). Interface exposée
    // pour H2 : NE PAS renommer ces 3 propriétés une fois posées (brief H1).
    [ObservableProperty]
    public partial bool CyclePrimaireActif { get; set; }

    [ObservableProperty]
    public partial bool CycleCollegeActif { get; set; } = true;

    [ObservableProperty]
    public partial bool CycleLyceeActif { get; set; } = true;

    // ---------- Types d'enseignement actifs ----------
    //
    // Activation réelle et définitive par établissement (GET/POST
    // /api/etablissement-types-enseignement, même patron que
    // EtablissementCycleActif) : une fois activé, un type ne peut plus être
    // désactivé — l'action "Activer" devient un badge une fois faite,
    // jamais une case à décocher.

    [ObservableProperty]
    public partial bool TypeGeneralActif { get; set; }

    [ObservableProperty]
    public partial bool TypeProfessionnelActif { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursActivationTypeEnseignement { get; set; }

    [ObservableProperty]
    public partial string? ErreurTypeEnseignement { get; set; }

    private async Task ChargerTypesEnseignementAsync()
    {
        try
        {
            var actifs = await _serviceTypesEnseignement.ObtenirTypesEnseignementActifsAsync(CancellationToken.None);
            foreach (var actif in actifs)
            {
                if (actif.TypeEnseignement == TypeEnseignementApi.General) TypeGeneralActif = true;
                else TypeProfessionnelActif = true;
            }
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurTypeEnseignement = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurTypeEnseignement = TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    [RelayCommand]
    private Task ActiverTypeGeneralAsync() => ActiverTypeEnseignementAsync(TypeEnseignementApi.General);

    [RelayCommand]
    private Task ActiverTypeProfessionnelAsync() => ActiverTypeEnseignementAsync(TypeEnseignementApi.Professionnel);

    private async Task ActiverTypeEnseignementAsync(TypeEnseignementApi type)
    {
        if (type == TypeEnseignementApi.General && TypeGeneralActif) return;
        if (type == TypeEnseignementApi.Professionnel && TypeProfessionnelActif) return;

        EstEnCoursActivationTypeEnseignement = true;
        ErreurTypeEnseignement = null;
        try
        {
            await _serviceTypesEnseignement.ActiverTypeEnseignementAsync(new ActiverTypeEnseignementApiRequest(type), CancellationToken.None);
            if (type == TypeEnseignementApi.General) TypeGeneralActif = true;
            else TypeProfessionnelActif = true;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurTypeEnseignement = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurTypeEnseignement = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursActivationTypeEnseignement = false;
        }
    }
}
