# Hors-ligne : Emploi du temps, Stages, Paramètres, Examens — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Rendre résistants au hors-ligne les écrans Emploi du temps, Stages, Paramètres, Examens en leur donnant un repository local (SQLite) et un service local, en généralisant le registre de synchro et les migrations EF là où il le faut.

**Architecture:** Patron déjà établi 7 fois dans ce projet : `Local<Entité>Repository` (`Client.Data`, implémente `Domain.Interfaces.I<Entité>Repository`) composé par un `Service<Entité>Local` (`Client/Services`, implémente l'interface client déjà utilisée par la version HTTP). Pour les entités qui ne sont pas encore synchronisées, on généralise d'abord `EntitesSynchronisables` (config EF déplacée vers `Persistence.Commun`, migration EF serveur) avant d'écrire le repository local.

**Tech Stack:** .NET 8 (Domain/Application/Infrastructure/Api/Persistence.Commun), EF Core (Postgres serveur, SQLite local), xUnit.

**Spec:** `docs/superpowers/specs/2026-09-23-hors-ligne-edt-stages-parametres-examens-design.md`

## Global Constraints

- Nommage français partout (classes, méthodes, tests).
- TDD : test d'abord (RED confirmé), puis implémentation (GREEN).
- Un commit par tâche.
- **Ne jamais toucher** `src/GenieSoft.Client/GenieSoft.Client/ViewModels/`, `Views/`, `Controls/` — zone du collègue. `src/GenieSoft.Client/GenieSoft.Client/Services/*Local.cs` et les interfaces `I<Entité>Repository` déjà présentes dans `Services/` sont dans le périmètre (peuvent être lus/étendus, jamais les ViewModels qui les consomment).
- Tests filtrés uniquement à chaque tâche (`--filter "FullyQualifiedName~..."`), jamais une suite complète sauf mention explicite dans la tâche.
- Migrations EF additives uniquement. `dotnet ef migrations add <Nom> --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api` ; ne jamais exécuter `dotnet ef database update` (reste à l'utilisateur).
- `Stage` et `GrilleTarifaire` rejoignent `EntitesSynchronisables` (décisions confirmées) — `Stage` sort de la liste `EntitesArchivablesSansSynchronisation` dans `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs`.
- Patron de généralisation à copier exactement (config EF déplacée + registre + migration) : commit `87ce4dd` (`git show 87ce4dd`), déjà utilisé 7 fois dans ce projet.
- `ConfigurerColonnesSynchronisation()` (`src/GenieSoft.Persistence.Commun/Configurations/ConfigurationEntiteBaseExtensions.cs`) doit être appelée dans CHAQUE configuration EF déplacée/modifiée — mappe `EstSupprime, SupprimeLe, SupprimeParId, HorodatagesChamps`.
- Chaque `Local<Entité>Repository` implémente l'interface `Domain.Interfaces` EXISTANTE (jamais recréée) ; chaque `Service<Entité>Local` implémente l'interface CLIENT existante dans `src/GenieSoft.Client/GenieSoft.Client/Services/` (jamais recréée, sauf `EtablissementCycleActif` qui n'en a aucune — à créer, Tâche 4).
- Toute entité neuve dans le schéma SQLite local (jamais vue avant dans `GenieSoftLocalDbContext`) a besoin d'une étape `MigrationsLocales` de création de table — `EnsureCreated()` ne crée JAMAIS de table sur un fichier `.db` déjà existant (vérifié : aucune des 7 généralisations précédentes n'a eu ce besoin, elles n'ajoutaient que des colonnes à des tables déjà là). Mécanisme à construire Tâche 2 (voir plus bas), réutilisé ensuite tel quel.

---

### Task 1: Emploi du temps — LocalCreneauEdtRepository + ServiceCreneauxEdtLocal

`CreneauEdt` est déjà dans `EntitesSynchronisables` et sa configuration déjà dans `Persistence.Commun` (`CreneauEdtConfiguration.cs`) — aucune migration, aucun changement de registre.

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalCreneauEdtRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceCreneauxEdtLocal.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalCreneauEdtRepositoryTests.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs` (ajout, pas de nouveau fichier)

**Interfaces:**
- Implémente `GenieSoft.Domain.Interfaces.ICreneauEdtRepository` :
  `Task<CreneauEdt?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct)`,
  `Task<IReadOnlyList<CreneauEdt>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct)`,
  `void Ajouter(CreneauEdt creneau)`.
- `ServiceCreneauxEdtLocal` implémente `GenieSoft.Client.Services.ICreneauEdtRepository` (fichier `Services/ICreneauEdtRepository.cs`, DIFFÉRENT de l'interface Domain du même nom — vérifier les deux avant d'écrire) :
  `Task<IReadOnlyList<CreneauEdtApiDto>> ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken ct)`,
  `Task<Guid> CreerCreneauAsync(CreerCreneauApiRequest requete, CancellationToken ct)`,
  `Task ModifierCreneauAsync(Guid creneauId, ModifierCreneauApiRequest requete, CancellationToken ct)`.
  DTOs déjà définis dans `Services/ServiceCreneauxEdt.cs` — les réutiliser, ne pas les recréer.
- Consomme : `GenieSoftLocalDbContext.CreneauxEdt` (DbSet déjà présent), `CreneauEdt(Guid etablissementId, Guid classeId, Guid matiereId, Guid enseignantId, Guid anneeScolaireId, int jourSemaine, TimeSpan heureDebut, TimeSpan heureFin, string? salle = null)`, `Modifier(Guid matiereId, Guid enseignantId, int jourSemaine, TimeSpan heureDebut, TimeSpan heureFin, string? salle, DateTime maintenant)`.

- [ ] **Step 1: Lire le patron à copier**

Lire en entier `src/GenieSoft.Client/GenieSoft.Client.Data/LocalPaiementRepository.cs` (repository simple à copier 1:1 dans la forme) et `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceTypesEvaluationLocal.cs` (service local simple à copier dans la forme). Lire aussi `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceCreneauxEdt.cs` en entier (version HTTP à égaler) et `src/GenieSoft.Client/GenieSoft.Client/Services/ICreneauEdtRepository.cs`.

- [ ] **Step 2: Écrire le test du repository (RED)**

```csharp
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalCreneauEdtRepositoryTests
{
    [Fact]
    public async Task Ajouter_puis_ObtenirParIdAsync_retrouve_le_creneau()
    {
        var (contexte, chemin) = TestsHelpers.CreerContexte(); // vérifier le nom exact de l'helper déjà utilisé par les autres *RepositoryTests du même dossier, ex. LocalPaiementRepositoryTests.cs, et le reprendre à l'identique
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalCreneauEdtRepository(contexte);
            var creneau = new CreneauEdt(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                jourSemaine: 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));

            repository.Ajouter(creneau);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var trouve = await repository.ObtenirParIdAsync(creneau.Id, etablissementId, TestContext.Current.CancellationToken);
            Assert.NotNull(trouve);
            Assert.Equal(creneau.Id, trouve!.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirTousAsync_filtre_par_etablissement()
    {
        var (contexte, chemin) = TestsHelpers.CreerContexte();
        try
        {
            var etablissementA = Guid.NewGuid();
            var etablissementB = Guid.NewGuid();
            var repository = new LocalCreneauEdtRepository(contexte);
            repository.Ajouter(new CreneauEdt(etablissementA, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9)));
            repository.Ajouter(new CreneauEdt(etablissementB, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9)));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var resultat = await repository.ObtenirTousAsync(etablissementA, TestContext.Current.CancellationToken);
            Assert.Single(resultat);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
```

Vérifier le nom réel de l'helper de création de contexte de test dans le dossier avant d'écrire (`grep -n "CreerContexte\|static.*GenieSoftLocalDbContext" src/GenieSoft.Client/GenieSoft.Client.Data.Tests/*.cs` — plusieurs fichiers en ont une copie locale privée, pas un helper partagé ; reprendre exactement le même motif qu'un fichier voisin).

- [ ] **Step 2b: Lancer le test, confirmer l'échec (RED)**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~LocalCreneauEdtRepositoryTests"`
Expected: échec de compilation, `LocalCreneauEdtRepository` n'existe pas.

- [ ] **Step 3: Implémenter LocalCreneauEdtRepository**

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfCreneauEdtRepository (Infrastructure) — même contrat.</summary>
public sealed class LocalCreneauEdtRepository : ICreneauEdtRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalCreneauEdtRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<CreneauEdt?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.CreneauxEdt.SingleOrDefaultAsync(c => c.Id == id && c.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<CreneauEdt>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.CreneauxEdt.Where(c => c.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(CreneauEdt creneau) => _contexte.CreneauxEdt.Add(creneau);
}
```

- [ ] **Step 4: Relancer le test (GREEN)**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~LocalCreneauEdtRepositoryTests"`
Expected: PASS (2/2).

- [ ] **Step 5: Implémenter ServiceCreneauxEdtLocal**

Copier le patron de `ServiceTypesEvaluationLocal.cs` (ouverture de `GenieSoftLocalDbContext.OuvrirBaseParDefaut()` par méthode, `ConfigurationClient.Actuelle.EtablissementId`). Pour `CreerCreneauAsync`/`ModifierCreneauAsync`, mapper les champs du DTO vers le constructeur/`Modifier` de `CreneauEdt` exactement comme `ServiceCreneauxEdt.cs` le fait côté HTTP (mêmes noms de champs des DTOs `CreerCreneauApiRequest`/`ModifierCreneauApiRequest` — les lire avant d'écrire, ne pas deviner leurs propriétés).

```csharp
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'ICreneauEdtRepository (Client.Services).</summary>
public sealed class ServiceCreneauxEdtLocal : ICreneauEdtRepository
{
    public async Task<IReadOnlyList<CreneauEdtApiDto>> ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCreneauEdtRepository(contexte);
        var creneaux = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        var filtres = creneaux.AsEnumerable();
        if (classeId.HasValue) filtres = filtres.Where(c => c.ClasseId == classeId.Value);
        if (enseignantId.HasValue) filtres = filtres.Where(c => c.EnseignantId == enseignantId.Value);

        return filtres.Select(c => new CreneauEdtApiDto(c.Id, c.ClasseId, c.MatiereId, c.EnseignantId, c.AnneeScolaireId, c.JourSemaine, c.HeureDebut, c.HeureFin, c.Salle)).ToList();
    }

    public async Task<Guid> CreerCreneauAsync(CreerCreneauApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCreneauEdtRepository(contexte);
        var creneau = new CreneauEdt(
            ConfigurationClient.Actuelle.EtablissementId, requete.ClasseId, requete.MatiereId, requete.EnseignantId,
            requete.AnneeScolaireId, requete.JourSemaine, requete.HeureDebut, requete.HeureFin, requete.Salle);

        repository.Ajouter(creneau);
        await contexte.SaveChangesAsync(ct);
        return creneau.Id;
    }

    public async Task ModifierCreneauAsync(Guid creneauId, ModifierCreneauApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCreneauEdtRepository(contexte);
        var creneau = await repository.ObtenirParIdAsync(creneauId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Créneau introuvable.");

        creneau.Modifier(requete.MatiereId, requete.EnseignantId, requete.JourSemaine, requete.HeureDebut, requete.HeureFin, requete.Salle, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
```

Ajuster les noms de propriétés des DTOs `CreerCreneauApiRequest`/`ModifierCreneauApiRequest` sur les VRAIS noms lus au Step 1 s'ils diffèrent de ce squelette.

- [ ] **Step 6: Build**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client` (SDK 10 : utiliser `~/.dotnet/dotnet build ...` si le `dotnet` du PATH résout une version trop ancienne — vérifier `dotnet --version` d'abord).
Expected: 0 erreur.

- [ ] **Step 7: Preuve de synchro bout-en-bout**

Ajouter à `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs` un test `Un_creneau_edt_cree_hors_ligne_sur_un_appareil_arrive_sur_un_2e_appareil_apres_synchro`, dans l'esprit des tests existants du même fichier (créer un `CreneauEdt` via `LocalCreneauEdtRepository` sur un appareil A, synchroniser, ouvrir un appareil B, synchroniser, vérifier que le créneau y est). Lire un test existant proche (ex. celui sur `Note` ou `TypeFrais`) pour le squelette exact de `ObtenirClientAuthentifieAsync`/`CreerBaseLocale`.

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~Un_creneau_edt_cree_hors_ligne"` (nécessite Docker — vérifier `docker ps` avant).
Expected: PASS.

- [ ] **Step 8: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/LocalCreneauEdtRepository.cs \
  src/GenieSoft.Client/GenieSoft.Client/Services/ServiceCreneauxEdtLocal.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalCreneauEdtRepositoryTests.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "feat(client-data): repository et service locaux pour l'emploi du temps"
```

---

### Task 2: Stages — généralisation du registre + mécanisme de création de table locale

`Stage` est aujourd'hui dans `EntitesArchivablesSansSynchronisation` (`src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs`), PAS dans `EntitesSynchronisables`. Décision confirmée : il rejoint la synchro complète. Cette tâche généralise le registre ET construit le mécanisme réutilisable de création de table locale (jamais fait avant dans ce projet — `EnsureCreated()` ne crée aucune table sur un fichier `.db` déjà existant).

**Files:**
- Move: `src/GenieSoft.Infrastructure/Persistence/Configurations/StageConfiguration.cs` → `src/GenieSoft.Persistence.Commun/Configurations/StageConfiguration.cs`
- Modify: `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs` (ajouter `typeof(Stage)`)
- Modify: `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs` (retirer `typeof(GenieSoft.Domain.Entities.Stage)` de `EntitesArchivablesSansSynchronisation`)
- Create: migration EF sous `src/GenieSoft.Infrastructure/Persistence/Migrations/`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs` (DbSet `Stages`, `ApplyConfiguration(new StageConfiguration())`)
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/MigrationsLocales.cs` (nouvelle étape 3 + mécanisme `CreerTableSiAbsente`)
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/MigrationsLocalesTests.cs`
- Test: `tests/GenieSoft.Domain.Tests/Entities/StageTests.cs` (si le fichier existe déjà, ajouter ; sinon ce n'est pas cette tâche qui le crée — `Stage` a déjà ses tests de domaine du lot précédent, vérifier avant)

**Interfaces:**
- Produit : `EntitesSynchronisables` contient `typeof(Stage)`. `GenieSoftLocalDbContext.Stages` (DbSet). `MigrationsLocales` : méthode privée `CreerTableSiAbsente(DbConnection cx, string script, string table)` réutilisable par les tâches suivantes (5, 6, 7, 8).

- [ ] **Step 1: Lire le patron de généralisation**

`git show 87ce4dd` en entier (config déplacée + registre + migration + interface hybride si besoin — `Stage` n'a pas besoin de `IEntiteHybrideEtablissement`, c'est une `EntiteEtablissement` classique). Lire `src/GenieSoft.Domain/Entities/Stage.cs` et `src/GenieSoft.Infrastructure/Persistence/Configurations/StageConfiguration.cs` en entier avant de les modifier.

- [ ] **Step 2: Écrire le test de généralisation locale (RED)**

```csharp
// tests/GenieSoft.Domain.Tests (ou un test existant du même style) :
[Fact]
public void EntitesSynchronisables_contient_Stage()
{
    Assert.NotNull(EntitesSynchronisables.ObtenirType("stage"));
}
```

Run: `dotnet test tests/GenieSoft.Domain.Tests --filter "FullyQualifiedName~EntitesSynchronisables_contient_Stage"`
Expected: FAIL (`ObtenirType("stage")` retourne `null`).

- [ ] **Step 3: Déplacer StageConfiguration, ajouter au registre, retirer de la liste d'exclusion**

```bash
git mv src/GenieSoft.Infrastructure/Persistence/Configurations/StageConfiguration.cs \
       src/GenieSoft.Persistence.Commun/Configurations/StageConfiguration.cs
```

Changer le namespace en `GenieSoft.Persistence.Commun.Configurations`, ajouter `builder.ConfigurerColonnesSynchronisation();` (voir `src/GenieSoft.Persistence.Commun/Configurations/ConfigurationEntiteBaseExtensions.cs` pour la signature exacte — extension sur `EntityTypeBuilder<TEntite> where TEntite : EntiteBase`).

Dans `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs`, ajouter `typeof(Stage),` dans le tableau `Types` (avant le `];`).

Dans `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs`, retirer la ligne `typeof(GenieSoft.Domain.Entities.Stage),` du tableau `EntitesArchivablesSansSynchronisation` (garder `typeof(GenieSoft.Domain.Entities.GrilleTarifaire)` pour l'instant — traité Tâche 6).

- [ ] **Step 4: Générer la migration EF serveur**

Run: `dotnet ef migrations add GeneraliserSynchronisationStages --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Vérifier le fichier généré : doit ajouter EXACTEMENT les 3 colonnes manquantes (`supprime_le`, `supprime_par_id`, `horodatages_champs` — `est_supprime` existe probablement déjà si `Stage` a déjà un archivage) sur la table `stage`, rien d'autre. Si `dotnet ef` est absent, `dotnet tool install --global dotnet-ef`. Si la génération échoue ou produit un diff inattendu, rapporter BLOCKED plutôt que de forcer.

- [ ] **Step 5: Ajouter le DbSet côté local**

Dans `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs` : ajouter `public DbSet<Stage> Stages => Set<Stage>();` (regrouper près des autres DbSets liés aux élèves/classes, cohérence avec l'ordre existant) et `modelBuilder.ApplyConfiguration(new StageConfiguration());` dans `OnModelCreating`.

- [ ] **Step 6: Écrire le test du mécanisme de création de table (RED)**

```csharp
// src/GenieSoft.Client/GenieSoft.Client.Data.Tests/MigrationsLocalesTests.cs — ajouter :
[Fact]
public async Task Une_base_locale_existante_sans_la_table_stage_la_recoit_apres_Appliquer()
{
    // Fabrique une base "ancienne" : EnsureCreated() sur un modèle où Stage n'existe pas
    // encore n'est pas possible directement (le modèle courant a toujours Stage) — à la
    // place, créer une base fraîche, PUIS supprimer la table stage à la main pour simuler
    // une base d'avant cette tâche, puis appeler MigrationsLocales.Appliquer et vérifier
    // qu'elle est recréée avec les bonnes colonnes.
    var (contexte, chemin) = CreerContexteFrais(); // reprendre le nom réel de l'helper du fichier
    try
    {
        await contexte.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS stage");
        // reculer PRAGMA user_version pour forcer la ré-application de l'étape
        await contexte.Database.ExecuteSqlRawAsync($"PRAGMA user_version = {MigrationsLocales.DerniereVersion - 1}");

        MigrationsLocales.Appliquer(contexte);

        var colonnes = await contexte.Database.SqlQueryRaw<string>("SELECT name FROM pragma_table_info('stage')").ToListAsync(TestContext.Current.CancellationToken);
        Assert.Contains("EtablissementId", colonnes); // vérifier après lecture réelle des noms générés par StageConfiguration (snake_case probable : etablissement_id)
        Assert.Contains("est_supprime", colonnes);
    }
    finally
    {
        await contexte.DisposeAsync();
        File.Delete(chemin);
    }
}
```

Adapter les noms de colonnes attendus (`etablissement_id` vs `EtablissementId`) sur ce que `StageConfiguration.cs` déclare réellement après le Step 3 (les configs partagées utilisent `HasColumnName("snake_case")` explicitement — vérifier avant d'écrire l'assertion).

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~Une_base_locale_existante_sans_la_table_stage"`
Expected: FAIL (la table n'est pas recréée, `DerniereVersion` ne connaît pas encore d'étape 3).

- [ ] **Step 7: Implémenter le mécanisme générique dans MigrationsLocales**

Dans `src/GenieSoft.Client/GenieSoft.Client.Data/MigrationsLocales.cs` :

1. Changer la signature de `Appliquer` pour recevoir le contexte (déjà le cas) et, DANS la méthode, générer le script complet une seule fois via `contexte.Database.GenerateCreateScript()` avant d'entrer dans la boucle des étapes, pour le passer aux étapes qui en ont besoin.
2. Ajouter la méthode privée :

```csharp
private static void CreerTableSiAbsente(DbConnection cx, string scriptCreation, string table)
{
    var tableExiste = Convert.ToInt64(Scalaire(cx,
        $"SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = '{table}'")) > 0;
    if (tableExiste)
    {
        return;
    }

    // GenerateCreateScript() sépare chaque instruction (CREATE TABLE, CREATE INDEX,
    // CREATE UNIQUE INDEX) par une ligne vide — vérifié empiriquement dans ce test,
    // ajuster le séparateur si l'exécution du test montre un format différent.
    var instructions = scriptCreation.Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
    foreach (var instruction in instructions)
    {
        var visePourCetteTable =
            instruction.Contains($"\"{table}\"", StringComparison.Ordinal) &&
            (instruction.TrimStart().StartsWith("CREATE TABLE", StringComparison.Ordinal)
                ? instruction.Contains($"CREATE TABLE \"{table}\"", StringComparison.Ordinal)
                : instruction.TrimStart().StartsWith("CREATE", StringComparison.Ordinal));
        if (visePourCetteTable)
        {
            Executer(cx, instruction.Trim().TrimEnd(';'));
        }
    }
}
```

3. Ajouter l'étape 3 :

```csharp
private static void Etape3(DbConnection cx, string scriptCreation)
{
    CreerTableSiAbsente(cx, scriptCreation, "stage");
}
```

4. Mettre à jour la liste `Etapes` et sa signature pour passer le script aux étapes qui en ont besoin — la façon la plus simple compatible avec la structure existante (`IReadOnlyList<(int Version, Action<DbConnection> Etape)>`) : changer la signature du tuple en `Action<DbConnection, string>` partout (Etape1/Etape2 ignorent simplement le 2e paramètre), et calculer `scriptCreation` une seule fois dans `Appliquer` via `contexte.Database.GenerateCreateScript()` juste avant `BEGIN IMMEDIATE` (lecture pure du modèle, pas besoin de connexion ouverte pour ça). Adapter chaque appel `etape(connexion)` en `etape(connexion, scriptCreation)`.

- [ ] **Step 8: Lancer le test, ajuster le format de séparation si besoin, confirmer GREEN**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~MigrationsLocalesTests"`
Expected: tous PASS, y compris les tests existants (idempotence, base fraîche, concurrence, base en retard). Si le format réel de séparation des instructions de `GenerateCreateScript()` diffère de l'hypothèse du Step 7 (ex. simple `\n` sans ligne vide), l'ajuster ici — c'est le point du test.

- [ ] **Step 9: Build complet de la pile serveur**

Run: `dotnet build src/GenieSoft.Infrastructure && dotnet build src/GenieSoft.Api`
Expected: 0 erreur.

- [ ] **Step 10: Commit**

```bash
git add src/GenieSoft.Persistence.Commun/Configurations/StageConfiguration.cs \
  src/GenieSoft.Domain/Common/EntitesSynchronisables.cs \
  src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs \
  src/GenieSoft.Infrastructure/Persistence/Migrations/ \
  src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data/MigrationsLocales.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data.Tests/MigrationsLocalesTests.cs
git commit -m "feat(sync): généralise le registre à Stage, ajoute la création de table locale neuve"
```

---

### Task 3: Stages — LocalStageRepository + ServiceStagesLocal

Même patron que la Tâche 1, appliqué à `Stage`.

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalStageRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceStagesLocal.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalStageRepositoryTests.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Implémente `GenieSoft.Domain.Interfaces.IStageRepository` : `ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct)`, `ObtenirTousAsync(Guid etablissementId, CancellationToken ct)`, `Ajouter(Stage stage)`.
- `ServiceStagesLocal` implémente `GenieSoft.Client.Services.IStageRepository` (`Services/IStageRepository.cs`) : `ObtenirStagesAsync(Guid? eleveId, Guid? classeId, Guid? anneeScolaireId, CancellationToken ct)`, `CreerStageAsync(CreerStageApiRequest requete, CancellationToken ct)`, `ModifierStageAsync(Guid stageId, ModifierStageApiRequest requete, CancellationToken ct)`, `ArchiverStageAsync(Guid stageId, CancellationToken ct)`.
- Consomme : `Stage(Guid etablissementId, Guid eleveId, Guid classeId, Guid anneeScolaireId, string nomEntreprise, string? adresseEntreprise, string themeStage, Guid enseignantTuteurId, string nomMaitreStage, string? telephoneMaitreStage, string? emailMaitreStage, DateTime dateDebut, DateTime dateFin, decimal noteSur = 20)`, `Modifier(string nomEntreprise, string? adresseEntreprise, string themeStage, Guid enseignantTuteurId, string nomMaitreStage, string? telephoneMaitreStage, string? emailMaitreStage, DateTime dateDebut, DateTime dateFin, decimal? noteFinale, string? appreciation, DateTime maintenant)`. Pour `ArchiverStageAsync` : lire comment le serveur archive un `Stage` (`grep -rn "MarquerSupprime\|EstSupprime" src/GenieSoft.Domain/Entities/Stage.cs src/GenieSoft.Application` avant d'écrire — `EntiteBase` porte probablement `MarquerSupprime(Guid? supprimePar, DateTime maintenant)`, vérifier la signature réelle).

- [ ] **Step 1: Lire le patron** — `LocalPaiementRepository.cs`, `ServicePaiementsLocal.cs` (pour le motif multi-méthode), `ServiceStages.cs` (HTTP, à égaler), `IStageRepository.cs` (client), `EntiteBase.cs` (méthode d'archivage réelle).

- [ ] **Step 2: Test du repository (RED)** — même forme que Task 1 Step 2, avec un `Stage` complet (les 14 paramètres du constructeur — utiliser des valeurs de test simples : `dateDebut`/`dateFin` deux `DateTime` espacées, `noteSur` par défaut).

- [ ] **Step 3: Implémenter LocalStageRepository** — même forme que `LocalCreneauEdtRepository` (Task 1 Step 3), adapté à `Stage`/`IStageRepository`.

- [ ] **Step 4: GREEN sur le repository**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~LocalStageRepositoryTests"`

- [ ] **Step 5: Implémenter ServiceStagesLocal** — 4 méthodes (lister/créer/modifier/archiver), même style que `ServicePaiementsLocal`/`ServiceTypesEvaluationLocal`. Mapper les DTOs `StageApiDto`/`CreerStageApiRequest`/`ModifierStageApiRequest` (lus au Step 1) vers le constructeur/`Modifier` de `Stage`.

- [ ] **Step 6: Build**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client`

- [ ] **Step 7: Preuve de synchro bout-en-bout** — `Un_stage_cree_hors_ligne_sur_un_appareil_arrive_sur_un_2e_appareil_apres_synchro`, même forme que Task 1 Step 7.

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~Un_stage_cree_hors_ligne"`

- [ ] **Step 8: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/LocalStageRepository.cs \
  src/GenieSoft.Client/GenieSoft.Client/Services/ServiceStagesLocal.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalStageRepositoryTests.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "feat(client-data): repository et service locaux pour les stages"
```

---

### Task 4: Paramètres — 6 entités déjà synchronisées (groupe A)

`Filiere`, `TypeFiliere`, `TypeFrais`, `PeriodeFrais`, `Appareil`, `EtablissementCycleActif` sont déjà dans `EntitesSynchronisables` avec configuration déjà partagée — aucune migration. `EtablissementCycleActif` n'a AUCUNE interface/service client existant (contrairement aux 5 autres) : à créer entièrement.

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalFiliereRepository.cs`, `LocalTypeFiliereRepository.cs`, `LocalTypeFraisRepository.cs`, `LocalPeriodeFraisRepository.cs`, `LocalAppareilRepository.cs`, `LocalEtablissementCycleActifRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceFilieresLocal.cs`, `ServiceTypesFilieresLocal.cs`, `ServiceTypesFraisLocal.cs`, `ServicePeriodesFraisLocal.cs`, `ServiceAppareilsLocal.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/IEtablissementCycleActifRepository.cs` (nouvelle interface client, `EtablissementCycleActif` n'en a pas)
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEtablissementsCyclesActifsLocal.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalFiliereRepositoryTests.cs` (+ 5 fichiers jumeaux, un par entité)

**Interfaces (Domain, toutes existantes, ne jamais recréer) :**
- `IFiliereRepository` : `ObtenirParIdAsync(Guid id, Guid etablissementId, ct)`, `ObtenirToutesAsync(Guid etablissementId, ct)`, `Ajouter(Filiere)`.
- `ITypeFiliereRepository` : `ObtenirParIdAsync(Guid id, ct)`, `ObtenirTousAsync(Guid? etablissementId, ct)`, `Ajouter(TypeFiliere)`.
- `ITypeFraisRepository` : `ObtenirParIdAsync(Guid id, ct)`, `ObtenirTousAsync(Guid? etablissementId, ct)`, `Ajouter(TypeFrais)`.
- `IPeriodeFraisRepository` : `ObtenirParIdAsync(Guid id, ct)`, `ObtenirTousAsync(Guid? etablissementId, ct)`, `Ajouter(PeriodeFrais)`.
- `IAppareilRepository` : `ObtenirParIdAsync(Guid id, Guid etablissementId, ct)`, `ObtenirTousAsync(Guid etablissementId, ct)`, `Ajouter(Appareil)`.
- `IEtablissementCycleActifRepository` : `ObtenirParCycleAsync(Guid etablissementId, Cycle cycle, ct)`, `ObtenirTousAsync(Guid etablissementId, ct)`, `Ajouter(EtablissementCycleActif)`.

**Interfaces (Client, existantes sauf EtablissementCycleActif) :**
- `Services/ServiceFilieres.cs` → `IFiliereRepository` (client) : `ObtenirFilieresAsync(ct)`, `CreerFiliereAsync(CreerFiliereApiRequest, ct)`, `ModifierFiliereAsync(Guid, ModifierFiliereApiRequest, ct)`, `ArchiverFiliereAsync(Guid, ct)`.
- `Services/ServiceTypesFilieres.cs` → `ITypeFiliereRepository` (client) : `ObtenirTypesFilieresAsync(ct)`, `CreerTypeFiliereAsync(CreerTypeFiliereApiRequest, ct)`.
- `Services/ITypeFraisRepository.cs` (client) : `ObtenirTypesFraisAsync(ct)`, `CreerTypeFraisAsync(CreerTypeFraisApiRequest, ct)`.
- `Services/IPeriodeFraisRepository.cs` (client) : `ObtenirPeriodesFraisAsync(ct)`, `CreerPeriodeFraisAsync(CreerPeriodeFraisApiRequest, ct)`.
- `Services/IAppareilRepository.cs` (client) : `ObtenirAppareilsAsync(ct)` — lecture seule, aucune création côté Paramètres (un appareil se crée implicitement à sa première synchro).
- `IEtablissementCycleActifRepository` (client, À CRÉER) : mirror minimal de l'interface Domain, adapté au style client — `Task<IReadOnlyList<EtablissementCycleActifApiDto>> ObtenirCyclesActifsAsync(CancellationToken ct)`, `Task<Guid> ActiverCycleAsync(ActiverCycleApiRequest requete, CancellationToken ct)`. DTOs à créer dans le même fichier que `ServiceEtablissementsCyclesActifsLocal` n'existant pas côté HTTP — SEULEMENT la version locale existera pour cette entité tant que le collègue n'a pas construit d'écran dessus ; ne pas construire de version HTTP (hors périmètre : Client/ViewModels/Views).

- [ ] **Step 1: Lire le patron pour chaque entité**

Pour chacune des 6 : lire l'entité Domain (`src/GenieSoft.Domain/Entities/<Entité>.cs`), son interface Domain (`src/GenieSoft.Domain/Interfaces/I<Entité>Repository.cs`), son interface + service HTTP client s'ils existent (fichiers listés ci-dessus). Lire `LocalTypeEvaluationRepository.cs` et `ServiceTypesEvaluationLocal.cs` en entier (patron `ObtenirParIdAsync(Guid, ct)` sans `etablissementId` en paramètre séparé pour les entités hybrides système/établissement — `TypeFiliere`, `TypeFrais`, `PeriodeFrais` suivent EXACTEMENT cette forme ; `Filiere`, `Appareil`, `EtablissementCycleActif` sont des `EntiteEtablissement` classiques, suivre plutôt `LocalCreneauEdtRepository`/`LocalPaiementRepository`).

- [ ] **Step 2: Test + implémentation LocalFiliereRepository (RED puis GREEN)**

Même forme que Task 1 Steps 2-4, adaptée à `Filiere(Guid etablissementId, string nom, Guid typeFiliereId)` / `IFiliereRepository` (`ObtenirParIdAsync(id, etablissementId, ct)`, `ObtenirToutesAsync(etablissementId, ct)` — attention au nom `ObtenirToutesAsync`, pas `ObtenirTousAsync`, vérifié dans l'interface réelle).

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~LocalFiliereRepositoryTests"`

- [ ] **Step 3: Test + implémentation LocalTypeFiliereRepository (RED puis GREEN)**

Forme `LocalTypeEvaluationRepository` (copie quasi 1:1, `ObtenirTousAsync(Guid? etablissementId, ct)` avec `t.EtablissementId == null || t.EtablissementId == etablissementId`), adaptée à `TypeFiliere(string code, string nom, bool systeme, Guid? etablissementId)`.

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~LocalTypeFiliereRepositoryTests"`

- [ ] **Step 4: Test + implémentation LocalTypeFraisRepository (RED puis GREEN)**

Même forme que Step 3, adaptée à `TypeFrais(string nom, string? code, bool obligatoire, bool recurrent, decimal? montantDefaut, bool systeme, Guid? etablissementId)`.

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~LocalTypeFraisRepositoryTests"`

- [ ] **Step 5: Test + implémentation LocalPeriodeFraisRepository (RED puis GREEN)**

Même forme que Step 3, adaptée à `PeriodeFrais(string code, string libelle, bool systeme, Guid? etablissementId)`.

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~LocalPeriodeFraisRepositoryTests"`

- [ ] **Step 6: Test + implémentation LocalAppareilRepository (RED puis GREEN)**

Forme `LocalCreneauEdtRepository`, adaptée à `Appareil(Guid etablissementId, string nomAppareil, string typeAppareil)` / `IAppareilRepository`.

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~LocalAppareilRepositoryTests"`

- [ ] **Step 7: Test + implémentation LocalEtablissementCycleActifRepository (RED puis GREEN)**

Adaptée à `EtablissementCycleActif(Guid etablissementId, Cycle cycle, DateTime? dateActivation = null)` / `IEtablissementCycleActifRepository` (`ObtenirParCycleAsync(etablissementId, cycle, ct)` au lieu de `ObtenirParIdAsync` — c'est une clé composite établissement+cycle, pas un id direct).

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~LocalEtablissementCycleActifRepositoryTests"`

- [ ] **Step 8: Implémenter les 5 services locaux avec contrepartie HTTP** (`ServiceFilieresLocal`, `ServiceTypesFilieresLocal`, `ServiceTypesFraisLocal`, `ServicePeriodesFraisLocal`, `ServiceAppareilsLocal`)

Même style que `ServiceTypesEvaluationLocal`/`ServicePaiementsLocal`, chacun implémentant l'interface CLIENT déjà existante listée plus haut, mappant les DTOs déjà définis dans les fichiers `Service*.cs` HTTP correspondants (les lire avant d'écrire — noms de propriétés exacts, ne pas deviner). `ServiceAppareilsLocal` n'a qu'une seule méthode (`ObtenirAppareilsAsync`, lecture seule).

- [ ] **Step 9: Créer l'interface client IEtablissementCycleActifRepository + ServiceEtablissementsCyclesActifsLocal**

```csharp
// src/GenieSoft.Client/GenieSoft.Client/Services/IEtablissementCycleActifRepository.cs
namespace GenieSoft.Client.Services;

public interface IEtablissementCycleActifRepository
{
    Task<IReadOnlyList<EtablissementCycleActifApiDto>> ObtenirCyclesActifsAsync(CancellationToken ct);
    Task<Guid> ActiverCycleAsync(ActiverCycleApiRequest requete, CancellationToken ct);
}

public sealed record EtablissementCycleActifApiDto(Guid Id, CycleApi Cycle, DateTime? DateActivation);
public sealed record ActiverCycleApiRequest(CycleApi Cycle);

public enum CycleApi { Primaire, College, Lycee } // ORDRE DOIT correspondre exactement à GenieSoft.Domain.Enums.Cycle — vérifier l'enum réel avant d'écrire, ne pas deviner l'ordre ni les noms
```

Puis `ServiceEtablissementsCyclesActifsLocal : IEtablissementCycleActifRepository` (`Client/Services/`), même style que les autres `*Local`. Aucune version HTTP à créer (hors périmètre, pas d'écran encore).

- [ ] **Step 10: Build**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client`
Expected: 0 erreur.

- [ ] **Step 11: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/Local*Repository.cs \
  src/GenieSoft.Client/GenieSoft.Client/Services/*Local.cs \
  src/GenieSoft.Client/GenieSoft.Client/Services/IEtablissementCycleActifRepository.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data.Tests/Local*RepositoryTests.cs
git commit -m "feat(client-data): repositories et services locaux pour Filiere/TypeFiliere/TypeFrais/PeriodeFrais/Appareil/EtablissementCycleActif"
```

---

### Task 5: Paramètres — EtablissementTypeEnseignementActif (groupe B)

Configuration déjà dans `Persistence.Commun`, mais PAS dans `EntitesSynchronisables` — état intermédiaire laissé par une session précédente.

**Files:**
- Modify: `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs` (ajouter `typeof(EtablissementTypeEnseignementActif)`)
- Create: migration EF sous `src/GenieSoft.Infrastructure/Persistence/Migrations/`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs` (DbSet + `ApplyConfiguration`)
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/MigrationsLocales.cs` (étape 4, réutilise `CreerTableSiAbsente` construit Tâche 2)
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalEtablissementTypeEnseignementActifRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEtablissementTypesEnseignementLocal.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalEtablissementTypeEnseignementActifRepositoryTests.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- `IEtablissementTypeEnseignementActifRepository` (Domain) : `ObtenirParTypeAsync(Guid etablissementId, TypeEnseignement typeEnseignement, ct)`, `ObtenirTousAsync(Guid etablissementId, ct)`, `Ajouter(EtablissementTypeEnseignementActif)`.
- `IEtablissementTypeEnseignementRepository` (client, note le nom SANS "Actif" — `Services/ServiceEtablissementTypesEnseignement.cs`) : `ObtenirTypesEnseignementActifsAsync(ct)`, `ActiverTypeEnseignementAsync(ActiverTypeEnseignementApiRequest requete, ct)`. DTOs : `TypeEnseignementActifApiDto(Guid Id, TypeEnseignementApi TypeEnseignement, DateTime? DateActivation)`, `ActiverTypeEnseignementApiRequest(TypeEnseignementApi TypeEnseignement)` — déjà définis, les réutiliser.
- Consomme : `EtablissementTypeEnseignementActif(Guid etablissementId, TypeEnseignement typeEnseignement, DateTime? dateActivation = null)`.

- [ ] **Step 1: Lire le patron** — `EtablissementTypeEnseignementActif.cs`, `EtablissementTypeEnseignementActifConfiguration.cs` (déjà dans Persistence.Commun — vérifier si `ConfigurerColonnesSynchronisation()` y est déjà appelée ou s'il faut l'ajouter), `IEtablissementTypeEnseignementActifRepository.cs`, `ServiceEtablissementTypesEnseignement.cs`.

- [ ] **Step 2: Test registre (RED)** — même forme que Task 2 Step 2, `EntitesSynchronisables.ObtenirType("etablissementtypeenseignementactif")`.

- [ ] **Step 3: Ajouter au registre + vérifier ConfigurerColonnesSynchronisation**

Ajouter `typeof(EtablissementTypeEnseignementActif),` dans `EntitesSynchronisables.cs`. Si `ConfigurerColonnesSynchronisation()` manque dans `EtablissementTypeEnseignementActifConfiguration.cs`, l'ajouter (probable, puisque l'entité n'était pas encore dans le registre au moment où sa config a été écrite).

- [ ] **Step 4: Migration EF serveur**

Run: `dotnet ef migrations add GeneraliserSynchronisationTypeEnseignementActif --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`

- [ ] **Step 5: DbSet local + étape MigrationsLocales**

`public DbSet<EtablissementTypeEnseignementActif> EtablissementsTypesEnseignementActifs => Set<EtablissementTypeEnseignementActif>();` + `ApplyConfiguration`. Ajouter `Etape4` dans `MigrationsLocales.cs` : `CreerTableSiAbsente(cx, scriptCreation, "etablissement_type_enseignement_actif")` — vérifier le nom réel de table généré par la config (probable `etablissement_type_enseignement_actif`, à confirmer par `grep ToTable` dans le fichier de configuration).

- [ ] **Step 6: Test du mécanisme de table (GREEN)** — même forme que Task 2 Step 6-8.

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~MigrationsLocalesTests"`

- [ ] **Step 7: Repository + service locaux (RED puis GREEN)** — même forme que Task 1/3, adaptée à `IEtablissementTypeEnseignementActifRepository`/`IEtablissementTypeEnseignementRepository`.

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~LocalEtablissementTypeEnseignementActifRepositoryTests"`

- [ ] **Step 8: Build**

Run: `dotnet build src/GenieSoft.Infrastructure && dotnet build src/GenieSoft.Client/GenieSoft.Client`

- [ ] **Step 9: Preuve de synchro bout-en-bout** — `Un_type_enseignement_actif_cree_hors_ligne_sur_un_appareil_arrive_sur_un_2e_appareil_apres_synchro`.

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~Un_type_enseignement_actif_cree_hors_ligne"`

- [ ] **Step 10: Commit**

```bash
git add src/GenieSoft.Domain/Common/EntitesSynchronisables.cs \
  src/GenieSoft.Persistence.Commun/Configurations/EtablissementTypeEnseignementActifConfiguration.cs \
  src/GenieSoft.Infrastructure/Persistence/Migrations/ \
  src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data/MigrationsLocales.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data/LocalEtablissementTypeEnseignementActifRepository.cs \
  src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEtablissementTypesEnseignementLocal.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalEtablissementTypeEnseignementActifRepositoryTests.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "feat(sync): généralise le registre à EtablissementTypeEnseignementActif, ajoute repository et service locaux"
```

---

### Task 6: Paramètres — GrilleTarifaire (groupe C)

Décision confirmée : rejoint `EntitesSynchronisables`. Sort de `EntitesArchivablesSansSynchronisation` (`GenieSoftDbContext.cs`).

**Files:**
- Move: `src/GenieSoft.Infrastructure/Persistence/Configurations/GrilleTarifaireConfiguration.cs` → `src/GenieSoft.Persistence.Commun/Configurations/`
- Modify: `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs`, `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs` (retirer de `EntitesArchivablesSansSynchronisation`, cette liste devient vide — envisager de la garder telle quelle avec un commentaire à jour plutôt que de la supprimer, sauf si plus aucune entité ne l'utilise : vérifier avant de décider)
- Create: migration EF
- Modify: `GenieSoftLocalDbContext.cs`, `MigrationsLocales.cs` (étape 5)
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalGrilleTarifaireRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceGrillesTarifairesLocal.cs`
- Test: `LocalGrilleTarifaireRepositoryTests.cs`, `SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- `IGrilleTarifaireRepository` (Domain) : `ObtenirParCombinaisonAsync(etablissementId, typeFraisId, periodeFraisId, secteur, typeEnseignement, ct)`, `ObtenirParIdAsync(id, etablissementId, ct)`, `ObtenirToutesAsync(etablissementId, ct)`, `Ajouter(GrilleTarifaire)`.
- `IGrilleTarifaireRepository` (client, `ServiceGrillesTarifaires.cs`) : `ObtenirGrillesTarifairesAsync(ct)`, `CreerGrilleTarifaireAsync(CreerGrilleTarifaireApiRequest, ct)`, `ModifierGrilleTarifaireAsync(Guid, ModifierGrilleTarifaireApiRequest, ct)`, `ArchiverGrilleTarifaireAsync(Guid, ct)`. **Le DTO `GrilleTarifaireApiDto` porte des champs dénormalisés (`TypeFraisNom`, `PeriodeFraisLibelle`) absents de l'entité Domain** — le service local doit les résoudre lui-même en chargeant `TypeFrais`/`PeriodeFrais` via `LocalTypeFraisRepository`/`LocalPeriodeFraisRepository` (déjà écrits Tâche 4) plutôt que de les stocker sur `GrilleTarifaire`.
- Consomme : `GrilleTarifaire(Guid etablissementId, Guid typeFraisId, Guid periodeFraisId, Secteur secteur, TypeEnseignement typeEnseignement, decimal montant)`, `Modifier(decimal montant, DateTime maintenant)`.

- [ ] **Step 1: Lire le patron** — `GrilleTarifaire.cs`, `GrilleTarifaireConfiguration.cs`, `IGrilleTarifaireRepository.cs` (Domain + client), `ServiceGrillesTarifaires.cs` en entier (pour voir comment le HTTP résout déjà `TypeFraisNom`/`PeriodeFraisLibelle` côté serveur — probablement une jointure dans le handler `Application`, à reproduire côté local avec les repositories déjà en place).

- [ ] **Step 2-6: Même séquence que Task 2 (registre + migration + DbSet + étape MigrationsLocales), adaptée à GrilleTarifaire**

Répéter Task 2 Steps 2-8 pour `GrilleTarifaire` : test registre RED, déplacement config + `ConfigurerColonnesSynchronisation()` + retrait de `EntitesArchivablesSansSynchronisation` + ajout à `EntitesSynchronisables`, migration EF (`GeneraliserSynchronisationGrilleTarifaire`), DbSet + `ApplyConfiguration`, `Etape5` dans `MigrationsLocales.cs` (`CreerTableSiAbsente(cx, scriptCreation, "grille_tarifaire")` — vérifier le nom réel de table).

Run à chaque étape correspondante : adapter les commandes de Task 2 en remplaçant `stage`/`Stage` par `grille_tarifaire`/`GrilleTarifaire`.

- [ ] **Step 7: Repository local (RED puis GREEN)**

Forme `LocalCreneauEdtRepository`, avec en plus la méthode `ObtenirParCombinaisonAsync` (utile pour éviter les doublons à la création, comme côté serveur).

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~LocalGrilleTarifaireRepositoryTests"`

- [ ] **Step 8: Service local avec résolution des noms dénormalisés**

```csharp
public async Task<IReadOnlyList<GrilleTarifaireApiDto>> ObtenirGrillesTarifairesAsync(CancellationToken ct)
{
    await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
    var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
    var grilles = await new LocalGrilleTarifaireRepository(contexte).ObtenirToutesAsync(etablissementId, ct);
    var typesFrais = await new LocalTypeFraisRepository(contexte).ObtenirTousAsync(etablissementId, ct);
    var periodesFrais = await new LocalPeriodeFraisRepository(contexte).ObtenirTousAsync(etablissementId, ct);

    return grilles.Select(g => new GrilleTarifaireApiDto(
        g.Id, g.TypeFraisId, typesFrais.First(t => t.Id == g.TypeFraisId).Nom,
        g.PeriodeFraisId, periodesFrais.First(p => p.Id == g.PeriodeFraisId).Libelle,
        (SecteurApi)g.Secteur, (TypeEnseignementApi)g.TypeEnseignement, g.Montant)).ToList();
}
```
Vérifier que `SecteurApi`/`TypeEnseignementApi` (enums client déjà existants, `ServiceGrillesTarifaires.cs`/`ServiceEtablissement.cs`) ont bien le même ordre que `Secteur`/`TypeEnseignement` (Domain) avant de caster — sinon mapper explicitement valeur par valeur.

- [ ] **Step 9: Build**

Run: `dotnet build src/GenieSoft.Infrastructure && dotnet build src/GenieSoft.Client/GenieSoft.Client`

- [ ] **Step 10: Preuve de synchro bout-en-bout**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~Une_grille_tarifaire_creee_hors_ligne"`

- [ ] **Step 11: Commit**

```bash
git add src/GenieSoft.Persistence.Commun/Configurations/GrilleTarifaireConfiguration.cs \
  src/GenieSoft.Domain/Common/EntitesSynchronisables.cs \
  src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs \
  src/GenieSoft.Infrastructure/Persistence/Migrations/ \
  src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data/MigrationsLocales.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data/LocalGrilleTarifaireRepository.cs \
  src/GenieSoft.Client/GenieSoft.Client/Services/ServiceGrillesTarifairesLocal.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalGrilleTarifaireRepositoryTests.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "feat(sync): généralise le registre à GrilleTarifaire, ajoute repository et service locaux"
```

---

### Task 7: Paramètres — Etablissement (groupe C, cas particulier)

`Etablissement` n'est PAS une `EntiteEtablissement` — c'est `EntiteBase` avec `Id == EtablissementId` partout ailleurs. Une seule ligne par établissement. Configuration encore dans `Infrastructure`.

**Files:**
- Move: `src/GenieSoft.Infrastructure/Persistence/Configurations/EtablissementConfiguration.cs` → `src/GenieSoft.Persistence.Commun/Configurations/`
- Modify: `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs`
- Create: migration EF
- Modify: `GenieSoftLocalDbContext.cs`, `MigrationsLocales.cs` (étape 6)
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalEtablissementRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEtablissementLocal.cs`
- Test: `LocalEtablissementRepositoryTests.cs`, `SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- `IEtablissementRepository` (Domain) : `ObtenirParIdAsync(Guid id, CancellationToken ct)` (PAS de second paramètre `etablissementId` — l'id EST l'établissement), `void Ajouter(Etablissement)`.
- `IEtablissementRepository` (client, `ServiceEtablissement.cs`) : `ObtenirEtablissementAsync(ct)` (aucun paramètre — toujours celui de `ConfigurationClient.Actuelle.EtablissementId`), `ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest, ct)`, `ModifierParametresAcademiquesAsync(ModifierParametresAcademiquesEtablissementApiRequest, ct)`.
- Consomme : `Etablissement(Guid paysId, string nom, Secteur secteur)`, `ModifierIdentite(string nom, string? ville, string? region, string? telephone, string? email, string? logoUrl, string? nomSignataire, string? fonctionSignataire, string? numeroAgrement, DateTime maintenant)`, `ModifierParametresAcademiques(decimal seuilMoyennePassage, int delaiJustificationAbsenceJours, int capaciteMaxClasse, bool blocageBulletinSiImpaye, bool generationMatriculeAutomatique, DateTime maintenant)`.

- [ ] **Step 1: Lire le patron** — `Etablissement.cs`, `EtablissementConfiguration.cs`, `IEtablissementRepository.cs` (Domain + client), `ServiceEtablissement.cs` en entier, `ConfigurationClient.cs` (déjà lu en recherche : `Actuelle.EtablissementId`).

- [ ] **Step 2-6: Registre + migration + DbSet + MigrationsLocales, même séquence que Task 2**

`typeof(Etablissement)` dans `EntitesSynchronisables.cs`. **Attention** : `Etablissement` n'était dans AUCUNE des deux listes (`EntitesSynchronisables` ni `EntitesArchivablesSansSynchronisation`) avant cette tâche — pas de retrait à faire dans `GenieSoftDbContext.cs`, juste l'ajout au registre. Migration EF `GeneraliserSynchronisationEtablissement`. DbSet `Etablissements`. `Etape6` dans `MigrationsLocales.cs` : `CreerTableSiAbsente(cx, scriptCreation, "etablissement")`.

- [ ] **Step 7: Test + implémentation LocalEtablissementRepository (RED puis GREEN)**

```csharp
public sealed class LocalEtablissementRepository : IEtablissementRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalEtablissementRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Etablissement?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.Etablissements.SingleOrDefaultAsync(e => e.Id == id, ct);

    public void Ajouter(Etablissement etablissement) => _contexte.Etablissements.Add(etablissement);
}
```

Test : créer un `Etablissement` (le constructeur assigne `Id` lui-même — capturer `etablissement.Id` après construction, PAS un Guid inventé séparément), l'ajouter, `SaveChangesAsync`, `ObtenirParIdAsync(etablissement.Id, ct)` doit le retrouver.

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~LocalEtablissementRepositoryTests"`

- [ ] **Step 8: Service local — toujours scopé à ConfigurationClient.Actuelle.EtablissementId**

```csharp
public sealed class ServiceEtablissementLocal : IEtablissementRepository
{
    public async Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEtablissementRepository(contexte);
        var etablissement = await repository.ObtenirParIdAsync(ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Établissement introuvable en local — synchronisez d'abord.");

        return new EtablissementApiDto(
            etablissement.Id, etablissement.Nom, (SecteurApi)etablissement.Secteur, etablissement.Ville, etablissement.Region,
            etablissement.Telephone, etablissement.Email, etablissement.LogoUrl, etablissement.NomSignataire,
            etablissement.FonctionSignataire, etablissement.NumeroAgrement, etablissement.SeuilMoyennePassage,
            etablissement.DelaiJustificationAbsenceJours, etablissement.CapaciteMaxClasse,
            etablissement.BlocageBulletinSiImpaye, etablissement.GenerationMatriculeAutomatique);
    }

    public async Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEtablissementRepository(contexte);
        var etablissement = await repository.ObtenirParIdAsync(ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Établissement introuvable en local — synchronisez d'abord.");

        etablissement.ModifierIdentite(requete.Nom, requete.Ville, requete.Region, requete.Telephone, requete.Email,
            requete.LogoUrl, requete.NomSignataire, requete.FonctionSignataire, requete.NumeroAgrement, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ModifierParametresAcademiquesAsync(ModifierParametresAcademiquesEtablissementApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEtablissementRepository(contexte);
        var etablissement = await repository.ObtenirParIdAsync(ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Établissement introuvable en local — synchronisez d'abord.");

        etablissement.ModifierParametresAcademiques(requete.SeuilMoyennePassage, requete.DelaiJustificationAbsenceJours,
            requete.CapaciteMaxClasse, requete.BlocageBulletinSiImpaye, requete.GenerationMatriculeAutomatique, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
```

Ajuster les noms de propriétés de `ModifierIdentiteEtablissementApiRequest`/`ModifierParametresAcademiquesEtablissementApiRequest` sur les vrais noms lus au Step 1 s'ils diffèrent.

**Point notable, à ne PAS corriger dans cette tâche** : `ObtenirEtablissementAsync` lève si l'établissement n'est pas encore arrivé en local (avant la toute première synchro complète d'un nouvel appareil). C'est un comportement attendu — l'établissement lui-même doit être créé côté serveur à l'amorçage puis descendre par synchro comme toute autre entité ; aucun repli ni création locale préventive.

- [ ] **Step 9: Build**

Run: `dotnet build src/GenieSoft.Infrastructure && dotnet build src/GenieSoft.Client/GenieSoft.Client`

- [ ] **Step 10: Preuve de synchro bout-en-bout**

`Un_etablissement_modifie_sur_un_appareil_arrive_sur_un_2e_appareil_apres_synchro` — attention, `Etablissement` est créé côté serveur à l'amorçage (`POST api/amorcage/etablissement`), pas par un repository local ; le test doit donc partir d'un établissement déjà existant côté serveur (comme le fait `ObtenirClientAuthentifieAsync` dans les tests existants), le modifier via `LocalEtablissementRepository` sur l'appareil A APRÈS une première synchro qui l'a fait descendre, puis vérifier que la modification arrive sur l'appareil B.

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~Un_etablissement_modifie_sur_un_appareil"`

- [ ] **Step 11: Commit**

```bash
git add src/GenieSoft.Persistence.Commun/Configurations/EtablissementConfiguration.cs \
  src/GenieSoft.Domain/Common/EntitesSynchronisables.cs \
  src/GenieSoft.Infrastructure/Persistence/Migrations/ \
  src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data/MigrationsLocales.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data/LocalEtablissementRepository.cs \
  src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEtablissementLocal.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalEtablissementRepositoryTests.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "feat(sync): généralise le registre à Etablissement, ajoute repository et service locaux (une ligne par établissement)"
```

---

### Task 8: Examens — SessionExamen + CandidatExamen

Aucune des deux entités n'est dans `EntitesSynchronisables` ni dans `EntitesArchivablesSansSynchronisation` — généralisation complète des deux ensemble (relation maître-détail, comme `Paiement`/`Recu` au sous-projet 2 lot 4). Pas de client-side `ICandidatExamenRepository` séparé — les opérations candidat sont pliées dans `ISessionExamenRepository` (client).

**Files:**
- Move: `src/GenieSoft.Infrastructure/Persistence/Configurations/SessionExamenConfiguration.cs`, `CandidatExamenConfiguration.cs` → `src/GenieSoft.Persistence.Commun/Configurations/`
- Modify: `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs` (les deux `typeof`)
- Create: UNE migration EF pour les deux
- Modify: `GenieSoftLocalDbContext.cs`, `MigrationsLocales.cs` (étape 7, deux tables)
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalSessionExamenRepository.cs`, `LocalCandidatExamenRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceSessionsExamenLocal.cs`
- Test: `LocalSessionExamenRepositoryTests.cs`, `LocalCandidatExamenRepositoryTests.cs`, `SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- `ISessionExamenRepository` (Domain) : `ObtenirParIdAsync(id, etablissementId, ct)`, `ObtenirTousAsync(etablissementId, ct)`, `Ajouter(SessionExamen)`.
- `ICandidatExamenRepository` (Domain) : `ObtenirParIdAsync(id, etablissementId, ct)`, `ObtenirParSessionAsync(sessionExamenId, etablissementId, ct)`, `Ajouter(CandidatExamen)`.
- `ISessionExamenRepository` (client, `ServiceSessionsExamen.cs`, PAS de `ICandidatExamenRepository` client séparé — tout est ici) : `ObtenirSessionsExamenAsync(ct)`, `ObtenirCandidatsAsync(sessionId, ct)`, `CreerSessionExamenAsync(CreerSessionExamenApiRequest, ct)`, `ExporterListeCandidatsAsync(sessionId, ct)`, `MarquerCandidatsConvoquesAsync(sessionId, ct)`, `EnregistrerResultatCandidatAsync(sessionId, candidatId, ResultatExamenApi resultat, ct)`.
- Consomme : `SessionExamen(Guid etablissementId, TypeExamen type, Guid anneeScolaireId)`, `Exporter(DateTime maintenant)`, `MarquerConvoques(DateTime maintenant)`, `MarquerResultatsRecus(DateTime maintenant)` ; `CandidatExamen(Guid etablissementId, Guid sessionExamenId, Guid eleveId, Guid classeId)`, `DefinirResultat(ResultatExamen resultat, DateTime maintenant)`.
- **`CreerSessionExamenAsync` prend une LISTE de `ClasseIds`** — côté serveur, ça crée probablement une `SessionExamen` PUIS un `CandidatExamen` par élève de ces classes. Lire le handler serveur `CreerSessionExamenHandler` (`src/GenieSoft.Application/`) avant d'écrire l'équivalent local, pour reproduire EXACTEMENT la même logique de peuplement des candidats (quels élèves sont inclus — tous les inscrits actifs de la classe, probablement, à vérifier dans le code, pas supposé).

- [ ] **Step 1: Lire le patron** — `SessionExamen.cs`, `CandidatExamen.cs`, leurs configs, `ISessionExamenRepository.cs`/`ICandidatExamenRepository.cs` (Domain), `ServiceSessionsExamen.cs` (client, en entier), et le handler serveur `CreerSessionExamenHandler.cs` (`src/GenieSoft.Application/`, chercher son dossier exact avec `find src/GenieSoft.Application -iname "CreerSessionExamenHandler.cs"`) pour la logique de peuplement des candidats. Lire aussi `LocalPaiementRepository.cs`/`ServicePaiementsLocal.cs` (patron multi-entités liées dans une transaction).

- [ ] **Step 2: Test registre (RED)** — `EntitesSynchronisables.ObtenirType("sessionexamen")` ET `ObtenirType("candidatexamen")` retournent non-null.

- [ ] **Step 3: Déplacer les 2 configs, ajouter ConfigurerColonnesSynchronisation, ajouter au registre**

Même mécanique que Task 2 Step 3, pour les deux fichiers.

- [ ] **Step 4: UNE migration EF pour les deux entités**

Run: `dotnet ef migrations add GeneraliserSynchronisationExamens --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`

- [ ] **Step 5: DbSets locaux + étape MigrationsLocales pour les deux tables**

`DbSet<SessionExamen> SessionsExamen`, `DbSet<CandidatExamen> CandidatsExamen`, `ApplyConfiguration` pour les deux. `Etape7(cx, scriptCreation)` : appelle `CreerTableSiAbsente` DEUX fois (une par table — vérifier les noms réels `session_examen`/`candidat_examen`).

- [ ] **Step 6: Test du mécanisme de table pour les deux (GREEN)**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~MigrationsLocalesTests"`

- [ ] **Step 7: Repositories locaux (RED puis GREEN)**

`LocalSessionExamenRepository : ISessionExamenRepository` (forme `LocalCreneauEdtRepository`) et `LocalCandidatExamenRepository : ICandidatExamenRepository` (attention : `ObtenirParSessionAsync(sessionExamenId, etablissementId, ct)`, pas `ObtenirTousAsync`).

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~LocalSessionExamenRepositoryTests|FullyQualifiedName~LocalCandidatExamenRepositoryTests"`

- [ ] **Step 8: ServiceSessionsExamenLocal — toutes les opérations, y compris candidats**

Reproduire dans `CreerSessionExamenAsync` exactement la logique de peuplement des candidats lue au Step 1 (probablement : pour chaque `classeId` de la requête, trouver les élèves inscrits actifs via `LocalInscriptionRepository`/`LocalEleveRepository` déjà existants côté client — vérifier lesquels avant d'écrire, ne pas supposer leurs noms). `EnregistrerResultatCandidatAsync` appelle `CandidatExamen.DefinirResultat`. `ExporterListeCandidatsAsync`/`MarquerCandidatsConvoquesAsync` appellent `SessionExamen.Exporter`/`MarquerConvoques`.

- [ ] **Step 9: Build**

Run: `dotnet build src/GenieSoft.Infrastructure && dotnet build src/GenieSoft.Client/GenieSoft.Client`

- [ ] **Step 10: Preuve de synchro bout-en-bout**

`Une_session_d_examen_et_ses_candidats_crees_hors_ligne_sur_un_appareil_arrivent_sur_un_2e_appareil_apres_synchro` — créer une session + au moins 2 candidats sur l'appareil A, synchroniser, vérifier leur arrivée cohérente sur l'appareil B (session ET candidats liés par le bon `SessionExamenId`).

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~Une_session_d_examen_et_ses_candidats"`

- [ ] **Step 11: Commit**

```bash
git add src/GenieSoft.Persistence.Commun/Configurations/SessionExamenConfiguration.cs \
  src/GenieSoft.Persistence.Commun/Configurations/CandidatExamenConfiguration.cs \
  src/GenieSoft.Domain/Common/EntitesSynchronisables.cs \
  src/GenieSoft.Infrastructure/Persistence/Migrations/ \
  src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data/MigrationsLocales.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data/LocalSessionExamenRepository.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data/LocalCandidatExamenRepository.cs \
  src/GenieSoft.Client/GenieSoft.Client/Services/ServiceSessionsExamenLocal.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalSessionExamenRepositoryTests.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalCandidatExamenRepositoryTests.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "feat(sync): généralise le registre à SessionExamen et CandidatExamen, ajoute repositories et service locaux"
```

---

## Fin de plan — ce qui reste HORS de ce plan

Une fois les 8 tâches terminées, chaque service local existe et implémente exactement l'interface client que la version HTTP implémente déjà. Le recâblage des ViewModels (`EmploiDuTempsViewModel`, `CreneauEdtViewModel`, `StagesListeViewModel`, `StageViewModel`, `ParametresViewModel`, `ExamensViewModel`) pour utiliser les nouvelles versions `*Local` au lieu des versions HTTP reste **entièrement hors de ce plan** — c'est un changement d'une ligne par ViewModel (échanger `new ServiceX()` contre `new ServiceXLocal()`), dans la zone du collègue.
