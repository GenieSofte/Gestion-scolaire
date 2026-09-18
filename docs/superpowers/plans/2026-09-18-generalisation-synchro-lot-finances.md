# Généralisation du registre de synchronisation — lot 4 (Finances) — Plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Étendre le registre de synchronisation offline-first aux 7 entités du domaine "Finances" (`TypeFrais`, `PeriodeFrais`, `ModePaiement`, `Echeancier`, `Recu`, `Paiement`, `SyntheseFinanciereEleve`).

**Architecture:** Aucune nouvelle conception — ce lot réutilise tel quel le mécanisme partagé posé par le lot 1 et déjà réutilisé sans changement par les lots 2 et 3 (`IEntiteHybrideEtablissement`, `EntiteEtablissementHelper`, `JournalisationServeurInterceptor`, `PousserChangementsHandler`). 4 des 7 entités sont des `EntiteEtablissement` classiques ; 3 (`TypeFrais`, `PeriodeFrais`, `ModePaiement`) suivent le patron "système/établissement" déjà utilisé par `StatutEleve`/`MotifAbsence`/`BaremeNotation` et sont marquées `IEntiteHybrideEtablissement`.

**Tech Stack:** .NET 8, EF Core 8.0.8, PostgreSQL, SQLite (client), xUnit v2 (tests backend), xUnit v3 (tests Client), Testcontainers.PostgreSql.

**Spec:** `docs/superpowers/specs/2026-09-16-generalisation-synchro-lot-structure-scolaire-design.md` (conception du mécanisme partagé, posée par le lot 1 — ce lot ne fait qu'appliquer le même traitement mécanique à 7 entités de plus, sans y toucher).

## Global Constraints

- Nommage français partout dans le code.
- Aucune régression sur les suites existantes, en particulier les 6 faits bout-en-bout déjà en place dans `SynchronisationBoutEnBoutTests.cs` (`Eleve`, `Utilisateur`, l'utilisateur amorcé côté serveur, `StatutEleve`, `MotifAbsence`, `BaremeNotation`).
- Un commit par tâche, message clair, en français.
- Les repositories forts typés existants ne sont jamais remplacés par le registre générique.
- Projets net8.0 (Domain, Application, Infrastructure, Api, Persistence.Commun, Client.Data, Client.Data.Tests, tests/*) : `dotnet` nu suffit. Projet net10.0 (`GenieSoft.Client.Tests`) : non touché par ce plan.
- **Ne PAS modifier** `JournalisationServeurInterceptor.cs`, `PousserChangementsHandler.cs`, `EntiteEtablissementHelper.cs` ni `IEntiteHybrideEtablissement.cs` — ils sont déjà génériques et ne nécessitent aucun changement pour couvrir ces 7 entités de plus.
- Si une tâche a besoin d'un nom de table témoin "non enregistrée dans le registre", utiliser `"changementserveur"` — `ChangementServeur` n'hérite pas d'`EntiteBase` et ne peut structurellement jamais rejoindre `EntitesSynchronisables`.
- Toute tâche qui touche `EntitesSynchronisables.cs` doit faire tourner `dotnet test tests/GenieSoft.Domain.Tests` ET `dotnet test tests/GenieSoft.Application.Tests` en entier (pas seulement les suites visées par ses propres fichiers).
- `dotnet test` ne prend qu'un seul chemin de projet à la fois sur cette configuration (`dotnet test <chemin1> <chemin2>` échoue avec `MSB1008: Un seul projet peut être spécifié`) — toujours invoquer chaque suite séparément.

---

### Task 1: Traitement mécanique des 7 entités "Finances"

**Files:**
- Modify: `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs`
- Modify: `src/GenieSoft.Domain/Entities/TypeFrais.cs`
- Modify: `src/GenieSoft.Domain/Entities/PeriodeFrais.cs`
- Modify: `src/GenieSoft.Domain/Entities/ModePaiement.cs`
- Move: `src/GenieSoft.Infrastructure/Persistence/Configurations/{TypeFraisConfiguration,PeriodeFraisConfiguration,ModePaiementConfiguration,EcheancierConfiguration,RecuConfiguration,PaiementConfiguration,SyntheseFinanciereEleveConfiguration}.cs` → `src/GenieSoft.Persistence.Commun/Configurations/`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextTests.cs`
- Create (generated): migration sous `src/GenieSoft.Infrastructure/Persistence/Migrations/`

**Interfaces:**
- Consumes: `IEntiteHybrideEtablissement` et `EntiteEtablissementHelper.ObtenirEtablissementId(EntiteBase) : Guid?` (déjà existants, `GenieSoft.Domain.Common` — ne pas les modifier), `ConfigurationEntiteBaseExtensions.ConfigurerColonnesSynchronisation<TEntite>()` (existant, `GenieSoft.Persistence.Commun.Configurations`).
- Produces: les 7 entités listées deviennent résolubles via `EntitesSynchronisables.ObtenirType(...)` et disposent d'un `DbSet` dans `GenieSoftLocalDbContext` — consommé par la Tâche 2. `TypeFrais`, `PeriodeFrais`, `ModePaiement` implémentent `IEntiteHybrideEtablissement`, donc automatiquement journalisées et cloisonnées par les mécanismes existants sans changement de code.

Aucune des 7 configurations n'a de `HasData`. Toutes les 7 mappent `DateModification` via `builder.Property(...)` (aucune ne l'`Ignore`, contrairement à 3 fichiers des lots 2-3) : le point d'insertion de `ConfigurerColonnesSynchronisation()` est donc uniforme cette fois.

- [ ] **Step 1: Ajouter les 3 marqueurs d'entités hybrides**

In `src/GenieSoft.Domain/Entities/TypeFrais.cs`, change:
```csharp
public sealed class TypeFrais : EntiteBase
```
to:
```csharp
public sealed class TypeFrais : EntiteBase, IEntiteHybrideEtablissement
```
(le fichier a déjà `using GenieSoft.Domain.Common;` — aucun nouveau `using` nécessaire, la propriété `EtablissementId` existe déjà.)

In `src/GenieSoft.Domain/Entities/PeriodeFrais.cs`, change:
```csharp
public sealed class PeriodeFrais : EntiteBase
```
to:
```csharp
public sealed class PeriodeFrais : EntiteBase, IEntiteHybrideEtablissement
```

In `src/GenieSoft.Domain/Entities/ModePaiement.cs`, change:
```csharp
public sealed class ModePaiement : EntiteBase
```
to:
```csharp
public sealed class ModePaiement : EntiteBase, IEntiteHybrideEtablissement
```

- [ ] **Step 2: Enregistrer les 7 entités dans EntitesSynchronisables**

In `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs`, the `Types` array currently ends with:
```csharp
        typeof(JournalAuditNotes),
        typeof(SynthesePeriodeEleve),
    ];
```
Change it to:
```csharp
        typeof(JournalAuditNotes),
        typeof(SynthesePeriodeEleve),
        typeof(TypeFrais),
        typeof(PeriodeFrais),
        typeof(ModePaiement),
        typeof(Echeancier),
        typeof(Recu),
        typeof(Paiement),
        typeof(SyntheseFinanciereEleve),
    ];
```
(ne touche à rien d'autre dans le fichier — les 40 entrées existantes restent identiques, dans le même ordre.)

- [ ] **Step 3: Déplacer les 7 configurations vers Persistence.Commun**

Pour chacun des 7 fichiers ci-dessous, déplacer de
`src/GenieSoft.Infrastructure/Persistence/Configurations/` vers
`src/GenieSoft.Persistence.Commun/Configurations/` (avec `git mv` pour
préserver l'historique), changer la ligne
`namespace GenieSoft.Infrastructure.Persistence.Configurations;` en
`namespace GenieSoft.Persistence.Commun.Configurations;`, et insérer
`builder.ConfigurerColonnesSynchronisation();` immédiatement après la
dernière ligne `builder.Property(... => ...DateModification).HasColumnName("date_modification");`
de chaque fichier, avant tout `builder.HasIndex`/`builder.HasOne` :

- `TypeFraisConfiguration.cs`
- `PeriodeFraisConfiguration.cs`
- `ModePaiementConfiguration.cs`
- `EcheancierConfiguration.cs`
- `RecuConfiguration.cs`
- `PaiementConfiguration.cs`
- `SyntheseFinanciereEleveConfiguration.cs`

Exemple concret pour `TypeFraisConfiguration.cs` (namespace changé,
`ConfigurerColonnesSynchronisation()` inséré après le dernier `Property`,
reste du fichier inchangé) :
```csharp
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class TypeFraisConfiguration : IEntityTypeConfiguration<TypeFrais>
{
    public void Configure(EntityTypeBuilder<TypeFrais> builder)
    {
        builder.ToTable("type_frais");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("type_frais_id");
        builder.Property(t => t.Nom).HasColumnName("nom").IsRequired().HasMaxLength(150);
        builder.Property(t => t.Code).HasColumnName("code").HasMaxLength(50);
        builder.Property(t => t.Obligatoire).HasColumnName("obligatoire").IsRequired();
        builder.Property(t => t.Recurrent).HasColumnName("recurrent").IsRequired();
        builder.Property(t => t.MontantDefaut).HasColumnName("montant_defaut").HasColumnType("decimal(12,2)");
        builder.Property(t => t.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(t => t.Systeme).HasColumnName("systeme").IsRequired();
        builder.Property(t => t.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(t => t.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(t => t.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
```
Les 6 autres suivent exactement le même patron (namespace changé, ligne
insérée immédiatement après le dernier `Property(...DateModification...)`,
tout le reste identique à l'existant — ne modifier ni `ToTable`, ni les
noms de colonnes, ni les `HasIndex`/`HasOne`).

`ConfigurerColonnesSynchronisation()` est résolue sans nouveau `using` : la
méthode d'extension vit dans `GenieSoft.Persistence.Commun.Configurations`,
le même namespace que le fichier après déplacement.

**Ne PAS modifier `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs`** —
sa boucle d'ignore dérive déjà automatiquement son exclusion
d'`EntitesSynchronisables` depuis l'étape 5 ; l'ajout au registre (Step 2)
suffit à faire sortir ces 7 entités de la liste d'exclusion sans aucun
changement de code.

- [ ] **Step 4: Ajouter les 7 DbSet et configurations à GenieSoftLocalDbContext**

In `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`,
add these 7 `DbSet` properties juste après `SynthesesPeriodeEleve` et avant
`ChangementsSortants` (même style que les existants — nom au pluriel
identique à `GenieSoftDbContext.cs`) :
```csharp
    public DbSet<TypeFrais> TypesFrais => Set<TypeFrais>();
    public DbSet<PeriodeFrais> PeriodesFrais => Set<PeriodeFrais>();
    public DbSet<ModePaiement> ModesPaiement => Set<ModePaiement>();
    public DbSet<Echeancier> Echeanciers => Set<Echeancier>();
    public DbSet<Recu> Recus => Set<Recu>();
    public DbSet<Paiement> Paiements => Set<Paiement>();
    public DbSet<SyntheseFinanciereEleve> SynthesesFinancieresEleve => Set<SyntheseFinanciereEleve>();
```

and add these 7 `ApplyConfiguration` calls in `OnModelCreating`, après les
40 existants (après `SynthesePeriodeEleveConfiguration()`, avant le bloc
`modelBuilder.Entity<ChangementSortant>(...)`) :
```csharp
        modelBuilder.ApplyConfiguration(new TypeFraisConfiguration());
        modelBuilder.ApplyConfiguration(new PeriodeFraisConfiguration());
        modelBuilder.ApplyConfiguration(new ModePaiementConfiguration());
        modelBuilder.ApplyConfiguration(new EcheancierConfiguration());
        modelBuilder.ApplyConfiguration(new RecuConfiguration());
        modelBuilder.ApplyConfiguration(new PaiementConfiguration());
        modelBuilder.ApplyConfiguration(new SyntheseFinanciereEleveConfiguration());
```

Aucun nouveau `using` nécessaire (`GenieSoft.Domain.Entities` et
`GenieSoft.Persistence.Commun.Configurations` sont déjà importés). Mettre
à jour le commentaire de doc de la classe et celui de `CreerOptions` pour
ajouter "les 7 entités de finances" à la liste existante.

- [ ] **Step 5: Write the local-persistence test**

Read `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextTests.cs`
in full first to match its exact existing conventions (cancellation token
usage, disposal pattern via `CreerContexteAsync()`), puis ajouter à la fin
de la classe :
```csharp

    [Fact]
    public async Task Le_contexte_local_persiste_un_type_frais_personnalise_et_systeme()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var typeSysteme = new TypeFrais("Frais système (test)", "SYSTEME-TEST", obligatoire: true, recurrent: false, montantDefaut: null, systeme: true, etablissementId: null);
            var typePersonnalise = new TypeFrais("Frais personnalisé (test)", "PERSO-TEST", obligatoire: false, recurrent: true, montantDefaut: 5000m, systeme: false, etablissementId);
            contexte.TypesFrais.Add(typeSysteme);
            contexte.TypesFrais.Add(typePersonnalise);

            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(2, await contexte.TypesFrais.CountAsync(
                t => t.Code == "SYSTEME-TEST" || t.Code == "PERSO-TEST", TestContext.Current.CancellationToken));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }
```

- [ ] **Step 6: Générer et vérifier la migration**

Run: `dotnet ef migrations add GeneraliserSynchronisationFinances --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected: crée le fichier de migration avec 28 `AddColumn` (4 colonnes ×
7 tables : `type_frais`, `periode_frais`, `mode_paiement`, `echeancier`,
`recu`, `paiement`, `synthese_financiere_eleve`), aucun `UpdateData` (pas
de seed sur ces tables). Si un `AddColumn` manque pour l'une des 7 tables,
un déplacement de configuration de l'étape 3 a été oublié ou mal fait —
corriger et régénérer
(`dotnet ef migrations remove --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
d'abord).

- [ ] **Step 7: Run tests to verify everything passes**

Run separately (jamais plusieurs chemins dans la même invocation) :
`dotnet test tests/GenieSoft.Domain.Tests`
`dotnet test tests/GenieSoft.Application.Tests`
Expected: all pass — obligatoire car `EntitesSynchronisables.cs` a changé.

`dotnet test tests/GenieSoft.Infrastructure.Tests`
`dotnet test tests/GenieSoft.Api.Tests`
Expected: all pass — ces suites migrent une base Postgres éphémère fraîche
à chaque run, donc un passage vert prouve que la migration s'applique
proprement.

`dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: all pass, y compris le nouveau test et les 6 faits bout-en-bout
existants (inchangés).

- [ ] **Step 8: Apply the migration to the real local development Postgres**

Run: `dotnet ef database update --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected: succeeds. Vérifier avec
`dotnet ef migrations list --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
que `GeneraliserSynchronisationFinances` apparaît bien appliquée. Si aucun
Postgres local n'est accessible (`docker compose` indisponible dans
l'environnement d'exécution), démarrer un conteneur équivalent
manuellement (même image/port/identifiants que `docker-compose.yml`) sans
modifier aucun fichier du projet — c'est une action d'environnement, pas
un changement de code.

- [ ] **Step 9: Commit**

```bash
git add src/GenieSoft.Domain src/GenieSoft.Persistence.Commun src/GenieSoft.Infrastructure/Persistence/Migrations src/GenieSoft.Client/GenieSoft.Client.Data src/GenieSoft.Client/GenieSoft.Client.Data.Tests
git commit -m "feat(sync): généralise le registre aux 7 entités de finances

TypeFrais, PeriodeFrais, ModePaiement, Echeancier, Recu, Paiement,
SyntheseFinanciereEleve rejoignent EntitesSynchronisables.
TypeFrais/PeriodeFrais/ModePaiement marquées IEntiteHybrideEtablissement —
détectées sans changement de code par JournalisationServeurInterceptor et
PousserChangementsHandler, déjà génériques depuis le lot 1."
```

---

### Task 2: Preuve bout-en-bout — un type de frais personnalisé se synchronise

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Consumes: `ObtenirClientAuthentifieAsync(string suffixe)`, `CreerBaseLocale(out string cheminFichier)`, `MoteurSynchronisation.SynchroniserAsync` (existants), `GenieSoftLocalDbContext.TypesFrais` (Task 1).

- [ ] **Step 1: Write the failing test**

Add to `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`,
inside the `SynchronisationBoutEnBoutTests` class, after the last existing
fact (`Un_bareme_notation_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil`),
before the closing brace of the class :
```csharp

    [Fact]
    public async Task Un_type_frais_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var typeFrais = new GenieSoft.Domain.Entities.TypeFrais(
            "Frais personnalisé", $"PERSO-{suffixe}", obligatoire: false, recurrent: false, montantDefaut: null, systeme: false, etablissementId);
        var typeFraisIdCreeParA = typeFrais.Id;
        contexteA.TypesFrais.Add(typeFrais);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var typeFraisRecuParB = await contexteB.TypesFrais.FirstOrDefaultAsync(
            t => t.Id == typeFraisIdCreeParA, TestContext.Current.CancellationToken);
        Assert.NotNull(typeFraisRecuParB);
        Assert.Equal($"PERSO-{suffixe}", typeFraisRecuParB!.Code);
        Assert.Equal(etablissementId, typeFraisRecuParB.EtablissementId);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }
```

- [ ] **Step 2: Run test to verify it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Un_type_frais_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil`
Expected (Task 1 already done and committed): PASS immédiatement — cette
tâche n'ajoute aucun code de production, elle prouve la capacité déjà
construite par le mécanisme partagé du lot 1 et le traitement mécanique de
la Tâche 1. Si elle échoue, c'est un vrai écart à diagnostiquer (vérifier
que la migration de la Tâche 1 a bien été appliquée à la base que
`SynchronisationApiFactory` utilise — elle migre une base Testcontainers
fraîche à chaque run, donc ce n'est normalement pas un souci), pas quelque
chose à forcer au vert.

- [ ] **Step 3: Full regression run — every test project touched by this whole plan**

Run: `dotnet test tests/GenieSoft.Domain.Tests`, `dotnet test tests/GenieSoft.Application.Tests`, `dotnet test tests/GenieSoft.Infrastructure.Tests`, `dotnet test tests/GenieSoft.Api.Tests`, `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests` (all bare `dotnet`, net8.0, chacun séparément).
Expected: all pass — ceci clôture le lot 4, un balayage complet est donc
justifié, pas seulement les projets touchés par cette tâche.

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "test(sync): prouve qu'un type de frais personnalisé se synchronise entre deux appareils

Preuve bout-en-bout que le mécanisme partagé (IEntiteHybrideEtablissement)
couvre aussi les 7 entités du lot 4 sans changement de code."
```

---

## Après ce plan

Mettre à jour `docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md`
pour marquer le lot 4 terminé, avec un commit dédié — cette mise à jour
n'est pas une tâche numérotée ci-dessus car elle ne produit ni code ni
test, mais elle doit suivre immédiatement la Tâche 2, **avant** de
dispatcher la revue finale de branche (leçon des lots 2 et 3 : ce point a
été oublié deux fois de suite et corrigé après coup par la revue finale —
ne pas laisser un 3e lot répéter l'erreur). Mettre aussi à jour
`COLLABORATEUR-DEMARRAGE.md` (journal des commits, section 7 ; section 3 si
le prochain lot à attaquer change) par tâche au fur et à mesure de
l'exécution.

Les 2 lots restants (Bulletins, Emploi du temps/divers) réutilisent le
même mécanisme partagé sans nouvelle conception — chacun n'aura plus
besoin que de son propre "Task 1" (traitement mécanique) et de sa propre
preuve bout-en-bout.
