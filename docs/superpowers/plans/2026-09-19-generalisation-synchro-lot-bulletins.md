# Généralisation du registre de synchronisation — lot 5 (Bulletins) — Plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Étendre le registre de synchronisation offline-first aux 4 entités du domaine "Bulletins" (`GabaritBulletin`, `Bulletin`, `LigneBulletin`, `SyntheseBulletin`).

**Architecture:** Le mécanisme partagé (`IEntiteHybrideEtablissement`, `EntiteEtablissementHelper`, `JournalisationServeurInterceptor`, `PousserChangementsHandler`) est réutilisé tel quel, sans aucune modification — posé par le lot 1, déjà réutilisé sans changement par les lots 2-4. 3 des 4 entités (`Bulletin`, `LigneBulletin`, `SyntheseBulletin`) sont des `EntiteEtablissement` classiques ; `GabaritBulletin` suit le patron "système/établissement" et est marquée `IEntiteHybrideEtablissement`.

**Particularité de ce lot (contrairement aux lots 2-4)** : `GabaritBulletinConfiguration.cs` a déjà une ligne système semée via `builder.HasData(...)` (`IdGabaritSystemeParDefaut`, "Gabarit standard") — la première fois que ce cas se représente depuis l'étape 5 (`Permission`/`Role`/`RolePermission`). Cette ligne système sera automatiquement semée à l'identique côté client SQLite dès que la configuration sera partagée via `Persistence.Commun` (exactement le même mécanisme que `Role`/`Permission` aujourd'hui) — **aucun changement de mécanisme requis**, seulement deux ajustements mécaniques supplémentaires par rapport aux lots précédents : (1) le `HasData` existant doit recevoir les 4 nouvelles colonnes de synchro, à l'identique du patron déjà utilisé par `RoleConfiguration.cs` ; (2) la migration générée contiendra donc, en plus des `AddColumn`, un `UpdateData` pour cette ligne déjà semée — contrairement aux lots 2-4 qui n'en avaient aucun.

**Tech Stack:** .NET 8, EF Core 8.0.8, PostgreSQL, SQLite (client), xUnit v2 (tests backend), xUnit v3 (tests Client), Testcontainers.PostgreSql.

**Spec:** `docs/superpowers/specs/2026-09-16-generalisation-synchro-lot-structure-scolaire-design.md` (conception du mécanisme partagé, posée par le lot 1). Pour le patron HasData + colonnes de synchro sur une entité déjà seedée, voir `src/GenieSoft.Persistence.Commun/Configurations/RoleConfiguration.cs` (référence directe, étape 5).

## Global Constraints

- Nommage français partout dans le code.
- Aucune régression sur les suites existantes, en particulier les 7 faits bout-en-bout déjà en place dans `SynchronisationBoutEnBoutTests.cs`.
- Un commit par tâche, message clair, en français.
- Les repositories forts typés existants ne sont jamais remplacés par le registre générique.
- Projets net8.0 (Domain, Application, Infrastructure, Api, Persistence.Commun, Client.Data, Client.Data.Tests, tests/*) : `dotnet` nu suffit. Projet net10.0 (`GenieSoft.Client.Tests`) : non touché par ce plan.
- **Ne PAS modifier** `JournalisationServeurInterceptor.cs`, `PousserChangementsHandler.cs`, `EntiteEtablissementHelper.cs` ni `IEntiteHybrideEtablissement.cs` — déjà génériques, aucun changement de comportement nécessaire pour couvrir ces 4 entités de plus.
- Si une tâche a besoin d'un nom de table témoin "non enregistrée dans le registre", utiliser `"changementserveur"`.
- Toute tâche qui touche `EntitesSynchronisables.cs` doit faire tourner `dotnet test tests/GenieSoft.Domain.Tests` ET `dotnet test tests/GenieSoft.Application.Tests` en entier.
- `dotnet test` ne prend qu'un seul chemin de projet à la fois sur cette configuration — toujours invoquer chaque suite séparément.
- **Mettre à jour le document d'état et le journal de `COLLABORATEUR-DEMARRAGE.md` AVANT de dispatcher la revue finale de branche** (pas après) — leçon des lots 2 et 3, corrigée avec succès au lot 4, à ne pas régresser.

---

### Task 1: Traitement mécanique des 4 entités "Bulletins"

**Files:**
- Modify: `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs`
- Modify: `src/GenieSoft.Domain/Entities/GabaritBulletin.cs`
- Move: `src/GenieSoft.Infrastructure/Persistence/Configurations/{GabaritBulletinConfiguration,BulletinConfiguration,LigneBulletinConfiguration,SyntheseBulletinConfiguration}.cs` → `src/GenieSoft.Persistence.Commun/Configurations/`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextTests.cs`
- Create (generated): migration sous `src/GenieSoft.Infrastructure/Persistence/Migrations/`

**Interfaces:**
- Consumes: `IEntiteHybrideEtablissement` et `EntiteEtablissementHelper.ObtenirEtablissementId(EntiteBase) : Guid?` (déjà existants — ne pas les modifier), `ConfigurationEntiteBaseExtensions.ConfigurerColonnesSynchronisation<TEntite>()` (existant, `GenieSoft.Persistence.Commun.Configurations`).
- Produces: les 4 entités deviennent résolubles via `EntitesSynchronisables.ObtenirType(...)` et disposent d'un `DbSet` dans `GenieSoftLocalDbContext` — consommé par la Tâche 2. `GabaritBulletin` implémente `IEntiteHybrideEtablissement` et sa ligne système (`IdGabaritSystemeParDefaut`) sera semée identiquement côté client dès que sa configuration sera partagée.

`Bulletin`, `LigneBulletin`, `SyntheseBulletin` n'ont pas de `HasData`. `GabaritBulletin` en a un (voir ci-dessus) — traitement particulier détaillé au Step 3.

- [ ] **Step 1: Ajouter le marqueur d'entité hybride**

In `src/GenieSoft.Domain/Entities/GabaritBulletin.cs`, change:
```csharp
public sealed class GabaritBulletin : EntiteBase
```
to:
```csharp
public sealed class GabaritBulletin : EntiteBase, IEntiteHybrideEtablissement
```
(le fichier a déjà `using GenieSoft.Domain.Common;` — aucun nouveau `using` nécessaire, la propriété `EtablissementId` existe déjà.)

- [ ] **Step 2: Enregistrer les 4 entités dans EntitesSynchronisables**

In `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs`, the `Types` array currently ends with:
```csharp
        typeof(Recu),
        typeof(Paiement),
        typeof(SyntheseFinanciereEleve),
    ];
```
Change it to:
```csharp
        typeof(Recu),
        typeof(Paiement),
        typeof(SyntheseFinanciereEleve),
        typeof(GabaritBulletin),
        typeof(Bulletin),
        typeof(LigneBulletin),
        typeof(SyntheseBulletin),
    ];
```
(ne touche à rien d'autre dans le fichier — les 47 entrées existantes restent identiques, dans le même ordre.)

- [ ] **Step 3: Déplacer les 4 configurations vers Persistence.Commun**

Pour `BulletinConfiguration.cs`, `LigneBulletinConfiguration.cs` et
`SyntheseBulletinConfiguration.cs` : déplacer de
`src/GenieSoft.Infrastructure/Persistence/Configurations/` vers
`src/GenieSoft.Persistence.Commun/Configurations/` (avec `git mv`), changer
le `namespace` en `GenieSoft.Persistence.Commun.Configurations`, et
insérer `builder.ConfigurerColonnesSynchronisation();` immédiatement après
la dernière ligne `builder.Property(... => ...DateModification).HasColumnName("date_modification");`,
avant tout `builder.HasIndex`/`builder.HasOne` — patron identique aux
lots précédents.

Pour `GabaritBulletinConfiguration.cs` : même déplacement et même
namespace, mais avec DEUX changements dans le corps de `Configure` (pas
un seul) :

1. Insérer `builder.ConfigurerColonnesSynchronisation();` immédiatement
   après `builder.Property(g => g.DateModification).HasColumnName("date_modification");`,
   avant `builder.HasIndex`.
2. Ajouter les 4 propriétés de synchro à l'objet anonyme du `HasData`
   existant, à l'identique du patron de `RoleConfiguration.cs`.

Fichier complet attendu pour `GabaritBulletinConfiguration.cs` après ces
deux changements :
```csharp
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class GabaritBulletinConfiguration : IEntityTypeConfiguration<GabaritBulletin>
{
    public static readonly Guid IdGabaritSystemeParDefaut = Guid.Parse("00000000-0000-0000-0005-000000000001");

    public void Configure(EntityTypeBuilder<GabaritBulletin> builder)
    {
        builder.ToTable("gabarit_bulletin");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).HasColumnName("gabarit_id");
        builder.Property(g => g.Nom).HasColumnName("nom").IsRequired().HasMaxLength(150);
        builder.Property(g => g.EnteteHtml).HasColumnName("entete_html");
        builder.Property(g => g.PiedPageHtml).HasColumnName("pied_page_html");
        builder.Property(g => g.ConfigurationMisePage).HasColumnName("configuration_mise_page").HasColumnType("jsonb");
        builder.Property(g => g.ParDefaut).HasColumnName("par_defaut").IsRequired();
        builder.Property(g => g.Systeme).HasColumnName("systeme").IsRequired();
        builder.Property(g => g.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(g => g.ValidationAvantPublication).HasColumnName("validation_avant_publication").IsRequired();
        builder.Property(g => g.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(g => g.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(g => g.EtablissementId).IsUnique().HasFilter("par_defaut = true AND etablissement_id IS NOT NULL");

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(g => g.EtablissementId).OnDelete(DeleteBehavior.Restrict);

        builder.HasData(new
        {
            Id = IdGabaritSystemeParDefaut,
            Nom = "Gabarit standard",
            EnteteHtml = (string?)null,
            PiedPageHtml = (string?)null,
            ConfigurationMisePage = (string?)null,
            ParDefaut = true,
            Systeme = true,
            EtablissementId = (Guid?)null,
            ValidationAvantPublication = false,
            DateCreation = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            DateModification = (DateTime?)null,
            EstSupprime = false,
            SupprimeLe = (DateTime?)null,
            SupprimeParId = (Guid?)null,
            HorodatagesChamps = "{}"
        });
    }
}
```
(seuls changements par rapport à l'original : la ligne `namespace`, la
ligne `builder.ConfigurerColonnesSynchronisation();`, et les 4 dernières
propriétés du `HasData`. Tout le reste — `ToTable`, `HasKey`,
`HasIndex`/`HasFilter`, `HasOne`, les valeurs déjà présentes du `HasData`
— reste identique caractère pour caractère.)

**Ne PAS modifier `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs`** —
son ignore-loop dérive automatiquement son exclusion d'`EntitesSynchronisables`.

- [ ] **Step 4: Ajouter les 4 DbSet et configurations à GenieSoftLocalDbContext**

In `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`,
add these 4 `DbSet` properties juste après `SynthesesFinancieresEleve` et
avant `ChangementsSortants` :
```csharp
    public DbSet<GabaritBulletin> GabaritsBulletin => Set<GabaritBulletin>();
    public DbSet<Bulletin> Bulletins => Set<Bulletin>();
    public DbSet<LigneBulletin> LignesBulletin => Set<LigneBulletin>();
    public DbSet<SyntheseBulletin> SynthesesBulletin => Set<SyntheseBulletin>();
```

and add these 4 `ApplyConfiguration` calls in `OnModelCreating`, après les
47 existants (après `SyntheseFinanciereEleveConfiguration()`, avant le bloc
`modelBuilder.Entity<ChangementSortant>(...)`) :
```csharp
        modelBuilder.ApplyConfiguration(new GabaritBulletinConfiguration());
        modelBuilder.ApplyConfiguration(new BulletinConfiguration());
        modelBuilder.ApplyConfiguration(new LigneBulletinConfiguration());
        modelBuilder.ApplyConfiguration(new SyntheseBulletinConfiguration());
```

Aucun nouveau `using` nécessaire. Mettre à jour le commentaire de doc de
la classe et celui de `CreerOptions` pour ajouter "les 4 entités de
bulletins" à la liste existante.

- [ ] **Step 5: Write the local-persistence tests**

Read `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextTests.cs`
in full first to match its exact existing conventions, puis ajouter à la
fin de la classe :
```csharp

    [Fact]
    public async Task Le_contexte_local_seme_le_gabarit_bulletin_systeme_via_HasData()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var gabaritSysteme = await contexte.GabaritsBulletin.SingleOrDefaultAsync(
                g => g.Id == GabaritBulletinConfiguration.IdGabaritSystemeParDefaut, TestContext.Current.CancellationToken);

            Assert.NotNull(gabaritSysteme);
            Assert.True(gabaritSysteme!.Systeme);
            Assert.Equal("Gabarit standard", gabaritSysteme.Nom);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }

    [Fact]
    public async Task Le_contexte_local_persiste_un_gabarit_bulletin_personnalise()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var gabaritPersonnalise = new GabaritBulletin(
                "Gabarit personnalisé (test)", null, null, null,
                parDefaut: false, systeme: false, etablissementId, validationAvantPublication: false);
            contexte.GabaritsBulletin.Add(gabaritPersonnalise);

            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(1, await contexte.GabaritsBulletin.CountAsync(
                g => g.Nom == "Gabarit personnalisé (test)", TestContext.Current.CancellationToken));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }
```
(deux faits distincts plutôt qu'un seul : le premier prouve que le
seed HasData fonctionne côté client SANS écrire quoi que ce soit — c'est
la garantie clé de ce lot — le second prouve la persistance d'une ligne
personnalisée, comme les lots précédents.)

- [ ] **Step 6: Générer et vérifier la migration**

Run: `dotnet ef migrations add GeneraliserSynchronisationBulletins --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected : crée le fichier de migration avec 16 `AddColumn` (4 colonnes ×
4 tables : `gabarit_bulletin`, `bulletin`, `ligne_bulletin`,
`synthese_bulletin`) ET **exactement 1 `UpdateData`** — pour la ligne
`IdGabaritSystemeParDefaut` déjà semée dans `gabarit_bulletin`, fixant ses
4 nouvelles colonnes de synchro (`est_supprime=false`,
`supprime_le=null`, `supprime_par_id=null`, `horodatages_champs="{}"`).
**C'est la première différence de forme avec les migrations des lots 2-4
(qui avaient toutes 0 `UpdateData`)** — un `UpdateData` ici est attendu,
pas un signe d'erreur. En revanche, si un `AddColumn` manque pour l'une
des 4 tables, ou si le `UpdateData` touche autre chose que
`gabarit_bulletin`, un déplacement de configuration de l'étape 3 a été
oublié ou mal fait — corriger et régénérer
(`dotnet ef migrations remove --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
d'abord).

- [ ] **Step 7: Run tests to verify everything passes**

Run separately (jamais plusieurs chemins dans la même invocation) :
`dotnet test tests/GenieSoft.Domain.Tests`
`dotnet test tests/GenieSoft.Application.Tests`
Expected: all pass — obligatoire car `EntitesSynchronisables.cs` a changé.

`dotnet test tests/GenieSoft.Infrastructure.Tests`
`dotnet test tests/GenieSoft.Api.Tests`
Expected: all pass — ces suites migrent une base Postgres éphémère
fraîche à chaque run ; un passage vert prouve que la migration (y compris
son `UpdateData`) s'applique proprement à une base neuve, où la ligne
`IdGabaritSystemeParDefaut` est insérée par une migration ANTÉRIEURE à
celle-ci (celle qui a créé `gabarit_bulletin`) puis mise à jour par
celle-ci.

`dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: all pass, y compris les 2 nouveaux tests et les 8 faits
bout-en-bout existants (inchangés).

- [ ] **Step 8: Apply the migration to the real local development Postgres**

Run: `dotnet ef database update --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected: succeeds. Vérifier avec
`dotnet ef migrations list --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
que `GeneraliserSynchronisationBulletins` apparaît bien appliquée. Si
aucun Postgres local n'est accessible, démarrer un conteneur équivalent
manuellement (même image/port/identifiants que `docker-compose.yml`) sans
modifier aucun fichier du projet.

- [ ] **Step 9: Commit**

```bash
git add src/GenieSoft.Domain src/GenieSoft.Persistence.Commun src/GenieSoft.Infrastructure/Persistence/Migrations src/GenieSoft.Client/GenieSoft.Client.Data src/GenieSoft.Client/GenieSoft.Client.Data.Tests
git commit -m "feat(sync): généralise le registre aux 4 entités de bulletins

GabaritBulletin, Bulletin, LigneBulletin, SyntheseBulletin rejoignent
EntitesSynchronisables. GabaritBulletin marquée IEntiteHybrideEtablissement
— sa ligne système déjà semée via HasData (IdGabaritSystemeParDefaut) est
désormais semée identiquement côté client SQLite, comme Permission/Role
depuis l'étape 5 ; sa fusion des changements et sa détection par
JournalisationServeurInterceptor/PousserChangementsHandler ne nécessitent
aucun changement de ces fichiers, déjà génériques depuis le lot 1."
```

---

### Task 2: Preuve bout-en-bout — un gabarit de bulletin personnalisé se synchronise

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Consumes: `ObtenirClientAuthentifieAsync(string suffixe)`, `CreerBaseLocale(out string cheminFichier)`, `MoteurSynchronisation.SynchroniserAsync` (existants), `GenieSoftLocalDbContext.GabaritsBulletin` (Task 1).

- [ ] **Step 1: Write the failing test**

Add to `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`,
inside the `SynchronisationBoutEnBoutTests` class, after the last existing
fact (`Un_type_frais_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil`),
before the closing brace of the class :
```csharp

    [Fact]
    public async Task Un_gabarit_bulletin_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var gabarit = new GenieSoft.Domain.Entities.GabaritBulletin(
            $"Gabarit {suffixe}", null, null, null,
            parDefaut: false, systeme: false, etablissementId, validationAvantPublication: false);
        var gabaritIdCreeParA = gabarit.Id;
        contexteA.GabaritsBulletin.Add(gabarit);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var gabaritRecuParB = await contexteB.GabaritsBulletin.FirstOrDefaultAsync(
            g => g.Id == gabaritIdCreeParA, TestContext.Current.CancellationToken);
        Assert.NotNull(gabaritRecuParB);
        Assert.Equal($"Gabarit {suffixe}", gabaritRecuParB!.Nom);
        Assert.Equal(etablissementId, gabaritRecuParB.EtablissementId);

        // Le gabarit système pré-semé doit être présent identiquement sur
        // les deux appareils, sans être passé par la synchro.
        var gabaritSystemeSurB = await contexteB.GabaritsBulletin.SingleOrDefaultAsync(
            g => g.Id == GabaritBulletinConfiguration.IdGabaritSystemeParDefaut, TestContext.Current.CancellationToken);
        Assert.NotNull(gabaritSystemeSurB);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }
```
(`GabaritBulletinConfiguration` vit dans `GenieSoft.Persistence.Commun.Configurations`
— vérifier que ce `using` est déjà présent dans le fichier ; sinon
l'ajouter.)

- [ ] **Step 2: Run test to verify it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Un_gabarit_bulletin_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil`
Expected (Task 1 already done and committed): PASS immédiatement. Si elle
échoue sur l'assertion du gabarit système (`gabaritSystemeSurB`), vérifier
que le `HasData` mis à jour à la Tâche 1 a bien été appliqué à la base
que `SynchronisationApiFactory` utilise — c'est un vrai écart à
diagnostiquer, pas quelque chose à forcer au vert.

- [ ] **Step 3: Full regression run — every test project touched by this whole plan**

Run: `dotnet test tests/GenieSoft.Domain.Tests`, `dotnet test tests/GenieSoft.Application.Tests`, `dotnet test tests/GenieSoft.Infrastructure.Tests`, `dotnet test tests/GenieSoft.Api.Tests`, `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests` (all bare `dotnet`, net8.0, chacun séparément).
Expected: all pass.

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "test(sync): prouve qu'un gabarit de bulletin personnalisé se synchronise entre deux appareils

Preuve bout-en-bout que le mécanisme partagé (IEntiteHybrideEtablissement)
couvre les 4 entités du lot 5 sans changement de code, et que la ligne
système pré-semée via HasData (IdGabaritSystemeParDefaut) coexiste
correctement avec une ligne personnalisée synchronisée."
```

---

## Après ce plan

Mettre à jour `docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md`
pour marquer le lot 5 terminé, avec un commit dédié — **avant** de
dispatcher la revue finale de branche (patron du lot 4, à reconduire).
Mettre aussi à jour `COLLABORATEUR-DEMARRAGE.md` (journal des commits,
section 7 ; section 3 si le prochain lot à attaquer change).

Le dernier lot restant (Emploi du temps / divers, 6 entités) réutilise le
même mécanisme partagé sans nouvelle conception — il n'aura plus besoin
que de son propre "Task 1" (traitement mécanique) et de sa propre preuve
bout-en-bout. Après ce lot, le sous-projet 2 de l'étape 6 sera
intégralement terminé.
