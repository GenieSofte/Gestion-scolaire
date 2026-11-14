using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Client.ViewModels.Modals;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.EmploiDuTemps;

/// <summary>
/// Alimente EmploiDuTempsView : module refondu le 2026-09-21 (recommandation
/// UX/UI validée) pour remplacer les deux écrans séparés en lecture seule
/// (EmploiDuTempsViewModel côté classe, EmploiDuTempsEnseignantViewModel côté
/// enseignant, tous deux supprimés) par UN SEUL écran, désormais accessible
/// depuis son propre item de sidebar ("emploi-du-temps", voir
/// Controls/AppShell.cs) en plus des deux points d'entrée contextuels déjà
/// existants (menu "…" d'une fiche Classe/Enseignant).
///
/// Modèle : chaque CreneauEdt est un cours récurrent hebdomadaire, valable
/// toute l'année scolaire (pas de notion de semaine calendaire précise —
/// aucune donnée de ce genre n'existe côté serveur aujourd'hui, donc aucun
/// sélecteur de semaine n'est affiché : mieux vaut ne montrer aucune
/// navigation temporelle qu'une navigation qui ne changerait jamais rien à
/// l'affichage).
///
/// Rendu : grille horaire (jours en colonnes, heures en rangées), pas la
/// liste de journées de l'ancienne version — un emploi du temps se lit d'un
/// coup d'œil sur une grille, c'est le composant qui justifie ce module.
/// Chaque colonne de jour est un Canvas dont la hauteur totale
/// (<see cref="HauteurGrille"/>) et la position de chaque créneau
/// (BlocCreneauEdt.Top/Hauteur) sont calculées ici en pixels — la vue se
/// contente de lier Canvas.Top/Height, aucun calcul de mise en page côté
/// XAML/code-behind.
///
/// Revue d'équipe du 2026-10-05 (structuration "adaptable à toute école",
/// voir RAPPORT.md) : les 7 jours sont désormais tous affichés (était 6,
/// Dimanche omis — verrou d'interface pur, voir <see cref="LibellesJours"/>)
/// et <see cref="MessageConfirmation"/> informe enfin l'utilisateur après
/// "Nouveau créneau"/"Modifier"/"Archiver" (jusqu'ici la grille se
/// recontentait de se recharger en silence). <see cref="ConstruireExportCsv"/>
/// ajoute aussi la capacité d'export (par classe ou par enseignant, selon le
/// mode actif) qui manquait entièrement à ce module.
/// </summary>
public sealed partial class EmploiDuTempsViewModel : ViewModelBase
{
    // Actions affichées selon les droits (2026-10-30), mêmes droits que les services locaux.
    public bool PeutCreerCreneau { get; } = GardeDroits.Autorise(CodesPermission.CreneauEdtCreer);
    public bool PeutModifierCreneau { get; } = GardeDroits.Autorise(CodesPermission.CreneauEdtModifier);

    /// <summary>Les 7 jours (était limité à 6, Dimanche omis — revue
    /// d'équipe du 2026-10-05, voir RAPPORT.md) : CreneauEdt valide déjà
    /// JourSemaine de 1 à 7, aucune école de ce projet n'empêchait
    /// réellement Dimanche, seule cette grille le rendait inatteignable.</summary>
    private static readonly string[] LibellesJours = ["Lundi", "Mardi", "Mercredi", "Jeudi", "Vendredi", "Samedi", "Dimanche"];

    /// <summary>Échelle de la grille : 1.4 px/minute, soit 84px par heure —
    /// assez pour loger matière + sous-titre + salle sur un créneau d'une
    /// heure sans les tasser, sans non plus rendre la grille démesurément
    /// haute pour une journée de 8h-18h (840px, confortable dans le
    /// ScrollViewer qui enveloppe déjà tout l'écran).</summary>
    private const double PixelsParMinute = 1.4;

    private readonly ICreneauEdtRepository _serviceCreneaux;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IClasseRepository _serviceClasses;
    private readonly IAnneeScolaireRepository _serviceAnnees;
    private readonly IEtablissementRepository? _serviceEtablissement;
    private readonly IServiceVisuelsOfficiels? _serviceVisuels;

    private readonly (Guid ClasseId, string ClasseNom)? _classeInitiale;
    private readonly (Guid EnseignantId, string EnseignantNom)? _enseignantInitial;

    private IReadOnlyList<CreneauEdtApiDto> _tousLesCreneaux = [];
    private IReadOnlyDictionary<Guid, string> _nomsMatieres = new Dictionary<Guid, string>();
    private IReadOnlyDictionary<Guid, string> _nomsEnseignants = new Dictionary<Guid, string>();
    private IReadOnlyDictionary<Guid, string> _nomsClasses = new Dictionary<Guid, string>();
    private IReadOnlyList<SujetEdtOption> _classesOptions = [];
    private IReadOnlyList<SujetEdtOption> _enseignantsOptions = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool AErreur => ErreurChargement is not null;

    /// <summary>true = grille "Par classe" (les colonnes montrent les cours
    /// d'une classe, sous-titrés par l'enseignant), false = "Par enseignant"
    /// (les colonnes montrent les cours d'un enseignant à travers ses
    /// classes, sous-titrés par la classe). Jamais les deux affichés à la
    /// fois — c'est le même sélecteur qui décide de la liste de sujets ET du
    /// sous-titre de chaque bloc.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutExporterToutesLesClasses))]
    public partial bool ModeClasse { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutExporterToutesLesClasses))]
    public partial IReadOnlyList<SujetEdtOption> Sujets { get; set; } = [];

    [ObservableProperty]
    public partial SujetEdtOption? SujetSelectionne { get; set; }

    public ObservableCollection<RepereHeureEdt> Reperes { get; } = [];

    public ObservableCollection<JourColonneEdt> Colonnes { get; } = [];

    [ObservableProperty]
    public partial double HauteurGrille { get; set; }

    [ObservableProperty]
    public partial bool ADesCreneaux { get; set; }

    /// <summary>Légende sous la grille (une ligne par matière affichée).</summary>
    public ObservableCollection<LigneLegendeEdt> Legende { get; } = [];

    /// <summary>Thème sombre actif : posé par la vue (ActualThemeVariant), choisit les variantes de PaletteMatieres.</summary>
    [ObservableProperty]
    public partial bool ThemeSombre { get; set; }

    partial void OnThemeSombreChanged(bool value) => ReprojeterGrille();

    /// <summary>Jour du « aujourd'hui » de la grille (1 = lundi) ; injectable pour les tests.</summary>
    public Func<int> JourCourant { get; init; } = () => ((int)DateTime.Today.DayOfWeek + 6) % 7 + 1;

    /// <summary>Message de succès après "Nouveau créneau"/"Modifier le
    /// créneau"/"Archiver" (revue d'équipe du 2026-10-05) — jusqu'ici, la
    /// grille se recontentait de se recharger en silence après chacune de
    /// ces actions. Même mécanisme que MatieresListeViewModel.MessageConfirmation
    /// (RAPPORT.md §53) : effacé au début de chaque rechargement, posé après
    /// un rechargement réussi suite à une action.</summary>
    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }

    /// <summary>Ce qu'une action n'a pas pu faire (Point 8.4) : les cours que « Dupliquer ce jour vers… »
    /// n'a pas copiés, chacun avec sa raison. Posé et effacé comme <see cref="MessageConfirmation"/>.</summary>
    [ObservableProperty]
    public partial string? MessageProbleme { get; set; }

    /// <summary>Points 8.3 / 8.5 : null tant que les cours affichés ne se gênent pas ; sinon une phrase qui
    /// dit combien sont en conflit (les blocs concernés ont une bordure rouge et une info-bulle).</summary>
    [ObservableProperty]
    public partial string? AvertissementConflits { get; set; }

    public EmploiDuTempsViewModel() : this(
        ConteneurApplication.Fournisseur.GetRequiredService<ICreneauEdtRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
        ConteneurApplication.Fournisseur.GetService<IEtablissementRepository>(),
        ConteneurApplication.Fournisseur.GetService<IServiceVisuelsOfficiels>())
    {
    }

    public EmploiDuTempsViewModel(
        ICreneauEdtRepository serviceCreneaux, IMatiereRepository serviceMatieres,
        IEnseignantRepository serviceEnseignants, IClasseRepository serviceClasses,
        IAnneeScolaireRepository serviceAnnees,
        IEtablissementRepository? serviceEtablissement = null, IServiceVisuelsOfficiels? serviceVisuels = null)
    {
        _serviceCreneaux = serviceCreneaux;
        _serviceMatieres = serviceMatieres;
        _serviceEnseignants = serviceEnseignants;
        _serviceClasses = serviceClasses;
        _serviceAnnees = serviceAnnees;
        _serviceEtablissement = serviceEtablissement;
        _serviceVisuels = serviceVisuels;

        _classeInitiale = ContexteEmploiDuTempsClasse.Prochain;
        ContexteEmploiDuTempsClasse.Prochain = null;
        _enseignantInitial = ContexteEmploiDuTempsEnseignant.Prochain;
        ContexteEmploiDuTempsEnseignant.Prochain = null;

        // Un compte Enseignant ne voit que son propre emploi du temps (RAPPORT.md §145) : pas de mode Classe.
        if ((_enseignantInitial is not null && _classeInitiale is null) || SessionUtilisateur.EstEnseignant)
            ModeClasse = false;

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        // Le sujet affiché avant le rechargement : après « Nouveau créneau », « Modifier », « Archiver » ou
        // « Dupliquer », la grille doit rester sur la même classe (ou le même enseignant) au lieu de
        // revenir au premier de la liste.
        var sujetPrecedent = SujetSelectionne?.Id;

        EstChargement = true;
        ErreurChargement = null;
        MessageConfirmation = null;
        MessageProbleme = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter l'emploi du temps.";
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheCreneaux = _serviceCreneaux.ObtenirCreneauxAsync(null, null, ct);
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            await Task.WhenAll(tacheCreneaux, tacheMatieres, tacheEnseignants, tacheClasses);

            _tousLesCreneaux = tacheCreneaux.Result;
            _nomsMatieres = tacheMatieres.Result.ToDictionary(m => m.Id, m => m.Nom);
            _nomsEnseignants = tacheEnseignants.Result.ToDictionary(e => e.Id, e => $"{e.Prenom} {e.Nom}");
            _nomsClasses = tacheClasses.Result.ToDictionary(c => c.Id, c => c.Nom);

            _classesOptions = tacheClasses.Result.OrderBy(c => c.Nom).Select(c => new SujetEdtOption(c.Id, c.Nom)).ToList();
            _enseignantsOptions = tacheEnseignants.Result
                .Where(e => e.Actif && (!SessionUtilisateur.EstEnseignant || e.UtilisateurId == SessionUtilisateur.UtilisateurId))
                .OrderBy(e => e.Nom)
                .Select(e => new SujetEdtOption(e.Id, $"{e.Prenom} {e.Nom}")).ToList();

            Sujets = ModeClasse ? _classesOptions : _enseignantsOptions;
            SujetSelectionne =
                sujetPrecedent is { } precedent && Sujets.FirstOrDefault(s => s.Id == precedent) is { } conserve ? conserve :
                _classeInitiale is { } classe && ModeClasse ? Sujets.FirstOrDefault(s => s.Id == classe.ClasseId) :
                _enseignantInitial is { } enseignant && !ModeClasse ? Sujets.FirstOrDefault(s => s.Id == enseignant.EnseignantId) :
                Sujets.FirstOrDefault();

            ReprojeterGrille();
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurChargement = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargement = false;
        }
    }

    private static bool PeutBasculerMode() => !SessionUtilisateur.EstEnseignant;

    [RelayCommand(CanExecute = nameof(PeutBasculerMode))]
    private void BasculerModeClasse()
    {
        if (ModeClasse || SessionUtilisateur.EstEnseignant) return;
        ModeClasse = true;
        Sujets = _classesOptions;
        SujetSelectionne = Sujets.FirstOrDefault();
        MessageConfirmation = null;
        MessageProbleme = null;
    }

    [RelayCommand(CanExecute = nameof(PeutBasculerMode))]
    private void BasculerModeEnseignant()
    {
        if (!ModeClasse) return;
        ModeClasse = false;
        Sujets = _enseignantsOptions;
        SujetSelectionne = Sujets.FirstOrDefault();
        MessageConfirmation = null;
        MessageProbleme = null;
    }

    partial void OnSujetSelectionneChanged(SujetEdtOption? value)
    {
        MessageConfirmation = null;
        MessageProbleme = null;
        ReprojeterGrille();
    }

    private void ReprojeterGrille()
    {
        Reperes.Clear();
        Colonnes.Clear();
        Legende.Clear();

        if (SujetSelectionne is null)
        {
            HauteurGrille = 0;
            ADesCreneaux = false;
            return;
        }

        var creneauxPertinents = (ModeClasse
                ? _tousLesCreneaux.Where(c => c.ClasseId == SujetSelectionne.Id)
                : _tousLesCreneaux.Where(c => c.EnseignantId == SujetSelectionne.Id))
            .ToList();

        ADesCreneaux = creneauxPertinents.Count > 0;

        // Plancher/plafond par défaut de la journée scolaire (8h-18h, RAPPORT.md
        // et retours utilisateur) — élargis seulement si un créneau réel déborde
        // (jamais resserrés en dessous, un créneau isolé à 10h ne doit pas faire
        // disparaître les heures creuses avant/après). Était à tort 7h en
        // plancher (2026-09-30) : la grille affichait une heure creuse
        // supplémentaire dès le premier chargement, jamais demandée.
        var heureMin = TimeSpan.FromHours(8);
        var heureMax = TimeSpan.FromHours(18);
        foreach (var creneau in creneauxPertinents)
        {
            var debutArrondi = TimeSpan.FromHours(Math.Floor(creneau.HeureDebut.TotalHours));
            var finArrondie = TimeSpan.FromHours(Math.Ceiling(creneau.HeureFin.TotalHours));
            if (debutArrondi < heureMin) heureMin = debutArrondi;
            if (finArrondie > heureMax) heureMax = finArrondie;
        }

        HauteurGrille = (heureMax - heureMin).TotalMinutes * PixelsParMinute;

        for (var heure = heureMin; heure <= heureMax; heure += TimeSpan.FromHours(1))
        {
            Reperes.Add(new RepereHeureEdt((heure - heureMin).TotalMinutes * PixelsParMinute, $"{heure.Hours}h"));
        }

        // Points 8.3 / 8.5 : un cours qui en gêne un autre (même classe, même enseignant ou même salle au
        // même moment) est marqué sur la grille. Calculé sur TOUS les créneaux, pas seulement ceux du sujet
        // affiché : un enseignant pris dans une autre classe se voit aussi depuis celle-ci.
        var conflits = DisponibiliteCreneaux.ConflitsParCreneau(_tousLesCreneaux);
        var couleurs = PaletteMatieres.PourGrille(creneauxPertinents.Select(c => c.MatiereId));
        var aujourdhui = JourCourant();

        for (var jour = 1; jour <= 7; jour++)
        {
            var blocs = creneauxPertinents
                .Where(c => c.JourSemaine == jour)
                .OrderBy(c => c.HeureDebut)
                .Select(c =>
                {
                    var matiere = _nomsMatieres.GetValueOrDefault(c.MatiereId, "—");
                    var sousTitre = ModeClasse
                        ? _nomsEnseignants.GetValueOrDefault(c.EnseignantId, "—")
                        : _nomsClasses.GetValueOrDefault(c.ClasseId, "—");
                    var infoConflit = conflits.GetValueOrDefault(c.Id);
                    var (accent, fond, encre) = couleurs[c.MatiereId].PourTheme(ThemeSombre);
                    return new BlocCreneauEdt(
                        c.Id,
                        (c.HeureDebut - heureMin).TotalMinutes * PixelsParMinute,
                        Math.Max((c.HeureFin - c.HeureDebut).TotalMinutes * PixelsParMinute - 2, 24),
                        matiere,
                        sousTitre,
                        c.Salle,
                        accent, fond, encre,
                        $"{c.HeureDebut:hh\\hmm} – {c.HeureFin:hh\\hmm}",
                        infoConflit is not null,
                        infoConflit);
                })
                .ToList();

            var cibles = Enumerable.Range(1, 7).Where(autre => autre != jour)
                .Select(autre => new CibleDuplicationJour(jour, autre, LibellesJours[autre - 1]))
                .ToList();
            Colonnes.Add(new JourColonneEdt(LibellesJours[jour - 1], blocs, HauteurGrille, cibles, jour == aujourdhui));
        }

        foreach (var ligne in CalculerLegende(creneauxPertinents, _nomsMatieres, ModeClasse ? _nomsEnseignants : _nomsClasses,
                     ModeClasse ? c => c.EnseignantId : c => c.ClasseId, ThemeSombre))
        {
            Legende.Add(ligne);
        }

        var enConflit = Colonnes.Sum(c => c.Blocs.Count(b => b.AConflit));
        AvertissementConflits = enConflit switch
        {
            0 => null,
            1 => "1 cours de cet emploi du temps est en conflit avec un autre (bordure rouge). Ouvrez-le pour le corriger.",
            _ => $"{enConflit} cours de cet emploi du temps sont en conflit avec d'autres (bordure rouge). Ouvrez-les pour les corriger.",
        };
    }

    /// <summary>Légende : une ligne par matière (triée par nom), ses intervenants (enseignants en vue classe,
    /// classes en vue enseignant, séparés par « , ») et le total d'heures hebdomadaires de ses cours.</summary>
    public static IReadOnlyList<LigneLegendeEdt> CalculerLegende(
        IEnumerable<CreneauEdtApiDto> creneaux,
        IReadOnlyDictionary<Guid, string> nomsMatieres,
        IReadOnlyDictionary<Guid, string> nomsIntervenants,
        Func<CreneauEdtApiDto, Guid> intervenant,
        bool sombre)
    {
        var liste = creneaux.ToList();
        var couleurs = PaletteMatieres.PourGrille(liste.Select(c => c.MatiereId));
        return liste.GroupBy(c => c.MatiereId)
            .Select(g => new LigneLegendeEdt(
                nomsMatieres.GetValueOrDefault(g.Key, "—"),
                string.Join(", ", g.Select(c => nomsIntervenants.GetValueOrDefault(intervenant(c), "—")).Distinct().Order()),
                g.Sum(c => (c.HeureFin - c.HeureDebut).TotalHours),
                couleurs[g.Key].PourTheme(sombre).Accent))
            .OrderBy(l => l.Matiere, StringComparer.CurrentCulture)
            .ToList();
    }

    /// <summary>Les cours du sujet affiché (la classe ou l'enseignant sélectionné), tels que l'écran les montre.</summary>
    private IEnumerable<CreneauEdtApiDto> CreneauxDuSujet() =>
        SujetSelectionne is null
            ? []
            : ModeClasse
                ? _tousLesCreneaux.Where(c => c.ClasseId == SujetSelectionne.Id)
                : _tousLesCreneaux.Where(c => c.EnseignantId == SujetSelectionne.Id);

    /// <summary>« Dupliquer ce jour vers… » (Point 8.4 de l'audit) : recrée sur le jour choisi chaque cours
    /// affiché dans la colonne (même matière, enseignant, horaire et salle). Chaque copie passe par la même
    /// vérification de disponibilité que la modale (Point 8.1) : un cours qui se heurterait à un autre n'est
    /// pas copié, et la raison est donnée. Relancer la duplication ne crée donc jamais de doublon. Un refus du
    /// service sur un cours n'empêche pas les suivants.</summary>
    [RelayCommand]
    private async Task DupliquerJourAsync(CibleDuplicationJour? demande)
    {
        if (demande is null || SujetSelectionne is null || demande.Source == demande.Cible) return;

        MessageConfirmation = null;
        MessageProbleme = null;

        var jourSource = LibellesJours[demande.Source - 1].ToLowerInvariant();
        var jourCible = LibellesJours[demande.Cible - 1].ToLowerInvariant();

        var aCopier = CreneauxDuSujet()
            .Where(c => c.JourSemaine == demande.Source)
            .OrderBy(c => c.HeureDebut)
            .ThenBy(c => c.HeureFin)
            .ToList();
        if (aCopier.Count == 0)
        {
            MessageProbleme = $"Il n'y a aucun cours le {jourSource} à copier.";
            return;
        }

        var instantane = _tousLesCreneaux.ToList();
        var copies = 0;
        var refus = new List<string>();

        foreach (var cours in aCopier)
        {
            var etiquette = $"{_nomsMatieres.GetValueOrDefault(cours.MatiereId, "Cours")} ({DisponibiliteCreneaux.FormaterHeure(cours.HeureDebut)} à {DisponibiliteCreneaux.FormaterHeure(cours.HeureFin)})";

            var conflits = DisponibiliteCreneaux.Rechercher(
                instantane, cours.ClasseId, cours.EnseignantId, cours.Salle, cours.AnneeScolaireId,
                demande.Cible, cours.HeureDebut, cours.HeureFin);
            if (conflits.Count > 0)
            {
                refus.Add($"{etiquette} — {string.Join(" ", conflits.Select(c => c.Message))}");
                continue;
            }

            try
            {
                var id = await _serviceCreneaux.CreerCreneauAsync(
                    new CreerCreneauApiRequest(
                        cours.ClasseId, cours.MatiereId, cours.EnseignantId, cours.AnneeScolaireId,
                        demande.Cible, cours.HeureDebut, cours.HeureFin, cours.Salle),
                    CancellationToken.None);
                instantane.Add(cours with { Id = id, JourSemaine = demande.Cible });
                copies++;
            }
            catch (Exception ex) when (ErreursOperation.EstAttendue(ex, CancellationToken.None))
            {
                refus.Add($"{etiquette} — {ErreursOperation.MessagePourUtilisateur(ex)}");
            }
        }

        await ChargerAsync();

        if (copies > 0)
        {
            MessageConfirmation = $"{copies} cours copié{(copies > 1 ? "s" : "")} de {jourSource} vers {jourCible}.";
        }

        if (refus.Count > 0)
        {
            var details = string.Join(" ", refus.Take(3).Select(r => r.EndsWith('.') ? r : r + "."));
            var suite = refus.Count > 3 ? $" Et {refus.Count - 3} autre{(refus.Count - 3 > 1 ? "s" : "")}." : "";
            var entete = copies == 0 ? $"Aucun cours copié de {jourSource} vers {jourCible}. " : "";
            MessageProbleme = $"{entete}{refus.Count} cours non copié{(refus.Count > 1 ? "s" : "")} : {details}{suite}";
        }
    }

    [RelayCommand]
    private async Task NouveauCreneauAsync()
    {
        if (SujetSelectionne is null) return;

        var vm = ModeClasse
            ? new CreneauEdtViewModel(_tousLesCreneaux, SujetSelectionne, null, _serviceCreneaux, _serviceMatieres, _serviceEnseignants, _serviceClasses, _serviceAnnees)
            : new CreneauEdtViewModel(_tousLesCreneaux, null, SujetSelectionne, _serviceCreneaux, _serviceMatieres, _serviceEnseignants, _serviceClasses, _serviceAnnees);

        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            await ChargerAsync();
            MessageConfirmation = "Le créneau a été créé.";
        }
    }

    [RelayCommand]
    private async Task ModifierCreneauAsync(Guid creneauId)
    {
        var creneau = _tousLesCreneaux.FirstOrDefault(c => c.Id == creneauId);
        if (creneau is null) return;

        var vm = new CreneauEdtViewModel(_tousLesCreneaux, creneau, _nomsClasses.GetValueOrDefault(creneau.ClasseId, "—"), _serviceCreneaux, _serviceMatieres, _serviceEnseignants, _serviceClasses, _serviceAnnees);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            var archive = vm.ArchiveReussi;
            await ChargerAsync();
            MessageConfirmation = archive ? "Le créneau a été archivé." : "Le créneau a été modifié.";
        }
    }

    /// <summary>Exporte l'emploi du temps actuellement affiché (le sujet
    /// sélectionné, dans le mode actif) — revue d'équipe du 2026-10-05,
    /// demande explicite : une grille 7 jours (Lundi→Dimanche) × heures
    /// (7h→18h, élargie si un créneau réel déborde — même logique
    /// d'élargissement que <see cref="ReprojeterGrille"/>, jamais resserrée
    /// en dessous), les cours placés à leur jour/heure. CSV plutôt qu'un
    /// nouveau format de grille (HTML/PDF) : reste dans la convention déjà
    /// en place sur Stages/Enseignants/Élèves/Classes/Matières, directement
    /// lisible comme une grille une fois ouvert dans un tableur.</summary>
    public (string NomFichier, byte[] Contenu) ConstruireExportCsv()
    {
        if (SujetSelectionne is null)
            return ("emploi-du-temps.csv", Encoding.UTF8.GetPreamble());

        // Triés comme à l'écran (ReprojeterGrille) : un résultat identique d'un export à l'autre,
        // quel que soit l'ordre dans lequel la base a rendu les créneaux (Point 8.6 de l'audit).
        var creneauxPertinents = (ModeClasse
                ? _tousLesCreneaux.Where(c => c.ClasseId == SujetSelectionne.Id)
                : _tousLesCreneaux.Where(c => c.EnseignantId == SujetSelectionne.Id))
            .OrderBy(c => c.HeureDebut)
            .ThenBy(c => c.HeureFin)
            .ToList();

        // Même plage de départ que l'écran (8h–18h) : plus de ligne « 7h-8h » vide en tête.
        var heureMin = TimeSpan.FromHours(8);
        var heureMax = TimeSpan.FromHours(18);
        foreach (var creneau in creneauxPertinents)
        {
            var debutArrondi = TimeSpan.FromHours(Math.Floor(creneau.HeureDebut.TotalHours));
            var finArrondie = TimeSpan.FromHours(Math.Ceiling(creneau.HeureFin.TotalHours));
            if (debutArrondi < heureMin) heureMin = debutArrondi;
            if (finArrondie > heureMax) heureMax = finArrondie;
        }

        var builder = new StringBuilder();
        builder.AppendLine(string.Join(';', ["Heure", .. LibellesJours]));

        for (var heure = heureMin; heure < heureMax; heure += TimeSpan.FromHours(1))
        {
            var heureSuivante = heure + TimeSpan.FromHours(1);
            var cellules = new List<string> { $"{heure.Hours}h-{heureSuivante.Hours}h" };

            for (var jour = 1; jour <= 7; jour++)
            {
                // Tous les cours qui touchent cette heure, pas seulement le premier : les créneaux
                // se placent au quart d'heure, deux cours peuvent donc tenir dans la même heure.
                var dansLaCellule = creneauxPertinents
                    .Where(c => c.JourSemaine == jour && c.HeureDebut < heureSuivante && heure < c.HeureFin)
                    .ToList();
                if (dansLaCellule.Count == 0)
                {
                    cellules.Add(string.Empty);
                    continue;
                }

                // Plage horaire en préfixe seulement quand il faut départager plusieurs cours.
                var textes = dansLaCellule.Select(c =>
                    dansLaCellule.Count > 1
                        ? $"{DisponibiliteCreneaux.FormaterHeure(c.HeureDebut)}-{DisponibiliteCreneaux.FormaterHeure(c.HeureFin)} {DecrireCreneau(c)}"
                        : DecrireCreneau(c));
                cellules.Add(ChamperCsv(string.Join(" / ", textes)));
            }

            builder.AppendLine(string.Join(';', cellules));
        }

        var nomFichier = $"emploi-du-temps-{Slugifier(SujetSelectionne.Nom)}-{DateTime.Today:yyyy-MM-dd}.csv";
        return (nomFichier, Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray());
    }

    /// <summary>« Toutes les classes » n'a de sens qu'en vue par classe.</summary>
    public bool PeutExporterToutesLesClasses => ModeClasse && _classesOptions.Count > 1;

    /// <summary>Documents des exports PDF / Excel / Word : le sujet affiché, ou toutes les classes (un document par classe qui a
    /// des cours). Identité de l'école, signature et cachet lus au moment de l'export ; leur absence n'empêche rien.</summary>
    public async Task<IReadOnlyList<DocumentEmploiDuTemps>> PreparerDocumentsAsync(bool toutesLesClasses, CancellationToken ct = default)
    {
        if (SujetSelectionne is null) return [];

        EtablissementApiDto? etablissement = null;
        IReadOnlyList<VisuelOfficielLigne> visuels = [];
        IReadOnlyList<AnneeScolaireApiDto> annees = [];
        try { if (_serviceEtablissement is not null) etablissement = await _serviceEtablissement.ObtenirEtablissementAsync(ct); } catch (Exception) { /* Export sans en-tête d'école. */ }
        try { if (_serviceVisuels is not null) visuels = await _serviceVisuels.ObtenirAsync(ct); } catch (Exception) { /* Export sans signature ni cachet. */ }
        try { annees = await _serviceAnnees.ObtenirAnneesScolairesAsync(ct); } catch (Exception) { /* Export sans année scolaire. */ }

        var ecole = new IdentiteEcoleEdt(
            etablissement?.Nom ?? "Établissement",
            IdentiteEcoleEdt.DecoderDataUri(etablissement?.LogoUrl),
            visuels.FirstOrDefault(v => v.Type == GenieSoft.Domain.Enums.TypeVisuelOfficiel.Signature)?.Png,
            visuels.FirstOrDefault(v => v.Type == GenieSoft.Domain.Enums.TypeVisuelOfficiel.Cachet)?.Png,
            etablissement?.NomSignataire);

        var sujets = toutesLesClasses && ModeClasse ? _classesOptions : [SujetSelectionne];
        var maintenant = DateTime.Now;
        return sujets
            .Select(sujet => (sujet, cours: _tousLesCreneaux.Where(c => ModeClasse ? c.ClasseId == sujet.Id : c.EnseignantId == sujet.Id).ToList()))
            .Where(x => !toutesLesClasses || x.cours.Count > 0)
            .Select(x => DocumentEmploiDuTemps.Construire(x.sujet.Nom, ModeClasse, x.cours, _nomsMatieres,
                ModeClasse ? _nomsEnseignants : _nomsClasses, ecole,
                annees.FirstOrDefault(a => x.cours.Count > 0 && a.Id == x.cours[0].AnneeScolaireId), maintenant))
            .ToList();
    }

    /// <summary>« Maths (M. Diallo, Salle 7) » en mode classe, « Maths (6ème A, Salle 7) » en mode enseignant.</summary>
    private string DecrireCreneau(CreneauEdtApiDto creneau)
    {
        var matiere = _nomsMatieres.GetValueOrDefault(creneau.MatiereId, "—");
        var sousTitre = ModeClasse
            ? _nomsEnseignants.GetValueOrDefault(creneau.EnseignantId, "—")
            : _nomsClasses.GetValueOrDefault(creneau.ClasseId, "—");
        return string.IsNullOrWhiteSpace(creneau.Salle) ? $"{matiere} ({sousTitre})" : $"{matiere} ({sousTitre}, {creneau.Salle})";
    }

    private static string ChamperCsv(string valeur) => Utilitaires.ChampCsv.Ecrire(valeur);

    private static string Slugifier(string texte)
    {
        var builder = new StringBuilder();
        foreach (var caractere in texte.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(caractere)) builder.Append(caractere);
            else if (builder.Length > 0 && builder[^1] != '-') builder.Append('-');
        }

        var resultat = builder.ToString().Trim('-');
        return resultat.Length > 0 ? resultat : "emploi-du-temps";
    }
}
