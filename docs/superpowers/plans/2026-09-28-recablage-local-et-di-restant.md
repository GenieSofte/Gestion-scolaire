# Recâblage Local + conteneur DI sur les écrans débloqués Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Recâbler sur les repositories `*Local` (et faire passer par `ConteneurApplication`) toutes les dépendances de ViewModels qui sont encore en HTTP direct alors qu'une implémentation Local existe déjà et est déjà enregistrée dans `EnregistrementServices` — inventaire vérifié exhaustivement dans le code, pas deviné.

**Architecture:** Patron mécanique, déjà prouvé sur 5 écrans cette semaine (EDT/Stages/Examens/Paramètres, conteneur DI) : dans le constructeur **parameterless** de chaque ViewModel, remplacer `new ServiceXxx()` (HTTP) par `ConteneurApplication.Fournisseur.GetRequiredService<IXxxRepository>()`. Le constructeur DI-testable (utilisé par les tests avec des fakes) ne change jamais. Chaque fichier est une tâche indépendante ou regroupée par lot cohérent (même domaine), jamais un big-bang sur tout le client à la fois.

**Tech Stack:** Aucune nouveauté — `Microsoft.Extensions.DependencyInjection` et `ConteneurApplication`/`EnregistrementServices` existent déjà (chantier du 2026-09-28, commits `b55a8a5`..`46f8741`).

**Spec:** Aucune — patron déjà établi et documenté (RAPPORT.md §22, §23), aucune décision de conception nouvelle. Ce plan applique un patron mécanique déjà validé, pas une architecture nouvelle.

## Global Constraints

- Seuls les appels dont l'interface a **déjà** une implémentation `*Local` enregistrée dans `src/GenieSoft.Client/GenieSoft.Client/Composition/EnregistrementServices.cs` sont concernés. Toute interface sans Local (ex. `IServiceBulletins`, `IServiceTuteurs`, `IAffectationEnseignantRepository`, `IDocumentEnseignantRepository`, `IDocumentEleveRepository`, `ITypeDocumentRepository`, `IEleveTuteurRepository`, `ICoefficientMatiereRepository`, `IServiceAmorcage`, `IServiceJournalAudit`, `IServiceJournauxConflit`, `IServiceMotifAbsence`, `IServiceSynthesePeriode`) reste inchangée en HTTP — hors périmètre, toujours bloquée sur Sidikou.
- `ServiceAuthentification`/`ServiceAuthLocale` dans `ConnexionViewModel.cs` ne sont PAS concernés — c'est un mécanisme de repli en ligne/hors ligne intentionnel (chantier antérieur), pas un oubli de recâblage. Ne pas y toucher.
- Chaque remplacement suit exactement : `new ServiceXxx()` → `ConteneurApplication.Fournisseur.GetRequiredService<IXxxRepository>()`, dans le constructeur **parameterless uniquement**. Le constructeur DI-testable (avec paramètres d'interface) ne change jamais de signature.
- Nécessite `using GenieSoft.Client.Composition;` et `using Microsoft.Extensions.DependencyInjection;` dans chaque fichier modifié (déjà présents dans certains, ex. `EmploiDuTempsViewModel.cs`, `CreneauEdtViewModel.cs`).
- Aucun test existant ne doit changer de signature ou de comportement — tous utilisent déjà le constructeur DI-testable avec des fakes.
- Ne pas toucher aux fichiers `.axaml`/Views — ce lot ne change aucun comportement observable, uniquement la source de résolution des dépendances.

## Inventaire exact par fichier (vérifié par grep exhaustif le 2026-09-28)

### Task 1: Lot A — Documents & Finances

**`src/GenieSoft.Client/GenieSoft.Client/ViewModels/Documents/RecuViewModel.cs`** — constructeur parameterless actuel :
```csharp
: this(new ServiceRecus(), new ServiceEleves(), new ServiceClasses(), new ServiceInscriptions(),
       new ServicePaiements(), new ServiceModesPaiement(), new ServiceEcheanciers())
```
Toutes les 7 dépendances ont un Local enregistré (`IRecuRepository`, `IEleveRepository`, `IClasseRepository`, `IInscriptionRepository`, `IPaiementRepository`, `IModePaiementRepository`, `IEcheancierRepository`). Remplacer les 7.

**`src/GenieSoft.Client/GenieSoft.Client/ViewModels/Finances/FinancesViewModel.cs`** — 3 dépendances encore HTTP parmi les paramètres du constructeur parameterless : `new ServicePeriodesFrais()` (`IPeriodeFraisRepository`), `new ServiceRecus()` (`IRecuRepository`), `new ServiceTypesFrais()` (`ITypeFraisRepository`). Les autres paramètres du même constructeur sont déjà en Local — ne pas y toucher, ne remplacer que ces 3.

**`src/GenieSoft.Client/GenieSoft.Client/ViewModels/Documents/BulletinViewModel.cs`** — constructeur parameterless actuel :
```csharp
: this(new ServiceBulletins(), new ServiceEleves(), new ServiceClasses(), new ServicePeriodesNotation(), new ServiceAnneesScolaires())
```
4 des 5 ont un Local (`IEleveRepository`, `IClasseRepository`, `IPeriodeNotationRepository`, `IAnneeScolaireRepository`) — remplacer ces 4. `new ServiceBulletins()` (`IBulletinRepository`) n'a **pas** de Local — laisser tel quel.

- [ ] **Step 1: Modifier les 3 fichiers ci-dessus selon l'inventaire exact**

Pour chaque fichier : ajouter les `using` manquants (`GenieSoft.Client.Composition`, `Microsoft.Extensions.DependencyInjection`) si absents, remplacer chaque `new ServiceXxx()` listé ci-dessus par `ConteneurApplication.Fournisseur.GetRequiredService<IXxxRepository>()` (le nom exact de l'interface est déterminé en lisant le paramètre correspondant du constructeur DI-testable juste en dessous — ils sont déjà typés).

- [ ] **Step 2: Compiler et lancer les tests existants de ces 3 écrans**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`
Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~RecuViewModelTests | FullyQualifiedName~FinancesViewModelTests | FullyQualifiedName~BulletinViewModelTests"`
Expected: build propre, tests existants inchangés et verts (ils passent par le constructeur DI-testable, jamais par le conteneur).

- [ ] **Step 3: Ajouter une preuve de bout en bout minimale par écran**

Dans chaque fichier de test existant (`RecuViewModelTests.cs`, `FinancesViewModelTests.cs`, `BulletinViewModelTests.cs`), ajouter UN test `[AvaloniaFact]` (import `Avalonia.Headless.XUnit`) qui construit le ViewModel via son constructeur **parameterless** et vérifie `Assert.NotNull(vm)` — même patron que `PiloteConteneurEmploiDuTempsTests.cs` de la Tâche 3 du chantier précédent. Nommer chaque test `ConstructeurParameterless_resout_via_le_conteneur_sans_exception`.

- [ ] **Step 4: Lancer ces 3 nouveaux tests, vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~RecuViewModelTests | FullyQualifiedName~FinancesViewModelTests | FullyQualifiedName~BulletinViewModelTests"`
Expected: PASS, y compris les 3 nouveaux tests.

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Documents/RecuViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Finances/FinancesViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Documents/BulletinViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/RecuViewModelTests.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/FinancesViewModelTests.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/BulletinViewModelTests.cs
git commit -m "refactor(client): recâble Reçus/Finances/Bulletins sur le conteneur DI (dépendances déjà Local)"
```

---

### Task 2: Lot B — Écrans Fiche (Classes, Enseignants, Matières, Élèves)

**`src/GenieSoft.Client/GenieSoft.Client/ViewModels/Classes/ClassesFicheViewModel.cs`** — 5 dépendances ont un Local : `new ServiceClasses()` (`IClasseRepository`), `new ServiceEleves()` (`IEleveRepository`), `new ServiceEnseignants()` (`IEnseignantRepository`), `new ServiceInscriptions()` (`IInscriptionRepository`), `new ServiceMatieres()` (`IMatiereRepository`). `new ServiceAffectationsEnseignants()` (`IAffectationEnseignantRepository`) n'a pas de Local — laisser tel quel.

**`src/GenieSoft.Client/GenieSoft.Client/ViewModels/Enseignants/EnseignantsFicheViewModel.cs`** — 4 dépendances ont un Local : `new ServiceClasses()`, `new ServiceEnseignants()`, `new ServiceMatieres()`, `new ServiceStatutsEnseignants()` (`IStatutEnseignantRepository`). `new ServiceAffectationsEnseignants()` et `new ServiceDocumentsEnseignant()` (`IDocumentEnseignantRepository`) n'ont pas de Local — laisser tels quels.

**`src/GenieSoft.Client/GenieSoft.Client/ViewModels/Matieres/MatieresFicheViewModel.cs`** — 5 dépendances ont un Local : `new ServiceAnneesScolaires()`, `new ServiceClasses()`, `new ServiceEnseignants()`, `new ServiceMatieres()`, `new ServiceNiveauxClasses()` (`INiveauClasseRepository`). `new ServiceAffectationsEnseignants()` et `new ServiceCoefficientsMatiere()` (`ICoefficientMatiereRepository`) n'ont pas de Local — laisser tels quels.

**`src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesFicheViewModel.cs`** — 4 dépendances ont un Local : `new ServiceClasses()`, `new ServiceEleves()`, `new ServiceInscriptions()`, `new ServiceStatutsEleves()` (`IStatutEleveRepository`). `new ServiceDocumentsEleve()`, `new ServiceElevesTuteurs()`, `new ServiceTuteurs()`, `new ServiceTypesDocument()` n'ont pas de Local — laisser tels quels.

**Écart constaté par rapport au reste du plan** : `ClassesFicheViewModelTests.cs` et `ElevesFicheViewModelTests.cs` **n'existent pas** (vérifié le 2026-09-28, aucune couverture aujourd'hui sur ces 2 ViewModels) — même situation que `EmploiDuTempsViewModelTests.cs` découverte lors du chantier conteneur DI précédent. `EnseignantsFicheViewModelTests.cs` et `MatieresFicheViewModelTests.cs` existent déjà.

- [ ] **Step 1: Modifier les 4 fichiers ci-dessus selon l'inventaire exact** (même méthode que Lot A Step 1)
- [ ] **Step 2: Compiler et lancer les tests existants (2 des 4 fichiers seulement)**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~EnseignantsFicheViewModelTests | FullyQualifiedName~MatieresFicheViewModelTests"`
Expected: PASS, inchangés.

- [ ] **Step 3: Créer `ClassesFicheViewModelTests.cs` et `ElevesFicheViewModelTests.cs`**

Pour chacun, écrire des fakes minimaux (classes privées imbriquées implémentant chaque interface du constructeur DI-testable, patron déjà utilisé dans `ParametresSecuriteViewModelTests.cs`/`EmploiDuTempsViewModelTests.cs` — méthodes non utilisées par le test peuvent lever `NotSupportedException`) et UN test qui construit le ViewModel via son constructeur DI-testable et vérifie qu'il ne lève pas d'exception à la construction (`Assert.NotNull(vm)`). Ce n'est pas une couverture comportementale complète de l'écran (hors périmètre de ce lot de recâblage) — juste un filet de sécurité minimal avant de toucher au constructeur parameterless.

- [ ] **Step 4: Ajouter une preuve de bout en bout minimale par écran** (même patron que Lot A Step 3, un test `[AvaloniaFact]` par fichier de test des 4 écrans)
- [ ] **Step 5: Lancer tous les tests des 4 écrans, vérifier qu'ils passent**
- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Classes/ClassesFicheViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Enseignants/EnseignantsFicheViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Matieres/MatieresFicheViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesFicheViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/ClassesFicheViewModelTests.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/EnseignantsFicheViewModelTests.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/MatieresFicheViewModelTests.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesFicheViewModelTests.cs
git commit -m "refactor(client): recâble les 4 écrans Fiche restants sur le conteneur DI (dépendances déjà Local)"
```

---

### Task 3: Lot C — Emploi du temps (dépendances secondaires du pilote), Examens, Stages, Tableau de bord Enseignant, Statistiques

**`src/GenieSoft.Client/GenieSoft.Client/ViewModels/EmploiDuTemps/EmploiDuTempsViewModel.cs`** — vérifié précisément, deux groupes distincts :
- Constructeur parameterless (ligne 105-107) : `new ServiceMatieres()`, `new ServiceEnseignants()`, `new ServiceClasses()` — les 3 ont un Local, remplacer par résolution via le conteneur (même patron que `ICreneauEdtRepository` juste au-dessus, déjà migré).
- `NouveauCreneauAsync`/`ModifierCreneauAsync` (lignes 267, 268, 280) : chacune construit `new CreneauEdtViewModel(...)` en lui passant `new ServiceAnneesScolaires()` en dernier argument — cette classe n'a **pas** de champ `IAnneeScolaireRepository` propre (elle n'en a jamais eu besoin pour elle-même), donc pas de réutilisation possible comme pour `_serviceCreneaux`/`_serviceMatieres`/`_serviceEnseignants`/`_serviceClasses` (déjà fait). Remplacer directement, aux 3 endroits, `new ServiceAnneesScolaires()` par `ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>()`.

**`src/GenieSoft.Client/GenieSoft.Client/ViewModels/Modals/CreneauEdtViewModel.cs`** — mêmes 4 dépendances secondaires (`new ServiceAnneesScolaires()`, `new ServiceClasses()`, `new ServiceEnseignants()`, `new ServiceMatieres()`), présentes 2 fois (constructeur création et modification) — remplacer aux 2 endroits.

**`src/GenieSoft.Client/GenieSoft.Client/ViewModels/Examens/ExamensViewModel.cs`** — `new ServiceAnneesScolaires()`, `new ServiceClasses()`, `new ServiceEleves()` ont un Local (`ISessionExamenRepository` déjà migré).

**`src/GenieSoft.Client/GenieSoft.Client/ViewModels/Stages/StagesListeViewModel.cs`** — `new ServiceAnneesScolaires()`, `new ServiceClasses()`, `new ServiceEleves()`, `new ServiceEnseignants()`, `new ServiceInscriptions()` ont un Local (`IStageRepository` déjà migré).

**`src/GenieSoft.Client/GenieSoft.Client/ViewModels/TableauDeBordEnseignantViewModel.cs`** — `new ServiceClasses()`, `new ServiceCreneauxEdt()` (`ICreneauEdtRepository`) ont un Local. `new ServiceAffectationsEnseignants()` n'en a pas — laisser tel quel.

**`src/GenieSoft.Client/GenieSoft.Client/ViewModels/Statistiques/StatistiquesViewModel.cs`** — `new ServiceSessionsExamen()` (`ISessionExamenRepository`) a un Local.

- [ ] **Step 1: Modifier les 6 fichiers ci-dessus selon l'inventaire exact** — vérifier au préalable, pour chaque occurrence listée, qu'elle existe bien dans le constructeur parameterless réel du fichier (ce plan a été écrit par lecture directe du code le 2026-09-28, mais toujours relire le fichier avant d'éditer plutôt que de faire confiance aveuglément à cette liste)
- [ ] **Step 2: Compiler et lancer les tests existants**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~EmploiDuTempsViewModelTests | FullyQualifiedName~ExamensViewModelTests | FullyQualifiedName~StagesListeViewModelTests | FullyQualifiedName~TableauDeBordEnseignantViewModelTests | FullyQualifiedName~StatistiquesViewModelTests"`
Expected: PASS, inchangés. (`CreneauEdtViewModel` est couvert par `PiloteConteneurEmploiDuTempsTests` déjà existant.)

- [ ] **Step 3: Étendre `PiloteConteneurEmploiDuTempsTests.cs` et ajouter une preuve par écran restant**

Les 3 tests `[AvaloniaFact]` existants de `PiloteConteneurEmploiDuTempsTests.cs` couvrent déjà la construction parameterless d'`EmploiDuTempsViewModel`/`CreneauEdtViewModel` — ils continuent de prouver que ces 2 écrans se construisent sans exception, y compris avec ces dépendances supplémentaires migrées. Ajouter un test `[AvaloniaFact]` équivalent (`ConstructeurParameterless_resout_via_le_conteneur_sans_exception`) dans les fichiers de test des 4 autres écrans (`ExamensViewModelTests.cs`, `StagesListeViewModelTests.cs`, `TableauDeBordEnseignantViewModelTests.cs`, `StatistiquesViewModelTests.cs` — les créer s'ils n'existent pas, avec ce seul test dans ce cas).

- [ ] **Step 4: Lancer tous les tests concernés, vérifier qu'ils passent**
- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/EmploiDuTemps/EmploiDuTempsViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Modals/CreneauEdtViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Examens/ExamensViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Stages/StagesListeViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/TableauDeBordEnseignantViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Statistiques/StatistiquesViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/PiloteConteneurEmploiDuTempsTests.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/ExamensViewModelTests.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/StagesListeViewModelTests.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/TableauDeBordEnseignantViewModelTests.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/StatistiquesViewModelTests.cs
git commit -m "refactor(client): achève la migration des dépendances secondaires EDT/Examens/Stages/TdB Enseignant/Statistiques sur le conteneur DI"
```

---

### Task 4: Lot D — Première connexion

**`src/GenieSoft.Client/GenieSoft.Client/ViewModels/Auth/PremiereConnexionViewModel.cs`** — `new ServiceUtilisateurs()` a un Local (`IUtilisateurRepository`).

- [ ] **Step 1: Modifier le fichier selon l'inventaire exact**
- [ ] **Step 2: Compiler et lancer les tests existants**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~PremiereConnexionViewModelTests"`

- [ ] **Step 3: Ajouter une preuve de bout en bout minimale** (même patron, `[AvaloniaFact]`)
- [ ] **Step 4: Lancer, vérifier PASS**
- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Auth/PremiereConnexionViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/PremiereConnexionViewModelTests.cs
git commit -m "refactor(client): recâble Première connexion sur le conteneur DI"
```

---

## Documentation finale

- [ ] **Step: Mettre à jour RAPPORT.md** avec une nouvelle section (§24) documentant ce lot : les 15 fichiers touchés, les ~52 appels migrés, la liste des interfaces restant sciemment en HTTP (pas de Local), les résultats de test. Commit séparé :

```bash
git add RAPPORT.md
git commit -m "docs: consigne le recâblage des écrans débloqués sur le conteneur DI (RAPPORT.md §24)"
```

- [ ] **Step: Suite complète, puis push**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests` — tolérer uniquement les flakes déjà documentés (état statique partagé sous parallélisme), reconfirmer par rerun isolé avant de conclure à une régression.

```bash
git push origin integration/fusion-2026-09-22
```
