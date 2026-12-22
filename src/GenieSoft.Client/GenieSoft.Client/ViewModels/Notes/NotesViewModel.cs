using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>Une classe proposée dans le sélecteur : son nom, suivi de son année scolaire quand ce n'est pas l'année en cours (deux « 6ème A » d'années différentes ne se confondent plus).</summary>
public sealed record ClasseChoix(ClasseApiDto Classe, string Libelle)
{
    public Guid Id => Classe.Id;
}

/// <summary>
/// Alimente NotesView : les 2 onglets « Saisie des notes » et « Bulletins ».
///
/// Réécrit le 2026-09-20 (recommandation UX/UI validée) pour que l'écran soit réel, puis RÉORGANISÉ en profondeur le 2026-10-16 (RAPPORT.md §109 audit, §110 implémentation, Phase 1) :
///
/// - <b>Contexte fiable</b> (lot 1A) : la période en cours est présélectionnée, les périodes proposées sont celles de l'année de la classe, le dernier contexte est rappelé, les chargements périmés sont
///   ignorés, et tant que des notes sont saisies sans être enregistrées le contexte est verrouillé (changer d'évaluation passe par une modale « Enregistrer / Abandonner / Rester », quitter l'écran par la
///   garde générale). Avant, changer de classe, de matière ou de période perdait les saisies en silence.
/// - <b>Saisie par évaluation</b> (lot 1B) : une évaluation à la fois (puces), une ligne par élève avec un champ de note large et un statut en clair (Noté / Absent / Non noté), validation à la frappe,
///   progression, recherche d'élève. Le tableau multi-évaluations devient la « vue d'ensemble de la matière » en lecture seule, avec moyenne PROVISOIRE (toutes les évaluations) et OFFICIELLE (verrouillées).
/// - <b>Enregistrement fiable</b> (lot 1C) : seules les cellules modifiées sont envoyées, en une transaction (tout ou rien) ; message de résultat précis ; modale « Avant → Après » seulement si des notes
///   déjà enregistrées changent ; toute panne a son message, jamais un texte technique (les erreurs locales — base, règles du Domaine — étaient avalées en silence).
/// - <b>Droits</b> (lot 1D) : saisir, créer une évaluation, la soumettre, la valider, générer les bulletins sont des actions GARDÉES ; la consultation reste ouverte.
/// - <b>Verrouillage robuste</b> (lot 1E) : états « Brouillon », « À valider », « Verrouillée » en mots ; le bouton s'adapte aux droits (un enseignant soumet, la direction valide) et reprend là où il s'est arrêté ;
///   récapitulatif avant verrouillage.
/// - <b>Historique</b> (lot 1F) : panneau « Historique » d'une évaluation ou d'une note (journal des notes).
/// - <b>Bulletins</b> (lot 1G) : même largeur que la saisie, période rappelée et modifiable, contrôles préalables (évaluations non verrouillées, modifications du poste non synchronisées, hors ligne),
///   confirmation de régénération, badges colorés.
///
/// La Période sélectionnée est PARTAGÉE entre les deux onglets (un seul état), comme l'eyebrow de la maquette d'origine.
/// </summary>
public partial class NotesViewModel : ViewModelBase, IDemandeNavigation, IChangementsNonEnregistres, ISuiviExportBulletins
{
    private readonly IClasseRepository _serviceClasses;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IPeriodeNotationRepository _servicePeriodes;
    private readonly IAffectationEnseignantRepository _serviceAffectations;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IEleveRepository _serviceEleves;
    private readonly IEvaluationRepository _serviceEvaluations;
    private readonly INoteRepository _serviceNotes;
    private readonly ITypeEvaluationRepository _serviceTypesEvaluation;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IBulletinRepository _serviceBulletins;
    private readonly ISynthesePeriodeRepository _serviceSynthesesPeriode;
    private readonly IHistoriqueNotesRepository? _serviceHistorique;
    private readonly IChangementsSortantsRepository? _serviceChangements;
    private readonly IAnneeScolaireRepository? _serviceAnnees;
    private readonly IServiceDocumentsBulletin? _serviceDocumentsBulletin;
    private readonly IChoixNotesRepository? _serviceChoixNotes;
    private readonly IServiceReouvertureEvaluation? _serviceReouverture;
    private readonly IServiceApercuBulletin? _serviceApercu;
    private int _jetonMoteur;
    private readonly Dictionary<Guid, LigneMatiereCalculee> _lignesMoteur = [];
    private readonly IFabriqueConseilClasse? _fabriqueConseil;
    private readonly Func<DateTime> _maintenant;
    private readonly Func<bool?> _derniereSynchroReussie;
    private readonly Func<CauseEchecSynchro?> _causeDernierEchec;

    private IReadOnlyList<ClasseApiDto> _classes = [];
    private IReadOnlyList<MatiereApiDto> _matieres = [];
    private IReadOnlyList<PeriodeNotationApiDto> _periodes = [];
    private IReadOnlyList<AffectationEnseignantApiDto> _affectations = [];
    private IReadOnlyList<TypeEvaluationApiDto> _typesEvaluation = [];
    private IReadOnlyList<EnseignantApiDto> _enseignants = [];
    private IReadOnlyList<EleveApiDto> _eleves = [];
    private IReadOnlyList<InscriptionApiDto> _inscriptions = [];
    private IReadOnlyDictionary<Guid, string> _libellesAnnees = new Dictionary<Guid, string>();
    private IReadOnlyDictionary<Guid, DateTime> _debutsAnnees = new Dictionary<Guid, DateTime>();
    private Guid? _anneeCourante;
    private Guid? _enseignantResolu;

    // Données du contexte Classe / Matière / Période affiché.
    private IReadOnlyList<EleveApiDto> _roster = [];
    private Dictionary<(Guid EvaluationId, Guid EleveId), NoteApiDto> _notesEnregistrees = [];

    private bool _cascade;
    private bool _referentielsPrets;
    private int _generationContexte;
    private int _generationBulletins;
    private Guid? _evaluationAChoisir;

    // ---------- Référentiels (chargés une fois, au démarrage) ----------

    public ObservableCollection<ClasseChoix> ClassesDisponibles { get; } = [];
    public ObservableCollection<MatiereApiDto> MatieresDisponibles { get; } = [];
    public ObservableCollection<PeriodeNotationApiDto> PeriodesDisponibles { get; } = [];

    [ObservableProperty]
    public partial bool EstChargementReferentiels { get; set; } = true;

    [ObservableProperty]
    public partial string? ErreurReferentiels { get; set; }

    /// <summary>La lecture des référentiels en cours ou terminée (pour les tests et pour « Réessayer »).</summary>
    public Task Initialisation { get; private set; } = Task.CompletedTask;

    /// <summary>Le dernier chargement du contexte (évaluations, notes, élèves) lancé par un changement de sélection.</summary>
    public Task ChargementContexte { get; private set; } = Task.CompletedTask;

    /// <summary>Le dernier chargement de l'onglet Bulletins.</summary>
    public Task ChargementBulletins { get; private set; } = Task.CompletedTask;

    // ---------- Droits (consultation ouverte à tous, actions gardées) ----------

    public bool PeutSaisir => GardeDroits.Autorise(CodesPermission.NoteCreer);
    public bool PeutCreerEvaluation => GardeDroits.Autorise(CodesPermission.EvaluationCreer);
    public bool PeutSoumettre => GardeDroits.Autorise(CodesPermission.EvaluationSoumettre);
    public bool PeutValider => GardeDroits.Autorise(CodesPermission.EvaluationValider);
    public bool PeutGenererBulletins => GardeDroits.Autorise(CodesPermission.BulletinGenerer) && GardeDroits.Autorise(CodesPermission.SynthesePeriodeGenerer);

    // ---------- Contexte ----------

    [ObservableProperty]
    public partial ClasseChoix? ClasseSelectionnee { get; set; }

    [ObservableProperty]
    public partial MatiereApiDto? MatiereSelectionnee { get; set; }

    [ObservableProperty]
    public partial PeriodeNotationApiDto? PeriodeSelectionnee { get; set; }

    partial void OnClasseSelectionneeChanged(ClasseChoix? value) => ReagirAuContexte(classeChangee: true);

    partial void OnMatiereSelectionneeChanged(MatiereApiDto? value) => ReagirAuContexte(classeChangee: false);

    partial void OnPeriodeSelectionneeChanged(PeriodeNotationApiDto? value) => ReagirAuContexte(classeChangee: false);

    /// <summary>Mise en page : sous 760 px les sélecteurs s'empilent et les lignes de saisie passent en cartes (posé par le code-behind de la vue).</summary>
    [ObservableProperty]
    public partial bool EstCompact { get; set; }

    /// <summary>Grand écran (au moins 1 200 px) : la liste des évaluations passe en panneau vertical à gauche du tableau (RAPPORT.md §114.6.7, S4) ;
    /// en dessous, elle reste une rangée de puces au-dessus.</summary>
    [ObservableProperty]
    public partial bool EstLarge { get; set; }

    /// <summary>Onglet affiché : 0 = « Saisie des notes », 1 = « Bulletins ». La barre d'actions épinglée n'est visible que sur la saisie.</summary>
    [ObservableProperty]
    public partial int OngletActif { get; set; }

    partial void OnOngletActifChanged(int value)
    {
        OnPropertyChanged(nameof(BarreActionsVisible));
        OnPropertyChanged(nameof(BarreVisible));
    }

    [ObservableProperty]
    public partial bool EstChargementGrille { get; set; }

    /// <summary>Message du chargement du contexte (« Les notes de 6ème A · Mathématiques n'ont pas pu être chargées »), avec « Réessayer ».</summary>
    [ObservableProperty]
    public partial string? ErreurGrille { get; set; }

    /// <summary>Contexte inutilisable pour saisir (aucun enseignant affecté à la matière).</summary>
    [ObservableProperty]
    public partial string? ErreurContexte { get; set; }

    [ObservableProperty]
    public partial string TitreContexte { get; set; } = "Choisissez une classe, une matière et une période";

    /// <summary>« Halima Issoufou · 28 élèves », ou vide.</summary>
    [ObservableProperty]
    public partial string DetailContexte { get; set; } = string.Empty;

    public bool ContexteComplet => ClasseSelectionnee is not null && MatiereSelectionnee is not null && PeriodeSelectionnee is not null;

    /// <summary>Les trois sélecteurs sont verrouillés tant que des notes saisies ne sont pas enregistrées (voir <see cref="ADesModifications"/>).</summary>
    public bool ContexteModifiable => !ADesModifications;

    /// <summary>Pourquoi les sélecteurs sont grisés, dit dans une info-bulle sur le cadenas : plus de phrase insérée qui décale tout l'écran (S1).</summary>
    public string RaisonContexteVerrouille =>
        "Des notes saisies ne sont pas enregistrées : enregistrez-les ou abandonnez-les (barre du bas) pour changer de classe, de matière ou de période.";

    // ---------- Évaluations ----------

    public ObservableCollection<EvaluationPuce> Evaluations { get; } = [];

    [ObservableProperty]
    public partial EvaluationPuce? EvaluationSelectionnee { get; set; }

    public bool EvaluationAffichee => EvaluationSelectionnee is not null;
    public bool AUneEvaluation => Evaluations.Count > 0;
    public bool AucuneEvaluation => ContexteComplet && ErreurContexte is null && ErreurGrille is null && !EstChargementGrille && Evaluations.Count == 0;
    public bool PeutAjouterEvaluation => ContexteComplet && _enseignantResolu is not null && PeutCreerEvaluation;

    /// <summary>Travail 20 : importer les notes de la classe depuis Excel (droit de saisie, classe, période et matière choisies).</summary>
    public bool PeutImporterNotes => ContexteComplet && GardeDroits.Autorise(CodesPermission.NoteCreer);

    // ---------- Saisie d'une évaluation ----------

    public ObservableCollection<NoteSaisieLigne> Lignes { get; } = [];
    public ObservableCollection<NoteSaisieLigne> LignesAffichees { get; } = [];

    [ObservableProperty]
    public partial string Recherche { get; set; } = string.Empty;

    partial void OnRechercheChanged(string value) => FiltrerLignes();

    public bool AucuneLigneAffichee => EvaluationAffichee && LignesAffichees.Count == 0;

    /// <summary>« Aucun élève ne correspond à « xyz » », ou « Aucun élève inscrit dans cette classe ».</summary>
    public string MessageAucuneLigne => string.IsNullOrWhiteSpace(Recherche)
        ? "Aucun élève n'est inscrit dans cette classe."
        : $"Aucun élève ne correspond à « {Recherche.Trim()} ».";

    [ObservableProperty]
    public partial string EnteteEvaluation { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ProgressionTexte { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ResumeMoyenne { get; set; } = "—";

    [ObservableProperty]
    public partial string ResumeMeilleure { get; set; } = "—";

    [ObservableProperty]
    public partial string ResumePlusFaible { get; set; } = "—";

    [ObservableProperty]
    public partial string ResumeReussite { get; set; } = "—";

    /// <summary>L'évaluation affichée est en lecture seule : verrouillée, ou l'utilisateur n'a pas le droit de saisir.</summary>
    public bool EstEnLectureSeule => EvaluationSelectionnee is { } e && (e.EstVerrouillee || e.EstAnnulee || !PeutSaisir);

    public string? InfoLectureSeule => EvaluationSelectionnee switch
    {
        null => null,
        { EstAnnulee: true } e => string.IsNullOrWhiteSpace(e.MotifAnnulation)
            ? "Cette évaluation est annulée : ni elle ni ses notes ne comptent plus dans les moyennes."
            : $"Cette évaluation est annulée ({e.MotifAnnulation}) : ni elle ni ses notes ne comptent plus dans les moyennes.",
        { EstVerrouillee: true } when PeutRouvrirEvaluation => "Cette évaluation est verrouillée : ses notes comptent dans les moyennes officielles. Pour corriger une erreur, rouvrez-la (mot de passe et motif demandés).",
        { EstVerrouillee: true } => "Cette évaluation est verrouillée : ses notes comptent dans les moyennes officielles. Pour corriger une erreur, demandez à l'administration ou à la direction de la rouvrir.",
        _ when !PeutSaisir => "Vous pouvez consulter ces notes, mais vous n'avez pas le droit de les modifier.",
        _ => null,
    };

    public bool AUneInfoLectureSeule => InfoLectureSeule is not null;

    /// <summary>Le bouton du bas : Verrouiller (les deux droits), Soumettre (l'enseignant), Valider (la direction), ou rien.</summary>
    public ModeVerrouillage? ModeAction => EvaluationSelectionnee switch
    {
        { EstAnnulee: true } => null,
        { EstBrouillon: true } when PeutValider && PeutSoumettre => ModeVerrouillage.Verrouiller,
        { EstBrouillon: true } when PeutSoumettre => ModeVerrouillage.Soumettre,
        { EstAValider: true } when PeutValider => ModeVerrouillage.Valider,
        _ => null,
    };

    public bool AUneAction => ModeAction is not null;

    /// <summary>La barre du bas elle-même : dès qu'une évaluation est affichée en saisie, pour que son résumé reste toujours visible (S12).</summary>
    public bool BarreVisible => OngletActif == 0 && ModeSaisieAffiche;

    /// <summary>Les actions de la barre du bas (état, Enregistrer, Verrouiller) : sur l'onglet Saisie, en mode saisie, quand elles ont quelque chose à montrer.</summary>
    public bool BarreActionsVisible => OngletActif == 0 && ModeSaisieAffiche && (!EstEnLectureSeule || AUneAction || EnAttenteDeValidation);

    public string LibelleAction => ModeAction switch
    {
        ModeVerrouillage.Verrouiller => "Verrouiller…",
        ModeVerrouillage.Soumettre => "Soumettre pour validation…",
        ModeVerrouillage.Valider => "Valider…",
        _ => string.Empty,
    };

    /// <summary>Pourquoi « Verrouiller » (ou Soumettre, Valider) n'est pas cliquable, ou null s'il l'est : le bouton est désactivé et dit sa raison,
    /// au lieu d'aboutir à un message d'échec après le clic (RAPPORT.md §114, S13).</summary>
    public string? RaisonActionImpossible
    {
        get
        {
            if (ModeAction is not { } mode)
            {
                return null;
            }

            var verbe = mode switch { ModeVerrouillage.Valider => "valider", ModeVerrouillage.Soumettre => "soumettre", _ => "verrouiller" };
            if (ADesErreurs)
            {
                return $"Pour {verbe}, corrigez d'abord les notes signalées en rouge.";
            }

            if (ADesModifications)
            {
                return $"Pour {verbe}, enregistrez d'abord vos modifications.";
            }

            return Lignes.Any(l => l.Etat != EtatNote.NonNote) ? null : $"Rien à {verbe} : aucune note n'est saisie pour cette évaluation.";
        }
    }

    public bool PeutLancerAction => ModeAction is not null && RaisonActionImpossible is null && !EstEnCoursEnregistrement;

    public bool ARaisonActionImpossible => RaisonActionImpossible is not null;

    /// <summary>« Modifier l'évaluation » (intitulé, date, barème, coefficient) : avec le droit, tant que l'évaluation n'est pas verrouillée (S8).</summary>
    public bool PeutModifierEvaluation => EvaluationSelectionnee is { EstVerrouillee: false, EstAnnulee: false } && GardeDroits.Autorise(CodesPermission.EvaluationModifier);

    // ---------- Neutraliser une note, annuler une évaluation (RAPPORT.md §120) ----------

    /// <summary>Avant le verrouillage, le droit de modifier une note suffit ; ensuite, seule la direction peut neutraliser ou rétablir une note.</summary>
    private bool DroitSurLesNotes(EvaluationPuce evaluation) =>
        _serviceChoixNotes is not null
        && GardeDroits.Autorise(evaluation.EstVerrouillee ? CodesPermission.EvaluationValider : CodesPermission.NoteModifier);

    /// <summary>La direction à tout moment ; l'enseignant tant que l'évaluation est un brouillon.</summary>
    private bool DroitSurEvaluation(EvaluationPuce evaluation) =>
        _serviceChoixNotes is not null
        && (evaluation.EstBrouillon
            ? GardeDroits.AutoriseUnDe(CodesPermission.EvaluationModifier, CodesPermission.EvaluationValider)
            : GardeDroits.Autorise(CodesPermission.EvaluationValider));

    public bool PeutAnnulerEvaluation => EvaluationSelectionnee is { EstAnnulee: false } e && DroitSurEvaluation(e);

    /// <summary>« Rouvrir pour correction » (RAPPORT.md §162) : évaluation verrouillée, non annulée, et droit de valider.</summary>
    public bool PeutRouvrirEvaluation => EvaluationSelectionnee is { EstVerrouillee: true, EstAnnulee: false }
        && _serviceReouverture is not null && GardeDroits.Autorise(CodesPermission.EvaluationValider);

    public bool PeutRetablirEvaluation => EvaluationSelectionnee is { EstAnnulee: true } e && DroitSurEvaluation(e);

    /// <summary>L'évaluation attend la validation de la direction et la personne ne peut pas la valider.</summary>
    public bool EnAttenteDeValidation => EvaluationSelectionnee is { EstAValider: true } && !PeutValider;

    // ---------- Modifications non enregistrées ----------

    public int NombreModifications => Lignes.Count(l => l.EstModifiee);
    public bool ADesModifications => NombreModifications > 0;

    /// <summary>Travail 22d : une seule action principale. « Enregistrer » se montre pendant une saisie (ou s'il n'y a pas d'autre action) ; sinon l'action du cycle
    /// (Soumettre / Verrouiller) prend la place principale.</summary>
    public bool EnregistrerVisible => !EstEnLectureSeule && (ADesModifications || !AUneAction);
    public bool ADesErreurs => Lignes.Any(l => !l.EstValide);
    public bool PeutEnregistrer => ADesModifications && !ADesErreurs && !EstEnCoursEnregistrement && PeutSaisir && !EstEnLectureSeule;

    [ObservableProperty]
    public partial bool EstEnCoursEnregistrement { get; set; }

    partial void OnEstEnCoursEnregistrementChanged(bool value) => NotifierBarre();

    /// <summary>« Enregistré à 10:42 » après un enregistrement réussi, tant qu'aucune nouvelle modification n'a été faite.</summary>
    [ObservableProperty]
    public partial DateTime? DernierEnregistrementLe { get; set; }

    /// <summary>L'état de la barre du bas : « 3 modifications non enregistrées », « Enregistré à 10:42 » ou vide.</summary>
    public string StatutBarre
    {
        get
        {
            if (ADesErreurs)
            {
                return "Corrigez les notes signalées avant d'enregistrer.";
            }

            if (ADesModifications)
            {
                var n = NombreModifications;
                return n == 1 ? "1 modification non enregistrée" : $"{n} modifications non enregistrées";
            }

            return DernierEnregistrementLe is { } quand ? $"Enregistré à {quand:HH:mm}" : string.Empty;
        }
    }

    bool IChangementsNonEnregistres.ADesChangementsNonEnregistres => ADesModifications;

    string IChangementsNonEnregistres.MessageAvantDeQuitter => NombreModifications == 1
        ? "1 note saisie n'est pas enregistrée. Elle sera perdue si vous quittez maintenant."
        : $"{NombreModifications} notes saisies ne sont pas enregistrées. Elles seront perdues si vous quittez maintenant.";

    // ---------- Vue d'ensemble de la matière (lecture seule) ----------

    [ObservableProperty]
    public partial bool ModeVueEnsemble { get; set; }

    partial void OnModeVueEnsembleChanged(bool value)
    {
        OnPropertyChanged(nameof(ModeSaisieAffiche));
        OnPropertyChanged(nameof(VueEnsembleAffichee));
        OnPropertyChanged(nameof(BarreActionsVisible));
        OnPropertyChanged(nameof(BarreVisible));
        if (value)
        {
            ConstruireVueEnsemble();
        }
    }

    public bool ModeSaisieAffiche => !ModeVueEnsemble && EvaluationAffichee;
    public bool VueEnsembleAffichee => ModeVueEnsemble && Evaluations.Count > 0;

    public ObservableCollection<LigneVueEnsemble> LignesVueEnsemble { get; } = [];

    [ObservableProperty]
    public partial string VueEnsembleMoyenne { get; set; } = "—";

    [ObservableProperty]
    public partial string VueEnsembleMeilleure { get; set; } = "—";

    [ObservableProperty]
    public partial string VueEnsemblePlusFaible { get; set; } = "—";

    [ObservableProperty]
    public partial string VueEnsembleRetenues { get; set; } = string.Empty;

    /// <summary>Travail 21c : une case par évaluation, alignée sous sa colonne.</summary>
    public ObservableCollection<StatistiqueEvaluation> StatistiquesEvaluations { get; } = [];

    /// <summary>Travail 21a : le modèle de bulletin de la classe fait une moyenne SIMPLE ; les poids des évaluations ne comptent pas.</summary>
    [ObservableProperty]
    public partial bool ModeleSimple { get; set; }

    public const string MessageModeleSimple = "Votre école calcule une moyenne simple : les poids ne comptent pas. Voir avec la direction.";

    // ---------- Travail 21b : « Comment cette moyenne est calculée » ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DetailAffiche))]
    public partial LigneVueEnsemble? EleveDetail { get; set; }

    public bool DetailAffiche => EleveDetail is not null;

    public ObservableCollection<ComposanteDetailAffichee> DetailComposantes { get; } = [];

    [ObservableProperty]
    public partial string DetailResume { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DetailMoyenne { get; set; } = "—";

    [RelayCommand]
    private void VoirDetail(LigneVueEnsemble? ligne)
    {
        DetailComposantes.Clear();
        EleveDetail = ligne;
        if (ligne is null)
        {
            return;
        }

        if (!_lignesMoteur.TryGetValue(ligne.EleveId, out var calcul) || calcul.Decomposition is not { } decomposition)
        {
            DetailMoyenne = ligne.MoyenneProvisoire;
            DetailResume = "Le détail n'est pas disponible : aucune note ne compte encore pour cet élève.";
            return;
        }

        foreach (var c in decomposition)
        {
            DetailComposantes.Add(new ComposanteDetailAffichee(
                c.Libelle, $"poids {MoteurBulletin.Format(c.Poids)}", CalculsNotes.FormaterMoyenne(c.Moyenne), c.Retenue,
                c.Notes.Select(n => new NoteDetailAffichee(
                    n.Libelle,
                    n.Absent ? "Absent → 0/20" : n.Valeur is { } v ? (n.Bareme == 20m ? $"{CalculsNotes.FormaterNote(v)}/20" : $"{CalculsNotes.FormaterNote(v)}/{CalculsNotes.FormaterNote(n.Bareme)} = {CalculsNotes.FormaterMoyenne(n.SurVingt)}/20") : "Non noté",
                    $"× {MoteurBulletin.Format(n.Poids)}")).ToList()));
        }

        DetailMoyenne = CalculsNotes.FormaterMoyenne(calcul.Moyenne);
        DetailResume = ModeleSimple
            ? "Moyenne simple : chaque note compte autant, quel que soit son poids. Toutes les notes sont ramenées sur 20 ; un absent compte 0."
            : "Chaque note est ramenée sur 20 puis compte autant de fois que son poids. Un absent compte 0 ; une note non saisie, annulée ou neutralisée ne compte pas.";
    }

    [RelayCommand]
    private void FermerDetail() => VoirDetail(null);

    /// <summary>Travail 21c : la vue d'ensemble telle qu'affichée, pour l'export PDF ou Excel.</summary>
    public ExportVueEnsembleNotes ConstruireExportVueEnsemble() => new(
        $"Notes — {MatiereSelectionnee?.Nom}",
        $"{ClasseSelectionnee?.Libelle} · {MatiereSelectionnee?.Nom} · {PeriodeSelectionnee?.Nom}",
        Evaluations.Select(e => $"{e.Nom} ({e.EnteteColonne})").ToList(),
        LignesVueEnsemble.ToList(), StatistiquesEvaluations.ToList(), VueEnsembleMoyenne, _maintenant());

    public void SignalerExportVueEnsemble(bool reussi, string? fichier = null)
    {
        MessageEchec = reussi ? null : "Le fichier n'a pas pu être enregistré. Vérifiez qu'il n'est pas ouvert dans un autre programme, puis réessayez.";
        MessageConfirmation = reussi ? $"La vue d'ensemble a été exportée : {fichier}." : null;
    }

    // ---------- Messages des actions (succès et échec, en français, jamais techniques) ----------

    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }

    [ObservableProperty]
    public partial string? MessageEchec { get; set; }

    public bool AConfirmation => MessageConfirmation is not null;
    public bool AUnEchec => MessageEchec is not null;

    partial void OnMessageConfirmationChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); OnPropertyChanged(nameof(AConfirmation)); }

    partial void OnMessageEchecChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Echec(value); OnPropertyChanged(nameof(AUnEchec)); }

    [RelayCommand]
    private void FermerMessages()
    {
        MessageConfirmation = null;
        MessageEchec = null;
    }

    // ---------- Onglet « Bulletins » ----------

    public ObservableCollection<ClasseBulletinLigne> LignesBulletins { get; } = [];

    // ---------- Travail 22a/22c : avancement de la période ----------

    private IReadOnlyList<AvancementClasse> _avancement = [];

    public ObservableCollection<EtapePipeline> Pipeline { get; } = [];

    /// <summary>Lignes de la grille classes × matières (filtrées par l'étape choisie dans le pipeline).</summary>
    public ObservableCollection<AvancementClasse> AvancementClasses { get; } = [];

    /// <summary>Titres des colonnes de la grille : les matières enseignées dans au moins une classe visible.</summary>
    public ObservableCollection<string> MatieresAvancement { get; } = [];

    [ObservableProperty]
    public partial string PhraseAvancement { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FiltreEtapeActif), nameof(LibelleFiltreEtape))]
    public partial EtapeClasse? FiltreEtape { get; set; }

    public bool FiltreEtapeActif => FiltreEtape is not null;

    public string LibelleFiltreEtape => FiltreEtape is { } e ? $"Filtré : {CalculAvancement.Libelles[e]}" : string.Empty;

    partial void OnFiltreEtapeChanged(EtapeClasse? value) => AppliquerFiltreAvancement();

    /// <summary>Un clic sur une étape filtre la grille et le tableau ; un second clic sur la même étape retire le filtre.</summary>
    [RelayCommand]
    private void FiltrerEtape(EtapePipeline? etape) => FiltreEtape = etape is null || etape.Etape == FiltreEtape ? null : etape.Etape;

    private void AppliquerFiltreAvancement()
    {
        AvancementClasses.Clear();
        foreach (var classe in _avancement.Where(c => FiltreEtape is null || c.Etape == FiltreEtape))
        {
            AvancementClasses.Add(classe);
        }
    }

    /// <summary>Un clic dans la grille ouvre la saisie de ce cours (classe, matière) sur la période affichée.</summary>
    [RelayCommand]
    private async Task OuvrirCoursAsync(CelluleAvancement? cellule)
    {
        if (cellule is not { EstCliquable: true } || ClassesDisponibles.FirstOrDefault(c => c.Classe.Id == cellule.ClasseId) is not { } classe)
        {
            return;
        }

        if (!await PeutQuitterLEvaluationAsync())
        {
            return;
        }

        ClasseSelectionnee = classe;
        if (MatieresDisponibles.FirstOrDefault(m => m.Id == cellule.MatiereId) is { } matiere)
        {
            MatiereSelectionnee = matiere;
        }

        ModeVueEnsemble = false;
        OngletActif = 0;
    }

    /// <summary>« ← Avancement » (Travail 22d) : retour à la vue de la période.</summary>
    [RelayCommand]
    private void RevenirAvancement() => OngletActif = 1;

    [ObservableProperty]
    public partial string StatBulletinsGeneres { get; set; } = "—";

    [ObservableProperty]
    public partial string StatClassesPubliees { get; set; } = "—";

    [ObservableProperty]
    public partial bool EstChargementBulletins { get; set; }

    /// <summary>Un export des bulletins d'une classe est en cours (RAPPORT.md §117) : les boutons « Exporter » attendent.</summary>
    [ObservableProperty]
    public partial bool EstExportEnCours { get; set; }

    /// <summary>« Préparation des bulletins de 6ème A… », « Création du PDF : 12 pages sur 28… ».</summary>
    [ObservableProperty]
    public partial string? AvancementExport { get; set; }

    [ObservableProperty]
    public partial string? ErreurBulletins { get; set; }

    /// <summary>Le poste n'a pas pu joindre le serveur au dernier cycle : la génération des bulletins (calcul serveur) est impossible, et l'écran le dit AVANT le clic.</summary>
    [ObservableProperty]
    public partial bool GenerationHorsLigne { get; set; }

    /// <summary>« Période : Trimestre 1 », rappelé dans l'onglet Bulletins (la période se change là aussi).</summary>
    public string RappelPeriode => PeriodeSelectionnee is { } p ? $"Période : {p.Nom}" : "Aucune période sélectionnée";

    public const string MessageHorsLigne = "Hors ligne : la génération des bulletins demande une connexion. Vos notes restent enregistrées sur ce poste et partiront à la prochaine synchronisation.";

    public const string MessageSessionExpiree = "Session expirée : reconnectez-vous pour générer les bulletins (en bas du menu, « Session expirée » puis « Se reconnecter »). Vos notes restent enregistrées sur ce poste et partiront après la reconnexion.";

    /// <summary>Le bandeau au-dessus de « Générer » grisé : une session expirée (jeton de 8 h) ne se règle pas en attendant le réseau, il faut se reconnecter.</summary>
    [ObservableProperty]
    public partial string MessageGenerationImpossible { get; set; } = MessageHorsLigne;

    /// <summary>L'état de la connexion n'est lu qu'à l'affichage : l'écran demande sa relecture quand l'état de synchronisation change.</summary>
    public void ActualiserConnexion()
    {
        GenerationHorsLigne = _derniereSynchroReussie() == false;
        MessageGenerationImpossible = _causeDernierEchec() == CauseEchecSynchro.Session ? MessageSessionExpiree : MessageHorsLigne;
    }

    /// <summary>ServiceAffectationsEnseignants/ServiceBulletins sont locaux (lecture) ; la GÉNÉRATION des bulletins reste serveur par conception (calcul inter-élèves, voir ServiceBulletinsLocal).</summary>
    public NotesViewModel()
        : this(
            ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IPeriodeNotationRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IAffectationEnseignantRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IEvaluationRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<INoteRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<ITypeEvaluationRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IBulletinRepository>(), new ServiceSynthesesPeriode(),
            ConteneurApplication.Fournisseur.GetService<IHistoriqueNotesRepository>(), ConteneurApplication.Fournisseur.GetService<IChangementsSortantsRepository>(),
            ConteneurApplication.Fournisseur.GetService<IAnneeScolaireRepository>(),
            serviceDocumentsBulletin: ConteneurApplication.Fournisseur.GetService<IServiceDocumentsBulletin>(),
            serviceChoixNotes: ConteneurApplication.Fournisseur.GetService<IChoixNotesRepository>(),
            fabriqueConseil: ConteneurApplication.Fournisseur.GetService<IFabriqueConseilClasse>(),
            serviceReouverture: ConteneurApplication.Fournisseur.GetService<IServiceReouvertureEvaluation>(),
            serviceApercu: ConteneurApplication.Fournisseur.GetService<IServiceApercuBulletin>())
    {
    }

    public NotesViewModel(
        IClasseRepository serviceClasses, IMatiereRepository serviceMatieres, IPeriodeNotationRepository servicePeriodes,
        IAffectationEnseignantRepository serviceAffectations, IInscriptionRepository serviceInscriptions, IEleveRepository serviceEleves,
        IEvaluationRepository serviceEvaluations, INoteRepository serviceNotes, ITypeEvaluationRepository serviceTypesEvaluation,
        IEnseignantRepository serviceEnseignants, IBulletinRepository serviceBulletins, ISynthesePeriodeRepository serviceSynthesesPeriode,
        IHistoriqueNotesRepository? serviceHistorique = null, IChangementsSortantsRepository? serviceChangements = null,
        IAnneeScolaireRepository? serviceAnnees = null, Func<DateTime>? maintenant = null, Func<bool?>? derniereSynchroReussie = null,
        IServiceDocumentsBulletin? serviceDocumentsBulletin = null, IChoixNotesRepository? serviceChoixNotes = null,
        IFabriqueConseilClasse? fabriqueConseil = null, IServiceReouvertureEvaluation? serviceReouverture = null,
        IServiceApercuBulletin? serviceApercu = null, Func<CauseEchecSynchro?>? causeDernierEchec = null)
    {
        _causeDernierEchec = causeDernierEchec ?? (() => EtatSynchronisation.CauseDernierEchec);
        _serviceReouverture = serviceReouverture;
        _serviceApercu = serviceApercu;
        _serviceDocumentsBulletin = serviceDocumentsBulletin;
        _serviceChoixNotes = serviceChoixNotes;
        _fabriqueConseil = fabriqueConseil;
        _serviceClasses = serviceClasses;
        _serviceMatieres = serviceMatieres;
        _servicePeriodes = servicePeriodes;
        _serviceAffectations = serviceAffectations;
        _serviceInscriptions = serviceInscriptions;
        _serviceEleves = serviceEleves;
        _serviceEvaluations = serviceEvaluations;
        _serviceNotes = serviceNotes;
        _serviceTypesEvaluation = serviceTypesEvaluation;
        _serviceEnseignants = serviceEnseignants;
        _serviceBulletins = serviceBulletins;
        _serviceSynthesesPeriode = serviceSynthesesPeriode;
        _serviceHistorique = serviceHistorique;
        _serviceChangements = serviceChangements;
        _serviceAnnees = serviceAnnees;
        _maintenant = maintenant ?? (() => DateTime.Now);
        _derniereSynchroReussie = derniereSynchroReussie ?? (() => EtatSynchronisation.DernierCycleReussi);

        ActualiserConnexion();
        Initialisation = ChargerReferentielsAsync();
    }

    // =====================================================================================================
    // Référentiels et contexte
    // =====================================================================================================

    [RelayCommand]
    private Task ReessayerReferentielsAsync()
    {
        Initialisation = ChargerReferentielsAsync();
        return Initialisation;
    }

    private async Task ChargerReferentielsAsync()
    {
        EstChargementReferentiels = true;
        ErreurReferentiels = null;
        _referentielsPrets = false;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurReferentiels = "Vous devez être connecté pour consulter les notes.";
            EstChargementReferentiels = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            var tachePeriodes = _servicePeriodes.ObtenirPeriodesNotationAsync(ct);
            var tacheAffectations = _serviceAffectations.ObtenirAffectationsEnseignantsAsync(ct);
            var tacheTypes = _serviceTypesEvaluation.ObtenirTypesEvaluationAsync(ct);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            var tacheEleves = _serviceEleves.ObtenirElevesAsync(ct);
            var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
            var tacheAnnees = _serviceAnnees?.ObtenirAnneesScolairesAsync(ct) ?? Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([]);
            await Task.WhenAll(tacheClasses, tacheMatieres, tachePeriodes, tacheAffectations, tacheTypes, tacheEnseignants, tacheEleves, tacheInscriptions, tacheAnnees);

            _classes = tacheClasses.Result;
            _matieres = tacheMatieres.Result;
            _periodes = tachePeriodes.Result.OrderBy(p => p.DateDebut).ToList();
            _affectations = tacheAffectations.Result;
            _typesEvaluation = tacheTypes.Result;
            _enseignants = tacheEnseignants.Result;
            _eleves = tacheEleves.Result;
            _inscriptions = tacheInscriptions.Result;
            _libellesAnnees = tacheAnnees.Result.GroupBy(a => a.Id).ToDictionary(g => g.Key, g => g.First().Libelle);
            _debutsAnnees = tacheAnnees.Result.GroupBy(a => a.Id).ToDictionary(g => g.Key, g => g.First().DateDebut);
        }
        catch (Exception)
        {
            // Jamais le texte de l'exception : un message clair et « Réessayer ».
            ErreurReferentiels = "Les classes, matières et périodes n'ont pas pu être chargées.";
            EstChargementReferentiels = false;
            return;
        }

        // Entre deux périodes (vacances), aucune n'est en cours : l'année de la barre latérale, sinon toutes les années se mêlent.
        _anneeCourante = _periodes.FirstOrDefault(p => p.EnCours)?.AnneeScolaireId ?? AnneeActive.Selectionnee?.Id;
        RemplirClasses();

        _cascade = true;
        try
        {
            RestaurerContexteMemorise();
        }
        finally
        {
            _cascade = false;
        }

        _referentielsPrets = true;
        EstChargementReferentiels = false;
        OnPropertyChanged(nameof(ContexteComplet));
        OnPropertyChanged(nameof(RappelPeriode));
        LancerChargements();
    }

    private void RemplirClasses()
    {
        ClassesDisponibles.Clear();
        var courantes = _classes.Where(c => _anneeCourante is null || c.AnneeScolaireId == _anneeCourante).OrderBy(c => c.Nom, StringComparer.OrdinalIgnoreCase);
        // Les années passées restent, avec leur libellé (§110) ; jamais l'année préparée après l'année en cours (Travail 24c).
        bool Apres(Guid anneeId) => _anneeCourante is { } courante && _debutsAnnees.TryGetValue(courante, out var debutCourante)
                                    && _debutsAnnees.TryGetValue(anneeId, out var debut) && debut > debutCourante;
        var autres = _classes.Where(c => _anneeCourante is not null && c.AnneeScolaireId != _anneeCourante && !Apres(c.AnneeScolaireId))
            .OrderByDescending(c => _libellesAnnees.GetValueOrDefault(c.AnneeScolaireId, string.Empty), StringComparer.Ordinal)
            .ThenBy(c => c.Nom, StringComparer.OrdinalIgnoreCase);

        foreach (var classe in courantes)
        {
            ClassesDisponibles.Add(new ClasseChoix(classe, classe.Nom));
        }

        foreach (var classe in autres)
        {
            var annee = _libellesAnnees.GetValueOrDefault(classe.AnneeScolaireId);
            ClassesDisponibles.Add(new ClasseChoix(classe, annee is null ? classe.Nom : $"{classe.Nom} · {annee}"));
        }
    }

    /// <summary>Rappelle le dernier choix de CET utilisateur ; sinon présélectionne la période en cours.</summary>
    private void RestaurerContexteMemorise()
    {
        var memorise = ContexteSaisieNotes.Dernier is { } dernier && dernier.UtilisateurId == SessionUtilisateur.UtilisateurId ? dernier : null;

        if (memorise?.ClasseId is { } classeId && ClassesDisponibles.FirstOrDefault(c => c.Id == classeId) is { } classe)
        {
            ClasseSelectionnee = classe;
        }

        MettreAJourPeriodesDisponibles(memorise?.PeriodeId);
        MettreAJourMatieresDisponibles(memorise?.MatiereId);
        _evaluationAChoisir = ClasseSelectionnee is not null && MatiereSelectionnee is not null ? memorise?.EvaluationId : null;
    }

    /// <summary>Les périodes de l'année de la classe choisie (de l'année en cours tant qu'aucune classe n'est choisie). La période déjà choisie est conservée si elle y figure ; sinon la période en cours est présélectionnée.</summary>
    private void MettreAJourPeriodesDisponibles(Guid? preferee = null)
    {
        var anneeId = ClasseSelectionnee?.Classe.AnneeScolaireId ?? _anneeCourante;
        var idActuel = preferee ?? PeriodeSelectionnee?.Id;
        var liste = _periodes.Where(p => anneeId is null || p.AnneeScolaireId == anneeId).OrderBy(p => p.DateDebut).ToList();

        PeriodesDisponibles.Clear();
        foreach (var periode in liste)
        {
            PeriodesDisponibles.Add(periode);
        }

        PeriodeSelectionnee = liste.FirstOrDefault(p => idActuel is not null && p.Id == idActuel) ?? PeriodeParDefaut(liste);
    }

    /// <summary>La période en cours ; sinon la plus récente déjà terminée ; sinon la première à venir.</summary>
    private PeriodeNotationApiDto? PeriodeParDefaut(IReadOnlyList<PeriodeNotationApiDto> liste)
    {
        var aujourdHui = _maintenant().Date;
        return liste.FirstOrDefault(p => p.EnCours)
            ?? liste.Where(p => p.DateFin.Date <= aujourdHui).OrderByDescending(p => p.DateFin).FirstOrDefault()
            ?? liste.FirstOrDefault();
    }

    /// <summary>Les matières que la classe a réellement (affectations). Une seule matière est présélectionnée.</summary>
    private void MettreAJourMatieresDisponibles(Guid? preferee = null)
    {
        var idActuel = preferee ?? MatiereSelectionnee?.Id;
        MatieresDisponibles.Clear();

        if (ClasseSelectionnee is { } classe)
        {
            var ids = _affectations
                .Where(a => a.ClasseId == classe.Id && a.AnneeScolaireId == classe.Classe.AnneeScolaireId)
                .Select(a => a.MatiereId)
                .ToHashSet();

            foreach (var matiere in _matieres.Where(m => ids.Contains(m.Id)).OrderBy(m => m.Nom, StringComparer.OrdinalIgnoreCase))
            {
                MatieresDisponibles.Add(matiere);
            }
        }

        MatiereSelectionnee = MatieresDisponibles.FirstOrDefault(m => idActuel is not null && m.Id == idActuel)
            ?? (MatieresDisponibles.Count == 1 ? MatieresDisponibles[0] : null);
    }

    private void ReagirAuContexte(bool classeChangee)
    {
        if (_cascade || !_referentielsPrets)
        {
            return;
        }

        _cascade = true;
        try
        {
            if (classeChangee)
            {
                MettreAJourPeriodesDisponibles();
                MettreAJourMatieresDisponibles();
            }
        }
        finally
        {
            _cascade = false;
        }

        _evaluationAChoisir = null;
        OnPropertyChanged(nameof(ContexteComplet));
        OnPropertyChanged(nameof(RappelPeriode));
        MemoriserContexte();
        LancerChargements();
    }

    private void LancerChargements()
    {
        ChargementContexte = ChargerContexteAsync();
        ChargementBulletins = ChargerBulletinsAsync();
    }

    private void MemoriserContexte()
    {
        if (SessionUtilisateur.UtilisateurId is { } utilisateur)
        {
            ContexteSaisieNotes.Memoriser(utilisateur, ClasseSelectionnee?.Id, MatiereSelectionnee?.Id, PeriodeSelectionnee?.Id, EvaluationSelectionnee?.Id);
        }
    }

    // =====================================================================================================
    // Chargement des évaluations, des élèves et des notes du contexte
    // =====================================================================================================

    [RelayCommand]
    private Task ReessayerContexteAsync()
    {
        ChargementContexte = ChargerContexteAsync();
        return ChargementContexte;
    }

    private async Task ChargerContexteAsync()
    {
        var generation = Interlocked.Increment(ref _generationContexte);

        ViderContexte();

        if (ClasseSelectionnee is not { } classe || MatiereSelectionnee is not { } matiere || PeriodeSelectionnee is not { } periode)
        {
            TitreContexte = "Choisissez une classe, une matière et une période";
            DetailContexte = string.Empty;
            RaffraichirEtatEcran();
            return;
        }

        var affectation = _affectations.FirstOrDefault(a => a.ClasseId == classe.Id && a.MatiereId == matiere.Id && a.AnneeScolaireId == classe.Classe.AnneeScolaireId);
        _enseignantResolu = affectation?.EnseignantId;
        var nomEnseignant = _enseignantResolu is { } idEnseignant
            ? _enseignants.Where(e => e.Id == idEnseignant).Select(e => $"{e.Prenom} {e.Nom}").FirstOrDefault()
            : null;

        TitreContexte = $"{classe.Libelle} · {matiere.Nom}";

        if (_enseignantResolu is null)
        {
            ErreurContexte = $"Aucun enseignant n'est affecté à {matiere.Nom} pour {classe.Libelle}. Affectez d'abord un enseignant à cette matière : sans lui, on ne peut ni créer d'évaluation ni saisir de notes.";
            DetailContexte = string.Empty;
            RaffraichirEtatEcran();
            return;
        }

        EstChargementGrille = true;
        RaffraichirEtatEcran();

        IReadOnlyList<EvaluationApiDto> evaluations;
        IReadOnlyList<NoteApiDto> notes;
        try
        {
            var ct = CancellationToken.None;
            var tacheEvaluations = _serviceEvaluations.ObtenirEvaluationsAsync(ct);
            var tacheNotes = _serviceNotes.ObtenirNotesAsync(ct);
            await Task.WhenAll(tacheEvaluations, tacheNotes);
            evaluations = tacheEvaluations.Result;
            notes = tacheNotes.Result;
        }
        catch (Exception)
        {
            if (generation == Volatile.Read(ref _generationContexte))
            {
                ErreurGrille = $"Les notes de {classe.Libelle} · {matiere.Nom} n'ont pas pu être chargées. Vos autres données ne sont pas touchées.";
                EstChargementGrille = false;
                RaffraichirEtatEcran();
            }

            return;
        }

        // Un chargement plus récent (autre classe, autre période) a démarré entre-temps : ce résultat est périmé.
        if (generation != Volatile.Read(ref _generationContexte))
        {
            return;
        }

        var duContexte = evaluations
            .Where(e => e.ClasseId == classe.Id && e.MatiereId == matiere.Id && e.PeriodeId == periode.Id)
            .OrderBy(e => e.DateEvaluation)
            .ThenBy(e => e.Nom, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var idsEvaluations = duContexte.Select(e => e.Id).ToHashSet();

        _notesEnregistrees = [];
        foreach (var note in notes.Where(n => idsEvaluations.Contains(n.EvaluationId)))
        {
            _notesEnregistrees[(note.EvaluationId, note.EleveId)] = note;
        }

        _roster = _inscriptions
            .Where(i => i.ClasseId == classe.Id)
            .Select(i => i.EleveId)
            .Distinct()
            .Join(_eleves, id => id, e => e.Id, (_, eleve) => eleve)
            .OrderBy(e => e.Nom, StringComparer.OrdinalIgnoreCase)
            .ThenBy(e => e.Prenom, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var effectif = _roster.Count switch { 0 => "aucun élève", 1 => "1 élève", var n => $"{n} élèves" };
        DetailContexte = string.Join(" · ", new[] { nomEnseignant, effectif }.Where(t => !string.IsNullOrEmpty(t)));

        foreach (var evaluation in duContexte)
        {
            var puce = new EvaluationPuce(evaluation);
            var saisies = _roster.Count(eleve => _notesEnregistrees.TryGetValue((evaluation.Id, eleve.Id), out var note) && (note.Absent || note.Valeur.HasValue));
            puce.DefinirProgression(saisies, _roster.Count);
            Evaluations.Add(puce);
        }

        EstChargementGrille = false;

        var aChoisir = Evaluations.FirstOrDefault(e => _evaluationAChoisir is not null && e.Id == _evaluationAChoisir)
            ?? Evaluations.LastOrDefault(e => !e.EstVerrouillee)
            ?? Evaluations.LastOrDefault();
        _evaluationAChoisir = null;

        AppliquerSelection(aChoisir);
        ConstruireVueEnsemble();
        RaffraichirEtatEcran();
    }

    private void ViderContexte()
    {
        foreach (var ancienne in Lignes)
        {
            ancienne.PropertyChanged -= SurLigneChangee;
        }

        Evaluations.Clear();
        Lignes.Clear();
        LignesAffichees.Clear();
        LignesVueEnsemble.Clear();
        StatistiquesEvaluations.Clear();
        EleveDetail = null;
        EvaluationSelectionnee = null;
        _roster = [];
        _notesEnregistrees = [];
        _enseignantResolu = null;
        ErreurGrille = null;
        ErreurContexte = null;
        EstChargementGrille = false;
        Recherche = string.Empty;
        EnteteEvaluation = string.Empty;
        DernierEnregistrementLe = null;
        RecalculerResume();
        NotifierBarre();
    }

    /// <summary>Quand le contexte change, tout ce qui en dépend est relu par la vue.</summary>
    private void RaffraichirEtatEcran()
    {
        OnPropertyChanged(nameof(ContexteComplet));
        OnPropertyChanged(nameof(AucuneEvaluation));
        OnPropertyChanged(nameof(PeutAjouterEvaluation));
        OnPropertyChanged(nameof(PeutImporterNotes));
        OnPropertyChanged(nameof(EvaluationAffichee));
        OnPropertyChanged(nameof(AUneEvaluation));
        OnPropertyChanged(nameof(ModeSaisieAffiche));
        OnPropertyChanged(nameof(VueEnsembleAffichee));
        OnPropertyChanged(nameof(AucuneLigneAffichee));
        OnPropertyChanged(nameof(MessageAucuneLigne));
        OnPropertyChanged(nameof(EstEnLectureSeule));
        OnPropertyChanged(nameof(InfoLectureSeule));
        OnPropertyChanged(nameof(AUneInfoLectureSeule));
        OnPropertyChanged(nameof(ModeAction));
        OnPropertyChanged(nameof(AUneAction));
        OnPropertyChanged(nameof(EnregistrerVisible));
        OnPropertyChanged(nameof(LibelleAction));
        OnPropertyChanged(nameof(EnAttenteDeValidation));
        OnPropertyChanged(nameof(BarreActionsVisible));
        OnPropertyChanged(nameof(BarreVisible));
        OnPropertyChanged(nameof(PeutModifierEvaluation));
        OnPropertyChanged(nameof(PeutAnnulerEvaluation));
        OnPropertyChanged(nameof(PeutRouvrirEvaluation));
        OnPropertyChanged(nameof(PeutRetablirEvaluation));
        OnPropertyChanged(nameof(RaisonActionImpossible));
        OnPropertyChanged(nameof(ARaisonActionImpossible));
        OnPropertyChanged(nameof(PeutLancerAction));
    }

    // =====================================================================================================
    // Choix de l'évaluation et saisie
    // =====================================================================================================

    /// <summary>Choisit l'évaluation affichée. Des notes saisies mais pas enregistrées déclenchent la modale « Enregistrer / Abandonner / Rester ».</summary>
    [RelayCommand]
    private async Task SelectionnerEvaluationAsync(EvaluationPuce? puce)
    {
        if (puce is null || ReferenceEquals(puce, EvaluationSelectionnee))
        {
            return;
        }

        if (!await PeutQuitterLEvaluationAsync())
        {
            return;
        }

        FermerMessages();
        AppliquerSelection(puce);
        RaffraichirEtatEcran();
    }

    /// <summary>Travail 21a : un clic sur l'en-tête d'une colonne de la vue d'ensemble ouvre « Modifier l'évaluation » (poids, barème, date…).</summary>
    [RelayCommand]
    private async Task ModifierDepuisEnteteAsync(EvaluationPuce? puce)
    {
        if (puce is null)
        {
            return;
        }

        await SelectionnerEvaluationAsync(puce);
        if (ReferenceEquals(EvaluationSelectionnee, puce))
        {
            await ModifierEvaluationAsync();
        }
    }

    /// <summary>Vrai si l'on peut laisser l'évaluation affichée : rien n'est en attente, ou l'utilisateur a choisi d'enregistrer (et cela a réussi) ou d'abandonner.</summary>
    private async Task<bool> PeutQuitterLEvaluationAsync()
    {
        if (!ADesModifications)
        {
            return true;
        }

        ChoixModifications? choix;
        try
        {
            choix = await ServiceModal.Instance.OuvrirAsync(new ModificationsNonEnregistreesViewModel(NombreModifications, EvaluationSelectionnee?.Nom ?? string.Empty));
        }
        catch (InvalidOperationException)
        {
            // Une autre modale est déjà ouverte : on ne perd jamais des saisies sans un choix explicite.
            return false;
        }

        switch (choix)
        {
            case ChoixModifications.Enregistrer:
                return await EnregistrerCoeurAsync();
            case ChoixModifications.Abandonner:
                AbandonnerSansConfirmation();
                return true;
            default:
                return false;
        }
    }

    private void AppliquerSelection(EvaluationPuce? puce)
    {
        foreach (var e in Evaluations)
        {
            e.EstSelectionnee = ReferenceEquals(e, puce);
        }

        EvaluationSelectionnee = puce;
        Recherche = string.Empty;
        DernierEnregistrementLe = null;
        ConstruireLignes();
        MemoriserContexte();
    }

    private void ConstruireLignes()
    {
        foreach (var ancienne in Lignes)
        {
            ancienne.PropertyChanged -= SurLigneChangee;
        }

        Lignes.Clear();

        if (EvaluationSelectionnee is { } evaluation)
        {
            var lectureSeule = evaluation.EstVerrouillee || evaluation.EstAnnulee || !PeutSaisir;
            var droitSurLesNotes = DroitSurLesNotes(evaluation);
            var numero = 0;
            foreach (var eleve in _roster)
            {
                var existe = _notesEnregistrees.TryGetValue((evaluation.Id, eleve.Id), out var note);
                var ligne = new NoteSaisieLigne(
                    eleve.Id, $"{eleve.Prenom} {eleve.Nom}", CalculerInitiales(eleve.Prenom, eleve.Nom), eleve.MatriculeAffiche,
                    evaluation.Bareme, lectureSeule, note?.Valeur, note?.Absent ?? false, existe,
                    note?.Id, note?.Neutralisee ?? false, note?.MotifNeutralisation);
                ligne.Numero = ++numero;
                ligne.PropertyChanged += SurLigneChangee;
                ligne.SurDemandeHistorique = l => _ = OuvrirHistoriqueAsync(l.EleveId, l.Nom);
                ligne.PeutNeutraliser = droitSurLesNotes && !evaluation.EstAnnulee && note is { Neutralisee: false } && ReglesNote.Etat(note.Valeur, note.Absent) != EtatNote.NonNote;
                ligne.PeutRetablirNeutralisation = droitSurLesNotes && note is { Neutralisee: true };
                ligne.SurDemandeNeutralisation = NeutraliserNoteAsync;
                ligne.SurDemandeRetablissementNeutralisation = RetablirNoteNeutraliseeAsync;
                Lignes.Add(ligne);
            }

            EnteteEvaluation = $"{evaluation.Nom} · {evaluation.DateAffichee} · {evaluation.Detail}";
        }
        else
        {
            EnteteEvaluation = string.Empty;
        }

        FiltrerLignes();
        RecalculerResume();
        NotifierBarre();
    }

    private void SurLigneChangee(object? expediteur, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(NoteSaisieLigne.EstModifiee))
        {
            return;
        }

        // Une nouvelle modification périme le message « Enregistré… » : il ne doit jamais rester affiché sur un état qui a changé (RAPPORT.md §109, C2).
        if (MessageConfirmation is not null)
        {
            MessageConfirmation = null;
        }

        DernierEnregistrementLe = null;
        RecalculerResume();
        NotifierBarre();
    }

    private void FiltrerLignes()
    {
        var terme = Normaliser(Recherche);
        LignesAffichees.Clear();
        foreach (var ligne in Lignes.Where(l => terme.Length == 0 || Normaliser(l.Nom).Contains(terme, StringComparison.Ordinal) || Normaliser(l.Matricule).Contains(terme, StringComparison.Ordinal)))
        {
            LignesAffichees.Add(ligne);
        }

        OnPropertyChanged(nameof(AucuneLigneAffichee));
        OnPropertyChanged(nameof(MessageAucuneLigne));
    }

    private static string Normaliser(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
        {
            return string.Empty;
        }

        var decompose = texte.Trim().Normalize(NormalizationForm.FormD);
        var sortie = new StringBuilder(decompose.Length);
        foreach (var c in decompose)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sortie.Append(char.ToLowerInvariant(c));
            }
        }

        return sortie.ToString();
    }

    /// <summary>Progression et résumé de l'évaluation affichée, recalculés à chaque frappe : notés, absents, manquants ; moyenne, meilleure et plus faible note, taux de réussite.</summary>
    private void RecalculerResume()
    {
        // Une note neutralisée ne compte pas dans le résumé (RAPPORT.md §120) : elle est comptée à part.
        var valides = Lignes.Where(l => l.EstValide && !l.EstNeutralisee).ToList();
        var neutralisees = Lignes.Count(l => l.EstNeutralisee);
        var total = Lignes.Count;
        var notes = valides.Where(l => l.Etat == EtatNote.Note).ToList();
        var absents = valides.Count(l => l.Etat == EtatNote.Absent);
        var manquantes = total - notes.Count - absents - neutralisees;

        if (EvaluationSelectionnee is null || total == 0)
        {
            ProgressionTexte = string.Empty;
            ResumeMoyenne = ResumeMeilleure = ResumePlusFaible = ResumeReussite = "—";
            OnPropertyChanged(nameof(ResumeLigne));
            return;
        }

        if (EvaluationSelectionnee.EstAnnulee)
        {
            ProgressionTexte = "Évaluation annulée : elle ne compte plus";
            ResumeMoyenne = ResumeMeilleure = ResumePlusFaible = ResumeReussite = "—";
            OnPropertyChanged(nameof(ResumeLigne));
            return;
        }

        EvaluationSelectionnee.DefinirProgression(notes.Count + absents + neutralisees, total);

        var parties = new List<string> { $"{notes.Count + absents + neutralisees}/{total} saisies" };
        if (absents > 0)
        {
            parties.Add(absents == 1 ? "1 absent" : $"{absents} absents");
        }

        if (neutralisees > 0)
        {
            parties.Add(neutralisees == 1 ? "1 neutralisée" : $"{neutralisees} neutralisées");
        }

        if (manquantes > 0)
        {
            parties.Add(manquantes == 1 ? "1 manquante" : $"{manquantes} manquantes");
        }

        ProgressionTexte = string.Join(" · ", parties);

        var bareme = EvaluationSelectionnee.Bareme;
        var comptees = notes.Select(l => l.Valeur!.Value).Concat(Enumerable.Repeat(0m, absents)).ToList();
        ResumeMoyenne = comptees.Count > 0 ? $"{CalculsNotes.FormaterMoyenne(comptees.Average())} / {CalculsNotes.FormaterNote(bareme)}" : "—";
        // Un absent compte 0 (RAPPORT §114) : moyenne, extrêmes et réussite sur le même effectif « comptees ».
        ResumeMeilleure = comptees.Count > 0 ? $"{CalculsNotes.FormaterNote(comptees.Max())} / {CalculsNotes.FormaterNote(bareme)}" : "—";
        ResumePlusFaible = comptees.Count > 0 ? $"{CalculsNotes.FormaterNote(comptees.Min())} / {CalculsNotes.FormaterNote(bareme)}" : "—";
        ResumeReussite = comptees.Count > 0
            ? $"{(int)Math.Round(100m * comptees.Count(v => v >= bareme / 2m) / comptees.Count, MidpointRounding.AwayFromZero)} %"
            : "—";
        OnPropertyChanged(nameof(ResumeLigne));
    }

    /// <summary>Le résumé de l'évaluation en une ligne, dans la barre épinglée en bas : toujours visible, même dans une classe de 70 élèves (RAPPORT.md §114, S12).</summary>
    public string ResumeLigne => ResumeMoyenne == "—"
        ? string.Empty
        : $"Moyenne {ResumeMoyenne} · Meilleure {ResumeMeilleure} · Plus faible {ResumePlusFaible} · Réussite {ResumeReussite}";

    private void NotifierBarre()
    {
        OnPropertyChanged(nameof(NombreModifications));
        OnPropertyChanged(nameof(ADesModifications));
        OnPropertyChanged(nameof(ADesErreurs));
        OnPropertyChanged(nameof(EnregistrerVisible));
        OnPropertyChanged(nameof(PeutEnregistrer));
        OnPropertyChanged(nameof(StatutBarre));
        OnPropertyChanged(nameof(ContexteModifiable));
        OnPropertyChanged(nameof(PeutAjouterEvaluation));
        OnPropertyChanged(nameof(RaisonActionImpossible));
        OnPropertyChanged(nameof(ARaisonActionImpossible));
        OnPropertyChanged(nameof(PeutLancerAction));
    }

    // =====================================================================================================
    // Enregistrement
    // =====================================================================================================

    [RelayCommand]
    private Task EnregistrerAsync() => EnregistrerCoeurAsync();

    /// <summary>Enregistre les seules cellules MODIFIÉES, en une transaction. Renvoie vrai si l'évaluation n'a plus rien en attente (enregistré, ou rien à enregistrer).</summary>
    private async Task<bool> EnregistrerCoeurAsync()
    {
        if (EvaluationSelectionnee is not { } evaluation)
        {
            return false;
        }

        FermerMessages();

        if (!PeutSaisir)
        {
            MessageEchec = GardeDroits.MessageRefus("saisir des notes");
            return false;
        }

        if (evaluation.EstVerrouillee)
        {
            MessageEchec = ReglesNote.MessageEvaluationVerrouillee(evaluation.Nom);
            return false;
        }

        if (!ADesModifications)
        {
            MessageConfirmation = "Aucune modification à enregistrer.";
            return true;
        }

        if (ADesErreurs)
        {
            MessageEchec = "Corrigez les notes signalées en rouge avant d'enregistrer.";
            return false;
        }

        var modifiees = Lignes.Where(l => l.EstModifiee).ToList();

        // Des notes DÉJÀ enregistrées vont changer : on montre « Avant → Après » avant d'écrire. Une première saisie n'a pas de modale.
        var dejaSaisies = modifiees.Where(l => l.EtatInitial != EtatNote.NonNote).ToList();
        if (dejaSaisies.Count > 0)
        {
            bool? confirme;
            try
            {
                confirme = await ServiceModal.Instance.OuvrirAsync(new ConfirmerModificationsNotesViewModel(
                    evaluation.Nom, dejaSaisies.Select(l => new ChangementNote(l.Nom, l.TexteInitial, l.TexteActuel)).ToList()));
            }
            catch (InvalidOperationException)
            {
                return false;
            }

            if (confirme != true)
            {
                return false;
            }
        }

        EstEnCoursEnregistrement = true;
        try
        {
            var lot = modifiees.Select(l => new NoteLotItemApiRequest(evaluation.Id, l.EleveId, l.Valeur, l.EstAbsent)).ToList();
            await _serviceNotes.EnregistrerNotesLotAsync(lot, CancellationToken.None);

            var nouvelles = modifiees.Count(l => l.EtatInitial == EtatNote.NonNote);
            var retirees = modifiees.Count(l => l.Etat == EtatNote.NonNote);
            var changees = modifiees.Count - nouvelles - retirees;

            foreach (var ligne in modifiees)
            {
                var ancienne = _notesEnregistrees.GetValueOrDefault((evaluation.Id, ligne.EleveId));
                _notesEnregistrees[(evaluation.Id, ligne.EleveId)] = new NoteApiDto(ancienne?.Id ?? Guid.Empty, evaluation.Id, ligne.EleveId, ligne.Valeur, ligne.EstAbsent);
                ligne.MarquerCommeEnregistree();
            }

            DernierEnregistrementLe = _maintenant();
            MessageConfirmation = MessageEnregistre(modifiees.Count, nouvelles, changees, retirees, DernierEnregistrementLe.Value);
            ConstruireVueEnsemble();
            RecalculerResume();
            NotifierBarre();
            return true;
        }
        catch (Exception ex)
        {
            MessageEchec = MessageEnregistrementEchoue(ex);
            return false;
        }
        finally
        {
            EstEnCoursEnregistrement = false;
        }
    }

    private static string MessageEnregistre(int total, int nouvelles, int modifiees, int retirees, DateTime quand)
    {
        var parties = new List<string>();
        if (nouvelles > 0)
        {
            parties.Add(nouvelles == 1 ? "1 nouvelle" : $"{nouvelles} nouvelles");
        }

        if (modifiees > 0)
        {
            parties.Add(modifiees == 1 ? "1 modifiée" : $"{modifiees} modifiées");
        }

        if (retirees > 0)
        {
            parties.Add(retirees == 1 ? "1 retirée" : $"{retirees} retirées");
        }

        return $"{(total == 1 ? "1 note enregistrée" : $"{total} notes enregistrées")} ({string.Join(", ", parties)}) à {quand:HH:mm}.";
    }

    /// <summary>Le message d'un enregistrement raté. Tout est atomique (une seule sauvegarde) : « aucune note n'a été modifiée » est exact. Les erreurs du Domaine et de l'Api portent un message écrit pour l'utilisateur ; toute autre panne reçoit un message générique.</summary>
    private static string MessageEnregistrementEchoue(Exception exception) => exception switch
    {
        DomainException or AppelApiEchoueException => $"L'enregistrement n'a pas abouti : {AvecPoint(exception.Message)} Vos saisies sont conservées à l'écran ; aucune note n'a été modifiée.",
        _ => "L'enregistrement n'a pas abouti. Vos saisies sont conservées à l'écran ; aucune note n'a été modifiée. Réessayez.",
    };

    private static string AvecPoint(string texte)
    {
        var propre = texte.Trim();
        return propre.Length == 0 || propre.EndsWith('.') || propre.EndsWith('!') || propre.EndsWith('?') ? propre : propre + ".";
    }

    /// <summary>Remet toutes les lignes dans leur état enregistré, après confirmation.</summary>
    [RelayCommand]
    private async Task AbandonnerModificationsAsync()
    {
        if (!ADesModifications)
        {
            return;
        }

        bool confirme;
        try
        {
            confirme = await ServiceModal.Instance.ConfirmerAsync(
                "Abandonner les modifications ?",
                NombreModifications == 1
                    ? "1 note saisie sera remise dans son état enregistré."
                    : $"{NombreModifications} notes saisies seront remises dans leur état enregistré.",
                _ => Task.CompletedTask, texteConfirmer: "Abandonner", texteAnnuler: "Continuer la saisie", destructif: true);
        }
        catch (InvalidOperationException)
        {
            return;
        }

        if (confirme)
        {
            AbandonnerSansConfirmation();
        }
    }

    private void AbandonnerSansConfirmation()
    {
        foreach (var ligne in Lignes.Where(l => l.EstModifiee))
        {
            ligne.Retablir();
        }

        FermerMessages();
        RecalculerResume();
        NotifierBarre();
    }

    // =====================================================================================================
    // Ajouter une évaluation
    // =====================================================================================================

    [RelayCommand]
    private async Task ImporterNotesAsync()
    {
        if (ClasseSelectionnee is not { } classe || MatiereSelectionnee is not { } matiere || PeriodeSelectionnee is not { } periode) return;
        if (!await PeutQuitterLEvaluationAsync()) return;
        FermerMessages();
        var importe = await ServiceModal.Instance.OuvrirAsync(new ImportNotes.ImporterNotesViewModel(
            classe.Classe.Id, classe.Classe.Nom, periode.Id, periode.Nom, matiere.Id, matiere.Nom, peutToutesMatieres: !SessionUtilisateur.EstEnseignant));
        if (importe == true) ChargementContexte = ChargerContexteAsync();
    }

    [RelayCommand]
    private async Task AjouterEvaluationAsync()
    {
        if (ClasseSelectionnee is not { } classe || MatiereSelectionnee is not { } matiere || PeriodeSelectionnee is not { } periode || _enseignantResolu is not { } enseignant)
        {
            return;
        }

        FermerMessages();

        if (!PeutCreerEvaluation)
        {
            MessageEchec = GardeDroits.MessageRefus("créer une évaluation");
            return;
        }

        if (!await PeutQuitterLEvaluationAsync())
        {
            return;
        }

        var modale = new NouvelleEvaluationViewModel(periode.Id, classe.Id, matiere.Id, enseignant, _typesEvaluation, _serviceEvaluations, periode.DateDebut, periode.DateFin) { ModeleSimple = ModeleSimple };
        Guid? creee;
        try
        {
            creee = await ServiceModal.Instance.OuvrirAsync(modale);
        }
        catch (InvalidOperationException)
        {
            return;
        }

        if (creee is { } id)
        {
            _evaluationAChoisir = id;
            ChargementContexte = ChargerContexteAsync();
            await ChargementContexte;
            MessageConfirmation = $"L'évaluation « {TexteNormalise.Nettoyer(modale.Nom)} » a été ajoutée à {classe.Libelle} · {matiere.Nom}.";
        }
    }

    // =====================================================================================================
    // Modifier l'évaluation (RAPPORT.md §114, S8)
    // =====================================================================================================

    [RelayCommand]
    private async Task ModifierEvaluationAsync()
    {
        if (EvaluationSelectionnee is not { } evaluation || PeriodeSelectionnee is not { } periode)
        {
            return;
        }

        FermerMessages();

        if (!PeutModifierEvaluation)
        {
            MessageEchec = evaluation.EstVerrouillee
                ? $"« {evaluation.Nom} » est verrouillée : elle ne peut plus être modifiée."
                : GardeDroits.MessageRefus("modifier une évaluation");
            return;
        }

        // Le barème borne les notes affichées : des notes non enregistrées sont d'abord enregistrées ou abandonnées.
        if (!await PeutQuitterLEvaluationAsync())
        {
            return;
        }

        var modale = new NouvelleEvaluationViewModel(evaluation, _typesEvaluation, _serviceEvaluations, periode.DateDebut, periode.DateFin) { ModeleSimple = ModeleSimple };
        Guid? modifiee;
        try
        {
            modifiee = await ServiceModal.Instance.OuvrirAsync(modale);
        }
        catch (InvalidOperationException)
        {
            return;
        }

        if (modifiee is { } id)
        {
            _evaluationAChoisir = id;
            ChargementContexte = ChargerContexteAsync();
            await ChargementContexte;
            MessageConfirmation = $"L'évaluation « {TexteNormalise.Nettoyer(modale.Nom)} » a été modifiée.";
        }
    }

    // =====================================================================================================
    // Neutraliser une note, annuler une évaluation (RAPPORT.md §120) — jamais de suppression : la trace est gardée
    // =====================================================================================================

    private static string MessageChoixEchoue(Exception exception, string repli) =>
        exception is DomainException or AppelApiEchoueException ? AvecPoint(exception.Message) : repli;

    /// <summary>Annule l'évaluation affichée, avec un motif obligatoire : elle reste visible mais ni elle ni ses notes ne comptent plus.</summary>
    [RelayCommand]
    private async Task AnnulerEvaluationAsync()
    {
        if (EvaluationSelectionnee is not { } evaluation || _serviceChoixNotes is null)
        {
            return;
        }

        FermerMessages();

        if (!PeutAnnulerEvaluation)
        {
            MessageEchec = evaluation.EstAnnulee
                ? $"« {evaluation.Nom} » est déjà annulée."
                : evaluation.EstBrouillon
                    ? GardeDroits.MessageRefus("annuler une évaluation")
                    : "Seule la direction peut annuler une évaluation soumise ou verrouillée.";
            return;
        }

        // Le chargement qui suit relit les notes : des saisies non enregistrées sont d'abord enregistrées ou abandonnées.
        if (!await PeutQuitterLEvaluationAsync())
        {
            return;
        }

        string? motif;
        try
        {
            motif = await ServiceModal.Instance.OuvrirAsync(new AnnulerEvaluationViewModel(evaluation.Nom));
        }
        catch (InvalidOperationException)
        {
            return;
        }

        if (motif is null)
        {
            return;
        }

        try
        {
            if (await AvecMotDePasseSiVerrouilleeAsync(evaluation, $"Annuler « {evaluation.Nom} » ?",
                    "L'évaluation est verrouillée : l'annuler retire ses notes des moyennes officielles. Le geste reste au journal d'audit.",
                    "Annuler l'évaluation", (mdp, ct) => _serviceChoixNotes.AnnulerEvaluationAsync(evaluation.Id, motif, ct, mdp)) != true)
                return;
        }
        catch (Exception ex)
        {
            MessageEchec = MessageChoixEchoue(ex, $"L'annulation de « {evaluation.Nom} » n'a pas abouti ; l'évaluation compte toujours. Réessayez.");
            return;
        }

        _evaluationAChoisir = evaluation.Id;
        ChargementContexte = ChargerContexteAsync();
        await ChargementContexte;
        MessageConfirmation = $"« {evaluation.Nom} » est annulée : ses notes ne comptent plus. Motif : {AvecPoint(motif)}";
    }

    /// <summary>Rouvre l'évaluation verrouillée pour corriger une erreur : motif et mot de passe retapé (RAPPORT.md §162).</summary>
    [RelayCommand]
    private async Task RouvrirEvaluationAsync()
    {
        if (EvaluationSelectionnee is not { } evaluation || _serviceReouverture is null)
        {
            return;
        }

        FermerMessages();

        if (!PeutRouvrirEvaluation)
        {
            MessageEchec = GardeDroits.MessageRefus("rouvrir une évaluation verrouillée");
            return;
        }

        // Les bulletins déjà générés ne se corrigent pas d'eux-mêmes : on le dit avant, pas après.
        // null = décompte impossible : on le dit, au lieu de laisser croire qu'aucun bulletin n'est touché.
        int? bulletins = null;
        if (ClasseSelectionnee is { } classe && PeriodeSelectionnee is { } periode)
        {
            try
            {
                bulletins = (await _serviceBulletins.ObtenirBulletinsAsync(classe.Classe.Id, periode.Id, null, CancellationToken.None)).Count;
            }
            catch (Exception)
            {
                // Le décompte n'est qu'un avertissement : la réouverture reste possible sans lui.
            }
        }

        var modale = new RouvrirEvaluationViewModel(evaluation.Nom, SessionUtilisateur.NomComplet ?? "votre compte", bulletins,
            (motDePasse, motif, ct) => _serviceReouverture.RouvrirAsync(evaluation.Id, motDePasse, motif, ct));
        bool? reussi;
        try
        {
            reussi = await ServiceModal.Instance.OuvrirAsync(modale);
        }
        catch (InvalidOperationException)
        {
            return;
        }

        if (reussi != true)
        {
            return;
        }

        _evaluationAChoisir = evaluation.Id;
        ChargementContexte = ChargerContexteAsync();
        await ChargementContexte;
        MessageConfirmation = bulletins is not 0
            ? $"« {evaluation.Nom} » est rouverte : corrigez les notes, verrouillez-la de nouveau, puis régénérez les bulletins de la période."
            : $"« {evaluation.Nom} » est rouverte : corrigez les notes, puis verrouillez-la de nouveau.";
    }

    /// <summary>Rétablit l'évaluation annulée : elle et ses notes comptent de nouveau.</summary>
    [RelayCommand]
    private async Task RetablirEvaluationAsync()
    {
        if (EvaluationSelectionnee is not { } evaluation || _serviceChoixNotes is null)
        {
            return;
        }

        FermerMessages();

        if (!PeutRetablirEvaluation)
        {
            MessageEchec = evaluation.EstBrouillon
                ? GardeDroits.MessageRefus("rétablir une évaluation")
                : "Seule la direction peut rétablir une évaluation soumise ou verrouillée.";
            return;
        }

        bool confirme;
        try
        {
            confirme = evaluation.EstVerrouillee
                ? await ServiceModal.Instance.OuvrirAsync(new MotDePasseRequisViewModel(
                    $"Rétablir « {evaluation.Nom} » ?",
                    "L'évaluation est verrouillée : ses notes compteront de nouveau dans les moyennes officielles. Le geste reste au journal d'audit.",
                    SessionUtilisateur.NomComplet ?? "votre compte", "Rétablir",
                    (mdp, ct) => _serviceChoixNotes.RetablirEvaluationAsync(evaluation.Id, ct, mdp))) == true
                : await ServiceModal.Instance.ConfirmerAsync(
                    "Rétablir l'évaluation ?",
                    $"« {evaluation.Nom} » et ses notes compteront de nouveau dans les moyennes.",
                    ct => _serviceChoixNotes.RetablirEvaluationAsync(evaluation.Id, ct),
                    texteConfirmer: "Rétablir");
        }
        catch (InvalidOperationException)
        {
            return;
        }

        if (!confirme)
        {
            return;
        }

        _evaluationAChoisir = evaluation.Id;
        ChargementContexte = ChargerContexteAsync();
        await ChargementContexte;
        MessageConfirmation = $"« {evaluation.Nom} » compte de nouveau : ses notes sont reprises dans les moyennes.";
    }

    /// <summary>Neutralise une note : elle reste visible, barrée, et ne compte plus. Le motif est obligatoire.</summary>
    private async Task NeutraliserNoteAsync(NoteSaisieLigne ligne)
    {
        if (_serviceChoixNotes is null || ligne.NoteId is not { } noteId)
        {
            return;
        }

        FermerMessages();

        if (!ligne.PeutNeutraliser)
        {
            MessageEchec = EvaluationSelectionnee is { EstVerrouillee: true }
                ? "Une fois l'évaluation verrouillée, seule la direction peut neutraliser une note."
                : GardeDroits.MessageRefus("neutraliser une note");
            return;
        }

        // Le chargement qui suit relit les notes : des saisies non enregistrées sont d'abord enregistrées ou abandonnées.
        if (!await PeutQuitterLEvaluationAsync())
        {
            return;
        }

        string? motif;
        try
        {
            motif = await ServiceModal.Instance.OuvrirAsync(new NeutraliserNoteViewModel(ligne.Nom, ligne.TexteInitial));
        }
        catch (InvalidOperationException)
        {
            return;
        }

        if (motif is null)
        {
            return;
        }

        try
        {
            if (await AvecMotDePasseSiVerrouilleeAsync(EvaluationSelectionnee, $"Neutraliser la note de {ligne.Nom} ?",
                    "L'évaluation est verrouillée : la note sortira des moyennes officielles. Le geste reste au journal des notes.",
                    "Neutraliser", (mdp, ct) => _serviceChoixNotes.NeutraliserNoteAsync(noteId, motif, ct, mdp)) != true)
                return;
        }
        catch (Exception ex)
        {
            MessageEchec = MessageChoixEchoue(ex, "La neutralisation n'a pas abouti ; la note compte toujours. Réessayez.");
            return;
        }

        _evaluationAChoisir = EvaluationSelectionnee?.Id;
        ChargementContexte = ChargerContexteAsync();
        await ChargementContexte;
        MessageConfirmation = $"La note de {ligne.Nom} ({ligne.TexteInitial}) est neutralisée : elle ne compte plus. Motif : {AvecPoint(motif)}";
    }

    /// <summary>Exécute un geste sur les notes. Évaluation verrouillée : le mot de passe retapé est demandé d'abord (RAPPORT.md §164),
    /// la fenêtre gère elle-même un mauvais mot de passe ; renvoie faux si la personne renonce. Sinon le geste part tout de suite (ses
    /// erreurs remontent à l'appelant, comme avant).</summary>
    private static async Task<bool> AvecMotDePasseSiVerrouilleeAsync(EvaluationPuce? evaluation, string titre, string consigne, string confirmer,
        Func<string?, CancellationToken, Task> geste)
    {
        if (evaluation is not { EstVerrouillee: true })
        {
            await geste(null, CancellationToken.None);
            return true;
        }

        try
        {
            return await ServiceModal.Instance.OuvrirAsync(new MotDePasseRequisViewModel(titre, consigne, SessionUtilisateur.NomComplet ?? "votre compte",
                confirmer, (mdp, ct) => geste(mdp, ct))) == true;
        }
        catch (InvalidOperationException)
        {
            return false; // une autre fenêtre est déjà ouverte
        }
    }

    /// <summary>Rétablit une note neutralisée : elle compte de nouveau.</summary>
    private async Task RetablirNoteNeutraliseeAsync(NoteSaisieLigne ligne)
    {
        if (_serviceChoixNotes is null || ligne.NoteId is not { } noteId)
        {
            return;
        }

        FermerMessages();

        if (!ligne.PeutRetablirNeutralisation)
        {
            MessageEchec = EvaluationSelectionnee is { EstVerrouillee: true }
                ? "Une fois l'évaluation verrouillée, seule la direction peut rétablir une note."
                : GardeDroits.MessageRefus("rétablir une note");
            return;
        }

        if (!await PeutQuitterLEvaluationAsync())
        {
            return;
        }

        try
        {
            if (await AvecMotDePasseSiVerrouilleeAsync(EvaluationSelectionnee, $"Rétablir la note de {ligne.Nom} ?",
                    "L'évaluation est verrouillée : la note comptera de nouveau dans les moyennes officielles. Le geste reste au journal des notes.",
                    "Rétablir", (mdp, ct) => _serviceChoixNotes.RetablirNoteAsync(noteId, ct, mdp)) != true)
                return;
        }
        catch (Exception ex)
        {
            MessageEchec = MessageChoixEchoue(ex, "Le rétablissement n'a pas abouti ; la note reste neutralisée. Réessayez.");
            return;
        }

        _evaluationAChoisir = EvaluationSelectionnee?.Id;
        ChargementContexte = ChargerContexteAsync();
        await ChargementContexte;
        MessageConfirmation = $"La note de {ligne.Nom} ({ligne.TexteInitial}) compte de nouveau.";
    }

    // =====================================================================================================
    // Verrouiller (soumettre / valider)
    // =====================================================================================================

    [RelayCommand]
    private async Task VerrouillerAsync()
    {
        if (EvaluationSelectionnee is not { } evaluation || ModeAction is not { } mode)
        {
            if (EvaluationSelectionnee is { EstAValider: true } && !PeutValider)
            {
                MessageEchec = $"« {EvaluationSelectionnee.Nom} » attend la validation de la direction. {GardeDroits.MessageRefus("valider une évaluation")}";
            }
            else if (EvaluationSelectionnee is { EstBrouillon: true } && !PeutSoumettre)
            {
                MessageEchec = GardeDroits.MessageRefus("soumettre une évaluation");
            }

            return;
        }

        FermerMessages();

        var verbe = mode == ModeVerrouillage.Valider ? "valider" : mode == ModeVerrouillage.Soumettre ? "soumettre" : "verrouiller";

        if (ADesModifications)
        {
            MessageEchec = $"Enregistrez vos modifications avant de {verbe} « {evaluation.Nom} ».";
            return;
        }

        var notes = Lignes.Count(l => l.Etat == EtatNote.Note);
        var absents = Lignes.Count(l => l.Etat == EtatNote.Absent);
        var manquantes = Lignes.Count - notes - absents;
        if (notes + absents == 0)
        {
            MessageEchec = $"« {evaluation.Nom} » ne contient aucune note : il n'y a rien à {verbe}.";
            return;
        }

        var recapitulatif = new List<string> { notes == 1 ? "1 note saisie" : $"{notes} notes saisies" };
        if (absents > 0)
        {
            recapitulatif.Add(absents == 1 ? "1 absent (compté 0)" : $"{absents} absents (comptés 0)");
        }

        if (manquantes > 0)
        {
            recapitulatif.Add(manquantes == 1 ? "1 manquante (non comptée)" : $"{manquantes} manquantes (non comptées)");
        }

        recapitulatif.Add($"Moyenne de l'évaluation : {ResumeMoyenne}");

        var avertissements = new List<string>();
        if (manquantes > 0)
        {
            avertissements.Add(manquantes == 1
                ? "1 élève n'a pas de note : elle ne comptera pas dans la moyenne."
                : $"{manquantes} élèves n'ont pas de note : elles ne compteront pas dans la moyenne.");
        }

        var peutSoumettre = PeutSoumettre;
        var peutValider = PeutValider;
        var estBrouillon = evaluation.EstBrouillon;
        var modale = new VerrouillerEvaluationViewModel(mode, evaluation.Nom, recapitulatif, avertissements, async ct =>
        {
            // Idempotent : « soumettre » est sans effet sur une évaluation déjà soumise, « valider » sur une déjà validée. Une reprise après un échec à mi-chemin repart donc là où elle s'est arrêtée.
            if (estBrouillon && peutSoumettre)
            {
                await _serviceEvaluations.SoumettreEvaluationAsync(evaluation.Id, ct);
            }

            if (peutValider && mode != ModeVerrouillage.Soumettre)
            {
                await _serviceEvaluations.ValiderEvaluationAsync(evaluation.Id, ct);
            }
        });

        bool? reussi;
        try
        {
            reussi = await ServiceModal.Instance.OuvrirAsync(modale);
        }
        catch (InvalidOperationException)
        {
            return;
        }

        // Quel que soit le résultat, l'état des évaluations est relu : si la soumission a réussi et la validation échoué, l'évaluation affiche déjà « À valider ».
        _evaluationAChoisir = evaluation.Id;
        ChargementContexte = ChargerContexteAsync();
        await ChargementContexte;

        if (reussi == true)
        {
            MessageConfirmation = mode switch
            {
                ModeVerrouillage.Soumettre => $"« {evaluation.Nom} » est soumise à validation.",
                ModeVerrouillage.Valider => $"« {evaluation.Nom} » est validée. Ses notes comptent désormais dans les moyennes.",
                _ => $"« {evaluation.Nom} » est verrouillée. Ses notes comptent désormais dans les moyennes.",
            };
        }
    }

    // =====================================================================================================
    // Historique
    // =====================================================================================================

    [RelayCommand]
    private Task VoirHistoriqueEvaluationAsync() => OuvrirHistoriqueAsync(null, null);

    [RelayCommand]
    private Task VoirHistoriqueNoteAsync(NoteSaisieLigne? ligne) => ligne is null ? Task.CompletedTask : OuvrirHistoriqueAsync(ligne.EleveId, ligne.Nom);

    private async Task OuvrirHistoriqueAsync(Guid? eleveId, string? nomEleve)
    {
        if (EvaluationSelectionnee is not { } evaluation)
        {
            return;
        }

        FermerMessages();

        if (_serviceHistorique is null)
        {
            MessageEchec = "L'historique n'est pas disponible sur ce poste.";
            return;
        }

        const int limite = 200;
        IReadOnlyList<EntreeHistoriqueNote> entrees;
        try
        {
            entrees = await _serviceHistorique.ObtenirHistoriqueAsync(evaluation.Id, eleveId, limite + 1, CancellationToken.None);
        }
        catch (Exception)
        {
            // Toute panne de lecture (même une InvalidOperationException de la base) a son message : jamais avalée en silence.
            MessageEchec = "L'historique n'a pas pu être chargé. Réessayez.";
            return;
        }

        var nomsEleves = _eleves.ToDictionary(e => e.Id, e => $"{e.Prenom} {e.Nom}");
        var lignes = entrees.Take(limite)
            .Select(e => LigneHistorique.Depuis(e, eleveId is null ? nomsEleves.GetValueOrDefault(e.EleveId) : null))
            .ToList();

        var titre = nomEleve is null ? $"Historique · {evaluation.Nom}" : $"Historique · {nomEleve}";
        var sousTitre = nomEleve is null ? $"Notes de « {evaluation.Nom} »" : $"Note de {nomEleve} dans « {evaluation.Nom} »";
        try
        {
            await ServiceModal.Instance.OuvrirAsync(new HistoriqueNotesViewModel(titre, sousTitre, lignes, entrees.Count > limite));
        }
        catch (InvalidOperationException)
        {
            // Une autre modale est déjà ouverte : rien à faire.
        }
    }

    // =====================================================================================================
    // Vue d'ensemble de la matière (lecture seule)
    // =====================================================================================================

    [RelayCommand]
    private void AfficherSaisie() => ModeVueEnsemble = false;

    [RelayCommand]
    private void AfficherVueEnsemble() => ModeVueEnsemble = true;

    /// <summary>Construit la vue d'ensemble d'après les notes ENREGISTRÉES : une colonne par évaluation, la moyenne provisoire (toutes les évaluations) et la moyenne officielle (verrouillées seulement, celle du bulletin).</summary>
    private void ConstruireVueEnsemble()
    {
        LignesVueEnsemble.Clear();
        EleveDetail = null;
        var evaluations = Evaluations.ToList();
        var annulees = evaluations.Count(e => e.EstAnnulee);
        var comptees = evaluations.Count - annulees;
        var retenues = evaluations.Count(e => e.EstVerrouillee && !e.EstAnnulee);
        VueEnsembleRetenues = evaluations.Count == 0
            ? string.Empty
            : $"{retenues} évaluation{(retenues > 1 ? "s" : string.Empty)} verrouillée{(retenues > 1 ? "s" : string.Empty)} sur {comptees} dans la moyenne officielle"
              + (annulees > 0 ? $" · {annulees} annulée{(annulees > 1 ? "s" : string.Empty)} (barrée{(annulees > 1 ? "s" : string.Empty)}, ne compte{(annulees > 1 ? "nt" : string.Empty)} pas)" : string.Empty);

        var moyennesProvisoires = new List<decimal>();
        foreach (var eleve in _roster)
        {
            var cellules = new List<CelluleLecture>();
            var elements = new List<(ElementMoyenne Element, bool Verrouillee)>();
            foreach (var evaluation in evaluations)
            {
                if (_notesEnregistrees.TryGetValue((evaluation.Id, eleve.Id), out var note))
                {
                    var etat = ReglesNote.Etat(note.Valeur, note.Absent);
                    // Une note neutralisée ou d'une évaluation annulée reste visible, barrée, mais ne compte dans aucune moyenne (RAPPORT.md §120).
                    var neComptePas = note.Neutralisee || evaluation.EstAnnulee;
                    cellules.Add(etat switch
                    {
                        EtatNote.Absent => new CelluleLecture("Abs.", true, false, neComptePas),
                        EtatNote.Note => new CelluleLecture(CalculsNotes.FormaterNote(note.Valeur!.Value), false, false, neComptePas),
                        _ => new CelluleLecture("—", false, true),
                    });
                    if (!neComptePas)
                    {
                        elements.Add((new ElementMoyenne(note.Absent ? null : note.Valeur, note.Absent, evaluation.Bareme, evaluation.Coefficient), evaluation.EstVerrouillee));
                    }
                }
                else
                {
                    cellules.Add(new CelluleLecture("—", false, true));
                }
            }

            var provisoire = CalculsNotes.Moyenne(elements.Select(e => e.Element));
            var officielle = CalculsNotes.Moyenne(elements.Where(e => e.Verrouillee).Select(e => e.Element));
            if (provisoire is { } m)
            {
                moyennesProvisoires.Add(m);
            }

            LignesVueEnsemble.Add(new LigneVueEnsemble(
                eleve.Id, $"{eleve.Prenom} {eleve.Nom}", CalculerInitiales(eleve.Prenom, eleve.Nom), eleve.MatriculeAffiche,
                cellules, CalculsNotes.FormaterMoyenne(provisoire), CalculsNotes.FormaterMoyenne(officielle)));
        }

        VueEnsembleMoyenne = moyennesProvisoires.Count > 0 ? $"{CalculsNotes.FormaterMoyenne(moyennesProvisoires.Average())} / 20" : "—";
        VueEnsembleMeilleure = moyennesProvisoires.Count > 0 ? $"{CalculsNotes.FormaterMoyenne(moyennesProvisoires.Max())} / 20" : "—";
        VueEnsemblePlusFaible = moyennesProvisoires.Count > 0 ? $"{CalculsNotes.FormaterMoyenne(moyennesProvisoires.Min())} / 20" : "—";
        ConstruireStatistiquesEvaluations(evaluations);
        OnPropertyChanged(nameof(VueEnsembleAffichee));
        MoteurVueEnsemble = AppliquerMoteurAsync();
    }

    /// <summary>La dernière mise à jour par le moteur (tests : à attendre avant de lire les moyennes).</summary>
    public Task MoteurVueEnsemble { get; private set; } = Task.CompletedTask;

    /// <summary>Travail 21a : les moyennes de la vue d'ensemble viennent du MOTEUR UNIQUE (même modèle, mêmes composantes que le bulletin), lues sur le poste.
    /// Provisoire = toutes les évaluations non annulées ; officielle = validées seulement. Si le moteur ne peut pas calculer, l'affichage immédiat (même règle
    /// sans composantes) reste en place.</summary>
    private async Task AppliquerMoteurAsync()
    {
        _lignesMoteur.Clear();
        if (_serviceApercu is null || ClasseSelectionnee is not { } classe || MatiereSelectionnee is not { } matiere || PeriodeSelectionnee is not { } periode)
        {
            return;
        }

        var jeton = ++_jetonMoteur;
        try
        {
            var provisoire = await _serviceApercu.CalculerAsync(classe.Classe.Id, periode.Id, CancellationToken.None, matiere.Id, inclureNonValidees: true);
            var officielle = await _serviceApercu.CalculerAsync(classe.Classe.Id, periode.Id, CancellationToken.None, matiere.Id);
            if (jeton != _jetonMoteur)
            {
                return;
            }

            ModeleSimple = provisoire.Modele.Calcul.MoyenneComposante == ModeMoyenneComposante.Simple;
            var moyennes = new List<decimal>();
            for (var i = 0; i < LignesVueEnsemble.Count; i++)
            {
                var ligne = LignesVueEnsemble[i];
                var p = LigneMoteur(provisoire, ligne.EleveId, matiere.Id);
                var o = LigneMoteur(officielle, ligne.EleveId, matiere.Id);
                if (p is not null)
                {
                    _lignesMoteur[ligne.EleveId] = p;
                }

                if (p?.Moyenne is { } m)
                {
                    moyennes.Add(m);
                }

                LignesVueEnsemble[i] = ligne with { MoyenneProvisoire = CalculsNotes.FormaterMoyenne(p?.Moyenne), MoyenneOfficielle = CalculsNotes.FormaterMoyenne(o?.Moyenne) };
            }

            VueEnsembleMoyenne = moyennes.Count > 0 ? $"{CalculsNotes.FormaterMoyenne(moyennes.Average())} / 20" : "—";
            VueEnsembleMeilleure = moyennes.Count > 0 ? $"{CalculsNotes.FormaterMoyenne(moyennes.Max())} / 20" : "—";
            VueEnsemblePlusFaible = moyennes.Count > 0 ? $"{CalculsNotes.FormaterMoyenne(moyennes.Min())} / 20" : "—";
        }
        catch (Exception)
        {
            // Le calcul détaillé est un plus : en cas de panne, l'affichage immédiat reste juste (même règle sans composantes) ; on le dit sans jargon.
            if (jeton == _jetonMoteur)
            {
                MessageEchec = "Les moyennes détaillées n'ont pas pu être calculées. Les moyennes affichées comptent toutes les notes à part égale de leur poids.";
            }
        }
    }

    private static LigneMatiereCalculee? LigneMoteur(ApercuBulletinClasse apercu, Guid eleveId, Guid matiereId)
    {
        var eleve = apercu.Resultat.Eleve(eleveId);
        return eleve?.Lignes.FirstOrDefault(l => l.MatiereId == matiereId) ?? (eleve?.Conduite?.MatiereId == matiereId ? eleve.Conduite : null);
    }

    /// <summary>Travail 21c : moyenne, plus forte, plus faible et réussite (≥ 10/20) de chaque évaluation, sur les notes enregistrées qui comptent.</summary>
    private void ConstruireStatistiquesEvaluations(IReadOnlyList<EvaluationPuce> evaluations)
    {
        StatistiquesEvaluations.Clear();
        foreach (var evaluation in evaluations)
        {
            var notes = new List<decimal>();
            if (!evaluation.EstAnnulee)
            {
                foreach (var eleve in _roster)
                {
                    if (_notesEnregistrees.TryGetValue((evaluation.Id, eleve.Id), out var note) && !note.Neutralisee)
                    {
                        if (note.Absent)
                        {
                            notes.Add(0m);
                        }
                        else if (note.Valeur is { } v)
                        {
                            notes.Add(v);
                        }
                    }
                }
            }

            StatistiquesEvaluations.Add(StatistiquesDe(notes, evaluation.Bareme));
        }
    }

    public static StatistiqueEvaluation StatistiquesDe(IReadOnlyList<decimal> notes, decimal bareme)
    {
        if (notes.Count == 0 || bareme <= 0)
        {
            return new StatistiqueEvaluation("—", "—", "—", "—");
        }

        var reussite = notes.Count(n => n / bareme * 20m >= 10m) * 100m / notes.Count;
        return new StatistiqueEvaluation(
            CalculsNotes.FormaterMoyenne(notes.Average()), CalculsNotes.FormaterNote(notes.Max()), CalculsNotes.FormaterNote(notes.Min()),
            $"{Math.Round(reussite, 0, MidpointRounding.AwayFromZero)} %");
    }

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }

    // =====================================================================================================
    // Onglet « Bulletins »
    // =====================================================================================================

    [RelayCommand]
    private Task ReessayerBulletinsAsync()
    {
        ChargementBulletins = ChargerBulletinsAsync();
        return ChargementBulletins;
    }

    private async Task ChargerBulletinsAsync()
    {
        var generation = Interlocked.Increment(ref _generationBulletins);
        LignesBulletins.Clear();
        ErreurBulletins = null;

        if (PeriodeSelectionnee is not { } periode || _classes.Count == 0)
        {
            StatBulletinsGeneres = "—";
            StatClassesPubliees = "—";
            return;
        }

        EstChargementBulletins = true;
        try
        {
            var bulletins = await _serviceBulletins.ObtenirBulletinsAsync(null, periode.Id, null, CancellationToken.None);
            var evaluationsPeriode = (await _serviceEvaluations.ObtenirEvaluationsAsync(CancellationToken.None)).Where(e => e.PeriodeId == periode.Id).ToList();
            if (generation != Volatile.Read(ref _generationBulletins))
            {
                return;
            }

            // Seules les classes de l'année de la période comptent (avant, toutes les classes de toutes les années gonflaient les totaux).
            var classesAnnee = _classes.Where(c => c.AnneeScolaireId == periode.AnneeScolaireId).OrderBy(c => c.Nom, StringComparer.OrdinalIgnoreCase).ToList();
            var idsClasses = classesAnnee.Select(c => c.Id).ToHashSet();
            var bulletinsAnnee = bulletins.Where(b => idsClasses.Contains(b.ClasseId)).ToList();
            var bulletinsParClasse = bulletinsAnnee.GroupBy(b => b.ClasseId).ToDictionary(g => g.Key, g => g.ToList());
            var inscriptionsParClasse = _inscriptions.Where(i => i.AnneeScolaireId == periode.AnneeScolaireId)
                .GroupBy(i => i.ClasseId).ToDictionary(g => g.Key, g => g.Select(i => i.EleveId).ToHashSet());

            // Travail 22a/22c : l'avancement. Les évaluations sont déjà restreintes au périmètre d'un enseignant ; ses cours aussi.
            var perimetre = await PerimetreSession.ObtenirAsync(CancellationToken.None);
            var cours = _affectations.Where(a => a.AnneeScolaireId == periode.AnneeScolaireId && idsClasses.Contains(a.ClasseId)
                    && (perimetre is null || perimetre.PeutNoter(a.ClasseId, a.MatiereId)))
                .Select(a => (a.ClasseId, a.MatiereId)).ToHashSet();
            var classesVisibles = classesAnnee.Where(c => perimetre is null || cours.Any(k => k.ClasseId == c.Id)).ToList();
            var idsMatieres = cours.Select(k => k.MatiereId).ToHashSet();
            var matieresGrille = _matieres.Where(m => idsMatieres.Contains(m.Id)).OrderBy(m => m.Nom, StringComparer.OrdinalIgnoreCase).Select(m => (m.Id, m.Nom)).ToList();
            var statuts = new Dictionary<Guid, string>();

            int totalAvecBulletin = 0, totalEleves = 0;
            var lignes = new List<ClasseBulletinLigne>();
            foreach (var classe in classesVisibles)
            {
                var inscrits = inscriptionsParClasse.GetValueOrDefault(classe.Id) ?? [];
                var bulletinsClasse = bulletinsParClasse.GetValueOrDefault(classe.Id, []);
                // Élèves inscrits ayant au moins un bulletin (versions et fichiers régénérés ne comptent qu'une fois) : jamais plus que l'effectif.
                var elevesAvecBulletin = bulletinsClasse.Select(b => b.EleveId).Where(inscrits.Contains).Distinct().Count();
                totalAvecBulletin += elevesAvecBulletin;
                totalEleves += inscrits.Count;
                var moyenneClasse = bulletinsClasse.Select(b => b.Synthese?.MoyenneClasse).FirstOrDefault(m => m.HasValue);

                var statut = bulletinsClasse.Count == 0 ? ClasseBulletinLigne.LibelleNonGenere
                    : bulletinsClasse.All(b => b.Statut == StatutBulletinApi.Publie) ? ClasseBulletinLigne.LibellePublies
                    : bulletinsClasse.Any(b => b.Statut == StatutBulletinApi.Publie) ? ClasseBulletinLigne.LibellePartiellementPublies
                    : ClasseBulletinLigne.LibelleGeneres;

                statuts[classe.Id] = statut;
                // Élèves passés dans une autre classe après la génération : leurs bulletins restent visibles avec « Voir ».
                var elevesPartis = bulletinsClasse.Select(b => b.EleveId).Where(e => !inscrits.Contains(e)).Distinct().Count();
                lignes.Add(new ClasseBulletinLigne(
                    classe.Id, classe.Nom, inscrits.Count, elevesAvecBulletin, moyenneClasse is { } m ? CalculsNotes.FormaterMoyenne(m) : "—", statut,
                    NombreElevesPartis: elevesPartis));
            }

            _avancement = CalculAvancement.Calculer(classesVisibles.Select(c => (c.Id, c.Nom)).ToList(), matieresGrille, cours, evaluationsPeriode, statuts);
            var parClasse = _avancement.ToDictionary(a => a.ClasseId);
            foreach (var ligne in lignes)
            {
                var a = parClasse[ligne.ClasseId];
                var incomplete = a.Etape is EtapeClasse.Saisie or EtapeClasse.Validation;
                var ceQuiManque = ligne.Effectif == 0 ? ClasseBulletinLigne.LibelleAucunEleve
                    : ligne.AAuMoinsUnBulletin ? string.Empty : a.CeQuiManque;
                LignesBulletins.Add(ligne with { CeQuiManque = ceQuiManque, Incomplete = incomplete });
            }

            Pipeline.Clear();
            foreach (var etape in CalculAvancement.Pipeline(_avancement))
            {
                Pipeline.Add(etape);
            }

            MatieresAvancement.Clear();
            foreach (var (_, nom) in matieresGrille)
            {
                MatieresAvancement.Add(nom);
            }

            PhraseAvancement = CalculAvancement.PhraseAction(_avancement);
            AppliquerFiltreAvancement();

            StatBulletinsGeneres = $"{totalAvecBulletin} / {totalEleves}";
            StatClassesPubliees = $"{bulletinsParClasse.Count(kv => kv.Value.All(b => b.Statut == StatutBulletinApi.Publie))} / {classesAnnee.Count}";
        }
        catch (Exception)
        {
            if (generation == Volatile.Read(ref _generationBulletins))
            {
                ErreurBulletins = $"Les bulletins de {periode.Nom} n'ont pas pu être chargés.";
            }
        }
        finally
        {
            if (generation == Volatile.Read(ref _generationBulletins))
            {
                EstChargementBulletins = false;
            }
        }
    }

    /// <summary>« Générer » / « Régénérer » (tableau « Génération par classe ») : régénère d'abord les synthèses de période puis les bulletins — les deux étapes sont un préalable technique l'une de l'autre côté serveur, l'écran
    /// les présente comme une seule action. Contrôles AVANT d'écrire : droit, hors ligne, au moins une évaluation verrouillée, avertissements (évaluations non verrouillées, modifications du poste pas encore synchronisées) et
    /// confirmation quand il existe déjà des bulletins.</summary>
    [RelayCommand]
    private async Task GenererPourClasseAsync(ClasseBulletinLigne? ligne)
    {
        if (ligne is null || PeriodeSelectionnee is not { } periode)
        {
            return;
        }

        FermerMessages();

        if (!PeutGenererBulletins)
        {
            MessageEchec = GardeDroits.MessageRefus("générer les bulletins");
            return;
        }

        if (GenerationHorsLigne)
        {
            MessageEchec = "La génération des bulletins demande une connexion. Vos notes sont enregistrées sur ce poste ; réessayez une fois connecté.";
            return;
        }

        IReadOnlyList<EvaluationApiDto> evaluations;
        try
        {
            evaluations = (await _serviceEvaluations.ObtenirEvaluationsAsync(CancellationToken.None))
                .Where(e => e.ClasseId == ligne.ClasseId && e.PeriodeId == periode.Id)
                .ToList();
        }
        catch (Exception)
        {
            MessageEchec = $"La génération des bulletins de {ligne.Classe} n'a pas pu démarrer : les évaluations n'ont pas pu être lues. Réessayez.";
            return;
        }

        var verrouillees = evaluations.Count(e => e.Statut == StatutEvaluationApi.Validee);
        var nonVerrouillees = evaluations.Count - verrouillees;
        if (verrouillees == 0)
        {
            MessageEchec = $"Aucune évaluation n'est verrouillée pour {ligne.Classe} sur {periode.Nom} : il n'y a rien à calculer. Verrouillez d'abord les évaluations dans l'onglet « Saisie des notes ».";
            return;
        }

        var forcee = false;
        var avertissements = new List<string>();
        if (nonVerrouillees > 0)
        {
            avertissements.Add(nonVerrouillees == 1
                ? "1 évaluation n'est pas verrouillée : elle ne comptera pas dans les bulletins."
                : $"{nonVerrouillees} évaluations ne sont pas verrouillées : elles ne compteront pas dans les bulletins.");
        }

        var enAttente = await LireModificationsEnAttenteAsync();
        if (enAttente > 0)
        {
            avertissements.Add(enAttente == 1
                ? "1 modification de ce poste n'est pas encore synchronisée : le bulletin pourrait ne pas en tenir compte."
                : $"{enAttente} modifications de ce poste ne sont pas encore synchronisées : le bulletin pourrait ne pas en tenir compte.");
        }

        // Travail 22b : classe incomplète → UNE fenêtre qui dit ce qui manque, « Compléter d'abord » (choix par défaut) ou « Générer quand même » ; ce choix est journalisé.
        if (ligne.Incomplete && !ligne.AAuMoinsUnBulletin)
        {
            bool generer;
            try
            {
                generer = await ServiceModal.Instance.ConfirmerAsync(
                    $"{ligne.Classe} n'est pas complète",
                    string.Join(" ", new[] { AvecPoint(ligne.CeQuiManque) }.Concat(avertissements).Where(t => !string.IsNullOrWhiteSpace(t))),
                    _ => Task.CompletedTask, texteConfirmer: "Générer quand même", texteAnnuler: "Compléter d'abord");
            }
            catch (InvalidOperationException)
            {
                return;
            }

            if (!generer)
            {
                return;
            }

            forcee = true;
        }
        else if (ligne.AAuMoinsUnBulletin || avertissements.Count > 0)
        {
            var message = new StringBuilder();
            if (ligne.AAuMoinsUnBulletin)
            {
                message.Append("De nouvelles versions des bulletins de cette période vont être créées : les moyennes et les rangs sont recalculés, et les bulletins déjà publiés passent à l'état « Corrigé ».");
            }

            foreach (var avertissement in avertissements)
            {
                message.Append(message.Length > 0 ? " " : string.Empty).Append(avertissement);
            }

            bool confirme;
            try
            {
                confirme = await ServiceModal.Instance.ConfirmerAsync(
                    $"{ligne.LibelleBouton} les bulletins de {ligne.Classe} ?", message.ToString(), _ => Task.CompletedTask, texteConfirmer: ligne.LibelleBouton);
            }
            catch (InvalidOperationException)
            {
                return;
            }

            if (!confirme)
            {
                return;
            }
        }

        EstChargementBulletins = true;
        try
        {
            var ct = CancellationToken.None;
            await _serviceSynthesesPeriode.GenererSynthesesAsync(ligne.ClasseId, periode.Id, ct);
            await _serviceBulletins.GenererBulletinsAsync(ligne.ClasseId, periode.Id, ct);
            if (forcee)
            {
                JournaliserGenerationIncomplete(ligne, periode);
            }

            ChargementBulletins = ChargerBulletinsAsync();
            await ChargementBulletins;
            var generes = LignesBulletins.FirstOrDefault(l => l.ClasseId == ligne.ClasseId)?.NombreBulletins ?? 0;
            MessageConfirmation = generes > 0
                ? $"Les bulletins de {ligne.Classe} sont générés ({generes})."
                : $"Les bulletins de {ligne.Classe} sont générés.";
        }
        catch (Exception ex)
        {
            MessageEchec = MessageGenerationEchouee(ligne.Classe, ex);
            EstChargementBulletins = false;
        }
    }

    private static void JournaliserGenerationIncomplete(ClasseBulletinLigne ligne, PeriodeNotationApiDto periode)
    {
        try
        {
            using var contexte = GenieSoft.Client.Data.GenieSoftLocalDbContext.OuvrirBaseParDefaut();
            JournalAuditDecisions.Ajouter(contexte, GenieSoft.Domain.Common.ActionsAudit.GenerationBulletinsIncomplete, "Classe", ligne.ClasseId,
                new Dictionary<string, object?> { ["classe"] = ligne.Classe, ["periode"] = periode.Nom, ["manque"] = ligne.CeQuiManque },
                module: GenieSoft.Domain.Common.ModulesAudit.Notes);
            contexte.SaveChanges();
        }
        catch (Exception)
        {
            // La trace ne doit jamais faire échouer une génération déjà faite.
        }
    }

    private static string MessageGenerationEchouee(string classe, Exception exception) => exception switch
    {
        AppelApiEchoueException or DomainException => $"La génération des bulletins de {classe} n'a pas abouti : {AvecPoint(exception.Message)}",
        System.Net.Http.HttpRequestException or TaskCanceledException =>
            $"La génération des bulletins de {classe} demande une connexion. Vos notes sont enregistrées sur ce poste ; réessayez une fois connecté.",
        _ => $"La génération des bulletins de {classe} n'a pas abouti. Réessayez.",
    };

    private async Task<int> LireModificationsEnAttenteAsync()
    {
        if (_serviceChangements is null)
        {
            return 0;
        }

        try
        {
            return await _serviceChangements.ObtenirNombreEnAttenteAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            // Un compteur illisible ne doit pas empêcher de générer : on n'avertit simplement pas.
            return 0;
        }
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>« Voir » (menu de chaque ligne du tableau « Génération par classe ») : ouvre la liste des élèves de la classe et leur bulletin.</summary>
    [RelayCommand]
    private async Task VoirBulletinsClasseAsync(ClasseBulletinLigne? ligne)
    {
        if (ligne is null || PeriodeSelectionnee is not { } periode)
        {
            return;
        }

        IReadOnlyList<BulletinApiDto> bulletins;
        try
        {
            bulletins = await _serviceBulletins.ObtenirBulletinsAsync(ligne.ClasseId, periode.Id, null, CancellationToken.None);
        }
        catch (Exception)
        {
            // Toute panne de lecture (même une InvalidOperationException de la base) a son message : jamais avalée en silence.
            MessageEchec = $"Les bulletins de {ligne.Classe} n'ont pas pu être chargés. Réessayez.";
            return;
        }

        var elevesParId = _eleves.ToDictionary(e => e.Id);
        // Classe actuelle des élèves qui ne sont plus dans cette classe, affichée « passé en … » dans la liste.
        var nomsClasses = _classes.ToDictionary(c => c.Id, c => c.Nom);
        var classesActuelles = _inscriptions.Where(i => i.ClasseId != ligne.ClasseId && i.AnneeScolaireId == periode.AnneeScolaireId
                && bulletins.Any(b => b.EleveId == i.EleveId) && nomsClasses.ContainsKey(i.ClasseId))
            .GroupBy(i => i.EleveId).ToDictionary(g => g.Key, g => nomsClasses[g.First().ClasseId]);
        var vm = new ClasseBulletinsApercuViewModel(ligne.Classe, bulletins, elevesParId, classesActuelles);
        (Guid BulletinId, Guid EleveId)? resultat;
        try
        {
            resultat = await ServiceModal.Instance.OuvrirAsync(vm);
        }
        catch (InvalidOperationException)
        {
            // Une autre modale est déjà ouverte.
            return;
        }

        if (resultat is { } cible)
        {
            // Retour et fil d'Ariane ramènent ici, et « précédent / suivant » parcourt la classe dans l'ordre de la liste (§114, E15-E16).
            ContexteBulletin.Ouvrir(cible, new OrigineBulletin("notes", "Notes & bulletins"),
                vm.Lignes.Select(l => (l.BulletinId, l.EleveId)).ToList());
            NavigationDemandee?.Invoke(this, "bulletin");
        }
    }

    /// <summary>Le bouton « Conseil de classe » de chaque ligne du tableau « Génération par classe » (RAPPORT.md §121). La consultation est ouverte ; les
    /// champs de la modale sont en lecture seule pour qui n'a pas le droit d'enregistrer.</summary>
    public bool PeutOuvrirConseil => _fabriqueConseil is not null;

    /// <summary>« Conseil de classe » : décisions du conseil et appréciations par matière de la classe pour la période choisie. Le calcul se fait sur le poste,
    /// hors ligne compris, avant la génération des bulletins ; ce qui est enregistré apparaît sur le bulletin de l'élève.</summary>
    [RelayCommand]
    private async Task OuvrirConseilClasseAsync(ClasseBulletinLigne? ligne)
    {
        if (ligne is null || PeriodeSelectionnee is not { } periode || _fabriqueConseil is null)
        {
            return;
        }

        string? message;
        try
        {
            message = await ServiceModal.Instance.OuvrirAsync(_fabriqueConseil.Creer(ligne.ClasseId, periode.Id, ligne.Classe, periode.Nom));
        }
        catch (InvalidOperationException)
        {
            // Une autre modale est déjà ouverte.
            return;
        }

        if (message is not null)
        {
            MessageEchec = null;
            MessageConfirmation = message;
        }
    }

    /// <summary>« Exporter » (menu de chaque ligne du tableau « Génération par classe », RAPPORT.md §117) : les bulletins de la
    /// classe pour la période choisie, un élève par page, en PDF ou en Word. Le ViewModel prépare les pages (calcul sur le poste,
    /// hors ligne compris) ; le code-behind choisit le fichier et l'écrit. Null, avec la raison affichée, si c'est impossible.</summary>
    public async Task<ExportBulletins?> PreparerExportClasseAsync(ClasseBulletinLigne? ligne, FormatExportBulletin format)
    {
        if (ligne is null || PeriodeSelectionnee is not { } periode || EstExportEnCours)
        {
            return null;
        }

        FermerMessages();
        if (_serviceDocumentsBulletin is null)
        {
            MessageEchec = "L'export des bulletins n'est pas disponible sur ce poste.";
            return null;
        }

        SignalerAvancement($"Préparation des bulletins de {ligne.Classe}…");
        try
        {
            var pages = await _serviceDocumentsBulletin.ConstruireClasseAsync(ligne.ClasseId, periode.Id, CancellationToken.None);
            return ExportBulletins.PourClasse(format, pages);
        }
        catch (Exception ex)
        {
            // Toute panne a son message, jamais technique.
            MessageEchec = ex is ApercuBulletinImpossibleException or AppelApiEchoueException
                ? ex.Message
                : $"Les bulletins de {ligne.Classe} n'ont pas pu être préparés. {TraducteurErreurs.VersMessageHumain(ex)}";
            return null;
        }
        finally
        {
            SignalerAvancement(null);
        }
    }

    /// <inheritdoc />
    public void SignalerAvancement(string? avancement)
    {
        AvancementExport = avancement;
        EstExportEnCours = avancement is not null;
    }

    /// <inheritdoc />
    public void ConfirmerExport(string message)
    {
        MessageEchec = null;
        MessageConfirmation = message;
    }

    /// <inheritdoc />
    public void SignalerEchecExport(string message)
    {
        MessageConfirmation = null;
        MessageEchec = message;
    }
}
