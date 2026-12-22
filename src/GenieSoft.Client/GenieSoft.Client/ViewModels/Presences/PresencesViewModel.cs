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
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Domain.Exceptions;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Presences;

/// <summary>
/// Alimente PresencesView, à 2 onglets — "Faire l'appel" et "Registre des
/// absences" — tous deux réellement branchés sur l'Api.
///
/// PresenceDto (GET /api/presences) ne porte que des identifiants bruts
/// (EleveId, ClasseId, MotifAbsenceId) : les deux onglets croisent donc les
/// élèves/classes/motifs déjà chargés pour résoudre les noms affichés —
/// Classes, Élèves, Inscriptions, Motifs d'absence, Créneaux d'EDT, Matières
/// et Présences sont chargés UNE SEULE FOIS à la construction, "Faire
/// l'appel" ne refait aucun appel réseau quand on change de classe/date/cours,
/// juste un recalcul local (RafraichirLignesAppel).
///
/// Révision du 2026-10-05 (recommandation d'équipe pluridisciplinaire
/// validée, RAPPORT.md §58) — chantier "interface présence" :
///   1. Dimension "cours" : Presence.MatiereId (nullable) permet désormais de
///      distinguer plusieurs présences du même élève, même classe, même jour
///      (une par créneau — EfPresenceRepositoryTests le prévoyait déjà sans
///      jamais l'exposer). CoursSelectionneAppel/CoursDisponiblesAppel
///      dérivés des créneaux d'EDT de la classe choisie ; la recherche de la
///      présence déjà enregistrée (RafraichirLignesAppel) filtre désormais
///      aussi par cours.
///   2. Traçabilité : chaque création/modification/justification écrit une
///      ligne HistoriquePresence (append-only, jamais écrasée) — consultable
///      depuis le registre (BasculerHistoriqueCommand).
///   3. Filtres classe/cours/date réels sur le registre (ClasseFiltreRegistre/
///      CoursFiltreRegistre/DateDebutFiltreRegistre/DateFinFiltreRegistre),
///      le chip "Justification : En attente" filtre désormais réellement
///      (auparavant purement visuel).
///   4. Pagination (20 lignes/page) sur les deux onglets — absente avant.
///   5. DomainException catchée (risque de plantage si la présence a été
///      modifiée/supprimée entre le chargement et l'action) + messages de
///      succès/échec personnalisés par action.
///   6. Garde-fou : impossible d'enregistrer un appel pour une date future.
///   7. Eyebrow "X % de présence aujourd'hui" recalculé en direct depuis les
///      présences déjà chargées (n'était qu'un texte littéral avant).
///
/// Correction du 2026-09-20 (recommandation UX/UI validée) — trois défauts
/// corrigés d'un même mouvement :
///   1. Bug de confiance : reboucler Présent/Absent/Retard sur une ligne déjà
///      enregistrée (AppelLigne.ExisteDejaEnBase) changeait l'affichage sans
///      jamais rien envoyer au clic sur "Enregistrer l'appel" — cette
///      dernière modifie désormais réellement ces lignes (PUT
///      /api/presences/{id}, ModifierPresenceCommand côté serveur) au lieu
///      de les ignorer.
///   2. Motif d'absence : le CRUD "motifs d'absence" existait déjà côté Api
///      mais n'était référencé nulle part côté client — "Absent" n'envoyait
///      jamais de motif. Câblé pour de vrai (IMotifAbsenceRepository).
///   3. Recherche et tri du registre, réels ; bouton "Filtrer" (qui ne
///      recouvrait aucun filtre réel au-delà du chip déjà présent) retiré.
/// </summary>
public partial class PresencesViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IClasseRepository _serviceClasses;
    private readonly IEleveRepository _serviceEleves;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IPresenceRepository _servicePresences;
    private readonly IMotifAbsenceRepository _serviceMotifs;
    private readonly ICreneauEdtRepository _serviceCreneaux;
    private readonly IMatiereRepository _serviceMatieresRepo;

    private IReadOnlyList<ClasseApiDto> _classes = [];
    private IReadOnlyList<EleveApiDto> _eleves = [];
    private IReadOnlyList<InscriptionApiDto> _inscriptions = [];
    private IReadOnlyList<PresenceApiDto> _presences = [];
    private IReadOnlyList<MotifAbsenceApiDto> _motifs = [];
    private IReadOnlyList<CreneauEdtApiDto> _creneaux = [];
    private IReadOnlyList<MatiereApiDto> _matieres = [];

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>Eyebrow de la page (presences.html:78-83) — recalculé en direct
    /// depuis les présences déjà chargées (2026-10-05, §58 : auparavant un texte
    /// littéral "96,4 % de présence aujourd'hui" jamais recalculé, alors que les
    /// données nécessaires étaient déjà en mémoire sans appel réseau
    /// supplémentaire).</summary>
    [ObservableProperty]
    public partial string TexteEyebrowPresenceAujourdHui { get; set; } = "Chargement…";

    private void RecalculerEyebrowPresence()
    {
        var presencesAujourdHui = _presences.Where(p => p.Date.Date == DateTime.Today).ToList();
        if (presencesAujourdHui.Count == 0)
        {
            TexteEyebrowPresenceAujourdHui = "Aucun appel enregistré aujourd'hui";
            return;
        }

        var nombrePresents = presencesAujourdHui.Count(p => p.Statut == StatutPresenceApi.Present);
        var pourcentage = nombrePresents * 100.0 / presencesAujourdHui.Count;
        TexteEyebrowPresenceAujourdHui = $"{pourcentage.ToString("0.0", CultureInfo.GetCultureInfo("fr-FR"))} % de présence aujourd'hui";
    }

    // ---------- Onglet "Faire l'appel" ----------

    /// <summary>« Enregistrer l'appel » : <c>presence.creer</c> (2026-10-28). Sans lui, l'appel reste consultable et un bandeau explique
    /// pourquoi il ne s'enregistre pas.</summary>
    public bool PeutFaireAppel { get; } = GardeDroits.Autorise(CodesPermission.PresenceCreer);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPretAppel))]
    public partial bool EstChargementAppel { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPretAppel))]
    [NotifyPropertyChangedFor(nameof(AErreurAppel))]
    public partial string? ErreurChargementAppel { get; set; }

    public bool EstPretAppel => !EstChargementAppel && ErreurChargementAppel is null;
    public bool AErreurAppel => ErreurChargementAppel is not null;

    public ObservableCollection<ClasseApiDto> ClassesDisponibles { get; } = [];

    [ObservableProperty]
    public partial ClasseApiDto? ClasseSelectionnee { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateAppel { get; set; } = DateTimeOffset.Now.Date;

    /// <summary>Cours (Matiere) de l'appel en cours, optionnel — dérivé des créneaux
    /// d'EDT de <see cref="ClasseSelectionnee"/> (voir le commentaire de tête).
    /// Toujours null si la classe n'a aucun créneau renseigné : l'appel fonctionne
    /// alors exactement comme avant (pas de dimension cours), "optionnel" au sens
    /// demandé.</summary>
    [ObservableProperty]
    public partial MatiereApiDto? CoursSelectionneAppel { get; set; }

    public ObservableCollection<MatiereApiDto> CoursDisponiblesAppel { get; } = [];

    /// <summary>Toutes les lignes de l'appel pour la classe/date/cours choisis —
    /// source de vérité des résumés (RecalculerResumeAppel porte sur l'effectif
    /// réel, pas seulement la page affichée). <see cref="LignesAppelAffichees"/>
    /// en est la page courante, seule liée à la ListBox (pagination, §58).</summary>
    public ObservableCollection<AppelLigne> LignesAppel { get; } = [];

    public ObservableCollection<AppelLigne> LignesAppelAffichees { get; } = [];

    [ObservableProperty]
    public partial string TexteEffectifAppel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteResumePresents { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteResumeAbsents { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteResumeRetards { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool EstEnregistrementAppelEnCours { get; set; }

    /// <summary>Message de succès (banner verte) après "Enregistrer l'appel" —
    /// voir ErreurEnregistrementAppel pour l'échec. Les deux ne sont jamais
    /// renseignés en même temps (2026-10-05, §58 : remplace le texte gris
    /// unique StatutEnregistrementAppel qui ne distinguait pas succès/échec).</summary>
    [ObservableProperty]
    public partial string? MessageConfirmationAppel { get; set; }
    partial void OnMessageConfirmationAppelChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); }

    [ObservableProperty]
    public partial string? ErreurEnregistrementAppel { get; set; }
    private bool _erreurAppelReessayable;

    partial void OnErreurEnregistrementAppelChanged(string? value)
    {
        if (value is not null) ServiceNotifications.Instance.Echec(value, _erreurAppelReessayable ? () => EnregistrerAppelCommand.ExecuteAsync(null) : null);
    }

    /// <summary>Taille de page de <see cref="LignesAppelAffichees"/> (2026-10-05,
    /// §58) : la liste complète est déjà chargée en mémoire (offline-first),
    /// paginer n'est qu'une découpe locale — même patron que MatieresListeViewModel.</summary>
    private const int TaillePageAppel = 20;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PagePrecedenteAppelCommand))]
    [NotifyCanExecuteChangedFor(nameof(PageSuivanteAppelCommand))]
    public partial int PageActuelleAppel { get; set; } = 1;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PageSuivanteAppelCommand))]
    public partial int NombreDePagesAppel { get; set; } = 1;

    [ObservableProperty]
    public partial string TexteAffichageAppel { get; set; } = string.Empty;

    [RelayCommand(CanExecute = nameof(PeutPagePrecedenteAppel))]
    private void PagePrecedenteAppel()
    {
        PageActuelleAppel--;
        AppliquerPaginationAppel();
    }

    private bool PeutPagePrecedenteAppel() => PageActuelleAppel > 1;

    [RelayCommand(CanExecute = nameof(PeutPageSuivanteAppel))]
    private void PageSuivanteAppel()
    {
        PageActuelleAppel++;
        AppliquerPaginationAppel();
    }

    private bool PeutPageSuivanteAppel() => PageActuelleAppel < NombreDePagesAppel;

    private void AppliquerPaginationAppel()
    {
        var total = LignesAppel.Count;
        NombreDePagesAppel = Math.Max(1, (int)Math.Ceiling(total / (double)TaillePageAppel));
        if (PageActuelleAppel > NombreDePagesAppel) PageActuelleAppel = NombreDePagesAppel;
        if (PageActuelleAppel < 1) PageActuelleAppel = 1;

        LignesAppelAffichees.Clear();
        foreach (var ligne in LignesAppel.Skip((PageActuelleAppel - 1) * TaillePageAppel).Take(TaillePageAppel))
            LignesAppelAffichees.Add(ligne);

        TexteAffichageAppel = total == 0
            ? "Aucun élève"
            : $"Affichage de {(PageActuelleAppel - 1) * TaillePageAppel + 1} à {Math.Min(PageActuelleAppel * TaillePageAppel, total)} sur {total} élève(s)";
    }

    partial void OnClasseSelectionneeChanged(ClasseApiDto? value)
    {
        RecalculerCoursDisponiblesAppel();
        CoursSelectionneAppel = null;
        RafraichirLignesAppel();
    }

    partial void OnDateAppelChanged(DateTimeOffset? value) => RafraichirLignesAppel();

    partial void OnCoursSelectionneAppelChanged(MatiereApiDto? value) => RafraichirLignesAppel();

    private void RecalculerCoursDisponiblesAppel()
    {
        CoursDisponiblesAppel.Clear();
        var classeId = ClasseSelectionnee?.Id;
        if (classeId is null) return;

        foreach (var matiere in CoursDeLaClasse(classeId.Value)) CoursDisponiblesAppel.Add(matiere);
    }

    private IEnumerable<MatiereApiDto> CoursDeLaClasse(Guid classeId) =>
        _creneaux.Where(c => c.ClasseId == classeId).Select(c => c.MatiereId).Distinct()
            .Select(id => _matieres.FirstOrDefault(m => m.Id == id))
            .Where(m => m is not null).Select(m => m!)
            .OrderBy(m => m.Nom, StringComparer.OrdinalIgnoreCase);

    // ---------- Onglet "Registre des absences" ----------

    /// <summary>Champ de recherche du table-toolbar (presences.html:295,
    /// data-table-search) : filtre réellement LignesRegistre (nom, matricule,
    /// classe) — voir AppliquerFiltreRegistre.</summary>
    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    /// <summary>Chip "Justification : En attente" (presences.html:303) —
    /// filtre désormais réellement le registre aux lignes En attente quand il
    /// est actif (2026-10-05, §58 : était purement visuel, son retrait ne
    /// changeait rien à AppliquerFiltreRegistre).
    /// Par défaut inactif : actif, il vidait le registre dès que tout était justifié (captures du manuel).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IndexFiltreJustification))]
    public partial bool FiltreJustificationVisible { get; set; }

    /// <summary>Liste « Justification » : 0 = Tous, 1 = En attente.</summary>
    public int IndexFiltreJustification
    {
        get => FiltreJustificationVisible ? 1 : 0;
        set => FiltreJustificationVisible = value == 1;
    }

    /// <summary>Filtre "Classe" du registre (2026-10-05, §58) — absent avant.</summary>
    [ObservableProperty]
    public partial ClasseApiDto? ClasseFiltreRegistre { get; set; }

    /// <summary>Filtre "Cours" du registre (2026-10-05, §58) — absent avant.
    /// Les options dépendent de ClasseFiltreRegistre si renseignée, sinon de
    /// toutes les classes.</summary>
    [ObservableProperty]
    public partial MatiereApiDto? CoursFiltreRegistre { get; set; }

    public ObservableCollection<MatiereApiDto> CoursDisponiblesRegistre { get; } = [];

    /// <summary>Filtres "Du"/"Au" du registre (2026-10-05, §58) — absents
    /// avant, bornes inclusives sur AbsenceLigne.DateAbsence.</summary>
    [ObservableProperty]
    public partial DateTimeOffset? DateDebutFiltreRegistre { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateFinFiltreRegistre { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPretRegistre))]
    public partial bool EstChargementRegistre { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPretRegistre))]
    [NotifyPropertyChangedFor(nameof(AErreurRegistre))]
    public partial string? ErreurChargementRegistre { get; set; }

    public bool EstPretRegistre => !EstChargementRegistre && ErreurChargementRegistre is null;
    public bool AErreurRegistre => ErreurChargementRegistre is not null;

    /// <summary>Toutes les lignes du registre (Absent/Retard), non filtrées —
    /// source de vérité de <see cref="LignesRegistre"/>, reconstruite par
    /// RafraichirLignesRegistre puis rejouée à travers AppliquerFiltreRegistre
    /// à chaque changement de recherche/tri/filtre.</summary>
    private List<AbsenceLigne> _lignesRegistreCompletes = [];

    private string _colonneTriRegistre = "date";
    private bool _triRegistreDescendant = true;

    /// <summary>Toutes les lignes après recherche/tri/filtres — source de vérité
    /// de NombreLignesRegistre/TexteEnTeteRegistre et de la sélection groupée
    /// (la sélection survit à un changement de page). <see cref="LignesRegistreAffichees"/>
    /// en est la page courante, seule liée à la ListBox (pagination, §58).</summary>
    public ObservableCollection<AbsenceLigne> LignesRegistre { get; } = [];

    public ObservableCollection<AbsenceLigne> LignesRegistreAffichees { get; } = [];

    [ObservableProperty]
    public partial string TexteEnTeteRegistre { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CompteurRegistre))]
    public partial int NombreLignesRegistre { get; set; }

    /// <summary>Compteur libellé de la barre du registre : « 1 absence », « 90 absences ».</summary>
    public string CompteurRegistre => NombreLignesRegistre is 0 or 1 ? $"{NombreLignesRegistre} absence" : $"{NombreLignesRegistre} absences";

    /// <summary>Message de succès (banner verte) après une action du registre —
    /// voir ErreurActionRegistre pour l'échec (2026-10-05, §58 : remplace le
    /// texte gris unique StatutActionRegistre).</summary>
    [ObservableProperty]
    public partial string? MessageConfirmationRegistre { get; set; }
    partial void OnMessageConfirmationRegistreChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); }

    [ObservableProperty]
    public partial string? ErreurActionRegistre { get; set; }
    partial void OnErreurActionRegistreChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Echec(value); }

    /// <summary>Taille de page de <see cref="LignesRegistreAffichees"/> (2026-10-05, §58).</summary>
    private const int TaillePageRegistre = 20;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PagePrecedenteRegistreCommand))]
    [NotifyCanExecuteChangedFor(nameof(PageSuivanteRegistreCommand))]
    public partial int PageActuelleRegistre { get; set; } = 1;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PageSuivanteRegistreCommand))]
    public partial int NombreDePagesRegistre { get; set; } = 1;

    [ObservableProperty]
    public partial string TexteAffichageRegistre { get; set; } = string.Empty;

    [RelayCommand(CanExecute = nameof(PeutPagePrecedenteRegistre))]
    private void PagePrecedenteRegistre()
    {
        PageActuelleRegistre--;
        AppliquerPaginationRegistre();
    }

    private bool PeutPagePrecedenteRegistre() => PageActuelleRegistre > 1;

    [RelayCommand(CanExecute = nameof(PeutPageSuivanteRegistre))]
    private void PageSuivanteRegistre()
    {
        PageActuelleRegistre++;
        AppliquerPaginationRegistre();
    }

    private bool PeutPageSuivanteRegistre() => PageActuelleRegistre < NombreDePagesRegistre;

    private void AppliquerPaginationRegistre()
    {
        var total = LignesRegistre.Count;
        NombreDePagesRegistre = Math.Max(1, (int)Math.Ceiling(total / (double)TaillePageRegistre));
        if (PageActuelleRegistre > NombreDePagesRegistre) PageActuelleRegistre = NombreDePagesRegistre;
        if (PageActuelleRegistre < 1) PageActuelleRegistre = 1;

        LignesRegistreAffichees.Clear();
        foreach (var ligne in LignesRegistre.Skip((PageActuelleRegistre - 1) * TaillePageRegistre).Take(TaillePageRegistre))
            LignesRegistreAffichees.Add(ligne);

        TexteAffichageRegistre = total == 0
            ? "Aucune absence"
            : $"Affichage de {(PageActuelleRegistre - 1) * TaillePageRegistre + 1} à {Math.Min(PageActuelleRegistre * TaillePageRegistre, total)} sur {total} absence(s)/retard(s)";

        OnPropertyChanged(nameof(ToutSelectionneRegistre));
    }

    /// <summary>Nombre de lignes actuellement cochées dans le registre (toutes
    /// pages confondues : une sélection survit à un changement de page, utile
    /// pour l'action groupée). Recalculé par <see cref="RecalculerSelectionRegistre"/>
    /// à chaque changement de <see cref="AbsenceLigne.EstSelectionne"/> sur
    /// n'importe quelle ligne.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionRegistreVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelectionRegistre))]
    public partial int NombreSelectionnesRegistre { get; set; }

    /// <summary>Visibilité de la barre de sélection groupée (presences.html:467,
    /// data-bulk-bar hidden au départ) : apparaît dès qu'au moins une ligne
    /// est cochée.</summary>
    public bool BarreSelectionRegistreVisible => NombreSelectionnesRegistre > 0;

    /// <summary>Texte de la barre (presences.html:468, bulk-bar-count).</summary>
    public string TexteSelectionRegistre => $"{NombreSelectionnesRegistre} ligne(s) sélectionnée(s)";

    /// <summary>Case "tout sélectionner" de l'en-tête (presences.html:310,
    /// data-select-all) : porte sur la PAGE actuellement affichée uniquement
    /// (2026-10-05, §58 : cocher "tout" ne doit pas sélectionner en silence des
    /// lignes hors écran sur une autre page) — même simplification que les
    /// listes précédentes par ailleurs (pas d'état indéterminé).</summary>
    public bool ToutSelectionneRegistre
    {
        get => LignesRegistreAffichees.Count > 0 && LignesRegistreAffichees.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in LignesRegistreAffichees) ligne.EstSelectionne = value;
        }
    }

    /// <summary>ServiceMotifsAbsence a désormais un équivalent SQLite local
    /// (ServiceMotifsAbsenceLocal, 2026-10-05 §58) : résolu via le conteneur
    /// comme toutes les autres dépendances de ce constructeur, au lieu du
    /// `new ServiceMotifsAbsence()` (HTTP-only) qui faisait échouer tout cet
    /// écran hors ligne.</summary>
    public PresencesViewModel()
        : this(
            ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IPresenceRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IMotifAbsenceRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<ICreneauEdtRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>())
    {
    }

    public PresencesViewModel(
        IClasseRepository serviceClasses, IEleveRepository serviceEleves,
        IInscriptionRepository serviceInscriptions, IPresenceRepository servicePresences,
        IMotifAbsenceRepository serviceMotifs, ICreneauEdtRepository serviceCreneaux,
        IMatiereRepository serviceMatieresRepo)
    {
        _serviceClasses = serviceClasses;
        _serviceEleves = serviceEleves;
        _serviceInscriptions = serviceInscriptions;
        _servicePresences = servicePresences;
        _serviceMotifs = serviceMotifs;
        _serviceCreneaux = serviceCreneaux;
        _serviceMatieresRepo = serviceMatieresRepo;

        // Point 7.1 de l'audit : la fiche classe ("Faire l'appel") peut présélectionner une
        // classe précise, même patron que ContexteEmploiDuTempsClasse — lu ici puis remis à
        // null immédiatement, appliqué dans ChargerDonneesInitialesAsync une fois
        // ClassesDisponibles peuplée.
        _classeIdPreselectionnee = ContextePresencesClasse.Prochain;
        ContextePresencesClasse.Prochain = null;

        _ = ChargerDonneesInitialesAsync();
    }

    private readonly Guid? _classeIdPreselectionnee;

    private async Task ChargerDonneesInitialesAsync()
    {
        EstChargementAppel = true;
        ErreurChargementAppel = null;
        EstChargementRegistre = true;
        ErreurChargementRegistre = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargementAppel = "Vous devez être connecté pour faire l'appel.";
            ErreurChargementRegistre = "Vous devez être connecté pour consulter le registre des absences.";
            EstChargementAppel = false;
            EstChargementRegistre = false;
            return;
        }

        try
        {
            _classes = await _serviceClasses.ObtenirClassesAsync(CancellationToken.None);
            _eleves = await _serviceEleves.ObtenirElevesAsync(CancellationToken.None);
            _inscriptions = await _serviceInscriptions.ObtenirInscriptionsAsync(CancellationToken.None);
            _motifs = await _serviceMotifs.ObtenirMotifsAbsenceAsync(CancellationToken.None);
            _matieres = await _serviceMatieresRepo.ObtenirMatieresAsync(CancellationToken.None);
            _creneaux = await _serviceCreneaux.ObtenirCreneauxAsync(null, null, CancellationToken.None);
            _presences = await _servicePresences.ObtenirPresencesAsync(CancellationToken.None);
            RecalculerEyebrowPresence();

            ClassesDisponibles.Clear();
            // Travail 24c : l'appel et le filtre du registre ne proposent que les classes de l'année affichée (la classe préparée pour
            // l'année suivante porte le même nom) ; le registre garde le nom de la classe d'une absence plus ancienne (_classes).
            foreach (var classe in ListeEnCascade.ClassesDeLAnneeAffichee(_classes)) ClassesDisponibles.Add(classe);

            RecalculerCoursDisponiblesRegistre();
            RafraichirLignesRegistre();
            EstChargementRegistre = false;

            // ClasseSelectionnee déclenche RafraichirLignesAppel (OnClasseSelectionneeChanged) ;
            // affecté seulement maintenant que _eleves/_inscriptions/_presences/_motifs sont prêts.
            EstChargementAppel = false;
            var classeCiblee = _classeIdPreselectionnee is { } classeId
                ? ClassesDisponibles.FirstOrDefault(c => c.Id == classeId)
                : null;
            ClasseSelectionnee = classeCiblee ?? ClassesDisponibles.FirstOrDefault();
            if (ClasseSelectionnee is null) RafraichirLignesAppel();
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargementAppel = ex.Message;
            ErreurChargementRegistre = ex.Message;
            EstChargementAppel = false;
            EstChargementRegistre = false;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurChargementAppel = TraducteurErreurs.VersMessageHumain(ex);
            ErreurChargementRegistre = TraducteurErreurs.VersMessageHumain(ex);
            EstChargementAppel = false;
            EstChargementRegistre = false;
        }
    }

    /// <summary>Reconstruit LignesAppel à partir des caches déjà chargés :
    /// aucun appel réseau, juste un filtrage local des élèves inscrits dans
    /// la classe choisie, préchargés avec leur présence et leur motif
    /// d'absence existants à la date ET au cours choisis s'il y en a un
    /// (2026-10-05, §58 : le cours disambigue désormais plusieurs présences
    /// possibles le même jour, une par créneau).</summary>
    private void RafraichirLignesAppel()
    {
        LignesAppel.Clear();

        var classe = ClasseSelectionnee;
        var date = DateAppel?.Date;
        var coursId = CoursSelectionneAppel?.Id;

        if (classe is null || date is null)
        {
            TexteEffectifAppel = "Sélectionnez une classe et une date.";
            RecalculerResumeAppel();
            AppliquerPaginationAppel();
            return;
        }

        var elevesInscrits = _inscriptions
            .Where(i => i.ClasseId == classe.Id)
            .Select(i => _eleves.FirstOrDefault(e => e.Id == i.EleveId))
            .Where(e => e is not null)
            .Select(e => e!)
            .OrderBy(e => e.Nom).ThenBy(e => e.Prenom)
            .ToList();

        foreach (var eleve in elevesInscrits)
        {
            var presenceExistante = _presences.FirstOrDefault(
                p => p.EleveId == eleve.Id && p.ClasseId == classe.Id && p.Date.Date == date.Value && p.MatiereId == coursId);

            var statut = presenceExistante?.Statut switch
            {
                StatutPresenceApi.Absent => "absent",
                StatutPresenceApi.Retard => "retard",
                _ => "present",
            };

            var motifSelectionne = presenceExistante?.MotifAbsenceId is { } motifId
                ? _motifs.FirstOrDefault(m => m.Id == motifId)
                : null;

            var ligne = new AppelLigne(
                eleve.Id, $"{eleve.Prenom} {eleve.Nom}", CalculerInitiales(eleve.Prenom, eleve.Nom),
                eleve.MatriculeAffiche, statut, existeDejaEnBase: presenceExistante is not null,
                presenceId: presenceExistante?.Id, motifsDisponibles: _motifs, motifSelectionne: motifSelectionne);
            ligne.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(AppelLigne.Statut)) RecalculerResumeAppel();
            };
            LignesAppel.Add(ligne);
        }

        TexteEffectifAppel = elevesInscrits.Count switch
        {
            0 => "Aucun élève inscrit dans cette classe.",
            1 => "1 élève",
            _ => $"{elevesInscrits.Count} élèves",
        };

        RecalculerResumeAppel();
        PageActuelleAppel = 1;
        AppliquerPaginationAppel();
    }

    private void RecalculerResumeAppel()
    {
        var nombrePresents = LignesAppel.Count(l => l.EstPresent);
        var nombreAbsents = LignesAppel.Count(l => l.EstAbsent);
        var nombreRetards = LignesAppel.Count(l => l.EstRetard);

        var prefixe = ClasseSelectionnee is not null ? $"Aujourd'hui, {ClasseSelectionnee.Nom} " : string.Empty;
        TexteResumePresents = $"{prefixe}{nombrePresents} présent(s)";
        TexteResumeAbsents = $"{nombreAbsents} absent(s)";
        TexteResumeRetards = $"{nombreRetards} retard(s)";
    }

    /// <summary>Reconstruit _lignesRegistreCompletes à partir du cache de
    /// présences déjà chargé, filtré aux Absent/Retard (le "registre des
    /// ABSENCES" n'affiche jamais les présences, brief F2), résolu en noms
    /// d'élève/classe/motif/cours — puis rejoue la recherche, les filtres et
    /// le tri en cours (AppliquerFiltreRegistre) pour peupler LignesRegistre.</summary>
    private void RafraichirLignesRegistre()
    {
        var absencesEtRetards = _presences.Where(p => p.Statut is StatutPresenceApi.Absent or StatutPresenceApi.Retard).ToList();

        var lignes = new List<AbsenceLigne>();
        foreach (var presence in absencesEtRetards)
        {
            var eleve = _eleves.FirstOrDefault(e => e.Id == presence.EleveId);
            if (eleve is null) continue;

            var classe = _classes.FirstOrDefault(c => c.Id == presence.ClasseId);
            var motif = presence.MotifAbsenceId is { } motifId ? _motifs.FirstOrDefault(m => m.Id == motifId) : null;
            var cours = presence.MatiereId is { } matiereId ? _matieres.FirstOrDefault(m => m.Id == matiereId) : null;

            var ligne = new AbsenceLigne(
                presence.Id, eleve, $"{eleve.Prenom} {eleve.Nom}", CalculerInitiales(eleve.Prenom, eleve.Nom),
                eleve.MatriculeAffiche, presence.ClasseId, classe?.Nom ?? "—", presence.Date,
                presence.Date.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("fr-FR")),
                presence.Statut, presence.JustificationStatut ?? StatutJustificationApi.EnAttente, motif?.Libelle,
                presence.MatiereId, cours?.Nom);
            ligne.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(AbsenceLigne.EstSelectionne)) RecalculerSelectionRegistre();
            };
            lignes.Add(ligne);
        }

        _lignesRegistreCompletes = lignes;
        AppliquerFiltreRegistre();
    }

    /// <summary>Applique TermeRecherche, le chip "Justification : En attente",
    /// les filtres Classe/Cours/Date puis le tri en cours
    /// (_colonneTriRegistre/_triRegistreDescendant) sur
    /// _lignesRegistreCompletes, et republie le résultat dans LignesRegistre
    /// — jamais d'appel réseau, purement local.</summary>
    private void AppliquerFiltreRegistre()
    {
        IEnumerable<AbsenceLigne> requete = _lignesRegistreCompletes;

        if (!string.IsNullOrWhiteSpace(TermeRecherche))
        {
            var terme = TermeRecherche.Trim();
            requete = requete.Where(l =>
                l.Nom.Contains(terme, StringComparison.OrdinalIgnoreCase) ||
                l.Matricule.Contains(terme, StringComparison.OrdinalIgnoreCase) ||
                l.Classe.Contains(terme, StringComparison.OrdinalIgnoreCase));
        }

        if (FiltreJustificationVisible)
            requete = requete.Where(l => l.EstEnAttente);

        if (ClasseFiltreRegistre is not null)
            requete = requete.Where(l => l.ClasseId == ClasseFiltreRegistre.Id);

        if (CoursFiltreRegistre is not null)
            requete = requete.Where(l => l.MatiereId == CoursFiltreRegistre.Id);

        if (DateDebutFiltreRegistre is { } debut)
            requete = requete.Where(l => l.DateAbsence.Date >= debut.Date);

        if (DateFinFiltreRegistre is { } fin)
            requete = requete.Where(l => l.DateAbsence.Date <= fin.Date);

        requete = _colonneTriRegistre switch
        {
            "nom" => _triRegistreDescendant ? requete.OrderByDescending(l => l.Nom) : requete.OrderBy(l => l.Nom),
            "justification" => _triRegistreDescendant ? requete.OrderByDescending(l => l.JustificationLibelle) : requete.OrderBy(l => l.JustificationLibelle),
            _ => _triRegistreDescendant ? requete.OrderByDescending(l => l.DateAbsence) : requete.OrderBy(l => l.DateAbsence),
        };

        LignesRegistre.Clear();
        foreach (var ligne in requete) LignesRegistre.Add(ligne);

        NombreLignesRegistre = LignesRegistre.Count;
        TexteEnTeteRegistre = LignesRegistre.Count switch
        {
            0 => "Aucune absence ne correspond",
            1 => "1 absence ou retard",
            _ => $"{LignesRegistre.Count} absences et retards",
        };

        PageActuelleRegistre = 1;
        AppliquerPaginationRegistre();
    }

    partial void OnTermeRechercheChanged(string value) => AppliquerFiltreRegistre();
    partial void OnFiltreJustificationVisibleChanged(bool value) => AppliquerFiltreRegistre();
    partial void OnCoursFiltreRegistreChanged(MatiereApiDto? value) => AppliquerFiltreRegistre();
    partial void OnDateDebutFiltreRegistreChanged(DateTimeOffset? value) => AppliquerFiltreRegistre();
    partial void OnDateFinFiltreRegistreChanged(DateTimeOffset? value) => AppliquerFiltreRegistre();

    partial void OnClasseFiltreRegistreChanged(ClasseApiDto? value)
    {
        RecalculerCoursDisponiblesRegistre();
        CoursFiltreRegistre = null;
        AppliquerFiltreRegistre();
    }

    private void RecalculerCoursDisponiblesRegistre()
    {
        CoursDisponiblesRegistre.Clear();
        var classeId = ClasseFiltreRegistre?.Id;
        var matieres = classeId is null
            ? _creneaux.Select(c => c.MatiereId).Distinct()
                .Select(id => _matieres.FirstOrDefault(m => m.Id == id)).Where(m => m is not null).Select(m => m!)
                .OrderBy(m => m.Nom, StringComparer.OrdinalIgnoreCase)
            : CoursDeLaClasse(classeId.Value);

        foreach (var matiere in matieres) CoursDisponiblesRegistre.Add(matiere);
    }

    /// <summary>Boutons de tri de l'en-tête du registre (Élève/Date/
    /// Justification, presences.html:311/313/315) : un second clic sur la
    /// même colonne inverse le sens.</summary>
    [RelayCommand]
    private void TrierParRegistre(string colonne)
    {
        if (_colonneTriRegistre == colonne)
        {
            _triRegistreDescendant = !_triRegistreDescendant;
        }
        else
        {
            _colonneTriRegistre = colonne;
            _triRegistreDescendant = colonne == "date";
        }

        AppliquerFiltreRegistre();
    }

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }

    private void RecalculerSelectionRegistre()
    {
        NombreSelectionnesRegistre = LignesRegistre.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionneRegistre));
    }

    /// <summary>Réinitialise tous les filtres du registre (recherche, chip,
    /// classe, cours, dates) en un clic — 2026-10-05, §58 : un ComboBox/
    /// DatePicker Avalonia n'offre aucun moyen natif de revenir à "aucune
    /// sélection" une fois une valeur choisie.</summary>
    [RelayCommand]
    private void ReinitialiserFiltresRegistre()
    {
        TermeRecherche = string.Empty;
        FiltreJustificationVisible = false;
        ClasseFiltreRegistre = null;
        CoursFiltreRegistre = null;
        DateDebutFiltreRegistre = null;
        DateFinFiltreRegistre = null;
    }

    /// <summary>presences.html:471, data-bulk-clear : décoche toutes les
    /// lignes, ce qui referme la barre par le même chemin que n'importe quel
    /// décochage individuel (RecalculerSelectionRegistre, via l'abonnement du
    /// constructeur).</summary>
    [RelayCommand]
    private void AnnulerSelectionRegistre()
    {
        foreach (var ligne in LignesRegistre) ligne.EstSelectionne = false;
    }

    /// <summary>Envoie un appel Api pour chaque ligne de l'appel : une
    /// création (POST /api/presences) pour un élève sans présence
    /// existante ce jour-là (pour le cours choisi), une modification (PUT
    /// /api/presences/{id}) pour un élève déjà enregistré
    /// (AppelLigne.ExisteDejaEnBase) — correction du 2026-09-20 : auparavant,
    /// ces dernières lignes étaient silencieusement ignorées, même après un
    /// changement réel de statut.</summary>
    [RelayCommand]
    private async Task EnregistrerAppel()
    {
        MessageConfirmationAppel = null;
        ErreurEnregistrementAppel = null;

        var classe = ClasseSelectionnee;
        var date = DateAppel?.Date;
        if (classe is null || date is null)
        {
            ErreurEnregistrementAppel = "Sélectionnez une classe et une date avant d'enregistrer.";
            return;
        }

        if (date.Value.Date > DateTime.Today)
        {
            ErreurEnregistrementAppel = "Impossible d'enregistrer l'appel pour une date future.";
            return;
        }

        if (LignesAppel.Count == 0)
        {
            ErreurEnregistrementAppel = "Aucun élève à enregistrer pour cette classe.";
            return;
        }

        EstEnregistrementAppelEnCours = true;
        try
        {
            var nombreCrees = 0;
            var nombreModifies = 0;
            var coursId = CoursSelectionneAppel?.Id;

            foreach (var ligne in LignesAppel)
            {
                var statut = ligne.Statut switch
                {
                    "absent" => StatutPresenceApi.Absent,
                    "retard" => StatutPresenceApi.Retard,
                    _ => StatutPresenceApi.Present,
                };
                var motifId = ligne.MotifSelectionne?.Id;

                if (ligne.ExisteDejaEnBase && ligne.PresenceId is { } presenceId)
                {
                    await _servicePresences.ModifierPresenceAsync(presenceId, new ModifierPresenceApiRequest(statut, motifId), CancellationToken.None);
                    nombreModifies++;
                }
                else
                {
                    var requete = new CreerPresenceApiRequest(ligne.EleveId, classe.Id, date.Value, statut, motifId, coursId);
                    await _servicePresences.CreerPresenceAsync(requete, CancellationToken.None);
                    nombreCrees++;
                }
            }

            _presences = await _servicePresences.ObtenirPresencesAsync(CancellationToken.None);
            RecalculerEyebrowPresence();
            RafraichirLignesAppel();
            RafraichirLignesRegistre();
            MessageConfirmationAppel = $"Appel enregistré : {nombreCrees} présence(s) créée(s), {nombreModifies} modifiée(s).";
        }
        catch (DomainException ex)
        {
            ErreurEnregistrementAppel = $"Impossible d'enregistrer l'appel : {ex.Message}";
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurEnregistrementAppel = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            _erreurAppelReessayable = true; // l'appel crée ou met à jour : le refaire ne duplique rien
            ErreurEnregistrementAppel = TraducteurErreurs.VersMessageHumain(ex);
            _erreurAppelReessayable = false;
        }
        finally
        {
            EstEnregistrementAppelEnCours = false;
        }
    }

    /// <summary>"Marquer comme justifiée" du menu de ligne (visible pour les
    /// lignes EnAttente ET Non justifiée, voir PresencesView.axaml). Recharge
    /// systématiquement _presences puis LignesRegistre après succès — correctif
    /// du Point 11.2 de l'audit (2026-10-19) : avant ce correctif, seule la
    /// propriété en mémoire de cette ligne était mutée, sans jamais rappeler
    /// AppliquerFiltreRegistre (contrairement à EnregistrerAppel) — le chip
    /// "Justification : En attente" ne retirait donc jamais la ligne justifiée
    /// de la liste filtrée, donnant l'impression trompeuse que rien n'avait été
    /// enregistré alors que la base était correcte.</summary>
    [RelayCommand]
    private async Task MarquerJustifiee(AbsenceLigne ligne)
    {
        MessageConfirmationRegistre = null;
        ErreurActionRegistre = null;
        try
        {
            await _servicePresences.JustifierAsync(
                ligne.PresenceId, new JustifierPresenceApiRequest(StatutJustificationApi.Justifiee), CancellationToken.None);
            _presences = await _servicePresences.ObtenirPresencesAsync(CancellationToken.None);
            RafraichirLignesRegistre();
            MessageConfirmationRegistre = $"{ligne.Nom} : absence marquée comme justifiée.";
        }
        catch (DomainException ex)
        {
            ErreurActionRegistre = $"Impossible de justifier cette absence : {ex.Message}";
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurActionRegistre = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurActionRegistre = TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    /// <summary>"Marquer comme justifiées" de la barre de sélection groupée :
    /// justifie chaque ligne cochée, une requête par ligne (l'Api n'expose pas
    /// d'action en masse). Recharge une seule fois après la boucle, même
    /// correctif que MarquerJustifiee (Point 11.2 de l'audit).</summary>
    [RelayCommand]
    private async Task MarquerSelectionJustifiees()
    {
        MessageConfirmationRegistre = null;
        ErreurActionRegistre = null;
        var selection = LignesRegistre.Where(l => l.EstSelectionne).ToList();
        try
        {
            // Une absence refusée (hors délai, RAPPORT.md §138) n'empêche pas de justifier les autres : elle est nommée à la fin.
            var refusees = new List<string>();
            var justifiees = 0;
            foreach (var ligne in selection)
            {
                try
                {
                    await _servicePresences.JustifierAsync(
                        ligne.PresenceId, new JustifierPresenceApiRequest(StatutJustificationApi.Justifiee), CancellationToken.None);
                    justifiees++;
                }
                catch (DomainException)
                {
                    refusees.Add(ligne.Nom);
                }
            }

            _presences = await _servicePresences.ObtenirPresencesAsync(CancellationToken.None);
            RafraichirLignesRegistre();
            if (justifiees > 0)
                MessageConfirmationRegistre = $"{justifiees} absence(s) marquée(s) comme justifiée(s).";
            if (refusees.Count > 0)
                ErreurActionRegistre = $"{refusees.Count} absence(s) n'ont pas pu être justifiées, le délai de justification étant dépassé "
                    + $"(seule la direction peut encore le faire) : {string.Join(", ", refusees)}.";
            AnnulerSelectionRegistre();
        }
        catch (DomainException ex)
        {
            ErreurActionRegistre = $"Impossible de justifier la sélection : {ex.Message}";
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurActionRegistre = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurActionRegistre = TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    /// <summary>"Voir l'historique" du menu de ligne (2026-10-05, §58) : bascule
    /// l'affichage et charge paresseusement (une seule fois) l'historique de
    /// cette présence depuis l'Api/la base locale.</summary>
    [RelayCommand]
    private async Task BasculerHistorique(AbsenceLigne ligne)
    {
        ligne.HistoriqueVisible = !ligne.HistoriqueVisible;
        if (!ligne.HistoriqueVisible || ligne.LignesHistorique.Count > 0) return;

        ligne.HistoriqueEnChargement = true;
        try
        {
            var lignes = await _servicePresences.ObtenirHistoriqueAsync(ligne.PresenceId, CancellationToken.None);
            foreach (var h in lignes) ligne.LignesHistorique.Add(FormaterLigneHistorique(h));
            if (lignes.Count == 0) ligne.LignesHistorique.Add("Aucun historique pour cette présence.");
        }
        catch (AppelApiEchoueException)
        {
            ligne.LignesHistorique.Add("Historique indisponible pour le moment.");
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ligne.LignesHistorique.Add("Historique indisponible pour le moment.");
        }
        finally
        {
            ligne.HistoriqueEnChargement = false;
        }
    }

    private static string FormaterLigneHistorique(HistoriquePresenceApiDto h)
    {
        var quand = h.DateAction.ToLocalTime().ToString("d MMM yyyy à HH:mm", CultureInfo.GetCultureInfo("fr-FR"));
        var action = h.TypeAction switch
        {
            TypeActionHistoriquePresenceApi.Creation => $"Créée — {LibelleStatut(h.NouveauStatut)}",
            TypeActionHistoriquePresenceApi.Justification =>
                $"Justification : {LibelleJustification(h.AncienneJustification)} → {LibelleJustification(h.NouvelleJustification)}",
            _ => $"Statut : {LibelleStatut(h.AncienStatut)} → {LibelleStatut(h.NouveauStatut)}",
        };
        return $"{quand} — {action}";
    }

    private static string LibelleStatut(StatutPresenceApi? statut) => statut switch
    {
        StatutPresenceApi.Present => "Présent",
        StatutPresenceApi.Absent => "Absent",
        StatutPresenceApi.Retard => "Retard",
        _ => "—",
    };

    private static string LibelleJustification(StatutJustificationApi? justification) => justification switch
    {
        StatutJustificationApi.Justifiee => "Justifiée",
        StatutJustificationApi.NonJustifiee => "Non justifiée",
        StatutJustificationApi.EnAttente => "En attente",
        _ => "—",
    };

    /// <summary>"Voir la fiche élève" du menu de ligne (presences.html:333,
    /// eleves.html) : navigue réellement vers la fiche élève, en reconstruisant
    /// un EleveLigne minimal depuis AbsenceLigne.Eleve — ContexteFicheEleve
    /// attend cette forme (voir ElevesListeViewModel.OuvrirFicheAsync).</summary>
    [RelayCommand]
    private void VoirFicheEleve(AbsenceLigne ligne)
    {
        // Origine « Présences » : le retour de la fiche ramène ici, plus à la liste des élèves (2026-10-27).
        ContexteFicheEleve.Ouvrir(
            new EleveLigne(ligne.Eleve.Id, ligne.Eleve.Prenom, ligne.Eleve.Nom, ligne.Eleve.NumeroMatricule, ligne.Eleve.Actif),
            new OrigineNavigation("presences", "Présences"));
        NavigationDemandee?.Invoke(this, "eleves-fiche");
    }
}
