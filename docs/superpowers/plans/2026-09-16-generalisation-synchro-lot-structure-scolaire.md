# Généralisation du registre de synchronisation — mécanisme partagé + lot 1 (structure scolaire) — Plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Étendre le registre de synchronisation offline-first à 11 entités de "structure scolaire" (`AnneeScolaire`, `TypeFiliere`, `Filiere`, `StatutEnseignant`, `Enseignant`, `Matiere`, `NiveauClasse`, `Classe`, `AffectationEnseignant`, `EtablissementCycleActif`, `StatutEleve`), en posant au passage un mécanisme partagé (`IEntiteHybrideEtablissement`) qui sera réutilisé sans nouvelle conception par les 5 lots suivants de l'étape 6.

**Architecture:** Une interface marqueur (`IEntiteHybrideEtablissement`) distingue les entités "système/établissement" (une ligne système partagée par tous, une ligne personnalisée propre à un établissement) des entités `EntiteEtablissement` classiques (établissement toujours obligatoire). Un point d'accès unique (`EntiteEtablissementHelper.ObtenirEtablissementId`) résout l'établissement d'une entité quelle que soit sa famille, utilisé par `JournalisationServeurInterceptor` et `PousserChangementsHandler` à la place de leurs vérifications actuelles limitées à `EntiteEtablissement`.

**Tech Stack:** .NET 8, EF Core 8.0.8, PostgreSQL, SQLite (client), xUnit v2 (tests backend), xUnit v3 (tests Client), Moq, Testcontainers.PostgreSql.

**Spec:** `docs/superpowers/specs/2026-09-16-generalisation-synchro-lot-structure-scolaire-design.md`

## Global Constraints

- Nommage français partout dans le code.
- TDD strict sur le mécanisme partagé (Tâches 1, 3, 4) ; build+test standard sur le traitement mécanique par entité (Tâche 2).
- Aucune régression sur les suites existantes, en particulier les 3 faits bout-en-bout déjà en place dans `SynchronisationBoutEnBoutTests.cs` (`Eleve`, `Utilisateur`, l'utilisateur amorcé côté serveur).
- Un commit par tâche, message clair, en français.
- Les repositories forts typés existants ne sont jamais remplacés par le registre générique.
- Projets net8.0 (Domain, Application, Infrastructure, Api, Persistence.Commun, Client.Data, Client.Data.Tests, tests/*) : `dotnet` nu suffit. Projet net10.0 (`GenieSoft.Client.Tests`) : non touché par ce plan.

---

### Task 1: `IEntiteHybrideEtablissement` + `EntiteEtablissementHelper`

**Files:**
- Create: `src/GenieSoft.Domain/Common/IEntiteHybrideEtablissement.cs`
- Create: `src/GenieSoft.Domain/Common/EntiteEtablissementHelper.cs`
- Create: `tests/GenieSoft.Domain.Tests/Common/EntiteEtablissementDeTest.cs`
- Create: `tests/GenieSoft.Domain.Tests/Common/EntiteHybrideDeTest.cs`
- Create: `tests/GenieSoft.Domain.Tests/Common/EntiteEtablissementHelperTests.cs`

**Interfaces:**
- Consumes: `GenieSoft.Domain.Common.EntiteBase`, `GenieSoft.Domain.Common.EntiteEtablissement` (propriété publique `EtablissementId`).
- Produces: `IEntiteHybrideEtablissement` (propriété `Guid? EtablissementId { get; }`), `EntiteEtablissementHelper.ObtenirEtablissementId(EntiteBase) : Guid?` — consommés par les Tâches 3 et 4, et par les entités marquées en Tâche 2.

- [ ] **Step 1: Write the failing tests**

Create `tests/GenieSoft.Domain.Tests/Common/EntiteEtablissementDeTest.cs`:
```csharp
using GenieSoft.Domain.Common;

namespace GenieSoft.Domain.Tests.Common;

/// <summary>Double minimal d'EntiteEtablissement pour tester EntiteEtablissementHelper.</summary>
public sealed class EntiteEtablissementDeTest : EntiteEtablissement
{
    public EntiteEtablissementDeTest(Guid etablissementId)
    {
        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
    }
}
```

Create `tests/GenieSoft.Domain.Tests/Common/EntiteHybrideDeTest.cs`:
```csharp
using GenieSoft.Domain.Common;

namespace GenieSoft.Domain.Tests.Common;

/// <summary>Double minimal d'une entité "système/établissement" pour tester EntiteEtablissementHelper.</summary>
public sealed class EntiteHybrideDeTest : EntiteBase, IEntiteHybrideEtablissement
{
    public Guid? EtablissementId { get; }

    public EntiteHybrideDeTest(Guid? etablissementId)
    {
        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
    }
}
```

Create `tests/GenieSoft.Domain.Tests/Common/EntiteEtablissementHelperTests.cs`:
```csharp
using GenieSoft.Domain.Common;
using Xunit;

namespace GenieSoft.Domain.Tests.Common;

public class EntiteEtablissementHelperTests
{
    [Fact]
    public void ObtenirEtablissementId_retourne_l_etablissement_d_une_EntiteEtablissement()
    {
        var etablissementId = Guid.NewGuid();
        var entite = new EntiteEtablissementDeTest(etablissementId);

        Assert.Equal(etablissementId, EntiteEtablissementHelper.ObtenirEtablissementId(entite));
    }

    [Fact]
    public void ObtenirEtablissementId_retourne_l_etablissement_d_une_ligne_hybride_personnalisee()
    {
        var etablissementId = Guid.NewGuid();
        var entite = new EntiteHybrideDeTest(etablissementId);

        Assert.Equal(etablissementId, EntiteEtablissementHelper.ObtenirEtablissementId(entite));
    }

    [Fact]
    public void ObtenirEtablissementId_retourne_null_pour_une_ligne_hybride_systeme()
    {
        var entite = new EntiteHybrideDeTest(null);

        Assert.Null(EntiteEtablissementHelper.ObtenirEtablissementId(entite));
    }

    [Fact]
    public void ObtenirEtablissementId_retourne_null_pour_une_entite_hors_des_deux_familles()
    {
        var entite = new EntiteDeTest("Nom", 1);

        Assert.Null(EntiteEtablissementHelper.ObtenirEtablissementId(entite));
    }
}
```
(`EntiteDeTest` existe déjà dans `tests/GenieSoft.Domain.Tests/Common/EntiteDeTest.cs` — même dossier, même namespace, ne pas le recréer.)

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test tests/GenieSoft.Domain.Tests --filter EntiteEtablissementHelperTests`
Expected: FAIL to compile — `IEntiteHybrideEtablissement` et `EntiteEtablissementHelper` n'existent pas encore.

- [ ] **Step 3: Implement**

Create `src/GenieSoft.Domain/Common/IEntiteHybrideEtablissement.cs`:
```csharp
namespace GenieSoft.Domain.Common;

/// <summary>
/// Marque une entité "système/établissement" : une ligne système
/// (Systeme=true, EtablissementId=null) est partagée par tous les
/// établissements (comme Permission/Role de l'étape 5, déjà semés
/// identiquement partout via HasData) ; une ligne personnalisée
/// (Systeme=false, EtablissementId renseigné) appartient à UN
/// établissement et doit être synchronisée vers ses postes. Contrairement à
/// EntiteEtablissement, l'établissement est nullable ici — c'est le point
/// de distinction qu'EntiteEtablissementHelper résout pour
/// JournalisationServeurInterceptor et PousserChangementsHandler.
/// </summary>
public interface IEntiteHybrideEtablissement
{
    Guid? EtablissementId { get; }
}
```

Create `src/GenieSoft.Domain/Common/EntiteEtablissementHelper.cs`:
```csharp
namespace GenieSoft.Domain.Common;

/// <summary>
/// Point d'accès unique pour résoudre l'établissement d'une entité, quelle
/// que soit sa famille — EntiteEtablissement (obligatoire) ou
/// IEntiteHybrideEtablissement (nullable, ligne système si null). Utilisé
/// par JournalisationServeurInterceptor et PousserChangementsHandler pour
/// ne jamais dupliquer cette logique de résolution.
/// </summary>
public static class EntiteEtablissementHelper
{
    public static Guid? ObtenirEtablissementId(EntiteBase entite) => entite switch
    {
        EntiteEtablissement e => e.EtablissementId,
        IEntiteHybrideEtablissement h => h.EtablissementId,
        _ => null,
    };
}
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test tests/GenieSoft.Domain.Tests`
Expected: all pass, including the 4 new `EntiteEtablissementHelperTests` cases.

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Domain/Common/IEntiteHybrideEtablissement.cs src/GenieSoft.Domain/Common/EntiteEtablissementHelper.cs tests/GenieSoft.Domain.Tests/Common/EntiteEtablissementDeTest.cs tests/GenieSoft.Domain.Tests/Common/EntiteHybrideDeTest.cs tests/GenieSoft.Domain.Tests/Common/EntiteEtablissementHelperTests.cs
git commit -m "feat(domain): ajoute IEntiteHybrideEtablissement et EntiteEtablissementHelper

Point d'accès unique pour résoudre l'établissement d'une entité, qu'elle
hérite d'EntiteEtablissement (obligatoire) ou porte un établissement
nullable de type 'système/personnalisé' (comme Role/Permission, mais pour
les ~12 entités hybrides des lots restants de l'étape 6)."
```

---

### Task 2: Traitement mécanique des 11 entités de structure scolaire

**Files:**
- Modify: `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs`
- Modify: `src/GenieSoft.Domain/Entities/TypeFiliere.cs`
- Modify: `src/GenieSoft.Domain/Entities/StatutEnseignant.cs`
- Modify: `src/GenieSoft.Domain/Entities/StatutEleve.cs`
- Move: `src/GenieSoft.Infrastructure/Persistence/Configurations/{AnneeScolaireConfiguration,TypeFiliereConfiguration,FiliereConfiguration,StatutEnseignantConfiguration,EnseignantConfiguration,MatiereConfiguration,NiveauClasseConfiguration,ClasseConfiguration,AffectationEnseignantConfiguration,EtablissementCycleActifConfiguration,StatutEleveConfiguration}.cs` → `src/GenieSoft.Persistence.Commun/Configurations/`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextTests.cs`
- Create (generated): migration sous `src/GenieSoft.Infrastructure/Persistence/Migrations/`

**Interfaces:**
- Consumes: `IEntiteHybrideEtablissement` (Task 1), `ConfigurationEntiteBaseExtensions.ConfigurerColonnesSynchronisation<TEntite>()` (existant, `GenieSoft.Persistence.Commun.Configurations`).
- Produces: les 11 entités listées deviennent résolubles via `EntitesSynchronisables.ObtenirType(...)` et disposent d'un `DbSet` dans `GenieSoftLocalDbContext` — consommé par les Tâches 3, 4 et 5.

Aucune des 11 configurations n'a de `HasData` (vérifié) — pas de piège de seed à corriger, contrairement à l'étape 5.

- [ ] **Step 1: Ajouter les 3 marqueurs d'entités hybrides**

In `src/GenieSoft.Domain/Entities/TypeFiliere.cs`, change:
```csharp
public sealed class TypeFiliere : EntiteBase
```
to:
```csharp
public sealed class TypeFiliere : EntiteBase, IEntiteHybrideEtablissement
```
(le fichier a déjà `using GenieSoft.Domain.Common;` — aucun nouveau `using` nécessaire, la propriété `EtablissementId` existe déjà.)

In `src/GenieSoft.Domain/Entities/StatutEnseignant.cs`, change:
```csharp
public sealed class StatutEnseignant : EntiteBase
```
to:
```csharp
public sealed class StatutEnseignant : EntiteBase, IEntiteHybrideEtablissement
```

In `src/GenieSoft.Domain/Entities/StatutEleve.cs`, change:
```csharp
public sealed class StatutEleve : EntiteBase
```
to:
```csharp
public sealed class StatutEleve : EntiteBase, IEntiteHybrideEtablissement
```

- [ ] **Step 2: Enregistrer les 11 entités dans EntitesSynchronisables**

In `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs`, change the `Types` array from:
```csharp
    private static readonly Type[] Types =
    [
        typeof(Eleve),
        typeof(Utilisateur),
        typeof(Role),
        typeof(Permission),
        typeof(UtilisateurRole),
        typeof(RolePermission),
    ];
```
to:
```csharp
    private static readonly Type[] Types =
    [
        typeof(Eleve),
        typeof(Utilisateur),
        typeof(Role),
        typeof(Permission),
        typeof(UtilisateurRole),
        typeof(RolePermission),
        typeof(AnneeScolaire),
        typeof(TypeFiliere),
        typeof(Filiere),
        typeof(StatutEnseignant),
        typeof(Enseignant),
        typeof(Matiere),
        typeof(NiveauClasse),
        typeof(Classe),
        typeof(AffectationEnseignant),
        typeof(EtablissementCycleActif),
        typeof(StatutEleve),
    ];
```

- [ ] **Step 3: Déplacer les 11 configurations vers Persistence.Commun**

Pour chacun des 11 fichiers ci-dessous, déplacer de
`src/GenieSoft.Infrastructure/Persistence/Configurations/` vers
`src/GenieSoft.Persistence.Commun/Configurations/`, changer la ligne
`namespace GenieSoft.Infrastructure.Persistence.Configurations;` en
`namespace GenieSoft.Persistence.Commun.Configurations;`, et insérer
`builder.ConfigurerColonnesSynchronisation();` immédiatement après la
dernière ligne `builder.Property(... => ...DateModification).HasColumnName("date_modification");`
de chaque fichier, avant tout `builder.HasIndex`/`builder.HasOne` :

- `AnneeScolaireConfiguration.cs`
- `TypeFiliereConfiguration.cs`
- `FiliereConfiguration.cs`
- `StatutEnseignantConfiguration.cs`
- `EnseignantConfiguration.cs`
- `MatiereConfiguration.cs`
- `NiveauClasseConfiguration.cs`
- `ClasseConfiguration.cs`
- `AffectationEnseignantConfiguration.cs`
- `EtablissementCycleActifConfiguration.cs`
- `StatutEleveConfiguration.cs`

Exemple concret pour `AnneeScolaireConfiguration.cs` (les 10 autres suivent
exactement le même patron — même ligne insérée, même position relative) :
```csharp
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class AnneeScolaireConfiguration : IEntityTypeConfiguration<AnneeScolaire>
{
    public void Configure(EntityTypeBuilder<AnneeScolaire> builder)
    {
        builder.ToTable("annee_scolaire");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("annee_scolaire_id");
        builder.Property(a => a.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(a => a.Libelle).HasColumnName("libelle").IsRequired().HasMaxLength(50);
        builder.Property(a => a.DateDebut).HasColumnName("date_debut").IsRequired();
        builder.Property(a => a.DateFin).HasColumnName("date_fin").IsRequired();
        builder.Property(a => a.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(a => a.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(a => a.EtablissementId);
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(a => a.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
```
`ConfigurerColonnesSynchronisation()` est résolue sans nouveau `using` : la
méthode d'extension vit dans `GenieSoft.Persistence.Commun.Configurations`,
le même namespace que le fichier après déplacement.

**Ne PAS modifier `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs`** —
sa boucle d'ignore dérive déjà automatiquement son exclusion
d'`EntitesSynchronisables` depuis l'étape 5 ; l'ajout au registre (Step 2)
suffit à faire sortir ces 11 entités de la liste d'exclusion sans aucun
changement de code.

- [ ] **Step 4: Ajouter les 11 DbSet et configurations à GenieSoftLocalDbContext**

In `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`,
add these 11 `DbSet` properties (même style que les existants — nom au
pluriel identique à `GenieSoftDbContext.cs`) :
```csharp
    public DbSet<AnneeScolaire> AnneesScolaires => Set<AnneeScolaire>();
    public DbSet<TypeFiliere> TypesFilieres => Set<TypeFiliere>();
    public DbSet<Filiere> Filieres => Set<Filiere>();
    public DbSet<StatutEnseignant> StatutsEnseignants => Set<StatutEnseignant>();
    public DbSet<Enseignant> Enseignants => Set<Enseignant>();
    public DbSet<Matiere> Matieres => Set<Matiere>();
    public DbSet<NiveauClasse> NiveauxClasses => Set<NiveauClasse>();
    public DbSet<Classe> Classes => Set<Classe>();
    public DbSet<AffectationEnseignant> AffectationsEnseignants => Set<AffectationEnseignant>();
    public DbSet<EtablissementCycleActif> EtablissementsCyclesActifs => Set<EtablissementCycleActif>();
    public DbSet<StatutEleve> StatutsEleves => Set<StatutEleve>();
```
and add these 11 `ApplyConfiguration` calls in `OnModelCreating`, après les
6 existants (avant le bloc `modelBuilder.Entity<ChangementSortant>(...)`) :
```csharp
        modelBuilder.ApplyConfiguration(new AnneeScolaireConfiguration());
        modelBuilder.ApplyConfiguration(new TypeFiliereConfiguration());
        modelBuilder.ApplyConfiguration(new FiliereConfiguration());
        modelBuilder.ApplyConfiguration(new StatutEnseignantConfiguration());
        modelBuilder.ApplyConfiguration(new EnseignantConfiguration());
        modelBuilder.ApplyConfiguration(new MatiereConfiguration());
        modelBuilder.ApplyConfiguration(new NiveauClasseConfiguration());
        modelBuilder.ApplyConfiguration(new ClasseConfiguration());
        modelBuilder.ApplyConfiguration(new AffectationEnseignantConfiguration());
        modelBuilder.ApplyConfiguration(new EtablissementCycleActifConfiguration());
        modelBuilder.ApplyConfiguration(new StatutEleveConfiguration());
```
Aucun nouveau `using` nécessaire (`GenieSoft.Domain.Entities` et
`GenieSoft.Persistence.Commun.Configurations` sont déjà importés). Mettre
à jour le commentaire de doc de la classe pour refléter le nouveau
périmètre (Eleve + 5 entités d'authentification + 11 entités de structure
scolaire) plutôt que de le laisser dire "Eleve et les 5 entités
d'authentification".

- [ ] **Step 5: Write the local-persistence test**

Read `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextTests.cs`
in full first to match its exact existing conventions (cancellation token
usage, disposal pattern), puis ajouter :
```csharp

    [Fact]
    public async Task Le_contexte_local_persiste_un_statut_eleve_personnalise_et_systeme()
    {
        var cheminFichier = Path.Combine(Path.GetTempPath(), $"geniesoft-lot1-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(cheminFichier));
        try
        {
            await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);

            var etablissementId = Guid.NewGuid();
            var statutSysteme = new StatutEleve("ACTIF-TEST", "Actif", systeme: true, etablissementId: null);
            var statutPersonnalise = new StatutEleve("REDOUBLANT-TEST", "Redoublant (test)", systeme: false, etablissementId);
            contexte.StatutsEleves.Add(statutSysteme);
            contexte.StatutsEleves.Add(statutPersonnalise);

            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(2, await contexte.StatutsEleves.CountAsync(
                s => s.Code == "ACTIF-TEST" || s.Code == "REDOUBLANT-TEST", TestContext.Current.CancellationToken));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }
```
(Adapter au patron exact du fichier si `TestContext.Current.CancellationToken`
ou la structure try/finally diffère de ce qui est déjà utilisé.)

- [ ] **Step 6: Générer et vérifier la migration**

Run: `dotnet ef migrations add GeneraliserSynchronisationStructureScolaire --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected: crée le fichier de migration avec 44 `AddColumn` (4 colonnes × 11
tables : `annee_scolaire`, `type_filiere`, `filiere`, `statut_enseignant`,
`enseignant`, `matiere`, `niveau_classe`, `classe`,
`affectation_enseignant`, `etablissement_cycle_actif`, `statut_eleve`),
aucun `UpdateData` (pas de seed sur ces tables). Si un `AddColumn` manque
pour l'une des 11 tables, un déplacement de configuration de l'étape 3 a
été oublié ou mal fait — corriger et régénérer
(`dotnet ef migrations remove --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
d'abord).

- [ ] **Step 7: Run tests to verify everything passes**

Run: `dotnet test tests/GenieSoft.Infrastructure.Tests tests/GenieSoft.Api.Tests`
Expected: all pass — ces suites migrent une base Postgres éphémère fraîche
à chaque run, donc un passage vert prouve que la migration s'applique
proprement.

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: all pass, y compris le nouveau test et les 3 faits bout-en-bout
existants (inchangés).

- [ ] **Step 8: Apply the migration to the real local development Postgres**

Run: `dotnet ef database update --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected: succeeds. Vérifier avec
`dotnet ef migrations list --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
que `GeneraliserSynchronisationStructureScolaire` apparaît bien appliquée.

- [ ] **Step 9: Commit**

```bash
git add src/GenieSoft.Domain src/GenieSoft.Persistence.Commun src/GenieSoft.Infrastructure/Persistence/Migrations src/GenieSoft.Client/GenieSoft.Client.Data
git commit -m "feat(sync): généralise le registre aux 11 entités de structure scolaire

AnneeScolaire, TypeFiliere, Filiere, StatutEnseignant, Enseignant,
Matiere, NiveauClasse, Classe, AffectationEnseignant,
EtablissementCycleActif, StatutEleve rejoignent EntitesSynchronisables.
TypeFiliere/StatutEnseignant/StatutEleve marquées IEntiteHybrideEtablissement
(pas encore détectées par JournalisationServeurInterceptor/
PousserChangementsHandler avant les tâches suivantes)."
```

---

### Task 3: Généraliser `JournalisationServeurInterceptor` via le helper

**Files:**
- Modify: `src/GenieSoft.Infrastructure/Persistence/JournalisationServeurInterceptor.cs`
- Test: `tests/GenieSoft.Infrastructure.Tests/JournalisationServeurInterceptorTests.cs`

**Interfaces:**
- Consumes: `EntiteEtablissementHelper.ObtenirEtablissementId(EntiteBase) : Guid?` (Task 1), `StatutEleve` implémentant `IEntiteHybrideEtablissement` et présent dans `EntitesSynchronisables` (Task 2).
- Produces: `JournalisationServeurInterceptor` journalise désormais aussi les entités hybrides personnalisées — consommé implicitement par la Tâche 5 (preuve bout-en-bout).

- [ ] **Step 1: Write the failing test**

Add to `tests/GenieSoft.Infrastructure.Tests/JournalisationServeurInterceptorTests.cs`,
inside the `JournalisationServeurInterceptorTests` class, after the
existing fact:
```csharp

    [Fact]
    public async Task SaveChanges_journalise_un_statut_eleve_personnalise_mais_pas_une_ligne_systeme()
    {
        await using var contexteEtablissement = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        contexteEtablissement.Etablissements.Add(etablissement);
        await contexteEtablissement.SaveChangesAsync();

        await using var contexte = CreerContexteAvecIntercepteur();
        var statutPersonnalise = new StatutEleve("PERSO-TEST", "Statut personnalisé", systeme: false, etablissement.Id);
        var statutSysteme = new StatutEleve("SYS-TEST", "Statut système", systeme: true, etablissementId: null);
        contexte.StatutsEleves.Add(statutPersonnalise);
        contexte.StatutsEleves.Add(statutSysteme);

        await contexte.SaveChangesAsync();

        await using var contexteLecture = _fixture.CreerContexte();
        var changementPersonnalise = await contexteLecture.ChangementsServeur.SingleOrDefaultAsync(
            c => c.EnregistrementId == statutPersonnalise.Id);
        var changementSysteme = await contexteLecture.ChangementsServeur.SingleOrDefaultAsync(
            c => c.EnregistrementId == statutSysteme.Id);

        Assert.NotNull(changementPersonnalise);
        Assert.Equal("statuteleve", changementPersonnalise!.NomTable);
        Assert.Equal(etablissement.Id, changementPersonnalise.EtablissementId);
        Assert.Null(changementSysteme);
    }
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test tests/GenieSoft.Infrastructure.Tests --filter SaveChanges_journalise_un_statut_eleve_personnalise_mais_pas_une_ligne_systeme`
Expected: FAIL — `changementPersonnalise` sera `null` (l'intercepteur ne
scanne aujourd'hui que `Entries<EntiteEtablissement>()`, `StatutEleve` en
est absent).

- [ ] **Step 3: Implement**

Replace the full contents of
`src/GenieSoft.Infrastructure/Persistence/JournalisationServeurInterceptor.cs`:
```csharp
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace GenieSoft.Infrastructure.Persistence;

/// <summary>
/// Journalise automatiquement dans ChangementServeur toute écriture sur une
/// entité synchronisable qui porte un établissement — même quand elle ne
/// passe pas par PousserChangementsHandler (amorçage, création manuelle
/// d'utilisateur, etc.). Couvre les deux familles résolues par
/// EntiteEtablissementHelper : les sous-types d'EntiteEtablissement
/// (établissement obligatoire) et les entités IEntiteHybrideEtablissement
/// (ligne système si l'établissement résolu est null — comme
/// Permission/Role, déjà semés identiquement partout via HasData, jamais
/// journalisés ici).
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

        foreach (var entree in contexte.ChangeTracker.Entries<EntiteBase>().ToList())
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

            var etablissementId = EntiteEtablissementHelper.ObtenirEtablissementId(entree.Entity);
            if (etablissementId is null)
            {
                continue;
            }

            var cle = (etablissementId.Value, nomTable, entree.Entity.Id);
            if (dejaJournalises.Contains(cle))
            {
                continue;
            }

            var typeOperation = entree.State == EntityState.Added ? "Creation" : "Modification";
            contexte.Add(new ChangementServeur(
                etablissementId.Value, nomTable, entree.Entity.Id, typeOperation,
                Guid.NewGuid(), maintenant));
        }
    }
}
```

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test tests/GenieSoft.Infrastructure.Tests --filter JournalisationServeurInterceptorTests`
Expected: PASS, 2/2 (l'ancien fait `Utilisateur` + le nouveau `StatutEleve`).

- [ ] **Step 5: Full regression run**

Run: `dotnet test tests/GenieSoft.Infrastructure.Tests tests/GenieSoft.Api.Tests`
Expected: all pass.

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Infrastructure/Persistence/JournalisationServeurInterceptor.cs tests/GenieSoft.Infrastructure.Tests/JournalisationServeurInterceptorTests.cs
git commit -m "refactor(infrastructure): JournalisationServeurInterceptor couvre les entités hybrides

Scanne désormais EntiteBase et résout l'établissement via
EntiteEtablissementHelper au lieu de se limiter aux sous-types
d'EntiteEtablissement — une ligne StatutEleve/TypeFiliere/StatutEnseignant
personnalisée est journalisée, une ligne système ne l'est pas."
```

---

### Task 4: Généraliser `PousserChangementsHandler` via le helper

**Files:**
- Modify: `src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/PousserChangementsHandler.cs`
- Test: `tests/GenieSoft.Application.Tests/Synchronisation/PousserChangementsHandlerTests.cs`

**Interfaces:**
- Consumes: `EntiteEtablissementHelper.ObtenirEtablissementId(EntiteBase) : Guid?` (Task 1), `IEntiteHybrideEtablissement` (Task 1), `StatutEleve` (Task 2).
- Produces: `PousserChangementsHandler` accepte désormais des créations/modifications d'entités hybrides avec le même cloisonnement multi-établissement que les `EntiteEtablissement` — consommé par la Tâche 5.

- [ ] **Step 1: Write the failing tests**

Add to `tests/GenieSoft.Application.Tests/Synchronisation/PousserChangementsHandlerTests.cs`,
inside the `PousserChangementsHandlerTests` class, after the existing facts
(before the closing brace):
```csharp

    [Fact]
    public async Task Handle_force_l_etablissement_du_jeton_a_la_creation_d_une_entite_hybride()
    {
        var etablissementAppelant = Guid.NewGuid();
        var etablissementRevendique = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("statuteleve", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntiteBase?)null);

        EntiteBase? entiteAjoutee = null;
        registre.Setup(r => r.Ajouter(It.IsAny<EntiteBase>()))
            .Callback<EntiteBase>(e => entiteAjoutee = e);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "statuteleve", enregistrementId, "Creation",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.StatutEleve.EtablissementId)] = VersJsonElement(etablissementRevendique),
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Code)] = VersJsonElement("PERSO-TEST"),
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Libelle)] = VersJsonElement("Statut personnalisé"),
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Systeme)] = VersJsonElement(false),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.StatutEleve.EtablissementId)] = DateTime.UtcNow.AddYears(10),
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Code)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Libelle)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Systeme)] = DateTime.UtcNow,
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementAppelant, Guid.NewGuid(), [changement]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Applique", resultats[0].Statut);
        var statutAjoute = Assert.IsType<GenieSoft.Domain.Entities.StatutEleve>(entiteAjoutee);
        Assert.Equal(etablissementAppelant, statutAjoute.EtablissementId);
        Assert.NotEqual(etablissementRevendique, statutAjoute.EtablissementId);
    }

    [Fact]
    public async Task Handle_refuse_une_modification_d_une_entite_hybride_visant_un_autre_etablissement()
    {
        var etablissementAppelant = Guid.NewGuid();
        var etablissementEtranger = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();

        var statutEtranger = new GenieSoft.Domain.Entities.StatutEleve("ETR-TEST", "Statut étranger", systeme: false, etablissementEtranger);

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("statuteleve", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(statutEtranger);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "statuteleve", enregistrementId, "Modification",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Libelle)] = VersJsonElement("Pirate"),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Libelle)] = DateTime.UtcNow,
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementAppelant, Guid.NewGuid(), [changement]);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(
            () => handler.Handle(commande, CancellationToken.None));

        Assert.Equal("Statut étranger", statutEtranger.Libelle);
    }

    [Fact]
    public async Task Handle_accepte_une_modification_d_une_ligne_systeme_quel_que_soit_l_etablissement_appelant()
    {
        var etablissementAppelant = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();

        var statutSysteme = new GenieSoft.Domain.Entities.StatutEleve("SYS-TEST", "Statut système", systeme: true, etablissementId: null);

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("statuteleve", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(statutSysteme);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "statuteleve", enregistrementId, "Modification",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Libelle)] = VersJsonElement("Libellé mis à jour"),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Libelle)] = DateTime.UtcNow,
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementAppelant, Guid.NewGuid(), [changement]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Fusionne", resultats[0].Statut);
        Assert.Equal("Libellé mis à jour", statutSysteme.Libelle);
    }
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test tests/GenieSoft.Application.Tests --filter PousserChangementsHandlerTests`
Expected: `Handle_force_l_etablissement_du_jeton_a_la_creation_d_une_entite_hybride`
et `Handle_refuse_une_modification_d_une_entite_hybride_visant_un_autre_etablissement`
FAIL (aucune vérification n'existe encore pour les entités hybrides) ;
`Handle_accepte_une_modification_d_une_ligne_systeme_quel_que_soit_l_etablissement_appelant`
PASS déjà (le comportement actuel — aucune vérification pour un type qui
n'est pas `EntiteEtablissement` — coïncide avec le comportement voulu, mais
sera exercé par le même mécanisme après l'implémentation).

- [ ] **Step 3: Implement**

In `src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/PousserChangementsHandler.cs`,
add the import:
```csharp
using GenieSoft.Domain.Common;
```
(déjà présent — vérifier qu'il l'est, sinon l'ajouter ; c'est le namespace
d'`EntiteEtablissementHelper`/`IEntiteHybrideEtablissement`.)

Change the modification-branch tenant check from:
```csharp
                if (entite is EntiteEtablissement entiteEtablissement
                    && entiteEtablissement.EtablissementId != request.EtablissementId)
                {
                    throw new RessourceReferenceeIntrouvableException(changement.NomTable);
                }
```
to:
```csharp
                var etablissementResolu = EntiteEtablissementHelper.ObtenirEtablissementId(entite);
                if (etablissementResolu is not null && etablissementResolu != request.EtablissementId)
                {
                    throw new RessourceReferenceeIntrouvableException(changement.NomTable);
                }
```

Update the comment above it (currently explains the check only in terms of
`EntiteEtablissement`) to also mention hybrid entities:
```csharp
                // Le registre générique cherche par clé primaire seule : c'est
                // volontaire pour Permission (aucun EtablissementId) et
                // Role/RolePermission (EtablissementId nullable = ligne
                // système). Pour les entités qui portent un établissement
                // OBLIGATOIRE (Eleve, Utilisateur, UtilisateurRole) ou un
                // établissement résolu NON-NULL via IEntiteHybrideEtablissement
                // (une ligne personnalisée de StatutEleve/TypeFiliere/
                // StatutEnseignant, par exemple), c'est une frontière de
                // sécurité : sans ce contrôle, un client authentifié pour
                // l'établissement X pourrait modifier la ligne d'un
                // établissement Y en devinant son GUID. Une ligne système
                // (établissement résolu à null) n'a aucune vérification, comme
                // Permission/Role aujourd'hui. On renvoie la MÊME erreur que
                // "introuvable" pour ne pas révéler que la ligne existe
                // ailleurs.
```

In `ForcerEtablissement`, change the applicability condition from:
```csharp
        if (!typeof(EntiteEtablissement).IsAssignableFrom(typeEntite)
            || (horodatages.ContainsKey(NomChampEtablissement)
                && EstEtablissement(champs, etablissementId)))
        {
            return (champs, horodatages);
        }
```
to:
```csharp
        var aUnEtablissement =
            typeof(EntiteEtablissement).IsAssignableFrom(typeEntite)
            || typeof(IEntiteHybrideEtablissement).IsAssignableFrom(typeEntite);

        if (!aUnEtablissement
            || (horodatages.ContainsKey(NomChampEtablissement)
                && EstEtablissement(champs, etablissementId)))
        {
            return (champs, horodatages);
        }
```

Update `ForcerEtablissement`'s doc comment's last sentence (currently "Les
entités sans établissement (Permission) ou à établissement
nullable/système (Role, RolePermission) passent inchangées") to also
mention that a hybrid entity's creation is forced exactly like an
`EntiteEtablissement`'s — only truly establishment-less entities (`Permission`,
and `Role`/`RolePermission` which don't implement `IEntiteHybrideEtablissement`)
pass through unchanged.

`EcarterEtablissementUsurpe` (branche Modification) **ne change pas** — elle
agit déjà par nom de champ sans condition de type.

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test tests/GenieSoft.Application.Tests --filter PousserChangementsHandlerTests`
Expected: PASS, 9/9 (les 6 faits existants + les 3 nouveaux).

- [ ] **Step 5: Full regression run**

Run: `dotnet test tests/GenieSoft.Application.Tests`
Expected: all pass.

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/PousserChangementsHandler.cs tests/GenieSoft.Application.Tests/Synchronisation/PousserChangementsHandlerTests.cs
git commit -m "refactor(sync): PousserChangementsHandler cloisonne aussi les entités hybrides

La vérification de cloisonnement en modification et ForcerEtablissement en
création passent par EntiteEtablissementHelper au lieu de se limiter aux
sous-types d'EntiteEtablissement — un StatutEleve/TypeFiliere/
StatutEnseignant personnalisé est désormais protégé comme Eleve/Utilisateur ;
une ligne système reste sans vérification, comme Permission/Role."
```

---

### Task 5: Preuve bout-en-bout — un statut élève personnalisé se synchronise

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Consumes: `ObtenirClientAuthentifieAsync(string suffixe)`, `CreerBaseLocale(out string cheminFichier)`, `MoteurSynchronisation.SynchroniserAsync` (existants), `GenieSoftLocalDbContext.StatutsEleves` (Task 2).

- [ ] **Step 1: Write the failing test**

Add to `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`,
inside the `SynchronisationBoutEnBoutTests` class, after the existing
facts:
```csharp

    [Fact]
    public async Task Un_statut_eleve_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var statut = new GenieSoft.Domain.Entities.StatutEleve($"PERSO-{suffixe}", "Statut personnalisé", systeme: false, etablissementId);
        var statutIdCreeParA = statut.Id;
        contexteA.StatutsEleves.Add(statut);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var statutRecuParB = await contexteB.StatutsEleves.FirstOrDefaultAsync(
            s => s.Id == statutIdCreeParA, TestContext.Current.CancellationToken);
        Assert.NotNull(statutRecuParB);
        Assert.Equal($"PERSO-{suffixe}", statutRecuParB!.Code);
        Assert.Equal(etablissementId, statutRecuParB.EtablissementId);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }
```

- [ ] **Step 2: Run test to verify it fails first (for the right reason), then passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Un_statut_eleve_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil`
Expected at this point (Tasks 1-4 already done and committed): PASS
immediately — cette tâche n'ajoute aucun code de production, elle prouve
la capacité déjà construite par les tâches précédentes. Si elle échoue,
c'est un vrai écart à diagnostiquer (vérifier que Task 2's migration a bien
été appliquée à la base Postgres que `SynchronisationApiFactory` utilise —
elle migre une base Testcontainers fraîche à chaque run, donc ce n'est
normalement pas un souci), pas quelque chose à forcer au vert.

- [ ] **Step 3: Full regression run — every test project touched by this whole plan**

Run: `dotnet test tests/GenieSoft.Domain.Tests`, `dotnet test tests/GenieSoft.Application.Tests`, `dotnet test tests/GenieSoft.Infrastructure.Tests`, `dotnet test tests/GenieSoft.Api.Tests`, `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests` (all bare `dotnet`, net8.0).
Expected: all pass — ceci clôture le sous-projet, un balayage complet est
donc justifié, pas seulement les projets touchés par cette tâche.

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "test(sync): prouve qu'un statut élève personnalisé se synchronise entre deux appareils

Preuve bout-en-bout que le mécanisme partagé (IEntiteHybrideEtablissement)
fonctionne de bout en bout, pas seulement au niveau unitaire — clôture le
lot 1 (structure scolaire) du sous-projet 2 de l'étape 6."
```

---

## Après ce plan

Mettre à jour `docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md`
pour marquer le lot 1 terminé, avec un commit dédié — cette mise à jour
n'est pas une tâche numérotée ci-dessus car elle ne produit ni code ni
test, mais elle doit suivre immédiatement la Tâche 5. Mettre aussi à jour
`COLLABORATEUR-DEMARRAGE.md` (journal des commits, section 7) par tâche au
fur et à mesure de l'exécution.

Les 5 autres lots (Élèves & vie scolaire, Notes & évaluations, Finances,
Bulletins, Emploi du temps/divers) réutilisent le mécanisme partagé posé
ici (Tâches 1, 3, 4) sans nouvelle conception — chacun n'aura plus besoin
que de son propre "Task 2" (traitement mécanique) et de sa propre preuve
bout-en-bout, avec sa propre spec courte listant ses entités et ses cas
hybrides éventuels.
