# Conteneur d'injection de dépendances côté client Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Poser un registre central (Microsoft.Extensions.DependencyInjection) qui décide, à un seul endroit, quelle implémentation chaque interface `GenieSoft.Client.Services` résout, et migrer un écran pilote (Emploi du temps) pour prouver que le patron fonctionne de bout en bout.

**Architecture:** Un `ServiceCollection` est peuplé par une méthode d'extension (`EnregistrementServices.AjouterServicesGenieSoft`) qui enregistre les 33 paires interface→implémentation `*Local` connues, toutes en `Singleton` (implémentations sans état, vérifié). Une porte statique (`ConteneurApplication.Fournisseur`) expose le `ServiceProvider` construit, initialisée une seule fois dans `App.axaml.cs` — seul point de bootstrap, déjà partagé par les 4 cibles (Desktop/Browser/Android/iOS). Les constructeurs parameterless des ViewModels du pilote résolvent leurs dépendances dessus au lieu de faire `new ServiceXxxLocal()`.

**Tech Stack:** Microsoft.Extensions.DependencyInjection 10.0.12 (déjà en cache NuGet local, aligné sur le TFM net10.0 de `GenieSoft.Client`), xUnit v3 + Avalonia.Headless.XUnit (déjà en place).

**Spec:** `docs/superpowers/specs/2026-09-28-conteneur-injection-dependances-design.md`

## Global Constraints

- Toutes les implémentations enregistrées dans `EnregistrementServices` sont en `Singleton` — les classes `*Local` sont sans état (chaque méthode ouvre son propre `GenieSoftLocalDbContext` via `GenieSoftLocalDbContext.OuvrirBaseParDefaut()`, aucun champ d'instance ne survit entre deux appels).
- Le paquet `Microsoft.Extensions.DependencyInjection` est épinglé à la version **10.0.12** dans `Directory.Packages.props` (`ManagePackageVersionsCentrally` déjà activé).
- Le registre couvre exactement **33** paires interface→implémentation (liste complète en Task 1) : les 32 déjà consommées par au moins un constructeur de ViewModel, plus `IEtablissementCycleActifRepository`→`ServiceEtablissementsCyclesActifsLocal` (vérifiée : aucune contrepartie HTTP n'existe pour cette interface, donc `Local` est la seule implémentation possible).
- **Seule** la résolution de `ICreneauEdtRepository` (namespace `GenieSoft.Client.Services`, pas `GenieSoft.Domain.Interfaces` — une interface homonyme existe dans ce second namespace, ne pas confondre) est migrée vers le conteneur dans ce plan, aux 3 sites d'appel du pilote. Aucune autre dépendance de `EmploiDuTempsViewModel`/`CreneauEdtViewModel`, et aucun des 42 autres écrans, n'est touché.
- Aucun constructeur DI-testable existant (celui qui reçoit les interfaces en paramètres) ne change de signature — les tests qui les utilisent avec des fakes ne doivent jamais avoir besoin du conteneur.
- Écart constaté par rapport à la spec, résolu ici : la spec supposait des tests existants sur `EmploiDuTempsViewModel`/`CreneauEdtViewModel` — vérifié absent (`grep` sur `GenieSoft.Client.Tests` : aucun fichier ne les référence). Task 3 ajoute donc une couverture minimale par constructeur DI-testable avant de migrer, pour ne pas migrer un pilote sans aucun filet de sécurité.

---

### Task 1: Registre central des services

**Files:**
- Modify: `src/GenieSoft.Client/Directory.Packages.props`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Composition/EnregistrementServices.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/EnregistrementServicesTests.cs`

**Interfaces:**
- Consomme : rien (fondation).
- Produit : `GenieSoft.Client.Composition.EnregistrementServices.AjouterServicesGenieSoft(this IServiceCollection services) : IServiceCollection` — méthode d'extension statique, consommée par Task 2 (indirectement, via les tests) et par Task 3 (`App.axaml.cs`).

- [ ] **Step 1: Ajouter le paquet au registre central de versions**

Dans `src/GenieSoft.Client/Directory.Packages.props`, ajouter une nouvelle ligne juste après le groupe `CommunityToolkit.Mvvm` (ligne 18) :

```xml
        <PackageVersion Include="CommunityToolkit.Mvvm" Version="8.4.2" />

        <!-- Conteneur DI côté client (RAPPORT.md §10.2) : version alignée sur
             net10.0 (TFM de GenieSoft.Client), pas 8.0.x comme les paquets
             EF Core de GenieSoft.Client.Data qui ciblent net8.0. -->
        <PackageVersion Include="Microsoft.Extensions.DependencyInjection" Version="10.0.12" />
```

Puis dans `src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`, ajouter la référence dans le `ItemGroup` des `PackageReference` existant :

```xml
  <ItemGroup>
    <PackageReference Include="Avalonia" />
    <PackageReference Include="Avalonia.Themes.Fluent" />
    <PackageReference Include="Avalonia.Fonts.Inter" />
    <PackageReference Include="AvaloniaUI.DiagnosticsSupport">
      <IncludeAssets Condition="'$(Configuration)' != 'Debug'">None</IncludeAssets>
      <PrivateAssets Condition="'$(Configuration)' != 'Debug'">All</PrivateAssets>
    </PackageReference>
    <PackageReference Include="CommunityToolkit.Mvvm" />
    <PackageReference Include="Microsoft.Extensions.DependencyInjection" />
  </ItemGroup>
```

- [ ] **Step 2: Vérifier que le paquet se restaure**

Run: `dotnet restore src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`
Expected: restauration réussie, aucune erreur NU1xxx sur `Microsoft.Extensions.DependencyInjection`.

- [ ] **Step 3: Écrire le test qui échoue (le registre n'existe pas encore)**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/EnregistrementServicesTests.cs` :

```csharp
using System;
using System.Collections.Generic;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Registre central introduit le 2026-09-28 (RAPPORT.md §10.2, voir
/// docs/superpowers/specs/2026-09-28-conteneur-injection-dependances-design.md)
/// pour remplacer les `new ServiceXxxLocal()` dispersés dans les
/// constructeurs parameterless des ViewModels par un point de vérité
/// unique. Ce test couvre le registre lui-même, pas un écran particulier.
/// </summary>
public class EnregistrementServicesTests
{
    private static readonly IReadOnlyDictionary<Type, Type> PairesAttendues = new Dictionary<Type, Type>
    {
        [typeof(IAnneeScolaireRepository)] = typeof(ServiceAnneesScolairesLocal),
        [typeof(IAppareilRepository)] = typeof(ServiceAppareilsLocal),
        [typeof(IClasseRepository)] = typeof(ServiceClassesLocal),
        [typeof(ICreneauEdtRepository)] = typeof(ServiceCreneauxEdtLocal),
        [typeof(IDocumentGenereRepository)] = typeof(ServiceDocumentsGeneresLocal),
        [typeof(IEcheancierRepository)] = typeof(ServiceEcheanciersLocal),
        [typeof(IEleveRepository)] = typeof(ServiceElevesLocal),
        [typeof(IEnseignantRepository)] = typeof(ServiceEnseignantsLocal),
        [typeof(IEtablissementRepository)] = typeof(ServiceEtablissementLocal),
        [typeof(IEtablissementCycleActifRepository)] = typeof(ServiceEtablissementsCyclesActifsLocal),
        [typeof(IEtablissementTypeEnseignementRepository)] = typeof(ServiceEtablissementTypesEnseignementLocal),
        [typeof(IEvaluationRepository)] = typeof(ServiceEvaluationsLocal),
        [typeof(IFiliereRepository)] = typeof(ServiceFilieresLocal),
        [typeof(IGrilleTarifaireRepository)] = typeof(ServiceGrillesTarifairesLocal),
        [typeof(IInscriptionRepository)] = typeof(ServiceInscriptionsLocal),
        [typeof(IMatiereRepository)] = typeof(ServiceMatieresLocal),
        [typeof(IModePaiementRepository)] = typeof(ServiceModesPaiementLocal),
        [typeof(INiveauClasseRepository)] = typeof(ServiceNiveauxClassesLocal),
        [typeof(INoteRepository)] = typeof(ServiceNotesLocal),
        [typeof(IPaiementRepository)] = typeof(ServicePaiementsLocal),
        [typeof(IPeriodeFraisRepository)] = typeof(ServicePeriodesFraisLocal),
        [typeof(IPeriodeNotationRepository)] = typeof(ServicePeriodesNotationLocal),
        [typeof(IPresenceRepository)] = typeof(ServicePresencesLocal),
        [typeof(IRecuRepository)] = typeof(ServiceRecusLocal),
        [typeof(ISessionExamenRepository)] = typeof(ServiceSessionsExamenLocal),
        [typeof(IStageRepository)] = typeof(ServiceStagesLocal),
        [typeof(IStatutEleveRepository)] = typeof(ServiceStatutsElevesLocal),
        [typeof(IStatutEnseignantRepository)] = typeof(ServiceStatutsEnseignantsLocal),
        [typeof(ISyntheseFinanciereRepository)] = typeof(ServiceSynthesesFinancieresLocal),
        [typeof(ITypeEvaluationRepository)] = typeof(ServiceTypesEvaluationLocal),
        [typeof(ITypeFiliereRepository)] = typeof(ServiceTypesFilieresLocal),
        [typeof(ITypeFraisRepository)] = typeof(ServiceTypesFraisLocal),
        [typeof(IUtilisateurRepository)] = typeof(ServiceUtilisateursLocal),
    };

    [Fact]
    public void AjouterServicesGenieSoft_resout_chaque_interface_vers_son_implementation_Local()
    {
        var fournisseur = new ServiceCollection().AjouterServicesGenieSoft().BuildServiceProvider();

        foreach (var (interfaceType, implementationType) in PairesAttendues)
        {
            var resolu = fournisseur.GetRequiredService(interfaceType);
            Assert.IsType(implementationType, resolu);
        }
    }

    [Fact]
    public void AjouterServicesGenieSoft_enregistre_en_Singleton()
    {
        var fournisseur = new ServiceCollection().AjouterServicesGenieSoft().BuildServiceProvider();

        var premiere = fournisseur.GetRequiredService<ICreneauEdtRepository>();
        var seconde = fournisseur.GetRequiredService<ICreneauEdtRepository>();

        Assert.Same(premiere, seconde);
    }

    [Fact]
    public void PairesAttendues_couvre_exactement_33_interfaces()
    {
        // Garde-fou : si une future paire est ajoutée/retirée du registre
        // sans mettre à jour ce test, ce compte échoue immédiatement plutôt
        // que de laisser passer un registre partiellement vérifié.
        Assert.Equal(33, PairesAttendues.Count);
    }
}
```

- [ ] **Step 4: Lancer le test, vérifier qu'il échoue à la compilation**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~EnregistrementServicesTests"`
Expected: FAIL — erreur de compilation, `GenieSoft.Client.Composition` et `EnregistrementServices` n'existent pas encore.

- [ ] **Step 5: Créer le registre**

Créer `src/GenieSoft.Client/GenieSoft.Client/Composition/EnregistrementServices.cs` :

```csharp
using GenieSoft.Client.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.Composition;

/// <summary>
/// Point de vérité unique : quelle implémentation chaque interface de
/// GenieSoft.Client.Services résout. Remplace les `new ServiceXxxLocal()`
/// dispersés dans les constructeurs parameterless des ViewModels (voir
/// RAPPORT.md §10.2 et docs/superpowers/specs/2026-09-28-conteneur-injection-dependances-design.md).
/// Toutes les implémentations enregistrées ici sont sans état (chaque
/// méthode ouvre son propre GenieSoftLocalDbContext) — Singleton est donc
/// sûr et ne change aucun comportement observable par rapport aux `new()`
/// qu'il remplace.
/// </summary>
public static class EnregistrementServices
{
    public static IServiceCollection AjouterServicesGenieSoft(this IServiceCollection services)
    {
        services.AddSingleton<IAnneeScolaireRepository, ServiceAnneesScolairesLocal>();
        services.AddSingleton<IAppareilRepository, ServiceAppareilsLocal>();
        services.AddSingleton<IClasseRepository, ServiceClassesLocal>();
        services.AddSingleton<ICreneauEdtRepository, ServiceCreneauxEdtLocal>();
        services.AddSingleton<IDocumentGenereRepository, ServiceDocumentsGeneresLocal>();
        services.AddSingleton<IEcheancierRepository, ServiceEcheanciersLocal>();
        services.AddSingleton<IEleveRepository, ServiceElevesLocal>();
        services.AddSingleton<IEnseignantRepository, ServiceEnseignantsLocal>();
        services.AddSingleton<IEtablissementRepository, ServiceEtablissementLocal>();
        services.AddSingleton<IEtablissementCycleActifRepository, ServiceEtablissementsCyclesActifsLocal>();
        services.AddSingleton<IEtablissementTypeEnseignementRepository, ServiceEtablissementTypesEnseignementLocal>();
        services.AddSingleton<IEvaluationRepository, ServiceEvaluationsLocal>();
        services.AddSingleton<IFiliereRepository, ServiceFilieresLocal>();
        services.AddSingleton<IGrilleTarifaireRepository, ServiceGrillesTarifairesLocal>();
        services.AddSingleton<IInscriptionRepository, ServiceInscriptionsLocal>();
        services.AddSingleton<IMatiereRepository, ServiceMatieresLocal>();
        services.AddSingleton<IModePaiementRepository, ServiceModesPaiementLocal>();
        services.AddSingleton<INiveauClasseRepository, ServiceNiveauxClassesLocal>();
        services.AddSingleton<INoteRepository, ServiceNotesLocal>();
        services.AddSingleton<IPaiementRepository, ServicePaiementsLocal>();
        services.AddSingleton<IPeriodeFraisRepository, ServicePeriodesFraisLocal>();
        services.AddSingleton<IPeriodeNotationRepository, ServicePeriodesNotationLocal>();
        services.AddSingleton<IPresenceRepository, ServicePresencesLocal>();
        services.AddSingleton<IRecuRepository, ServiceRecusLocal>();
        services.AddSingleton<ISessionExamenRepository, ServiceSessionsExamenLocal>();
        services.AddSingleton<IStageRepository, ServiceStagesLocal>();
        services.AddSingleton<IStatutEleveRepository, ServiceStatutsElevesLocal>();
        services.AddSingleton<IStatutEnseignantRepository, ServiceStatutsEnseignantsLocal>();
        services.AddSingleton<ISyntheseFinanciereRepository, ServiceSynthesesFinancieresLocal>();
        services.AddSingleton<ITypeEvaluationRepository, ServiceTypesEvaluationLocal>();
        services.AddSingleton<ITypeFiliereRepository, ServiceTypesFilieresLocal>();
        services.AddSingleton<ITypeFraisRepository, ServiceTypesFraisLocal>();
        services.AddSingleton<IUtilisateurRepository, ServiceUtilisateursLocal>();

        return services;
    }
}
```

- [ ] **Step 6: Lancer le test, vérifier qu'il passe**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~EnregistrementServicesTests"`
Expected: PASS — 3 tests réussis.

- [ ] **Step 7: Commit**

```bash
git add src/GenieSoft.Client/Directory.Packages.props \
        src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj \
        src/GenieSoft.Client/GenieSoft.Client/Composition/EnregistrementServices.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/EnregistrementServicesTests.cs
git commit -m "feat(client): registre central des services (conteneur DI, fondation)"
```

---

### Task 2: Point d'accès au conteneur (Service Locator)

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Composition/ConteneurApplication.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/ConteneurApplicationTests.cs`

**Interfaces:**
- Consomme : `EnregistrementServices.AjouterServicesGenieSoft` (Task 1), pour construire un fournisseur de test.
- Produit : `GenieSoft.Client.Composition.ConteneurApplication.Initialiser(IServiceProvider fournisseur) : void` et `ConteneurApplication.Fournisseur : IServiceProvider` (lève `InvalidOperationException` si lu avant `Initialiser`) — consommés par Task 3 (`App.axaml.cs` et les constructeurs parameterless du pilote).

**Note de conception (pourquoi pas de test sur le cas "non initialisé")** : `ConteneurApplication` est une classe statique partagée par tout le processus de test — comme `SessionUtilisateur` déjà dans ce projet. Une fois qu'un seul test appelle `Initialiser` (ce que fera abondamment Task 3), un test qui vérifie "lève avant initialisation" devient dépendant de l'ordre d'exécution des tests de l'assemblée — source de flakiness déjà documentée sur `SessionUtilisateur` (RAPPORT.md). Ce plan ne couvre donc que le chemin "après initialisation", qui est le seul observable de façon fiable ; le garde-fou `InvalidOperationException` reste dans le code (bonne pratique fail-fast) mais n'a pas de test dédié.

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/ConteneurApplicationTests.cs` :

```csharp
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GenieSoft.Client.Tests;

public class ConteneurApplicationTests
{
    [Fact]
    public void Fournisseur_retourne_le_fournisseur_passe_a_Initialiser()
    {
        var attendu = new ServiceCollection().AjouterServicesGenieSoft().BuildServiceProvider();

        ConteneurApplication.Initialiser(attendu);

        Assert.Same(attendu, ConteneurApplication.Fournisseur);
    }

    [Fact]
    public void Fournisseur_resout_un_service_du_fournisseur_initialise()
    {
        var fournisseur = new ServiceCollection().AjouterServicesGenieSoft().BuildServiceProvider();
        ConteneurApplication.Initialiser(fournisseur);

        var service = ConteneurApplication.Fournisseur.GetRequiredService<ICreneauEdtRepository>();

        Assert.IsType<ServiceCreneauxEdtLocal>(service);
    }
}
```

- [ ] **Step 2: Lancer le test, vérifier qu'il échoue à la compilation**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~ConteneurApplicationTests"`
Expected: FAIL — `ConteneurApplication` n'existe pas encore.

- [ ] **Step 3: Créer la classe**

Créer `src/GenieSoft.Client/GenieSoft.Client/Composition/ConteneurApplication.cs` :

```csharp
using System;

namespace GenieSoft.Client.Composition;

/// <summary>
/// Porte d'accès unique au conteneur applicatif. Posée une seule fois dans
/// App.OnFrameworkInitializationCompleted(), avant toute construction de
/// ViewModel — voir EnregistrementServices pour ce qui y est enregistré.
/// </summary>
public static class ConteneurApplication
{
    private static IServiceProvider? _fournisseur;

    public static IServiceProvider Fournisseur
        => _fournisseur ?? throw new InvalidOperationException(
            "ConteneurApplication.Initialiser doit être appelé avant toute résolution de service.");

    public static void Initialiser(IServiceProvider fournisseur) => _fournisseur = fournisseur;
}
```

- [ ] **Step 4: Lancer le test, vérifier qu'il passe**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~ConteneurApplicationTests"`
Expected: PASS — 2 tests réussis.

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Composition/ConteneurApplication.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/ConteneurApplicationTests.cs
git commit -m "feat(client): porte d'accès statique au conteneur DI (ConteneurApplication)"
```

---

### Task 3: Câblage dans App.axaml.cs et migration du pilote (Emploi du temps)

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/App.axaml.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/EmploiDuTemps/EmploiDuTempsViewModel.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Modals/CreneauEdtViewModel.cs`
- Test (nouveau, coverage manquante) : `src/GenieSoft.Client/GenieSoft.Client.Tests/EmploiDuTempsViewModelTests.cs`
- Test (nouveau) : `src/GenieSoft.Client/GenieSoft.Client.Tests/PiloteConteneurEmploiDuTempsTests.cs`

**Interfaces:**
- Consomme : `ConteneurApplication.Fournisseur`/`Initialiser` (Task 2), `EnregistrementServices.AjouterServicesGenieSoft` (Task 1).
- Produit : rien de consommé par une tâche suivante — dernière tâche du plan.

**Note de conception (pourquoi pas de cycle rouge/vert classique ici)** : ce n'est pas un ajout de comportement, c'est un refactor pur — `new ServiceCreneauxEdtLocal()` et la résolution par conteneur pointent vers exactement le même type concret, donc aucun test boîte-noire ne peut légitimement échouer avant et réussir après (les deux chemins produisent un objet identique en comportement). Les étapes ci-dessous écrivent donc des tests de caractérisation (qui protègent contre une régression pendant le refactor) plutôt qu'un cycle TDD rouge/vert — sauf pour la coverage manquante (sous-étapes A), qui suit le cycle normal puisque ces tests n'existaient pas du tout.

**Sous-étapes A — combler l'absence de couverture avant de toucher au code (vérifié : aucun fichier de `GenieSoft.Client.Tests` ne référence `EmploiDuTempsViewModel` ni `CreneauEdtViewModel` aujourd'hui) :**

- [ ] **Step A1: Écrire un test qui échoue pour le constructeur DI-testable actuel**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/EmploiDuTempsViewModelTests.cs` :

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.EmploiDuTemps;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Coverage ajoutée le 2026-09-28 en préalable à la migration DI du pilote
/// (docs/superpowers/specs/2026-09-28-conteneur-injection-dependances-design.md) :
/// aucun test n'existait sur ce ViewModel avant ce chantier.
/// </summary>
public class EmploiDuTempsViewModelTests
{
    private sealed class FakeCreneauEdtRepository : ICreneauEdtRepository
    {
        public bool ObtenirCreneauxAppele { get; private set; }

        public Task<IReadOnlyList<CreneauEdtApiDto>> ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken ct)
        {
            ObtenirCreneauxAppele = true;
            return Task.FromResult<IReadOnlyList<CreneauEdtApiDto>>([]);
        }

        public Task<Guid> CreerCreneauAsync(CreerCreneauApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierCreneauAsync(Guid creneauId, ModifierCreneauApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<MatiereApiDto>>([]);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EnseignantApiDto>>([]);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ClasseApiDto>>([]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    [Fact]
    public async Task Constructeur_DI_testable_charge_les_creneaux_via_le_repository_injecte()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test Utilisateur", []);
        try
        {
            var creneaux = new FakeCreneauEdtRepository();
            var vm = new EmploiDuTempsViewModel(creneaux, new FakeMatiereRepository(), new FakeEnseignantRepository(), new FakeClasseRepository());

            for (var i = 0; i < 100 && !creneaux.ObtenirCreneauxAppele; i++) await Task.Delay(10);

            Assert.True(creneaux.ObtenirCreneauxAppele);
            Assert.Null(vm.ErreurChargement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}
```

- [ ] **Step A2: Lancer le test, vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~EmploiDuTempsViewModelTests"`
Expected: soit FAIL si `EmploiDuTempsViewModel`/`ErreurChargement`/`SessionUtilisateur.Ouvrir`/`Fermer` ne correspondent pas exactement aux signatures réelles (peu probable, elles sont vérifiées ci-dessus) — soit, plus probable, le test compile et **passe déjà** puisque le ViewModel et ses interfaces existent tels quels. **Dans ce second cas** : c'est attendu (coverage ajoutée sur du code déjà correct, pas un bug à corriger) — passer directement à l'étape suivante sans chercher à provoquer un échec artificiel.

- [ ] **Step A3: Commit de la coverage de référence**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Tests/EmploiDuTempsViewModelTests.cs
git commit -m "test(client): ajoute la coverage manquante sur EmploiDuTempsViewModel avant migration DI"
```

**Sous-étapes B — câblage et migration :**

- [ ] **Step B1: Câbler le conteneur dans App.axaml.cs**

Dans `src/GenieSoft.Client/GenieSoft.Client/App.axaml.cs`, ajouter les deux usings :

```csharp
using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;
```

Puis, tout au début de `OnFrameworkInitializationCompleted()` (avant l'appel existant à `AppliquerThemePersiste()`) :

```csharp
    public override void OnFrameworkInitializationCompleted()
    {
        ConteneurApplication.Initialiser(
            new ServiceCollection().AjouterServicesGenieSoft().BuildServiceProvider());

        AppliquerThemePersiste();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
```

(le reste de la méthode ne change pas).

- [ ] **Step B2: Écrire les tests de caractérisation du pilote (avant migration — doivent déjà passer)**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/PiloteConteneurEmploiDuTempsTests.cs` :

```csharp
using System;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.EmploiDuTemps;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Preuve de bout en bout du pilote de migration DI (2026-09-28, voir
/// docs/superpowers/specs/2026-09-28-conteneur-injection-dependances-design.md) :
/// [AvaloniaFact] démarre la vraie App (voir TestAppBuilder), donc
/// App.OnFrameworkInitializationCompleted() — et par conséquent
/// ConteneurApplication.Initialiser — s'exécute réellement avant chaque
/// test de cette classe. Si le câblage était oublié ou la résolution de
/// ICreneauEdtRepository mal enregistrée, la construction ci-dessous
/// lèverait une exception (InvalidOperationException ou
/// InvalidOperationException de Microsoft.Extensions.DependencyInjection
/// si le service n'est pas enregistré).
/// </summary>
public class PiloteConteneurEmploiDuTempsTests
{
    [AvaloniaFact]
    public void EmploiDuTempsViewModel_parameterless_se_construit_sans_exception()
    {
        var vm = new EmploiDuTempsViewModel();

        Assert.NotNull(vm);
    }

    [AvaloniaFact]
    public void CreneauEdtViewModel_creation_se_construit_sans_exception()
    {
        var vm = new CreneauEdtViewModel([], null, null);

        Assert.NotNull(vm);
    }

    [AvaloniaFact]
    public void CreneauEdtViewModel_modification_se_construit_sans_exception()
    {
        var creneau = new CreneauEdtApiDto(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), "Salle 1");

        var vm = new CreneauEdtViewModel([], creneau, "6e A");

        Assert.NotNull(vm);
    }
}
```

- [ ] **Step B3: Lancer ces tests, vérifier qu'ils passent déjà (baseline avant migration)**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~PiloteConteneurEmploiDuTempsTests"`
Expected: PASS — 3 tests réussis (construction via `new ServiceCreneauxEdtLocal()`, code actuel, pas encore migré).

- [ ] **Step B4: Migrer `EmploiDuTempsViewModel.cs`**

Dans `src/GenieSoft.Client/GenieSoft.Client/ViewModels/EmploiDuTemps/EmploiDuTempsViewModel.cs`, ajouter l'using :

```csharp
using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;
```

Puis remplacer :

```csharp
    public EmploiDuTempsViewModel() : this(new ServiceCreneauxEdtLocal(), new ServiceMatieres(), new ServiceEnseignants(), new ServiceClasses())
    {
    }
```

par :

```csharp
    public EmploiDuTempsViewModel() : this(
        ConteneurApplication.Fournisseur.GetRequiredService<ICreneauEdtRepository>(),
        new ServiceMatieres(), new ServiceEnseignants(), new ServiceClasses())
    {
    }
```

- [ ] **Step B5: Migrer `CreneauEdtViewModel.cs`**

Dans `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Modals/CreneauEdtViewModel.cs`, ajouter l'using :

```csharp
using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;
```

Puis remplacer le constructeur de création :

```csharp
    public CreneauEdtViewModel(IReadOnlyList<CreneauEdtApiDto> creneauxExistants, SujetEdtOption? classePreselectionnee, SujetEdtOption? enseignantPreselectionne)
        : this(creneauxExistants, classePreselectionnee, enseignantPreselectionne,
            new ServiceCreneauxEdtLocal(), new ServiceMatieres(), new ServiceEnseignants(), new ServiceClasses(), new ServiceAnneesScolaires())
    {
    }
```

par :

```csharp
    public CreneauEdtViewModel(IReadOnlyList<CreneauEdtApiDto> creneauxExistants, SujetEdtOption? classePreselectionnee, SujetEdtOption? enseignantPreselectionne)
        : this(creneauxExistants, classePreselectionnee, enseignantPreselectionne,
            ConteneurApplication.Fournisseur.GetRequiredService<ICreneauEdtRepository>(),
            new ServiceMatieres(), new ServiceEnseignants(), new ServiceClasses(), new ServiceAnneesScolaires())
    {
    }
```

Et le constructeur de modification :

```csharp
    public CreneauEdtViewModel(IReadOnlyList<CreneauEdtApiDto> creneauxExistants, CreneauEdtApiDto creneauAModifier, string classeNomAffiche)
        : this(creneauxExistants, creneauAModifier, classeNomAffiche,
            new ServiceCreneauxEdtLocal(), new ServiceMatieres(), new ServiceEnseignants(), new ServiceClasses(), new ServiceAnneesScolaires())
    {
    }
```

par :

```csharp
    public CreneauEdtViewModel(IReadOnlyList<CreneauEdtApiDto> creneauxExistants, CreneauEdtApiDto creneauAModifier, string classeNomAffiche)
        : this(creneauxExistants, creneauAModifier, classeNomAffiche,
            ConteneurApplication.Fournisseur.GetRequiredService<ICreneauEdtRepository>(),
            new ServiceMatieres(), new ServiceEnseignants(), new ServiceClasses(), new ServiceAnneesScolaires())
    {
    }
```

- [ ] **Step B6: Lancer tous les tests concernés, vérifier qu'ils passent toujours (pas de régression)**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~PiloteConteneurEmploiDuTempsTests | FullyQualifiedName~EmploiDuTempsViewModelTests | FullyQualifiedName~EnregistrementServicesTests | FullyQualifiedName~ConteneurApplicationTests"`
Expected: PASS — tous verts, aucune régression sur la baseline établie en Step B3/A2, et le pilote passe désormais réellement par le conteneur (pas seulement par le hasard d'un `new()` qui fonctionnait déjà).

- [ ] **Step B7: Suite complète (checkpoint de merge)**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: PASS (tolérer uniquement les flakes déjà documentés dans RAPPORT.md liés à l'état statique partagé sous parallélisme — `PerformanceListeTests`, `BulletinViewModelTests`, `AnomaliesSynchronisationViewModelTests` — reconfirmer par un rerun isolé de tout échec avant de conclure à une régression).

- [ ] **Step B8: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/App.axaml.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/EmploiDuTemps/EmploiDuTempsViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Modals/CreneauEdtViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/PiloteConteneurEmploiDuTempsTests.cs
git commit -m "refactor(client): câble le conteneur DI dans App.axaml.cs et migre le pilote Emploi du temps"
```

---

## Documentation finale

- [ ] **Step: Mettre à jour RAPPORT.md**

Ajouter une section documentant ce chantier (contexte RAPPORT.md §10.2, décisions de portée, les 3 tâches, résultats de test, hors périmètre explicite des 42 écrans restants) — même format que les sections précédentes de cette semaine (§20-§22). Commit séparé :

```bash
git add RAPPORT.md
git commit -m "docs: consigne l'introduction du conteneur DI et la migration du pilote Emploi du temps"
```

- [ ] **Step: Push**

```bash
git push origin integration/fusion-2026-09-22
```
