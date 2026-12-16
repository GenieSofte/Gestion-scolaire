using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>Une des six teintes de la carte scolaire, telle que le sélecteur de l'onglet Identité l'affiche (pastille, nom, choisie ou non).</summary>
public sealed record ChoixTeinteCarte(string Code, string Libelle, string Couleur, bool EstChoisie)
{
    /// <summary>La coche de la pastille choisie : blanche sur une teinte foncée, foncée sur l'or ou une couleur claire du logo.</summary>
    public string Coche => ContrasteCarte.TexteSur(Couleur);
}

/// <summary>
/// Onglet « Identité » de Paramètres (code : « Général ») — informations générales de l'établissement, mentions officielles
/// (en-tête des documents) et documents officiels (signataire, fonction). Refonte du 2026-10-14 (RAPPORT.md §93) :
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
///
/// Référentiel des pays (RAPPORT.md §127.10) : le pays est en lecture seule (fixé par GénieSchool à la création), la région
/// se choisit dans la liste de ce pays, et les mentions officielles — préremplies d'après la fiche du pays — appartiennent
/// à l'école. Quand la région change, la direction régionale proposée suit, sauf si l'école l'a personnalisée.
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
    private readonly IServiceVisuelsOfficiels? _serviceVisuels;

    /// <summary>État enregistré : sert à détecter les modifications en attente et à les annuler.</summary>
    private sealed record EtatEnregistre(string Nom, string Ville, string Region, string Telephone, string Email,
        string Signataire, string Fonction, string? Logo, string IntituleEtat, string DeviseNationale, string MinistereGeneral,
        string MinistereProfessionnel, string DirectionRegionale, string CouleurCarte, bool LogoCarteEnTete);

    private EtatEnregistre? _enregistre;

    /// <summary>Vrai pendant qu'on applique un état (chargement, annulation) : les « changements de propriété »
    /// qui en résultent ne sont alors ni des saisies de l'utilisateur, ni à valider.</summary>
    private bool _application;

    /// <param name="serviceVisuels">Signature et cachet, pour l'aperçu de la carte (§230) ; sans lui, l'aperçu laisse leur zone vide.</param>
    public ParametresGeneralViewModel(IEtablissementRepository serviceEtablissement, IServiceVisuelsOfficiels? serviceVisuels = null)
    {
        _serviceEtablissement = serviceEtablissement;
        _serviceVisuels = serviceVisuels;
        _ = ChargerEtablissementAsync();
        _ = ChargerEspaceAsync();
    }

    // ---------- Champs ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ApercuEcole))]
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

    // ---------- Pays (lecture seule) ----------

    /// <summary>Nom du pays de l'établissement, fixé par GénieSchool à la création (copie de la fiche du référentiel).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PaysLibelle), nameof(APaysAvecRegions), nameof(AideRegion))]
    public partial string? NomPays { get; set; }

    /// <summary>Régions du pays, proposées dans le champ « Région ».</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(APaysAvecRegions), nameof(AideRegion))]
    public partial IReadOnlyList<string> RegionsPays { get; set; } = [];

    /// <summary>Couleurs du drapeau (« #RRGGBB »), pour le filet de l'aperçu.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ADrapeau))]
    public partial IReadOnlyList<string> CouleursDrapeau { get; set; } = [];

    public bool ADrapeau => CouleursDrapeau.Count > 0;

    private string? _libelleDirectionRegionale;

    public string PaysLibelle => string.IsNullOrWhiteSpace(NomPays) ? "Non renseigné" : NomPays;

    public bool APaysAvecRegions => RegionsPays.Count > 0;

    public string AideRegion => APaysAvecRegions
        ? $"Suggestions : les {RegionsPays.Count} régions du pays ({PaysLibelle}) ; une autre valeur reste possible. Elle complète la direction régionale des documents."
        : "Elle complète la direction régionale des documents.";

    // ---------- Mentions officielles (en-tête des documents) ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ApercuIntitule))]
    public partial string IntituleEtat { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? IntituleEtatErreur { get; set; }

    [ObservableProperty]
    public partial string DeviseNationale { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? DeviseNationaleErreur { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ApercuMinistere))]
    public partial string MinistereGeneral { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? MinistereGeneralErreur { get; set; }

    [ObservableProperty]
    public partial string MinistereProfessionnel { get; set; } = string.Empty;

    /// <summary>Travail 8 : seul le ministère du type d'enseignement de l'école est demandé (les deux tant qu'il n'est pas choisi).</summary>
    [ObservableProperty]
    public partial bool MinistereGeneralVisible { get; set; } = true;

    [ObservableProperty]
    public partial bool MinistereProfessionnelVisible { get; set; } = true;

    [ObservableProperty]
    public partial string? MinistereProfessionnelErreur { get; set; }

    [ObservableProperty]
    public partial string DirectionRegionale { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? DirectionRegionaleErreur { get; set; }

    partial void OnIntituleEtatChanged(string value) => SurSaisie(nameof(IntituleEtat));

    partial void OnDeviseNationaleChanged(string value) => SurSaisie(nameof(DeviseNationale));

    partial void OnMinistereGeneralChanged(string value) => SurSaisie(nameof(MinistereGeneral));

    partial void OnMinistereProfessionnelChanged(string value) => SurSaisie(nameof(MinistereProfessionnel));

    partial void OnDirectionRegionaleChanged(string value) => SurSaisie(nameof(DirectionRegionale));

    // ---------- Carte scolaire : onglet Paramètres › Carte scolaire (RAPPORT.md §127.6-B, §208, §230) ----------

    /// <summary>La teinte d'accent de la carte scolaire : une des douze conseillées, une couleur du logo ou une couleur libre « #RRGGBB ». Le texte
    /// du bandeau et l'accent des petits textes s'en déduisent pour rester lisibles (<see cref="ContrasteCarte"/>). Enregistrée avec l'identité.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ChoixTeintes), nameof(CouleursDuLogo), nameof(TeinteCarteLibelle), nameof(AccentCarte),
        nameof(TexteSurAccentCarte), nameof(AccentTexteCarte), nameof(SecondaireCarte), nameof(MessageAjustementCouleur), nameof(EstCouleurParDefaut))]
    public partial string CouleurCarte { get; set; } = CouleursCarteScolaire.Vert;

    /// <summary>Les couleurs franches du logo (§230), en pastilles à côté des douze teintes ; recalculées seulement quand le logo change.</summary>
    public IReadOnlyList<ChoixTeinteCarte> CouleursDuLogo =>
        CouleursLogoCourantes().Select(c => new ChoixTeinteCarte(c, "Couleur du logo", c, c == CouleurCarte)).ToList();

    public string MessageCouleursLogo => LogoUrl is null
        ? "Aucun logo : ajoutez-le dans Identité pour retrouver ici ses couleurs."
        : CouleursLogoCourantes().Count switch
        {
            0 => "Aucune couleur franche dans votre logo : choisissez une couleur conseillée.",
            1 => "1 couleur trouvée dans votre logo.",
            var n => $"{n} couleurs trouvées dans votre logo.",
        };

    private (string? Logo, IReadOnlyList<string>? Couleurs) _couleursLogo;

    private IReadOnlyList<string> CouleursLogoCourantes()
    {
        if (_couleursLogo.Couleurs is null || _couleursLogo.Logo != LogoUrl) _couleursLogo = (LogoUrl, CouleursLogo.Extraire(LogoUrl));
        return _couleursLogo.Couleurs!;
    }

    /// <summary>Le code couleur reste caché derrière « Autre couleur… » : on choisit sans code (§230). Ouvert d'emblée pour une couleur libre.</summary>
    [ObservableProperty]
    public partial bool SaisieCouleurLibreOuverte { get; set; }

    [RelayCommand]
    private void OuvrirSaisieCouleurLibre() => SaisieCouleurLibreOuverte = true;

    public IReadOnlyList<ChoixTeinteCarte> ChoixTeintes =>
        TeintesCarteScolaire.Toutes.Select(t => new ChoixTeinteCarte(t.Code, t.Libelle, t.Couleur, t.Code == CouleurCarte)).ToList();

    public string TeinteCarteLibelle => TeintesCarteScolaire.Depuis(CouleurCarte) is { Libelle: "Personnalisée" } libre
        ? $"Personnalisée ({libre.Couleur})"
        : TeintesCarteScolaire.Depuis(CouleurCarte).Libelle;

    // Aperçu en direct : exactement les couleurs que la carte utilisera.
    public string AccentCarte => TeintesCarteScolaire.Depuis(CouleurCarte).Couleur;
    public string TexteSurAccentCarte => ContrasteCarte.TexteSur(AccentCarte);
    public string AccentTexteCarte => ContrasteCarte.AccentLisible(AccentCarte);
    public string SecondaireCarte => ContrasteCarte.Secondaire(AccentCarte);
    public bool EstCouleurParDefaut => CouleurCarte == CouleursCarteScolaire.ParDefaut;

    public string? MessageAjustementCouleur => ContrasteCarte.EstAjuste(AccentCarte)
        ? "Couleur très claire : les petits textes de la carte utiliseront une version plus foncée pour rester lisibles."
        : null;

    /// <summary>Code couleur saisi à la main (« #C0392B ») : appliqué dès qu'il est complet et valide.</summary>
    [ObservableProperty]
    public partial string CouleurLibre { get; set; } = TeintesCarteScolaire.Toutes[0].Couleur;

    [ObservableProperty]
    public partial string? CouleurLibreErreur { get; set; }

    private bool _synchroCouleurLibre;

    partial void OnCouleurCarteChanged(string value)
    {
        _synchroCouleurLibre = true;
        CouleurLibre = AccentCarte;
        CouleurLibreErreur = null;
        _synchroCouleurLibre = false;
        SurSaisie(nameof(CouleurCarte));
    }

    partial void OnCouleurLibreChanged(string value)
    {
        if (_synchroCouleurLibre) return;
        if (!EstFormulaireModifiable)
        {
            CouleurLibreErreur = EstAutorise
                ? "Les informations de l'école ne sont pas encore chargées : réessayez dans un instant."
                : "Vous n'avez pas le droit de modifier l'identité de l'école. Demandez à un administrateur de le faire.";
            return;
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            CouleurLibreErreur = null;
            return;
        }

        if (CouleursCarteScolaire.Reconnaitre(value) is { } code && code.StartsWith('#'))
        {
            CouleurLibreErreur = null;
            if (!string.Equals(code, AccentCarte, StringComparison.OrdinalIgnoreCase)) CouleurCarte = code;
            return;
        }

        CouleurLibreErreur = "Code couleur incomplet ou invalide : 6 chiffres ou lettres de A à F, par exemple #1F4D3A.";
    }

    /// <summary>Vrai : la carte n'a pas de filigrane. Le logo est toujours en haut à gauche (§230) ; ce champ date du §208, quand le logo allait soit
    /// dans l'en-tête, soit en filigrane : son sens est gardé, donc rien à migrer (faux, par défaut : filigrane). Enregistré avec l'identité.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LogoCarteEnFiligrane))]
    public partial bool LogoCarteEnTete { get; set; }

    public bool LogoCarteEnFiligrane
    {
        get => !LogoCarteEnTete;
        set => LogoCarteEnTete = !value;
    }

    partial void OnLogoCarteEnTeteChanged(bool value) => SurSaisie(nameof(LogoCarteEnTete));

    /// <summary>Revient au vert, avec « Annuler » dans la notification (§230) : la couleur choisie n'est pas perdue sur un clic de trop.</summary>
    [RelayCommand]
    private void RetablirCouleurParDefaut()
    {
        if (!EstFormulaireModifiable || EstCouleurParDefaut) return;

        var avant = CouleurCarte;
        CouleurCarte = CouleursCarteScolaire.ParDefaut;
        ServiceNotifications.Instance.Succes("Couleur par défaut rétablie.", () =>
        {
            if (EstFormulaireModifiable) CouleurCarte = avant;
            return Task.CompletedTask;
        });
    }

    [RelayCommand]
    private void ChoisirTeinte(string? code)
    {
        // Les pastilles proposent les douze teintes et les couleurs du logo ; toute autre couleur passe par CouleurLibre.
        if (!EstFormulaireModifiable || CouleursCarteScolaire.Reconnaitre(code) is not { } reconnue
            || (TeintesCarteScolaire.Toutes.All(t => t.Code != reconnue) && !CouleursLogoCourantes().Contains(reconnue)))
        {
            return;
        }

        CouleurCarte = reconnue;
    }

    /// <summary>« Modifier dans Identité » : le logo et le nom de l'école servent aussi aux bulletins, ils ne se modifient que là (§230).</summary>
    public event Action? IdentiteDemandee;

    [RelayCommand]
    private void ModifierDansIdentite() => IdentiteDemandee?.Invoke();

    // ---------- Aperçu de la carte (§230) ----------

    public IReadOnlyList<string> ElevesApercu => ElevesApercuCarte.Tous;

    /// <summary>L'élève inventé de l'aperçu : élève type, nom très long ou sans photo.</summary>
    [ObservableProperty]
    public partial string EleveApercu { get; set; } = ElevesApercuCarte.Type;

    partial void OnEleveApercuChanged(string value) => ActualiserApercu();

    private EtablissementApiDto? _etablissementCharge;
    private VisuelsCarte? _visuelsCarte;
    private ResultatCarteScolaire? _apercu;

    /// <summary>La carte réelle de l'élève choisi, avec la saisie en cours (couleur, logo, filigrane, mentions), avant même l'enregistrement ; null
    /// tant que l'établissement n'est pas chargé, ou si la carte est refusée (raison dans <see cref="RefusApercu"/>).</summary>
    public DocumentCarteScolaire? CarteApercu => _apercu?.Document;

    public string? RefusApercu => _apercu?.Refus;

    /// <summary>Signature et cachet de l'aperçu : relus à chaque ouverture de l'onglet, car ils se changent dans Identité.</summary>
    public async Task ChargerVisuelsApercuAsync()
    {
        if (_serviceVisuels is null) return;
        try
        {
            _visuelsCarte = PreparationCartesScolaires.Visuels(await _serviceVisuels.ObtenirAsync(CancellationToken.None));
        }
        catch (Exception)
        {
            return; // aperçu seulement : la zone signature et cachet reste telle quelle
        }

        ActualiserApercu();
    }

    private void ActualiserApercu()
    {
        _apercu = _etablissementCharge is not { } etablissement ? null : ConstructeurCarteScolaire.Construire(ElevesApercuCarte.Entree(EleveApercu,
            etablissement with
            {
                Nom = NomEtablissement.Trim(), Ville = ValeurOuNull(Ville), Telephone = ValeurOuNull(Telephone), LogoUrl = LogoUrl,
                NomSignataire = ValeurOuNull(Signataire), FonctionSignataire = ValeurOuNull(FonctionSignataire),
                IntituleEtat = ValeurOuNull(IntituleEtat), DeviseNationale = ValeurOuNull(DeviseNationale),
                MinistereGeneral = ValeurOuNull(MinistereGeneral), MinistereProfessionnel = ValeurOuNull(MinistereProfessionnel),
                DirectionRegionale = ValeurOuNull(DirectionRegionale), CouleurCarte = CouleurCarte, LogoCarteEnTete = LogoCarteEnTete,
            }, _visuelsCarte));
        OnPropertyChanged(nameof(CarteApercu));
        OnPropertyChanged(nameof(RefusApercu));
    }

    /// <summary>La direction régionale proposée suit la région, tant que l'école ne l'a pas personnalisée (vide, ou encore égale
    /// à la proposition faite pour l'ancienne région).</summary>
    partial void OnRegionChanged(string oldValue, string newValue)
    {
        if (_application)
        {
            return;
        }

        var ancienneProposition = Etablissement.ProposerDirectionRegionale(_libelleDirectionRegionale, RegionRetenue(oldValue)) ?? string.Empty;
        if (DirectionRegionale.Trim().Length == 0 || DirectionRegionale.Trim() == ancienneProposition)
        {
            DirectionRegionale = Etablissement.ProposerDirectionRegionale(_libelleDirectionRegionale, RegionRetenue(newValue)) ?? string.Empty;
        }
    }

    // ---------- Aperçu de l'en-tête ----------

    public string ApercuIntitule => string.IsNullOrWhiteSpace(IntituleEtat)
        ? "INTITULÉ DE L'ÉTAT"
        : IntituleEtat.Trim().ToUpper(CultureInfo.GetCultureInfo("fr-FR"));

    public string ApercuMinistere => string.IsNullOrWhiteSpace(MinistereGeneral) ? "Ministère de tutelle" : MinistereGeneral.Trim();

    public string ApercuEcole => string.IsNullOrWhiteSpace(NomEtablissement) ? "Nom de l'établissement" : NomEtablissement.Trim();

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

    /// <summary>Travail 13c : jauge de l'espace des documents de l'école (vert < 75 %, ambre < 90 %, rouge au-delà).</summary>
    [ObservableProperty]
    public partial string? EspaceTexte { get; set; }

    [ObservableProperty]
    public partial double EspacePourcentage { get; set; }

    [ObservableProperty]
    public partial string EspaceNiveau { get; set; } = "ok";

    public static (string Texte, double Pourcentage, string Niveau) DecrireEspace(long utilise, long quota)
    {
        var pct = quota <= 0 ? 0 : Math.Min(100, 100d * utilise / quota);
        var texte = $"{GenieSoft.Domain.Regles.ReglesDocumentEnseignant.TailleLisible(utilise)} utilisés sur {GenieSoft.Domain.Regles.ReglesDocumentEnseignant.TailleLisible(quota)}";
        if (pct >= 90) texte = $"L'espace de votre école est presque plein ({texte}).";
        return (texte, pct, pct >= 90 ? "plein" : pct >= 75 ? "attention" : "ok");
    }

    private async Task ChargerEspaceAsync()
    {
        try
        {
            if (Composition.ConteneurApplication.Fournisseur.GetService(typeof(IDocumentEnseignantRepository)) is not IDocumentEnseignantRepository documents) return;
            if (await documents.ObtenirEspaceAsync(CancellationToken.None) is not { } e) return;
            (EspaceTexte, EspacePourcentage, EspaceNiveau) = DecrireEspace(e.Utilise, e.Quota);
        }
        catch (Exception)
        {
            // Jauge seulement informative : hors ligne, elle reste masquée.
        }
    }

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
                NomPays = etablissement.NomPays;
                RegionsPays = etablissement.RegionsPays ?? [];
                CouleursDrapeau = (etablissement.CouleursDrapeau ?? string.Empty)
                    .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                _libelleDirectionRegionale = etablissement.LibelleDirectionRegionalePays;

                NomEtablissement = etablissement.Nom;
                Ville = etablissement.Ville ?? string.Empty;
                Region = etablissement.Region ?? string.Empty;
                Telephone = etablissement.Telephone ?? string.Empty;
                Email = etablissement.Email ?? string.Empty;
                Signataire = etablissement.NomSignataire ?? string.Empty;
                FonctionSignataire = etablissement.FonctionSignataire ?? string.Empty;
                LogoUrl = etablissement.LogoUrl;
                IntituleEtat = etablissement.IntituleEtat ?? string.Empty;
                DeviseNationale = etablissement.DeviseNationale ?? string.Empty;
                MinistereGeneral = etablissement.MinistereGeneral ?? string.Empty;
                MinistereProfessionnel = etablissement.MinistereProfessionnel ?? string.Empty;
                var profil = await ProfilEnseignement.LireAsync();
                MinistereGeneralVisible = ProfilEnseignement.Concerne(profil, TypeEnseignementApi.General);
                MinistereProfessionnelVisible = ProfilEnseignement.Concerne(profil, TypeEnseignementApi.Professionnel);
                DirectionRegionale = etablissement.DirectionRegionale ?? string.Empty;
                CouleurCarte = TeintesCarteScolaire.Depuis(etablissement.CouleurCarte).Code;
                LogoCarteEnTete = etablissement.LogoCarteEnTete;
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
            _etablissementCharge = etablissement;
            SaisieCouleurLibreOuverte = TeintesCarteScolaire.Toutes.All(t => t.Code != CouleurCarte) && !CouleursLogoCourantes().Contains(CouleurCarte);
            await ChargerVisuelsApercuAsync();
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
        Signataire.Trim(), FonctionSignataire.Trim(), LogoUrl, IntituleEtat.Trim(), DeviseNationale.Trim(), MinistereGeneral.Trim(),
        MinistereProfessionnel.Trim(), DirectionRegionale.Trim(), CouleurCarte, LogoCarteEnTete);

    private void RecalculerEtat()
    {
        AChangementsNonEnregistres = _enregistre is not null && InstantaneCourant() != _enregistre;
        ActualiserApercu();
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
        IntituleEtatErreur = DeviseNationaleErreur = MinistereGeneralErreur = MinistereProfessionnelErreur = DirectionRegionaleErreur = null;
    }

    // ---------- Validation ----------

    /// <summary>La région saisie, rognée, avec l'orthographe de la liste du pays quand elle y figure (la liste n'est qu'une
    /// suggestion, RAPPORT.md §127.10) ; null si elle est vide.</summary>
    private string? RegionRetenue(string? region)
    {
        var saisie = (region ?? string.Empty).Trim();
        if (saisie.Length == 0)
        {
            return null;
        }

        return RegionsPays.FirstOrDefault(r => string.Equals(r, saisie, StringComparison.CurrentCultureIgnoreCase)) ?? saisie;
    }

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
            case nameof(IntituleEtat):
                IntituleEtatErreur = string.IsNullOrWhiteSpace(IntituleEtat)
                    ? "L'intitulé de l'État est obligatoire (ex. « République du Niger ») : il ouvre l'en-tête des documents officiels."
                    : IntituleEtat.Trim().Length > Pays.LongueurIntituleEtat
                        ? $"L'intitulé de l'État ne peut pas dépasser {Pays.LongueurIntituleEtat} caractères."
                        : null;
                break;
            case nameof(DeviseNationale):
                DeviseNationaleErreur = DeviseNationale.Trim().Length > Pays.LongueurDeviseNationale
                    ? $"La devise nationale ne peut pas dépasser {Pays.LongueurDeviseNationale} caractères." : null;
                break;
            case nameof(MinistereGeneral):
                MinistereGeneralErreur = MinistereGeneral.Trim().Length > Pays.LongueurMinistere
                    ? $"Le ministère de l'enseignement général ne peut pas dépasser {Pays.LongueurMinistere} caractères." : null;
                break;
            case nameof(MinistereProfessionnel):
                MinistereProfessionnelErreur = MinistereProfessionnel.Trim().Length > Pays.LongueurMinistere
                    ? $"Le ministère de l'enseignement professionnel ne peut pas dépasser {Pays.LongueurMinistere} caractères." : null;
                break;
            case nameof(DirectionRegionale):
                DirectionRegionaleErreur = DirectionRegionale.Trim().Length > Etablissement.LongueurDirectionRegionale
                    ? $"La direction régionale ne peut pas dépasser {Etablissement.LongueurDirectionRegionale} caractères." : null;
                break;
        }
    }

    /// <summary>Valide tous les champs. Renvoie faux si au moins un est en erreur.</summary>
    private bool Valider()
    {
        foreach (var champ in new[]
        {
            nameof(NomEtablissement), nameof(Ville), nameof(Region), nameof(Telephone), nameof(Email),
            nameof(Signataire), nameof(FonctionSignataire), nameof(IntituleEtat), nameof(DeviseNationale),
            nameof(MinistereGeneral), nameof(MinistereProfessionnel), nameof(DirectionRegionale),
        })
        {
            ValiderChamp(champ);
        }

        return NomEtablissementErreur is null && VilleErreur is null && RegionErreur is null && TelephoneErreur is null
            && EmailErreur is null && SignataireErreur is null && FonctionSignataireErreur is null && IntituleEtatErreur is null
            && DeviseNationaleErreur is null && MinistereGeneralErreur is null && MinistereProfessionnelErreur is null
            && DirectionRegionaleErreur is null;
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

    partial void OnMessageSuccesIdentiteChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); OnPropertyChanged(nameof(AfficherTexteModificationsEnAttente)); }

    private bool _erreurIdentiteReessayable;

    partial void OnMessageErreurIdentiteChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Echec(value, _erreurIdentiteReessayable ? () => EnregistrerIdentiteCommand.ExecuteAsync(null) : null); OnPropertyChanged(nameof(AfficherTexteModificationsEnAttente)); }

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

            var instantane = InstantaneCourant() with { Region = RegionRetenue(Region) ?? string.Empty };
            await _serviceEtablissement.ModifierIdentiteAsync(new ModifierIdentiteEtablissementApiRequest(
                instantane.Nom, ValeurOuNull(instantane.Ville), ValeurOuNull(instantane.Region), ValeurOuNull(instantane.Telephone),
                ValeurOuNull(instantane.Email), instantane.Logo, ValeurOuNull(instantane.Signataire), ValeurOuNull(instantane.Fonction),
                courant.NumeroAgrement,
                new MentionsOfficiellesApi(instantane.IntituleEtat, ValeurOuNull(instantane.DeviseNationale),
                    ValeurOuNull(instantane.MinistereGeneral), ValeurOuNull(instantane.MinistereProfessionnel),
                    ValeurOuNull(instantane.DirectionRegionale)), instantane.CouleurCarte, instantane.LogoCarteEnTete), CancellationToken.None);

            _application = true;
            try
            {
                Region = instantane.Region;
            }
            finally
            {
                _application = false;
            }

            // Seuls la couleur ou le filigrane ont changé : l'enregistrement part de l'onglet Carte scolaire (§230).
            var carteSeule = _enregistre is { } avant
                && instantane with { CouleurCarte = avant.CouleurCarte, LogoCarteEnTete = avant.LogoCarteEnTete } == avant;
            _enregistre = instantane;
            NomEtablissementEnregistre = instantane.Nom;
            MessageSuccesIdentite = carteSeule
                ? "Carte scolaire enregistrée. Les prochaines cartes auront ce style."
                : "Les informations de l'établissement ont été enregistrées. Elles seront synchronisées avec le serveur automatiquement.";
        }
        catch (Exception ex)
        {
            _erreurIdentiteReessayable = true; // mise à jour : la refaire réécrit les mêmes valeurs
            MessageErreurIdentite = $"Les informations n'ont pas pu être enregistrées : {Phrase(TraducteurErreurs.VersMessageHumain(ex))} Vos modifications sont conservées à l'écran : vous pouvez réessayer.";
            _erreurIdentiteReessayable = false;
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
            IntituleEtat = etat.IntituleEtat;
            DeviseNationale = etat.DeviseNationale;
            MinistereGeneral = etat.MinistereGeneral;
            MinistereProfessionnel = etat.MinistereProfessionnel;
            DirectionRegionale = etat.DirectionRegionale;
            CouleurCarte = etat.CouleurCarte;
            LogoCarteEnTete = etat.LogoCarteEnTete;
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
    [NotifyPropertyChangedFor(nameof(CouleursDuLogo), nameof(MessageCouleursLogo))]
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
