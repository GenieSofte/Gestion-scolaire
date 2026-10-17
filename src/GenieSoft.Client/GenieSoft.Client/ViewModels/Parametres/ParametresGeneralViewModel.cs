using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Onglet « Identité » de Paramètres (code : « Général ») — informations générales de l'établissement et documents
/// officiels (signataire, fonction). Refonte du 2026-10-14 (RAPPORT.md §93) :
///
/// <list type="bullet">
/// <item>Les décisions DÉFINITIVES (numéro d'agrément, cycles, types d'enseignement) ont quitté ce ViewModel pour
/// <see cref="ParametresStructureViewModel"/> : elles n'obéissent pas à la logique « modifier puis Enregistrer ».</item>
/// <item>Une seule sémantique de sauvegarde ici : tout ce qui est modifiable (logo compris) est MIS EN ATTENTE puis
/// enregistré d'un seul geste, après validation de l'ensemble. Plus aucune action isolée (choisir un logo) qui
/// enregistrerait en cachette les autres champs saisis, ni ne les validerait.</item>
/// <item>La région, auparavant envoyée à <c>null</c> à chaque enregistrement (donc effacée), est conservée et éditable.</item>
/// <item>Si le chargement échoue, le formulaire est verrouillé : enregistrer un formulaire resté vide effacerait les
/// informations existantes.</item>
/// <item>Suivi des modifications : « Enregistrer » ne s'active que s'il y a quelque chose à enregistrer, « Annuler »
/// rétablit l'état enregistré, et l'interface peut avertir avant de quitter avec des modifications en attente.</item>
/// </list>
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

    /// <summary>Limites reprises de <c>Etablissement.ModifierIdentite</c> (Garde.Longueur) : un retour immédiat, avant le domaine.</summary>
    private const int LongueurNom = 200;
    private const int LongueurVille = 100;
    private const int LongueurRegion = 100;
    private const int LongueurEmail = 200;
    private const int LongueurSignataire = 200;
    private const int LongueurFonction = 200;

    /// <summary>Un data URI base64 gonfle la taille d'~33 % et transite par la file de synchro JSON ; 2 Mo d'origine
    /// reste raisonnable pour un logo (le code-behind ramène en plus l'image à 512 px maximum avant d'arriver ici).</summary>
    internal const int TailleLogoMaxOctets = 2 * 1024 * 1024;

    private readonly IEtablissementRepository _serviceEtablissement;

    /// <summary>État enregistré : sert à détecter les modifications en attente et à les annuler.</summary>
    private sealed record EtatEnregistre(string Nom, string Ville, string Region, string Telephone, string Email,
        string Signataire, string Fonction, string? Logo);

    private EtatEnregistre? _enregistre;

    /// <summary>Vrai pendant qu'on applique un état (chargement, annulation) : les « changements de propriété »
    /// qui en résultent ne sont alors ni des saisies de l'utilisateur, ni à valider.</summary>
    private bool _application;

    public ParametresGeneralViewModel(IEtablissementRepository serviceEtablissement)
    {
        _serviceEtablissement = serviceEtablissement;
        _ = ChargerEtablissementAsync();
    }

    // ---------- Champs ----------

    [ObservableProperty]
    public partial string NomEtablissement { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NomEtablissementErreur { get; set; }

    [ObservableProperty]
    public partial string Ville { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? VilleErreur { get; set; }

    [ObservableProperty]
    public partial string Region { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? RegionErreur { get; set; }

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

    partial void OnNomEtablissementChanged(string value) => SurSaisie(nameof(NomEtablissement));

    partial void OnVilleChanged(string value) => SurSaisie(nameof(Ville));

    partial void OnRegionChanged(string value) => SurSaisie(nameof(Region));

    partial void OnTelephoneChanged(string value) => SurSaisie(nameof(Telephone));

    partial void OnEmailChanged(string value) => SurSaisie(nameof(Email));

    partial void OnSignataireChanged(string value) => SurSaisie(nameof(Signataire));

    partial void OnFonctionSignataireChanged(string value) => SurSaisie(nameof(FonctionSignataire));

    // ---------- Chargement ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstFormulaireModifiable))]
    public partial bool EstEnCoursChargementIdentite { get; set; }

    /// <summary>Vrai si l'identité enregistrée n'a pas pu être lue : le formulaire est alors verrouillé (RAPPORT.md §93, F3).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstFormulaireModifiable))]
    public partial bool ChargementEchoue { get; set; }

    [ObservableProperty]
    public partial string? ErreurChargement { get; set; }

    /// <summary>Nom de l'établissement tel qu'il est ENREGISTRÉ (pas la saisie en cours) : alimente le sous-titre de la page.</summary>
    [ObservableProperty]
    public partial string? NomEtablissementEnregistre { get; set; }

    /// <summary>Charge l'identité enregistrée. Appelée à l'ouverture et par « Réessayer ».</summary>
    public async Task ChargerEtablissementAsync()
    {
        EstEnCoursChargementIdentite = true;
        ChargementEchoue = false;
        ErreurChargement = null;

        if (!GardeDroits.AutoriseUnDe(CodesPermission.EtablissementConsulter))
        {
            ChargementEchoue = true;
            ErreurChargement = GardeDroits.MessageRefus("consulter cet écran");
            EstEnCoursChargementIdentite = false;
            return;
        }

        try
        {
            var etablissement = await _serviceEtablissement.ObtenirEtablissementAsync(CancellationToken.None);

            _application = true;
            try
            {
                NomEtablissement = etablissement.Nom;
                Ville = etablissement.Ville ?? string.Empty;
                Region = etablissement.Region ?? string.Empty;
                Telephone = etablissement.Telephone ?? string.Empty;
                Email = etablissement.Email ?? string.Empty;
                Signataire = etablissement.NomSignataire ?? string.Empty;
                FonctionSignataire = etablissement.FonctionSignataire ?? string.Empty;
                LogoUrl = etablissement.LogoUrl;
                EffacerErreursChamps();
            }
            finally
            {
                _application = false;
            }

            _secteur = etablissement.Secteur;
            OnPropertyChanged(nameof(SecteurEstPublic));
            OnPropertyChanged(nameof(SecteurLibelle));

            NomEtablissementEnregistre = etablissement.Nom;
            _enregistre = InstantaneCourant();
        }
        catch (Exception ex)
        {
            ChargementEchoue = true;
            ErreurChargement = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursChargementIdentite = false;
            RecalculerEtat();
        }
    }

    [RelayCommand]
    private Task ReessayerChargementAsync() => ChargerEtablissementAsync();

    // ---------- Droits et état du formulaire ----------

    /// <summary>Vrai si l'utilisateur peut modifier l'identité (permission <c>etablissement.modifier</c>, réservée à l'administrateur).</summary>
    public bool EstAutorise => GardeDroits.Autorise(CodesPermission.EtablissementModifier);

    public bool EstEnLectureSeule => !EstAutorise;

    /// <summary>Vrai si les champs peuvent être modifiés : droits, chargement terminé, et réussi.</summary>
    public bool EstFormulaireModifiable => EstAutorise && !EstEnCoursChargementIdentite && !ChargementEchoue;

    // ---------- Suivi des modifications ----------

    /// <summary>Vrai si la saisie diffère de l'état enregistré (logo compris).</summary>
    [ObservableProperty]
    public partial bool AChangementsNonEnregistres { get; set; }

    private EtatEnregistre InstantaneCourant() => new(
        NomEtablissement.Trim(), Ville.Trim(), Region.Trim(), Telephone.Trim(), Email.Trim(),
        Signataire.Trim(), FonctionSignataire.Trim(), LogoUrl);

    private void RecalculerEtat()
    {
        AChangementsNonEnregistres = _enregistre is not null && InstantaneCourant() != _enregistre;
        OnPropertyChanged(nameof(LogoEnAttente));
        OnPropertyChanged(nameof(EstFormulaireModifiable));
        EnregistrerIdentiteCommand.NotifyCanExecuteChanged();
        AnnulerModificationsCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Appelée à chaque saisie de l'utilisateur : validation immédiate DU champ modifié, suivi des modifications,
    /// et disparition des anciens messages (un « enregistré avec succès » ne doit pas rester affiché après une nouvelle saisie).</summary>
    private void SurSaisie(string champ)
    {
        if (_application)
        {
            return;
        }

        MessageSuccesIdentite = null;
        MessageErreurIdentite = null;
        ValiderChamp(champ);
        RecalculerEtat();
    }

    private void EffacerErreursChamps()
    {
        NomEtablissementErreur = VilleErreur = RegionErreur = TelephoneErreur = EmailErreur = null;
        SignataireErreur = FonctionSignataireErreur = null;
    }

    // ---------- Validation ----------

    /// <summary>Valide UN champ avec un message qui lui est propre.</summary>
    private void ValiderChamp(string champ)
    {
        switch (champ)
        {
            case nameof(NomEtablissement):
                NomEtablissementErreur = string.IsNullOrWhiteSpace(NomEtablissement)
                    ? "Le nom de l'établissement est obligatoire."
                    : NomEtablissement.Trim().Length > LongueurNom
                        ? $"Le nom de l'établissement ne peut pas dépasser {LongueurNom} caractères."
                        : null;
                break;
            case nameof(Ville):
                VilleErreur = Ville.Trim().Length > LongueurVille ? $"La ville ne peut pas dépasser {LongueurVille} caractères." : null;
                break;
            case nameof(Region):
                RegionErreur = Region.Trim().Length > LongueurRegion ? $"La région ne peut pas dépasser {LongueurRegion} caractères." : null;
                break;
            case nameof(Telephone):
                var telephone = Telephone.Trim();
                TelephoneErreur = telephone.Length == 0 ? null
                    : !FormatTelephoneSimple.IsMatch(telephone) ? "Ce numéro de téléphone n'est pas valide (chiffres, espaces, + ( ) - . ; 6 à 30 caractères)."
                    : null;
                break;
            case nameof(Email):
                var email = Email.Trim();
                EmailErreur = email.Length == 0 ? null
                    : email.Length > LongueurEmail ? $"L'adresse email ne peut pas dépasser {LongueurEmail} caractères."
                    : !FormatEmailSimple.IsMatch(email) ? "Cette adresse email n'est pas valide (exemple : contact@ecole.ne)."
                    : null;
                break;
            case nameof(Signataire):
                SignataireErreur = Signataire.Trim().Length > LongueurSignataire ? $"Le nom du signataire ne peut pas dépasser {LongueurSignataire} caractères." : null;
                break;
            case nameof(FonctionSignataire):
                FonctionSignataireErreur = FonctionSignataire.Trim().Length > LongueurFonction ? $"La fonction du signataire ne peut pas dépasser {LongueurFonction} caractères." : null;
                break;
        }
    }

    /// <summary>Valide tous les champs. Renvoie faux si au moins un est en erreur.</summary>
    private bool Valider()
    {
        foreach (var champ in new[]
        {
            nameof(NomEtablissement), nameof(Ville), nameof(Region), nameof(Telephone), nameof(Email),
            nameof(Signataire), nameof(FonctionSignataire),
        })
        {
            ValiderChamp(champ);
        }

        return NomEtablissementErreur is null && VilleErreur is null && RegionErreur is null && TelephoneErreur is null
            && EmailErreur is null && SignataireErreur is null && FonctionSignataireErreur is null;
    }

    // ---------- Enregistrer / Annuler ----------

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EnregistrerIdentiteCommand), nameof(AnnulerModificationsCommand))]
    public partial bool EstEnCoursEnregistrementIdentite { get; set; }

    /// <summary>Non nul uniquement après un enregistrement réussi — jamais en même temps que
    /// <see cref="MessageErreurIdentite"/> ; remis à null dès la saisie suivante.</summary>
    [ObservableProperty]
    public partial string? MessageSuccesIdentite { get; set; }

    [ObservableProperty]
    public partial string? MessageErreurIdentite { get; set; }

    /// <summary>Vrai si la barre d'enregistrement doit dire « vous avez des modifications non enregistrées » (et non un
    /// message de succès ou d'échec, qui prend alors la place du texte).</summary>
    public bool AfficherTexteModificationsEnAttente =>
        AChangementsNonEnregistres && MessageSuccesIdentite is null && MessageErreurIdentite is null;

    partial void OnMessageSuccesIdentiteChanged(string? value) => OnPropertyChanged(nameof(AfficherTexteModificationsEnAttente));

    partial void OnMessageErreurIdentiteChanged(string? value) => OnPropertyChanged(nameof(AfficherTexteModificationsEnAttente));

    partial void OnAChangementsNonEnregistresChanged(bool value) => OnPropertyChanged(nameof(AfficherTexteModificationsEnAttente));

    private bool PeutEnregistrer() => EstFormulaireModifiable && AChangementsNonEnregistres && !EstEnCoursEnregistrementIdentite;

    [RelayCommand(CanExecute = nameof(PeutEnregistrer))]
    private async Task EnregistrerIdentiteAsync()
    {
        MessageSuccesIdentite = null;
        if (!Valider())
        {
            MessageErreurIdentite = "Corrigez les champs signalés en rouge avant d'enregistrer.";
            return;
        }

        EstEnCoursEnregistrementIdentite = true;
        MessageErreurIdentite = null;
        try
        {
            // Le numéro d'agrément n'est plus modifiable ici (il se définit par l'assistant de décisions définitives) :
            // on reprend la valeur RÉELLEMENT enregistrée juste avant d'écrire, pour ne jamais la contredire (elle a pu
            // être définie depuis le chargement de l'écran).
            var courant = await _serviceEtablissement.ObtenirEtablissementAsync(CancellationToken.None);

            var instantane = InstantaneCourant();
            await _serviceEtablissement.ModifierIdentiteAsync(new ModifierIdentiteEtablissementApiRequest(
                instantane.Nom, ValeurOuNull(instantane.Ville), ValeurOuNull(instantane.Region), ValeurOuNull(instantane.Telephone),
                ValeurOuNull(instantane.Email), instantane.Logo, ValeurOuNull(instantane.Signataire), ValeurOuNull(instantane.Fonction),
                courant.NumeroAgrement), CancellationToken.None);

            _enregistre = instantane;
            NomEtablissementEnregistre = instantane.Nom;
            MessageSuccesIdentite = "Les informations de l'établissement ont été enregistrées. Elles seront synchronisées avec le serveur automatiquement.";
        }
        catch (Exception ex)
        {
            MessageErreurIdentite = $"Les informations n'ont pas pu être enregistrées : {Phrase(TraducteurErreurs.VersMessageHumain(ex))} Vos modifications sont conservées à l'écran : vous pouvez réessayer.";
        }
        finally
        {
            EstEnCoursEnregistrementIdentite = false;
            RecalculerEtat();
        }
    }

    private static string? ValeurOuNull(string valeur) => string.IsNullOrWhiteSpace(valeur) ? null : valeur.Trim();

    private static string Phrase(string texte)
    {
        var propre = texte.Trim();
        return propre.EndsWith('.') || propre.EndsWith('!') || propre.EndsWith('?') ? propre : propre + ".";
    }

    private bool PeutAnnuler() => AChangementsNonEnregistres && !EstEnCoursEnregistrementIdentite && EstFormulaireModifiable;

    /// <summary>Rétablit l'état enregistré (champs, logo, erreurs et messages).</summary>
    [RelayCommand(CanExecute = nameof(PeutAnnuler))]
    private void AnnulerModifications()
    {
        if (_enregistre is not { } etat)
        {
            return;
        }

        _application = true;
        try
        {
            NomEtablissement = etat.Nom;
            Ville = etat.Ville;
            Region = etat.Region;
            Telephone = etat.Telephone;
            Email = etat.Email;
            Signataire = etat.Signataire;
            FonctionSignataire = etat.Fonction;
            LogoUrl = etat.Logo;
            ErreurLogo = null;
            EffacerErreursChamps();
        }
        finally
        {
            _application = false;
        }

        MessageSuccesIdentite = null;
        MessageErreurIdentite = null;
        RecalculerEtat();
    }

    // ---------- Logo ----------
    //
    // Stocké comme data URI base64 dans Etablissement.LogoUrl (colonne string déjà existante, déjà synchronisée) : pas de
    // nouvelle table ni de nouvel endpoint, même chemin de persistance que les autres champs d'identité (écriture SQLite
    // locale puis synchro en arrière-plan). Depuis le §93, choisir ou retirer un logo ne fait que le METTRE EN ATTENTE :
    // il est enregistré avec le reste, après validation de l'ensemble du formulaire.

    [ObservableProperty]
    public partial string? LogoUrl { get; set; }

    partial void OnLogoUrlChanged(string? value) => SurSaisie(nameof(LogoUrl));

    /// <summary>Vrai si le logo affiché diffère du logo enregistré (le texte « sera enregistré avec les autres informations » en dépend).</summary>
    public bool LogoEnAttente => _enregistre is not null && LogoUrl != _enregistre.Logo;

    [ObservableProperty]
    public partial string? ErreurLogo { get; set; }

    /// <summary>Reconnaît PNG, JPEG et WEBP d'après les OCTETS du fichier — jamais d'après son nom, qu'un simple
    /// renommage suffit à falsifier. Renvoie null pour tout autre contenu.</summary>
    public static string? DetecterTypeImage(ReadOnlySpan<byte> contenu)
    {
        ReadOnlySpan<byte> png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        if (contenu.Length >= png.Length && contenu[..png.Length].SequenceEqual(png))
        {
            return "image/png";
        }

        if (contenu.Length >= 3 && contenu[0] == 0xFF && contenu[1] == 0xD8 && contenu[2] == 0xFF)
        {
            return "image/jpeg";
        }

        // WEBP : "RIFF" + taille sur 4 octets + "WEBP".
        if (contenu.Length >= 12 && contenu[..4].SequenceEqual("RIFF"u8) && contenu.Slice(8, 4).SequenceEqual("WEBP"u8))
        {
            return "image/webp";
        }

        return null;
    }

    /// <summary>Met le fichier choisi en attente (aperçu immédiat, enregistrement avec le formulaire). Appelée par le
    /// code-behind avec des octets déjà décodés/redimensionnés : ce ViewModel ne reçoit jamais de type Avalonia.</summary>
    public void ChoisirLogo(byte[] contenu)
    {
        ErreurLogo = null;

        if (contenu.Length > TailleLogoMaxOctets)
        {
            ErreurLogo = $"Cette image est trop lourde ({contenu.Length / 1024.0 / 1024.0:0.0} Mo). La taille maximale est de 2 Mo : choisissez une image plus légère.";
            return;
        }

        var type = DetecterTypeImage(contenu);
        if (type is null)
        {
            ErreurLogo = "Ce fichier n'est pas une image PNG, JPG ou WEBP valide. Choisissez une autre image.";
            return;
        }

        LogoUrl = $"data:{type};base64,{Convert.ToBase64String(contenu)}";
    }

    /// <summary>Signale que le fichier choisi n'a pas pu servir de logo (illisible, trop lourd…), sans toucher au logo actuel.</summary>
    public void RejeterLogo(string message) => ErreurLogo = message;

    /// <summary>Met le retrait du logo en attente (enregistré avec le formulaire).</summary>
    [RelayCommand]
    private void RetirerLogo()
    {
        ErreurLogo = null;
        LogoUrl = null;
    }

    // ---------- Secteur ----------
    //
    // Fixé une seule fois, à la création de l'établissement (Amorçage) :
    // jamais modifiable depuis Paramètres, affiché en lecture seule.

    private SecteurApi _secteur;

    public bool SecteurEstPublic => _secteur == SecteurApi.Public;
    public string SecteurLibelle => _secteur == SecteurApi.Public ? "Public" : "Privé";
}
