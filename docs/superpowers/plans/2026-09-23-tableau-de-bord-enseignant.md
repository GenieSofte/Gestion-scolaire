# Tableau de bord Enseignant Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Câbler `TableauDeBordEnseignantViewModel` (aujourd'hui 0 propriété, tout figé en XAML) sur des données réelles, atteint depuis la Fiche enseignant.

**Architecture:** Un nouveau holder statique `ContexteTableauDeBordEnseignant` (patron `Contexte*` déjà utilisé 6x) transmet l'identité de l'enseignant depuis `EnseignantsFicheViewModel` vers le nouveau `TableauDeBordEnseignantViewModel`, qui charge en parallèle 4 sources de données existantes (Affectations, Classes, Inscriptions, Créneaux EDT, Évaluations — toutes déjà utilisées ailleurs dans ce client) et expose des commandes de retour/sortie réutilisant 2 mécanismes de navigation déjà câblés.

**Tech Stack:** Avalonia UI (.NET 10), CommunityToolkit.Mvvm, xUnit.

**Spec:** docs/superpowers/specs/2026-09-23-tableau-de-bord-enseignant-design.md

## Global Constraints

- Nommage français partout (classes, méthodes, propriétés, variables) — cohérent avec l'existant.
- Aucun conteneur DI : chaque service est instancié directement (`new ServiceX()`), comme tous les `Service*`/ViewModels de ce client.
- TDD sur toute logique de mise en forme/filtrage — pas de test sur la simple transcription XAML (littéraux → bindings), même convention que `ProjeterGroupes`/`AppShell` (Phase 3) et `UtilisateursFicheView`.
- `TableauDeBordEnseignantViewModel`/`TableauDeBordEnseignantView` restent dans leurs namespaces **plats** actuels (`GenieSoft.Client.ViewModels`/`GenieSoft.Client.Views`, PAS `.Enseignants`) — ne pas les déplacer.
- Repli sans contexte de navigation : enseignante de démonstration **« Zeinabou Moussa »** (initiales « ZM ») — déjà le repli établi pour cette même figure ailleurs dans ce client (`EnseignantsFicheViewModel.cs:105`) et déjà nommée dans le commentaire XML actuel de `TableauDeBordEnseignantViewModel.cs`.
- **Hors périmètre explicite (ne pas câbler)** : la carte « Absences à traiter » + l'item « absences à justifier » du panneau Attention requise (bloqués, pas de requête serveur disponible) ; l'eyebrow « Complexe Scolaire Le Sahel · Année 2026–2027 » (reste un littéral, aucun précédent dynamique n'existe dans tout ce client pour établissement/année courants) ; le sous-titre « Aujourd'hui · lundi » du panneau emploi du temps (reste un littéral) ; les 2 boutons Accès rapides « Saisir mes notes »/« Registre de présences » (restent inertes, pointeraient vers des écrans non filtrés) ; toute vraie connexion enseignant en self-service (rôle/JWT/routage — hors périmètre, croise le territoire de Sidikou).

---

### Task 1: Navigation d'entrée — `ContexteTableauDeBordEnseignant` + commande sur la Fiche + clé de navigation

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ContexteTableauDeBordEnseignant.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Enseignants/EnseignantsFicheViewModel.cs:664-671` (juste après la méthode `VoirEmploiDuTemps`)
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs:292` (dans l'initialiseur de `_ecranParCleNav`, juste après la ligne `["enseignants-emploi-du-temps"] = TrouverEcran("Emploi du temps"),`)
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/EnseignantsFicheViewModelTests.cs` (nouveau fichier — aucun test n'existe encore pour cette classe)

**Interfaces:**
- Consomme : `EnseignantsFicheViewModel._enseignant` (champ privé existant, type `EnseignantLigne?`, propriétés `Id`/`Nom` déjà utilisées par `VoirEmploiDuTemps`).
- Produit : `ContexteTableauDeBordEnseignant.Prochain` (type `(Guid EnseignantId, string EnseignantNom)?`, lu par la Task 2) ; clé de navigation `"enseignants-tableau-de-bord"` (consommée par la Task 2 pour son bouton retour n'est pas nécessaire ici — c'est la CIBLE de cette tâche-ci, pas une dépendance).

- [ ] **Step 1: Créer `ContexteTableauDeBordEnseignant.cs`**

```csharp
using System;

namespace GenieSoft.Client.Services;

/// <summary>Transmet l'enseignant dont on veut afficher le tableau de bord à
/// la prochaine construction de TableauDeBordEnseignantViewModel — même
/// patron que ContexteEmploiDuTempsEnseignant/ContexteFicheEnseignant, lu une
/// seule fois puis remis à null.</summary>
public static class ContexteTableauDeBordEnseignant
{
    public static (Guid EnseignantId, string EnseignantNom)? Prochain { get; set; }
}
```

- [ ] **Step 2: Ajouter la commande `VoirTableauDeBord` à `EnseignantsFicheViewModel`**

Insérer juste après la méthode `VoirEmploiDuTemps()` (après la ligne `NavigationDemandee?.Invoke(this, "enseignants-emploi-du-temps");` et sa fermeture) :

```csharp
    /// <summary>"Voir son tableau de bord" (carte latérale) : navigue vers le
    /// tableau de bord de cet enseignant.</summary>
    [RelayCommand]
    private void VoirTableauDeBord()
    {
        if (_enseignant is null) return;
        ContexteTableauDeBordEnseignant.Prochain = (_enseignant.Id, _enseignant.Nom);
        NavigationDemandee?.Invoke(this, "enseignants-tableau-de-bord");
    }
```

- [ ] **Step 3: Ajouter la clé de navigation dans `MainViewModel`**

Dans l'initialiseur de `_ecranParCleNav`, juste après `["enseignants-emploi-du-temps"] = TrouverEcran("Emploi du temps"),` :

```csharp
    ["enseignants-tableau-de-bord"] = TrouverEcran("Tableau de bord enseignant"),
```

(`"Tableau de bord enseignant"` est déjà le `Nom` exact enregistré dans `Ecrans`, ligne 63 — `TrouverEcran` le retrouve par correspondance exacte de chaîne.)

- [ ] **Step 4: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/EnseignantsFicheViewModelTests.cs` :

```csharp
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre la commande VoirTableauDeBord ajoutée le 2026-09-23 —
/// même patron que EnseignantsListeViewModel.VoirEmploiDuTemps.</summary>
public class EnseignantsFicheViewModelTests
{
    [Fact]
    public void VoirTableauDeBordPoseLeContexteEtDemandeLaNavigation()
    {
        ContexteFicheEnseignant.Prochain = null;
        ContexteTableauDeBordEnseignant.Prochain = null;
        try
        {
            var enseignant = new EnseignantLigne(System.Guid.NewGuid(), "Zeinabou", "Moussa", System.Guid.NewGuid(), true);
            ContexteFicheEnseignant.Prochain = enseignant;

            var vm = new EnseignantsFicheViewModel();
            string? ecranDemande = null;
            vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            vm.VoirTableauDeBordCommand.Execute(null);

            Assert.NotNull(ContexteTableauDeBordEnseignant.Prochain);
            Assert.Equal(enseignant.Id, ContexteTableauDeBordEnseignant.Prochain.Value.EnseignantId);
            Assert.Equal("Zeinabou Moussa", ContexteTableauDeBordEnseignant.Prochain.Value.EnseignantNom);
            Assert.Equal("enseignants-tableau-de-bord", ecranDemande);
        }
        finally
        {
            ContexteFicheEnseignant.Prochain = null;
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }
}
```

- [ ] **Step 5: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~EnseignantsFicheViewModelTests"`
Expected: FAIL (compilation) — `ContexteTableauDeBordEnseignant`/`VoirTableauDeBordCommand` n'existent pas encore si les Steps 1-2 n'ont pas encore été appliqués ; si appliqués dans l'ordre, ce test doit déjà passer à cette étape (les Steps 1-2 précèdent l'écriture du test dans ce plan pour rester dans l'ordre TDD standard, écrire le test AVANT l'implémentation reste la pratique recommandée — inverser Steps 2 et 4 si vous préférez rouge avant vert).

- [ ] **Step 6: Lancer le test pour vérifier qu'il passe**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~EnseignantsFicheViewModelTests"`
Expected: PASS (1 test)

- [ ] **Step 7: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/ContexteTableauDeBordEnseignant.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Enseignants/EnseignantsFicheViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/EnseignantsFicheViewModelTests.cs
git commit -m "feat(client): câble la navigation Fiche enseignant -> Tableau de bord"
```

---

### Task 2: `TableauDeBordEnseignantViewModel` — squelette, identité, "Mes classes", "Élèves suivis"

**Files:**
- Modify (réécriture complète) : `src/GenieSoft.Client/GenieSoft.Client/ViewModels/TableauDeBordEnseignantViewModel.cs`
- Test : `src/GenieSoft.Client/GenieSoft.Client.Tests/TableauDeBordEnseignantViewModelTests.cs` (nouveau fichier)

**Interfaces:**
- Consomme : `ContexteTableauDeBordEnseignant.Prochain` (Task 1) ; `IAffectationEnseignantRepository.ObtenirAffectationsEnseignantsAsync(CancellationToken)` → `IReadOnlyList<AffectationEnseignantApiDto(Guid Id, Guid EnseignantId, Guid ClasseId, Guid MatiereId, Guid AnneeScolaireId, decimal? Coefficient, decimal? HeuresParSemaine, bool ProfesseurPrincipal)>` ; `IClasseRepository.ObtenirClassesAsync(CancellationToken)` → `IReadOnlyList<ClasseApiDto(Guid Id, string Nom, Guid NiveauClasseId, Guid? FiliereId, Guid AnneeScolaireId, int? Capacite, CycleApi Cycle, TypeEnseignementApi TypeEnseignement, string? Salle)>` ; `IInscriptionRepository.ObtenirInscriptionsAsync(CancellationToken)` → `IReadOnlyList<InscriptionApiDto(Guid Id, Guid EleveId, Guid AnneeScolaireId, Guid ClasseId, TypeInscriptionApi TypeInscription, StatutInscriptionApi StatutInscription)>`.
- Produit : classe `TableauDeBordEnseignantViewModel : ViewModelBase, IDemandeNavigation` avec `EstChargement` (bool), `NomAffiche` (string), `MesClasses` (`ObservableCollection<ClasseEnseignantLigne>`), `ClassesResumeAffiche` (string), `ElevesSuivisTotal` (int), `ElevesSuivisDetailAffiche` (string), commandes `VoirFicheEnseignantCommand`/`VoirSemaineCompleteCommand`, événement `NavigationDemandee`. Record `ClasseEnseignantLigne(Guid ClasseId, string Nom, string? Salle, int EffectifEleves, bool ProfesseurPrincipal)`. Les Tasks 3 et 4 étendent cette même classe (constructeur, `ChargerAsync`) — ne pas renommer `EstChargement`/le constructeur DI.

- [ ] **Step 1: Écrire les tests qui échouent**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/TableauDeBordEnseignantViewModelTests.cs` :

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels;
using Xunit;

namespace GenieSoft.Client.Tests;

public class TableauDeBordEnseignantViewModelTests
{
    private static readonly Guid EnseignantId = Guid.NewGuid();
    private static readonly Guid AnneeScolaireId = Guid.NewGuid();
    private static readonly Guid ClasseAId = Guid.NewGuid();
    private static readonly Guid ClasseBId = Guid.NewGuid();
    private static readonly Guid MatiereId = Guid.NewGuid();

    private sealed class FausseAffectations(IReadOnlyList<AffectationEnseignantApiDto> valeurs) : IAffectationEnseignantRepository
    {
        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesClasses(IReadOnlyList<ClasseApiDto> valeurs) : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesInscriptions(IReadOnlyList<InscriptionApiDto> valeurs) : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FauxCreneaux : ICreneauEdtRepository
    {
        public Task<IReadOnlyList<CreneauEdtApiDto>> ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken ct) => Task.FromResult<IReadOnlyList<CreneauEdtApiDto>>([]);
        public Task<Guid> CreerCreneauAsync(CreerCreneauApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierCreneauAsync(Guid creneauId, ModifierCreneauApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesEvaluations : IEvaluationRepository
    {
        public Task<IReadOnlyList<EvaluationApiDto>> ObtenirEvaluationsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EvaluationApiDto>>([]);
        public Task<Guid> CreerEvaluationAsync(CreerEvaluationApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierEvaluationAsync(Guid evaluationId, ModifierEvaluationApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task SoumettreEvaluationAsync(Guid evaluationId, CancellationToken ct) => throw new NotImplementedException();
        public Task ValiderEvaluationAsync(Guid evaluationId, CancellationToken ct) => throw new NotImplementedException();
    }

    private static TableauDeBordEnseignantViewModel CreerViewModel(
        IReadOnlyList<AffectationEnseignantApiDto> affectations, IReadOnlyList<ClasseApiDto> classes, IReadOnlyList<InscriptionApiDto> inscriptions)
    {
        ContexteTableauDeBordEnseignant.Prochain = (EnseignantId, "Zeinabou Moussa");
        return new TableauDeBordEnseignantViewModel(
            new FausseAffectations(affectations), new FaussesClasses(classes), new FaussesInscriptions(inscriptions),
            new FauxCreneaux(), new FaussesEvaluations());
    }

    private static async Task AttendreChargementAsync(TableauDeBordEnseignantViewModel vm)
    {
        for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);
    }

    [Fact]
    public async Task ConsommeLeContexteEtChargeSesClassesEtSonEffectif()
    {
        try
        {
            var affectations = new[]
            {
                new AffectationEnseignantApiDto(Guid.NewGuid(), EnseignantId, ClasseAId, MatiereId, AnneeScolaireId, null, null, true),
                new AffectationEnseignantApiDto(Guid.NewGuid(), EnseignantId, ClasseBId, MatiereId, AnneeScolaireId, null, null, false),
                new AffectationEnseignantApiDto(Guid.NewGuid(), Guid.NewGuid(), ClasseAId, MatiereId, AnneeScolaireId, null, null, false),
            };
            var classes = new[]
            {
                new ClasseApiDto(ClasseAId, "3ème A", Guid.NewGuid(), null, AnneeScolaireId, 40, CycleApi.College, TypeEnseignementApi.General, "Salle 7"),
                new ClasseApiDto(ClasseBId, "2nde A", Guid.NewGuid(), null, AnneeScolaireId, 35, CycleApi.Lycee, TypeEnseignementApi.General, "Salle 9"),
            };
            var inscriptions = new List<InscriptionApiDto>();
            for (var i = 0; i < 40; i++) inscriptions.Add(new InscriptionApiDto(Guid.NewGuid(), Guid.NewGuid(), AnneeScolaireId, ClasseAId, TypeInscriptionApi.Definitive, StatutInscriptionApi.Definitive));
            for (var i = 0; i < 35; i++) inscriptions.Add(new InscriptionApiDto(Guid.NewGuid(), Guid.NewGuid(), AnneeScolaireId, ClasseBId, TypeInscriptionApi.Definitive, StatutInscriptionApi.Definitive));

            var vm = CreerViewModel(affectations, classes, inscriptions);
            await AttendreChargementAsync(vm);

            Assert.Null(ContexteTableauDeBordEnseignant.Prochain);
            Assert.Equal("Zeinabou Moussa", vm.NomAffiche);
            Assert.Equal(2, vm.MesClasses.Count);
            Assert.Contains(vm.MesClasses, c => c.Nom == "3ème A" && c.Salle == "Salle 7" && c.EffectifEleves == 40 && c.ProfesseurPrincipal);
            Assert.Contains(vm.MesClasses, c => c.Nom == "2nde A" && c.EffectifEleves == 35 && !c.ProfesseurPrincipal);
            Assert.Equal(75, vm.ElevesSuivisTotal);
        }
        finally
        {
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }

    [Fact]
    public async Task RetombeSurLEnseignanteDeDemonstrationSiAucunContexte()
    {
        ContexteTableauDeBordEnseignant.Prochain = null;

        var vm = new TableauDeBordEnseignantViewModel(
            new FausseAffectations([]), new FaussesClasses([]), new FaussesInscriptions([]),
            new FauxCreneaux(), new FaussesEvaluations());
        await AttendreChargementAsync(vm);

        Assert.Equal("Zeinabou Moussa", vm.NomAffiche);
        Assert.Empty(vm.MesClasses);
        Assert.Equal(0, vm.ElevesSuivisTotal);
    }

    [Fact]
    public async Task VoirFicheEnseignantPoseLeContexteFicheEtDemandeLaNavigation()
    {
        try
        {
            var vm = CreerViewModel([], [], []);
            await AttendreChargementAsync(vm);
            string? ecranDemande = null;
            vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            vm.VoirFicheEnseignantCommand.Execute(null);

            Assert.NotNull(ContexteFicheEnseignant.Prochain);
            Assert.Equal("enseignants-fiche", ecranDemande);
        }
        finally
        {
            ContexteFicheEnseignant.Prochain = null;
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }

    [Fact]
    public async Task VoirSemaineCompletePoseLeContexteEdtEtDemandeLaNavigation()
    {
        try
        {
            var vm = CreerViewModel([], [], []);
            await AttendreChargementAsync(vm);
            string? ecranDemande = null;
            vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            vm.VoirSemaineCompleteCommand.Execute(null);

            Assert.NotNull(ContexteEmploiDuTempsEnseignant.Prochain);
            Assert.Equal(EnseignantId, ContexteEmploiDuTempsEnseignant.Prochain!.Value.EnseignantId);
            Assert.Equal("enseignants-emploi-du-temps", ecranDemande);
        }
        finally
        {
            ContexteEmploiDuTempsEnseignant.Prochain = null;
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }
}
```

- [ ] **Step 2: Lancer les tests pour vérifier qu'ils échouent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~TableauDeBordEnseignantViewModelTests"`
Expected: FAIL — `TableauDeBordEnseignantViewModel` n'a pas encore de constructeur ni de propriétés.

- [ ] **Step 3: Réécrire `TableauDeBordEnseignantViewModel.cs`**

Remplacer tout le contenu du fichier par :

```csharp
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels;

/// <summary>Une classe assignée à l'enseignant du tableau de bord consulté,
/// avec son effectif réel (compté via les inscriptions de la même année
/// scolaire que l'affectation).</summary>
public sealed record ClasseEnseignantLigne(Guid ClasseId, string Nom, string? Salle, int EffectifEleves, bool ProfesseurPrincipal);

/// <summary>
/// Alimente TableauDeBordEnseignantView : le tableau de bord d'un enseignant,
/// atteint depuis EnseignantsFicheViewModel.VoirTableauDeBordCommand.
///
/// Câblée le 2026-09-23 (câblage sur données réelles, voir
/// docs/superpowers/specs/2026-09-23-tableau-de-bord-enseignant-design.md) :
/// l'identité et les classes viennent désormais de
/// ContexteTableauDeBordEnseignant.Prochain ; à défaut, repli sur
/// l'enseignante de démonstration Zeinabou Moussa (même repli
/// qu'EnseignantsFicheViewModel). La carte "Absences à traiter" reste
/// volontairement non câblée (décision de portée actée, voir la spec) ;
/// l'eyebrow établissement/année et le sous-titre "Aujourd'hui · lundi"
/// restent des littéraux XAML (aucun précédent dynamique dans ce client).
/// </summary>
public sealed partial class TableauDeBordEnseignantViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IAffectationEnseignantRepository _serviceAffectations;
    private readonly IClasseRepository _serviceClasses;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly ICreneauEdtRepository _serviceCreneaux;
    private readonly IEvaluationRepository _serviceEvaluations;
    private readonly Guid _enseignantId;

    public string NomAffiche { get; }

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    public ObservableCollection<ClasseEnseignantLigne> MesClasses { get; } = [];

    public string ClassesResumeAffiche => MesClasses.Count == 0 ? "—" : string.Join(" · ", MesClasses.Select(c => c.Nom));

    public int ElevesSuivisTotal => MesClasses.Sum(c => c.EffectifEleves);

    public string ElevesSuivisDetailAffiche =>
        MesClasses.Count == 0 ? "—" : string.Join(" · ", MesClasses.Select(c => $"{c.EffectifEleves} en {c.Nom}"));

    public TableauDeBordEnseignantViewModel()
        : this(new ServiceAffectationsEnseignants(), new ServiceClasses(), new ServiceInscriptionsLocal(),
               new ServiceCreneauxEdt(), new ServiceEvaluationsLocal())
    {
    }

    public TableauDeBordEnseignantViewModel(
        IAffectationEnseignantRepository serviceAffectations,
        IClasseRepository serviceClasses,
        IInscriptionRepository serviceInscriptions,
        ICreneauEdtRepository serviceCreneaux,
        IEvaluationRepository serviceEvaluations)
    {
        _serviceAffectations = serviceAffectations;
        _serviceClasses = serviceClasses;
        _serviceInscriptions = serviceInscriptions;
        _serviceCreneaux = serviceCreneaux;
        _serviceEvaluations = serviceEvaluations;

        var contexte = ContexteTableauDeBordEnseignant.Prochain;
        ContexteTableauDeBordEnseignant.Prochain = null;

        _enseignantId = contexte?.EnseignantId ?? Guid.Empty;
        NomAffiche = contexte?.EnseignantNom ?? "Zeinabou Moussa";

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;

        if (_enseignantId == Guid.Empty || !SessionUtilisateur.EstConnecte)
        {
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheAffectations = _serviceAffectations.ObtenirAffectationsEnseignantsAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
            await Task.WhenAll(tacheAffectations, tacheClasses, tacheInscriptions);

            var classesParId = tacheClasses.Result.ToDictionary(c => c.Id);
            var mesAffectations = tacheAffectations.Result.Where(a => a.EnseignantId == _enseignantId).ToList();

            MesClasses.Clear();
            foreach (var affectation in mesAffectations)
            {
                if (!classesParId.TryGetValue(affectation.ClasseId, out var classe)) continue;

                var effectif = tacheInscriptions.Result.Count(i =>
                    i.ClasseId == affectation.ClasseId && i.AnneeScolaireId == affectation.AnneeScolaireId);

                MesClasses.Add(new ClasseEnseignantLigne(classe.Id, classe.Nom, classe.Salle, effectif, affectation.ProfesseurPrincipal));
            }

            OnPropertyChanged(nameof(ClassesResumeAffiche));
            OnPropertyChanged(nameof(ElevesSuivisTotal));
            OnPropertyChanged(nameof(ElevesSuivisDetailAffiche));
        }
        catch (AppelApiEchoueException)
        {
            // MesClasses reste vide plutôt que de bloquer l'affichage du
            // reste de l'écran — même tolérance qu'EnseignantsFicheViewModel.
        }
        finally
        {
            EstChargement = false;
        }
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>Quicklink "Ma fiche enseignant".</summary>
    [RelayCommand]
    private void VoirFicheEnseignant()
    {
        if (_enseignantId == Guid.Empty) return;
        ContexteFicheEnseignant.Prochain = new GenieSoft.Client.ViewModels.Enseignants.EnseignantLigne(
            _enseignantId, NomAffiche.Split(' ')[0], string.Join(' ', NomAffiche.Split(' ').Skip(1)), Guid.Empty, true);
        NavigationDemandee?.Invoke(this, "enseignants-fiche");
    }

    /// <summary>Bouton "Semaine complète" du panneau emploi du temps.</summary>
    [RelayCommand]
    private void VoirSemaineComplete()
    {
        if (_enseignantId == Guid.Empty) return;
        ContexteEmploiDuTempsEnseignant.Prochain = (_enseignantId, NomAffiche);
        NavigationDemandee?.Invoke(this, "enseignants-emploi-du-temps");
    }
}
```

**Point d'attention pour l'implémenteur** : `VoirFicheEnseignant` reconstruit un `EnseignantLigne` minimal (seul `Id`/`Nom` sont réellement utilisés par `EnseignantsFicheViewModel` pour ré-afficher l'identité — `StatutEnseignantId = Guid.Empty` est un artefact accepté, cette fiche re-affichera "Actif" par défaut comme le fait déjà `EnseignantsFicheViewModel` quand `_enseignant.StatutLibelle` retombe sur son repli). Si ce détail gêne à l'implémentation, le signaler en DONE_WITH_CONCERNS plutôt que d'improviser une résolution de statut réel non demandée par ce plan.

- [ ] **Step 4: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~TableauDeBordEnseignantViewModelTests"`
Expected: PASS (4 tests)

- [ ] **Step 5: Lancer la suite complète pour vérifier l'absence de régression**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`
Expected: 0 erreur (le champ `x:DataType`/l'instanciation directe dans `TableauDeBordEnseignantView.axaml` — `<vm:TableauDeBordEnseignantViewModel />` — continue de résoudre vers le constructeur parameterless, donc la vue actuelle reste compilable même avant la Task 5).

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/TableauDeBordEnseignantViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/TableauDeBordEnseignantViewModelTests.cs
git commit -m "feat(client): TableauDeBordEnseignantViewModel charge identité, classes et effectifs réels"
```

---

### Task 3: "Cours aujourd'hui" + panneau "Mon emploi du temps"

**Files:**
- Modify : `src/GenieSoft.Client/GenieSoft.Client/ViewModels/TableauDeBordEnseignantViewModel.cs` (étend le constructeur et `ChargerAsync` de la Task 2)
- Modify : `src/GenieSoft.Client/GenieSoft.Client.Tests/TableauDeBordEnseignantViewModelTests.cs` (étend les faux services et ajoute un test)

**Interfaces:**
- Consomme : `ICreneauEdtRepository.ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken)` → `IReadOnlyList<CreneauEdtApiDto(Guid Id, Guid ClasseId, Guid MatiereId, Guid EnseignantId, Guid AnneeScolaireId, int JourSemaine, TimeSpan HeureDebut, TimeSpan HeureFin, string? Salle)>` (`JourSemaine` : 1 à 7, lundi = 1) ; `MesClasses` construite par la Task 2 (pour résoudre le nom de la classe de chaque créneau).
- Produit : `CreneauxAujourdhui` (`ObservableCollection<CreneauAujourdhuiLigne>`), `CoursAujourdhuiCount` (int) — consommés par la Task 5 (XAML).

- [ ] **Step 1: Étendre le fichier de tests — nouveau faux service + test qui échoue**

Dans `TableauDeBordEnseignantViewModelTests.cs`, remplacer la classe `FauxCreneaux` (qui retournait toujours `[]`) par une version paramétrable :

```csharp
    private sealed class FauxCreneaux(IReadOnlyList<CreneauEdtApiDto> valeurs) : ICreneauEdtRepository
    {
        public Task<IReadOnlyList<CreneauEdtApiDto>> ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerCreneauAsync(CreerCreneauApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierCreneauAsync(Guid creneauId, ModifierCreneauApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }
```

Mettre à jour `CreerViewModel` pour accepter et transmettre cette liste :

```csharp
    private static TableauDeBordEnseignantViewModel CreerViewModel(
        IReadOnlyList<AffectationEnseignantApiDto> affectations, IReadOnlyList<ClasseApiDto> classes,
        IReadOnlyList<InscriptionApiDto> inscriptions, IReadOnlyList<CreneauEdtApiDto>? creneaux = null)
    {
        ContexteTableauDeBordEnseignant.Prochain = (EnseignantId, "Zeinabou Moussa");
        return new TableauDeBordEnseignantViewModel(
            new FausseAffectations(affectations), new FaussesClasses(classes), new FaussesInscriptions(inscriptions),
            new FauxCreneaux(creneaux ?? []), new FaussesEvaluations());
    }
```

(`creneaux` est optionnel avec un défaut `null` : les 3 appels existants `CreerViewModel(affectations, classes, inscriptions)` de la Task 2, qui ne passent pas cet argument, continuent de compiler sans modification — `creneaux ?? []` à l'intérieur de `CreerViewModel` leur donne une liste vide, exactement leur comportement actuel. Rien à changer sur ces 3 appels.)

Ajouter le test qui échoue :

```csharp
    [Fact]
    public async Task ChargeLesCreneauxDAujourdhuiTriesParHeure()
    {
        try
        {
            var jourSemaine = System.DateTime.Now.DayOfWeek == System.DayOfWeek.Sunday ? 7 : (int)System.DateTime.Now.DayOfWeek;
            var affectations = new[] { new AffectationEnseignantApiDto(Guid.NewGuid(), EnseignantId, ClasseAId, MatiereId, AnneeScolaireId, null, null, true) };
            var classes = new[] { new ClasseApiDto(ClasseAId, "3ème A", Guid.NewGuid(), null, AnneeScolaireId, 40, CycleApi.College, TypeEnseignementApi.General, "Salle 7") };
            var creneaux = new[]
            {
                new CreneauEdtApiDto(Guid.NewGuid(), ClasseAId, MatiereId, EnseignantId, AnneeScolaireId, jourSemaine, new System.TimeSpan(10, 0, 0), new System.TimeSpan(11, 0, 0), "Salle 9"),
                new CreneauEdtApiDto(Guid.NewGuid(), ClasseAId, MatiereId, EnseignantId, AnneeScolaireId, jourSemaine, new System.TimeSpan(8, 30, 0), new System.TimeSpan(9, 30, 0), "Salle 7"),
                new CreneauEdtApiDto(Guid.NewGuid(), ClasseAId, MatiereId, Guid.NewGuid(), AnneeScolaireId, jourSemaine, new System.TimeSpan(9, 0, 0), new System.TimeSpan(10, 0, 0), "Salle 3"),
            };

            var vm = CreerViewModel(affectations, classes, [], creneaux);
            await AttendreChargementAsync(vm);

            Assert.Equal(2, vm.CoursAujourdhuiCount);
            Assert.Equal(2, vm.CreneauxAujourdhui.Count);
            Assert.Equal("08h30 – 09h30", vm.CreneauxAujourdhui[0].HeureAffichee);
            Assert.Equal("3ème A", vm.CreneauxAujourdhui[0].Classe);
            Assert.Equal("Salle 7", vm.CreneauxAujourdhui[0].Salle);
            Assert.Equal("10h00 – 11h00", vm.CreneauxAujourdhui[1].HeureAffichee);
        }
        finally
        {
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ChargeLesCreneauxDAujourdhuiTriesParHeure"`
Expected: FAIL — `CreneauxAujourdhui`/`CoursAujourdhuiCount`/`CreneauAujourdhuiLigne` n'existent pas encore.

- [ ] **Step 3: Étendre `TableauDeBordEnseignantViewModel.cs`**

Ajouter le record (à côté de `ClasseEnseignantLigne`, avant la classe du ViewModel) :

```csharp
/// <summary>Un créneau de l'emploi du temps du jour, prêt à l'affichage.</summary>
public sealed record CreneauAujourdhuiLigne(string HeureAffichee, string Classe, string? Salle);
```

Ajouter la propriété (après `ElevesSuivisDetailAffiche`) :

```csharp
    public ObservableCollection<CreneauAujourdhuiLigne> CreneauxAujourdhui { get; } = [];

    public int CoursAujourdhuiCount => CreneauxAujourdhui.Count;
```

Dans `ChargerAsync`, ajouter `_serviceCreneaux.ObtenirCreneauxAsync(null, _enseignantId, ct)` à la liste des tâches parallèles et traiter le résultat après la boucle `MesClasses` :

```csharp
            var tacheCreneaux = _serviceCreneaux.ObtenirCreneauxAsync(null, _enseignantId, ct);
            await Task.WhenAll(tacheAffectations, tacheClasses, tacheInscriptions, tacheCreneaux);
```

(remplace la ligne `await Task.WhenAll(tacheAffectations, tacheClasses, tacheInscriptions);` existante — les 3 `var tache... = ...` restent, on ajoute la 4e juste après elles, avant le `await Task.WhenAll`.)

```csharp
            var jourSemaine = DateTime.Now.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)DateTime.Now.DayOfWeek;
            CreneauxAujourdhui.Clear();
            foreach (var creneau in tacheCreneaux.Result.Where(c => c.JourSemaine == jourSemaine).OrderBy(c => c.HeureDebut))
            {
                if (!classesParId.TryGetValue(creneau.ClasseId, out var classe)) continue;
                CreneauxAujourdhui.Add(new CreneauAujourdhuiLigne(
                    $"{creneau.HeureDebut:hh\\hmm} – {creneau.HeureFin:hh\\hmm}", classe.Nom, creneau.Salle));
            }
            OnPropertyChanged(nameof(CoursAujourdhuiCount));
```

(placer ce bloc juste après la boucle `foreach (var affectation in mesAffectations)` existante et ses 3 `OnPropertyChanged`, dans le même `try`.)

- [ ] **Step 4: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~TableauDeBordEnseignantViewModelTests"`
Expected: PASS (5 tests)

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/TableauDeBordEnseignantViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/TableauDeBordEnseignantViewModelTests.cs
git commit -m "feat(client): TableauDeBordEnseignantViewModel charge l'emploi du temps du jour"
```

---

### Task 4: "Attention requise" — évaluations en brouillon

**Files:**
- Modify : `src/GenieSoft.Client/GenieSoft.Client/ViewModels/TableauDeBordEnseignantViewModel.cs`
- Modify : `src/GenieSoft.Client/GenieSoft.Client.Tests/TableauDeBordEnseignantViewModelTests.cs`

**Interfaces:**
- Consomme : `IEvaluationRepository.ObtenirEvaluationsAsync(CancellationToken)` → `IReadOnlyList<EvaluationApiDto(Guid Id, Guid PeriodeId, Guid ClasseId, Guid MatiereId, Guid EnseignantId, Guid TypeEvaluationId, string Nom, DateTime DateEvaluation, decimal? NoteMaximale, decimal? Coefficient, StatutEvaluationApi Statut)>` (`StatutEvaluationApi` : `Brouillon`/`Soumise`/`Validee`).
- Produit : `EvaluationsEnBrouillonCount` (int) — consommé par la Task 5.

**Note de portée** : `EvaluationApiDto` n'expose aucun indicateur "notes saisies pour N élèves sur M" (vérifié, absent du DTO) — seul le statut de l'évaluation elle-même (`Brouillon` = pas encore soumise) est disponible. Ce lot expose donc un **nombre d'évaluations en brouillon**, pas un taux de saisie par élève — reformulation honnête plutôt qu'une donnée qui n'existe pas.

- [ ] **Step 1: Étendre le fichier de tests — nouveau faux service paramétrable + test qui échoue**

Remplacer `FaussesEvaluations` (qui retournait toujours `[]`) :

```csharp
    private sealed class FaussesEvaluations(IReadOnlyList<EvaluationApiDto> valeurs) : IEvaluationRepository
    {
        public Task<IReadOnlyList<EvaluationApiDto>> ObtenirEvaluationsAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerEvaluationAsync(CreerEvaluationApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierEvaluationAsync(Guid evaluationId, ModifierEvaluationApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task SoumettreEvaluationAsync(Guid evaluationId, CancellationToken ct) => throw new NotImplementedException();
        public Task ValiderEvaluationAsync(Guid evaluationId, CancellationToken ct) => throw new NotImplementedException();
    }
```

Mettre à jour `CreerViewModel` (5e paramètre optionnel) :

```csharp
    private static TableauDeBordEnseignantViewModel CreerViewModel(
        IReadOnlyList<AffectationEnseignantApiDto> affectations, IReadOnlyList<ClasseApiDto> classes,
        IReadOnlyList<InscriptionApiDto> inscriptions, IReadOnlyList<CreneauEdtApiDto>? creneaux = null,
        IReadOnlyList<EvaluationApiDto>? evaluations = null)
    {
        ContexteTableauDeBordEnseignant.Prochain = (EnseignantId, "Zeinabou Moussa");
        return new TableauDeBordEnseignantViewModel(
            new FausseAffectations(affectations), new FaussesClasses(classes), new FaussesInscriptions(inscriptions),
            new FauxCreneaux(creneaux ?? []), new FaussesEvaluations(evaluations ?? []));
    }
```

Ajouter le test :

```csharp
    [Fact]
    public async Task CompteLesEvaluationsEnBrouillonDeCetEnseignant()
    {
        try
        {
            var evaluations = new[]
            {
                new EvaluationApiDto(Guid.NewGuid(), Guid.NewGuid(), ClasseAId, MatiereId, EnseignantId, Guid.NewGuid(), "Devoir 1", DateTime.Today, 20, 1, StatutEvaluationApi.Brouillon),
                new EvaluationApiDto(Guid.NewGuid(), Guid.NewGuid(), ClasseAId, MatiereId, EnseignantId, Guid.NewGuid(), "Devoir 2", DateTime.Today, 20, 1, StatutEvaluationApi.Validee),
                new EvaluationApiDto(Guid.NewGuid(), Guid.NewGuid(), ClasseAId, MatiereId, Guid.NewGuid(), Guid.NewGuid(), "Devoir 3", DateTime.Today, 20, 1, StatutEvaluationApi.Brouillon),
            };

            var vm = CreerViewModel([], [], [], [], evaluations);
            await AttendreChargementAsync(vm);

            Assert.Equal(1, vm.EvaluationsEnBrouillonCount);
        }
        finally
        {
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~CompteLesEvaluationsEnBrouillonDeCetEnseignant"`
Expected: FAIL — `EvaluationsEnBrouillonCount` n'existe pas encore.

- [ ] **Step 3: Étendre `TableauDeBordEnseignantViewModel.cs`**

Ajouter la propriété (après `CoursAujourdhuiCount`) :

```csharp
    [ObservableProperty]
    public partial int EvaluationsEnBrouillonCount { get; set; }
```

Dans `ChargerAsync`, ajouter `_serviceEvaluations.ObtenirEvaluationsAsync(ct)` aux tâches parallèles :

```csharp
            var tacheEvaluations = _serviceEvaluations.ObtenirEvaluationsAsync(ct);
            await Task.WhenAll(tacheAffectations, tacheClasses, tacheInscriptions, tacheCreneaux, tacheEvaluations);
```

(remplace la ligne `await Task.WhenAll(...)` de la Task 3 — les `var tache... = ...` précédentes restent, on ajoute celle-ci juste après.)

Après le bloc `CreneauxAujourdhui` (avant le `catch`) :

```csharp
            EvaluationsEnBrouillonCount = tacheEvaluations.Result.Count(e => e.EnseignantId == _enseignantId && e.Statut == StatutEvaluationApi.Brouillon);
```

- [ ] **Step 4: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~TableauDeBordEnseignantViewModelTests"`
Expected: PASS (6 tests)

- [ ] **Step 5: Lancer toute la suite Client.Tests**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`
Expected: aucun nouvel échec par rapport à la référence connue (418 tests, 1 ignoré pré-existant ; comparer aux motifs de contention déjà documentés en RAPPORT.md §14.4 si un échec intermittent apparaît).

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/TableauDeBordEnseignantViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/TableauDeBordEnseignantViewModelTests.cs
git commit -m "feat(client): TableauDeBordEnseignantViewModel compte les évaluations en brouillon"
```

---

### Task 5: `TableauDeBordEnseignantView.axaml` — des littéraux aux bindings

**Files:**
- Modify : `src/GenieSoft.Client/GenieSoft.Client/Views/TableauDeBordEnseignantView.axaml`

**Interfaces:**
- Consomme (Tasks 2-4, noms exacts) : `NomAffiche` (string), `MesClasses` (`ObservableCollection<ClasseEnseignantLigne>`, champs `Nom`/`Salle`/`EffectifEleves`/`ProfesseurPrincipal`), `ClassesResumeAffiche`/`ElevesSuivisDetailAffiche` (string), `MesClasses.Count`/`ElevesSuivisTotal`/`CoursAujourdhuiCount`/`EvaluationsEnBrouillonCount` (int), `CreneauxAujourdhui` (`ObservableCollection<CreneauAujourdhuiLigne>`, champs `HeureAffichee`/`Classe`/`Salle`), `VoirFicheEnseignantCommand`/`VoirSemaineCompleteCommand`.

**Pas de test automatisé** (transcription XAML pure) — vérification par compilation puis, si l'environnement le permet, lancement réel de l'application (voir Task 6).

- [ ] **Step 1: En-tête — titre dynamique**

Remplacer :
```xml
        <controls:PageHeader Title="Bonjour, Zeinabou">
```
par :
```xml
        <controls:PageHeader Title="{Binding NomAffiche, StringFormat='Bonjour, {0}'}">
```
(`NomAffiche` porte le nom complet, ex. "Zeinabou Moussa" — le mockup n'affichait que le prénom "Zeinabou" ; ce lot affiche le nom complet, écart mineur et volontaire pour rester cohérent avec les autres écrans Fiche qui n'exposent que le nom complet, pas le prénom seul.)

- [ ] **Step 2: StatCard "Mes classes"**

Remplacer :
```xml
          <controls:StatCard Grid.Column="0"
                              Label="Mes classes"
                              Icon="{DynamicResource IconLayers}"
                              Valeur="2"
                              Delta="3ème A · 2nde A" />
```
par :
```xml
          <controls:StatCard Grid.Column="0"
                              Label="Mes classes"
                              Icon="{DynamicResource IconLayers}"
                              Valeur="{Binding MesClasses.Count}"
                              Delta="{Binding ClassesResumeAffiche}" />
```

- [ ] **Step 3: StatCard "Élèves suivis"**

Remplacer :
```xml
          <controls:StatCard Grid.Column="1"
                              Label="Élèves suivis"
                              Icon="{DynamicResource IconUsers}"
                              Valeur="75"
                              Delta="40 en 3ème A · 35 en 2nde A" />
```
par :
```xml
          <controls:StatCard Grid.Column="1"
                              Label="Élèves suivis"
                              Icon="{DynamicResource IconUsers}"
                              Valeur="{Binding ElevesSuivisTotal}"
                              Delta="{Binding ElevesSuivisDetailAffiche}" />
```

- [ ] **Step 4: StatCard "Cours aujourd'hui"**

Remplacer :
```xml
          <controls:StatCard Grid.Column="2"
                              Label="Cours aujourd'hui"
                              Icon="{DynamicResource IconBook}"
                              Valeur="2"
                              Delta="Aujourd'hui · lundi" />
```
par (seul `Valeur` change — `Delta` reste le littéral "Aujourd'hui · lundi", hors périmètre) :
```xml
          <controls:StatCard Grid.Column="2"
                              Label="Cours aujourd'hui"
                              Icon="{DynamicResource IconBook}"
                              Valeur="{Binding CoursAujourdhuiCount}"
                              Delta="Aujourd'hui · lundi" />
```

(La 4e `StatCard`, « Absences à traiter », reste inchangée — hors périmètre.)

- [ ] **Step 5: Panneau "Mon emploi du temps" — liste dynamique**

Remplacer tout le bloc `<StackPanel Spacing="{DynamicResource Space3}">` des 2 lignes figées (celui qui contient les 2 `Grid ColumnDefinitions="92,*"` avec "08h30 – 09h30"/"10h00 – 11h00") par un `ItemsControl` lié à `CreneauxAujourdhui` :

```xml
              <ItemsControl ItemsSource="{Binding CreneauxAujourdhui}">
                <ItemsControl.ItemsPanel>
                  <ItemsPanelTemplate>
                    <StackPanel Spacing="{DynamicResource Space3}" />
                  </ItemsPanelTemplate>
                </ItemsControl.ItemsPanel>
                <ItemsControl.ItemTemplate>
                  <DataTemplate>
                    <Grid ColumnDefinitions="92,*" ColumnSpacing="{DynamicResource Space3}">
                      <TextBlock Grid.Column="0" Classes="xs" Foreground="{DynamicResource InkFaintBrush}"
                                 Text="{Binding HeureAffichee}" VerticalAlignment="Center" />
                      <StackPanel Grid.Column="1" Spacing="2">
                        <TextBlock Text="{Binding Classe}" FontWeight="{DynamicResource WeightMedium}" />
                        <TextBlock Classes="xs" Text="{Binding Salle}" />
                      </StackPanel>
                    </Grid>
                  </DataTemplate>
                </ItemsControl.ItemTemplate>
              </ItemsControl>
```

(Le `TextBlock` de pied "Créneaux libres non affichés..." et le sous-titre "Aujourd'hui · lundi" restent inchangés — hors périmètre.)

- [ ] **Step 6: Panneau "Mes classes" — liste dynamique**

Remplacer tout le bloc `<StackPanel Spacing="{DynamicResource Space3}">` contenant les 2 `Button Classes="mini-class"` figés par un `ItemsControl` lié à `MesClasses` :

```xml
              <ItemsControl ItemsSource="{Binding MesClasses}">
                <ItemsControl.ItemsPanel>
                  <ItemsPanelTemplate>
                    <StackPanel Spacing="{DynamicResource Space3}" />
                  </ItemsPanelTemplate>
                </ItemsControl.ItemsPanel>
                <ItemsControl.ItemTemplate>
                  <DataTemplate>
                    <Button Classes="mini-class">
                      <StackPanel>
                        <Grid ColumnDefinitions="*,Auto">
                          <Grid.Margin>
                            <Binding RelativeSource="{RelativeSource Self}"
                                     Converter="{StaticResource RessourceEnMargeBasse}"
                                     ConverterParameter="Space1" />
                          </Grid.Margin>
                          <TextBlock Grid.Column="0" Classes="card-title" Text="{Binding Nom}" VerticalAlignment="Center" />
                          <controls:Badge Grid.Column="1" Classes="neutral" Content="Professeur(e) principal(e)"
                                           IsVisible="{Binding ProfesseurPrincipal}" VerticalAlignment="Center" />
                        </Grid>
                        <TextBlock Classes="small">
                          <Run Text="{Binding EffectifEleves}" /><Run Text=" élèves · " /><Run Text="{Binding Salle}" />
                        </TextBlock>
                      </StackPanel>
                    </Button>
                  </DataTemplate>
                </ItemsControl.ItemTemplate>
              </ItemsControl>
```

(Simplification assumée par rapport au XAML figé d'origine : la maquette variait la mise en page selon la présence du badge — ici chaque carte porte toujours le même `Grid` avec un `Badge` masqué par `IsVisible="False"` quand `ProfesseurPrincipal` est faux, plutôt que 2 gabarits distincts. Différence purement visuelle mineure — le badge masqué ne réserve pas d'espace vide grâce au comportement standard d'Avalonia pour `IsVisible="False"` dans un `Grid`.)

- [ ] **Step 7: Item "Saisie des notes" du panneau "Attention requise"**

Remplacer :
```xml
                    <TextBlock Classes="body">
                      <Run Text="Saisie des notes du " />
                      <Run Text="Trimestre 1" FontWeight="{DynamicResource WeightBold}" />
                      <Run Text=" en cours" />
                    </TextBlock>
                    <TextBlock Classes="xs" Text="Échéance dans 14 semaines" />
```
par :
```xml
                    <TextBlock Classes="body">
                      <Run Text="{Binding EvaluationsEnBrouillonCount}" FontWeight="{DynamicResource WeightBold}" />
                      <Run Text=" évaluation(s) encore en brouillon" />
                    </TextBlock>
```

(Le `TextBlock Classes="xs" Text="Échéance dans 14 semaines"` est retiré : aucune donnée d'échéance réelle n'existe pour l'étayer — même discipline que Phase 3 sur les libellés honnêtes.)

- [ ] **Step 8: Quicklink "Ma fiche enseignant" — devient cliquable**

Remplacer :
```xml
                <Button Classes="quicklink">
                  <Grid ColumnDefinitions="Auto,*,Auto" ColumnSpacing="{DynamicResource Space3}">
                    <controls:Icon Grid.Column="0" Data="{DynamicResource IconUserCheck}" Foreground="{DynamicResource InkFaintBrush}" />
                    <TextBlock Grid.Column="1" Text="Ma fiche enseignant" VerticalAlignment="Center" />
                    <controls:Icon Grid.Column="2" Data="{DynamicResource IconArrowRight}" Size="{DynamicResource IconSm}"
                                    Foreground="{DynamicResource InkFaintBrush}" />
                  </Grid>
                </Button>
```
par :
```xml
                <Button Classes="quicklink" Command="{Binding VoirFicheEnseignantCommand}">
                  <Grid ColumnDefinitions="Auto,*,Auto" ColumnSpacing="{DynamicResource Space3}">
                    <controls:Icon Grid.Column="0" Data="{DynamicResource IconUserCheck}" Foreground="{DynamicResource InkFaintBrush}" />
                    <TextBlock Grid.Column="1" Text="Ma fiche enseignant" VerticalAlignment="Center" />
                    <controls:Icon Grid.Column="2" Data="{DynamicResource IconArrowRight}" Size="{DynamicResource IconSm}"
                                    Foreground="{DynamicResource InkFaintBrush}" />
                  </Grid>
                </Button>
```

(Les 2 autres `Button Classes="quicklink"` — Saisir mes notes, Registre de présences — restent sans `Command`, hors périmètre.)

- [ ] **Step 9: Bouton "Semaine complète" — devient cliquable**

Remplacer :
```xml
                <Button Grid.Column="1" Classes="secondary sm" Content="Semaine complète" VerticalAlignment="Center" />
```
par :
```xml
                <Button Grid.Column="1" Classes="secondary sm" Content="Semaine complète" VerticalAlignment="Center"
                        Command="{Binding VoirSemaineCompleteCommand}" />
```

- [ ] **Step 10: Compiler**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`
Expected: 0 erreur. Comme pour la Phase 3, les bindings Avalonia ne sont pas compilés dans ce projet (`AvaloniaUseCompiledBindingsByDefault` absent) — une erreur de nom de propriété ne ferait donc PAS échouer ce build, seulement le rendu à l'exécution. La vraie vérification est le lancement réel (Task 6).

- [ ] **Step 11: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Views/TableauDeBordEnseignantView.axaml
git commit -m "feat(client): câble TableauDeBordEnseignantView sur les données réelles"
```

---

### Task 6: Documentation RAPPORT.md + vérification finale

**Files:**
- Modify: `RAPPORT.md`

- [ ] **Step 1: Lancer toute la suite complète une dernière fois**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`
Expected: noter le compte exact réussi/échoué/ignoré (comparer aux échecs intermittents déjà connus, §14.4/§15.3 — confirmer qu'aucun nouvel échec n'est apparu, hors motif de contention déjà documenté).

- [ ] **Step 2: Tenter un lancement réel de l'application**

Utiliser la skill `run` de ce projet, ou `dotnet run --project src/GenieSoft.Client/GenieSoft.Client.Desktop` ; se connecter, naviguer Enseignants → une fiche → « Voir son tableau de bord » (bouton/lien à repérer dans `EnseignantsFicheView.axaml` — s'il n'existe pas encore de bouton visible pour cette commande dans la vue, le sélecteur de démonstration `MainViewModel.Ecrans` reste une voie d'accès valide pour cette vérification) ; observer les 4 cartes stats, le panneau emploi du temps, le panneau classes, l'item évaluations. Si cette vérification interactive n'est pas possible dans l'environnement d'exécution (pas d'outil GUI), le documenter explicitement dans RAPPORT.md comme non faite — même convention que RAPPORT.md §11.5/§14.5.

**Point d'attention** : ce plan n'ajoute aucun bouton visible sur `EnseignantsFicheView.axaml` pour déclencher `VoirTableauDeBordCommand` (la Task 1 ne touche que le ViewModel — la spec ne demandait pas de bouton XAML supplémentaire sur la Fiche, seulement la commande et son câblage). Si un point d'entrée visuel réel manque à la vérification, le noter comme un écart à trancher plus tard (ajouter un bouton/lien dans `EnseignantsFicheView.axaml` serait un petit lot séparé, pas dans le périmètre de ce plan tel qu'approuvé) plutôt que d'improviser un ajout XAML non spécifié ici.

- [ ] **Step 3: Ajouter la section suivante à `RAPPORT.md`**

Après la fin de la dernière section existante, ajouter une nouvelle section numérotée en continuant la séquence de CETTE branche (vérifier le dernier numéro `## N.` existant au moment de l'exécution — ne pas supposer un numéro fixe ici, la numérotation a déjà bougé plusieurs fois cette session suite à des fusions), suivant le même gabarit que les sections précédentes (contexte → décisions → fichiers concernés → bugs rencontrés → état final), en reprenant :
- Le contexte : correction sur « États » (sans rapport), la maquette déjà construite, le blocage d'authentification enseignant découvert et la décision de portée (chantier séparé, futur, avec Sidikou).
- Les décisions actées en spec : câblage via `Contexte*`/Fiche enseignant ; 3 sources de données réelles (Affectations+Classes+Inscriptions, CreneauxEdt, Evaluations) ; carte Absences bloquée ; eyebrow/sous-titre emploi du temps restent des littéraux ; 2 quicklinks restent inertes.
- Les fichiers créés/modifiés des Tasks 1 à 5.
- Le résultat exact de la suite de tests (Step 1) et l'état de la vérification interactive (Step 2), avec le même degré d'honnêteté que les sections précédentes.
- Prochaine étape suggérée : la vraie connexion enseignant en self-service reste un chantier séparé, à discuter avec Sidikou (croise Domain/Application/Infrastructure) ; sinon, se reporter à la feuille de route pour la prochaine priorité disponible.

- [ ] **Step 4: Commit**

```bash
git add RAPPORT.md
git commit -m "docs: documente le câblage du tableau de bord enseignant"
```

---

## Self-Review (fait à l'écriture de ce plan)

- **Couverture de la spec** : §1 Navigation (entrée/retour/sortie EDT) → Task 1 + Task 2 (commandes) ; §2 Mes classes/Élèves suivis → Task 2 ; §2 Cours aujourd'hui/Emploi du temps → Task 3 ; §2 Attention requise/notes → Task 4 ; §3 Liens câblés vs inertes → Tasks 2/5 ; XAML → Task 5 ; documentation → Task 6. Hors périmètre de la spec (Absences, eyebrow, quicklinks restants, vraie connexion enseignant) : explicitement non touché par aucune tâche, vérifié par relecture de chaque étape XAML de la Task 5.
- **Cohérence des types** : `EstChargement` (bool), `ClasseEnseignantLigne`/`CreneauAujourdhuiLigne` (records), `ObservableCollection<T>` pour `MesClasses`/`CreneauxAujourdhui`, `int` pour tous les compteurs — identiques entre leur définition (Tasks 2-4) et leur usage XAML (Task 5) et tests (Tasks 2-4). Le constructeur à 5 paramètres (`IAffectationEnseignantRepository, IClasseRepository, IInscriptionRepository, ICreneauEdtRepository, IEvaluationRepository`) est fixé dès la Task 2 et jamais renommé/réordonné dans les Tasks 3-4 (elles n'ajoutent que des lignes à `ChargerAsync`, pas de nouveau paramètre).
- **Repli sans contexte** : « Zeinabou Moussa » vérifié cohérent entre spec, plan (Global Constraints) et le commentaire XML déjà présent dans le fichier actuel.
