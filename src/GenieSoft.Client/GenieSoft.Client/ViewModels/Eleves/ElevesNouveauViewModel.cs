using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Eleves;

/// <summary>
/// Alimente ElevesNouveauView : le formulaire d'inscription d'un nouvel
/// élève, appelant réellement POST /api/eleves — fusion du câblage Api de
/// l'ami avec la fidélité de transcription d'origine (eleves-nouveau.html,
/// 408 lignes).
///
/// Revue d'équipe du 2026-10-01 (RAPPORT.md §39) qui rend dynamiques les
/// derniers éléments statiques de cet écran :
/// - Photo : réellement capturée et stockée localement (IServicePhotoEleve,
///   jamais en base — seul le NOM de fichier l'est, voir Eleve.PhotoNomFichier).
///   Le FICHIER ne quitte pas cet appareil tant que la synchronisation de
///   fichiers n'existe pas ; le nom, lui, se synchronise comme un champ
///   scalaire ordinaire (mécanisme générique, aucune modification requise).
/// - Lieu de naissance / Établissement précédent : réellement envoyés et
///   persistés désormais (ils ne l'étaient pas avant cette revue).
/// - Régime : RETIRÉ (décision d'équipe) — aucun module ne le consomme
///   nulle part dans la base de code (ni Finances, ni aucun autre), le
///   garder aurait menti à l'utilisateur sur ce qui est vraiment enregistré.
/// - Tuteur principal : désormais réellement orchestré (POST /api/tuteurs
///   puis POST /api/eleves-tuteurs), même patron que AjouterTuteurViewModel
///   (Nom complet scindé en Prénom/Nom, Email retiré — TuteurDto ne porte
///   aucun champ Email côté backend —, Responsable du paiement/Contact
///   d'urgence ajoutés). Bloc entièrement optionnel : vide, aucun tuteur
///   n'est créé ; rempli, Prénom/Nom/Téléphone deviennent obligatoires.
/// - "Annuler" et le maillon "Élèves" du fil d'Ariane ramènent réellement à
///   la liste (IDemandeNavigation, même contrat que le reste du projet).
///
/// Recommandation d'équipe du 2026-10-02 (fusion partielle avec l'écran
/// "Nouvelle inscription") : un bloc "Classe" optionnel a été ajouté
/// ci-dessous. Rempli, il déclenche POST /api/inscriptions (TypeInscription
/// = Nouvelle) juste après la création de l'élève — même patron que le bloc
/// Tuteur (appel chaîné, non bloquant pour le reste si lui-même échoue).
/// L'écran "Nouvelle inscription" reste nécessaire et n'est PAS retiré : il
/// sert aux réinscriptions et transferts d'élèves déjà existants, deux cas
/// que cette création ne couvre pas.
///
/// Revue sécurité/rigueur d'équipe du 2026-10-02 (RAPPORT.md §39.13) :
/// - Validation vivante : chaque champ se revalide à son propre changement
///   (pas seulement au clic sur "Inscrire l'élève"), et reprend les bornes
///   réelles du Domaine (<see cref="GenieSoft.Domain.Entities.Eleve"/>,
///   <see cref="GenieSoft.Domain.Entities.Tuteur"/>) plutôt qu'une simple
///   vérification de présence — un dépassement de longueur est maintenant
///   signalé avant l'aller-retour serveur, pas après.
/// - Matricule : facultatif en numérotation manuelle (RAPPORT.md §221) ; un matricule déjà attribué est BLOQUANT (§136) :
///   la base exige un matricule unique par établissement, un doublon
///   accepté ici échouait plus tard, à la synchronisation. Le service local
///   le revérifie avant d'écrire.
/// - Date de naissance : bornée à [aujourd'hui − 100 ans, aujourd'hui].
/// - Le bloc Tuteur est désormais aussi "rempli" dès qu'une seule case
///   (Responsable du paiement / Contact d'urgence) est cochée — avant
///   cette revue, cocher l'une d'elles sans remplir Prénom/Nom/Téléphone
///   était silencieusement ignoré à l'envoi.
/// - Tout le formulaire se verrouille pendant l'envoi (IsEnabled des
///   sections, pas seulement les boutons) : plus aucune saisie possible
///   tant qu'une requête est en vol.
///
/// Revue d'équipe du 2026-10-02 (RAPPORT.md §39.15) : messages de succès/
/// échec personnalisés — "Élève inscrit avec succès." ne nommait jamais
/// qui, et un échec avant même la création (matricule déjà pris, etc.)
/// perdait ce contexte encore plus (juste ex.Message). Prénom/Nom sont
/// capturés AVANT la remise à zéro des champs pour nommer l'élève dans les
/// deux cas.
/// </summary>
public partial class ElevesNouveauViewModel : ViewModelBase, IDemandeNavigation
{
    /// <summary>Format tolérant (chiffres, espaces, "+", parenthèses, tirets,
    /// 6 à 20 caractères — même borne que Tuteur.TelephonePrincipal côté
    /// backend) : rejette un texte manifestement non numérique, sans imposer
    /// une forme précise (indicatifs internationaux variables).</summary>
    private static readonly Regex FormatTelephone = new(@"^[0-9+()\s.-]{6,20}$", RegexOptions.Compiled);

    private readonly IEleveRepository _serviceEleves;
    private readonly IStatutEleveRepository _serviceStatutsEleves;
    private readonly ITuteurRepository _serviceTuteurs;
    private readonly IEleveTuteurRepository _serviceElevesTuteurs;
    private readonly IClasseRepository _serviceClasses;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IServicePhotoEleve _servicePhoto;
    private readonly IServiceMatricules? _serviceMatricules;

    /// <summary>Matricules déjà en base (sans espaces autour, casse ignorée) et l'élève qui le porte, chargés une fois au démarrage de
    /// l'écran : alimente l'erreur de <see cref="MatriculeErreur"/>. Le service local le revérifie avant d'écrire.</summary>
    private readonly Dictionary<string, string> _matriculesExistants = new(StringComparer.OrdinalIgnoreCase);

    public event EventHandler<string>? NavigationDemandee;

    /// <summary>Fil d'Ariane (eleves-nouveau.html:78-82).</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Élèves", false),
        new("Nouvel élève", true),
    ];

    public ObservableCollection<StatutEleveApiDto> StatutsDisponibles { get; } = [];
    public ObservableCollection<ClasseApiDto> ClassesDisponibles { get; } = [];

    /// <summary>Travail 23 : dit pourquoi la liste des classes est vide ; sinon rappelle que la classe est facultative.</summary>
    public string AideClasse => ListeEnCascade.MessageAucuneClasse(ClassesDisponibles.Count) ?? "Facultatif — peut être ajoutée plus tard depuis « Nouvelle inscription ».";

    [ObservableProperty]
    public partial bool EstChargementStatuts { get; set; } = true;

    [ObservableProperty]
    public partial bool EstEnvoiEnCours { get; set; }

    // ---------- Photo (eleves-nouveau.html:92-99) ----------

    /// <summary>Plus utilisé pour les nouvelles photos (RAPPORT.md §127.6, lot 5 : la photo est dans la base) ; reste null.</summary>
    [ObservableProperty]
    public partial string? PhotoNomFichier { get; set; }

    /// <summary>La photo normalisée, enregistrée dans la base juste après la création de l'élève.</summary>
    private byte[]? _photoEnAttente;

    /// <summary>Aperçu de la photo en attente (data URI, CheminFichierEnBitmapConverter).</summary>
    [ObservableProperty]
    public partial string? PhotoCheminApercu { get; set; }

    [ObservableProperty]
    public partial string? PhotoErreur { get; set; }

    // ---------- Identité (eleves-nouveau.html:91-154) ----------

    /// <summary>Généré automatiquement côté Api dans la maquette d'origine —
    /// en réalité, POST /api/eleves exige un matricule fourni par
    /// l'appelant (voir CreerEleveApiRequest.NumeroMatricule).</summary>
    [ObservableProperty]
    public partial string Matricule { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? MatriculeErreur { get; set; }

    /// <summary>Numérotation automatique (RAPPORT.md §139) : le champ est masqué, le matricule est attribué à l'enregistrement.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstMatriculeManuel), nameof(AideMatricule))]
    public partial bool EstMatriculeAutomatique { get; set; }

    public bool EstMatriculeManuel => !EstMatriculeAutomatique;

    /// <summary>§221 : le matricule est facultatif en numérotation manuelle.</summary>
    public string? AideMatricule => EstMatriculeManuel ? "Facultatif. Laissez vide si l'élève n'a pas encore de matricule : vous pourrez l'ajouter plus tard." : null;

    /// <summary>« Attribué à l'enregistrement : UDO-2026-0042. » ; ou ce qui empêche de l'attribuer.</summary>
    [ObservableProperty]
    public partial string? MatriculeAutomatiqueTexte { get; set; }

    [ObservableProperty]
    public partial string Prenom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? PrenomErreur { get; set; }

    [ObservableProperty]
    public partial string Nom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateNaissance { get; set; }

    [ObservableProperty]
    public partial string? DateNaissanceErreur { get; set; }

    /// <summary>Réellement envoyé et persisté depuis la revue du 2026-10-01
    /// (RAPPORT.md §39) — Eleve.LieuNaissance existe désormais côté Domain.</summary>
    [ObservableProperty]
    public partial string LieuNaissance { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? LieuNaissanceErreur { get; set; }

    /// <summary>Adresse de résidence, texte libre facultatif borné à <see cref="Eleve.LongueurAdresseMax"/> caractères (RAPPORT.md §106).</summary>
    [ObservableProperty]
    public partial string Adresse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? AdresseErreur { get; set; }

    /// <summary>Index sélectionné du ComboBox Sexe (0=Féminin, 1=Masculin,
    /// -1=aucun). Réellement optionnel côté Api (Eleve.Sexe est nullable) :
    /// aucune erreur n'est calculée sur ce champ — écart assumé par rapport
    /// à la maquette d'origine (qui l'affichait comme visuellement
    /// obligatoire sans jamais le valider non plus), plus exact que
    /// l'hypothèse initiale de C4.</summary>
    [ObservableProperty]
    public partial int SexeIndex { get; set; } = -1;

    // ---------- Scolarité ----------

    /// <summary>Chargé depuis GET /api/statuts-eleves.</summary>
    [ObservableProperty]
    public partial StatutEleveApiDto? StatutSelectionne { get; set; }

    [ObservableProperty]
    public partial string? StatutErreur { get; set; }

    /// <summary>Bloc "Classe" optionnel (2026-10-02, recommandation d'équipe —
    /// voir le commentaire de tête). Non nul, déclenche POST /api/inscriptions
    /// juste après la création de l'élève (TypeInscription = Nouvelle,
    /// AnneeScolaireId repris de ClasseApiDto.AnneeScolaireId — une classe
    /// appartient toujours à une seule année, demander les deux séparément
    /// aurait été redondant). Aucune erreur de validation : laisser vide
    /// est un choix légitime (affecter plus tard depuis "Nouvelle
    /// inscription"), pas un oubli à signaler.</summary>
    [ObservableProperty]
    public partial ClasseApiDto? ClasseSelectionnee { get; set; }

    /// <summary>Réellement envoyé et persisté depuis la revue du 2026-10-01
    /// (RAPPORT.md §39) — Eleve.EtablissementPrecedent existe désormais
    /// côté Domain. "Régime" de la maquette d'origine est RETIRÉ (décision
    /// d'équipe, même revue) : aucun module ne le consomme nulle part.</summary>
    [ObservableProperty]
    public partial string EtablissementPrecedent { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? EtablissementPrecedentErreur { get; set; }

    // ---------- Tuteur principal (eleves-nouveau.html:181-209) ----------
    //
    // Réellement orchestré depuis la revue du 2026-10-01 (RAPPORT.md §39),
    // même patron que AjouterTuteurViewModel (Views/Modals) : POST
    // /api/tuteurs puis POST /api/eleves-tuteurs, séquentiellement, APRÈS
    // la création de l'élève (qui fournit l'EleveId requis par le second
    // appel). Bloc entièrement optionnel — voir BlocTuteurEstRempli.

    [ObservableProperty]
    public partial string TuteurPrenom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? TuteurPrenomErreur { get; set; }

    [ObservableProperty]
    public partial string TuteurNom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? TuteurNomErreur { get; set; }

    /// <summary>Lien avec l'élève (:189-197) : pas d'option vide, "Père"
    /// déjà sélectionné par défaut -> SelectedIndex initial 0 — ne compte
    /// donc jamais seul pour décider si le bloc tuteur est "rempli" (voir
    /// BlocTuteurEstRempli, basé sur Prénom/Nom/Téléphone uniquement).</summary>
    [ObservableProperty]
    public partial int TuteurRelationIndex { get; set; }

    [ObservableProperty]
    public partial string TuteurTel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? TuteurTelErreur { get; set; }

    /// <summary>Réel côté Api (Tuteur.EstPayeur) mais absent de la maquette
    /// d'origine — ajouté car l'Api l'expose et le rendre éditable coûte une
    /// case à cocher (même raisonnement que AjouterTuteurViewModel).</summary>
    [ObservableProperty]
    public partial bool TuteurEstPayeur { get; set; }

    /// <summary>Réel côté Api (EleveTuteur.ContactUrgence), même raisonnement
    /// que TuteurEstPayeur.</summary>
    [ObservableProperty]
    public partial bool TuteurContactUrgence { get; set; }

    // ---------- Barre d'action ----------

    [ObservableProperty]
    public partial string StatutFormulaire { get; set; } = "Aucune modification enregistrée";

    /// <summary>Recalculé à chaque changement d'un champ obligatoire (voir
    /// <see cref="ApresChangementChamp"/>) — remplace l'astérisque statique
    /// par un indicateur qui bouge réellement avec la saisie.</summary>
    public string ChampsObligatoiresRestants
    {
        get
        {
            var manquants = 0;
            if (string.IsNullOrWhiteSpace(Prenom)) manquants++;
            if (string.IsNullOrWhiteSpace(Nom)) manquants++;
            if (DateNaissance is null) manquants++;
            if (StatutSelectionne is null) manquants++;
            if (BlocTuteurEstRempli())
            {
                if (string.IsNullOrWhiteSpace(TuteurPrenom)) manquants++;
                if (string.IsNullOrWhiteSpace(TuteurNom)) manquants++;
                if (string.IsNullOrWhiteSpace(TuteurTel)) manquants++;
            }

            return manquants switch
            {
                0 => "Tous les champs obligatoires sont remplis.",
                1 => "1 champ obligatoire restant.",
                _ => $"{manquants} champs obligatoires restants.",
            };
        }
    }

    // ---------- markDirty + validation vivante (eleves-nouveau.html:304-306) ----------
    //
    // Un partial void On<Propriete>Changed par champ de formulaire (pas les
    // propriétés d'erreur ni StatutFormulaire lui-même) — même patron que
    // ConnexionViewModel/MainViewModel. Le bloc Tuteur marque aussi le
    // formulaire modifié (l'utilisateur voit "Modifications non
    // enregistrées" dès qu'il y touche), même s'il reste optionnel : la
    // barre de statut reflète la saisie, pas seulement ce qui sera transmis.
    //
    // Revue du 2026-10-02 (RAPPORT.md §39.13) : chaque champ revalide
    // désormais SON PROPRE message d'erreur à chaque frappe (pas seulement
    // au clic sur "Inscrire l'élève") — l'erreur affichée se dissipe dès que
    // la correction devient valide, au lieu de rester figée jusqu'au
    // prochain clic. Inscrire() réutilise exactement les mêmes méthodes
    // Valider* : une seule règle par champ, jamais deux versions qui
    // pourraient diverger.

    partial void OnMatriculeChanged(string value)
    {
        ValiderMatricule();
        ApresChangementChamp();
    }

    partial void OnPrenomChanged(string value)
    {
        ValiderPrenom();
        ApresChangementChamp();
    }

    partial void OnNomChanged(string value)
    {
        ValiderNom();
        ApresChangementChamp();
    }

    partial void OnDateNaissanceChanged(DateTimeOffset? value)
    {
        ValiderDateNaissance();
        ApresChangementChamp();
    }

    partial void OnAdresseChanged(string value) => ValiderAdresse();

    partial void OnLieuNaissanceChanged(string value)
    {
        ValiderLieuNaissance();
        ApresChangementChamp();
    }

    partial void OnSexeIndexChanged(int value) => ApresChangementChamp();

    partial void OnStatutSelectionneChanged(StatutEleveApiDto? value)
    {
        ValiderStatut();
        ApresChangementChamp();
    }

    partial void OnEtablissementPrecedentChanged(string value)
    {
        ValiderEtablissementPrecedent();
        ApresChangementChamp();
    }

    partial void OnClasseSelectionneeChanged(ClasseApiDto? value) => ApresChangementChamp();

    partial void OnTuteurPrenomChanged(string value)
    {
        ValiderTuteurPrenom();
        ApresChangementChamp();
    }

    partial void OnTuteurNomChanged(string value)
    {
        ValiderTuteurNom();
        ApresChangementChamp();
    }

    partial void OnTuteurRelationIndexChanged(int value) => ApresChangementChamp();

    partial void OnTuteurTelChanged(string value)
    {
        ValiderTuteurTel();
        ApresChangementChamp();
    }

    /// <summary>Cocher "Responsable du paiement" ou "Contact d'urgence" rend
    /// le bloc Tuteur "rempli" au même titre que Prénom/Nom/Téléphone (voir
    /// BlocTuteurEstRempli) : Prénom/Nom/Téléphone deviennent donc
    /// obligatoires à cet instant, pas seulement au clic sur "Inscrire" —
    /// avant cette revue, cocher la case seule était silencieusement
    /// ignoré à l'envoi (RAPPORT.md §39.13).</summary>
    partial void OnTuteurEstPayeurChanged(bool value)
    {
        ValiderTuteurPrenom();
        ValiderTuteurNom();
        ValiderTuteurTel();
        ApresChangementChamp();
    }

    partial void OnTuteurContactUrgenceChanged(bool value)
    {
        ValiderTuteurPrenom();
        ValiderTuteurNom();
        ValiderTuteurTel();
        ApresChangementChamp();
    }

    private void MarquerModifie() => StatutFormulaire = "Modifications non enregistrées";

    // Seul le résultat de l'inscription part en notification ; les états du formulaire restent dans la page.
    partial void OnStatutFormulaireChanged(string value)
    {
        if (value.StartsWith("Inscription de ", StringComparison.Ordinal)) ServiceNotifications.Instance.Succes(value);
        else if (value.StartsWith("Impossible d'inscrire", StringComparison.Ordinal)) ServiceNotifications.Instance.Echec(value);
    }

    private void ApresChangementChamp()
    {
        MarquerModifie();
        OnPropertyChanged(nameof(ChampsObligatoiresRestants));
    }

    private void ValiderMatricule() =>
        MatriculeErreur = EstMatriculeAutomatique ? null
            : Matricule.Trim().Length > 50 ? "Le matricule ne doit pas dépasser 50 caractères."
            : _matriculesExistants.TryGetValue(Matricule.Trim(), out var porteur) ? $"Ce matricule est déjà attribué à {porteur}. Saisissez-en un autre."
            : null;

    private void ValiderPrenom() =>
        PrenomErreur = string.IsNullOrWhiteSpace(Prenom) ? "Le prénom est obligatoire."
            : Prenom.Trim().Length > 100 ? "Le prénom ne doit pas dépasser 100 caractères."
            : null;

    private void ValiderNom() =>
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom est obligatoire."
            : Nom.Trim().Length > 100 ? "Le nom ne doit pas dépasser 100 caractères."
            : null;

    /// <summary>Bornée à [aujourd'hui − 100 ans, aujourd'hui] (RAPPORT.md
    /// §39.13) : le Domaine n'impose aucune borne sur DateNaissance (seul le
    /// Statut/Matricule/Prénom/Nom sont gardés côté Eleve), donc rien ne
    /// l'aurait jamais signalé côté serveur non plus — une date future ou
    /// un élève centenaire n'étaient détectés par personne avant cette
    /// revue.</summary>
    private void ValiderDateNaissance()
    {
        if (DateNaissance is null)
        {
            DateNaissanceErreur = "La date de naissance est obligatoire.";
            return;
        }

        var date = DateNaissance.Value.Date;
        var aujourdHui = DateTimeOffset.Now.Date;
        DateNaissanceErreur = date > aujourdHui
            ? "La date de naissance ne peut pas être dans le futur."
            : date < aujourdHui.AddYears(-100)
                ? "Cette date de naissance semble incorrecte."
                : null;
    }

    private void ValiderAdresse() =>
        AdresseErreur = Adresse.Trim().Length > Eleve.LongueurAdresseMax
            ? $"L'adresse ne doit pas dépasser {Eleve.LongueurAdresseMax} caractères." : null;

    private void ValiderLieuNaissance() =>
        LieuNaissanceErreur = LieuNaissance.Trim().Length > 100 ? "Le lieu de naissance ne doit pas dépasser 100 caractères." : null;

    private void ValiderEtablissementPrecedent() =>
        EtablissementPrecedentErreur = EtablissementPrecedent.Trim().Length > 150 ? "L'établissement précédent ne doit pas dépasser 150 caractères." : null;

    private void ValiderStatut() =>
        StatutErreur = StatutSelectionne is null ? "Choisissez un statut." : null;

    private void ValiderTuteurPrenom() =>
        TuteurPrenomErreur = !BlocTuteurEstRempli() ? null
            : string.IsNullOrWhiteSpace(TuteurPrenom) ? "Le prénom du tuteur est obligatoire dès qu'un champ tuteur est renseigné."
            : TuteurPrenom.Trim().Length > 100 ? "Le prénom du tuteur ne doit pas dépasser 100 caractères."
            : null;

    private void ValiderTuteurNom() =>
        TuteurNomErreur = !BlocTuteurEstRempli() ? null
            : string.IsNullOrWhiteSpace(TuteurNom) ? "Le nom du tuteur est obligatoire dès qu'un champ tuteur est renseigné."
            : TuteurNom.Trim().Length > 100 ? "Le nom du tuteur ne doit pas dépasser 100 caractères."
            : null;

    private void ValiderTuteurTel() =>
        TuteurTelErreur = !BlocTuteurEstRempli() ? null
            : string.IsNullOrWhiteSpace(TuteurTel) ? "Le téléphone du tuteur est obligatoire dès qu'un champ tuteur est renseigné."
            : !FormatTelephone.IsMatch(TuteurTel) ? "Ce numéro de téléphone n'est pas valide."
            : null;

    public ElevesNouveauViewModel() : this(
        ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IStatutEleveRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<ITuteurRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IEleveTuteurRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IServicePhotoEleve>(),
        ConteneurApplication.Fournisseur.GetService<IServiceMatricules>())
    {
    }

    public ElevesNouveauViewModel(
        IEleveRepository serviceEleves, IStatutEleveRepository serviceStatutsEleves,
        ITuteurRepository serviceTuteurs, IEleveTuteurRepository serviceElevesTuteurs,
        IClasseRepository serviceClasses, IInscriptionRepository serviceInscriptions,
        IServicePhotoEleve servicePhoto, IServiceMatricules? serviceMatricules = null)
    {
        _serviceMatricules = serviceMatricules;
        _serviceEleves = serviceEleves;
        _serviceStatutsEleves = serviceStatutsEleves;
        _serviceTuteurs = serviceTuteurs;
        _serviceElevesTuteurs = serviceElevesTuteurs;
        _serviceClasses = serviceClasses;
        _serviceInscriptions = serviceInscriptions;
        _servicePhoto = servicePhoto;
        _ = ChargerReferencesAsync();
    }

    /// <summary>Mode de numérotation et prochain matricule (RAPPORT.md §139). Sans service (tests anciens), la saisie reste manuelle.</summary>
    private async Task ChargerNumerotationAsync()
    {
        if (_serviceMatricules is null) return;

        var etat = await _serviceMatricules.ObtenirEtatAsync(CancellationToken.None);
        EstMatriculeAutomatique = etat.Automatique;
        MatriculeAutomatiqueTexte = !etat.Automatique ? null
            : etat.AnneeDebut is null ? "Le matricule sera attribué automatiquement, mais aucune année scolaire n'est en cours : créez-la dans Paramètres › Académique."
            : etat.ProchainMatricule is { } prochain ? $"Attribué automatiquement à l'enregistrement : {prochain}."
            : "Attribué automatiquement à l'enregistrement. Ce poste n'a pas encore de numéro en réserve : connectez-le au réseau une minute pour en recevoir.";
        ValiderMatricule();
        OnPropertyChanged(nameof(ChampsObligatoiresRestants));
    }

    /// <summary>Après une inscription : le prochain matricule affiché avance. Une lecture qui échoue garde l'ancien texte.</summary>
    private async Task ChargerNumerotationSansEchecAsync()
    {
        try
        {
            await ChargerNumerotationAsync();
        }
        catch (Exception)
        {
        }
    }

    private async Task ChargerReferencesAsync()
    {
        EstChargementStatuts = true;

        if (!SessionUtilisateur.EstConnecte)
        {
            StatutFormulaire = "Vous devez être connecté pour inscrire un élève.";
            EstChargementStatuts = false;
            return;
        }

        try
        {
            var statuts = await _serviceStatutsEleves.ObtenirStatutsElevesAsync(CancellationToken.None);
            StatutsDisponibles.Clear();
            foreach (var statut in statuts) StatutsDisponibles.Add(statut);

            var classes = await _serviceClasses.ObtenirClassesAsync(CancellationToken.None);
            ClassesDisponibles.Clear();
            // Travail 23 : seulement les classes de l'année affichée, pour ne jamais confondre deux « 3e A » d'années différentes.
            foreach (var classe in ListeEnCascade.ClassesDeLAnneeAffichee(classes)) ClassesDisponibles.Add(classe);
            OnPropertyChanged(nameof(AideClasse));

            await ChargerNumerotationAsync();

            // Doublon de matricule bloquant (RAPPORT.md §136) : chargé une seule fois ici, pas à chaque frappe.
            var eleves = await _serviceEleves.ObtenirElevesAsync(CancellationToken.None);
            _matriculesExistants.Clear();
            foreach (var eleve in eleves.Where(e => !string.IsNullOrWhiteSpace(e.NumeroMatricule))) _matriculesExistants[eleve.NumeroMatricule!.Trim()] = $"{eleve.Prenom} {eleve.Nom}";
            if (!string.IsNullOrWhiteSpace(Matricule)) ValiderMatricule();
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = $"Impossible de charger les statuts d'élève : {ex.Message}";
        }
        catch (DomainException ex)
        {
            StatutFormulaire = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutFormulaire = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargementStatuts = false;
        }
    }

    /// <summary>Appelé par le code-behind de la vue après que l'utilisateur a
    /// choisi un fichier (le sélecteur de fichiers Avalonia.Platform.Storage
    /// est une dépendance de plateforme, elle n'a rien à faire ici — même
    /// séparation que EnseignantsFicheView/EnseignantsFicheViewModel pour le
    /// dépôt de documents).</summary>
    public async Task DefinirPhotoAsync(string nomFichierOriginal, byte[] contenu)
    {
        PhotoErreur = null;
        try
        {
            using var flux = new MemoryStream(contenu);
            _photoEnAttente = await _servicePhoto.PreparerAsync(flux, nomFichierOriginal, CancellationToken.None);
            PhotoCheminApercu = ServicePhotoEleve.DataUri(_photoEnAttente);
            MarquerModifie();
        }
        catch (PhotoInvalideException ex)
        {
            PhotoErreur = ex.Message;
        }
    }

    /// <summary>Vide seulement si Prénom, Nom, Téléphone sont tous vides ET
    /// qu'aucune des deux cases (Responsable du paiement / Contact
    /// d'urgence) n'est cochée — TuteurRelationIndex (toujours 0 par
    /// défaut) ne compte jamais seul. Les deux cases comptent désormais
    /// (RAPPORT.md §39.13) : avant cette revue, les cocher seules sans
    /// remplir le reste du bloc était silencieusement ignoré à l'envoi.</summary>
    private bool BlocTuteurEstRempli() =>
        !string.IsNullOrWhiteSpace(TuteurPrenom) || !string.IsNullOrWhiteSpace(TuteurNom) || !string.IsNullOrWhiteSpace(TuteurTel)
        || TuteurEstPayeur || TuteurContactUrgence;

    private static string TuteurRelationTexte(int index) => index switch
    {
        0 => "Père",
        1 => "Mère",
        2 => "Tuteur légal",
        _ => "Autre",
    };

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnvoiEnCours) NavigationDemandee?.Invoke(this, "eleves");
    }

    /// <summary>Appelé par le code-behind de la vue sur Breadcrumb.MaillonClique
    /// (le maillon "Élèves", jamais le maillon courant "Nouvel élève").</summary>
    public void RetournerVersListe()
    {
        if (!EstEnvoiEnCours) NavigationDemandee?.Invoke(this, "eleves");
    }

    /// <summary>
    /// eleves-nouveau.html:372-389 (submit du formulaire) : recalcule toutes
    /// les erreurs via les mêmes méthodes Valider* que chaque On*Changed
    /// (RAPPORT.md §39.13 — une seule règle par champ), puis appelle
    /// réellement POST /api/eleves si tout est valide. Seuls les champs que
    /// l'Api accepte aujourd'hui (Matricule/Prenom/Nom/DateNaissance/Statut/
    /// Sexe/LieuNaissance/EtablissementPrecedent/PhotoNomFichier) sont
    /// envoyés. Le bloc Tuteur, optionnel, est orchestré APRÈS la création
    /// de l'élève — voir la gestion d'erreur dédiée ci-dessous.
    /// </summary>
    [RelayCommand]
    private async Task Inscrire()
    {
        ValiderMatricule();
        ValiderPrenom();
        ValiderNom();
        ValiderDateNaissance();
        ValiderLieuNaissance();
        ValiderStatut();
        ValiderEtablissementPrecedent();
        ValiderAdresse();

        var tuteurRempli = BlocTuteurEstRempli();
        ValiderTuteurPrenom();
        ValiderTuteurNom();
        ValiderTuteurTel();

        if (MatriculeErreur is not null || PrenomErreur is not null || NomErreur is not null
            || DateNaissanceErreur is not null || LieuNaissanceErreur is not null || AdresseErreur is not null || StatutErreur is not null
            || EtablissementPrecedentErreur is not null
            || TuteurPrenomErreur is not null || TuteurNomErreur is not null || TuteurTelErreur is not null)
        {
            StatutFormulaire = "Corrigez les champs en rouge avant d’enregistrer";
            return;
        }

        var sexe = SexeIndex switch
        {
            0 => "Féminin",
            1 => "Masculin",
            _ => null,
        };

        EstEnvoiEnCours = true;
        StatutFormulaire = "Enregistrement…";
        Guid eleveId;
        try
        {
            var requete = new CreerEleveApiRequest(
                EstMatriculeAutomatique ? string.Empty : Matricule, Prenom, Nom, DateNaissance!.Value.Date, StatutSelectionne!.Id, sexe,
                string.IsNullOrWhiteSpace(LieuNaissance) ? null : LieuNaissance,
                string.IsNullOrWhiteSpace(EtablissementPrecedent) ? null : EtablissementPrecedent,
                PhotoNomFichier,
                string.IsNullOrWhiteSpace(Adresse) ? null : Adresse.Trim());
            eleveId = await _serviceEleves.CreerEleveAsync(requete, CancellationToken.None);
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = $"Impossible d'inscrire {Prenom} {Nom} : {ex.Message}";
            return;
        }
        catch (DomainException ex)
        {
            StatutFormulaire = $"Impossible d'inscrire {Prenom} {Nom} : {ex.Message}";
            return;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutFormulaire = $"Impossible d'inscrire {Prenom} {Nom} : {TraducteurErreurs.VersMessageHumain(ex)}";
            return;
        }
        catch (DbUpdateException)
        {
            StatutFormulaire = $"Impossible d'inscrire {Prenom} {Nom} : ce numéro matricule est déjà utilisé.";
            return;
        }
        finally
        {
            EstEnvoiEnCours = false;
        }

        // L'élève est créé à partir d'ici : jamais revenir en arrière ni
        // effacer cette confirmation, même si la classe ou le tuteur échoue
        // ensuite — sinon l'utilisateur, croyant que rien n'a été
        // enregistré, soumettrait le même matricule une seconde fois.
        // nomComplet capturé AVANT la remise à zéro ci-dessous (RAPPORT.md
        // §39.15) : "Élève inscrit avec succès." ne nommait jamais qui.
        var classeChoisie = ClasseSelectionnee;
        var nomComplet = $"{Prenom} {Nom}";
        var matriculeAttribue = Matricule.Trim();
        if (EstMatriculeAutomatique)
        {
            // Le numéro est attribué par le service : on le relit pour le donner dans la confirmation (RAPPORT.md §139).
            try
            {
                matriculeAttribue = (await _serviceEleves.ObtenirElevesAsync(CancellationToken.None))
                    .FirstOrDefault(e => e.Id == eleveId)?.NumeroMatricule ?? string.Empty;
            }
            catch (Exception)
            {
                matriculeAttribue = string.Empty;
            }

            if (matriculeAttribue.Length > 0) nomComplet = $"{nomComplet} (matricule {matriculeAttribue})";
        }

        if (matriculeAttribue.Length > 0) _matriculesExistants[matriculeAttribue] = $"{Prenom} {Nom}";
        var photo = _photoEnAttente;
        _photoEnAttente = null;

        Matricule = string.Empty;
        Prenom = string.Empty;
        Nom = string.Empty;
        DateNaissance = null;
        LieuNaissance = string.Empty;
        Adresse = string.Empty;
        SexeIndex = -1;
        StatutSelectionne = null;
        EtablissementPrecedent = string.Empty;
        ClasseSelectionnee = null;
        PhotoNomFichier = null;
        PhotoCheminApercu = null;
        PhotoErreur = null;

        // Chaque assignation ci-dessus a déjà fait revalider SON propre champ
        // (On*Changed -> Valider*) : un champ désormais vide et obligatoire
        // (Matricule, Prénom...) vient donc de se voir recalculer une
        // erreur "obligatoire" — correcte dans l'absolu, mais un formulaire
        // qu'on vient de vider après un succès ne doit pas s'afficher en
        // rouge avant même que l'utilisateur y retouche (RAPPORT.md
        // §39.13) : on repart donc d'un état d'erreurs vierge, pas de
        // l'état recalculé.
        MatriculeErreur = null;
        PrenomErreur = null;
        NomErreur = null;
        DateNaissanceErreur = null;
        LieuNaissanceErreur = null;
        AdresseErreur = null;
        StatutErreur = null;
        EtablissementPrecedentErreur = null;

        var avertissements = new List<string>();

        if (photo is not null)
        {
            try
            {
                await _servicePhoto.EnregistrerAsync(eleveId, photo, CancellationToken.None);
            }
            catch (Exception ex)
            {
                avertissements.Add($"La photo n'a pas pu être enregistrée : {TraducteurErreurs.VersMessageHumain(ex)} — ajoutez-la depuis la fiche de l'élève.");
            }
        }

        if (classeChoisie is not null)
        {
            try
            {
                await _serviceInscriptions.CreerInscriptionAsync(
                    new CreerInscriptionApiRequest(eleveId, classeChoisie.AnneeScolaireId, classeChoisie.Id, TypeInscriptionApi.Nouvelle),
                    CancellationToken.None);
            }
            catch (AppelApiEchoueException ex)
            {
                avertissements.Add($"L'affectation à la classe n'a pas pu être enregistrée : {ex.Message} — faites-le depuis \"Nouvelle inscription\".");
            }
            catch (DomainException ex)
            {
                avertissements.Add($"L'affectation à la classe n'a pas pu être enregistrée : {ex.Message} — faites-le depuis \"Nouvelle inscription\".");
            }
            catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
            {
                avertissements.Add($"L'affectation à la classe n'a pas pu être enregistrée : {TraducteurErreurs.VersMessageHumain(ex)} — faites-le depuis \"Nouvelle inscription\".");
            }
        }

        if (!tuteurRempli)
        {
            StatutFormulaire = ComposerMessageSucces(nomComplet, avertissements);
            await ChargerNumerotationSansEchecAsync();
            return;
        }

        try
        {
            var tuteurId = await _serviceTuteurs.CreerTuteurAsync(
                new CreerTuteurApiRequest(
                    TuteurPrenom, TuteurNom, TuteurTel,
                    TuteurRelationTexte(TuteurRelationIndex),
                    TelephoneSecondaire: null,
                    TuteurEstPayeur),
                CancellationToken.None);

            await _serviceElevesTuteurs.CreerEleveTuteurAsync(
                new CreerEleveTuteurApiRequest(eleveId, tuteurId, TuteurContactUrgence, OrdrePriorite: null),
                CancellationToken.None);

            TuteurPrenom = string.Empty;
            TuteurNom = string.Empty;
            TuteurRelationIndex = 0;
            TuteurTel = string.Empty;
            TuteurEstPayeur = false;
            TuteurContactUrgence = false;
        }
        catch (AppelApiEchoueException ex)
        {
            avertissements.Add($"Le tuteur n'a pas pu être enregistré : {ex.Message} — ajoutez-le depuis la fiche de l'élève.");
        }
        catch (DomainException ex)
        {
            avertissements.Add($"Le tuteur n'a pas pu être enregistré : {ex.Message} — ajoutez-le depuis la fiche de l'élève.");
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            avertissements.Add($"Le tuteur n'a pas pu être enregistré : {TraducteurErreurs.VersMessageHumain(ex)} — ajoutez-le depuis la fiche de l'élève.");
        }

        StatutFormulaire = ComposerMessageSucces(nomComplet, avertissements);
        await ChargerNumerotationSansEchecAsync();
    }

    /// <summary>"Inscription de {nomComplet} enregistrée avec succès." suivi,
    /// s'il y en a, des avertissements des blocs optionnels (Classe, Tuteur)
    /// qui ont échoué — jamais l'inverse : l'élève existe bel et bien à ce
    /// stade, quoi qu'il arrive aux deux blocs qui en dépendent. Nomme
    /// l'élève depuis le 2026-10-02 (RAPPORT.md §39.15) : "Élève inscrit
    /// avec succès." ne le faisait pas.</summary>
    private static string ComposerMessageSucces(string nomComplet, List<string> avertissements) =>
        avertissements.Count == 0
            ? $"Inscription de {nomComplet} enregistrée avec succès."
            : $"Inscription de {nomComplet} enregistrée avec succès. " + string.Join(" ", avertissements);
}
