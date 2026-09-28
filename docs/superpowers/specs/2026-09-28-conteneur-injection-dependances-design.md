# Conteneur d'injection de dépendances côté client — conception

**Statut** : conception validée en dialogue avec l'utilisateur (2026-09-28), en attente de relecture avant passage à `writing-plans`.

## Contexte

RAPPORT.md §10.2 identifie ce chantier comme **« le levier le plus rentable »** côté architecture client : *« Aucun conteneur d'injection de dépendances côté client. Chaque écran fait `new ServiceXxx()` en dur dans son constructeur. »* Conséquence déjà observée dans l'historique du projet (RAPPORT.md §8.1) : Emploi du temps, Stages et Examens ont été câblés en HTTP direct alors que la version `Local` de la plupart de leurs dépendances existait déjà — pas un oubli individuel, un symptôme d'architecture : **le choix Local-vs-HTTP se décide fichier par fichier, silencieusement, sans point de vérité central.**

RAPPORT.md §8.3 (Phase 4, « Navigation paramétrée entre écrans ») note également que ce même manque de conteneur DI (et de routeur) est ce qui empêche aujourd'hui un écran Liste de communiquer « quel enregistrement » à un écran Fiche — un chantier futur distinct, mais qui bénéficiera du même registre central posé ici.

### État réel du code, vérifié avant conception

**Le point de bootstrap est déjà unique et partagé.** `App.axaml.cs` (projet `GenieSoft.Client`, PAS `GenieSoft.Client.Desktop`) est le vrai point d'entrée applicatif, utilisé tel quel par les quatre cibles (Desktop, Browser, Android, iOS — vérifié : `Program.cs` de Desktop et Browser ne font qu'appeler `AppBuilder.Configure<App>()`). `OnFrameworkInitializationCompleted()` y construit la toute première instance, `new MainViewModel()`, avant toute autre chose. C'est le seul endroit qui doit changer pour couvrir les quatre cibles d'un coup.

**La navigation réelle passe par un catalogue de fabriques, pas par un routeur.** `MainViewModel.Ecrans` est une liste de 43 `EntreeEcran(string Nom, Func<object> Fabrique)`. Le commentaire de la classe est explicite : ce catalogue *« reste la seule façon d'atteindre les écrans sans item de sidebar dédié (fiches, formulaires, documents imprimables — 27 des 43 entrées) »* — ce n'est pas un outil de démo, c'est la navigation de production pour la majorité des écrans. Chaque fabrique fait le plus souvent `new XxxView()` sans poser `DataContext` explicitement (quelques exceptions : `GalerieTokensView`, `PrimitivesGraphiquesDemoView`) — c'est donc la **View elle-même**, dans son propre code-behind, qui instancie son ViewModel via le constructeur parameterless de celui-ci.

**Chaque ViewModel a deux constructeurs — le patron « double constructeur DI/convenance ».** Vérifié sur `EmploiDuTempsViewModel`, `CreneauEdtViewModel` et les 5 ViewModels de Paramètres découpés cette semaine : un constructeur **DI-testable** qui reçoit les interfaces en paramètres (utilisé exclusivement par les tests, avec des fakes), et un constructeur **parameterless** qui appelle le premier avec des instances construites en dur (`new ServiceXxxLocal()` ou `new ServiceXxx()` pour la variante HTTP). C'est ce second constructeur, et lui seul, que ce chantier modifie.

**Inventaire exact des paires interface → implémentation `Local` existantes** (32, obtenues par recherche exhaustive sur `src/GenieSoft.Client/GenieSoft.Client/ViewModels/` — voir tableau complet en Architecture §1). Toutes les classes `*Local` inspectées (`ServiceCreneauxEdtLocal` en détail, patron identique sur les autres) sont **sans état** : chaque méthode ouvre son propre `GenieSoftLocalDbContext` via `GenieSoftLocalDbContext.OuvrirBaseParDefaut()`, l'utilise, le referme (`await using`). Aucun champ d'instance ne survit entre deux appels.

**Le patron n'est pas homogène par écran.** Exemple concret sur le couple `EmploiDuTempsViewModel`/`CreneauEdtViewModel`, choisi comme pilote : leurs constructeurs parameterless mélangent déjà `new ServiceCreneauxEdtLocal()` (recâblé sur Local cette semaine) avec `new ServiceMatieres()`, `new ServiceEnseignants()`, `new ServiceClasses()`, `new ServiceAnneesScolaires()` (tous encore HTTP, non recâblés — hors du périmètre du lot de recâblage qui a produit `ServiceCreneauxEdtLocal`). **Ce chantier ne change pas cette réalité** : voir « Hors périmètre » plus bas, le pilote ne touche que la résolution de `ICreneauEdtRepository`, pas les 3-4 autres dépendances de ces mêmes constructeurs.

### Décisions de cadrage déjà actées avec l'utilisateur

1. **Portée** : fondation (registre central complet) + migration d'un seul écran pilote de bout en bout. Les 42 autres écrans gardent leur `new ServiceXxxLocal()`/`new ServiceXxx()` en dur, migration différée à des lots futurs, un écran à la fois — même méthode que le découpage de `ParametresViewModel` cette semaine.
2. **Mécanisme d'injection** : Service Locator centralisé (`App.Services`/`ConteneurApplication.Fournisseur`), pas d'injection par constructeur pure via `MainViewModel.Ecrans` — pour ne pas changer la forme du catalogue de navigation dès ce premier écran migré. Compromis assumé : le ViewModel connaît le conteneur par son constructeur parameterless, ce n'est pas de l'injection par constructeur « pure » au sens strict — acceptable vu la contrainte du code existant (double constructeur déjà en place, le DI-testable reste la vraie porte d'entrée pour les tests).
3. **Écran pilote** : Emploi du temps (`EmploiDuTempsViewModel` + `CreneauEdtViewModel`), parce que les trois sites d'appel de `ICreneauEdtRepository` (1 dans `EmploiDuTempsViewModel`, 2 dans `CreneauEdtViewModel` — création et modification) illustrent directement le problème que le registre résout : trois `new ServiceCreneauxEdtLocal()` dupliqués deviennent une seule ligne de registre.

## Architecture

### 1. Registre central des services (la fondation)

Nouveau paquet : `Microsoft.Extensions.DependencyInjection`, ajouté à `Directory.Packages.props` (le serveur l'utilise déjà — cohérence de version gratuite) et référencé par le `.csproj` de `GenieSoft.Client`.

Nouveau fichier : `src/GenieSoft.Client/GenieSoft.Client/Composition/EnregistrementServices.cs` :

```csharp
using GenieSoft.Client.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.Composition;

/// <summary>
/// Point de vérité unique : quelle implémentation chaque interface de
/// GenieSoft.Client.Services résout. Remplace les `new ServiceXxxLocal()`
/// dispersés dans les constructeurs parameterless des ViewModels (voir
/// RAPPORT.md §10.2). Toutes les implémentations enregistrées ici sont
/// sans état (chaque méthode ouvre son propre GenieSoftLocalDbContext) —
/// Singleton est donc sûr et ne change aucun comportement observable.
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

**Remarque de complétude** : une 32e classe, `ServiceEtablissementsCyclesActifsLocal : IEtablissementCycleActifRepository`, existe dans le code mais n'apparaît dans aucun constructeur de ViewModel aujourd'hui (probablement consommée ailleurs, ou en attente de câblage). **À vérifier à l'implémentation** : si elle est bien un repository local au même patron que les 31 autres, l'ajouter au registre par cohérence ; sinon documenter pourquoi elle en est exclue.

### 2. Point d'accès (Service Locator)

Nouveau fichier : `src/GenieSoft.Client/GenieSoft.Client/Composition/ConteneurApplication.cs` :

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

Modification de `App.axaml.cs` — tout au début de `OnFrameworkInitializationCompleted()`, avant la première branche `if` :

```csharp
public override void OnFrameworkInitializationCompleted()
{
    ConteneurApplication.Initialiser(
        new ServiceCollection().AjouterServicesGenieSoft().BuildServiceProvider());

    AppliquerThemePersiste();

    if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
    { /* ... inchangé ... */ }
    // ...
}
```

Aucune duplication par cible : Desktop, Browser, Android et iOS partagent tous `App.axaml.cs`, donc une seule initialisation couvre les quatre.

**Gestion d'erreur** : si un ViewModel tentait de résoudre un service avant cette initialisation (erreur de programmation, pas un cas d'exécution normal — `App.axaml.cs` initialise toujours avant la première construction d'écran), `ConteneurApplication.Fournisseur` lève `InvalidOperationException` avec un message explicite plutôt qu'un `NullReferenceException` silencieux. Pas de garde supplémentaire nécessaire : ce cas ne peut pas se produire en usage normal.

### 3. Migration du pilote — Emploi du temps

**Seule** la résolution de `ICreneauEdtRepository` change, aux trois sites d'appel suivants. Les autres paramètres de ces mêmes constructeurs ne sont **pas** touchés (voir Hors périmètre).

`EmploiDuTempsViewModel.cs` :
```csharp
// Avant
public EmploiDuTempsViewModel() : this(new ServiceCreneauxEdtLocal(), new ServiceMatieres(), new ServiceEnseignants(), new ServiceClasses())

// Après
public EmploiDuTempsViewModel() : this(
    ConteneurApplication.Fournisseur.GetRequiredService<ICreneauEdtRepository>(),
    new ServiceMatieres(), new ServiceEnseignants(), new ServiceClasses())
```

`CreneauEdtViewModel.cs` (constructeur de création) :
```csharp
// Avant
public CreneauEdtViewModel(IReadOnlyList<CreneauEdtApiDto> creneauxExistants, SujetEdtOption? classePreselectionnee, SujetEdtOption? enseignantPreselectionne)
    : this(creneauxExistants, classePreselectionnee, enseignantPreselectionne,
        new ServiceCreneauxEdtLocal(), new ServiceMatieres(), new ServiceEnseignants(), new ServiceClasses(), new ServiceAnneesScolaires())

// Après
public CreneauEdtViewModel(IReadOnlyList<CreneauEdtApiDto> creneauxExistants, SujetEdtOption? classePreselectionnee, SujetEdtOption? enseignantPreselectionne)
    : this(creneauxExistants, classePreselectionnee, enseignantPreselectionne,
        ConteneurApplication.Fournisseur.GetRequiredService<ICreneauEdtRepository>(),
        new ServiceMatieres(), new ServiceEnseignants(), new ServiceClasses(), new ServiceAnneesScolaires())
```

`CreneauEdtViewModel.cs` (constructeur de modification) : même changement, même patron.

Les constructeurs DI-testables (ceux qui reçoivent `ICreneauEdtRepository serviceCreneaux` en paramètre) ne changent pas du tout — les tests existants (`EmploiDuTempsViewModelTests`, `CreneauEdtViewModelTests` s'ils existent) continuent de construire avec des fakes, sans passer par le conteneur.

### 4. Test structurel

Nouveau fichier : `src/GenieSoft.Client/GenieSoft.Client.Tests/EnregistrementServicesTests.cs` — un test qui construit le conteneur via `AjouterServicesGenieSoft()`, résout chacune des 32 interfaces (ou 33, selon la vérification du point 1), et vérifie que chaque résolution :
- ne lève aucune exception,
- retourne bien une instance du type `*Local` attendu (`Assert.IsType<ServiceXxxLocal>(resolu)`).

Ce test attrape à la compilation/CI toute incohérence future d'enregistrement (interface enregistrée vers le mauvais type, interface oubliée) — même esprit que le test structurel `Garde.Longueur` déjà recommandé en RAPPORT.md §10.2 pour un problème analogue côté domaine.

Un second test, plus ciblé, vérifie que le pilote fonctionne réellement à travers le conteneur : construire le `ServiceProvider`, l'injecter dans `ConteneurApplication.Initialiser`, puis construire `new EmploiDuTempsViewModel()` (constructeur parameterless) et vérifier qu'aucune exception n'est levée à la construction — preuve que la chaîne complète (registre → conteneur → constructeur parameterless du ViewModel pilote) fonctionne de bout en bout, pas seulement chaque maillon isolément.

## Hors périmètre (explicite)

- **Les 42 écrans non pilotés gardent leur `new ServiceXxxLocal()`/`new ServiceXxx()` en dur.** Migration différée à des lots futurs, un écran à la fois, même méthode que Paramètres cette semaine. Le registre existe et attend ces migrations ; rien ne les force.
- **Les autres dépendances du pilote ne sont pas migrées.** `EmploiDuTempsViewModel`/`CreneauEdtViewModel` ont chacun 3-4 dépendances au total (`IMatiereRepository`, `IEnseignantRepository`, `IClasseRepository`, `IAnneeScolaireRepository`) ; seule `ICreneauEdtRepository` passe par le conteneur dans ce chantier. Les autres restent des `new ServiceXxx()` HTTP directs, exactement comme aujourd'hui — les migrer vers Local (via le conteneur ou non) est un chantier de câblage séparé, pas celui-ci.
- **Aucune bascule Local/HTTP à l'exécution.** Le registre centralise un choix statique déjà fait (le même qu'aujourd'hui, juste à un seul endroit) — ce n'est pas un mécanisme de configuration en ligne/hors ligne dynamique.
- **Aucune coordination immédiate requise avec Sidikou** au-delà d'une convention à une ligne, déjà actée : quand il ajoute une nouvelle interface/implémentation côté Infrastructure, il l'enregistre dans `EnregistrementServices`. Ce chantier ne touche à aucun fichier de son périmètre (Domain/Application/Infrastructure/Client.Data).
- **Pas de durée de vie autre que Singleton envisagée** — les 32 (ou 33) implémentations sont sans état, `Scoped`/`Transient` n'apporteraient aucun bénéfice et ajouteraient de la complexité inutile.
- **Le chantier « Navigation paramétrée entre écrans » (RAPPORT.md §8.3 Phase 4) reste un chantier séparé**, même s'il bénéficiera du même registre — pas traité ici.

## Plan de test

- Test structurel (`EnregistrementServicesTests`) : les 32/33 interfaces résolvent sans exception vers le bon type `*Local`.
- Test d'intégration ciblé : construction du pilote (`EmploiDuTempsViewModel`) via son constructeur parameterless après initialisation du conteneur, sans exception.
- Tests existants d'`EmploiDuTempsViewModel`/`CreneauEdtViewModel` (constructeur DI-testable) : non modifiés, doivent continuer à passer sans changement.
- Suite complète du projet avant fusion (checkpoint de merge, pas à chaque itération — cohérent avec la pratique déjà en place cette semaine).
- Vérification manuelle : lancer l'app Desktop, ouvrir l'écran « Emploi du temps » depuis le sélecteur, confirmer qu'il charge sans exception et affiche des créneaux réels (preuve que la résolution via conteneur fonctionne en conditions réelles, pas seulement en test).
