# Généralisation de GardeDroits aux services locaux — Lot 1 (Finances) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fermer la faille du Point 3.2 de l'audit (`PLAN/RECOMMANDATIONS.md`) pour les 4 services locaux de Finances qui n'appliquent aucune permission avant d'écrire en base SQLite hors-ligne — `ServiceEcheanciersLocal`, `ServiceDepensesLocal`, `ServiceCategoriesDepenseLocal`, `ServiceModesPaiementLocal` — en répliquant le patron déjà éprouvé de `GardeDroits.Exiger` (déjà utilisé par 16 services conformes, ex. `ServiceAnneesScolairesLocal`, `ServiceFilieresLocal`).

**Architecture:** Chaque méthode mutante (Créer/Modifier/Archiver/Annuler) reçoit, en toute première ligne de son corps, un appel `GardeDroits.Exiger(CodesPermission.<Constante>, GardeDroits.MessageRefus("<action>"))`. Si l'utilisateur courant n'a pas la permission, une `DomainException` est levée avant toute ouverture de contexte SQLite — aucune écriture n'a lieu. Les constantes de permission (`CodesPermission.cs`) copient EXACTEMENT les codes `"module.action"` déjà posés côté serveur via `[RequierPermission(...)]` sur les contrôleurs Api correspondants — jamais inventées.

**Tech Stack:** .NET 10, xUnit, EF Core + SQLite (contexte local `GenieSoftLocalDbContext`), patron `GardeDroits`/`SessionUtilisateur` déjà existant.

**Spec:** `PLAN/RECOMMANDATIONS.md`, Point 3.2 (« Matrice des autorisations », §3 « Logique métier LOCALE : ÉCART MAJEUR ») et mécanisme transverse « Archiver / Réactiver » — ce lot ne couvre que les 4 services Finances listés ci-dessus ; les autres services non conformes (Classes, Matières, Stages, CreneauEdt, etc.) et la revalidation serveur au push générique (`PousserChangementsHandler`) font l'objet de lots séparés.

## Global Constraints

- Le garde `GardeDroits.Exiger(code, message)` est TOUJOURS la première instruction du corps de la méthode mutante, avant tout `await using var contexte = ...` — jamais après une ouverture de contexte, pour qu'un refus ne touche jamais la base.
- `GardeDroits.Exiger`/`Autorise` renvoient toujours vrai si `!SessionUtilisateur.EstConnecte` (comportement existant, à ne jamais changer) — un test « sans la permission » doit donc TOUJOURS ouvrir une session avec `SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", [])` (permissions vides), jamais la laisser fermée.
- Le message passe par `GardeDroits.MessageRefus("<verbe à l'infinitif> <complément>")` — jamais un texte écrit à la main en dehors de cet appel (le texte final applique l'élision « de »/« d' » automatiquement).
- Nom des constantes `CodesPermission` : `<Entité><Action>` (ex. `EcheancierModifier`), valeur `"<table>.<action>"` copiée du contrôleur Api correspondant ( `[RequierPermission("...")]` ) — jamais une valeur inventée. Ajoutées dans l'ordre d'apparition des méthodes, avec un commentaire de section au-dessus (même convention que le reste du fichier : `// <Écran/Domaine concerné> : mêmes codes que les [RequierPermission] de XxxController.`).
- Un test `[Fact]` par méthode mutante, nommé `<Methode>_sans_la_permission_est_refuse` (ou équivalent déjà en usage dans le fichier cible), qui : ouvre une session sans la permission, appelle la méthode, vérifie `Assert.Equal(<message exact>, (await Assert.ThrowsAsync<DomainException>(...)).Message)`.
- Après CHAQUE tâche : lancer `/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~<NomDuFichierDeTest>"` puis, une fois toutes les tâches du lot terminées, la suite complète `GenieSoft.Client.Tests` (pas de nouveau test ailleurs cassé) avant de commiter. **Utiliser `/home/sidikou/.dotnet/dotnet`, pas `dotnet` seul** (le `dotnet` du PATH est en .NET 8, le projet cible .NET 10).
- Un commit par tâche, message `fix(securite): <service> applique GardeDroits.<Methode>(s) (Point 3.2, lot 1 Finances)`.

---

### Task 1: Ajouter les 4 constantes manquantes dans `CodesPermission.cs`

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/CodesPermission.cs`
- Test: aucun (fichier de constantes pures, vérifié par la compilation des tâches suivantes)

**Interfaces:**
- Produces: `CodesPermission.EcheancierModifier`, `CodesPermission.DepenseCreer`, `CodesPermission.DepenseAnnuler`, `CodesPermission.CategorieDepenseCreer`, `CodesPermission.CategorieDepenseArchiver`, `CodesPermission.ModePaiementCreer`, `CodesPermission.ModePaiementArchiver` — consommées par les Tasks 2 à 5.
- Note : `CodesPermission.EcheancierCreer = "echeancier.creer"` et `CodesPermission.PaiementCreer = "paiement.creer"` existent déjà (ligne 70-71 actuelle) — ne pas les redéclarer.

- [ ] **Step 1: Lire le fichier actuel pour ancrer l'édition**

Le fichier se termine actuellement (après la section « Notes & bulletins ») par :
```csharp
    public const string SynthesePeriodeGenerer = "synthese_periode.generer";
    public const string BulletinGenerer = "bulletin.generer";
}
```

- [ ] **Step 2: Ajouter les constantes manquantes avant l'accolade finale**

Remplacer le bloc ci-dessus par :
```csharp
    public const string SynthesePeriodeGenerer = "synthese_periode.generer";
    public const string BulletinGenerer = "bulletin.generer";

    // Échéanciers (Finances) : même code que [RequierPermission("echeancier.modifier")] sur EcheanciersController.
    // EcheancierCreer existe déjà plus haut (ligne 71).
    public const string EcheancierModifier = "echeancier.modifier";

    // Dépenses : mêmes codes que les [RequierPermission] de DepensesController.
    public const string DepenseCreer = "depense.creer";
    public const string DepenseAnnuler = "depense.annuler";

    // Catégories de dépense : mêmes codes que les [RequierPermission] de CategoriesDepenseController.
    public const string CategorieDepenseCreer = "categorie_depense.creer";
    public const string CategorieDepenseArchiver = "categorie_depense.archiver";

    // Modes de paiement : mêmes codes que les [RequierPermission] de ModesPaiementController.
    public const string ModePaiementCreer = "mode_paiement.creer";
    public const string ModePaiementArchiver = "mode_paiement.archiver";
}
```

- [ ] **Step 3: Vérifier que le fichier compile seul (pas d'erreur de syntaxe)**

Run: `/home/sidikou/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj --nologo`
Expected: `La génération a réussi.`

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/CodesPermission.cs
git commit -m "feat(securite): ajoute les constantes CodesPermission Echeancier/Depense/CategorieDepense/ModePaiement (Point 3.2, lot 1 Finances)"
```

---

### Task 2: `ServiceEcheanciersLocal` — garde sur Modifier (Créer est déjà couvert par une autre tâche de Kader)

**Note préalable** : `CreerEcheancierAsync` utilise déjà `CodesPermission.EcheancierCreer` ? **Non** — vérifié : seul `ModifierEcheancierAsync` doit être gardé dans cette tâche ; `CreerEcheancierAsync` n'a PAS de garde aujourd'hui malgré l'existence de la constante `EcheancierCreer`. Les deux méthodes sont donc à garder.

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEcheanciersLocal.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceEcheanciersLocalDroitsTests.cs`

**Interfaces:**
- Consumes: `CodesPermission.EcheancierCreer` (existant), `CodesPermission.EcheancierModifier` (Task 1), `GardeDroits.Exiger(string, string)`, `GardeDroits.MessageRefus(string)` (`src/GenieSoft.Client/GenieSoft.Client/Services/GardeDroits.cs`).
- Produces: aucune nouvelle interface publique — comportement additionnel sur `ServiceEcheanciersLocal.CreerEcheancierAsync`/`ModifierEcheancierAsync`.

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceEcheanciersLocalDroitsTests.cs` :
```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceEcheanciersLocalDroitsTests : IDisposable
{
    public ServiceEcheanciersLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceEcheanciersLocal Service = new();

    [Fact]
    public async Task CreerEcheancierAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new CreerEcheancierApiRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 25000m, null);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.CreerEcheancierAsync(requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de créer un échéancier. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ModifierEcheancierAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new ModifierEcheancierApiRequest(25000m, null);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ModifierEcheancierAsync(Guid.NewGuid(), requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de modifier un échéancier. Demandez à un administrateur de le faire.", ex.Message);
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ServiceEcheanciersLocalDroitsTests"`
Expected: FAIL (aucune exception levée, ou exception sur une table introuvable, pas le message de refus attendu).

- [ ] **Step 3: Ajouter le garde dans `ServiceEcheanciersLocal.cs`**

Modifier `CreerEcheancierAsync` (ligne 33) :
```csharp
    public async Task<Guid> CreerEcheancierAsync(CreerEcheancierApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EcheancierCreer, GardeDroits.MessageRefus("créer un échéancier"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
```

Modifier `ModifierEcheancierAsync` (ligne 62) :
```csharp
    public async Task ModifierEcheancierAsync(Guid id, ModifierEcheancierApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EcheancierModifier, GardeDroits.MessageRefus("modifier un échéancier"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
```

- [ ] **Step 4: Lancer le test pour vérifier qu'il passe**

Run: `/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ServiceEcheanciersLocalDroitsTests"`
Expected: PASS (2/2).

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEcheanciersLocal.cs src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceEcheanciersLocalDroitsTests.cs
git commit -m "fix(securite): ServiceEcheanciersLocal applique GardeDroits.Creer/Modifier (Point 3.2, lot 1 Finances)"
```

---

### Task 3: `ServiceDepensesLocal` — garde sur Créer et Annuler

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceDepensesLocal.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceDepensesLocalDroitsTests.cs`

**Interfaces:**
- Consumes: `CodesPermission.DepenseCreer`, `CodesPermission.DepenseAnnuler` (Task 1).

- [ ] **Step 1: Écrire le test qui échoue**

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceDepensesLocalDroitsTests : IDisposable
{
    public ServiceDepensesLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceDepensesLocal Service = new();

    [Fact]
    public async Task CreerDepenseAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new CreerDepenseApiRequest(Guid.NewGuid(), Guid.NewGuid(), 10000m, DateTime.UtcNow, "Fournisseur Test", null, null, null);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.CreerDepenseAsync(requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de créer une dépense. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task AnnulerDepenseAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.AnnulerDepenseAsync(Guid.NewGuid(), "Erreur de saisie", Ct));

        Assert.Equal("Vous n'avez pas le droit d'annuler une dépense. Demandez à un administrateur de le faire.", ex.Message);
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ServiceDepensesLocalDroitsTests"`
Expected: FAIL.

- [ ] **Step 3: Ajouter le garde dans `ServiceDepensesLocal.cs`**

Modifier `CreerDepenseAsync` (ligne 29) :
```csharp
    public async Task<Guid> CreerDepenseAsync(CreerDepenseApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.DepenseCreer, GardeDroits.MessageRefus("créer une dépense"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
```

Modifier `AnnulerDepenseAsync` (ligne 58) :
```csharp
    public async Task AnnulerDepenseAsync(Guid id, string motifAnnulation, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.DepenseAnnuler, GardeDroits.MessageRefus("annuler une dépense"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
```

- [ ] **Step 4: Lancer le test pour vérifier qu'il passe**

Run: `/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ServiceDepensesLocalDroitsTests"`
Expected: PASS (2/2).

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/ServiceDepensesLocal.cs src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceDepensesLocalDroitsTests.cs
git commit -m "fix(securite): ServiceDepensesLocal applique GardeDroits.Creer/Annuler (Point 3.2, lot 1 Finances)"
```

---

### Task 4: `ServiceCategoriesDepenseLocal` — garde sur Créer et Archiver

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceCategoriesDepenseLocal.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceCategoriesDepenseLocalDroitsTests.cs`

**Interfaces:**
- Consumes: `CodesPermission.CategorieDepenseCreer`, `CodesPermission.CategorieDepenseArchiver` (Task 1).

- [ ] **Step 1: Écrire le test qui échoue**

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceCategoriesDepenseLocalDroitsTests : IDisposable
{
    public ServiceCategoriesDepenseLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceCategoriesDepenseLocal Service = new();

    [Fact]
    public async Task CreerCategorieDepenseAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            Service.CreerCategorieDepenseAsync(new CreerCategorieDepenseApiRequest("Fournitures"), Ct));

        Assert.Equal("Vous n'avez pas le droit de créer une catégorie de dépense. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ArchiverCategorieDepenseAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ArchiverCategorieDepenseAsync(Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit d'archiver une catégorie de dépense. Demandez à un administrateur de le faire.", ex.Message);
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ServiceCategoriesDepenseLocalDroitsTests"`
Expected: FAIL.

- [ ] **Step 3: Ajouter le garde dans `ServiceCategoriesDepenseLocal.cs`**

Modifier `CreerCategorieDepenseAsync` (ligne 26) :
```csharp
    public async Task<Guid> CreerCategorieDepenseAsync(CreerCategorieDepenseApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CategorieDepenseCreer, GardeDroits.MessageRefus("créer une catégorie de dépense"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
```

Modifier `ArchiverCategorieDepenseAsync` (ligne 45) :
```csharp
    public async Task ArchiverCategorieDepenseAsync(Guid id, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CategorieDepenseArchiver, GardeDroits.MessageRefus("archiver une catégorie de dépense"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
```

- [ ] **Step 4: Lancer le test pour vérifier qu'il passe**

Run: `/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ServiceCategoriesDepenseLocalDroitsTests"`
Expected: PASS (2/2).

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/ServiceCategoriesDepenseLocal.cs src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceCategoriesDepenseLocalDroitsTests.cs
git commit -m "fix(securite): ServiceCategoriesDepenseLocal applique GardeDroits.Creer/Archiver (Point 3.2, lot 1 Finances)"
```

---

### Task 5: `ServiceModesPaiementLocal` — garde sur Créer et Archiver

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceModesPaiementLocal.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceModesPaiementLocalDroitsTests.cs`

**Interfaces:**
- Consumes: `CodesPermission.ModePaiementCreer`, `CodesPermission.ModePaiementArchiver` (Task 1).

- [ ] **Step 1: Écrire le test qui échoue**

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceModesPaiementLocalDroitsTests : IDisposable
{
    public ServiceModesPaiementLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceModesPaiementLocal Service = new();

    [Fact]
    public async Task CreerModePaiementAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            Service.CreerModePaiementAsync(new CreerModePaiementApiRequest("MOBILE", "Paiement mobile"), Ct));

        Assert.Equal("Vous n'avez pas le droit de créer un mode de paiement. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ArchiverModePaiementAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ArchiverModePaiementAsync(Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit d'archiver un mode de paiement. Demandez à un administrateur de le faire.", ex.Message);
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ServiceModesPaiementLocalDroitsTests"`
Expected: FAIL.

- [ ] **Step 3: Ajouter le garde dans `ServiceModesPaiementLocal.cs`**

Modifier `CreerModePaiementAsync` (ligne 27) :
```csharp
    public async Task<Guid> CreerModePaiementAsync(CreerModePaiementApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.ModePaiementCreer, GardeDroits.MessageRefus("créer un mode de paiement"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
```

Modifier `ArchiverModePaiementAsync` (ligne 46) :
```csharp
    public async Task ArchiverModePaiementAsync(Guid id, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.ModePaiementArchiver, GardeDroits.MessageRefus("archiver un mode de paiement"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
```

- [ ] **Step 4: Lancer le test pour vérifier qu'il passe**

Run: `/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ServiceModesPaiementLocalDroitsTests"`
Expected: PASS (2/2).

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/ServiceModesPaiementLocal.cs src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceModesPaiementLocalDroitsTests.cs
git commit -m "fix(securite): ServiceModesPaiementLocal applique GardeDroits.Creer/Archiver (Point 3.2, lot 1 Finances)"
```

---

### Task 6: Vérification finale du lot + journal

**Files:**
- Modify: `COLLABORATEUR-DEMARRAGE.md` (section 7, journal des commits)

- [ ] **Step 1: Lancer la suite complète du Client**

Run: `/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --nologo`
Expected: 100 % de réussite, aucune régression sur les tests déjà existants (≥ 2063 tests : 2055 + 8 nouveaux de ce lot).

- [ ] **Step 2: Ajouter une entrée au journal des commits (section 7 de `COLLABORATEUR-DEMARRAGE.md`)**

Résumer : les 4 services Finances (Échéanciers, Dépenses, Catégories de dépense, Modes de paiement) appliquent désormais `GardeDroits` sur leurs 8 méthodes mutantes, fermant une partie du Point 3.2 de l'audit (écart « logique métier locale »). Lister les commits de la Task 1 à 5 avec leurs hash réels (obtenus via `git log --oneline -6`).

- [ ] **Step 3: Commit du journal**

```bash
git add COLLABORATEUR-DEMARRAGE.md
git commit -m "docs: journalise le lot 1 (Finances) de la généralisation GardeDroits (Point 3.2)"
```
