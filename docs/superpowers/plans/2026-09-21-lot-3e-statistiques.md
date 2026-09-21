# Lot 3e (reconstruction de l'écran Statistiques) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Reconstruire `StatistiquesViewModel`/`StatistiquesView.axaml` (actuellement 100 % figés) pour calculer de vraies statistiques à partir des repositories locaux déjà existants, avec 4 filtres réellement câblés (Année scolaire/Cycle/Classe/Sexe) pilotant une population d'élèves filtrée commune.

**Architecture:** Aucun nouveau repository — extension d'un DTO existant (`EleveApiDto` gagne `DateNaissance`/`Sexe`) et réutilisation de `IEleveRepository`/`IClasseRepository`/`IInscriptionRepository`/`IAnneeScolaireRepository` déjà locaux. Toute la logique de filtrage/agrégation vit dans `StatistiquesViewModel` — première fois dans ce sous-projet que la logique métier principale d'un lot n'est pas dans une couche repository.

**Tech Stack:** .NET 10 (Avalonia, `GenieSoft.Client`), CommunityToolkit.Mvvm, xUnit.

**Spec:** `docs/superpowers/specs/2026-09-21-lot-3e-statistiques-design.md`

## Global Constraints

- Nommage français partout (classes, méthodes, variables, messages).
- Un commit par tâche. TDD pour toute la logique d'agrégation (Task 2).
- SDK : `~/.dotnet/dotnet` (10.0.301) pour tous les projets de ce lot (`GenieSoft.Client`, `GenieSoft.Client.Tests` — net10.0 uniquement, ce lot ne touche aucun projet net8.0).
- **Deux conventions de pourcentage différentes, à respecter exactement, pas à harmoniser** : "Effectif par âge" utilise le pourcentage du TOTAL de la population filtrée ; "Effectif par classe" utilise le pourcentage du MAXIMUM de sa propre liste (la classe la plus peuplée = 100).
- **Cycle `Primaire`** : le filtre Cycle de la maquette n'offre que "Tous les cycles"/"Collège"/"Lycée" (jamais "Primaire" en option), et "Effectif par classe" n'a que 2 groupes (Collège/Lycée). Un élève de cycle Primaire (s'il en existe) compte dans "Effectif total"/"Effectif par âge"/répartition par sexe quand le filtre Cycle vaut "Tous les cycles", mais ses classes n'apparaissent dans aucun des deux groupes d'"Effectif par classe" — écart assumé, hérité de la structure à 2 groupes déjà fixée par la maquette, pas une régression de ce lot.
- **Hors périmètre, ne pas toucher** : la StatCard "Taux de réussite global" (4ᵉ carte), le graphique `MiniCourbe` (taux de réussite BEPC/BAC) et sa légende, l'action "Exporter" — tous restent des données d'exemple déjà documentées comme telles par la vue elle-même.

---

### Task 1: Extension d'EleveApiDto (DateNaissance, Sexe)

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEleves.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceElevesLocal.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesListeViewFlyoutTests.cs`

**Interfaces:**
- Consumes : `GenieSoft.Domain.Entities.Eleve` (propriétés `DateNaissance : DateTime`, `Sexe : string?`, déjà existantes, ctor `(Guid etablissementId, string numeroMatricule, string prenom, string nom, DateTime dateNaissance, Guid statutEleveId, string? sexe)`).
- Produces : `EleveApiDto` avec 2 champs supplémentaires en fin de liste positionnelle (`DateTime DateNaissance, string? Sexe`), consommés par la Task 2 (`StatistiquesViewModel`).

**Note de portée, assumée, pas un oubli** : le serveur (`GenieSoft.Application.Eleves.Queries.ObtenirEleves.EleveDto`, vérifié) n'expose pas non plus ces deux champs aujourd'hui — `GET /api/eleves` ne les renverra donc pas. `ServiceEleves.cs` (HTTP) n'est déjà appelé par AUCUN écran câblé de ce sous-projet depuis la fin du lot 3b (tous les domaines HTTP directs ont été remplacés par des repositories locaux) : c'est un chemin mort, conservé dans le code mais non exercé. Ajouter ces 2 champs au DTO client sans toucher au contrat serveur est donc sans risque fonctionnel réel — si `ServiceEleves.ObtenirElevesAsync` était un jour réactivé, `DateNaissance` reviendrait à `default` et `Sexe` à `null` silencieusement (aucune exception, la désérialisation System.Text.Json d'un record ne lève pas sur une propriété manquante). Ce lot ne touche PAS `GenieSoft.Application`/`GenieSoft.Api` — cohérent avec tous les lots précédents de ce sous-projet, qui ne touchent jamais le serveur.

- [ ] **Step 1 : étendre `EleveApiDto`**

Dans `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEleves.cs`, remplacer :

```csharp
public sealed record EleveApiDto(Guid Id, string NumeroMatricule, string Prenom, string Nom, Guid StatutEleveId, bool Actif);
```

par :

```csharp
/// <summary>DateNaissance/Sexe : ajoutés au lot 3e (Statistiques) pour les
/// calculs de tranches d'âge et de répartition par sexe. Le serveur
/// (GET /api/eleves) ne renvoie pas encore ces deux champs — sans
/// conséquence, ServiceEleves (HTTP) n'est appelé par aucun écran câblé
/// depuis la fin du lot 3b (voir le plan du lot 3e, Task 1).</summary>
public sealed record EleveApiDto(
    Guid Id, string NumeroMatricule, string Prenom, string Nom, Guid StatutEleveId, bool Actif,
    DateTime DateNaissance, string? Sexe);
```

- [ ] **Step 2 : mettre à jour le mapping dans `ServiceElevesLocal.cs`**

Dans `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceElevesLocal.cs`, remplacer :

```csharp
.Select(e => new EleveApiDto(e.Id, e.NumeroMatricule, e.Prenom, e.Nom, e.StatutEleveId, e.Actif))
```

par :

```csharp
.Select(e => new EleveApiDto(e.Id, e.NumeroMatricule, e.Prenom, e.Nom, e.StatutEleveId, e.Actif, e.DateNaissance, e.Sexe))
```

- [ ] **Step 3 : corriger le seul autre point de construction du projet**

Dans `src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesListeViewFlyoutTests.cs`, remplacer :

```csharp
new EleveApiDto(Guid.NewGuid(), "M-0001", "Awa", "Kader", Guid.NewGuid(), true),
```

par :

```csharp
new EleveApiDto(Guid.NewGuid(), "M-0001", "Awa", "Kader", Guid.NewGuid(), true, new DateTime(2012, 3, 15), "Féminin"),
```

- [ ] **Step 4 : vérifier qu'aucun autre point de construction n'existe**

Run: `grep -rn "new EleveApiDto(" --include="*.cs" src/` — confirmer que seuls les 2 fichiers ci-dessus apparaissent (avec leurs nouvelles signatures). Si un troisième site apparaît (jamais vu pendant l'écriture de ce plan), le mettre à jour de la même façon avant de continuer.

- [ ] **Step 5 : vérifier la compilation et lancer la suite de tests complète**

Run: `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client`
Expected: 0 erreur.

Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: tous les tests passent, y compris `ElevesListeViewFlyoutTests` (aucune régression). Un flake pré-existant et sans rapport est connu : `PerformanceListeTests.LaPremiereMiseEnPageDeCinqCentsLignesEstRapide` (test de timing, à ignorer s'il échoue).

- [ ] **Step 6 : commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEleves.cs \
        src/GenieSoft.Client/GenieSoft.Client/Services/ServiceElevesLocal.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesListeViewFlyoutTests.cs
git commit -m "feat(client): expose DateNaissance et Sexe sur EleveApiDto"
```

---

### Task 2: StatistiquesViewModel — filtrage réel et agrégation (C# uniquement)

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Statistiques/StatistiquesViewModel.cs` (réécriture complète)
- Create: `src/GenieSoft.Client/GenieSoft.Client.Tests/ViewModels/Statistiques/StatistiquesViewModelTests.cs`

**Interfaces:**
- Consumes : `IEleveRepository.ObtenirElevesAsync` (Task 1, `EleveApiDto` étendu), `IClasseRepository.ObtenirClassesAsync` (`ClasseApiDto(Guid Id, string Nom, Guid NiveauClasseId, Guid? FiliereId, Guid AnneeScolaireId, int? Capacite, CycleApi Cycle, TypeEnseignementApi TypeEnseignement)`), `IInscriptionRepository.ObtenirInscriptionsAsync` (`InscriptionApiDto(Guid Id, Guid EleveId, Guid AnneeScolaireId, Guid ClasseId, TypeInscriptionApi TypeInscription, StatutInscriptionApi StatutInscription)`), `IAnneeScolaireRepository.ObtenirAnneesScolairesAsync` (`AnneeScolaireApiDto(Guid Id, string Libelle, DateTime DateDebut, DateTime DateFin)`), `CycleApi { Primaire, College, Lycee }`, `SessionUtilisateur.EstConnecte`, `AppelApiEchoueException`, `DomainException`, `EffectifBarLigne(string Libelle, double Pourcentage, string Valeur)` (déjà existant, `ViewModels/Statistiques/EffectifBarLigne.cs`, inchangé).
- Produces : rien de nouveau consommé ailleurs — cette tâche ne change que ce fichier (plus son fichier de test). `StatistiquesView.axaml` (Task 3) consomme les propriétés/commandes posées ici.

**Décisions de conception, à appliquer telles quelles (déjà validées, ne pas re-décider) :**
1. **Une seule population filtrée** alimente toutes les statistiques (Effectif total, Nombre de classes, répartition par sexe, Effectif par âge, Effectif par classe) — pas de logique de filtrage séparée par carte.
2. **Année scolaire** : toujours une année précise sélectionnée (jamais "Toutes les années", la maquette elle-même n'offre pas cette option) — par défaut celle dont `DateDebut` est la plus récente (même heuristique qu'au lot 3d, aucun signal "année en cours" n'existe sur `AnneeScolaireApiDto`).
3. **Cascade Cycle → Classe** : la liste des classes proposées dépend du Cycle sélectionné (et de l'Année) ; changer le Cycle ou l'Année réinitialise la sélection de Classe à "Toutes les classes".
4. **Pas de nouvelle collection `ObservableCollection<ClasseApiDto>` exposée directement au ComboBox** : pour rester au plus près du patron déjà existant dans ce fichier (`SelectedIndex` + littéraux `ComboBoxItem` pour Cycle/Sexe, jamais changé), Année et Classe gardent aussi un `SelectedIndex` (`AnneeIndex`/`ClasseIndex`, déjà existants) mais l'`ItemsSource` de leur `ComboBox` devient une liste de libellés réels reconstruite dynamiquement (`AnneesLibelles`/`ClassesLibelles`, `ObservableCollection<string>`), avec un index 0 = "Toutes les classes" pour Classe uniquement (Année n'a pas d'option "Toutes"). Le ViewModel garde en interne la correspondance index → objet réel (`_anneesDisponibles`/`_classesFiltrees`, `IReadOnlyList<...>`) pour résoudre la sélection réelle à partir de l'index.

- [ ] **Step 1 : écrire les tests de la logique d'agrégation qui échouent (RED)**

Create `src/GenieSoft.Client/GenieSoft.Client.Tests/ViewModels/Statistiques/StatistiquesViewModelTests.cs` :

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Statistiques;
using Xunit;

namespace GenieSoft.Client.Tests.ViewModels.Statistiques;

public class StatistiquesViewModelTests
{
    private sealed class ServiceElevesDeTest : IEleveRepository
    {
        private readonly IReadOnlyList<EleveApiDto> _eleves;
        public ServiceElevesDeTest(IReadOnlyList<EleveApiDto> eleves) => _eleves = eleves;
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult(_eleves);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class ServiceClassesDeTest : IClasseRepository
    {
        private readonly IReadOnlyList<ClasseApiDto> _classes;
        public ServiceClassesDeTest(IReadOnlyList<ClasseApiDto> classes) => _classes = classes;
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult(_classes);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class ServiceInscriptionsDeTest : IInscriptionRepository
    {
        private readonly IReadOnlyList<InscriptionApiDto> _inscriptions;
        public ServiceInscriptionsDeTest(IReadOnlyList<InscriptionApiDto> inscriptions) => _inscriptions = inscriptions;
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult(_inscriptions);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class ServiceAnneesScolairesDeTest : IAnneeScolaireRepository
    {
        private readonly IReadOnlyList<AnneeScolaireApiDto> _annees;
        public ServiceAnneesScolairesDeTest(IReadOnlyList<AnneeScolaireApiDto> annees) => _annees = annees;
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult(_annees);
    }

    /// <summary>Un jeu de données minimal mais réaliste : 1 année scolaire,
    /// 2 classes (une Collège, une Lycée), 4 élèves inscrits (2 par classe),
    /// sexes/dates de naissance variés dont un élève sans sexe renseigné.</summary>
    private static (Guid AnneeId, Guid ClasseCollegeId, Guid ClasseLyceeId, StatistiquesViewModel Vm) CreerViewModelDeTest()
    {
        var anneeId = Guid.NewGuid();
        var classeCollegeId = Guid.NewGuid();
        var classeLyceeId = Guid.NewGuid();
        var maintenant = DateTime.Today;

        var annees = new List<AnneeScolaireApiDto> { new(anneeId, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 6, 30)) };
        var classes = new List<ClasseApiDto>
        {
            new(classeCollegeId, "6ème A", Guid.NewGuid(), null, anneeId, null, CycleApi.College, TypeEnseignementApi.General),
            new(classeLyceeId, "2nde A", Guid.NewGuid(), null, anneeId, null, CycleApi.Lycee, TypeEnseignementApi.General),
        };

        var eleve1 = Guid.NewGuid();
        var eleve2 = Guid.NewGuid();
        var eleve3 = Guid.NewGuid();
        var eleve4 = Guid.NewGuid();
        var eleves = new List<EleveApiDto>
        {
            new(eleve1, "M-0001", "A", "A", Guid.NewGuid(), true, maintenant.AddYears(-12), "Masculin"),
            new(eleve2, "M-0002", "B", "B", Guid.NewGuid(), true, maintenant.AddYears(-13), "Féminin"),
            new(eleve3, "M-0003", "C", "C", Guid.NewGuid(), true, maintenant.AddYears(-16), "Masculin"),
            new(eleve4, "M-0004", "D", "D", Guid.NewGuid(), true, maintenant.AddYears(-17), null),
        };
        var inscriptions = new List<InscriptionApiDto>
        {
            new(Guid.NewGuid(), eleve1, anneeId, classeCollegeId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
            new(Guid.NewGuid(), eleve2, anneeId, classeCollegeId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
            new(Guid.NewGuid(), eleve3, anneeId, classeLyceeId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
            new(Guid.NewGuid(), eleve4, anneeId, classeLyceeId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
        };

        SessionUtilisateur.Ouvrir("jeton-de-test", Guid.NewGuid(), "Utilisateur de Test", []);

        var vm = new StatistiquesViewModel(
            new ServiceElevesDeTest(eleves), new ServiceClassesDeTest(classes),
            new ServiceInscriptionsDeTest(inscriptions), new ServiceAnneesScolairesDeTest(annees));

        return (anneeId, classeCollegeId, classeLyceeId, vm);
    }

    [Fact]
    public async Task Chargement_initial_calcule_l_effectif_total_sur_tous_les_eleves_filtres()
    {
        var (_, _, _, vm) = CreerViewModelDeTest();
        await Task.Delay(50); // laisse le constructeur terminer son chargement asynchrone fire-and-forget

        Assert.Equal(4, vm.EffectifTotal);
    }

    [Fact]
    public async Task Repartition_par_sexe_exclut_les_eleves_sans_sexe_renseigne()
    {
        var (_, _, _, vm) = CreerViewModelDeTest();
        await Task.Delay(50);

        // 3 élèves ont un sexe renseigné (2 Masculin, 1 Féminin) sur les 4 filtrés — le 4e (sexe null) est exclu du calcul.
        Assert.Equal(2, vm.NombreGarcons);
        Assert.Equal(1, vm.NombreFilles);
    }

    [Fact]
    public async Task Filtrer_par_cycle_lycee_ne_garde_que_les_eleves_de_2nde()
    {
        var (_, _, classeLyceeId, vm) = CreerViewModelDeTest();
        await Task.Delay(50);

        vm.CycleIndex = 2; // "Lycée"

        Assert.Equal(2, vm.EffectifTotal);
    }

    [Fact]
    public async Task Effectif_par_classe_utilise_le_pourcentage_du_maximum_de_la_liste()
    {
        var (_, _, _, vm) = CreerViewModelDeTest();
        await Task.Delay(50);

        var ligneCollege = Assert.Single(vm.EffectifClasseCollege);
        Assert.Equal("6ème A", ligneCollege.Libelle);
        Assert.Equal("2", ligneCollege.Valeur);
        Assert.Equal(100, ligneCollege.Pourcentage); // seule classe du groupe -> son propre effectif est le maximum -> 100
    }

    [Fact]
    public async Task Effectif_par_age_place_un_eleve_dont_c_est_l_anniversaire_aujourd_hui_dans_la_bonne_tranche()
    {
        var etablissementId = Guid.NewGuid();
        var anneeId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var aujourdHui = DateTime.Today;

        var annees = new List<AnneeScolaireApiDto> { new(anneeId, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 6, 30)) };
        var classes = new List<ClasseApiDto> { new(classeId, "6ème A", Guid.NewGuid(), null, anneeId, null, CycleApi.College, TypeEnseignementApi.General) };
        // Anniversaire EXACTEMENT aujourd'hui : 13 ans tout juste, doit tomber dans "13-14 ans", pas "11-12 ans" (limite basse de la tranche suivante, pas un arrondi approximatif).
        var eleves = new List<EleveApiDto> { new(eleveId, "M-0001", "A", "A", Guid.NewGuid(), true, aujourdHui.AddYears(-13), "Masculin") };
        var inscriptions = new List<InscriptionApiDto>
        {
            new(Guid.NewGuid(), eleveId, anneeId, classeId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
        };

        SessionUtilisateur.Ouvrir("jeton-de-test", Guid.NewGuid(), "Utilisateur de Test", []);
        var vm = new StatistiquesViewModel(
            new ServiceElevesDeTest(eleves), new ServiceClassesDeTest(classes),
            new ServiceInscriptionsDeTest(inscriptions), new ServiceAnneesScolairesDeTest(annees));
        await Task.Delay(50);

        var trancheAttendue = vm.EffectifParAge.Single(l => l.Libelle == "13-14 ans");
        Assert.Equal("1", trancheAttendue.Valeur);
        var trancheInferieure = vm.EffectifParAge.Single(l => l.Libelle == "11-12 ans");
        Assert.Equal("0", trancheInferieure.Valeur);
    }

    [Fact]
    public async Task Selectionner_toutes_les_classes_apres_une_classe_precise_reintegre_tout_le_monde()
    {
        var (_, classeCollegeId, _, vm) = CreerViewModelDeTest();
        await Task.Delay(50);

        vm.ClasseIndex = 1; // 1ère entrée après "Toutes les classes" (index 0)
        Assert.Equal(2, vm.EffectifTotal);

        vm.ClasseIndex = 0; // "Toutes les classes"
        Assert.Equal(4, vm.EffectifTotal);
    }
}
```

- [ ] **Step 2 : lancer les tests, confirmer l'échec**

Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~StatistiquesViewModelTests"`
Expected: échec de compilation (le constructeur `StatistiquesViewModel(IEleveRepository, ...)` à 4 paramètres n'existe pas encore, ni `EffectifTotal`/`NombreGarcons`/`NombreFilles`). C'est le RED attendu pour ce type de tâche (le test ne peut pas encore compiler avant l'implémentation) — noter ce résultat puis continuer directement à l'étape suivante.

- [ ] **Step 3 : réécrire `StatistiquesViewModel.cs`**

Remplacer entièrement le contenu de `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Statistiques/StatistiquesViewModel.cs` par :

```csharp
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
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

    /// <summary>0 = "Tous les cycles", 1 = "Collège", 2 = "Lycée" — choix fixes, jamais chargés depuis un repository.</summary>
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
    public ObservableCollection<EffectifBarLigne> EffectifClasseCollege { get; } = [];
    public ObservableCollection<EffectifBarLigne> EffectifClasseLycee { get; } = [];

    public IReadOnlyList<SegmentDonut> Segments =>
    [
        new(NombreGarcons + NombreFilles == 0 ? 0 : NombreGarcons * 100.0 / (NombreGarcons + NombreFilles), Pinceau("Sage600Brush")),
        new(NombreGarcons + NombreFilles == 0 ? 0 : NombreFilles * 100.0 / (NombreGarcons + NombreFilles), Pinceau("InfoBrush")),
    ];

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
            _classes = await _serviceClasses.ObtenirClassesAsync(CancellationToken.None);
            _inscriptions = await _serviceInscriptions.ObtenirInscriptionsAsync(CancellationToken.None);
            _anneesDisponibles = [.. (await _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(CancellationToken.None)).OrderByDescending(a => a.DateDebut)];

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
        if (_anneesDisponibles.Count == 0) return;
        var anneeId = _anneesDisponibles[AnneeIndex].Id;

        _classesFiltrees = _classes
            .Where(c => c.AnneeScolaireId == anneeId)
            .Where(c => CycleIndex switch { 1 => c.Cycle == CycleApi.College, 2 => c.Cycle == CycleApi.Lycee, _ => true })
            .OrderBy(c => c.Nom)
            .ToList();

        ClassesLibelles.Clear();
        ClassesLibelles.Add("Toutes les classes");
        foreach (var classe in _classesFiltrees) ClassesLibelles.Add(classe.Nom);
    }

    /// <summary>Résout la population d'élèves filtrée courante (Année+Cycle+Classe+Sexe) et recalcule toutes les statistiques qui en dérivent.</summary>
    private void RecalculerStatistiques()
    {
        if (_anneesDisponibles.Count == 0) return;
        var anneeId = _anneesDisponibles[AnneeIndex].Id;

        var classesDuCycle = _classes
            .Where(c => c.AnneeScolaireId == anneeId)
            .Where(c => CycleIndex switch { 1 => c.Cycle == CycleApi.College, 2 => c.Cycle == CycleApi.Lycee, _ => true })
            .ToList();
        if (ClasseIndex > 0 && ClasseIndex - 1 < _classesFiltrees.Count)
            classesDuCycle = classesDuCycle.Where(c => c.Id == _classesFiltrees[ClasseIndex - 1].Id).ToList();
        var classeIdsDuCycle = classesDuCycle.Select(c => c.Id).ToHashSet();

        var inscriptionsFiltrees = _inscriptions
            .Where(i => i.AnneeScolaireId == anneeId && classeIdsDuCycle.Contains(i.ClasseId))
            .ToList();

        var elevesFiltres = inscriptionsFiltrees
            .Select(i => _eleves.FirstOrDefault(e => e.Id == i.EleveId))
            .Where(e => e is not null)
            .Select(e => e!)
            .Where(e => SexeIndex switch { 1 => e.Sexe == "Féminin", 2 => e.Sexe == "Masculin", _ => true })
            .ToList();

        var eleveIdsFiltres = elevesFiltres.Select(e => e.Id).ToHashSet();

        EffectifTotal = elevesFiltres.Count;
        // "Nombre de classes" reflète la MÊME population filtrée que le reste (y compris Sexe) — une classe sans aucun
        // élève filtré (ex. aucune fille dans cette classe si SexeIndex==1) ne compte plus, cohérent avec la spec.
        NombreClasses = classesDuCycle.Count(c => inscriptionsFiltrees.Any(i => i.ClasseId == c.Id && eleveIdsFiltres.Contains(i.EleveId)));
        NombreGarcons = elevesFiltres.Count(e => e.Sexe == "Masculin");
        NombreFilles = elevesFiltres.Count(e => e.Sexe == "Féminin");
        OnPropertyChanged(nameof(Segments));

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

        Remplir(EffectifClasseCollege, CycleApi.College);
        Remplir(EffectifClasseLycee, CycleApi.Lycee);
    }

    private static IBrush Pinceau(string cle)
        => Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v) && v is IBrush pinceau
            ? pinceau
            : Brushes.Transparent;
}
```

- [ ] **Step 4 : relancer les tests, confirmer le succès (GREEN)**

Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~StatistiquesViewModelTests"`
Expected: PASS (6/6).

- [ ] **Step 5 : vérifier la compilation complète et l'absence de régression**

Run: `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client`
Expected: des erreurs `AVLN2000` dans `StatistiquesView.axaml` sont ATTENDUES à ce stade (état intermédiaire, résolu par la Task 3, même patron que les lots 3c/3d) — zéro erreur `CS####`.

Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: tous les tests passent (le flake `PerformanceListeTests` mis à part).

- [ ] **Step 6 : commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Statistiques/StatistiquesViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/ViewModels/Statistiques/StatistiquesViewModelTests.cs
git commit -m "feat(client): reconstruit StatistiquesViewModel (filtres réels + agrégation)"
```

---

### Task 3: StatistiquesView.axaml — câblage réel (AXAML uniquement)

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Views/Statistiques/StatistiquesView.axaml`

**Interfaces:**
- Consumes : tous les membres publics de `StatistiquesViewModel` posés à la Task 2 (compilation validée par les *compiled bindings* `x:DataType`).

**Étapes :**

- [ ] **Step 1 : ajouter le bloc chargement/erreur**

Le fichier a la structure `<ScrollViewer><Border ...><StackPanel>` (ligne 90) puis directement le `<StackPanel>` du page-header (ligne 98). Insérer juste après la `<StackPanel>` ouvrante de la ligne 90 et avant le `<StackPanel>` du page-header :

```xml
        <StackPanel IsVisible="{Binding EstChargement}" Orientation="Horizontal"
                    Spacing="{DynamicResource Space2}" HorizontalAlignment="Center">
          <StackPanel.Margin>
            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnMargeHaute}" ConverterParameter="Space8" />
          </StackPanel.Margin>
          <controls:Spinner />
          <TextBlock Classes="small" Text="Chargement…" VerticalAlignment="Center" />
        </StackPanel>

        <controls:EmptyState IsVisible="{Binding AErreur}"
                              Icon="{DynamicResource IconAlertCircle}"
                              Title="Impossible de charger les statistiques"
                              Text="{Binding ErreurChargement}" />

        <StackPanel IsVisible="{Binding EstPret}">
```

Puis, juste avant la fermeture finale `</StackPanel></Border></ScrollViewer></UserControl>` du fichier, ajouter un `</StackPanel>` supplémentaire refermant ce wrapper — il doit envelopper la TOTALITÉ du contenu existant (page-header, entry-toolbar, StatCards, dash-charts, stats-row-2col), même patron que les lots 3c/3d.

- [ ] **Step 2 : remplacer les `ComboBoxItem` littéraux d'Année et de Classe par des `ItemsSource` réels**

Remplacer :
```xml
            <controls:Field Grid.Column="0" Label="Année scolaire">
              <ComboBox SelectedIndex="{Binding AnneeIndex}" HorizontalAlignment="Stretch">
                <ComboBoxItem Content="2024-2025" />
                <ComboBoxItem Content="2025-2026" />
                <ComboBoxItem Content="2026-2027" />
              </ComboBox>
            </controls:Field>
```
par :
```xml
            <controls:Field Grid.Column="0" Label="Année scolaire">
              <ComboBox ItemsSource="{Binding AnneesLibelles}" SelectedIndex="{Binding AnneeIndex}" HorizontalAlignment="Stretch" />
            </controls:Field>
```

Remplacer :
```xml
            <controls:Field Grid.Column="2" Label="Classe">
              <ComboBox SelectedIndex="{Binding ClasseIndex}" HorizontalAlignment="Stretch">
                <ComboBoxItem Content="Toutes les classes" />
                <ComboBoxItem Content="6ème A" />
                <ComboBoxItem Content="6ème B" />
                <ComboBoxItem Content="5ème A" />
                <ComboBoxItem Content="5ème B" />
                <ComboBoxItem Content="4ème A" />
                <ComboBoxItem Content="4ème B" />
                <ComboBoxItem Content="3ème A" />
                <ComboBoxItem Content="3ème B" />
                <ComboBoxItem Content="2nde A" />
                <ComboBoxItem Content="1ère A" />
                <ComboBoxItem Content="Terminale A" />
              </ComboBox>
            </controls:Field>
```
par :
```xml
            <controls:Field Grid.Column="2" Label="Classe">
              <ComboBox ItemsSource="{Binding ClassesLibelles}" SelectedIndex="{Binding ClasseIndex}" HorizontalAlignment="Stretch" />
            </controls:Field>
```

**Ne PAS toucher** les `ComboBox` Cycle et Sexe (restent `SelectedIndex` + `ComboBoxItem` littéraux, inchangés — seule la logique de filtrage côté ViewModel les rend désormais réels, la Task 2 s'en charge déjà).

- [ ] **Step 3 : câbler les StatCard 1, 2 et 3 (la 4e reste inchangée)**

Remplacer :
```xml
          <controls:StatCard Grid.Column="0"
                              Label="Effectif total"
                              Icon="{DynamicResource IconUsers}"
                              Valeur="1 284"
                              Delta="+18 depuis la rentrée"
                              DeltaVariante="up" />
          <controls:StatCard Grid.Column="1"
                              Label="Nombre de classes"
                              Icon="{DynamicResource IconLayers}"
                              Valeur="11"
                              Delta="8 Collège · 3 Lycée" />
          <controls:StatCard Grid.Column="2"
                              Label="Répartition filles / garçons"
                              Icon="{DynamicResource IconUsers}"
                              Valeur="48 % · 52 %"
                              Delta="616 filles · 668 garçons" />
```
par :
```xml
          <controls:StatCard Grid.Column="0"
                              Label="Effectif total"
                              Icon="{DynamicResource IconUsers}"
                              Valeur="{Binding EffectifTotal}" />
          <controls:StatCard Grid.Column="1"
                              Label="Nombre de classes"
                              Icon="{DynamicResource IconLayers}"
                              Valeur="{Binding NombreClasses}" />
          <controls:StatCard Grid.Column="2"
                              Label="Répartition filles / garçons"
                              Icon="{DynamicResource IconUsers}"
                              Valeur="{Binding NombreFilles}"
                              Delta="{Binding NombreGarcons}" />
```

**Discrepancy connue et assumée** : les deltas "+18 depuis la rentrée" et "8 Collège · 3 Lycée" de la maquette nécessiteraient respectivement un historique temporel (effectif à la rentrée vs. aujourd'hui, aucune donnée de ce type n'existe) et un calcul redondant déjà visible ailleurs sur l'écran (la répartition Collège/Lycée du nombre de classes) — retirés plutôt que fabriqués, cohérent avec la décision déjà prise au lot 3d de ne jamais inventer un delta sans donnée réelle derrière. La StatCard 3 perd son texte "48 % · 52 %" composé (le gabarit `StatCard.Valeur`/`Delta` n'a pas de formatage de pourcentage intégré) au profit des deux effectifs bruts (`NombreFilles`/`NombreGarcons`) — plus simple et honnête qu'un pourcentage mal formaté ; si un formatage plus proche de la maquette est souhaité plus tard, il faudra soit ajouter des propriétés `string` déjà formatées au ViewModel, soit étendre `StatCard`.

- [ ] **Step 4 : mettre à jour la légende du donut "Effectif par sexe"**

Remplacer :
```xml
              <controls:Donut Segments="{Binding Segments}"
                               TexteCentre="52 %"
                               LibelleCentre="garçons"
                               HorizontalAlignment="Center" />
```
par :
```xml
              <controls:Donut Segments="{Binding Segments}"
                               TexteCentre="{Binding NombreGarcons}"
                               LibelleCentre="garçons"
                               HorizontalAlignment="Center" />
```

Remplacer les deux `TextBlock` de valeur de la légende (garçons puis filles) :
```xml
                  <TextBlock Grid.Column="2" Text="668" FontWeight="{DynamicResource WeightMedium}" VerticalAlignment="Center" />
```
```xml
                  <TextBlock Grid.Column="2" Text="616" FontWeight="{DynamicResource WeightMedium}" VerticalAlignment="Center" />
```
par, respectivement :
```xml
                  <TextBlock Grid.Column="2" Text="{Binding NombreGarcons}" FontWeight="{DynamicResource WeightMedium}" VerticalAlignment="Center" />
```
```xml
                  <TextBlock Grid.Column="2" Text="{Binding NombreFilles}" FontWeight="{DynamicResource WeightMedium}" VerticalAlignment="Center" />
```

**Ne PAS toucher** la carte gauche "Taux de réussite par année" (MiniCourbe, légende BEPC/BAC, bandeau d'avertissement) — hors périmètre.

- [ ] **Step 5 : les 3 `ItemsControl` (Effectif par âge, Effectif par classe Collège/Lycée) n'ont besoin d'AUCUN changement**

Ils sont déjà liés à `{Binding EffectifParAge}`/`{Binding EffectifClasseCollege}`/`{Binding EffectifClasseLycee}` — ces propriétés existent toujours sous les mêmes noms sur le ViewModel reconstruit (Task 2), seul leur CONTENU passe de figé à réel. Confirmer par lecture qu'aucune modification n'est nécessaire ici plutôt que d'en faire une par réflexe.

- [ ] **Step 6 : vérifier la compilation**

Run: `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client`
Expected: 0 erreur (ni `AVLN2000` ni `CS####`).

- [ ] **Step 7 : relecture manuelle exhaustive des chemins de binding**

Relire `StatistiquesView.axaml` intégralement et vérifier, pour chaque `{Binding ...}` du fichier (nouveau ou déjà existant), qu'il correspond à un membre réel de `StatistiquesViewModel`/`EffectifBarLigne` — même démarche que les Tasks AXAML des lots 3c/3d (les *compiled bindings* détectent une propriété inexistante à la compilation, mais pas une erreur de logique dans un converter ou un chemin de `MultiBinding` mal formé — il n'y en a pas de nouveau dans ce lot, mais vérifier quand même). Documenter dans le rapport de tâche, comme aux lots précédents, les limites résiduelles qu'un agent sans outil GUI ne peut pas vérifier (bascule réelle des 4 filtres à l'exécution, mise en page visuelle, rendu du donut avec des valeurs à 0 si aucun élève ne correspond au filtre) — signalées, pas cachées.

- [ ] **Step 8 : commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Views/Statistiques/StatistiquesView.axaml
git commit -m "feat(client): câble StatistiquesView.axaml sur le StatistiquesViewModel reconstruit"
```
