using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Statistiques;

public sealed record OptionCycleFiltre(string Libelle, CycleApi? Valeur);

public sealed record OptionClasseFiltre(string Libelle, ClasseApiDto? Classe);

public sealed record OptionSexeFiltre(string Libelle, string? Code);

/// <summary>Un groupe de <see cref="EffectifBarLigne"/> sous un titre (ex.
/// "COLLÈGE", "LYCÉE") — généralisation du groupe fixe Collège/Lycée de la
/// première transcription : les trois cycles réels du schéma (Primaire/
/// Collège/Lycée, voir CycleApi) n'affichent désormais que ceux qui ont
/// réellement des classes dans la sélection courante, au lieu de deux
/// groupes toujours présents.</summary>
public sealed record GroupeEffectifClasse(string Titre, IReadOnlyList<EffectifBarLigne> Lignes);

/// <summary>
/// Alimente StatistiquesView : le tableau de bord réel de l'établissement —
/// réécriture complète du 2026-09-20 (recommandation UX/UI validée),
/// remplaçant les 4 filtres inertes et les valeurs codées en dur de la
/// première transcription.
///
/// Les 4 filtres (Année scolaire/Cycle/Classe/Sexe) recalculent désormais
/// réellement toutes les cartes/graphiques/listes, y compris les résultats
/// d'examens (chaque CandidatExamenDto porte sa ClasseId, donc filtrable par
/// classe/cycle ; son EleveId permet de croiser avec Eleve.Sexe).
///
/// Sexe/DateNaissance viennent de l'extension d'EleveDto du 2026-09-20 (ces
/// champs étaient déjà capturés à la création de l'élève mais jamais
/// restitués par GET /api/eleves) : la répartition filles/garçons et
/// l'effectif par âge affichent donc un état "non renseigné" honnête plutôt
/// qu'un pourcentage inventé quand aucun élève de la sélection n'a de Sexe
/// renseigné.
///
/// La courbe pluriannuelle "Taux de réussite par année" du prototype (deux
/// séries BEPC/BAC sur 3 ans) est remplacée par une répartition réelle
/// Admis/Ajourné/En attente par type d'examen pour la seule année
/// réellement filtrable (GET /api/sessions-examen, nouveau
/// ServiceSessionsExamen) : une tendance pluriannuelle inventée à partir
/// d'une seule année de données réelles mentirait à l'écran. État "Aucune
/// session" si rien n'a encore été créé pour ce type dans Examens.
/// </summary>
public partial class StatistiquesViewModel : ViewModelBase
{
    private readonly IEleveRepository _serviceEleves;
    private readonly IClasseRepository _serviceClasses;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly ISessionExamenRepository _serviceSessionsExamen;
    private readonly IEtablissementRepository? _serviceEtablissement;

    private IReadOnlyList<EleveApiDto> _eleves = [];
    private Dictionary<Guid, EleveApiDto> _elevesParId = [];
    private IReadOnlyList<ClasseApiDto> _classes = [];
    private Dictionary<Guid, ClasseApiDto> _classesParId = [];
    private IReadOnlyList<InscriptionApiDto> _inscriptions = [];
    private IReadOnlyList<SessionExamenApiDto> _sessions = [];
    private readonly Dictionary<Guid, IReadOnlyList<CandidatExamenApiDto>> _candidatsParSession = [];
    private readonly HashSet<Guid> _sessionsEnEchec = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(EstVide))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    [NotifyPropertyChangedFor(nameof(EstVide))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool AErreur => ErreurChargement is not null;
    public bool EstVide => EstPret && AnneesDisponibles.Count == 0;

    // ---------- Filtres réels ----------

    public ObservableCollection<AnneeScolaireApiDto> AnneesDisponibles { get; } = [];

    [ObservableProperty]
    public partial AnneeScolaireApiDto? AnneeSelectionnee { get; set; }

    public IReadOnlyList<OptionCycleFiltre> Cycles { get; } =
    [
        new("Tous les cycles", null),
        new("Primaire", CycleApi.Primaire),
        new("Collège", CycleApi.College),
        new("Lycée", CycleApi.Lycee),
    ];

    [ObservableProperty]
    public partial OptionCycleFiltre CycleSelectionne { get; set; } = new("Tous les cycles", null);

    public ObservableCollection<OptionClasseFiltre> ClassesDisponibles { get; } = [];

    [ObservableProperty]
    public partial OptionClasseFiltre? ClasseSelectionnee { get; set; }

    public IReadOnlyList<OptionSexeFiltre> SexeOptions { get; } =
    [
        new("Tous", null),
        new("Filles", "Féminin"),
        new("Garçons", "Masculin"),
    ];

    [ObservableProperty]
    public partial OptionSexeFiltre SexeSelectionnee { get; set; } = new("Tous", null);

    // ---------- Cartes de stats ----------

    [ObservableProperty]
    public partial string TexteEffectifTotal { get; set; } = "0";

    [ObservableProperty]
    public partial string TexteNombreClasses { get; set; } = "0";

    [ObservableProperty]
    public partial string TexteNombreClassesDelta { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteRepartitionSexe { get; set; } = "—";

    [ObservableProperty]
    public partial string TexteRepartitionSexeDetail { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool RepartitionSexeDisponible { get; set; }

    [ObservableProperty]
    public partial string TexteTauxReussite { get; set; } = "—";

    [ObservableProperty]
    public partial string TexteTauxReussiteDetail { get; set; } = "Aucun résultat enregistré";

    // ---------- Donut "Effectif par sexe" ----------

    [ObservableProperty]
    public partial IReadOnlyList<SegmentDonut> SegmentsSexe { get; set; } = [];

    [ObservableProperty]
    public partial string TexteCentreDonut { get; set; } = "—";

    // ---------- Résultats d'examens (remplace la courbe pluriannuelle) ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BepcVide))]
    public partial bool BepcDisponible { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BepcVide))]
    public partial bool BepcIndisponible { get; set; }

    /// <summary>"Vide" (aucune session créée) est distinct de
    /// <see cref="BepcIndisponible"/> (échec réseau pendant le chargement) :
    /// avant le 2026-10-06, un échec réseau retombait silencieusement sur
    /// "aucune session", ce qui masquait un vrai problème technique.</summary>
    public bool BepcVide => !BepcDisponible && !BepcIndisponible;

    public ObservableCollection<EffectifBarLigne> ResultatsBepc { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BaccalaureatVide))]
    public partial bool BaccalaureatDisponible { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BaccalaureatVide))]
    public partial bool BaccalaureatIndisponible { get; set; }

    public bool BaccalaureatVide => !BaccalaureatDisponible && !BaccalaureatIndisponible;

    public ObservableCollection<EffectifBarLigne> ResultatsBaccalaureat { get; } = [];

    // ---------- Export (en-tête) ----------

    [ObservableProperty]
    public partial bool EstEnCoursExport { get; set; }

    [ObservableProperty]
    public partial string? MessageErreurExport { get; set; }

    [ObservableProperty]
    public partial string? MessageConfirmationExport { get; set; }

    partial void OnMessageErreurExportChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Echec(value); }

    partial void OnMessageConfirmationExportChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); }

    // ---------- Listes à barres ----------

    public ObservableCollection<EffectifBarLigne> EffectifParAge { get; } = [];

    public ObservableCollection<GroupeEffectifClasse> EffectifParClasse { get; } = [];

    public StatistiquesViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<ISessionExamenRepository>(),
               ConteneurApplication.Fournisseur.GetService<IEtablissementRepository>())
    {
    }

    public StatistiquesViewModel(
        IEleveRepository serviceEleves, IClasseRepository serviceClasses, IInscriptionRepository serviceInscriptions,
        IAnneeScolaireRepository serviceAnneesScolaires, ISessionExamenRepository serviceSessionsExamen,
        IEtablissementRepository? serviceEtablissement = null)
    {
        _serviceEtablissement = serviceEtablissement;
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _serviceInscriptions = serviceInscriptions;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _serviceSessionsExamen = serviceSessionsExamen;

        _ = ChargerAsync(silencieux: false);
    }

    /// <summary>« Mis à jour à 14:32 » : l'utilisateur voit que les chiffres sont frais.</summary>
    [ObservableProperty]
    public partial string TexteMiseAJour { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool EstActualisation { get; set; }

    /// <summary>Bouton « Actualiser » : relit la base sans perdre les filtres choisis.</summary>
    [RelayCommand]
    private Task ActualiserAsync() => ChargerAsync(silencieux: true);

    /// <summary>Appelés par la vue à l'affichage et à la fermeture : après chaque synchronisation réussie, les chiffres
    /// sont relus d'eux-mêmes. L'abonnement suit la vue (événement statique : sans désabonnement, la page fermée resterait en mémoire).</summary>
    public void SuivreSynchronisation() => EtatSynchronisation.Changed += SurSynchronisation;

    public void ArreterSuiviSynchronisation() => EtatSynchronisation.Changed -= SurSynchronisation;

    private void SurSynchronisation(object? sender, EventArgs e)
    {
        if (EtatSynchronisation.EstEnCours || EtatSynchronisation.DernierCycleReussi != true) return;
        Dispatcher.UIThread.Post(() => _ = ChargerAsync(silencieux: true));
    }

    /// <summary>Une synchronisation ou un « Actualiser » arrivé pendant une lecture : on relit une fois de plus à la fin, sinon l'écran
    /// afficherait « Mis à jour » avec des chiffres lus avant la synchronisation.</summary>
    private bool _relire;

    private async Task ChargerAsync(bool silencieux)
    {
        if (EstActualisation || _lectureEnCours)
        {
            _relire = true;
            return;
        }

        _lectureEnCours = true;
        if (silencieux) EstActualisation = true;
        else EstChargement = true;
        if (!silencieux) ErreurChargement = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter les statistiques.";
            EstChargement = false;
            EstActualisation = false;
            _lectureEnCours = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var anneeAvant = AnneeSelectionnee?.Id;
            var tacheEleves = _serviceEleves.ObtenirElevesAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
            var tacheAnnees = _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(ct);
            var tacheSessions = _serviceSessionsExamen.ObtenirSessionsExamenAsync(ct);
            await Task.WhenAll(tacheEleves, tacheClasses, tacheInscriptions, tacheAnnees, tacheSessions);

            _eleves = tacheEleves.Result;
            _elevesParId = _eleves.ToDictionary(e => e.Id);
            _classes = tacheClasses.Result;
            _classesParId = _classes.ToDictionary(c => c.Id);
            _inscriptions = tacheInscriptions.Result;
            _sessions = tacheSessions.Result;
            // Résultats d'examens relus eux aussi (toutes les lectures ont réussi) : un cache gardé afficherait d'anciens résultats.
            _candidatsParSession.Clear();
            _sessionsEnEchec.Clear();

            _rechargement = true;
            try
            {
                AnneesDisponibles.Clear();
                foreach (var annee in tacheAnnees.Result.OrderByDescending(a => a.DateDebut)) AnneesDisponibles.Add(annee);
                AnneeSelectionnee = AnneesDisponibles.FirstOrDefault(a => a.Id == anneeAvant)
                    ?? AnneeActive.Pour(AnneesDisponibles, DateTime.Today);
            }
            finally { _rechargement = false; }

            if (AnneeSelectionnee is not null) await RecalculerToutAsync();
            TexteMiseAJour = $"Mis à jour à {DateTime.Now:HH:mm}";
        }
        catch (Exception ex)
        {
            // Toute panne (base locale verrouillée par la synchronisation…) est dite. Au premier chargement, l'écran d'erreur remplace
            // tout (jamais « Aucune année scolaire » à la place d'une base illisible) ; en actualisation, les chiffres affichés restent,
            // mais l'en-tête dit qu'ils n'ont pas pu être relus.
            var message = ex is AppelApiEchoueException ? ex.Message : TraducteurErreurs.VersMessageHumain(ex);
            if (silencieux && AnneesDisponibles.Count > 0) TexteMiseAJour = $"Actualisation impossible ({message}) : chiffres de la lecture précédente.";
            else ErreurChargement = message;
        }
        finally
        {
            EstChargement = false;
            EstActualisation = false;
            _lectureEnCours = false;
        }

        if (_relire)
        {
            _relire = false;
            await ChargerAsync(silencieux: true);
        }
    }

    private bool _lectureEnCours;

    /// <summary>Vrai pendant que le chargement remplit la liste des années : le recalcul est fait une seule fois, après.</summary>
    private bool _rechargement;

    partial void OnAnneeSelectionneeChanged(AnneeScolaireApiDto? value)
    {
        if (!_rechargement) _ = RecalculerToutAsync();
    }
    partial void OnCycleSelectionneChanged(OptionCycleFiltre value) => RecalculerClassesDisponibles();
    partial void OnClasseSelectionneeChanged(OptionClasseFiltre? value) => RecalculerEffectifsEtExamens();
    partial void OnSexeSelectionneeChanged(OptionSexeFiltre value) => RecalculerEffectifsEtExamens();

    private async Task RecalculerToutAsync()
    {
        if (AnneeSelectionnee is null) return;

        RecalculerClassesDisponibles();
        await RecalculerResultatsExamensAsync();
    }

    /// <summary>Reconstruit ClassesDisponibles pour l'année/le cycle courants,
    /// puis délègue le reste du recalcul (RecalculerClasseSelectionneeChanged
    /// se charge du recalcul complet via le changement de ClasseSelectionnee).</summary>
    private void RecalculerClassesDisponibles()
    {
        if (AnneeSelectionnee is null) return;

        var classeAvant = ClasseSelectionnee?.Classe?.Id;
        ClassesDisponibles.Clear();
        ClassesDisponibles.Add(new OptionClasseFiltre("Toutes les classes", null));
        foreach (var classe in ClassesOuvertes(avecFiltreClasse: false)) ClassesDisponibles.Add(new OptionClasseFiltre(classe.Nom, classe));

        ClasseSelectionnee = ClassesDisponibles.FirstOrDefault(o => o.Classe?.Id == classeAvant) ?? ClassesDisponibles[0];
        RecalculerEffectifsEtExamens();
    }

    /// <summary>Classes de l'année choisie, non supprimées, selon le cycle (et la classe, si demandé), triées par nom.</summary>
    private List<ClasseApiDto> ClassesOuvertes(bool avecFiltreClasse)
    {
        if (AnneeSelectionnee is null) return [];
        IEnumerable<ClasseApiDto> classes = _classes.Where(c => c.AnneeScolaireId == AnneeSelectionnee.Id && !c.EstSupprime);
        if (CycleSelectionne.Valeur is { } cycle) classes = classes.Where(c => c.Cycle == cycle);
        if (avecFiltreClasse && ClasseSelectionnee?.Classe is { } choisie) classes = classes.Where(c => c.Id == choisie.Id);
        return classes.OrderBy(c => c.Nom, StringComparer.Ordinal).ToList();
    }

    /// <summary>Élèves comptés pour l'année choisie. L'année en cours ne compte que les élèves actifs ; une année passée garde son
    /// effectif historique (un élève parti depuis était bien inscrit cette année-là).</summary>
    private IReadOnlyList<(EleveApiDto Eleve, ClasseApiDto Classe)> ElevesComptes()
    {
        if (AnneeSelectionnee is null) return [];
        var enCours = ReglesEffectif.AnneeEnCours(AnneesDisponibles, DateTime.Today)?.Id == AnneeSelectionnee.Id;
        return ReglesEffectif.Inscrits(_eleves, _classes, _inscriptions, AnneeSelectionnee.Id, seulementActifs: enCours);
    }

    private IEnumerable<(EleveApiDto Eleve, ClasseApiDto Classe)> ObtenirElevesFiltres()
    {
        if (AnneeSelectionnee is null) return [];

        IEnumerable<(EleveApiDto Eleve, ClasseApiDto Classe)> filtrees = ElevesComptes();
        if (CycleSelectionne.Valeur is { } cycle) filtrees = filtrees.Where(l => l.Classe.Cycle == cycle);
        if (ClasseSelectionnee?.Classe is { } classeChoisie) filtrees = filtrees.Where(l => l.Classe.Id == classeChoisie.Id);
        if (SexeSelectionnee.Code is { } sexe) filtrees = filtrees.Where(l => l.Eleve.Sexe == sexe);
        return filtrees;
    }

    private void RecalculerEffectifsEtExamens()
    {
        RecalculerEffectifs();
        RecalculerRepartitionResultats(TypeExamenApi.Bepc, ResultatsBepc, v => BepcDisponible = v, v => BepcIndisponible = v);
        RecalculerRepartitionResultats(TypeExamenApi.Baccalaureat, ResultatsBaccalaureat, v => BaccalaureatDisponible = v, v => BaccalaureatIndisponible = v);
        RecalculerTauxReussiteGlobal();
    }

    private void RecalculerEffectifs()
    {
        var elevesFiltres = ObtenirElevesFiltres().ToList();
        var total = elevesFiltres.Count;
        TexteEffectifTotal = total.ToString(CultureInfo.InvariantCulture);

        // Toutes les classes ouvertes de la sélection, même vides : une classe sans élève existe et doit se voir.
        var classes = ClassesOuvertes(avecFiltreClasse: true);
        var effectifParClasse = elevesFiltres.GroupBy(l => l.Classe.Id).ToDictionary(g => g.Key, g => g.Count());
        TexteNombreClasses = classes.Count.ToString(CultureInfo.InvariantCulture);
        var parties = new[] { CycleApi.Primaire, CycleApi.College, CycleApi.Lycee }
            .Select(c => (Cycle: c, Nombre: classes.Count(x => x.Cycle == c)))
            .Where(p => p.Nombre > 0)
            .Select(p => $"{p.Nombre} {LibelleCycle(p.Cycle)}")
            .ToList();
        var vides = classes.Count(c => !effectifParClasse.ContainsKey(c.Id));
        if (vides > 0) parties.Add($"{vides} sans élève");
        TexteNombreClassesDelta = string.Join(" · ", parties);

        var avecSexe = elevesFiltres.Where(l => l.Eleve.Sexe is not null).ToList();
        var sansSexe = total - avecSexe.Count;
        RepartitionSexeDisponible = avecSexe.Count > 0;
        if (RepartitionSexeDisponible)
        {
            var filles = avecSexe.Count(l => l.Eleve.Sexe == "Féminin");
            var garcons = avecSexe.Count - filles;
            var pctFilles = Math.Round(filles * 100.0 / avecSexe.Count, 0);
            var pctGarcons = 100 - pctFilles;
            TexteRepartitionSexe = $"{pctFilles:0} % · {pctGarcons:0} %";
            TexteRepartitionSexeDetail = $"{filles} fille(s) · {garcons} garçon(s)" + (sansSexe > 0 ? $" · {sansSexe} non renseigné(s)" : string.Empty);
            SegmentsSexe = [new(pctGarcons, Pinceau("Sage600Brush")), new(pctFilles, Pinceau("InfoBrush"))];
            TexteCentreDonut = $"{pctGarcons:0} %";
        }
        else
        {
            TexteRepartitionSexe = "Non renseigné";
            TexteRepartitionSexeDetail = total == 0 ? "Aucun élève dans cette sélection." : "Aucun élève de cette sélection n'a de sexe renseigné.";
            SegmentsSexe = [];
            TexteCentreDonut = "—";
        }

        // Tranches d'âge + « Non renseigné » : la somme des barres égale toujours l'effectif total.
        EffectifParAge.Clear();
        var tranches = new (string Libelle, Func<int, bool> DansLaTranche)[]
        {
            ("≤ 10 ans", age => age <= 10),
            ("11–13 ans", age => age is > 10 and <= 13),
            ("14–16 ans", age => age is > 13 and <= 16),
            ("17–19 ans", age => age is > 16 and <= 19),
            ("20 ans et +", age => age > 19),
        };
        var ages = tranches.Select(t => (t.Libelle, Nombre: elevesFiltres.Count(l => l.Eleve.DateNaissance is { } d && t.DansLaTranche(CalculerAge(d))), Ton: "info")).ToList();
        var sansDate = elevesFiltres.Count(l => l.Eleve.DateNaissance is null);
        if (sansDate > 0) ages.Add(("Non renseigné", sansDate, "neutre"));
        var maxAge = ages.Count > 0 ? ages.Max(a => a.Nombre) : 0;
        foreach (var (libelle, nombre, ton) in ages)
            EffectifParAge.Add(Barre(libelle, nombre, maxAge, total, ton));

        EffectifParClasse.Clear();
        var maxClasse = effectifParClasse.Count > 0 ? effectifParClasse.Values.Max() : 0;
        foreach (var cycle in new[] { CycleApi.Primaire, CycleApi.College, CycleApi.Lycee })
        {
            var lignes = classes.Where(c => c.Cycle == cycle)
                .Select(c => Barre(c.Nom, effectifParClasse.GetValueOrDefault(c.Id), maxClasse, total, "sauge"))
                .ToList();
            if (lignes.Count > 0) EffectifParClasse.Add(new GroupeEffectifClasse(LibelleCycle(cycle).ToUpperInvariant(), lignes));
        }
    }

    /// <summary>Barre proportionnelle au plus grand groupe (lisible), part calculée sur l'ensemble (exacte).</summary>
    private static EffectifBarLigne Barre(string libelle, int nombre, int max, int total, string ton) =>
        new(libelle, max > 0 ? nombre * 100.0 / max : 0, nombre.ToString(CultureInfo.InvariantCulture), ton,
            total > 0 ? $"{Math.Round(nombre * 100.0 / total, 0):0} %" : "—");

    private async Task RecalculerResultatsExamensAsync()
    {
        if (AnneeSelectionnee is null) return;

        var sessionsAnnee = _sessions.Where(s => s.AnneeScolaireId == AnneeSelectionnee.Id).ToList();
        foreach (var session in sessionsAnnee)
        {
            if (_candidatsParSession.ContainsKey(session.Id)) continue;
            await ChargerCandidatsSessionAsync(session);
        }

        RecalculerEffectifsEtExamens();
    }

    /// <summary>Charge les candidats d'une session et distingue un échec
    /// réseau (<see cref="_sessionsEnEchec"/>, message "indisponible") d'une
    /// absence réelle de données — avant le 2026-10-06 (audit du module
    /// Statistiques), un échec partiel était silencieusement traduit en
    /// liste vide, donc indiscernable de "aucun candidat".</summary>
    private async Task ChargerCandidatsSessionAsync(SessionExamenApiDto session)
    {
        try
        {
            _candidatsParSession[session.Id] = await _serviceSessionsExamen.ObtenirCandidatsAsync(session.Id, CancellationToken.None);
            _sessionsEnEchec.Remove(session.Id);
        }
        catch (Exception)
        {
            // Toute panne : « Résultats indisponibles, Réessayer », jamais « aucun résultat ».
            _candidatsParSession.Remove(session.Id);
            _sessionsEnEchec.Add(session.Id);
        }
    }

    /// <summary>Recharge uniquement la session en échec du type demandé —
    /// utilisée par RessayerBepcCommand/RessayerBaccalaureatCommand, pour ne
    /// pas refaire tout le chargement initial pour une seule session.</summary>
    private async Task RessayerSessionAsync(TypeExamenApi type)
    {
        if (AnneeSelectionnee is null) return;
        var session = _sessions.FirstOrDefault(s => s.Type == type && s.AnneeScolaireId == AnneeSelectionnee.Id);
        if (session is null) return;

        await ChargerCandidatsSessionAsync(session);
        RecalculerEffectifsEtExamens();
    }

    [RelayCommand]
    private Task RessayerBepcAsync() => RessayerSessionAsync(TypeExamenApi.Bepc);

    [RelayCommand]
    private Task RessayerBaccalaureatAsync() => RessayerSessionAsync(TypeExamenApi.Baccalaureat);

    private void RecalculerRepartitionResultats(
        TypeExamenApi type, ObservableCollection<EffectifBarLigne> cible, Action<bool> definirDisponible, Action<bool> definirIndisponible)
    {
        cible.Clear();
        definirIndisponible(false);

        if (AnneeSelectionnee is null)
        {
            definirDisponible(false);
            return;
        }

        var session = _sessions.FirstOrDefault(s => s.Type == type && s.AnneeScolaireId == AnneeSelectionnee.Id);
        if (session is null)
        {
            definirDisponible(false);
            return;
        }

        if (_sessionsEnEchec.Contains(session.Id))
        {
            definirDisponible(false);
            definirIndisponible(true);
            return;
        }

        if (!_candidatsParSession.TryGetValue(session.Id, out var candidats))
        {
            definirDisponible(false);
            return;
        }

        // Même règle que l'effectif (ReglesEffectif) : élèves comptés cette année et dans le périmètre de l'utilisateur.
        var comptes = ElevesComptes().Select(l => l.Eleve.Id).ToHashSet();
        IEnumerable<CandidatExamenApiDto> filtres = candidats.Where(c => comptes.Contains(c.EleveId));
        if (ClasseSelectionnee?.Classe is { } classeChoisie) filtres = filtres.Where(c => c.ClasseId == classeChoisie.Id);
        else if (CycleSelectionne.Valeur is { } cycle) filtres = filtres.Where(c => _classesParId.TryGetValue(c.ClasseId, out var classe) && classe.Cycle == cycle);
        if (SexeSelectionnee.Code is { } sexe) filtres = filtres.Where(c => _elevesParId.TryGetValue(c.EleveId, out var eleve) && eleve.Sexe == sexe);

        var liste = filtres.ToList();
        definirDisponible(liste.Count > 0);
        if (liste.Count == 0) return;

        var admis = liste.Count(c => c.Resultat == ResultatExamenApi.Admis);
        var ajournes = liste.Count(c => c.Resultat == ResultatExamenApi.Ajourne);
        var enAttente = liste.Count(c => c.Resultat == ResultatExamenApi.EnAttente);
        var total = liste.Count;

        cible.Add(Barre("Admis", admis, total, total, "succes"));
        cible.Add(Barre("Ajourné", ajournes, total, total, "danger"));
        cible.Add(Barre("En attente", enAttente, total, total, "attente"));
    }

    private void RecalculerTauxReussiteGlobal()
    {
        var admis = ResultatsBepc.Concat(ResultatsBaccalaureat).Where(l => l.Libelle == "Admis").Sum(l => int.Parse(l.Valeur, CultureInfo.InvariantCulture));
        var ajournes = ResultatsBepc.Concat(ResultatsBaccalaureat).Where(l => l.Libelle == "Ajourné").Sum(l => int.Parse(l.Valeur, CultureInfo.InvariantCulture));
        var totalAvecResultat = admis + ajournes;

        if (totalAvecResultat == 0)
        {
            TexteTauxReussite = "—";
            TexteTauxReussiteDetail = "Aucun résultat enregistré";
            return;
        }

        var taux = Math.Round(admis * 100.0 / totalAvecResultat, 0);
        TexteTauxReussite = $"{taux:0} %";
        TexteTauxReussiteDetail = $"{admis} admis(es) sur {totalAvecResultat} résultat(s)";
    }

    /// <summary>« Exporter » : la photographie de la vue filtrée, en nombres bruts, pour le PDF et le classeur Excel. L'en-tête de
    /// l'école est facultatif : sans réseau, le rapport sort quand même, avec « Établissement ».</summary>
    public async Task<RapportStatistiques> ConstruireRapportAsync(CancellationToken ct = default)
    {
        EtablissementApiDto? etablissement = null;
        try { if (_serviceEtablissement is not null) etablissement = await _serviceEtablissement.ObtenirEtablissementAsync(ct); }
        catch (Exception) { /* Rapport sans nom ni logo d'école. */ }
        return ConstruireRapport(etablissement?.Nom ?? "Établissement",
            GenieSoft.Client.ViewModels.EmploiDuTemps.IdentiteEcoleEdt.DecoderDataUri(etablissement?.LogoUrl), DateTime.Now);
    }

    public RapportStatistiques ConstruireRapport(string ecole, byte[]? logo, DateTime maintenant)
    {
        var eleves = ObtenirElevesFiltres().ToList();
        var avecSexe = eleves.Where(l => l.Eleve.Sexe is not null).ToList();
        var classes = new List<LigneClasseRapport>();
        var classesOuvertes = ClassesOuvertes(avecFiltreClasse: true);
        foreach (var cycle in new[] { CycleApi.Primaire, CycleApi.College, CycleApi.Lycee })
            foreach (var classe in classesOuvertes.Where(c => c.Cycle == cycle))
            {
                var groupe = eleves.Where(l => l.Classe.Id == classe.Id).ToList();
                classes.Add(new LigneClasseRapport(LibelleCycle(cycle), classe.Nom, groupe.Count,
                    groupe.Count(l => l.Eleve.Sexe == "Féminin"), groupe.Count(l => l.Eleve.Sexe is not null && l.Eleve.Sexe != "Féminin")));
            }

        static int Nombre(IEnumerable<EffectifBarLigne> lignes, string libelle) =>
            lignes.Where(l => l.Libelle == libelle).Sum(l => int.Parse(l.Valeur, CultureInfo.InvariantCulture));
        ResultatExamenRapport Examen(string nom, bool disponible, IReadOnlyCollection<EffectifBarLigne> lignes) =>
            new(nom, disponible, Nombre(lignes, "Admis"), Nombre(lignes, "Ajourné"), Nombre(lignes, "En attente"));

        return new RapportStatistiques(
            ecole, logo, AnneeSelectionnee?.Libelle ?? "—", CycleSelectionne.Libelle, ClasseSelectionnee?.Libelle ?? "Toutes les classes",
            SexeSelectionnee.Libelle, maintenant, SessionUtilisateur.NomComplet ?? "—",
            eleves.Count, classesOuvertes.Count,
            avecSexe.Count == 0 ? null : avecSexe.Count(l => l.Eleve.Sexe == "Féminin"),
            avecSexe.Count == 0 ? null : avecSexe.Count(l => l.Eleve.Sexe != "Féminin"),
            [Examen("BEPC", BepcDisponible, ResultatsBepc), Examen("Baccalauréat", BaccalaureatDisponible, ResultatsBaccalaureat)],
            EffectifParAge.Select(l => new LigneAgeRapport(l.Libelle, int.Parse(l.Valeur, CultureInfo.InvariantCulture))).ToList(),
            classes);
    }

    /// <summary>À appeler par le code-behind avant d'ouvrir le sélecteur de
    /// fichiers — le dialogue système et l'écriture disque restent hors du
    /// ViewModel (même séparation que Finances/Documents), mais l'état
    /// visuel (bannière, bouton désactivé) reste piloté d'ici.</summary>
    public void DemarrerExport()
    {
        EstEnCoursExport = true;
        MessageErreurExport = null;
        MessageConfirmationExport = null;
    }

    /// <summary>L'utilisateur a fermé le sélecteur de fichiers sans choisir
    /// de destination : ce n'est pas un échec, on efface juste l'état "en
    /// cours" sans message.</summary>
    public void AnnulerExport() => EstEnCoursExport = false;

    public void SignalerExportReussi(string nomFichier)
    {
        EstEnCoursExport = false;
        MessageConfirmationExport = $"Export enregistré : {nomFichier}.";
    }

    public void SignalerExportEchoue(string raison)
    {
        EstEnCoursExport = false;
        MessageErreurExport = $"Impossible d'enregistrer le fichier : {raison}";
    }

    private static int CalculerAge(DateTime dateNaissance)
    {
        var aujourdHui = DateTime.Today;
        var age = aujourdHui.Year - dateNaissance.Year;
        if (dateNaissance.Date > aujourdHui.AddYears(-age)) age--;
        return age;
    }

    private static string LibelleCycle(CycleApi cycle) => cycle switch
    {
        CycleApi.Primaire => "Primaire",
        CycleApi.College => "Collège",
        CycleApi.Lycee => "Lycée",
        _ => cycle.ToString(),
    };

    /// <summary>Même mécanisme de résolution que TableauDeBordViewModel.Pinceau :
    /// SegmentDonut.Couleur veut un IBrush déjà résolu. Contrairement à ce
    /// précédent, cette méthode est désormais atteinte depuis des tests
    /// unitaires ordinaires (pas seulement [AvaloniaFact]) via
    /// RecalculerEffectifs : Application.Current peut y être null (aucune
    /// Application démarrée), ou bien exister mais appartenir au thread UI
    /// d'un autre test [AvaloniaFact] — y accéder hors de ce thread lève
    /// InvalidOperationException (Dispatcher.VerifyAccess). Les deux cas
    /// retombent proprement sur Transparent plutôt que de faire échouer tout
    /// le recalcul métier pour une simple couleur de graphique.</summary>
    private static IBrush Pinceau(string cle)
    {
        if (Application.Current is not { } app || !Dispatcher.UIThread.CheckAccess()) return Brushes.Transparent;
        return app.TryGetResource(cle, app.ActualThemeVariant, out var v) && v is IBrush pinceau ? pinceau : Brushes.Transparent;
    }
}
