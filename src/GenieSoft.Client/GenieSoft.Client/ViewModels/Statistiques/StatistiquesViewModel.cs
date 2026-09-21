using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Statistiques;

/// <summary>
/// Alimente StatistiquesView : 4 filtres réellement câblés (Année scolaire/
/// Cycle/Classe/Sexe) pilotant une SEULE population d'élèves filtrée, dont
/// dérivent toutes les statistiques (Effectif total, Nombre de classes,
/// répartition par sexe, Effectif par âge, Effectif par classe). Voir la
/// spec 2026-09-21-lot-3e-statistiques-design.md pour les deux conventions
/// de pourcentage (âge = part du total filtré, classe = part du maximum de
/// sa propre liste) et le traitement des élèves sans sexe renseigné (exclus
/// du calcul de répartition, comptés dans l'effectif total).
///
/// La StatCard "Taux de réussite global", le graphique MiniCourbe (BEPC/BAC)
/// et sa légende restent des données d'exemple inchangées — déjà
/// documentées comme telles par la vue (aucun domaine Examens n'existe).
/// </summary>
public partial class StatistiquesViewModel : ViewModelBase
{
    private readonly IEleveRepository _serviceEleves;
    private readonly IClasseRepository _serviceClasses;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;

    private IReadOnlyList<EleveApiDto> _eleves = [];
    private readonly Dictionary<Guid, EleveApiDto> _elevesParId = [];
    private IReadOnlyList<ClasseApiDto> _classes = [];
    private IReadOnlyList<InscriptionApiDto> _inscriptions = [];
    private IReadOnlyList<AnneeScolaireApiDto> _anneesDisponibles = [];

    /// <summary>Classes du Cycle actuellement sélectionné pour l'année en
    /// cours, résolues à chaque changement d'Année/Cycle. Élément
    /// conceptuel 0 = "Toutes les classes" (aucune entrée réelle dans cette
    /// liste, seulement dans ClassesLibelles) — ClasseIndex==0 signifie donc
    /// "aucun filtre Classe", ClasseIndex==i (i>=1) signifie
    /// _classesFiltrees[i-1].</summary>
    private IReadOnlyList<ClasseApiDto> _classesFiltrees = [];

    // ---------- Chargement initial ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool AErreur => ErreurChargement is not null;

    // ---------- entry-toolbar : Année/Classe pilotées par de vraies données, Cycle/Sexe restent des choix fixes ----------

    public ObservableCollection<string> AnneesLibelles { get; } = [];

    [ObservableProperty]
    public partial int AnneeIndex { get; set; }

    /// <summary>0 = "Tous les cycles", 1 = "Primaire", 2 = "Collège", 3 = "Lycée" — choix fixes, jamais chargés depuis un repository.</summary>
    [ObservableProperty]
    public partial int CycleIndex { get; set; }

    public ObservableCollection<string> ClassesLibelles { get; } = ["Toutes les classes"];

    [ObservableProperty]
    public partial int ClasseIndex { get; set; }

    /// <summary>0 = "Tous", 1 = "Filles", 2 = "Garçons" — choix fixes.</summary>
    [ObservableProperty]
    public partial int SexeIndex { get; set; }

    partial void OnAnneeIndexChanged(int value) => SurChangementFiltre(reconstruireClasses: true);
    partial void OnCycleIndexChanged(int value) => SurChangementFiltre(reconstruireClasses: true);
    partial void OnClasseIndexChanged(int value) => SurChangementFiltre(reconstruireClasses: false);
    partial void OnSexeIndexChanged(int value) => SurChangementFiltre(reconstruireClasses: false);

    // ---------- Statistiques calculées ----------

    [ObservableProperty]
    public partial int EffectifTotal { get; set; }

    [ObservableProperty]
    public partial int NombreClasses { get; set; }

    [ObservableProperty]
    public partial int NombreGarcons { get; set; }

    [ObservableProperty]
    public partial int NombreFilles { get; set; }

    public ObservableCollection<EffectifBarLigne> EffectifParAge { get; } = [];
    public ObservableCollection<EffectifBarLigne> EffectifClassePrimaire { get; } = [];
    public ObservableCollection<EffectifBarLigne> EffectifClasseCollege { get; } = [];
    public ObservableCollection<EffectifBarLigne> EffectifClasseLycee { get; } = [];

    public IReadOnlyList<SegmentDonut> Segments =>
    [
        new(NombreGarcons + NombreFilles == 0 ? 0 : NombreGarcons * 100.0 / (NombreGarcons + NombreFilles), Pinceau("Sage600Brush")),
        new(NombreGarcons + NombreFilles == 0 ? 0 : NombreFilles * 100.0 / (NombreGarcons + NombreFilles), Pinceau("InfoBrush")),
    ];

    private int? PourcentageFilles =>
        NombreFilles + NombreGarcons == 0 ? null : (int)Math.Round(NombreFilles * 100.0 / (NombreFilles + NombreGarcons));

    /// <summary>"{filles} % · {garçons} %" — le pourcentage garçons est 100 - filles pour que la somme fasse toujours 100 ; "—" si aucun sexe connu.</summary>
    public string RepartitionPourcentages =>
        PourcentageFilles is { } f ? $"{f} % · {100 - f} %" : "—";

    /// <summary>Élèves filtrés dont le sexe est absent ou non reconnu : comptés dans l'effectif total, exclus de la répartition.</summary>
    [ObservableProperty]
    public partial int NombreSexeInconnu { get; set; }

    /// <summary>Vrai si au moins une classe Primaire figure dans l'effectif par classe (groupe masqué sinon).</summary>
    public bool GroupePrimaireVisible => EffectifClassePrimaire.Count > 0;

    public string RepartitionEffectifs =>
        $"{NombreFilles} {(NombreFilles == 1 ? "fille" : "filles")} · {NombreGarcons} {(NombreGarcons == 1 ? "garçon" : "garçons")}"
        + (NombreSexeInconnu > 0 ? $" · {NombreSexeInconnu} {(NombreSexeInconnu == 1 ? "non renseigné" : "non renseignés")}" : "");

    private enum SexeClasse { Feminin, Masculin, Inconnu }

    // Permissif à dessein : après trim/sans accents/minuscules, tout ce qui commence par "f" est Féminin, par "m" Masculin, le reste (dont vide/null) Inconnu.
    private static SexeClasse ClasserSexe(string? sexe)
    {
        var texte = sexe?.Trim();
        if (string.IsNullOrEmpty(texte)) return SexeClasse.Inconnu;
        var normalise = new string(texte.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray())
            .ToLowerInvariant();
        if (normalise.StartsWith('f')) return SexeClasse.Feminin;
        if (normalise.StartsWith('m')) return SexeClasse.Masculin;
        return SexeClasse.Inconnu;
    }

    private bool CycleCorrespond(ClasseApiDto c) => CycleIndex switch
    {
        1 => c.Cycle == CycleApi.Primaire,
        2 => c.Cycle == CycleApi.College,
        3 => c.Cycle == CycleApi.Lycee,
        _ => true,
    };

    public string PourcentageGarconsCentre =>
        PourcentageFilles is { } f ? $"{100 - f} %" : "—";

    // ---------- dash-charts : données d'exemple, hors périmètre de ce lot (voir la spec) ----------

    public IReadOnlyList<Point> Points { get; } = [new(0, 64), new(260, 49.3), new(520, 38.3)];
    public IReadOnlyList<Point> PointsSecondaires { get; } = [new(0, 111.7), new(260, 93.3), new(520, 78.7)];

    public StatistiquesViewModel()
        : this(new ServiceElevesLocal(), new ServiceClassesLocal(), new ServiceInscriptionsLocal(), new ServiceAnneesScolairesLocal())
    {
    }

    public StatistiquesViewModel(
        IEleveRepository serviceEleves, IClasseRepository serviceClasses,
        IInscriptionRepository serviceInscriptions, IAnneeScolaireRepository serviceAnneesScolaires)
    {
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _serviceInscriptions = serviceInscriptions;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _ = ChargerDonneesInitialesAsync();
    }

    private async Task ChargerDonneesInitialesAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter les statistiques.";
            EstChargement = false;
            return;
        }

        try
        {
            _eleves = await _serviceEleves.ObtenirElevesAsync(CancellationToken.None);
            _elevesParId.Clear();
            foreach (var eleve in _eleves) _elevesParId[eleve.Id] = eleve; // indexeur : tolère un id dupliqué sans lever
            _classes = await _serviceClasses.ObtenirClassesAsync(CancellationToken.None);
            _inscriptions = await _serviceInscriptions.ObtenirInscriptionsAsync(CancellationToken.None);
            _anneesDisponibles = [.. (await _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(CancellationToken.None)).OrderByDescending(a => a.DateDebut)];

            // -1 avant de remplir la liste : garantit que l'AnneeIndex = 0 posé plus bas est un vrai changement
            // (donc une notification pour la ComboBox), même si elle n'a jamais renvoyé de -1 avec une liste vide.
            AnneeIndex = -1;
            AnneesLibelles.Clear();
            foreach (var annee in _anneesDisponibles) AnneesLibelles.Add(annee.Libelle);

            EstChargement = false;
            AnneeIndex = 0; // la plus récente (liste déjà triée par DateDebut décroissante)
            ReconstruireClassesFiltrees();
            RecalculerStatistiques();
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
            EstChargement = false;
        }
        catch (DomainException ex)
        {
            ErreurChargement = ex.Message;
            EstChargement = false;
        }
    }

    private void SurChangementFiltre(bool reconstruireClasses)
    {
        if (!EstPret) return; // évite un recalcul pendant le chargement initial (AnneeIndex=0 posé avant que _eleves ne soit prêt)

        if (reconstruireClasses)
        {
            ReconstruireClassesFiltrees();
            ClasseIndex = 0; // "Toutes les classes" — la classe précédemment sélectionnée peut ne plus exister dans le nouveau Cycle/Année.
        }

        RecalculerStatistiques();
    }

    /// <summary>Reconstruit la liste des classes proposées par le filtre
    /// Classe : celles de l'année sélectionnée, restreintes au Cycle
    /// sélectionné (toutes si CycleIndex==0).</summary>
    private void ReconstruireClassesFiltrees()
    {
        if (_anneesDisponibles.Count == 0 || AnneeIndex < 0 || AnneeIndex >= _anneesDisponibles.Count) return;
        var anneeId = _anneesDisponibles[AnneeIndex].Id;

        _classesFiltrees = _classes
            .Where(c => c.AnneeScolaireId == anneeId)
            .Where(CycleCorrespond)
            .OrderBy(c => c.Nom)
            .ToList();

        ClassesLibelles.Clear();
        ClassesLibelles.Add("Toutes les classes");
        foreach (var classe in _classesFiltrees) ClassesLibelles.Add(classe.Nom);
    }

    /// <summary>Résout la population d'élèves filtrée courante (Année+Cycle+Classe+Sexe) et recalcule toutes les statistiques qui en dérivent.</summary>
    private void RecalculerStatistiques()
    {
        if (_anneesDisponibles.Count == 0 || AnneeIndex < 0 || AnneeIndex >= _anneesDisponibles.Count) return;
        var anneeId = _anneesDisponibles[AnneeIndex].Id;

        var classesDuCycle = _classes
            .Where(c => c.AnneeScolaireId == anneeId)
            .Where(CycleCorrespond)
            .ToList();
        if (ClasseIndex > 0 && ClasseIndex - 1 < _classesFiltrees.Count)
            classesDuCycle = classesDuCycle.Where(c => c.Id == _classesFiltrees[ClasseIndex - 1].Id).ToList();
        var classeIdsDuCycle = classesDuCycle.Select(c => c.Id).ToHashSet();

        var inscriptionsFiltrees = _inscriptions
            .Where(i => i.AnneeScolaireId == anneeId && classeIdsDuCycle.Contains(i.ClasseId))
            .ToList();

        var elevesFiltres = inscriptionsFiltrees
            .Select(i => _elevesParId.GetValueOrDefault(i.EleveId))
            .Where(e => e is not null)
            .Select(e => e!)
            .DistinctBy(e => e.Id) // un élève inscrit deux fois la même année (ex. Transfert) ne compte qu'une fois
            .Where(e => SexeIndex switch
            {
                1 => ClasserSexe(e.Sexe) == SexeClasse.Feminin,
                2 => ClasserSexe(e.Sexe) == SexeClasse.Masculin,
                _ => true,
            })
            .ToList();

        var eleveIdsFiltres = elevesFiltres.Select(e => e.Id).ToHashSet();

        EffectifTotal = elevesFiltres.Count;
        // "Nombre de classes" reflète la MÊME population filtrée que le reste (y compris Sexe) — une classe sans aucun
        // élève filtré (ex. aucune fille dans cette classe si SexeIndex==1) ne compte plus, cohérent avec la spec.
        NombreClasses = classesDuCycle.Count(c => inscriptionsFiltrees.Any(i => i.ClasseId == c.Id && eleveIdsFiltres.Contains(i.EleveId)));
        NombreGarcons = elevesFiltres.Count(e => ClasserSexe(e.Sexe) == SexeClasse.Masculin);
        NombreFilles = elevesFiltres.Count(e => ClasserSexe(e.Sexe) == SexeClasse.Feminin);
        NombreSexeInconnu = elevesFiltres.Count(e => ClasserSexe(e.Sexe) == SexeClasse.Inconnu);
        OnPropertyChanged(nameof(Segments));
        OnPropertyChanged(nameof(RepartitionPourcentages));
        OnPropertyChanged(nameof(RepartitionEffectifs));
        OnPropertyChanged(nameof(PourcentageGarconsCentre));

        RecalculerEffectifParAge(elevesFiltres);
        RecalculerEffectifParClasse(inscriptionsFiltrees, classesDuCycle, eleveIdsFiltres);
    }

    private void RecalculerEffectifParAge(IReadOnlyList<EleveApiDto> elevesFiltres)
    {
        var aujourdHui = DateTime.Today;
        int AgeDe(EleveApiDto eleve)
        {
            var age = aujourdHui.Year - eleve.DateNaissance.Year;
            if (eleve.DateNaissance.Date > aujourdHui.AddYears(-age)) age--;
            return age;
        }

        var tranches = new (string Libelle, Func<int, bool> DansLaTranche)[]
        {
            ("< 11 ans", age => age < 11),
            ("11-12 ans", age => age is >= 11 and <= 12),
            ("13-14 ans", age => age is >= 13 and <= 14),
            ("15-16 ans", age => age is >= 15 and <= 16),
            ("17-18 ans", age => age is >= 17 and <= 18),
            ("19 ans +", age => age >= 19),
        };

        var total = elevesFiltres.Count;
        EffectifParAge.Clear();
        foreach (var (libelle, dansLaTranche) in tranches)
        {
            var effectif = elevesFiltres.Count(e => dansLaTranche(AgeDe(e)));
            var pourcentage = total == 0 ? 0 : effectif * 100.0 / total;
            EffectifParAge.Add(new EffectifBarLigne(libelle, pourcentage, effectif.ToString()));
        }
    }

    private void RecalculerEffectifParClasse(
        IReadOnlyList<InscriptionApiDto> inscriptionsFiltrees, IReadOnlyList<ClasseApiDto> classesDuCycle, HashSet<Guid> eleveIdsFiltres)
    {
        void Remplir(ObservableCollection<EffectifBarLigne> cible, CycleApi cycle)
        {
            // Compte les inscriptions dont l'élève appartient à la population déjà filtrée (Sexe inclus) — même
            // population que EffectifTotal/NombreClasses, pas un recalcul indépendant.
            var lignes = classesDuCycle
                .Where(c => c.Cycle == cycle)
                .Select(c => (c.Nom, Effectif: inscriptionsFiltrees.Count(i => i.ClasseId == c.Id && eleveIdsFiltres.Contains(i.EleveId))))
                .OrderByDescending(l => l.Effectif)
                .ToList();
            var max = lignes.Count == 0 ? 0 : lignes.Max(l => l.Effectif);

            cible.Clear();
            foreach (var (nom, effectif) in lignes)
            {
                var pourcentage = max == 0 ? 0 : effectif * 100.0 / max;
                cible.Add(new EffectifBarLigne(nom, pourcentage, effectif.ToString()));
            }
        }

        Remplir(EffectifClassePrimaire, CycleApi.Primaire);
        Remplir(EffectifClasseCollege, CycleApi.College);
        Remplir(EffectifClasseLycee, CycleApi.Lycee);
        OnPropertyChanged(nameof(GroupePrimaireVisible));
    }

    private static IBrush Pinceau(string cle)
        => Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v) && v is IBrush pinceau
            ? pinceau
            : Brushes.Transparent;
}
