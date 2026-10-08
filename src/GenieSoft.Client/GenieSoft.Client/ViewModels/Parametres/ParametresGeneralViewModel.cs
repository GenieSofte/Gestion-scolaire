using System;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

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
    /// <summary>Même format simple que les autres formulaires du client
    /// (ex. UtilisateursNouveauViewModel.FormatEmailSimple) : pas de
    /// validation RFC complète, juste de quoi repérer une saisie clairement
    /// invalide avant l'appel réseau/domaine.</summary>
    private static readonly Regex FormatEmailSimple = new(@"^\S+@\S+\.\S+$", RegexOptions.Compiled);

    /// <summary>Même patron que StageViewModel.FormatTelephoneSimple.</summary>
    private static readonly Regex FormatTelephoneSimple = new(@"^[0-9+()\-.\s]{6,30}$", RegexOptions.Compiled);

    private readonly IEtablissementRepository _serviceEtablissement;
    private readonly IEtablissementTypeEnseignementRepository _serviceTypesEnseignement;
    private readonly IEtablissementCycleActifRepository _serviceCyclesActifs;

    public ParametresGeneralViewModel(
        IEtablissementRepository serviceEtablissement, IEtablissementTypeEnseignementRepository serviceTypesEnseignement,
        IEtablissementCycleActifRepository serviceCyclesActifs)
    {
        _serviceEtablissement = serviceEtablissement;
        _serviceTypesEnseignement = serviceTypesEnseignement;
        _serviceCyclesActifs = serviceCyclesActifs;

        _ = ChargerEtablissementAsync();
        _ = ChargerTypesEnseignementAsync();
        _ = ChargerCyclesActifsAsync();
    }

    // ---------- Identité de l'établissement (parametres.html:96-153) ----------
    //
    // Revue complète du 2026-10-08 (RAPPORT.md §73, retour utilisateur) :
    // logo réellement fonctionnel (sélection/validation/aperçu/retrait, voir
    // DefinirLogoAsync/RetirerLogoAsync plus bas — l'ancien bouton "Choisir
    // un logo" était posé sans Command ni OpenFileDialog), validation de
    // rigueur sur chaque champ (voir Valider()), et messages de succès/échec
    // désormais distincts et visuellement différenciés (MessageSuccesIdentite/
    // MessageErreurIdentite, même convention que SuccessBrush/DangerBrush
    // déjà utilisée ailleurs dans ce fichier pour ErreurTypeEnseignement).

    [ObservableProperty]
    public partial string NumeroAgrement { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NumeroAgrementErreur { get; set; }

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
    public partial string? NomEtablissementErreur { get; set; }

    [ObservableProperty]
    public partial string Ville { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? VilleErreur { get; set; }

    [ObservableProperty]
    public partial string Telephone { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? TelephoneErreur { get; set; }

    [ObservableProperty]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? EmailErreur { get; set; }

    [ObservableProperty]
    public partial string Signataire { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? SignataireErreur { get; set; }

    [ObservableProperty]
    public partial string FonctionSignataire { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? FonctionSignataireErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursChargementIdentite { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursEnregistrementIdentite { get; set; }

    /// <summary>Non nul uniquement après un enregistrement réussi — jamais en
    /// même temps que <see cref="MessageErreurIdentite"/> (les deux sont remis
    /// à null au début de chaque tentative).</summary>
    [ObservableProperty]
    public partial string? MessageSuccesIdentite { get; set; }

    [ObservableProperty]
    public partial string? MessageErreurIdentite { get; set; }

    // ---------- Logo (RAPPORT.md §73) ----------
    //
    // Stocké comme data URI base64 directement dans Etablissement.LogoUrl
    // (colonne string déjà existante, déjà synchronisée génériquement) :
    // pas de nouvelle table/entité, pas de nouvel endpoint HTTP dédié — le
    // fichier suit exactement le même chemin de persistance que les autres
    // champs d'identité (ModifierIdentiteAsync), cohérent avec le mode
    // hors-ligne (écriture SQLite locale immédiate, synchro en arrière-plan
    // via l'outbox). Limite volontairement plus stricte que les "5 Mo"
    // historiques (jamais appliqués, le bouton était inerte) : un data URI
    // gonfle la taille d'~33% et transite via la file de synchro JSON,
    // 2 Mo d'origine reste raisonnable pour un logo d'établissement.
    private const int TailleLogoMaxOctets = 2 * 1024 * 1024;

    [ObservableProperty]
    public partial string? LogoUrl { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursTeleversementLogo { get; set; }

    [ObservableProperty]
    public partial string? ErreurLogo { get; set; }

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
            LogoUrl = etablissement.LogoUrl;

            _secteur = etablissement.Secteur;
            OnPropertyChanged(nameof(SecteurEstPublic));
            OnPropertyChanged(nameof(SecteurLibelle));
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreurIdentite = ex.Message;
        }
        catch (Exception ex)
        {
            MessageErreurIdentite = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursChargementIdentite = false;
        }
    }

    /// <summary>Valide chaque champ avec un message dédié (RAPPORT.md §73) —
    /// obligation/longueur côté domaine (<see cref="GenieSoft.Domain.Common.Garde"/>)
    /// reproduite ici pour un retour immédiat, format email/téléphone propre
    /// à cet écran (même regex que StageViewModel/UtilisateursNouveauViewModel).
    /// Renvoie faux si au moins un champ est en erreur.</summary>
    private bool Valider()
    {
        NomEtablissementErreur = string.IsNullOrWhiteSpace(NomEtablissement)
            ? "Le nom de l'établissement est obligatoire."
            : NomEtablissement.Trim().Length > 200
                ? "Le nom de l'établissement ne peut pas dépasser 200 caractères."
                : null;

        VilleErreur = Ville.Trim().Length > 100 ? "La ville ne peut pas dépasser 100 caractères." : null;

        var telephone = Telephone.Trim();
        TelephoneErreur = telephone.Length == 0 ? null
            : !FormatTelephoneSimple.IsMatch(telephone) ? "Ce numéro de téléphone n'est pas valide."
            : null;

        var email = Email.Trim();
        EmailErreur = email.Length == 0 ? null
            : email.Length > 200 ? "L'adresse email ne peut pas dépasser 200 caractères."
            : !FormatEmailSimple.IsMatch(email) ? "Cette adresse email n'est pas valide."
            : null;

        SignataireErreur = Signataire.Trim().Length > 200 ? "Le nom du signataire ne peut pas dépasser 200 caractères." : null;
        FonctionSignataireErreur = FonctionSignataire.Trim().Length > 200 ? "La fonction du signataire ne peut pas dépasser 200 caractères." : null;
        NumeroAgrementErreur = NumeroAgrement.Trim().Length > 100 ? "Le numéro d'agrément ne peut pas dépasser 100 caractères." : null;

        return NomEtablissementErreur is null && VilleErreur is null && TelephoneErreur is null
            && EmailErreur is null && SignataireErreur is null && FonctionSignataireErreur is null && NumeroAgrementErreur is null;
    }

    private ModifierIdentiteEtablissementApiRequest ConstruireRequeteIdentite(string? logoUrl) => new(
        NomEtablissement.Trim(), ValeurOuNull(Ville), null, ValeurOuNull(Telephone), ValeurOuNull(Email),
        logoUrl, ValeurOuNull(Signataire), ValeurOuNull(FonctionSignataire), ValeurOuNull(NumeroAgrement));

    private static string? ValeurOuNull(string valeur) => string.IsNullOrWhiteSpace(valeur) ? null : valeur.Trim();

    [RelayCommand]
    private async Task EnregistrerIdentiteAsync()
    {
        MessageSuccesIdentite = null;
        if (!Valider())
        {
            MessageErreurIdentite = "Corrigez les champs en rouge avant d'enregistrer.";
            return;
        }

        EstEnCoursEnregistrementIdentite = true;
        MessageErreurIdentite = null;
        try
        {
            await _serviceEtablissement.ModifierIdentiteAsync(ConstruireRequeteIdentite(LogoUrl), CancellationToken.None);
            NumeroAgrementDejaDefini = !string.IsNullOrWhiteSpace(NumeroAgrement);
            MessageSuccesIdentite = "Identité enregistrée avec succès.";
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreurIdentite = ex.Message;
        }
        catch (DomainException ex)
        {
            MessageErreurIdentite = ex.Message;
        }
        catch (Exception ex)
        {
            MessageErreurIdentite = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursEnregistrementIdentite = false;
        }
    }

    /// <summary>Appelée par le code-behind après sélection d'un fichier via le
    /// sélecteur système (Avalonia.Platform.Storage, dépendance de plateforme
    /// — même séparation que EnseignantsFicheView/DeposerDocumentAsync) :
    /// cette méthode ne reçoit que des octets bruts, jamais de type Avalonia.
    /// Enregistre immédiatement (pas d'étape "Enregistrer" séparée pour le
    /// logo, même comportement que le dépôt de documents enseignant).</summary>
    public async Task DefinirLogoAsync(byte[] contenu, string typeContenu)
    {
        ErreurLogo = null;
        if (contenu.Length > TailleLogoMaxOctets)
        {
            ErreurLogo = "L'image dépasse la taille maximale autorisée de 2 Mo.";
            return;
        }

        if (typeContenu is not ("image/png" or "image/jpeg" or "image/webp"))
        {
            ErreurLogo = "Seuls les formats PNG, JPG et WEBP sont acceptés.";
            return;
        }

        EstEnCoursTeleversementLogo = true;
        try
        {
            var dataUrl = $"data:{typeContenu};base64,{Convert.ToBase64String(contenu)}";
            await _serviceEtablissement.ModifierIdentiteAsync(ConstruireRequeteIdentite(dataUrl), CancellationToken.None);
            LogoUrl = dataUrl;
            MessageSuccesIdentite = "Logo mis à jour.";
            MessageErreurIdentite = null;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurLogo = ex.Message;
        }
        catch (DomainException ex)
        {
            ErreurLogo = ex.Message;
        }
        catch (Exception ex)
        {
            ErreurLogo = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursTeleversementLogo = false;
        }
    }

    [RelayCommand]
    private async Task RetirerLogoAsync()
    {
        if (LogoUrl is null) return;

        EstEnCoursTeleversementLogo = true;
        ErreurLogo = null;
        try
        {
            await _serviceEtablissement.ModifierIdentiteAsync(ConstruireRequeteIdentite(null), CancellationToken.None);
            LogoUrl = null;
            MessageSuccesIdentite = "Logo retiré.";
            MessageErreurIdentite = null;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurLogo = ex.Message;
        }
        catch (DomainException ex)
        {
            ErreurLogo = ex.Message;
        }
        catch (Exception ex)
        {
            ErreurLogo = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursTeleversementLogo = false;
        }
    }

    // ---------- Secteur ----------
    //
    // Fixé une seule fois, à la création de l'établissement (Amorçage) :
    // jamais modifiable depuis Paramètres, affiché en lecture seule.

    private SecteurApi _secteur;

    public bool SecteurEstPublic => _secteur == SecteurApi.Public;
    public string SecteurLibelle => _secteur == SecteurApi.Public ? "Public" : "Privé";

    // ---------- Cycles proposés ----------
    //
    // Réécrit le 2026-10-08 (RAPPORT.md §73, retour utilisateur) : les 3
    // cases locales d'origine (CyclePrimaireActif/CycleCollegeActif/
    // CycleLyceeActif, jamais chargées ni envoyées nulle part) sont
    // remplacées par un branchement réel sur IEtablissementCycleActifRepository
    // — entité EtablissementCycleActif déjà entièrement câblée (Api, SQLite
    // local, synchro générique) mais jamais reliée à un écran jusqu'ici.
    // Même patron qu'Types d'enseignement actifs juste en dessous :
    // activation réelle et définitive (aucun endpoint de désactivation),
    // la case devient grisée une fois cochée. "Jardin d'enfants" (nouveau
    // Cycle.Prescolaire) ajouté au même chantier, affiché en premier dans
    // la liste même s'il est en DERNIÈRE position dans l'enum (jamais
    // d'insertion au milieu d'un enum sérialisé en entier — voir
    // CycleApi/ServiceClasses.cs) : l'ordre visuel et l'ordre de stockage
    // sont volontairement indépendants.

    [ObservableProperty]
    public partial bool CyclePrescolaireActif { get; set; }

    [ObservableProperty]
    public partial bool CyclePrimaireActif { get; set; }

    [ObservableProperty]
    public partial bool CycleCollegeActif { get; set; }

    [ObservableProperty]
    public partial bool CycleLyceeActif { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursActivationCycle { get; set; }

    [ObservableProperty]
    public partial string? ErreurCycle { get; set; }

    private async Task ChargerCyclesActifsAsync()
    {
        try
        {
            var actifs = await _serviceCyclesActifs.ObtenirCyclesActifsAsync(CancellationToken.None);
            foreach (var actif in actifs)
            {
                DefinirCycleActif(actif.Cycle);
            }
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurCycle = ex.Message;
        }
        catch (Exception ex)
        {
            ErreurCycle = TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    [RelayCommand]
    private Task ActiverCyclePrescolaireAsync() => ActiverCycleAsync(CycleApi.Prescolaire);

    [RelayCommand]
    private Task ActiverCyclePrimaireAsync() => ActiverCycleAsync(CycleApi.Primaire);

    [RelayCommand]
    private Task ActiverCycleCollegeAsync() => ActiverCycleAsync(CycleApi.College);

    [RelayCommand]
    private Task ActiverCycleLyceeAsync() => ActiverCycleAsync(CycleApi.Lycee);

    private async Task ActiverCycleAsync(CycleApi cycle)
    {
        if (EstCycleActif(cycle)) return;

        EstEnCoursActivationCycle = true;
        ErreurCycle = null;
        try
        {
            await _serviceCyclesActifs.ActiverCycleAsync(new ActiverCycleApiRequest(cycle), CancellationToken.None);
            DefinirCycleActif(cycle);
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurCycle = ex.Message;
        }
        catch (Exception ex)
        {
            ErreurCycle = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursActivationCycle = false;
        }
    }

    private bool EstCycleActif(CycleApi cycle) => cycle switch
    {
        CycleApi.Prescolaire => CyclePrescolaireActif,
        CycleApi.Primaire => CyclePrimaireActif,
        CycleApi.College => CycleCollegeActif,
        CycleApi.Lycee => CycleLyceeActif,
        _ => false,
    };

    private void DefinirCycleActif(CycleApi cycle)
    {
        switch (cycle)
        {
            case CycleApi.Prescolaire: CyclePrescolaireActif = true; break;
            case CycleApi.Primaire: CyclePrimaireActif = true; break;
            case CycleApi.College: CycleCollegeActif = true; break;
            case CycleApi.Lycee: CycleLyceeActif = true; break;
        }
    }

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
        catch (Exception ex)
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
        catch (Exception ex)
        {
            ErreurTypeEnseignement = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursActivationTypeEnseignement = false;
        }
    }
}
