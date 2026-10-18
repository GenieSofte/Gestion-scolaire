# Généralisation de GardeDroits aux services locaux — Lot 2 (Classes, Matières, Stages) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fermer la faille du Point 3.2 de l'audit pour `ServiceClassesLocal`, `ServiceMatieresLocal`, `ServiceStagesLocal` — aucune des 8 méthodes mutantes de ces 3 services ne vérifie de permission avant d'écrire en base SQLite hors-ligne.

**Architecture:** Identique au lot 1 (`docs/superpowers/plans/2026-10-19-gardedroits-services-locaux-lot1-finances.md`) : `GardeDroits.Exiger(code, message)` en première ligne de chaque méthode mutante, codes `CodesPermission` copiés des `[RequierPermission]` déjà posés côté serveur.

**Tech Stack:** .NET 10, xUnit, EF Core + SQLite.

**Spec:** `PLAN/RECOMMANDATIONS.md`, Point 3.2 et Point 7.5 (Classes n'a aucune commande Archiver — **hors périmètre de ce lot**, traité séparément car il manque l'Application/Api/permission serveur elle-même, pas seulement le garde client).

## Global Constraints

Identiques au lot 1 — voir ce fichier pour le détail complet. Rappel des points clés :
- `GardeDroits.Exiger(...)` = première instruction du corps de la méthode, avant tout `await using var contexte = ...`.
- Test « sans la permission » : `SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", [])` (permissions vides, jamais session fermée).
- Utiliser `/home/sidikou/.dotnet/dotnet`, jamais `dotnet` seul.
- Un commit par tâche.

---

### Task 1: Ajouter les constantes manquantes dans `CodesPermission.cs`

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/CodesPermission.cs`

- [ ] **Step 1: Ajouter les 8 constantes, avant l'accolade finale du fichier**

```csharp
    // Classes : mêmes codes que les [RequierPermission] de ClassesController. Pas d'archiver :
    // aucune commande Archiver/Réactiver n'existe pour Classe à ce jour (Point 7.5 de l'audit,
    // hors périmètre de ce lot — nécessite d'abord une commande Application/Api dédiée).
    public const string ClasseCreer = "classe.creer";
    public const string ClasseModifier = "classe.modifier";

    // Matières : mêmes codes que les [RequierPermission] de MatieresController.
    public const string MatiereCreer = "matiere.creer";
    public const string MatiereModifier = "matiere.modifier";
    public const string MatiereArchiver = "matiere.archiver";

    // Stages : mêmes codes que les [RequierPermission] de StagesController.
    public const string StageCreer = "stage.creer";
    public const string StageModifier = "stage.modifier";
    public const string StageArchiver = "stage.archiver";
}
```

- [ ] **Step 2: Vérifier que le fichier compile**

Run: `/home/sidikou/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj --nologo`
Expected: `La génération a réussi.`

- [ ] **Step 3: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/CodesPermission.cs
git commit -m "feat(securite): ajoute les constantes CodesPermission Classe/Matiere/Stage (Point 3.2, lot 2)"
```

---

### Task 2: `ServiceClassesLocal` — garde sur Créer et Modifier

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceClassesLocal.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceClassesLocalDroitsTests.cs`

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
public class ServiceClassesLocalDroitsTests : IDisposable
{
    public ServiceClassesLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceClassesLocal Service = new();

    [Fact]
    public async Task CreerClasseAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new CreerClasseApiRequest("6ème A", Guid.NewGuid(), Guid.NewGuid(), CycleApi.College, TypeEnseignementApi.General, null, null, null);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.CreerClasseAsync(requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de créer une classe. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ModifierClasseAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new ModifierClasseApiRequest("6ème A", CycleApi.College, 40, null);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ModifierClasseAsync(Guid.NewGuid(), requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de modifier une classe. Demandez à un administrateur de le faire.", ex.Message);
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ServiceClassesLocalDroitsTests"`
Expected: FAIL.

- [ ] **Step 3: Ajouter le garde**

Modifier `CreerClasseAsync` (ligne 28) :
```csharp
    public async Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.ClasseCreer, GardeDroits.MessageRefus("créer une classe"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
```

Modifier `ModifierClasseAsync` (ligne 43) :
```csharp
    public async Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.ClasseModifier, GardeDroits.MessageRefus("modifier une classe"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
```

- [ ] **Step 4: Lancer le test pour vérifier qu'il passe**

Run: `/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ServiceClassesLocalDroitsTests"`
Expected: PASS (2/2).

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/ServiceClassesLocal.cs src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceClassesLocalDroitsTests.cs
git commit -m "fix(securite): ServiceClassesLocal applique GardeDroits.Creer/Modifier (Point 3.2, lot 2)"
```

---

### Task 3: `ServiceMatieresLocal` — garde sur Créer, Modifier et Archiver

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceMatieresLocal.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceMatieresLocalDroitsTests.cs`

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
public class ServiceMatieresLocalDroitsTests : IDisposable
{
    public ServiceMatieresLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceMatieresLocal Service = new();

    [Fact]
    public async Task CreerMatiereAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            Service.CreerMatiereAsync(new CreerMatiereApiRequest("Mathématiques", "MATH"), Ct));

        Assert.Equal("Vous n'avez pas le droit de créer une matière. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ModifierMatiereAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            Service.ModifierMatiereAsync(Guid.NewGuid(), new ModifierMatiereApiRequest("Mathématiques", "MATH"), Ct));

        Assert.Equal("Vous n'avez pas le droit de modifier une matière. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ArchiverMatiereAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ArchiverMatiereAsync(Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit d'archiver une matière. Demandez à un administrateur de le faire.", ex.Message);
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ServiceMatieresLocalDroitsTests"`
Expected: FAIL.

- [ ] **Step 3: Ajouter le garde**

Modifier `CreerMatiereAsync` (ligne 25) :
```csharp
    public async Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.MatiereCreer, GardeDroits.MessageRefus("créer une matière"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
```

Modifier `ModifierMatiereAsync` (ligne 37) :
```csharp
    public async Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.MatiereModifier, GardeDroits.MessageRefus("modifier une matière"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
```

Modifier `ArchiverMatiereAsync` (ligne 48) :
```csharp
    public async Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.MatiereArchiver, GardeDroits.MessageRefus("archiver une matière"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
```

- [ ] **Step 4: Lancer le test pour vérifier qu'il passe**

Run: `/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ServiceMatieresLocalDroitsTests"`
Expected: PASS (3/3).

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/ServiceMatieresLocal.cs src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceMatieresLocalDroitsTests.cs
git commit -m "fix(securite): ServiceMatieresLocal applique GardeDroits.Creer/Modifier/Archiver (Point 3.2, lot 2)"
```

---

### Task 4: `ServiceStagesLocal` — garde sur Créer, Modifier et Archiver

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceStagesLocal.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceStagesLocalDroitsTests.cs`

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
public class ServiceStagesLocalDroitsTests : IDisposable
{
    public ServiceStagesLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceStagesLocal Service = new();

    [Fact]
    public async Task CreerStageAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new CreerStageApiRequest(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Entreprise Test", null, "Thème test",
            Guid.NewGuid(), "Maître de stage", null, null, new DateTime(2026, 1, 5), new DateTime(2026, 2, 5));

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.CreerStageAsync(requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de créer un stage. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ModifierStageAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new ModifierStageApiRequest(
            "Entreprise Test", null, "Thème test", Guid.NewGuid(), "Maître de stage", null, null,
            new DateTime(2026, 1, 5), new DateTime(2026, 2, 5), null, null);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ModifierStageAsync(Guid.NewGuid(), requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de modifier un stage. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ArchiverStageAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ArchiverStageAsync(Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit d'archiver un stage. Demandez à un administrateur de le faire.", ex.Message);
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ServiceStagesLocalDroitsTests"`
Expected: FAIL.

- [ ] **Step 3: Ajouter le garde**

Modifier `CreerStageAsync` (ligne 37) :
```csharp
    public async Task<Guid> CreerStageAsync(CreerStageApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.StageCreer, GardeDroits.MessageRefus("créer un stage"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
```

Modifier `ModifierStageAsync` (ligne 56) :
```csharp
    public async Task ModifierStageAsync(Guid stageId, ModifierStageApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.StageModifier, GardeDroits.MessageRefus("modifier un stage"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
```

Modifier `ArchiverStageAsync` (ligne 75) :
```csharp
    public async Task ArchiverStageAsync(Guid stageId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.StageArchiver, GardeDroits.MessageRefus("archiver un stage"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
```

- [ ] **Step 4: Lancer le test pour vérifier qu'il passe**

Run: `/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ServiceStagesLocalDroitsTests"`
Expected: PASS (3/3).

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/ServiceStagesLocal.cs src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceStagesLocalDroitsTests.cs
git commit -m "fix(securite): ServiceStagesLocal applique GardeDroits.Creer/Modifier/Archiver (Point 3.2, lot 2)"
```

---

### Task 5: Vérification finale du lot + journal

- [ ] **Step 1: Lancer la suite complète du Client**

Run: `/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --nologo`
Expected: 100 % de réussite (≥ 2071 tests : 2063 du lot 1 + 8 nouveaux de ce lot).

- [ ] **Step 2: Mettre à jour `PLAN/PROGRESSION.md` et `COLLABORATEUR-DEMARRAGE.md` (section 7)**

Marquer le lot 2 terminé, lister les hash de commits réels (`git log --oneline -6`).

- [ ] **Step 3: Commit du journal**

```bash
git add PLAN/PROGRESSION.md COLLABORATEUR-DEMARRAGE.md
git commit -m "docs: journalise le lot 2 (Classes/Matieres/Stages) de la généralisation GardeDroits (Point 3.2)"
```
