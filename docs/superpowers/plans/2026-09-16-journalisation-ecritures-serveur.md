# Journalisation des écritures serveur — Plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Faire en sorte que toute écriture serveur sur une entité synchronisable à établissement obligatoire (`Eleve`, `Utilisateur`, `UtilisateurRole`) soit automatiquement journalisée dans `ChangementServeur`, même quand elle ne passe pas par `PousserChangementsHandler` (amorçage, création manuelle d'utilisateur, etc.) — pour qu'un poste client puisse la récupérer par synchronisation.

**Architecture:** Un nouvel intercepteur EF Core générique (`JournalisationServeurInterceptor`), sur le même principe que `HorodatageChampsInterceptor` déjà en place, inspecte le `ChangeTracker` à chaque `SaveChanges` de `GenieSoftDbContext` et journalise automatiquement toute entité `EntiteEtablissement` synchronisable, en évitant le doublon avec les lignes que `PousserChangementsHandler` journalise déjà explicitement pour ses propres poussées.

**Tech Stack:** .NET 8, EF Core 8.0.8, PostgreSQL, xUnit v2, Testcontainers.PostgreSql.

**Spec:** `docs/superpowers/specs/2026-09-16-journalisation-ecritures-serveur-design.md`

## Global Constraints

- Nommage français partout dans le code.
- TDD strict — logique de protocole, pas de transcription visuelle.
- Aucune régression sur `tests/GenieSoft.Application.Tests`, `tests/GenieSoft.Infrastructure.Tests`, `tests/GenieSoft.Api.Tests`, `src/GenieSoft.Client/GenieSoft.Client.Data.Tests` — en particulier les deux faits bout-en-bout déjà en place (`Eleve` et `Utilisateur`, dans `SynchronisationBoutEnBoutTests.cs`).
- Un commit par tâche, message clair, en français.
- Ce sous-projet est strictement serveur : ne touche à rien dans `GenieSoft.Client.Data` ni `OutboxSaveChangesInterceptor`.
- Tous les projets touchés ciblent net8.0 — `dotnet` nu (sans `~/.dotnet/dotnet`) suffit pour build/test.

---

### Task 1: `JournalisationServeurInterceptor` + câblage DI

**Files:**
- Create: `src/GenieSoft.Infrastructure/Persistence/JournalisationServeurInterceptor.cs`
- Modify: `src/GenieSoft.Infrastructure/DependencyInjection.cs`
- Test: `tests/GenieSoft.Infrastructure.Tests/JournalisationServeurInterceptorTests.cs` (new)

**Interfaces:**
- Consumes: `GenieSoft.Domain.Common.EntiteEtablissement` (propriété publique `EtablissementId`), `GenieSoft.Domain.Common.EntitesSynchronisables.ObtenirType(string) : Type?`, `GenieSoft.Domain.Entities.ChangementServeur` (constructeur `(Guid etablissementId, string nomTable, Guid enregistrementId, string typeOperation, Guid idChangementClient, DateTime dateApplication)`), `tests/GenieSoft.Infrastructure.Tests/PostgreSqlFixture.cs` (`ChaineConnexion`, `CreerContexte()` — patron déjà utilisé par tous les fichiers `Ef*RepositoryTests.cs` de ce projet).
- Produces: `JournalisationServeurInterceptor` (classe publique sans dépendance de constructeur, instanciable via `new JournalisationServeurInterceptor()`) — consommé par la Tâche 2 (qui l'attache à un contexte manuellement, aux côtés d'`HorodatageChampsInterceptor`) et implicitement par la Tâche 3 via `DependencyInjection.AddInfrastructure`.

- [ ] **Step 1: Write the failing test**

Create `tests/GenieSoft.Infrastructure.Tests/JournalisationServeurInterceptorTests.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence;
using GenieSoft.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class JournalisationServeurInterceptorTests
{
    private readonly PostgreSqlFixture _fixture;

    public JournalisationServeurInterceptorTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private GenieSoftDbContext CreerContexteAvecIntercepteur() =>
        new(new DbContextOptionsBuilder<GenieSoftDbContext>()
            .UseNpgsql(_fixture.ChaineConnexion)
            .AddInterceptors(new JournalisationServeurInterceptor())
            .Options);

    [Fact]
    public async Task SaveChanges_journalise_automatiquement_un_utilisateur_ajoute_directement()
    {
        await using var contexteEtablissement = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        contexteEtablissement.Etablissements.Add(etablissement);
        await contexteEtablissement.SaveChangesAsync();

        await using var contexte = CreerContexteAvecIntercepteur();
        var utilisateur = new Utilisateur(etablissement.Id, "test.journal", "hash", "Test Journal");
        contexte.Utilisateurs.Add(utilisateur);

        await contexte.SaveChangesAsync();

        await using var contexteLecture = _fixture.CreerContexte();
        var changement = await contexteLecture.ChangementsServeur.SingleOrDefaultAsync(
            c => c.EnregistrementId == utilisateur.Id);

        Assert.NotNull(changement);
        Assert.Equal("utilisateur", changement!.NomTable);
        Assert.Equal("Creation", changement.TypeOperation);
        Assert.Equal(etablissement.Id, changement.EtablissementId);
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GenieSoft.Infrastructure.Tests --filter JournalisationServeurInterceptorTests`
Expected: FAIL to compile — `JournalisationServeurInterceptor` doesn't exist yet.

- [ ] **Step 3: Implement the interceptor**

Create `src/GenieSoft.Infrastructure/Persistence/JournalisationServeurInterceptor.cs`:
```csharp
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace GenieSoft.Infrastructure.Persistence;

/// <summary>
/// Journalise automatiquement dans ChangementServeur toute écriture sur une
/// entité EntiteEtablissement synchronisable — même quand elle ne passe pas
/// par PousserChangementsHandler (amorçage, création manuelle d'utilisateur,
/// etc.). Portée volontairement limitée aux entités EntiteEtablissement
/// (établissement obligatoire) : Permission (pas d'établissement) et
/// Role/RolePermission (établissement nullable, lignes système) sont déjà
/// semées identiquement sur le serveur et sur chaque base locale via
/// HasData, elles n'ont pas besoin de ce mécanisme.
///
/// N'écrit PAS en double avec PousserChangementsHandler, qui journalise déjà
/// explicitement chaque changement poussé (avec le VRAI IdChangementClient
/// du client, indispensable à sa déduplication) : cet intercepteur relit le
/// ChangeTracker pour les lignes ChangementServeur déjà ajoutées dans le
/// MÊME SaveChanges avant d'en ajouter une nouvelle.
/// </summary>
public sealed class JournalisationServeurInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Journaliser(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Journaliser(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void Journaliser(DbContext? contexte)
    {
        if (contexte is null)
        {
            return;
        }

        var maintenant = DateTime.UtcNow;
        var dejaJournalises = contexte.ChangeTracker.Entries<ChangementServeur>()
            .Where(e => e.State == EntityState.Added)
            .Select(e => (e.Entity.EtablissementId, e.Entity.NomTable, e.Entity.EnregistrementId))
            .ToHashSet();

        foreach (var entree in contexte.ChangeTracker.Entries<EntiteEtablissement>().ToList())
        {
            if (entree.State is not (EntityState.Added or EntityState.Modified))
            {
                continue;
            }

            var nomTable = entree.Entity.GetType().Name.ToLowerInvariant();
            if (EntitesSynchronisables.ObtenirType(nomTable) is null)
            {
                continue;
            }

            var cle = (entree.Entity.EtablissementId, nomTable, entree.Entity.Id);
            if (dejaJournalises.Contains(cle))
            {
                continue;
            }

            var typeOperation = entree.State == EntityState.Added ? "Creation" : "Modification";
            contexte.Add(new ChangementServeur(
                entree.Entity.EtablissementId, nomTable, entree.Entity.Id, typeOperation,
                Guid.NewGuid(), maintenant));
        }
    }
}
```

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GenieSoft.Infrastructure.Tests --filter JournalisationServeurInterceptorTests`
Expected: PASS.

- [ ] **Step 5: Câbler l'intercepteur dans DependencyInjection.cs**

In `src/GenieSoft.Infrastructure/DependencyInjection.cs`, change:
```csharp
        services.AddDbContext<GenieSoftDbContext>(options => options
            .UseNpgsql(chaineConnexion)
            .AddInterceptors(new HorodatageChampsInterceptor()));
```
to:
```csharp
        services.AddDbContext<GenieSoftDbContext>(options => options
            .UseNpgsql(chaineConnexion)
            .AddInterceptors(new HorodatageChampsInterceptor(), new JournalisationServeurInterceptor()));
```

- [ ] **Step 6: Full Infrastructure + Api test run (le câblage DI touche le pipeline complet)**

Run: `dotnet test tests/GenieSoft.Infrastructure.Tests tests/GenieSoft.Api.Tests`
Expected: all pass — aucune régression, en particulier sur les tests Api qui bootent le pipeline DI complet.

- [ ] **Step 7: Commit**

```bash
git add src/GenieSoft.Infrastructure tests/GenieSoft.Infrastructure.Tests/JournalisationServeurInterceptorTests.cs
git commit -m "feat(infrastructure): ajoute JournalisationServeurInterceptor

Journalise automatiquement dans ChangementServeur toute écriture sur une
entité EntiteEtablissement synchronisable, même quand elle ne passe pas
par PousserChangementsHandler — comble le trou identifié à l'étape 5
(un utilisateur créé côté serveur n'était jamais synchronisable)."
```

---

### Task 2: Test de non-régression anti-doublon

**Files:**
- Test: `tests/GenieSoft.Infrastructure.Tests/PousserChangementsHandlerJournalisationTests.cs` (new)

**Interfaces:**
- Consumes: `JournalisationServeurInterceptor` (Task 1), `HorodatageChampsInterceptor` (`GenieSoft.Persistence.Commun`, existant), `PousserChangementsHandler` (constructeur `(IRegistreEntitesSynchronisables, IChangementServeurRepository, IJournalConflitRepository, IUnitOfWork, IDateTimeProvider)`), `RegistreEntitesSynchronisablesEf(DbContext)`, `EfChangementServeurRepository(GenieSoftDbContext)`, `EfJournalConflitRepository(GenieSoftDbContext)`, `EfUnitOfWork(GenieSoftDbContext)`, `SystemDateTimeProvider` (`GenieSoft.Infrastructure.Common`), `PousserChangementsCommand(Guid EtablissementId, Guid AppareilId, IReadOnlyList<ChangementEntrantDto> Changements)`, `ChangementEntrantDto(Guid IdChangementClient, string NomTable, Guid EnregistrementId, string TypeOperation, Dictionary<string, JsonElement> Champs, Dictionary<string, DateTime> HorodatagesChamps)`.

Ce test ne peut pas être ajouté aux mocks Moq existants de
`tests/GenieSoft.Application.Tests/Synchronisation/PousserChangementsHandlerTests.cs`
(ces mocks n'ont pas de `ChangeTracker` partagé — vérifier "pas de doublon"
n'a de sens que contre un vrai `DbContext`). C'est pourquoi ce test est un
nouveau fichier, dans `Infrastructure.Tests` (qui référence déjà
`GenieSoft.Application` transitivement via `GenieSoft.Infrastructure`,
utilisé par exemple pour `IJwtTokenGenerator`).

- [ ] **Step 1: Write the failing test**

Create `tests/GenieSoft.Infrastructure.Tests/PousserChangementsHandlerJournalisationTests.cs`:
```csharp
using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Common;
using GenieSoft.Infrastructure.Persistence;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using GenieSoft.Persistence.Commun;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class PousserChangementsHandlerJournalisationTests
{
    private readonly PostgreSqlFixture _fixture;

    public PousserChangementsHandlerJournalisationTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private GenieSoftDbContext CreerContexteAvecIntercepteurs() =>
        new(new DbContextOptionsBuilder<GenieSoftDbContext>()
            .UseNpgsql(_fixture.ChaineConnexion)
            .AddInterceptors(new HorodatageChampsInterceptor(), new JournalisationServeurInterceptor())
            .Options);

    private static JsonElement VersJsonElement(object valeur) => JsonSerializer.SerializeToElement(valeur);

    [Fact]
    public async Task Handle_ne_produit_qu_une_seule_ligne_ChangementServeur_par_changement_pousse()
    {
        await using var contexteEtablissement = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        contexteEtablissement.Etablissements.Add(etablissement);
        var statut = new StatutEleve("ACTIF-JOURNAL", "Actif", systeme: false, etablissement.Id);
        contexteEtablissement.StatutsEleves.Add(statut);
        await contexteEtablissement.SaveChangesAsync();

        await using var contexte = CreerContexteAvecIntercepteurs();
        var handler = new PousserChangementsHandler(
            new RegistreEntitesSynchronisablesEf(contexte),
            new EfChangementServeurRepository(contexte),
            new EfJournalConflitRepository(contexte),
            new EfUnitOfWork(contexte),
            new SystemDateTimeProvider());

        var enregistrementId = Guid.NewGuid();
        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "eleve", enregistrementId, "Creation",
            new Dictionary<string, JsonElement>
            {
                [nameof(Eleve.EtablissementId)] = VersJsonElement(etablissement.Id),
                [nameof(Eleve.NumeroMatricule)] = VersJsonElement("NE-JOURNAL-TEST"),
                [nameof(Eleve.Prenom)] = VersJsonElement("Test"),
                [nameof(Eleve.Nom)] = VersJsonElement("Journal"),
                [nameof(Eleve.DateNaissance)] = VersJsonElement(new DateTime(2012, 1, 1)),
                [nameof(Eleve.StatutEleveId)] = VersJsonElement(statut.Id),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(Eleve.EtablissementId)] = DateTime.UtcNow,
                [nameof(Eleve.NumeroMatricule)] = DateTime.UtcNow,
                [nameof(Eleve.Prenom)] = DateTime.UtcNow,
                [nameof(Eleve.Nom)] = DateTime.UtcNow,
                [nameof(Eleve.DateNaissance)] = DateTime.UtcNow,
                [nameof(Eleve.StatutEleveId)] = DateTime.UtcNow,
            });

        var commande = new PousserChangementsCommand(etablissement.Id, Guid.NewGuid(), [changement]);
        await handler.Handle(commande, CancellationToken.None);

        await using var contexteLecture = _fixture.CreerContexte();
        var nombreDeChangements = await contexteLecture.ChangementsServeur
            .CountAsync(c => c.EnregistrementId == enregistrementId);

        Assert.Equal(1, nombreDeChangements);
    }
}
```

- [ ] **Step 2: Run test to verify it fails first for the right reason**

Run: `dotnet test tests/GenieSoft.Infrastructure.Tests --filter PousserChangementsHandlerJournalisationTests`
Expected: at this point Task 1 is already done and committed, so this test should actually PASS immediately if the interceptor's anti-doublon logic (Task 1, Step 3) is correct. To genuinely prove this test would catch a regression, TEMPORARILY comment out the `dejaJournalises.Contains(cle)` check in `JournalisationServeurInterceptor.Journaliser` (replace the `if (dejaJournalises.Contains(cle)) { continue; }` block with nothing), re-run the test, confirm it FAILS with `Assert.Equal(1, nombreDeChangements)` reporting `2`, then revert the temporary change exactly back to Task 1's committed version before proceeding.

- [ ] **Step 3: Confirm it passes with the real (uncommented) interceptor**

Run: `dotnet test tests/GenieSoft.Infrastructure.Tests --filter PousserChangementsHandlerJournalisationTests`
Expected: PASS, 1/1.

- [ ] **Step 4: Full regression run**

Run: `dotnet test tests/GenieSoft.Infrastructure.Tests tests/GenieSoft.Application.Tests`
Expected: all pass, no regressions.

- [ ] **Step 5: Commit**

```bash
git add tests/GenieSoft.Infrastructure.Tests/PousserChangementsHandlerJournalisationTests.cs
git commit -m "test(infrastructure): vérifie l'absence de doublon entre JournalisationServeurInterceptor et PousserChangementsHandler

Preuve, contre un vrai GenieSoftDbContext, qu'un changement poussé via
PousserChangementsHandler ne produit qu'une seule ligne ChangementServeur,
malgré le nouvel intercepteur générique actif sur le même contexte."
```

---

### Task 3: Preuve bout-en-bout — un utilisateur amorcé côté serveur devient synchronisable

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Consumes: `ObtenirClientAuthentifieAsync(string suffixe)` (méthode privée déjà existante dans ce fichier — crée un établissement + un utilisateur admin via le VRAI endpoint `/api/amorcage/etablissement`, un chemin serveur pur qui ne passe jamais par `MoteurSynchronisation`), `CreerBaseLocale(out string cheminFichier)` (existante), `MoteurSynchronisation.SynchroniserAsync` (existante), `LocalUtilisateurRoleRepository` (existante, `GenieSoft.Client.Data`).

Ce test devient possible maintenant que Task 1 (câblage DI compris) est en
place : `SynchronisationApiFactory` boote le vrai pipeline
`AddInfrastructure`, donc l'appel à `/api/amorcage/etablissement` que fait
déjà `ObtenirClientAuthentifieAsync` passe désormais par
`JournalisationServeurInterceptor`, et l'utilisateur admin créé par
l'amorçage devient journalisé dans `ChangementServeur` sans qu'aucun code
de ce test n'ait besoin de le pousser explicitement.

- [ ] **Step 1: Write the failing test**

Add to `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`, inside the `SynchronisationBoutEnBoutTests` class, after the existing two facts:
```csharp

    [Fact]
    public async Task Un_utilisateur_amorce_cote_serveur_arrive_sur_un_appareil_apres_synchro()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilId = Guid.NewGuid();
        var contexte = CreerBaseLocale(out var chemin);
        var moteur = new MoteurSynchronisation(contexte);

        await moteur.SynchroniserAsync(appareilId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var utilisateurRecu = await contexte.Utilisateurs.FirstOrDefaultAsync(
            u => u.NomUtilisateur == $"admin.{suffixe}", TestContext.Current.CancellationToken);
        Assert.NotNull(utilisateurRecu);

        var repoRoles = new LocalUtilisateurRoleRepository(contexte);
        var rolesRecus = await repoRoles.ObtenirParUtilisateurAsync(utilisateurRecu!.Id, TestContext.Current.CancellationToken);
        Assert.NotEmpty(rolesRecus);

        await contexte.DisposeAsync();
        File.Delete(chemin);
    }
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Un_utilisateur_amorce_cote_serveur_arrive_sur_un_appareil_apres_synchro`
Expected at this point (Tasks 1-2 already done and committed): PASS immediately — this task adds no production code, it only proves the capability that Tasks 1-2 already built. If it fails, the failure is a genuine gap to diagnose (e.g. `ObtenirClientAuthentifieAsync`'s amorçage call not actually reaching a `SaveChanges` with the interceptor attached — check `SynchronisationApiFactory.ConfigureWebHost` doesn't override `AddDbContext` in a way that drops the interceptor list), not something to force green.

- [ ] **Step 3: Confirm it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Un_utilisateur_amorce_cote_serveur_arrive_sur_un_appareil_apres_synchro`
Expected: PASS.

- [ ] **Step 4: Full regression run — every test project touched by this whole plan**

Run: `dotnet test tests/GenieSoft.Domain.Tests`, `dotnet test tests/GenieSoft.Application.Tests`, `dotnet test tests/GenieSoft.Infrastructure.Tests`, `dotnet test tests/GenieSoft.Api.Tests`, `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests` (all bare `dotnet`, net8.0).
Expected: all pass — this closes out the sub-project, so it's worth a full sweep, not just the touched projects.

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "test(sync): prouve qu'un utilisateur amorcé côté serveur devient synchronisable

Preuve bout-en-bout que JournalisationServeurInterceptor comble le trou
identifié à l'étape 5 : un utilisateur créé via /api/amorcage/etablissement
(chemin serveur pur, jamais via MoteurSynchronisation) arrive désormais
sur un appareil après synchronisation, sans aucun code applicatif dédié."
```

---

## Après ce plan

Mettre à jour `docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md`
pour marquer ce sous-projet terminé (section 6, point ouvert), avec un
commit dédié — cette mise à jour n'est pas une tâche numérotée ci-dessus
car elle ne produit ni code ni test, mais elle doit suivre immédiatement
la Tâche 3.

Les deux autres sous-projets de l'étape 6 (généraliser le registre aux ~44
entités restantes, brancher les 37 ViewModels sur des repositories locaux)
restent hors périmètre de ce plan — chacun aura son propre cycle
brainstorming → spec → plan.
