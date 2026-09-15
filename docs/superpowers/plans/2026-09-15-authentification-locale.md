# Authentification locale (étape 5) — Plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Permettre la connexion hors-ligne d'un utilisateur déjà synchronisé sur ce poste (`ServiceAuthLocale`), en généralisant d'abord le mécanisme de synchronisation offline-first (jusqu'ici limité à `Eleve`) à 5 entités d'authentification supplémentaires via un registre générique.

**Architecture:** Un registre générique (`EntitesSynchronisables` + `IRegistreEntitesSynchronisables`) et une fabrique par réflexion (`FusionChampsHelper.CreerEtAppliquer`/`ExtraireChamps`) remplacent les branches codées en dur `"eleve"` dans `PousserChangementsHandler`, `TirerChangementsHandler` et `MoteurSynchronisation`, permettant de router push/pull/fusion pour n'importe laquelle des 6 tables (`Eleve`, `Utilisateur`, `Role`, `Permission`, `UtilisateurRole`, `RolePermission`) sans code par entité. `ServiceAuthLocale` reproduit ensuite l'algorithme d'`AuthentifierUtilisateurHandler` contre des implémentations locales (SQLite) des mêmes interfaces `Domain.Interfaces`, sans JWT, et `ConnexionViewModel` est rebranché dessus.

**Tech Stack:** .NET 8 (Domain/Application/Infrastructure/Api/Persistence.Commun/Client.Data), .NET 10 (Client/Client.Desktop/Client.Tests), EF Core 8.0.8, PostgreSQL (serveur), SQLite (client), xUnit v2 (tests backend), xUnit v3 (tests Client), Moq, Testcontainers.PostgreSql.

**Spec:** `docs/superpowers/specs/2026-09-15-authentification-locale-design.md`

## Global Constraints

- Nommage français partout dans le code (classes, méthodes, variables, messages d'exception) — cohérent avec l'existant.
- Aucune régression : les 8 écrans HTTP réels de Phase I et la preuve bout-en-bout de synchronisation sur `Eleve` (étapes 1-4) doivent continuer à passer après chaque tâche.
- TDD strict sur toute logique métier/protocole (registre générique, fabrique par réflexion, `ServiceAuthLocale`) — pas sur la transcription visuelle.
- Un commit par tâche, message clair, en français.
- Build/test des projets ciblant **net8.0** (Domain, Application, Infrastructure, Api, Contracts, Persistence.Commun, Client.Data, Client.Data.Tests, et tous les projets sous `tests/`) : la commande `dotnet` nue du PATH (8.0.425) suffit.
- Build/test des projets ciblant **net10.0** (`GenieSoft.Client`, `GenieSoft.Client.Desktop`, `GenieSoft.Client.Tests`) : invoquer explicitement `~/.dotnet/dotnet` (10.0.301) — le `dotnet` du PATH ne peut pas les builder.
- Solution racine : `GenieSoft.slnx`. Les repositories forts typés existants (`IEleveRepository`, `IUtilisateurRepository`, etc.) ne sont jamais remplacés par le registre générique — celui-ci sert exclusivement le protocole de synchronisation.

## Corrections apportées pendant la planification (par rapport à la spec)

La spec a été écrite au niveau conception ; ces quatre points ont été précisés ou corrigés en la traduisant en tâches concrètes, après lecture du code réel :

1. **Clés du registre = `type.Name.ToLowerInvariant()`, pas le nom de table SQL.** `OutboxSaveChangesInterceptor.Enfiler` (client) dérive déjà `NomTable` ainsi : `entree.Entity.GetType().Name.ToLowerInvariant()`. Pour `Eleve` ça vaut "eleve" (coïncidence avec `ToTable("eleve")"), mais pour `UtilisateurRole` ça vaut **"utilisateurrole"** (pas "utilisateur_role", qui est le nom de la colonne SQL, une convention différente). `EntitesSynchronisables` doit dériver ses clés de la même façon que l'Outbox, jamais recopier les noms de table SQL, sous peine de `NotSupportedException` silencieuse dès qu'un `UtilisateurRole`/`RolePermission` serait modifié hors-ligne.
2. **`IRegistreEntitesSynchronisables.ObtenirParIdAsync` ne prend pas d'`etablissementId`.** `Permission` n'a pas du tout de colonne `EtablissementId`, et `Role`/`RolePermission` l'ont nullable (rôles/permissions système, partagés). Filtrer par établissement dans le registre générique casserait ces trois entités. L'isolation multi-tenant reste assurée par `request.EtablissementId` (déjà utilisé pour borner `ChangementServeur`) et par les repositories forts typés existants pour tout le reste de l'application.
3. **Une seule implémentation du registre, partagée serveur/client.** `DbContext.FindAsync(Type, object[], CancellationToken)` et `DbContext.Add(object)` sont des membres de la classe de base `DbContext`, pas de `GenieSoftDbContext`/`GenieSoftLocalDbContext` spécifiquement. `RegistreEntitesSynchronisablesEf` vit donc dans `GenieSoft.Persistence.Commun`, prend un `DbContext` en constructeur, et sert tel quel aux deux — plus simple que deux implémentations séparées.
4. **Extraction des champs sortants rendue générique** (`FusionChampsHelper.ExtraireChamps`) : au lieu d'une liste de champs codée en dur par entité côté `TirerChangementsHandler` (ce que faisait le code `Eleve`-only), les champs à renvoyer sont déterminés dynamiquement par les clés de `entite.ObtenirHorodatagesChamps()` — exactement les champs que `HorodatageChampsInterceptor` a effectivement horodatés. Aucune liste à maintenir par entité, y compris pour les futures entités de l'étape 6.
5. **`ServiceAuthLocale` ne référence pas `GenieSoft.Application`.** Il ne peut pas appeler `AuthentifierUtilisateurHandler.Handle` (qui vit dans Application et lève des exceptions Application). Il réimplémente la même logique de branchement directement contre les interfaces `Domain.Interfaces`, et lève `ConnexionEchoueeException` (déjà définie dans `GenieSoft.Client.Services`) avec les mêmes messages que les exceptions Application équivalentes.
6. **Emplacement des classes `Local*` : `GenieSoft.Client.Data`, pas `GenieSoft.Client.Data` pour `ServiceAuthLocale` lui-même.** `IServiceAuthentification` vit dans `GenieSoft.Client.Client` (projet Avalonia, net10.0) ; `GenieSoft.Client.Data` (net8.0) ne doit pas dépendre de lui (mauvais sens de dépendance). Les 6 implémentations locales (`LocalUtilisateurRepository`, etc.) vivent dans `GenieSoft.Client.Data`, miroir exact de `GenieSoft.Infrastructure/Persistence/Repositories`. `ServiceAuthLocale` lui-même vit dans `GenieSoft.Client.Client/Services`, à côté de `ServiceAuthentification`, et `GenieSoft.Client.Client.csproj` gagne une référence de projet vers `GenieSoft.Client.Data.csproj`.
7. **La preuve "poste déjà synchronisé, puis authentification hors-ligne" se scinde en deux tests**, à cause d'une frontière réelle de TargetFramework : `GenieSoft.Client.Data.Tests` (net8.0, où vit la preuve de synchronisation avec Postgres réel via Testcontainers) ne peut pas référencer `GenieSoft.Client.Client` (net10.0, où vit `ServiceAuthLocale`) — un projet net8.0 ne peut pas référencer un projet ciblant un TFM supérieur. Tâche 13 étend donc `SynchronisationBoutEnBoutTests.cs` avec un 2e `[Fact]` prouvant qu'un `Utilisateur` créé côté serveur arrive sur un poste après synchronisation et que son hash de mot de passe reste vérifiable localement (via `LocalPasswordHasher`) ; Tâche 12 teste `ServiceAuthLocale` lui-même (verrouillage, compte inactif, mauvais mot de passe, succès) dans `GenieSoft.Client.Tests` (net10.0) contre une base locale peuplée directement, sans passer par le moteur de synchronisation.

---

### Task 1: Déplacer IPasswordHasher et IDateTimeProvider vers GenieSoft.Domain.Interfaces

**Files:**
- Move: `src/GenieSoft.Application/Common/Interfaces/IPasswordHasher.cs` → `src/GenieSoft.Domain/Interfaces/IPasswordHasher.cs`
- Move: `src/GenieSoft.Application/Common/Interfaces/IDateTimeProvider.cs` → `src/GenieSoft.Domain/Interfaces/IDateTimeProvider.cs`
- Modify: `src/GenieSoft.Infrastructure/Security/PasswordHasher.cs`
- Modify: `src/GenieSoft.Infrastructure/Common/SystemDateTimeProvider.cs`
- Modify (remove now-unused `using GenieSoft.Application.Common.Interfaces;`, each file already has `using GenieSoft.Domain.Interfaces;`):
  - `src/GenieSoft.Application/Amorcage/Commands/AmorcerEtablissement/AmorcerEtablissementHandler.cs`
  - `src/GenieSoft.Application/CreneauxEdt/Commands/ModifierCreneau/ModifierCreneauHandler.cs`
  - `src/GenieSoft.Application/Eleves/Commands/ChangerStatutEleve/ChangerStatutEleveHandler.cs`
  - `src/GenieSoft.Application/EtablissementCycles/Commands/ActiverCycle/ActiverCycleHandler.cs`
  - `src/GenieSoft.Application/Evaluations/Commands/SoumettreEvaluation/SoumettreEvaluationHandler.cs`
  - `src/GenieSoft.Application/Evaluations/Commands/ValiderEvaluation/ValiderEvaluationHandler.cs`
  - `src/GenieSoft.Application/Notes/Commands/ModifierNote/ModifierNoteHandler.cs`
  - `src/GenieSoft.Application/Presences/Commands/JustifierPresence/JustifierPresenceHandler.cs`
  - `src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/PousserChangementsHandler.cs`
  - `src/GenieSoft.Application/Utilisateurs/Commands/CreerUtilisateur/CreerUtilisateurHandler.cs`
  - `tests/GenieSoft.Application.Tests/Amorcage/AmorcerEtablissementHandlerTests.cs`
  - `tests/GenieSoft.Application.Tests/CreneauxEdt/ModifierCreneauHandlerTests.cs`
  - `tests/GenieSoft.Application.Tests/Eleves/ChangerStatutEleveHandlerTests.cs`
  - `tests/GenieSoft.Application.Tests/EtablissementCycles/ActiverCycleHandlerTests.cs`
  - `tests/GenieSoft.Application.Tests/Evaluations/SoumettreEvaluationHandlerTests.cs`
  - `tests/GenieSoft.Application.Tests/Evaluations/ValiderEvaluationHandlerTests.cs`
  - `tests/GenieSoft.Application.Tests/Notes/ModifierNoteHandlerTests.cs`
  - `tests/GenieSoft.Application.Tests/Presences/JustifierPresenceHandlerTests.cs`
  - `tests/GenieSoft.Application.Tests/Synchronisation/PousserChangementsHandlerTests.cs`
  - `tests/GenieSoft.Application.Tests/Utilisateurs/CreerUtilisateurHandlerTests.cs`
- Do NOT modify the `using GenieSoft.Application.Common.Interfaces;` line in (they also use `IJwtTokenGenerator`/`ICurrentUserService`, which stay in Application):
  - `src/GenieSoft.Application/Utilisateurs/Commands/AuthentifierUtilisateur/AuthentifierUtilisateurHandler.cs`
  - `tests/GenieSoft.Application.Tests/Utilisateurs/AuthentifierUtilisateurHandlerTests.cs`
- Modify: `src/GenieSoft.Infrastructure/DependencyInjection.cs` (no change needed to the `using`s — it already has both `GenieSoft.Application.Common.Interfaces` and `GenieSoft.Domain.Interfaces`; verify it still compiles).

**Interfaces:**
- Produces: `GenieSoft.Domain.Interfaces.IPasswordHasher` (`string Hacher(string)`, `bool Verifier(string, string)`), `GenieSoft.Domain.Interfaces.IDateTimeProvider` (`DateTime Maintenant { get; }`) — used by every later task that touches `ServiceAuthLocale` or its local implementations.

This is a pure mechanical move with no behavior change — there is no new test to write, only "nothing broke." Skip the usual red/green TDD steps below and instead verify via full build + full test run.

- [ ] **Step 1: Move and retarget the two interface files**

Create `src/GenieSoft.Domain/Interfaces/IPasswordHasher.cs`:
```csharp
namespace GenieSoft.Domain.Interfaces;

public interface IPasswordHasher
{
    string Hacher(string motDePasseClair);
    bool Verifier(string motDePasseClair, string hash);
}
```

Create `src/GenieSoft.Domain/Interfaces/IDateTimeProvider.cs`:
```csharp
namespace GenieSoft.Domain.Interfaces;

public interface IDateTimeProvider
{
    DateTime Maintenant { get; }
}
```

Delete the two original files:
```bash
rm src/GenieSoft.Application/Common/Interfaces/IPasswordHasher.cs
rm src/GenieSoft.Application/Common/Interfaces/IDateTimeProvider.cs
```

- [ ] **Step 2: Update the two implementations' namespace usage**

In `src/GenieSoft.Infrastructure/Security/PasswordHasher.cs`, change:
```csharp
using GenieSoft.Application.Common.Interfaces;
```
to:
```csharp
using GenieSoft.Domain.Interfaces;
```
(the rest of the file — `using GenieSoft.Domain.Entities;`, class body — is unchanged).

In `src/GenieSoft.Infrastructure/Common/SystemDateTimeProvider.cs`, change the same `using` line the same way. File becomes:
```csharp
using GenieSoft.Domain.Interfaces;

namespace GenieSoft.Infrastructure.Common;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime Maintenant => DateTime.UtcNow;
}
```

- [ ] **Step 3: Remove the now-unused using line from the 20 consumer files**

For each of the 20 files listed under "Modify (remove now-unused using...)" above, delete the single line `using GenieSoft.Application.Common.Interfaces;`. Every one of these files already has `using GenieSoft.Domain.Interfaces;`, so `IPasswordHasher`/`IDateTimeProvider` keep resolving with no further change. Do NOT touch `AuthentifierUtilisateurHandler.cs` or `AuthentifierUtilisateurHandlerTests.cs` — they still need that using line for `IJwtTokenGenerator`.

- [ ] **Step 4: Build everything and run the full backend test suite**

Run: `dotnet build GenieSoft.slnx`
Expected: builds cleanly, no errors (an unused-using warning, if any, is not an error here).

Run: `dotnet test tests/GenieSoft.Domain.Tests tests/GenieSoft.Application.Tests tests/GenieSoft.Infrastructure.Tests tests/GenieSoft.Api.Tests`
Expected: all pass, same counts as before this task (this is a pure move — no test should newly fail or newly pass).

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "refactor: déplace IPasswordHasher et IDateTimeProvider vers GenieSoft.Domain.Interfaces

Le client doit pouvoir réutiliser ces deux interfaces sans référencer
GenieSoft.Application (MediatR, CQRS) — étape préalable à ServiceAuthLocale."
```

---

### Task 2: Corriger SessionUtilisateur.EstConnecte et rendre Jeton optionnel

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/SessionUtilisateur.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceAuthentification.cs` (no behavior change needed — `Ouvrir` becomes nullable-`jeton` but this call site already passes a non-null token)
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/SessionUtilisateurTests.cs` (new file)

**Interfaces:**
- Consumes: nothing new.
- Produces: `SessionUtilisateur.Ouvrir(string? jeton, Guid utilisateurId, string nomComplet, IReadOnlyList<string> permissions)` and `SessionUtilisateur.EstConnecte` based on `UtilisateurId is not null` — used by `ServiceAuthLocale` in Task 10.

- [ ] **Step 1: Write the failing test**

Create `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/SessionUtilisateurTests.cs`:
```csharp
using GenieSoft.Client.Services;

namespace GenieSoft.Client.Tests.Services;

public class SessionUtilisateurTests
{
    [Fact]
    public void EstConnecte_est_vrai_apres_lecture_ouverte_sans_jeton()
    {
        SessionUtilisateur.Fermer();

        SessionUtilisateur.Ouvrir(jeton: null, Guid.NewGuid(), "Test Local", ["eleve.consulter"]);

        try
        {
            Assert.True(SessionUtilisateur.EstConnecte);
            Assert.Null(SessionUtilisateur.Jeton);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void EstConnecte_est_faux_apres_fermeture()
    {
        SessionUtilisateur.Ouvrir("un-jeton", Guid.NewGuid(), "Test", []);
        SessionUtilisateur.Fermer();

        Assert.False(SessionUtilisateur.EstConnecte);
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter SessionUtilisateurTests`
Expected: FAIL to compile — `Ouvrir` does not accept `jeton: null` (parameter type is `string`, not `string?`).

- [ ] **Step 3: Make the fix**

In `src/GenieSoft.Client/GenieSoft.Client/Services/SessionUtilisateur.cs`, change:
```csharp
public static bool EstConnecte => Jeton is not null;
```
to:
```csharp
public static bool EstConnecte => UtilisateurId is not null;
```
and change:
```csharp
public static void Ouvrir(string jeton, Guid utilisateurId, string nomComplet, IReadOnlyList<string> permissions)
```
to:
```csharp
public static void Ouvrir(string? jeton, Guid utilisateurId, string nomComplet, IReadOnlyList<string> permissions)
```
(the body is unchanged — `Jeton = jeton;` already assigns whatever was passed).

- [ ] **Step 4: Run test to verify it passes**

Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter SessionUtilisateurTests`
Expected: PASS, 2/2.

- [ ] **Step 5: Full Client.Tests run to check for regressions**

Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: all pass.

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/SessionUtilisateur.cs src/GenieSoft.Client/GenieSoft.Client.Tests/Services/SessionUtilisateurTests.cs
git commit -m "fix(client): SessionUtilisateur.EstConnecte ne dépend plus du jeton JWT

Une session locale (ServiceAuthLocale, à venir) n'a pas de jeton — seule
la présence d'un UtilisateurId doit déterminer l'état connecté."
```

---

### Task 3: EntitesSynchronisables, IRegistreEntitesSynchronisables, FusionChampsHelper.CreerEtAppliquer/ExtraireChamps

**Files:**
- Create: `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs`
- Create: `src/GenieSoft.Domain/Interfaces/IRegistreEntitesSynchronisables.cs` — note: lives in `Domain.Interfaces` (not `Domain.Common` as the spec first suggested) to be consistent with every other repository-shaped abstraction in this codebase (`IEleveRepository`, `IUnitOfWork`, etc. all live in `Domain.Interfaces`).
- Modify: `src/GenieSoft.Domain/Common/FusionChampsHelper.cs` (add `CreerEtAppliquer` and `ExtraireChamps`)
- Test: `tests/GenieSoft.Domain.Tests/Common/EntitesSynchronisablesTests.cs` (new)
- Test: `tests/GenieSoft.Domain.Tests/Common/FusionChampsHelperTests.cs` (add cases)

**Interfaces:**
- Consumes: `GenieSoft.Domain.Entities.{Eleve,Utilisateur,Role,Permission,UtilisateurRole,RolePermission}`, `GenieSoft.Domain.Common.EntiteBase`.
- Produces:
  - `EntitesSynchronisables.ObtenirType(string nomTable) : Type?`
  - `IRegistreEntitesSynchronisables.ObtenirParIdAsync(string nomTable, Guid id, CancellationToken ct) : Task<EntiteBase?>`
  - `IRegistreEntitesSynchronisables.Ajouter(EntiteBase entite) : void`
  - `FusionChampsHelper.CreerEtAppliquer(Type typeEntite, Guid id, IReadOnlyDictionary<string, JsonElement> champs, IReadOnlyDictionary<string, DateTime> horodatages) : EntiteBase`
  - `FusionChampsHelper.ExtraireChamps(EntiteBase entite, IEnumerable<string> nomsChamps) : Dictionary<string, JsonElement>`
  These four are consumed by Tasks 4, 7 and 8.

- [ ] **Step 1: Write the failing tests**

Create `tests/GenieSoft.Domain.Tests/Common/EntitesSynchronisablesTests.cs`:
```csharp
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Domain.Tests.Common;

public class EntitesSynchronisablesTests
{
    [Theory]
    [InlineData("eleve", typeof(Eleve))]
    [InlineData("utilisateur", typeof(Utilisateur))]
    [InlineData("role", typeof(Role))]
    [InlineData("permission", typeof(Permission))]
    [InlineData("utilisateurrole", typeof(UtilisateurRole))]
    [InlineData("rolepermission", typeof(RolePermission))]
    public void ObtenirType_retrouve_le_type_a_partir_du_nom_derive_par_l_outbox(string nomTable, Type typeAttendu)
    {
        Assert.Equal(typeAttendu, EntitesSynchronisables.ObtenirType(nomTable));
    }

    [Fact]
    public void ObtenirType_retourne_null_pour_une_table_non_synchronisable()
    {
        Assert.Null(EntitesSynchronisables.ObtenirType("classe"));
    }
}
```

Append to `tests/GenieSoft.Domain.Tests/Common/FusionChampsHelperTests.cs` (inside the existing `FusionChampsHelperTests` class, before the final closing brace):
```csharp

    [Fact]
    public void CreerEtAppliquer_construit_une_entite_avec_l_id_fourni_et_les_champs_appliques()
    {
        var id = Guid.NewGuid();
        var champs = new Dictionary<string, JsonElement>
        {
            ["Nom"] = VersJsonElement("Nouveau"),
            ["Quantite"] = VersJsonElement(7),
        };
        var horodatages = new Dictionary<string, DateTime>
        {
            ["Nom"] = DateTime.UtcNow,
            ["Quantite"] = DateTime.UtcNow,
        };

        var entite = (EntiteDeTest)FusionChampsHelper.CreerEtAppliquer(typeof(EntiteDeTest), id, champs, horodatages);

        Assert.Equal(id, entite.Id);
        Assert.Equal("Nouveau", entite.Nom);
        Assert.Equal(7, entite.Quantite);
    }

    [Fact]
    public void ExtraireChamps_ne_retourne_que_les_noms_de_champs_demandes()
    {
        var entite = new EntiteDeTest("Valeur", 3);

        var champs = FusionChampsHelper.ExtraireChamps(entite, ["Nom"]);

        Assert.Single(champs);
        Assert.Equal("Valeur", champs["Nom"].Deserialize<string>());
    }
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test tests/GenieSoft.Domain.Tests --filter "EntitesSynchronisablesTests|FusionChampsHelperTests"`
Expected: FAIL to compile — `EntitesSynchronisables`, `CreerEtAppliquer`, `ExtraireChamps` don't exist yet.

- [ ] **Step 3: Implement**

Create `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs`:
```csharp
using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Common;

/// <summary>
/// Seule source de vérité "quelle table est synchronisable, et vers quel
/// type CLR" — utilisée par PousserChangementsHandler, TirerChangementsHandler
/// et MoteurSynchronisation pour router génériquement, sans branche par
/// entité. Les clés sont dérivées de Type.Name.ToLowerInvariant() — EXACTEMENT
/// comme OutboxSaveChangesInterceptor.Enfiler dérive ChangementSortant.NomTable
/// (donc "utilisateurrole", pas "utilisateur_role" qui est un nom de colonne
/// SQL, une convention différente).
/// </summary>
public static class EntitesSynchronisables
{
    private static readonly Type[] Types =
    [
        typeof(Eleve),
        typeof(Utilisateur),
        typeof(Role),
        typeof(Permission),
        typeof(UtilisateurRole),
        typeof(RolePermission),
    ];

    private static readonly Dictionary<string, Type> ParNomTable =
        Types.ToDictionary(t => t.Name.ToLowerInvariant());

    public static Type? ObtenirType(string nomTable) => ParNomTable.GetValueOrDefault(nomTable);
}
```

Create `src/GenieSoft.Domain/Interfaces/IRegistreEntitesSynchronisables.cs`:
```csharp
using GenieSoft.Domain.Common;

namespace GenieSoft.Domain.Interfaces;

/// <summary>
/// Accès générique aux entités synchronisables (voir EntitesSynchronisables),
/// au seul usage du protocole de synchronisation — jamais un remplacement
/// des repositories forts typés (IEleveRepository, IUtilisateurRepository,
/// etc.), qui restent la voie normale pour le reste de l'application.
/// </summary>
public interface IRegistreEntitesSynchronisables
{
    Task<EntiteBase?> ObtenirParIdAsync(string nomTable, Guid id, CancellationToken ct);
    void Ajouter(EntiteBase entite);
}
```

In `src/GenieSoft.Domain/Common/FusionChampsHelper.cs`, add (inside the `FusionChampsHelper` class, after `AppliquerChangement`):
```csharp

    /// <summary>
    /// Reconstruit une entité reçue par synchronisation en passant par son
    /// constructeur privé sans paramètre (convention EF de matérialisation,
    /// respectée par toutes les entités de EntitesSynchronisables), puis lui
    /// applique les champs entrants via AppliquerChangement — une entité
    /// neuve a HorodatagesChamps = "{}", donc chaque champ entrant y est vu
    /// comme jamais vu localement et appliqué : création et modification
    /// deviennent le même chemin de code, générique pour toute entité.
    /// </summary>
    public static EntiteBase CreerEtAppliquer(
        Type typeEntite,
        Guid id,
        IReadOnlyDictionary<string, JsonElement> champs,
        IReadOnlyDictionary<string, DateTime> horodatages)
    {
        var entite = (EntiteBase)Activator.CreateInstance(typeEntite, nonPublic: true)!;
        typeof(EntiteBase).GetProperty(nameof(EntiteBase.Id))!.SetValue(entite, id);
        AppliquerChangement(entite, champs, horodatages);
        return entite;
    }

    /// <summary>
    /// Contrepartie générique côté pull : extrait uniquement les champs
    /// nommés (typiquement entite.ObtenirHorodatagesChamps().Keys — les
    /// champs qu'HorodatageChampsInterceptor a effectivement horodatés),
    /// sans liste de champs à maintenir par entité.
    /// </summary>
    public static Dictionary<string, JsonElement> ExtraireChamps(EntiteBase entite, IEnumerable<string> nomsChamps)
    {
        var type = entite.GetType();
        var champs = new Dictionary<string, JsonElement>();

        foreach (var nom in nomsChamps)
        {
            var proprieteInfo = type.GetProperty(nom, BindingFlags.Public | BindingFlags.Instance);
            if (proprieteInfo is null)
            {
                continue;
            }

            champs[nom] = JsonSerializer.SerializeToElement(proprieteInfo.GetValue(entite), proprieteInfo.PropertyType);
        }

        return champs;
    }
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test tests/GenieSoft.Domain.Tests`
Expected: all pass, including the new `EntitesSynchronisablesTests` and the 2 new `FusionChampsHelperTests` cases.

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Domain tests/GenieSoft.Domain.Tests
git commit -m "feat(domain): ajoute le registre générique d'entités synchronisables

EntitesSynchronisables + IRegistreEntitesSynchronisables +
FusionChampsHelper.CreerEtAppliquer/ExtraireChamps généralisent le
mécanisme de synchronisation au-delà d'Eleve, sans code par entité."
```

---

### Task 4: RegistreEntitesSynchronisablesEf (implémentation partagée serveur/client)

**Files:**
- Create: `src/GenieSoft.Persistence.Commun/RegistreEntitesSynchronisablesEf.cs`
- Modify: `src/GenieSoft.Infrastructure/DependencyInjection.cs` (enregistrer le service)
- Test: `tests/GenieSoft.Infrastructure.Tests/RegistreEntitesSynchronisablesEfTests.cs` (new) — vérifie contre le `GenieSoftDbContext` réel de test (même patron que les autres tests d'Infrastructure : chercher un `GenieSoftApiFactory`/fixture existante pour la base Postgres de test, ou une base en mémoire si le projet en a une pour ce niveau).

**Interfaces:**
- Consumes: `GenieSoft.Domain.Common.EntitesSynchronisables`, `GenieSoft.Domain.Interfaces.IRegistreEntitesSynchronisables`, `GenieSoft.Domain.Common.EntiteBase`.
- Produces: `RegistreEntitesSynchronisablesEf(DbContext contexte)` — consumed by Task 5's DI wiring and directly (via `new`) by `MoteurSynchronisation` in Task 8.

`tests/GenieSoft.Infrastructure.Tests` already has a shared `PostgreSqlFixture` (used via `[Collection("PostgreSql")]`, exposing `CreerContexte()` which returns a real `GenieSoftDbContext` against an ephemeral Postgres) — every `Ef*RepositoryTests.cs` file uses it (see `EfGabaritBulletinRepositoryTests.cs` for the exact shape). Use the same fixture here, do not invent a new one. Note this test project uses xUnit v2 conventions (no `TestContext.Current.CancellationToken` — pass `CancellationToken.None` or omit the parameter where the method has a default).

- [ ] **Step 1: Write the failing test**

Create `tests/GenieSoft.Infrastructure.Tests/RegistreEntitesSynchronisablesEfTests.cs`:
```csharp
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Persistence.Commun;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class RegistreEntitesSynchronisablesEfTests
{
    private readonly PostgreSqlFixture _fixture;

    public RegistreEntitesSynchronisablesEfTests(PostgreSqlFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task ObtenirParIdAsync_retrouve_une_entite_ajoutee_par_le_registre()
    {
        await using var contexteEcriture = _fixture.CreerContexte();
        var registre = new RegistreEntitesSynchronisablesEf(contexteEcriture);
        var role = new Role("TEST_ROLE", "Rôle de test", systeme: false, Guid.NewGuid());

        registre.Ajouter(role);
        await contexteEcriture.SaveChangesAsync();

        await using var contexteLecture = _fixture.CreerContexte();
        var registreLecture = new RegistreEntitesSynchronisablesEf(contexteLecture);
        var retrouve = await registreLecture.ObtenirParIdAsync("role", role.Id, CancellationToken.None);

        Assert.NotNull(retrouve);
        Assert.IsType<Role>(retrouve);
        Assert.Equal(role.Id, retrouve!.Id);
    }

    [Fact]
    public async Task ObtenirParIdAsync_retourne_null_si_absent()
    {
        await using var contexte = _fixture.CreerContexte();
        var registre = new RegistreEntitesSynchronisablesEf(contexte);

        var retrouve = await registre.ObtenirParIdAsync("role", Guid.NewGuid(), CancellationToken.None);

        Assert.Null(retrouve);
    }
}
```
(Reading a just-added entity back through a *second* fresh context in the first test avoids a false pass from EF's first-level change-tracker cache returning the in-memory instance rather than actually round-tripping through the database — match this two-context pattern if `EfGabaritBulletinRepositoryTests.cs` does the same for its write/read cases; otherwise follow whatever that file does exactly.)

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GenieSoft.Infrastructure.Tests --filter RegistreEntitesSynchronisablesEfTests`
Expected: FAIL to compile — `RegistreEntitesSynchronisablesEf` doesn't exist yet.

- [ ] **Step 3: Implement**

Create `src/GenieSoft.Persistence.Commun/RegistreEntitesSynchronisablesEf.cs`:
```csharp
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Persistence.Commun;

/// <summary>
/// Implémentation UNIQUE d'IRegistreEntitesSynchronisables, partagée entre
/// GenieSoftDbContext (serveur) et GenieSoftLocalDbContext (client) : les
/// deux membres utilisés ici (DbContext.FindAsync(Type,...) et
/// DbContext.Add(object)) sont définis sur la classe de base DbContext, pas
/// sur les DbContext concrets — aucune raison de dupliquer.
/// </summary>
public sealed class RegistreEntitesSynchronisablesEf : IRegistreEntitesSynchronisables
{
    private readonly DbContext _contexte;

    public RegistreEntitesSynchronisablesEf(DbContext contexte) => _contexte = contexte;

    public async Task<EntiteBase?> ObtenirParIdAsync(string nomTable, Guid id, CancellationToken ct)
    {
        var type = EntitesSynchronisables.ObtenirType(nomTable)
            ?? throw new NotSupportedException($"Table '{nomTable}' non synchronisable.");

        return (EntiteBase?)await _contexte.FindAsync(type, [id], ct);
    }

    public void Ajouter(EntiteBase entite) => _contexte.Add(entite);
}
```

In `src/GenieSoft.Infrastructure/DependencyInjection.cs`, add the using and the registration. Add near the top:
```csharp
using GenieSoft.Domain.Common;
```
(if not already present via a wildcard — check, `GenieSoft.Domain.Interfaces` is already imported but `IRegistreEntitesSynchronisables` itself lives there too, so no new using is actually needed for the interface; only `GenieSoft.Persistence.Commun` needs to be resolvable for `RegistreEntitesSynchronisablesEf`, which is already imported via `GenieSoft.Persistence.Commun.HorodatageChampsInterceptor` usage a few lines below — add `using GenieSoft.Persistence.Commun;` at the top instead, and simplify the existing inline `new GenieSoft.Persistence.Commun.HorodatageChampsInterceptor()` reference to just `new HorodatageChampsInterceptor()`).

Add this line among the other `services.AddScoped<I...Repository, Ef...Repository>()` calls (right after the `IChangementServeurRepository` line):
```csharp
services.AddScoped<IRegistreEntitesSynchronisables>(sp => new RegistreEntitesSynchronisablesEf(sp.GetRequiredService<GenieSoftDbContext>()));
```

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GenieSoft.Infrastructure.Tests --filter RegistreEntitesSynchronisablesEfTests`
Expected: PASS, 2/2.

- [ ] **Step 5: Full Infrastructure + Api test run**

Run: `dotnet test tests/GenieSoft.Infrastructure.Tests tests/GenieSoft.Api.Tests`
Expected: all pass (the `HorodatageChampsInterceptor` simplification in Step 3 must not change behavior).

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Persistence.Commun src/GenieSoft.Infrastructure/DependencyInjection.cs tests/GenieSoft.Infrastructure.Tests
git commit -m "feat(infrastructure): implémente IRegistreEntitesSynchronisables (RegistreEntitesSynchronisablesEf)

Une seule implémentation, partagée serveur/client via la classe de base
DbContext — enregistrée pour GenieSoftDbContext côté serveur."
```

---

### Task 5: Migration serveur GeneraliserSynchronisationAuthentification

**Files:**
- Move: `src/GenieSoft.Infrastructure/Persistence/Configurations/UtilisateurConfiguration.cs` → `src/GenieSoft.Persistence.Commun/Configurations/UtilisateurConfiguration.cs` (namespace → `GenieSoft.Persistence.Commun.Configurations`)
- Move: `src/GenieSoft.Infrastructure/Persistence/Configurations/RoleConfiguration.cs` → `src/GenieSoft.Persistence.Commun/Configurations/RoleConfiguration.cs`
- Move: `src/GenieSoft.Infrastructure/Persistence/Configurations/PermissionConfiguration.cs` → `src/GenieSoft.Persistence.Commun/Configurations/PermissionConfiguration.cs`
- Move: `src/GenieSoft.Infrastructure/Persistence/Configurations/UtilisateurRoleConfiguration.cs` → `src/GenieSoft.Persistence.Commun/Configurations/UtilisateurRoleConfiguration.cs`
- Move: `src/GenieSoft.Infrastructure/Persistence/Configurations/RolePermissionConfiguration.cs` → `src/GenieSoft.Persistence.Commun/Configurations/RolePermissionConfiguration.cs`
- Modify: `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs` (retirer ces 5 types de la boucle d'ignore)
- Create (generated): `src/GenieSoft.Infrastructure/Persistence/Migrations/<horodatage>_GeneraliserSynchronisationAuthentification.cs` (+ `.Designer.cs`, + update to `GenieSoftDbContextModelSnapshot.cs`)

**Interfaces:**
- Consumes: `ConfigurationEntiteBaseExtensions.ConfigurerColonnesSynchronisation<TEntite>()` (already exists in `Persistence.Commun`).
- Produces: `utilisateur`/`role`/`permission`/`utilisateur_role`/`role_permission` gain the 4 sync columns, mapped and queryable through `GenieSoftDbContext` — consumed by Task 6 (local DbContext mirrors these same 5 configurations) and Task 13 (sync proof).

There is no unit to TDD here — this is schema/config work. Verify via the existing Infrastructure/Api test suites (which already migrate a real ephemeral Postgres via Testcontainers) instead of writing new tests.

- [ ] **Step 1: Move the 5 configuration files and change their namespace**

For each of the 5 files, move it and change the top namespace line from:
```csharp
namespace GenieSoft.Infrastructure.Persistence.Configurations;
```
to:
```csharp
namespace GenieSoft.Persistence.Commun.Configurations;
```
No other line changes in `UtilisateurConfiguration.cs` or `UtilisateurRoleConfiguration.cs` (they have no `HasData`).

- [ ] **Step 2: Add `ConfigurerColonnesSynchronisation()` to all 5 configurations**

In `UtilisateurConfiguration.cs`, `Configure` method, add this line right after the last `builder.Property(...)` call and before the `builder.HasIndex(...)` calls:
```csharp
        builder.ConfigurerColonnesSynchronisation();
```

Do the same (add the call in the equivalent position — after the last `Property` call, before `HasIndex`/`HasOne`/`HasData`) in `RoleConfiguration.cs`, `PermissionConfiguration.cs`, `UtilisateurRoleConfiguration.cs`, `RolePermissionConfiguration.cs`.

- [ ] **Step 3: Fix the seeded HasData rows — they must now provide the 4 new columns explicitly**

`HasData` generates explicit `INSERT`s listing every mapped column — a `HasDefaultValue` at the DB level is not enough, exactly the bug already hit and fixed for `Eleve`/`GabaritBulletin` in étape 1.

In `PermissionConfiguration.cs`, change the `Seed` helper from:
```csharp
    private static object Seed(Guid id, string module, string action) => new
    {
        Id = id,
        Module = module,
        Action = action,
        Portee = (string?)null,
        DateCreation = DateSeed,
        DateModification = (DateTime?)null
    };
```
to:
```csharp
    private static object Seed(Guid id, string module, string action) => new
    {
        Id = id,
        Module = module,
        Action = action,
        Portee = (string?)null,
        DateCreation = DateSeed,
        DateModification = (DateTime?)null,
        EstSupprime = false,
        SupprimeLe = (DateTime?)null,
        SupprimeParId = (Guid?)null,
        HorodatagesChamps = "{}"
    };
```

In `RoleConfiguration.cs`, change the single `builder.HasData(new { ... })` object from:
```csharp
        builder.HasData(new
        {
            Id = IdRoleAdministrateur,
            Code = "ADMINISTRATEUR",
            Nom = "Administrateur",
            Description = (string?)"Accès complet à l'établissement",
            Systeme = true,
            EtablissementId = (Guid?)null,
            DateCreation = DateSeed,
            DateModification = (DateTime?)null
        });
```
to:
```csharp
        builder.HasData(new
        {
            Id = IdRoleAdministrateur,
            Code = "ADMINISTRATEUR",
            Nom = "Administrateur",
            Description = (string?)"Accès complet à l'établissement",
            Systeme = true,
            EtablissementId = (Guid?)null,
            DateCreation = DateSeed,
            DateModification = (DateTime?)null,
            EstSupprime = false,
            SupprimeLe = (DateTime?)null,
            SupprimeParId = (Guid?)null,
            HorodatagesChamps = "{}"
        });
```

In `RolePermissionConfiguration.cs`, change the generated seed object from:
```csharp
        builder.HasData(permissionIds.Select((permissionId, index) => new
        {
            Id = Guid.Parse($"00000000-0000-0000-0004-{index + 1:000000000000}"),
            RoleId = RoleConfiguration.IdRoleAdministrateur,
            PermissionId = permissionId,
            EtablissementId = (Guid?)null,
            DateCreation = DateSeed,
            DateModification = (DateTime?)null
        }));
```
to:
```csharp
        builder.HasData(permissionIds.Select((permissionId, index) => new
        {
            Id = Guid.Parse($"00000000-0000-0000-0004-{index + 1:000000000000}"),
            RoleId = RoleConfiguration.IdRoleAdministrateur,
            PermissionId = permissionId,
            EtablissementId = (Guid?)null,
            DateCreation = DateSeed,
            DateModification = (DateTime?)null,
            EstSupprime = false,
            SupprimeLe = (DateTime?)null,
            SupprimeParId = (Guid?)null,
            HorodatagesChamps = "{}"
        }));
```

- [ ] **Step 4: Remove the 5 entities from GenieSoftDbContext's ignore-loop**

In `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs`, change:
```csharp
            if (entityType.ClrType == typeof(GenieSoft.Domain.Entities.Eleve))
            {
                continue;
            }
```
to:
```csharp
            if (GenieSoft.Domain.Common.EntitesSynchronisables.ObtenirType(entityType.ClrType.Name.ToLowerInvariant()) == entityType.ClrType)
            {
                continue;
            }
```
This makes the exclusion list track `EntitesSynchronisables` automatically instead of naming `Eleve` by hand — every future entity added to `EntitesSynchronisables` (étape 6) is excluded from the ignore-loop with no further edit to this file.

Also update the doc comment right above `OnModelCreating` (currently says "Portée de la synchronisation strictement limitée à Eleve à ce stade") to reflect the 6-entity scope — replace its text with:
```csharp
        // Portée de la synchronisation limitée aux entités listées dans
        // EntitesSynchronisables (étape 5 : Eleve + les 5 entités
        // d'authentification ; étape 6 : le reste). Par convention EF, les 4
        // propriétés de synchronisation d'EntiteBase seraient sinon mappées
        // sur les ~50 autres entités qui en héritent, et casseraient les
        // seeds HasData existants (colonne requise sans valeur fournie).
```

- [ ] **Step 5: Generate the migration**

Run: `dotnet ef migrations add GeneraliserSynchronisationAuthentification --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected: creates `<horodatage>_GeneraliserSynchronisationAuthentification.cs`/`.Designer.cs` under `src/GenieSoft.Infrastructure/Persistence/Migrations/`, and updates `GenieSoftDbContextModelSnapshot.cs`. Open the generated `.cs` file and confirm it contains `AddColumn` calls for `est_supprime`/`horodatages_champs`/`supprime_le`/`supprime_par_id` on all 5 tables (`utilisateur`, `role`, `permission`, `utilisateur_role`, `role_permission`), plus `UpdateData` calls for the existing seeded `role` and `permission`/`role_permission` rows (reflecting the new seed values from Step 3). If any of this is missing, the config changes in Steps 1-3 were incomplete — fix them and regenerate (`dotnet ef migrations remove --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api` first).

- [ ] **Step 6: Apply the migration and run the backend test suites**

Run: `dotnet test tests/GenieSoft.Infrastructure.Tests tests/GenieSoft.Api.Tests`
Expected: all pass — these suites migrate a fresh ephemeral Postgres via Testcontainers on every run, so this also proves the migration applies cleanly from scratch.

Also apply it to the real development database used when running the app locally (the one reached via the `ConnectionStrings__PostgreSql` environment variable, not the docker-compose config):
Run: `dotnet ef database update --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected: succeeds with no errors.

- [ ] **Step 7: Commit**

```bash
git add src/GenieSoft.Infrastructure src/GenieSoft.Persistence.Commun
git commit -m "feat(sync): généralise la synchronisation aux 5 entités d'authentification

Migration GeneraliserSynchronisationAuthentification + déplacement des 5
configurations EF (Utilisateur/Role/Permission/UtilisateurRole/RolePermission)
vers Persistence.Commun, réutilisables telles quelles par le client."
```

---

### Task 6: Ajouter les 5 DbSet et configurations à GenieSoftLocalDbContext

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextTests.cs` (add cases — read the existing file first to match its style exactly)

**Interfaces:**
- Consumes: `GenieSoft.Persistence.Commun.Configurations.{UtilisateurConfiguration,RoleConfiguration,PermissionConfiguration,UtilisateurRoleConfiguration,RolePermissionConfiguration}` (moved in Task 5).
- Produces: `GenieSoftLocalDbContext.Utilisateurs`, `.Roles`, `.Permissions`, `.UtilisateurRoles`, `.RolePermissions` — consumed by Task 9's local repositories.

- [ ] **Step 1: Read the existing test file to match conventions**

Read `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextTests.cs` in full before writing the new test — reuse its exact pattern for creating a temp-file SQLite context (likely the same `Path.Combine(Path.GetTempPath(), $"geniesoft-test-{Guid.NewGuid()}.db")` + `GenieSoftLocalDbContext.CreerOptions(...)` + `EnsureCreated()` seen in `SynchronisationBoutEnBoutTests.cs`).

- [ ] **Step 2: Write the failing test**

Add to `GenieSoftLocalDbContextTests.cs` (adapt the exact context-creation helper name to whatever Step 1 found):
```csharp
    [Fact]
    public async Task Le_contexte_local_persiste_un_utilisateur_avec_son_role()
    {
        var cheminFichier = Path.Combine(Path.GetTempPath(), $"geniesoft-test-{Guid.NewGuid()}.db");
        using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(cheminFichier));
        contexte.Database.EnsureCreated();

        var role = new GenieSoft.Domain.Entities.Role("TEST", "Rôle de test", systeme: false, Guid.NewGuid());
        var utilisateur = new GenieSoft.Domain.Entities.Utilisateur(Guid.NewGuid(), "test.local", "hash", "Nom Complet");
        contexte.Roles.Add(role);
        contexte.Utilisateurs.Add(utilisateur);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, await contexte.Roles.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, await contexte.Utilisateurs.CountAsync(TestContext.Current.CancellationToken));

        File.Delete(cheminFichier);
    }
```
(If the existing file uses a different cancellation-token or disposal convention, follow that one instead — this is illustrative of the assertions needed, not a literal copy-paste requirement.)

- [ ] **Step 3: Run test to verify it fails**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Le_contexte_local_persiste_un_utilisateur_avec_son_role`
Expected: FAIL — `contexte.Roles`/`contexte.Utilisateurs` don't exist yet.

- [ ] **Step 4: Implement**

In `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`, add imports and DbSets:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Persistence.Commun;
using GenieSoft.Persistence.Commun.Configurations;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

public sealed class GenieSoftLocalDbContext : DbContext
{
    public DbSet<Eleve> Eleves => Set<Eleve>();
    public DbSet<Utilisateur> Utilisateurs => Set<Utilisateur>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UtilisateurRole> UtilisateurRoles => Set<UtilisateurRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<ChangementSortant> ChangementsSortants => Set<ChangementSortant>();

    // ... constructor and CreerOptions unchanged ...
```

And in `OnModelCreating`, add the 4 new `ApplyConfiguration` calls right after the existing `EleveConfiguration` one:
```csharp
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new EleveConfiguration());
        modelBuilder.ApplyConfiguration(new UtilisateurConfiguration());
        modelBuilder.ApplyConfiguration(new RoleConfiguration());
        modelBuilder.ApplyConfiguration(new PermissionConfiguration());
        modelBuilder.ApplyConfiguration(new UtilisateurRoleConfiguration());
        modelBuilder.ApplyConfiguration(new RolePermissionConfiguration());
        modelBuilder.Entity<ChangementSortant>(builder =>
        {
            // unchanged
        });
        base.OnModelCreating(modelBuilder);
    }
```
Also update the class's doc comment (currently says "pour la seule entité Eleve à ce stade") to reflect the 6-entity scope, matching the wording used in Task 5 Step 4 for `GenieSoftDbContext`.

Note: `RoleConfiguration`/`PermissionConfiguration`/`RolePermissionConfiguration` call `builder.HasData(...)` — this means every fresh local SQLite database created via `EnsureCreated()` will ALSO seed the ADMINISTRATEUR role, all ~117 permissions, and their role_permission links, exactly like a fresh server database. This is intentional and harmless (the local cache mirrors reference data too) but worth being aware of when asserting row counts in tests — a test that asserts `Roles.Count() == 1` right after `EnsureCreated()` on an otherwise-empty database must account for the seeded ADMINISTRATEUR row already being present.

- [ ] **Step 5: Run test to verify it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Le_contexte_local_persiste_un_utilisateur_avec_son_role`
Expected: PASS. If it fails on a row-count assertion because of the seeded data noted above, adjust the assertion to filter by a marker unique to the test data (e.g. `NomUtilisateur == "test.local"`) instead of asserting a raw table count.

- [ ] **Step 6: Full Client.Data.Tests run**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: all pass, including the existing `SynchronisationBoutEnBoutTests` (unaffected by this task).

- [ ] **Step 7: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data
git commit -m "feat(client-data): ajoute Utilisateur/Role/Permission/UtilisateurRole/RolePermission à GenieSoftLocalDbContext"
```

---

### Task 7: Rebrancher PousserChangementsHandler et TirerChangementsHandler sur le registre générique

**Files:**
- Modify: `src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/PousserChangementsHandler.cs`
- Modify: `src/GenieSoft.Application/Synchronisation/Queries/TirerChangements/TirerChangementsHandler.cs`
- Modify: `tests/GenieSoft.Application.Tests/Synchronisation/PousserChangementsHandlerTests.cs`

**Interfaces:**
- Consumes: `IRegistreEntitesSynchronisables` (Task 3/4), `EntitesSynchronisables.ObtenirType` (Task 3), `FusionChampsHelper.CreerEtAppliquer`/`ExtraireChamps` (Task 3).
- Produces: both handlers now accept ANY `NomTable` present in `EntitesSynchronisables` — consumed transparently by the existing `/api/sync/push` and `/api/sync/pull` controller actions (`SyncController.cs`, unchanged).

- [ ] **Step 1: Update the failing/changing test first**

Replace the full contents of `tests/GenieSoft.Application.Tests/Synchronisation/PousserChangementsHandlerTests.cs` with:
```csharp
using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.Synchronisation;

public class PousserChangementsHandlerTests
{
    private static JsonElement VersJsonElement(object? valeur) => JsonSerializer.SerializeToElement(valeur);

    [Fact]
    public async Task Handle_cree_un_eleve_a_partir_d_un_changement_de_creation()
    {
        var etablissementId = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();
        var statutEleveId = Guid.NewGuid();
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("eleve", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntiteBase?)null);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "eleve", enregistrementId, "Creation",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.Eleve.NumeroMatricule)] = VersJsonElement("NE-LSA-2026-0999"),
                [nameof(GenieSoft.Domain.Entities.Eleve.Prenom)] = VersJsonElement("Test"),
                [nameof(GenieSoft.Domain.Entities.Eleve.Nom)] = VersJsonElement("Élève"),
                [nameof(GenieSoft.Domain.Entities.Eleve.DateNaissance)] = VersJsonElement(new DateTime(2012, 1, 1)),
                [nameof(GenieSoft.Domain.Entities.Eleve.StatutEleveId)] = VersJsonElement(statutEleveId),
                [nameof(GenieSoft.Domain.Entities.Eleve.Sexe)] = VersJsonElement((string?)null),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.Eleve.NumeroMatricule)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Eleve.Prenom)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Eleve.Nom)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Eleve.DateNaissance)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Eleve.StatutEleveId)] = DateTime.UtcNow,
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Single(resultats);
        Assert.Equal("Applique", resultats[0].Statut);
        registre.Verify(r => r.Ajouter(It.Is<EntiteBase>(x => x is GenieSoft.Domain.Entities.Eleve e && e.NumeroMatricule == "NE-LSA-2026-0999")), Times.Once);
        changementsServeur.Verify(c => c.Ajouter(It.IsAny<GenieSoft.Domain.Entities.ChangementServeur>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ignore_un_changement_deja_applique_idempotence()
    {
        var etablissementId = Guid.NewGuid();
        var idChangementClient = Guid.NewGuid();
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        changementsServeur.Setup(c => c.ExisteAvecIdChangementClientAsync(etablissementId, idChangementClient, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var changement = new ChangementEntrantDto(
            idChangementClient, "eleve", Guid.NewGuid(), "Creation",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Applique", resultats[0].Statut);
        registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
        changementsServeur.Verify(c => c.Ajouter(It.IsAny<GenieSoft.Domain.Entities.ChangementServeur>()), Times.Never);
    }

    [Fact]
    public async Task Handle_rejette_une_table_non_synchronisable()
    {
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "classe", Guid.NewGuid(), "Creation",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());
        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [changement]);

        await Assert.ThrowsAsync<NotSupportedException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GenieSoft.Application.Tests --filter PousserChangementsHandlerTests`
Expected: FAIL to compile — `PousserChangementsHandler`'s constructor still takes `IEleveRepository`, not `IRegistreEntitesSynchronisables`.

- [ ] **Step 3: Implement — PousserChangementsHandler**

Replace the full contents of `src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/PousserChangementsHandler.cs`:
```csharp
using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Synchronisation.Commands.PousserChangements;

/// <summary>Route génériquement vers n'importe quelle table listée dans
/// EntitesSynchronisables (voir la feuille de route de synchronisation,
/// étape 5) via IRegistreEntitesSynchronisables — plus de branche par
/// entité.</summary>
public sealed class PousserChangementsHandler
    : IRequestHandler<PousserChangementsCommand, IReadOnlyList<ResultatChangementDto>>
{
    private readonly IRegistreEntitesSynchronisables _registre;
    private readonly IChangementServeurRepository _changementsServeur;
    private readonly IJournalConflitRepository _journauxConflit;
    private readonly IUnitOfWork _uow;
    private readonly IDateTimeProvider _horloge;

    public PousserChangementsHandler(
        IRegistreEntitesSynchronisables registre,
        IChangementServeurRepository changementsServeur,
        IJournalConflitRepository journauxConflit,
        IUnitOfWork uow,
        IDateTimeProvider horloge)
    {
        _registre = registre;
        _changementsServeur = changementsServeur;
        _journauxConflit = journauxConflit;
        _uow = uow;
        _horloge = horloge;
    }

    public async Task<IReadOnlyList<ResultatChangementDto>> Handle(PousserChangementsCommand request, CancellationToken ct)
    {
        var resultats = new List<ResultatChangementDto>();

        foreach (var changement in request.Changements)
        {
            var typeEntite = EntitesSynchronisables.ObtenirType(changement.NomTable)
                ?? throw new NotSupportedException($"Synchronisation de la table '{changement.NomTable}' non supportée.");

            if (await _changementsServeur.ExisteAvecIdChangementClientAsync(request.EtablissementId, changement.IdChangementClient, ct))
            {
                resultats.Add(new ResultatChangementDto(changement.IdChangementClient, "Applique", null));
                continue;
            }

            var maintenant = _horloge.Maintenant;
            string statut;
            Guid? journalConflitId = null;

            if (changement.TypeOperation == "Creation")
            {
                var entiteExistante = await _registre.ObtenirParIdAsync(changement.NomTable, changement.EnregistrementId, ct);
                if (entiteExistante is null)
                {
                    var nouvelleEntite = FusionChampsHelper.CreerEtAppliquer(
                        typeEntite, changement.EnregistrementId, changement.Champs, changement.HorodatagesChamps);
                    _registre.Ajouter(nouvelleEntite);
                }

                statut = "Applique";
            }
            else
            {
                var entite = await _registre.ObtenirParIdAsync(changement.NomTable, changement.EnregistrementId, ct)
                    ?? throw new RessourceReferenceeIntrouvableException(changement.NomTable);

                var resultatFusion = FusionChampsHelper.AppliquerChangement(entite, changement.Champs, changement.HorodatagesChamps);

                if (resultatFusion.AUnConflit)
                {
                    var donneesConflit = JsonSerializer.Serialize(resultatFusion.Conflits);
                    var conflit = new JournalConflit(
                        request.EtablissementId, changement.NomTable, changement.EnregistrementId,
                        request.AppareilId, null, donneesConflit, maintenant);
                    _journauxConflit.Ajouter(conflit);
                    statut = "Conflit";
                    journalConflitId = conflit.Id;
                }
                else
                {
                    statut = "Fusionne";
                }
            }

            var typeOperationJournal = changement.TypeOperation == "Creation" ? "Creation" : "Modification";
            _changementsServeur.Ajouter(new ChangementServeur(
                request.EtablissementId, changement.NomTable, changement.EnregistrementId, typeOperationJournal,
                changement.IdChangementClient, maintenant));

            resultats.Add(new ResultatChangementDto(changement.IdChangementClient, statut, journalConflitId));
        }

        await _uow.EnregistrerAsync(ct);
        return resultats;
    }
}
```

- [ ] **Step 4: Implement — TirerChangementsHandler**

Replace the full contents of `src/GenieSoft.Application/Synchronisation/Queries/TirerChangements/TirerChangementsHandler.cs`:
```csharp
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Synchronisation.Queries.TirerChangements;

public sealed class TirerChangementsHandler : IRequestHandler<TirerChangementsQuery, TirerChangementsReponseDto>
{
    private readonly IChangementServeurRepository _changementsServeur;
    private readonly IRegistreEntitesSynchronisables _registre;

    public TirerChangementsHandler(IChangementServeurRepository changementsServeur, IRegistreEntitesSynchronisables registre)
    {
        _changementsServeur = changementsServeur;
        _registre = registre;
    }

    public async Task<TirerChangementsReponseDto> Handle(TirerChangementsQuery request, CancellationToken ct)
    {
        var changementsServeur = await _changementsServeur.ObtenirDepuisAsync(request.EtablissementId, request.Curseur, ct);
        var changementsSortants = new List<ChangementEntrantDto>();

        foreach (var changementServeur in changementsServeur)
        {
            if (EntitesSynchronisables.ObtenirType(changementServeur.NomTable) is null)
            {
                continue;
            }

            var entite = await _registre.ObtenirParIdAsync(changementServeur.NomTable, changementServeur.EnregistrementId, ct);
            if (entite is null)
            {
                continue;
            }

            var horodatages = entite.ObtenirHorodatagesChamps();
            var champs = FusionChampsHelper.ExtraireChamps(entite, horodatages.Keys);

            changementsSortants.Add(new ChangementEntrantDto(
                Guid.NewGuid(), changementServeur.NomTable, entite.Id, changementServeur.TypeOperation, champs, horodatages));
        }

        var nouveauCurseur = changementsServeur.Count > 0 ? changementsServeur[^1].NumeroSequence : request.Curseur;
        return new TirerChangementsReponseDto(changementsSortants, nouveauCurseur);
    }
}
```

- [ ] **Step 5: Run test to verify it passes**

Run: `dotnet test tests/GenieSoft.Application.Tests --filter PousserChangementsHandlerTests`
Expected: PASS, 3/3.

- [ ] **Step 6: Full backend test run (this task touches the sync pipeline used by the e2e proof)**

Run: `dotnet test tests/GenieSoft.Application.Tests tests/GenieSoft.Infrastructure.Tests tests/GenieSoft.Api.Tests`
Expected: all pass.

- [ ] **Step 7: Commit**

```bash
git add src/GenieSoft.Application tests/GenieSoft.Application.Tests
git commit -m "refactor(sync): PousserChangementsHandler et TirerChangementsHandler routent génériquement via le registre

Plus de branche 'eleve' codée en dur — n'importe quelle table listée dans
EntitesSynchronisables est acceptée automatiquement."
```

---

### Task 8: Rebrancher MoteurSynchronisation sur le registre générique

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/MoteurSynchronisation.cs`

**Interfaces:**
- Consumes: `RegistreEntitesSynchronisablesEf` (Task 4), `EntitesSynchronisables`, `FusionChampsHelper.CreerEtAppliquer`/`AppliquerChangement` (Task 3).
- Produces: `MoteurSynchronisation.SynchroniserAsync(...)` unchanged in signature — still consumed as-is by `SynchronisationBoutEnBoutTests.cs` (Tasks 6 and 13) with no test-side changes needed for the existing `Eleve` fact.

The existing `SynchronisationBoutEnBoutTests` fact already exercises this class end-to-end against a real server — that IS this task's regression test. No new unit test file is needed; verify via that existing suite plus a manual read-through.

- [ ] **Step 1: Confirm the safety net exists and currently passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter SynchronisationBoutEnBoutTests`
Expected: PASS (this must stay green after the refactor below — it is the regression check for this task, run again in Step 3).

- [ ] **Step 2: Implement**

Replace the full contents of `src/GenieSoft.Client/GenieSoft.Client.Data/MoteurSynchronisation.cs`:
```csharp
using System.Net.Http.Json;
using System.Text.Json;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Persistence.Commun;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

public sealed record ResultatSynchronisation(int EnvoyesAvecSucces, int Recus, int Conflits);

/// <summary>
/// Le cycle complet côté client (spec "Côté serveur — le cycle complet") :
/// pousse l'Outbox, tire les changements distants, les applique
/// localement via FusionChampsHelper et IRegistreEntitesSynchronisables —
/// générique pour toute table listée dans EntitesSynchronisables (feuille
/// de route de synchronisation, étape 5), plus seulement Eleve.
/// </summary>
public sealed class MoteurSynchronisation
{
    private readonly GenieSoftLocalDbContext _contexte;
    private readonly IRegistreEntitesSynchronisables _registre;

    public MoteurSynchronisation(GenieSoftLocalDbContext contexte)
    {
        _contexte = contexte;
        _registre = new RegistreEntitesSynchronisablesEf(contexte);
    }

    public async Task<ResultatSynchronisation> SynchroniserAsync(Guid appareilId, HttpClient client, long curseurActuel, CancellationToken ct)
    {
        var enAttente = await _contexte.ChangementsSortants.Where(c => !c.EstEnvoye).ToListAsync(ct);
        var envoyesAvecSucces = 0;
        var conflits = 0;

        if (enAttente.Count > 0)
        {
            var changementsDto = enAttente.Select(c => new ChangementEntrantDto(
                c.Id, c.NomTable, c.EnregistrementId, c.TypeOperation,
                JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(c.ChampsJson)!,
                JsonSerializer.Deserialize<Dictionary<string, DateTime>>(c.HorodatagesChampsJson)!)).ToList();

            var reponsePush = await client.PostAsJsonAsync("api/sync/push", new PousserChangementsRequeteDto(appareilId, changementsDto), ct);
            reponsePush.EnsureSuccessStatusCode();
            var resultatPush = await reponsePush.Content.ReadFromJsonAsync<PousserChangementsReponseDto>(cancellationToken: ct)
                ?? throw new InvalidOperationException("Réponse de /api/sync/push vide.");

            foreach (var resultat in resultatPush.Resultats)
            {
                var ligne = enAttente.First(c => c.Id == resultat.IdChangementClient);
                ligne.MarquerEnvoye();
                if (resultat.Statut == "Conflit")
                {
                    conflits++;
                }
                else
                {
                    envoyesAvecSucces++;
                }
            }

            await _contexte.SaveChangesAsync(ct);
        }

        var reponsePull = await client.GetFromJsonAsync<TirerChangementsReponseDto>($"api/sync/pull?curseur={curseurActuel}", ct)
            ?? throw new InvalidOperationException("Réponse de /api/sync/pull vide.");

        foreach (var changement in reponsePull.Changements)
        {
            var typeEntite = EntitesSynchronisables.ObtenirType(changement.NomTable);
            if (typeEntite is null)
            {
                continue;
            }

            var entiteLocale = await _registre.ObtenirParIdAsync(changement.NomTable, changement.EnregistrementId, ct);
            if (entiteLocale is null && changement.TypeOperation == "Creation")
            {
                var nouvelleEntite = FusionChampsHelper.CreerEtAppliquer(
                    typeEntite, changement.EnregistrementId, changement.Champs, changement.HorodatagesChamps);
                _registre.Ajouter(nouvelleEntite);
            }
            else if (entiteLocale is not null)
            {
                FusionChampsHelper.AppliquerChangement(entiteLocale, changement.Champs, changement.HorodatagesChamps);
            }
        }

        await _contexte.SaveChangesAsync(ct);

        return new ResultatSynchronisation(envoyesAvecSucces, reponsePull.Changements.Count, conflits);
    }
}
```

- [ ] **Step 3: Run the regression test**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter SynchronisationBoutEnBoutTests`
Expected: still PASS — the `Eleve`-only fact must keep working through the now-generic code path.

- [ ] **Step 4: Full Client.Data.Tests run**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: all pass.

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/MoteurSynchronisation.cs
git commit -m "refactor(client-data): MoteurSynchronisation applique le pull via le registre générique

Retire le dernier if (NomTable != \"eleve\") du pipeline de synchronisation."
```

---

### Task 9: Implémentations locales des repositories d'authentification (Client.Data)

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalUtilisateurRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalUtilisateurRoleRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalPermissionRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalUnitOfWork.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalPasswordHasher.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalDateTimeProvider.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoft.Client.Data.csproj` (add `Microsoft.Extensions.Identity.Core` package reference)
- Modify: `src/GenieSoft.Client/Directory.Packages.props` (add the `PackageVersion` entry)
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalRepositoriesTests.cs` (new)

**Interfaces:**
- Consumes: `GenieSoft.Domain.Interfaces.{IUtilisateurRepository,IUtilisateurRoleRepository,IPermissionRepository,IUnitOfWork,IPasswordHasher,IDateTimeProvider}` (the last two moved to Domain in Task 1).
- Produces: 6 concrete classes with the exact same constructor shape as their `Ef*` server counterparts (`(GenieSoftLocalDbContext contexte)`, or parameterless for the two infra ones) — consumed directly by `ServiceAuthLocale` in Task 10.

- [ ] **Step 1: Write the failing tests**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalRepositoriesTests.cs`:
```csharp
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalRepositoriesTests
{
    private static GenieSoftLocalDbContext CreerContexte(out string cheminFichier)
    {
        cheminFichier = Path.Combine(Path.GetTempPath(), $"geniesoft-local-repos-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(cheminFichier));
        contexte.Database.EnsureCreated();
        return contexte;
    }

    [Fact]
    public async Task LocalUtilisateurRepository_retrouve_par_nom_utilisateur_et_etablissement()
    {
        using var contexte = CreerContexte(out var chemin);
        var etablissementId = Guid.NewGuid();
        var utilisateur = new Utilisateur(etablissementId, "test.local", "hash", "Nom Complet");
        var repo = new LocalUtilisateurRepository(contexte);
        repo.Ajouter(utilisateur);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

        var retrouve = await repo.ObtenirParNomUtilisateurAsync("test.local", etablissementId, TestContext.Current.CancellationToken);

        Assert.NotNull(retrouve);
        Assert.Equal(utilisateur.Id, retrouve!.Id);
        File.Delete(chemin);
    }

    [Fact]
    public async Task LocalPermissionRepository_retrouve_les_permissions_d_un_role()
    {
        using var contexte = CreerContexte(out var chemin);
        var repo = new LocalPermissionRepository(contexte);

        var permissions = await repo.ObtenirParRolesAsync(
            [GenieSoft.Persistence.Commun.Configurations.RoleConfiguration.IdRoleAdministrateur], TestContext.Current.CancellationToken);

        Assert.NotEmpty(permissions);
        File.Delete(chemin);
    }

    [Fact]
    public void LocalPasswordHasher_verifie_un_hash_qu_il_a_lui_meme_produit()
    {
        var hasher = new LocalPasswordHasher();
        var hash = hasher.Hacher("MotDePasseSolide123!");

        Assert.True(hasher.Verifier("MotDePasseSolide123!", hash));
        Assert.False(hasher.Verifier("MauvaisMotDePasse", hash));
    }

    [Fact]
    public void LocalDateTimeProvider_retourne_l_heure_actuelle_utc()
    {
        var horloge = new LocalDateTimeProvider();

        Assert.True((DateTime.UtcNow - horloge.Maintenant).Duration() < TimeSpan.FromSeconds(5));
    }
}
```

Note: `LocalPermissionRepository_retrouve_les_permissions_d_un_role` relies on the ADMINISTRATEUR role's seeded `RolePermission` rows from `HasData` (Task 5/6) being present after `EnsureCreated()` — this is exactly the seeded-data behavior called out in Task 6 Step 4.

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalRepositoriesTests`
Expected: FAIL to compile — none of the 6 classes exist yet.

- [ ] **Step 3: Add the package reference**

In `src/GenieSoft.Client/Directory.Packages.props`, add (in the `<ItemGroup>`, near the other Client.Data-scoped entries):
```xml
        <PackageVersion Include="Microsoft.Extensions.Identity.Core" Version="8.0.8" />
```

In `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoft.Client.Data.csproj`, add to the existing `<ItemGroup>` with the other `PackageReference`s:
```xml
    <PackageReference Include="Microsoft.Extensions.Identity.Core" />
```

- [ ] **Step 4: Implement the 6 classes**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalUtilisateurRepository.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfUtilisateurRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalUtilisateurRepository : IUtilisateurRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalUtilisateurRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Utilisateur?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Utilisateurs.SingleOrDefaultAsync(u => u.Id == id && u.EtablissementId == etablissementId, ct);

    public Task<Utilisateur?> ObtenirParNomUtilisateurAsync(string nomUtilisateur, Guid etablissementId, CancellationToken ct) =>
        _contexte.Utilisateurs.SingleOrDefaultAsync(u => u.NomUtilisateur == nomUtilisateur && u.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Utilisateur>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Utilisateurs.Where(u => u.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Utilisateur utilisateur) => _contexte.Utilisateurs.Add(utilisateur);
}
```

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalUtilisateurRoleRepository.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfUtilisateurRoleRepository (Infrastructure).</summary>
public sealed class LocalUtilisateurRoleRepository : IUtilisateurRoleRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalUtilisateurRoleRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<UtilisateurRole>> ObtenirParUtilisateurAsync(Guid utilisateurId, CancellationToken ct) =>
        await _contexte.UtilisateurRoles.Where(ur => ur.UtilisateurId == utilisateurId).ToListAsync(ct);

    public void Ajouter(UtilisateurRole utilisateurRole) => _contexte.UtilisateurRoles.Add(utilisateurRole);
}
```

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalPermissionRepository.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfPermissionRepository (Infrastructure).</summary>
public sealed class LocalPermissionRepository : IPermissionRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalPermissionRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<Permission>> ObtenirParRolesAsync(IEnumerable<Guid> roleIds, CancellationToken ct)
    {
        var idsRoles = await _contexte.RolePermissions
            .Where(rp => roleIds.Contains(rp.RoleId))
            .Select(rp => rp.PermissionId)
            .Distinct()
            .ToListAsync(ct);

        return await _contexte.Permissions.Where(p => idsRoles.Contains(p.Id)).ToListAsync(ct);
    }
}
```

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalUnitOfWork.cs`:
```csharp
using GenieSoft.Domain.Interfaces;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfUnitOfWork (Infrastructure).</summary>
public sealed class LocalUnitOfWork : IUnitOfWork
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalUnitOfWork(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<int> EnregistrerAsync(CancellationToken ct) => _contexte.SaveChangesAsync(ct);
}
```

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalPasswordHasher.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local de PasswordHasher (Infrastructure.Security) — même
/// package (Microsoft.Extensions.Identity.Core), pour que les hash restent
/// vérifiables des deux côtés sans jamais diverger d'algorithme.</summary>
public sealed class LocalPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<Utilisateur> _interne = new();

    public string Hacher(string motDePasseClair) => _interne.HashPassword(null!, motDePasseClair);

    public bool Verifier(string motDePasseClair, string hash)
    {
        var resultat = _interne.VerifyHashedPassword(null!, hash, motDePasseClair);
        return resultat is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
```

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalDateTimeProvider.cs`:
```csharp
using GenieSoft.Domain.Interfaces;

namespace GenieSoft.Client.Data;

public sealed class LocalDateTimeProvider : IDateTimeProvider
{
    public DateTime Maintenant => DateTime.UtcNow;
}
```

- [ ] **Step 5: Run tests to verify they pass**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalRepositoriesTests`
Expected: PASS, 4/4.

- [ ] **Step 6: Full Client.Data.Tests run**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: all pass.

- [ ] **Step 7: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data src/GenieSoft.Client/Directory.Packages.props
git commit -m "feat(client-data): ajoute les implémentations locales des repositories d'authentification

LocalUtilisateurRepository, LocalUtilisateurRoleRepository,
LocalPermissionRepository, LocalUnitOfWork, LocalPasswordHasher,
LocalDateTimeProvider — miroirs SQLite des Ef* du serveur."
```

---

### Task 10: ServiceAuthLocale

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceAuthLocale.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj` (add project reference to `GenieSoft.Client.Data`)

**Interfaces:**
- Consumes: `IUtilisateurRepository`, `IUtilisateurRoleRepository`, `IPermissionRepository`, `IPasswordHasher`, `IDateTimeProvider`, `IUnitOfWork` (all `GenieSoft.Domain.Interfaces`), `LocalUtilisateurRepository`/`LocalUtilisateurRoleRepository`/`LocalPermissionRepository`/`LocalUnitOfWork`/`LocalPasswordHasher`/`LocalDateTimeProvider`/`GenieSoftLocalDbContext` (`GenieSoft.Client.Data`, Task 9), `SessionUtilisateur.Ouvrir(string?, Guid, string, IReadOnlyList<string>)` (Task 2), `ConnexionEchoueeException` (already in `GenieSoft.Client.Services`).
- Produces: `ServiceAuthLocale : IServiceAuthentification` with a parameterless constructor (real usage) and a fully-injectable constructor (tests) — consumed by Task 11 (`ConnexionViewModel`) and tested in Task 12.

This class is not itself unit-testable in this task without a test project reference cycle (see Global deviation #7) — its constructor-injectable form is written now, TDD-covered fully in Task 12 (`GenieSoft.Client.Tests`, net10.0). Here, only wire the class and confirm it builds.

- [ ] **Step 1: Add the project reference**

In `src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`, add an `<ItemGroup>` (or extend the existing one) with:
```xml
  <ItemGroup>
    <ProjectReference Include="..\GenieSoft.Client.Data\GenieSoft.Client.Data.csproj" />
  </ItemGroup>
```

- [ ] **Step 2: Implement ServiceAuthLocale**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceAuthLocale.cs`:
```csharp
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Interfaces;

namespace GenieSoft.Client.Services;

/// <summary>
/// Authentifie contre la base locale SQLite (GenieSoftLocalDbContext) au
/// lieu de l'Api — reproduit l'algorithme d'AuthentifierUtilisateurHandler
/// (GenieSoft.Application) à l'identique, à ceci près : aucun jeton JWT
/// n'est généré (SessionUtilisateur.Jeton reste null pour une session
/// locale — voir SessionUtilisateur.EstConnecte), et les échecs sont
/// signalés par ConnexionEchoueeException plutôt que par les exceptions
/// d'GenieSoft.Application (ce service ne référence pas cette couche).
/// </summary>
public sealed class ServiceAuthLocale : IServiceAuthentification
{
    private const int SeuilTentatives = 5;
    private static readonly TimeSpan DureeVerrouillage = TimeSpan.FromMinutes(15);

    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IUtilisateurRoleRepository _utilisateurRoles;
    private readonly IPermissionRepository _permissions;
    private readonly IPasswordHasher _hasher;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ServiceAuthLocale() : this(CreerContexteLocal())
    {
    }

    private ServiceAuthLocale(GenieSoftLocalDbContext contexte)
        : this(
            new LocalUtilisateurRepository(contexte),
            new LocalUtilisateurRoleRepository(contexte),
            new LocalPermissionRepository(contexte),
            new LocalPasswordHasher(),
            new LocalDateTimeProvider(),
            new LocalUnitOfWork(contexte))
    {
    }

    public ServiceAuthLocale(
        IUtilisateurRepository utilisateurs,
        IUtilisateurRoleRepository utilisateurRoles,
        IPermissionRepository permissions,
        IPasswordHasher hasher,
        IDateTimeProvider horloge,
        IUnitOfWork uow)
    {
        _utilisateurs = utilisateurs;
        _utilisateurRoles = utilisateurRoles;
        _permissions = permissions;
        _hasher = hasher;
        _horloge = horloge;
        _uow = uow;
    }

    private static GenieSoftLocalDbContext CreerContexteLocal()
    {
        var chemin = Path.Combine(AppContext.BaseDirectory, "geniesoft-local.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        contexte.Database.EnsureCreated();
        return contexte;
    }

    public async Task SeConnecterAsync(string nomUtilisateur, string motDePasse, CancellationToken ct)
    {
        var utilisateur = await _utilisateurs.ObtenirParNomUtilisateurAsync(nomUtilisateur, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new ConnexionEchoueeException("Identifiants invalides.");

        var maintenant = _horloge.Maintenant;

        if (utilisateur.EstVerrouille(maintenant))
        {
            throw new ConnexionEchoueeException("Compte temporairement verrouillé après plusieurs échecs de connexion.");
        }

        if (!utilisateur.Actif)
        {
            throw new ConnexionEchoueeException("Ce compte a été désactivé.");
        }

        if (!_hasher.Verifier(motDePasse, utilisateur.MotDePasseHash))
        {
            utilisateur.EnregistrerEchecConnexion(maintenant, SeuilTentatives, DureeVerrouillage);
            await _uow.EnregistrerAsync(ct);
            throw new ConnexionEchoueeException("Identifiants invalides.");
        }

        utilisateur.EnregistrerConnexionReussie(maintenant);
        await _uow.EnregistrerAsync(ct);

        var rolesUtilisateur = await _utilisateurRoles.ObtenirParUtilisateurAsync(utilisateur.Id, ct);
        var roleIds = rolesUtilisateur.Select(r => r.RoleId).Distinct().ToList();
        var permissions = await _permissions.ObtenirParRolesAsync(roleIds, ct);
        var codes = permissions.Select(p => p.Code).Distinct().ToList();

        SessionUtilisateur.Ouvrir(jeton: null, utilisateur.Id, utilisateur.NomComplet, codes);
    }
}
```

- [ ] **Step 3: Build the whole Client solution to confirm the wiring compiles**

Run: `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`
Expected: builds cleanly.

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/ServiceAuthLocale.cs src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj
git commit -m "feat(client): ajoute ServiceAuthLocale (authentification hors-ligne)

Reproduit l'algorithme d'AuthentifierUtilisateurHandler contre les
repositories locaux (SQLite), sans génération de jeton JWT."
```

---

### Task 11: Rebrancher ConnexionViewModel sur ServiceAuthLocale

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Auth/ConnexionViewModel.cs`

**Interfaces:**
- Consumes: `ServiceAuthLocale()` (Task 10).
- Produces: none new — `ConnexionViewModel(IServiceAuthentification)` keeps its existing public shape, used by any test/view that constructs it explicitly.

- [ ] **Step 1: Make the change**

In `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Auth/ConnexionViewModel.cs`, change:
```csharp
    public ConnexionViewModel() : this(new ServiceAuthentification())
    {
    }
```
to:
```csharp
    public ConnexionViewModel() : this(new ServiceAuthLocale())
    {
    }
```
Also update the class's doc comment line that currently says `"Se connecter" appelle réellement l'Api (POST /api/auth/login) via ServiceAuthentification` to reflect that the default path is now local:
```csharp
/// "Se connecter" authentifie contre la base locale (ServiceAuthLocale) par
/// défaut ; en cas de succès, la session est ouverte dans
/// <see cref="SessionUtilisateur"/> et <see cref="ConnexionReussie"/> est levé...
```

- [ ] **Step 2: Build and manually smoke-check**

Run: `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client.Desktop/GenieSoft.Client.Desktop.csproj`
Expected: builds cleanly.

This is a UI-facing change (per the top-level instructions: "For UI or frontend changes, start the dev server and use the feature in a browser/app before reporting the task as complete"). Launch the Desktop app, attempt a login with a user that does NOT yet exist in `geniesoft-local.db` (freshly created, empty except seeded roles/permissions) and confirm it fails cleanly with "Identifiants invalides" rather than crashing — full happy-path login (an actual synced user) is not verifiable manually yet, since nothing populates `geniesoft-local.db` outside of tests at this point in the plan (the "first launch" UX flow is explicitly out of scope, see the spec's Hors périmètre section). Report this limitation rather than claiming a full manual login was verified.

- [ ] **Step 3: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Auth/ConnexionViewModel.cs
git commit -m "feat(client): ConnexionViewModel authentifie par défaut via ServiceAuthLocale

Remplace l'appel Api direct (ServiceAuthentification) par l'authentification
locale hors-ligne, désormais le chemin par défaut de connexion."
```

---

### Task 12: Tests de ServiceAuthLocale (succès, mauvais mot de passe, verrouillage, compte inactif)

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceAuthLocaleTests.cs`

**Interfaces:**
- Consumes: `ServiceAuthLocale` (Task 10, injectable constructor), `LocalUtilisateurRepository`, `LocalUtilisateurRoleRepository`, `LocalPermissionRepository`, `LocalUnitOfWork`, `LocalPasswordHasher`, `LocalDateTimeProvider`, `GenieSoftLocalDbContext` (all `GenieSoft.Client.Data`, transitively available since `GenieSoft.Client.Tests` references `GenieSoft.Client` which now references `GenieSoft.Client.Data`), `SessionUtilisateur` (Task 2).

- [ ] **Step 1: Write the failing tests**

Create `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceAuthLocaleTests.cs`:
```csharp
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Entities;
using GenieSoft.Persistence.Commun.Configurations;

namespace GenieSoft.Client.Tests.Services;

public class ServiceAuthLocaleTests
{
    private static (GenieSoftLocalDbContext Contexte, string Chemin) CreerContexte()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-authlocale-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        contexte.Database.EnsureCreated();
        return (contexte, chemin);
    }

    private static ServiceAuthLocale CreerService(GenieSoftLocalDbContext contexte) => new(
        new LocalUtilisateurRepository(contexte),
        new LocalUtilisateurRoleRepository(contexte),
        new LocalPermissionRepository(contexte),
        new LocalPasswordHasher(),
        new LocalDateTimeProvider(),
        new LocalUnitOfWork(contexte));

    private static async Task<(Utilisateur Utilisateur, Guid EtablissementId)> CreerUtilisateurAvecRoleAdministrateurAsync(
        GenieSoftLocalDbContext contexte, string motDePasse, bool actif = true)
    {
        var etablissementId = Guid.NewGuid();
        var hasher = new LocalPasswordHasher();
        var utilisateur = new Utilisateur(etablissementId, "test.local", hasher.Hacher(motDePasse), "Test Local");
        if (!actif)
        {
            utilisateur.Desactiver(DateTime.UtcNow);
        }

        contexte.Utilisateurs.Add(utilisateur);
        contexte.UtilisateurRoles.Add(new UtilisateurRole(etablissementId, utilisateur.Id, RoleConfiguration.IdRoleAdministrateur, rolePrincipal: true, attribuePar: null));
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

        return (utilisateur, etablissementId);
    }

    [Fact]
    public async Task SeConnecterAsync_ouvre_la_session_sans_jeton_avec_les_permissions_du_role()
    {
        var (contexte, chemin) = CreerContexte();
        try
        {
            var (utilisateur, etablissementId) = await CreerUtilisateurAvecRoleAdministrateurAsync(contexte, "MotDePasseSolide123!");
            ConfigurationClientDeTest.DefinirEtablissement(etablissementId);
            SessionUtilisateur.Fermer();

            await CreerService(contexte).SeConnecterAsync("test.local", "MotDePasseSolide123!", TestContext.Current.CancellationToken);

            Assert.True(SessionUtilisateur.EstConnecte);
            Assert.Null(SessionUtilisateur.Jeton);
            Assert.Equal(utilisateur.Id, SessionUtilisateur.UtilisateurId);
            Assert.NotEmpty(SessionUtilisateur.Permissions);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task SeConnecterAsync_leve_une_exception_pour_un_mauvais_mot_de_passe()
    {
        var (contexte, chemin) = CreerContexte();
        try
        {
            var (_, etablissementId) = await CreerUtilisateurAvecRoleAdministrateurAsync(contexte, "MotDePasseSolide123!");
            ConfigurationClientDeTest.DefinirEtablissement(etablissementId);

            await Assert.ThrowsAsync<ConnexionEchoueeException>(() =>
                CreerService(contexte).SeConnecterAsync("test.local", "MauvaisMotDePasse", TestContext.Current.CancellationToken));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task SeConnecterAsync_leve_une_exception_pour_un_compte_verrouille()
    {
        var (contexte, chemin) = CreerContexte();
        try
        {
            var (_, etablissementId) = await CreerUtilisateurAvecRoleAdministrateurAsync(contexte, "MotDePasseSolide123!");
            ConfigurationClientDeTest.DefinirEtablissement(etablissementId);
            var service = CreerService(contexte);

            for (var i = 0; i < 5; i++)
            {
                await Assert.ThrowsAsync<ConnexionEchoueeException>(() =>
                    service.SeConnecterAsync("test.local", "MauvaisMotDePasse", TestContext.Current.CancellationToken));
            }

            var exception = await Assert.ThrowsAsync<ConnexionEchoueeException>(() =>
                service.SeConnecterAsync("test.local", "MotDePasseSolide123!", TestContext.Current.CancellationToken));
            Assert.Contains("verrouillé", exception.Message);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task SeConnecterAsync_leve_une_exception_pour_un_compte_desactive()
    {
        var (contexte, chemin) = CreerContexte();
        try
        {
            var (_, etablissementId) = await CreerUtilisateurAvecRoleAdministrateurAsync(contexte, "MotDePasseSolide123!", actif: false);
            ConfigurationClientDeTest.DefinirEtablissement(etablissementId);

            var exception = await Assert.ThrowsAsync<ConnexionEchoueeException>(() =>
                CreerService(contexte).SeConnecterAsync("test.local", "MotDePasseSolide123!", TestContext.Current.CancellationToken));
            Assert.Contains("désactivé", exception.Message);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
```

This test file references `ConfigurationClientDeTest.DefinirEtablissement(...)` — `ServiceAuthLocale.SeConnecterAsync` reads `ConfigurationClient.Actuelle.EtablissementId`, but `ConfigurationClient.Actuelle` is a lazily-initialized static (`Charger()` reads `client.settings.json` from disk, see `ConfigurationClient.cs`), which cannot be redirected to an arbitrary per-test `etablissementId` without a seam. Before writing the class above, read `src/GenieSoft.Client/GenieSoft.Client/Configuration/ConfigurationClient.cs` in full to check whether such a seam already exists (a settable test hook, an internal setter, etc.).

- [ ] **Step 2: Add a test seam to ConfigurationClient if none exists**

If Step 1's reading shows no way to override `ConfigurationClient.Actuelle.EtablissementId` from a test, add the minimal seam — an `internal` (or `public`, if the test project cannot use `InternalsVisibleTo` across the net8.0/net10.0 boundary — check first) static setter, e.g.:
```csharp
    /// <summary>Réservé aux tests : remplace la configuration chargée sans
    /// passer par client.settings.json.</summary>
    public static void DefinirPourLesTests(ConfigurationClient configuration) => Actuelle = configuration;
```
adjusting `Actuelle`'s setter from `private set` to whatever accessibility this requires, and create a small `ConfigurationClientDeTest` static helper in the test project's `Services` folder that calls it:
```csharp
using GenieSoft.Client.Configuration;

namespace GenieSoft.Client.Tests.Services;

internal static class ConfigurationClientDeTest
{
    public static void DefinirEtablissement(Guid etablissementId) =>
        ConfigurationClient.DefinirPourLesTests(new ConfigurationClient
        {
            ApiBaseUrl = "http://localhost",
            EtablissementId = etablissementId,
        });
}
```
(Adjust property names/required-ness to match whatever `ConfigurationClient.cs` actually declares — it was described in prior work as having `required string ApiBaseUrl` and `required Guid EtablissementId`; use the exact property names found when reading the file.)

- [ ] **Step 3: Run tests to verify they fail (for the right reason), then pass**

Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter ServiceAuthLocaleTests`
Expected first: FAIL to compile (`ServiceAuthLocale`'s public 6-argument constructor and/or the `ConfigurationClient` seam don't exist in the exact shape used above — reconcile the test against Task 10's actual constructor signature, which should already match).
After implementing Step 2: PASS, 4/4.

- [ ] **Step 4: Full Client.Tests run**

Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: all pass, including Task 2's `SessionUtilisateurTests`.

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Tests src/GenieSoft.Client/GenieSoft.Client/Configuration/ConfigurationClient.cs
git commit -m "test(client): couvre ServiceAuthLocale (succès, mauvais mot de passe, verrouillage, compte désactivé)"
```

---

### Task 13: Preuve étendue — un utilisateur synchronisé reste authentifiable hors-ligne

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Consumes: `MoteurSynchronisation` (Task 8, generalized), `LocalUtilisateurRepository`, `LocalPasswordHasher` (Task 9), the amorçage endpoint (`/api/amorcage/etablissement`, already used by the existing fact — it creates the first `Utilisateur` + ADMINISTRATEUR `UtilisateurRole` server-side).

- [ ] **Step 1: Write the failing test**

Add to `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`, inside the `SynchronisationBoutEnBoutTests` class, after the existing fact:
```csharp

    [Fact]
    public async Task Un_utilisateur_amorce_sur_le_serveur_arrive_sur_un_appareil_apres_synchro_et_reste_authentifiable()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilId = Guid.NewGuid();
        var contexte = CreerBaseLocale(out var chemin);
        var moteur = new MoteurSynchronisation(contexte);

        var resultat = await moteur.SynchroniserAsync(appareilId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(0, resultat.Conflits);

        var utilisateurLocal = await contexte.Utilisateurs.FirstOrDefaultAsync(
            u => u.NomUtilisateur == $"admin.{suffixe}", TestContext.Current.CancellationToken);
        Assert.NotNull(utilisateurLocal);

        var hasher = new LocalPasswordHasher();
        Assert.True(hasher.Verifier("MotDePasseSolide123!", utilisateurLocal!.MotDePasseHash));

        var repoRoles = new LocalUtilisateurRoleRepository(contexte);
        var roles = await repoRoles.ObtenirParUtilisateurAsync(utilisateurLocal.Id, TestContext.Current.CancellationToken);
        Assert.NotEmpty(roles);

        await contexte.DisposeAsync();
        File.Delete(chemin);
    }
```

Note: the server only *journals* changes made through domain operations that go through `HorodatageChampsInterceptor`+`ChangementServeur` — confirm (by reading `AmorcerEtablissementHandler.cs`, already listed as read during Task 1) that the amorçage flow's `Utilisateur`/`UtilisateurRole` creation goes through `GenieSoftDbContext.SaveChangesAsync` normally (it does, no special-casing was seen when this file was read earlier) so that `HorodatageChampsInterceptor` stamps `HorodatagesChamps` and `TirerChangementsHandler` can find it via `ChangementServeur`. If this assumption is wrong (`ChangementServeur` row missing for the amorçage user), the pull will legitimately return nothing for it — in that case this is a genuine gap to report rather than a test to force green, since it would mean the amorçage flow itself does not participate in the sync journal.

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Un_utilisateur_amorce_sur_le_serveur_arrive_sur_un_appareil_apres_synchro_et_reste_authentifiable`
Expected: FAIL — either a compile error (if `LocalUtilisateurRoleRepository`/`LocalPasswordHasher` aren't visible — they should be, same project) or a runtime assertion failure if `utilisateurLocal` comes back null, in which case investigate per the note above before treating this as a real regression.

- [ ] **Step 3: Make it pass**

By this point in the plan (Tasks 1-9 done), no NEW production code should be needed for this test — it is a pure verification that Tasks 4-9 actually compose correctly end-to-end. If it fails for a reason other than "amorçage doesn't journal its creation" (e.g. a wiring bug), fix the specific defect found and re-run.

- [ ] **Step 4: Full Client.Data.Tests run**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: all pass, both `SynchronisationBoutEnBoutTests` facts included.

- [ ] **Step 5: Full-repo regression pass**

Run: `dotnet test tests/GenieSoft.Domain.Tests tests/GenieSoft.Application.Tests tests/GenieSoft.Infrastructure.Tests tests/GenieSoft.Api.Tests src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: all pass.

Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: all pass.

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "test(sync): prouve qu'un utilisateur amorcé côté serveur arrive sur un appareil et reste authentifiable hors-ligne

Complète la preuve bout-en-bout de l'étape 5 : le mécanisme de
synchronisation généralisé transporte aussi les données d'authentification."
```

---

## Après ce plan

Mettre à jour `docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md` pour marquer l'étape 5 terminée (section 6), avec un commit dédié — cette mise à jour n'est pas une tâche numérotée ci-dessus car elle ne produit ni code ni test, mais elle doit suivre immédiatement la Tâche 13.

L'étape 6 (généralisation aux ~44 entités restantes) et le flux UI de premier lancement d'un poste (détection base locale vide, pull initial forcé) restent hors périmètre de ce plan, comme indiqué dans la section "Hors périmètre" de la spec.
