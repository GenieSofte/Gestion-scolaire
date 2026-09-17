# Généralisation du registre de synchronisation — lot 3 (Notes & évaluations) — Plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Étendre le registre de synchronisation offline-first aux 8 entités du domaine "Notes & évaluations" (`PeriodeNotation`, `CoefficientMatiere`, `BaremeNotation`, `TypeEvaluation`, `Evaluation`, `Note`, `JournalAuditNotes`, `SynthesePeriodeEleve`), et corriger un angle mort de documentation relevé par la revue finale du lot 2 : 3 doc-commentaires du mécanisme partagé énumèrent encore nommément seulement 3 entités hybrides alors qu'il y en aura 9 après ce lot.

**Architecture:** Aucune nouvelle conception — ce lot réutilise tel quel le mécanisme partagé posé par le lot 1 et déjà réutilisé sans changement par le lot 2 (`IEntiteHybrideEtablissement`, `EntiteEtablissementHelper`, `JournalisationServeurInterceptor`, `PousserChangementsHandler`). 6 des 8 entités sont des `EntiteEtablissement` classiques ; 2 (`BaremeNotation`, `TypeEvaluation`) suivent le patron "système/établissement" déjà utilisé par `StatutEleve`/`MotifAbsence` et sont marquées `IEntiteHybrideEtablissement`.

**Tech Stack:** .NET 8, EF Core 8.0.8, PostgreSQL, SQLite (client), xUnit v2 (tests backend), xUnit v3 (tests Client), Testcontainers.PostgreSql.

**Spec:** `docs/superpowers/specs/2026-09-16-generalisation-synchro-lot-structure-scolaire-design.md` (conception du mécanisme partagé, posée par le lot 1 — ce lot ne fait qu'appliquer le même traitement mécanique à 8 entités de plus, sans y toucher, plus une correction de documentation ciblée).

## Global Constraints

- Nommage français partout dans le code.
- Aucune régression sur les suites existantes, en particulier les 5 faits bout-en-bout déjà en place dans `SynchronisationBoutEnBoutTests.cs` (`Eleve`, `Utilisateur`, l'utilisateur amorcé côté serveur, `StatutEleve` personnalisé, `MotifAbsence` personnalisé).
- Un commit par tâche, message clair, en français.
- Les repositories forts typés existants ne sont jamais remplacés par le registre générique.
- Projets net8.0 (Domain, Application, Infrastructure, Api, Persistence.Commun, Client.Data, Client.Data.Tests, tests/*) : `dotnet` nu suffit. Projet net10.0 (`GenieSoft.Client.Tests`) : non touché par ce plan.
- **Ne PAS modifier le comportement** de `JournalisationServeurInterceptor.cs`, `PousserChangementsHandler.cs`, `EntiteEtablissementHelper.cs` ni `IEntiteHybrideEtablissement.cs` — ils sont déjà génériques (lot 1) et ne nécessitent aucun changement de LOGIQUE pour couvrir ces 8 entités de plus. La Tâche 3 de ce plan touche ces 4 fichiers mais UNIQUEMENT leurs doc-commentaires (aucune ligne de code exécutable ne change) — voir cette tâche pour le contenu exact.
- Si une tâche a besoin d'un nom de table témoin "non enregistrée dans le registre", utiliser `"changementserveur"` — `ChangementServeur` n'hérite pas d'`EntiteBase` et ne peut structurellement jamais rejoindre `EntitesSynchronisables`.
- Toute tâche qui touche `EntitesSynchronisables.cs` doit faire tourner `dotnet test tests/GenieSoft.Domain.Tests` ET `dotnet test tests/GenieSoft.Application.Tests` en entier (pas seulement les suites visées par ses propres fichiers).
- `dotnet test` ne prend qu'un seul chemin de projet à la fois sur cette configuration (`dotnet test <chemin1> <chemin2>` échoue avec `MSB1008: Un seul projet peut être spécifié`) — toujours invoquer chaque suite séparément.

---

### Task 1: Traitement mécanique des 8 entités "Notes & évaluations"

**Files:**
- Modify: `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs`
- Modify: `src/GenieSoft.Domain/Entities/BaremeNotation.cs`
- Modify: `src/GenieSoft.Domain/Entities/TypeEvaluation.cs`
- Move: `src/GenieSoft.Infrastructure/Persistence/Configurations/{PeriodeNotationConfiguration,CoefficientMatiereConfiguration,BaremeNotationConfiguration,TypeEvaluationConfiguration,EvaluationConfiguration,NoteConfiguration,JournalAuditNotesConfiguration,SynthesePeriodeEleveConfiguration}.cs` → `src/GenieSoft.Persistence.Commun/Configurations/`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextTests.cs`
- Create (generated): migration sous `src/GenieSoft.Infrastructure/Persistence/Migrations/`

**Interfaces:**
- Consumes: `IEntiteHybrideEtablissement` et `EntiteEtablissementHelper.ObtenirEtablissementId(EntiteBase) : Guid?` (déjà existants, `GenieSoft.Domain.Common`, posés par le lot 1 — ne pas les modifier), `ConfigurationEntiteBaseExtensions.ConfigurerColonnesSynchronisation<TEntite>()` (existant, `GenieSoft.Persistence.Commun.Configurations`).
- Produces: les 8 entités listées deviennent résolubles via `EntitesSynchronisables.ObtenirType(...)` et disposent d'un `DbSet` dans `GenieSoftLocalDbContext` — consommé par la Tâche 2. `BaremeNotation` et `TypeEvaluation` implémentent `IEntiteHybrideEtablissement`, donc automatiquement journalisées et cloisonnées par les mécanismes existants sans changement de code.

Aucune des 8 configurations n'a de `HasData` (vérifié). `SynthesePeriodeEleveConfiguration.cs` utilise `HasColumnType("jsonb")` sur `MoyennesMatieres` (colonne PostgreSQL) — c'est le même patron déjà en place pour `decimal(5,2)`/`time` sur des configurations partagées avec le client SQLite depuis le lot 1 : SQLite n'applique pas de contrainte de type stricte, aucun traitement spécial n'est nécessaire.

- [ ] **Step 1: Ajouter les 2 marqueurs d'entités hybrides**

In `src/GenieSoft.Domain/Entities/BaremeNotation.cs`, change:
```csharp
public sealed class BaremeNotation : EntiteBase
```
to:
```csharp
public sealed class BaremeNotation : EntiteBase, IEntiteHybrideEtablissement
```
(le fichier a déjà `using GenieSoft.Domain.Common;` — aucun nouveau `using` nécessaire, la propriété `EtablissementId` existe déjà.)

In `src/GenieSoft.Domain/Entities/TypeEvaluation.cs`, change:
```csharp
public sealed class TypeEvaluation : EntiteBase
```
to:
```csharp
public sealed class TypeEvaluation : EntiteBase, IEntiteHybrideEtablissement
```

- [ ] **Step 2: Enregistrer les 8 entités dans EntitesSynchronisables**

In `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs`, the `Types` array currently ends with:
```csharp
        typeof(Sanction),
        typeof(TypeDocument),
    ];
```
Change it to:
```csharp
        typeof(Sanction),
        typeof(TypeDocument),
        typeof(PeriodeNotation),
        typeof(CoefficientMatiere),
        typeof(BaremeNotation),
        typeof(TypeEvaluation),
        typeof(Evaluation),
        typeof(Note),
        typeof(JournalAuditNotes),
        typeof(SynthesePeriodeEleve),
    ];
```
(ne touche à rien d'autre dans le fichier — les 31 entrées existantes restent identiques, dans le même ordre.)

- [ ] **Step 3: Déplacer les 8 configurations vers Persistence.Commun**

Pour chacun des 8 fichiers ci-dessous, déplacer de
`src/GenieSoft.Infrastructure/Persistence/Configurations/` vers
`src/GenieSoft.Persistence.Commun/Configurations/` (avec `git mv` pour
préserver l'historique), changer la ligne
`namespace GenieSoft.Infrastructure.Persistence.Configurations;` en
`namespace GenieSoft.Persistence.Commun.Configurations;`, et insérer
`builder.ConfigurerColonnesSynchronisation();` juste avant le premier
`builder.HasIndex`/`builder.HasOne` de chaque fichier — à la ligne précisée
ci-dessous pour chacun :

- `PeriodeNotationConfiguration.cs` : après `builder.Property(p => p.DateModification).HasColumnName("date_modification");`
- `CoefficientMatiereConfiguration.cs` : après `builder.Property(c => c.DateModification).HasColumnName("date_modification");`
- `BaremeNotationConfiguration.cs` : après `builder.Property(b => b.DateModification).HasColumnName("date_modification");`
- `TypeEvaluationConfiguration.cs` : après `builder.Property(t => t.DateModification).HasColumnName("date_modification");`
- `EvaluationConfiguration.cs` : après `builder.Property(e => e.DateModification).HasColumnName("date_modification");`
- `NoteConfiguration.cs` : après `builder.Property(n => n.DateModification).HasColumnName("date_modification");`
- `JournalAuditNotesConfiguration.cs` : après `builder.Ignore(j => j.DateModification);` (cette entité n'a PAS de colonne `date_modification` mappée — `DateModification` y est explicitement ignorée, exactement comme `HistoriqueScolaireConfiguration.cs` au lot 2 ; insérer `ConfigurerColonnesSynchronisation()` juste après cette ligne `Ignore`, avant `builder.HasIndex`)
- `SynthesePeriodeEleveConfiguration.cs` : après `builder.Property(s => s.DateModification).HasColumnName("date_modification");`

Exemple concret pour `PeriodeNotationConfiguration.cs` (namespace changé,
`ConfigurerColonnesSynchronisation()` inséré après le dernier `Property`,
reste du fichier inchangé) :
```csharp
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class PeriodeNotationConfiguration : IEntityTypeConfiguration<PeriodeNotation>
{
    public void Configure(EntityTypeBuilder<PeriodeNotation> builder)
    {
        builder.ToTable("periode_notation");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("periode_id");
        builder.Property(p => p.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(p => p.AnneeScolaireId).HasColumnName("annee_scolaire_id").IsRequired();
        builder.Property(p => p.Nom).HasColumnName("nom").IsRequired().HasMaxLength(50);
        builder.Property(p => p.DateDebut).HasColumnName("date_debut").IsRequired();
        builder.Property(p => p.DateFin).HasColumnName("date_fin").IsRequired();
        builder.Property(p => p.Cloturee).HasColumnName("cloturee").IsRequired();
        builder.Property(p => p.EnCours).HasColumnName("en_cours").IsRequired();
        builder.Property(p => p.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(p => p.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(p => new { p.EtablissementId, p.AnneeScolaireId });
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(p => p.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AnneeScolaire>().WithMany().HasForeignKey(p => p.AnneeScolaireId).OnDelete(DeleteBehavior.Restrict);
    }
}
```
Les 7 autres suivent exactement le même patron (namespace changé, ligne
insérée à la position indiquée ci-dessus, tout le reste identique à
l'existant — ne modifier ni `ToTable`, ni les noms de colonnes, ni les
`HasIndex`/`HasOne`).

`ConfigurerColonnesSynchronisation()` est résolue sans nouveau `using` : la
méthode d'extension vit dans `GenieSoft.Persistence.Commun.Configurations`,
le même namespace que le fichier après déplacement.

**Ne PAS modifier `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs`** —
sa boucle d'ignore dérive déjà automatiquement son exclusion
d'`EntitesSynchronisables` depuis l'étape 5 ; l'ajout au registre (Step 2)
suffit à faire sortir ces 8 entités de la liste d'exclusion sans aucun
changement de code.

- [ ] **Step 4: Ajouter les 8 DbSet et configurations à GenieSoftLocalDbContext**

In `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`,
add these 8 `DbSet` properties juste après `Sanctions` et avant
`ChangementsSortants` (même style que les existants — nom au pluriel
identique à `GenieSoftDbContext.cs`) :
```csharp
    public DbSet<PeriodeNotation> PeriodesNotation => Set<PeriodeNotation>();
    public DbSet<CoefficientMatiere> CoefficientsMatiere => Set<CoefficientMatiere>();
    public DbSet<BaremeNotation> BaremesNotation => Set<BaremeNotation>();
    public DbSet<TypeEvaluation> TypesEvaluation => Set<TypeEvaluation>();
    public DbSet<Evaluation> Evaluations => Set<Evaluation>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<JournalAuditNotes> JournalAuditNotes => Set<JournalAuditNotes>();
    public DbSet<SynthesePeriodeEleve> SynthesesPeriodeEleve => Set<SynthesePeriodeEleve>();
```

and add these 8 `ApplyConfiguration` calls in `OnModelCreating`, après les
32 existants (après `SanctionConfiguration()`, avant le bloc
`modelBuilder.Entity<ChangementSortant>(...)`) :
```csharp
        modelBuilder.ApplyConfiguration(new PeriodeNotationConfiguration());
        modelBuilder.ApplyConfiguration(new CoefficientMatiereConfiguration());
        modelBuilder.ApplyConfiguration(new BaremeNotationConfiguration());
        modelBuilder.ApplyConfiguration(new TypeEvaluationConfiguration());
        modelBuilder.ApplyConfiguration(new EvaluationConfiguration());
        modelBuilder.ApplyConfiguration(new NoteConfiguration());
        modelBuilder.ApplyConfiguration(new JournalAuditNotesConfiguration());
        modelBuilder.ApplyConfiguration(new SynthesePeriodeEleveConfiguration());
```

Aucun nouveau `using` nécessaire (`GenieSoft.Domain.Entities` et
`GenieSoft.Persistence.Commun.Configurations` sont déjà importés). Mettre
à jour le commentaire de doc de la classe et celui de `CreerOptions` pour
refléter le nouveau périmètre (ajouter "les 8 entités de notes et
évaluations" à la liste existante) plutôt que de la laisser s'arrêter aux
15 entités du lot 2.

- [ ] **Step 5: Write the local-persistence test**

Read `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextTests.cs`
in full first to match its exact existing conventions (cancellation token
usage, disposal pattern via `CreerContexteAsync()`), puis ajouter à la fin
de la classe :
```csharp

    [Fact]
    public async Task Le_contexte_local_persiste_un_bareme_notation_personnalise_et_systeme()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var baremeSysteme = new BaremeNotation(noteMaximale: 20m, systeme: true, etablissementId: null, regleArrondi: "SYSTEME-TEST");
            var baremePersonnalise = new BaremeNotation(noteMaximale: 10m, systeme: false, etablissementId, regleArrondi: "PERSO-TEST");
            contexte.BaremesNotation.Add(baremeSysteme);
            contexte.BaremesNotation.Add(baremePersonnalise);

            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(2, await contexte.BaremesNotation.CountAsync(
                b => b.RegleArrondi == "SYSTEME-TEST" || b.RegleArrondi == "PERSO-TEST", TestContext.Current.CancellationToken));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }
```
(`BaremeNotation` n'a pas de champ `Code` comme `StatutEleve`/`MotifAbsence`
— on filtre sur `RegleArrondi`, une chaîne libre, pour distinguer les deux
lignes de test entre elles et de toute autre exécution parallèle.)

- [ ] **Step 6: Générer et vérifier la migration**

Run: `dotnet ef migrations add GeneraliserSynchronisationNotesEvaluations --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected: crée le fichier de migration avec 32 `AddColumn` (4 colonnes ×
8 tables : `periode_notation`, `coefficient_matiere`, `bareme_notation`,
`type_evaluation`, `evaluation`, `note`, `journal_audit_notes`,
`synthese_periode_eleve`), aucun `UpdateData` (pas de seed sur ces
tables). Si un `AddColumn` manque pour l'une des 8 tables, un déplacement
de configuration de l'étape 3 a été oublié ou mal fait — corriger et
régénérer (`dotnet ef migrations remove --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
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
Expected: all pass, y compris le nouveau test et les 5 faits bout-en-bout
existants (inchangés).

- [ ] **Step 8: Apply the migration to the real local development Postgres**

Run: `dotnet ef database update --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected: succeeds. Vérifier avec
`dotnet ef migrations list --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
que `GeneraliserSynchronisationNotesEvaluations` apparaît bien appliquée.

- [ ] **Step 9: Commit**

```bash
git add src/GenieSoft.Domain src/GenieSoft.Persistence.Commun src/GenieSoft.Infrastructure/Persistence/Migrations src/GenieSoft.Client/GenieSoft.Client.Data src/GenieSoft.Client/GenieSoft.Client.Data.Tests
git commit -m "feat(sync): généralise le registre aux 8 entités de notes et évaluations

PeriodeNotation, CoefficientMatiere, BaremeNotation, TypeEvaluation,
Evaluation, Note, JournalAuditNotes, SynthesePeriodeEleve rejoignent
EntitesSynchronisables. BaremeNotation/TypeEvaluation marquées
IEntiteHybrideEtablissement — détectées sans changement de code par
JournalisationServeurInterceptor et PousserChangementsHandler, déjà
génériques depuis le lot 1."
```

---

### Task 2: Preuve bout-en-bout — un barème de notation personnalisé se synchronise

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Consumes: `ObtenirClientAuthentifieAsync(string suffixe)`, `CreerBaseLocale(out string cheminFichier)`, `MoteurSynchronisation.SynchroniserAsync` (existants), `GenieSoftLocalDbContext.BaremesNotation` (Task 1).

- [ ] **Step 1: Write the failing test**

Add to `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`,
inside the `SynchronisationBoutEnBoutTests` class, after the last existing
fact (`Un_motif_absence_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil`),
before the closing brace of the class :
```csharp

    [Fact]
    public async Task Un_bareme_notation_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var bareme = new GenieSoft.Domain.Entities.BaremeNotation(
            noteMaximale: 10m, systeme: false, etablissementId, regleArrondi: $"PERSO-{suffixe}");
        var baremeIdCreeParA = bareme.Id;
        contexteA.BaremesNotation.Add(bareme);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var baremeRecuParB = await contexteB.BaremesNotation.FirstOrDefaultAsync(
            b => b.Id == baremeIdCreeParA, TestContext.Current.CancellationToken);
        Assert.NotNull(baremeRecuParB);
        Assert.Equal($"PERSO-{suffixe}", baremeRecuParB!.RegleArrondi);
        Assert.Equal(etablissementId, baremeRecuParB.EtablissementId);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }
```

- [ ] **Step 2: Run test to verify it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Un_bareme_notation_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil`
Expected (Task 1 already done and committed): PASS immédiatement — cette
tâche n'ajoute aucun code de production, elle prouve la capacité déjà
construite par le mécanisme partagé du lot 1 et le traitement mécanique de
la Tâche 1. Si elle échoue, c'est un vrai écart à diagnostiquer (vérifier
que la migration de la Tâche 1 a bien été appliquée à la base que
`SynchronisationApiFactory` utilise — elle migre une base Testcontainers
fraîche à chaque run, donc ce n'est normalement pas un souci), pas quelque
chose à forcer au vert.

- [ ] **Step 3: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "test(sync): prouve qu'un barème de notation personnalisé se synchronise entre deux appareils

Preuve bout-en-bout que le mécanisme partagé (IEntiteHybrideEtablissement)
couvre aussi les 8 entités du lot 3 sans changement de code."
```

---

### Task 3: Dé-énumérer les doc-commentaires du mécanisme partagé

**Contexte** : la revue finale du lot 2 a relevé que 3 doc-commentaires
énumèrent nommément "les 3 entités hybrides" (`StatutEleve`, `TypeFiliere`,
`StatutEnseignant`) — c'était déjà faux après le lot 2 (7 entités
hybrides) et le sera encore plus après ce lot (9). Cette tâche remplace
l'énumération par une formule générique, SANS changer le fond du point de
vigilance documenté (le risque réel — une ligne système créée sans
`HasData` ne serait jamais reçue par aucun client — reste valable et doit
rester documenté). Aucune ligne de CODE exécutable ne change dans cette
tâche, uniquement des commentaires `///`.

**Files:**
- Modify: `src/GenieSoft.Domain/Common/IEntiteHybrideEtablissement.cs`
- Modify: `src/GenieSoft.Infrastructure/Persistence/JournalisationServeurInterceptor.cs`
- Modify: `src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/PousserChangementsHandler.cs`

**Interfaces:**
- Consumes: aucune (changement de commentaires uniquement, aucune signature ni comportement ne change).

- [ ] **Step 1: `IEntiteHybrideEtablissement.cs`**

In `src/GenieSoft.Domain/Common/IEntiteHybrideEtablissement.cs`, replace
the exact existing doc comment:
```csharp
/// <summary>
/// Marque une entité "système/établissement" : une ligne système
/// (Systeme=true, EtablissementId=null) est censée être partagée par tous
/// les établissements — c'est le cas de Permission/Role (étape 5), déjà
/// semés identiquement partout via HasData. En revanche, les 3 entités
/// hybrides introduites par ce sous-projet (StatutEleve, TypeFiliere,
/// StatutEnseignant) n'ont AUCUNE ligne système semée via HasData à ce
/// jour : la garantie "partagée partout" ne vaudra que si/quand une future
/// ligne système de cette famille est explicitement semée de la même
/// façon. Point de vigilance connu (non corrigé ici, à traiter par qui
/// conçoit le sous-projet 3 qui branche l'UI sur les dépôts locaux) : si
/// une ligne système est un jour créée pour une de ces 3 entités sans
/// HasData, aucune base SQLite cliente ne la recevra jamais (ni pull ni
/// seed local ne l'y déposent). Une ligne personnalisée (Systeme=false,
/// EtablissementId renseigné) appartient à UN établissement et doit être
/// synchronisée vers ses postes. Contrairement à EntiteEtablissement,
/// l'établissement est nullable ici — c'est le point de distinction
/// qu'EntiteEtablissementHelper résout pour JournalisationServeurInterceptor
/// et PousserChangementsHandler.
/// </summary>
```
with:
```csharp
/// <summary>
/// Marque une entité "système/établissement" : une ligne système
/// (Systeme=true, EtablissementId=null) est censée être partagée par tous
/// les établissements — c'est le cas de Permission/Role (étape 5), déjà
/// semés identiquement partout via HasData. En revanche, aucune entité
/// marquée IEntiteHybrideEtablissement (introduites à partir de l'étape 6,
/// sous-projet 2) n'a de ligne système semée via HasData à ce jour : la
/// garantie "partagée partout" ne vaudra que si/quand une future ligne
/// système de l'une d'elles est explicitement semée de la même façon.
/// Point de vigilance connu (non corrigé ici, à traiter par qui conçoit le
/// sous-projet 3 qui branche l'UI sur les dépôts locaux) : si une ligne
/// système est un jour créée pour l'une d'elles sans HasData, aucune base
/// SQLite cliente ne la recevra jamais (ni pull ni seed local ne l'y
/// déposent). Une ligne personnalisée (Systeme=false, EtablissementId
/// renseigné) appartient à UN établissement et doit être synchronisée vers
/// ses postes. Contrairement à EntiteEtablissement, l'établissement est
/// nullable ici — c'est le point de distinction qu'EntiteEtablissementHelper
/// résout pour JournalisationServeurInterceptor et PousserChangementsHandler.
/// </summary>
```

- [ ] **Step 2: `JournalisationServeurInterceptor.cs`**

In `src/GenieSoft.Infrastructure/Persistence/JournalisationServeurInterceptor.cs`,
replace the exact existing doc comment fragment:
```csharp
/// entité synchronisable qui porte un établissement — même quand elle ne
/// passe pas par PousserChangementsHandler (amorçage, création manuelle
/// d'utilisateur, etc.). Couvre les deux familles résolues par
/// EntiteEtablissementHelper : les sous-types d'EntiteEtablissement
/// (établissement obligatoire) et les entités IEntiteHybrideEtablissement
/// (ligne système si l'établissement résolu est null — jamais journalisée
/// ici, par design). Pour Permission/Role (étape 5) ce n'est pas un
/// problème : ils sont déjà semés identiquement partout via HasData. Ce
/// n'est PAS le cas des 3 entités hybrides de ce sous-projet (StatutEleve,
/// TypeFiliere, StatutEnseignant) : aucune n'a de ligne système semée via
/// HasData à ce jour. Tant qu'aucune n'existe, ne pas journaliser est sans
/// conséquence — mais si une ligne système est un jour créée pour l'une
/// d'elles sans HasData, aucune base cliente ne la recevra jamais (cet
/// intercepteur ne la journalise pas, et rien d'autre ne la sème ou ne la
/// synchronise). Point de vigilance connu pour qui conçoit le sous-projet 3
/// (branchement de l'UI sur les dépôts locaux), non traité dans ce lot.
```
with:
```csharp
/// entité synchronisable qui porte un établissement — même quand elle ne
/// passe pas par PousserChangementsHandler (amorçage, création manuelle
/// d'utilisateur, etc.). Couvre les deux familles résolues par
/// EntiteEtablissementHelper : les sous-types d'EntiteEtablissement
/// (établissement obligatoire) et les entités IEntiteHybrideEtablissement
/// (ligne système si l'établissement résolu est null — jamais journalisée
/// ici, par design). Pour Permission/Role (étape 5) ce n'est pas un
/// problème : ils sont déjà semés identiquement partout via HasData. Ce
/// n'est PAS le cas des entités marquées IEntiteHybrideEtablissement
/// (introduites à partir de l'étape 6, sous-projet 2) : aucune n'a de
/// ligne système semée via HasData à ce jour. Tant qu'aucune n'existe, ne
/// pas journaliser est sans conséquence — mais si une ligne système est un
/// jour créée pour l'une d'elles sans HasData, aucune base cliente ne la
/// recevra jamais (cet intercepteur ne la journalise pas, et rien d'autre
/// ne la sème ou ne la synchronise). Point de vigilance connu pour qui
/// conçoit le sous-projet 3 (branchement de l'UI sur les dépôts locaux),
/// non traité dans ce lot.
```
(ne touche pas au reste du doc-commentaire, ni au code de la classe.)

- [ ] **Step 3: `PousserChangementsHandler.cs`**

In `src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/PousserChangementsHandler.cs`,
replace the exact existing doc comment fragment:
```csharp
    /// Une entité hybride (IEntiteHybrideEtablissement — StatutEleve,
    /// TypeFiliere, StatutEnseignant) voit sa création forcée exactement comme
    /// une EntiteEtablissement : seules les entités véritablement sans
    /// établissement (Permission, et Role/RolePermission qui n'implémentent
    /// pas IEntiteHybrideEtablissement) passent inchangées.
```
with:
```csharp
    /// Une entité hybride (IEntiteHybrideEtablissement) voit sa création
    /// forcée exactement comme une EntiteEtablissement : seules les entités
    /// véritablement sans établissement (Permission, et Role/RolePermission
    /// qui n'implémentent pas IEntiteHybrideEtablissement) passent
    /// inchangées.
```
(ne touche pas au reste du doc-commentaire, ni au code de la méthode.)

- [ ] **Step 4: Build to verify no compile errors**

Run: `dotnet build src/GenieSoft.Domain src/GenieSoft.Infrastructure src/GenieSoft.Application 2>&1 | tail -20`
(ou, si ce chemin multi-projets échoue avec MSB1008 comme `dotnet test`,
builder chaque projet séparément : `dotnet build src/GenieSoft.Domain`,
`dotnet build src/GenieSoft.Infrastructure`, `dotnet build src/GenieSoft.Application`)
Expected: 0 erreur — ce sont des changements de commentaires uniquement,
aucune régression de compilation n'est possible, mais on vérifie qu'aucune
faute de syntaxe n'a été introduite dans le bloc `///` (un `/// <summary>`
mal fermé casse la génération de doc XML).

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Domain/Common/IEntiteHybrideEtablissement.cs src/GenieSoft.Infrastructure/Persistence/JournalisationServeurInterceptor.cs src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/PousserChangementsHandler.cs
git commit -m "docs(sync): dé-énumère les doc-commentaires du mécanisme partagé

Les 3 doc-commentaires citaient nommément StatutEleve/TypeFiliere/
StatutEnseignant comme 'les entités hybrides' — déjà faux depuis le lot 2
(7 entités), plus encore après ce lot (9). Remplacé par une formule
générique ('toute entité marquée IEntiteHybrideEtablissement'), sans
changer le fond du point de vigilance documenté. Aucun changement de
code exécutable."
```

---

## Après ce plan

Mettre à jour `docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md`
pour marquer le lot 3 terminé, avec un commit dédié — cette mise à jour
n'est pas une tâche numérotée ci-dessus car elle ne produit ni code ni
test, mais elle doit suivre immédiatement la Tâche 3. Mettre aussi à jour
`COLLABORATEUR-DEMARRAGE.md` (journal des commits, section 7 ; section 3 si
le prochain lot à attaquer change) par tâche au fur et à mesure de
l'exécution — **faire ceci AVANT de dispatcher la revue finale de branche**,
pas après (la revue finale du lot 2 a dû elle-même corriger cet oubli
après coup).

Les 3 lots restants (Finances, Bulletins, Emploi du temps/divers)
réutilisent le même mécanisme partagé sans nouvelle conception — chacun
n'aura plus besoin que de son propre "Task 1" (traitement mécanique) et de
sa propre preuve bout-en-bout.
