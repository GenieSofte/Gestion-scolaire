# Généralisation du registre de synchronisation — lot 2 (Élèves & vie scolaire) — Plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Étendre le registre de synchronisation offline-first aux 15 entités du domaine "Élèves & vie scolaire" (`Inscription`, `Tuteur`, `EleveTuteur`, `DocumentEleve`, `HistoriqueScolaire`, `HistoriqueStatutEleve`, `MotifAbsence`, `Presence`, `AutorisationSortie`, `AlerteAbsence`, `TypeIncident`, `IncidentDisciplinaire`, `TypeSanction`, `Sanction`, `TypeDocument`).

**Architecture:** Aucune nouvelle conception — ce lot réutilise tel quel le mécanisme partagé posé par le lot 1 (`IEntiteHybrideEtablissement`, `EntiteEtablissementHelper`, `JournalisationServeurInterceptor`, `PousserChangementsHandler`). 11 des 15 entités sont des `EntiteEtablissement` classiques (établissement obligatoire) ; 4 (`MotifAbsence`, `TypeIncident`, `TypeSanction`, `TypeDocument`) suivent le patron "système/établissement" déjà utilisé par `StatutEleve` et sont marquées `IEntiteHybrideEtablissement`.

**Tech Stack:** .NET 8, EF Core 8.0.8, PostgreSQL, SQLite (client), xUnit v2 (tests backend), xUnit v3 (tests Client), Testcontainers.PostgreSql.

**Spec:** `docs/superpowers/specs/2026-09-16-generalisation-synchro-lot-structure-scolaire-design.md` (conception du mécanisme partagé, posée par le lot 1 — ce lot ne fait qu'appliquer le même traitement mécanique à 15 entités de plus, sans y toucher).

## Global Constraints

- Nommage français partout dans le code.
- Aucune régression sur les suites existantes, en particulier les 4 faits bout-en-bout déjà en place dans `SynchronisationBoutEnBoutTests.cs` (`Eleve`, `Utilisateur`, l'utilisateur amorcé côté serveur, `StatutEleve` personnalisé).
- Un commit par tâche, message clair, en français.
- Les repositories forts typés existants ne sont jamais remplacés par le registre générique.
- Projets net8.0 (Domain, Application, Infrastructure, Api, Persistence.Commun, Client.Data, Client.Data.Tests, tests/*) : `dotnet` nu suffit. Projet net10.0 (`GenieSoft.Client.Tests`) : non touché par ce plan.
- **Ne PAS modifier** `JournalisationServeurInterceptor.cs`, `PousserChangementsHandler.cs`, `EntiteEtablissementHelper.cs` ni `IEntiteHybrideEtablissement.cs` — ils sont déjà génériques (lot 1) et ne nécessitent aucun changement pour couvrir ces 15 entités de plus. N'ajouter aucun test dessus dans ce plan : leur généricité est déjà prouvée par les tests du lot 1 (`StatutEleve`) et sera re-prouvée ici uniquement via la preuve bout-en-bout de la Tâche 2 (`MotifAbsence`).
- Si une tâche future de ce plan devait avoir besoin d'un nom de table témoin "non enregistrée dans le registre" (ce n'est pas le cas ici), utiliser `"changementserveur"` — `ChangementServeur` n'hérite pas d'`EntiteBase` et ne peut structurellement jamais rejoindre `EntitesSynchronisables`, contrairement à un nom d'entité ordinaire qu'un lot futur pourrait légitimement enregistrer (leçon tirée de la revue finale du lot 1, où `"classe"` puis `"tuteur"` s'étaient révélés fragiles pour cet usage).
- Toute tâche qui touche `EntitesSynchronisables.cs` doit faire tourner `dotnet test tests/GenieSoft.Domain.Tests` ET `dotnet test tests/GenieSoft.Application.Tests` en entier (pas seulement les suites visées par ses propres fichiers) — ces deux suites contiennent des témoins "table non synchronisable" sensibles à tout nouvel ajout au registre.

---

### Task 1: Traitement mécanique des 15 entités "Élèves & vie scolaire"

**Files:**
- Modify: `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs`
- Modify: `src/GenieSoft.Domain/Entities/MotifAbsence.cs`
- Modify: `src/GenieSoft.Domain/Entities/TypeIncident.cs`
- Modify: `src/GenieSoft.Domain/Entities/TypeSanction.cs`
- Modify: `src/GenieSoft.Domain/Entities/TypeDocument.cs`
- Move: `src/GenieSoft.Infrastructure/Persistence/Configurations/{InscriptionConfiguration,TuteurConfiguration,EleveTuteurConfiguration,DocumentEleveConfiguration,HistoriqueScolaireConfiguration,HistoriqueStatutEleveConfiguration,MotifAbsenceConfiguration,PresenceConfiguration,AutorisationSortieConfiguration,AlerteAbsenceConfiguration,TypeIncidentConfiguration,IncidentDisciplinaireConfiguration,TypeSanctionConfiguration,SanctionConfiguration,TypeDocumentConfiguration}.cs` → `src/GenieSoft.Persistence.Commun/Configurations/`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextTests.cs`
- Create (generated): migration sous `src/GenieSoft.Infrastructure/Persistence/Migrations/`

**Interfaces:**
- Consumes: `IEntiteHybrideEtablissement` et `EntiteEtablissementHelper.ObtenirEtablissementId(EntiteBase) : Guid?` (déjà existants, `GenieSoft.Domain.Common`, posés par le lot 1 — ne pas les modifier), `ConfigurationEntiteBaseExtensions.ConfigurerColonnesSynchronisation<TEntite>()` (existant, `GenieSoft.Persistence.Commun.Configurations`).
- Produces: les 15 entités listées deviennent résolubles via `EntitesSynchronisables.ObtenirType(...)` et disposent d'un `DbSet` dans `GenieSoftLocalDbContext` — consommé par la Tâche 2. `MotifAbsence`, `TypeIncident`, `TypeSanction`, `TypeDocument` implémentent `IEntiteHybrideEtablissement`, donc automatiquement journalisées et cloisonnées par les mécanismes existants sans changement de code.

Aucune des 15 configurations n'a de `HasData` (vérifié) — pas de piège de seed à corriger.

- [ ] **Step 1: Ajouter les 4 marqueurs d'entités hybrides**

In `src/GenieSoft.Domain/Entities/MotifAbsence.cs`, change:
```csharp
public sealed class MotifAbsence : EntiteBase
```
to:
```csharp
public sealed class MotifAbsence : EntiteBase, IEntiteHybrideEtablissement
```
(le fichier a déjà `using GenieSoft.Domain.Common;` — aucun nouveau `using` nécessaire, la propriété `EtablissementId` existe déjà.)

In `src/GenieSoft.Domain/Entities/TypeIncident.cs`, change:
```csharp
public sealed class TypeIncident : EntiteBase
```
to:
```csharp
public sealed class TypeIncident : EntiteBase, IEntiteHybrideEtablissement
```

In `src/GenieSoft.Domain/Entities/TypeSanction.cs`, change:
```csharp
public sealed class TypeSanction : EntiteBase
```
to:
```csharp
public sealed class TypeSanction : EntiteBase, IEntiteHybrideEtablissement
```

In `src/GenieSoft.Domain/Entities/TypeDocument.cs`, change:
```csharp
public sealed class TypeDocument : EntiteBase
```
to:
```csharp
public sealed class TypeDocument : EntiteBase, IEntiteHybrideEtablissement
```

- [ ] **Step 2: Enregistrer les 15 entités dans EntitesSynchronisables**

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
        typeof(Inscription),
        typeof(Tuteur),
        typeof(EleveTuteur),
        typeof(DocumentEleve),
        typeof(HistoriqueScolaire),
        typeof(HistoriqueStatutEleve),
        typeof(MotifAbsence),
        typeof(Presence),
        typeof(AutorisationSortie),
        typeof(AlerteAbsence),
        typeof(TypeIncident),
        typeof(IncidentDisciplinaire),
        typeof(TypeSanction),
        typeof(Sanction),
        typeof(TypeDocument),
    ];
```

- [ ] **Step 3: Déplacer les 15 configurations vers Persistence.Commun**

Pour chacun des 15 fichiers ci-dessous, déplacer de
`src/GenieSoft.Infrastructure/Persistence/Configurations/` vers
`src/GenieSoft.Persistence.Commun/Configurations/`, changer la ligne
`namespace GenieSoft.Infrastructure.Persistence.Configurations;` en
`namespace GenieSoft.Persistence.Commun.Configurations;`, et insérer
`builder.ConfigurerColonnesSynchronisation();` juste avant le premier
`builder.HasIndex`/`builder.HasOne` de chaque fichier (immédiatement après
la dernière ligne `builder.Property(...)` ou `builder.Ignore(...)`, selon
le fichier — voir le détail par fichier ci-dessous) :

- `InscriptionConfiguration.cs`
- `TuteurConfiguration.cs`
- `EleveTuteurConfiguration.cs`
- `DocumentEleveConfiguration.cs`
- `HistoriqueScolaireConfiguration.cs`
- `HistoriqueStatutEleveConfiguration.cs`
- `MotifAbsenceConfiguration.cs`
- `PresenceConfiguration.cs`
- `AutorisationSortieConfiguration.cs`
- `AlerteAbsenceConfiguration.cs`
- `TypeIncidentConfiguration.cs`
- `IncidentDisciplinaireConfiguration.cs`
- `TypeSanctionConfiguration.cs`
- `SanctionConfiguration.cs`
- `TypeDocumentConfiguration.cs`

Exemple concret pour `InscriptionConfiguration.cs` (namespace changé,
`ConfigurerColonnesSynchronisation()` inséré après le dernier `Property`,
reste du fichier inchangé) :
```csharp
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class InscriptionConfiguration : IEntityTypeConfiguration<Inscription>
{
    public void Configure(EntityTypeBuilder<Inscription> builder)
    {
        builder.ToTable("inscription");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).HasColumnName("inscription_id");
        builder.Property(i => i.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(i => i.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(i => i.AnneeScolaireId).HasColumnName("annee_scolaire_id").IsRequired();
        builder.Property(i => i.ClasseId).HasColumnName("classe_id").IsRequired();
        builder.Property(i => i.TypeInscription).HasColumnName("type_inscription").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(i => i.StatutInscription).HasColumnName("statut_inscription").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(i => i.DateValidation).HasColumnName("date_validation");
        builder.Property(i => i.ValidePar).HasColumnName("valide_par");
        builder.Property(i => i.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(i => i.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(i => new { i.EtablissementId, i.ClasseId });
        builder.HasIndex(i => new { i.EleveId, i.AnneeScolaireId });
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(i => i.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(i => i.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AnneeScolaire>().WithMany().HasForeignKey(i => i.AnneeScolaireId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Classe>().WithMany().HasForeignKey(i => i.ClasseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(i => i.ValidePar).OnDelete(DeleteBehavior.SetNull);
    }
}
```

Les 14 autres suivent exactement le même patron (namespace changé, ligne
insérée après le dernier `Property`/`Ignore`, tout le reste identique à
l'existant). Détail par fichier de la ligne après laquelle insérer
`builder.ConfigurerColonnesSynchronisation();` :

- `TuteurConfiguration.cs` : après `builder.Property(t => t.DateModification).HasColumnName("date_modification");`
- `EleveTuteurConfiguration.cs` : après `builder.Property(e => e.DateModification).HasColumnName("date_modification");`
- `DocumentEleveConfiguration.cs` : après `builder.Property(d => d.DateModification).HasColumnName("date_modification");`
- `HistoriqueScolaireConfiguration.cs` : après `builder.Ignore(h => h.DateModification);` (cette entité n'a PAS de colonne `date_modification` mappée — `DateModification` y est explicitement ignorée ; insérer `ConfigurerColonnesSynchronisation()` juste après cette ligne `Ignore`, avant `builder.HasIndex`)
- `HistoriqueStatutEleveConfiguration.cs` : après `builder.Ignore(h => h.DateModification);` (même cas que ci-dessus)
- `MotifAbsenceConfiguration.cs` : après `builder.Property(m => m.DateModification).HasColumnName("date_modification");`
- `PresenceConfiguration.cs` : après `builder.Property(p => p.DateModification).HasColumnName("date_modification");`
- `AutorisationSortieConfiguration.cs` : après `builder.Property(a => a.DateModification).HasColumnName("date_modification");`
- `AlerteAbsenceConfiguration.cs` : après `builder.Property(a => a.DateModification).HasColumnName("date_modification");`
- `TypeIncidentConfiguration.cs` : après `builder.Property(t => t.DateModification).HasColumnName("date_modification");`
- `IncidentDisciplinaireConfiguration.cs` : après `builder.Property(i => i.DateModification).HasColumnName("date_modification");`
- `TypeSanctionConfiguration.cs` : après `builder.Property(t => t.DateModification).HasColumnName("date_modification");`
- `SanctionConfiguration.cs` : après `builder.Property(s => s.DateModification).HasColumnName("date_modification");`
- `TypeDocumentConfiguration.cs` : après `builder.Property(t => t.DateModification).HasColumnName("date_modification");`

`ConfigurerColonnesSynchronisation()` est résolue sans nouveau `using` : la
méthode d'extension vit dans `GenieSoft.Persistence.Commun.Configurations`,
le même namespace que le fichier après déplacement.

**Ne PAS modifier `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs`** —
sa boucle d'ignore dérive déjà automatiquement son exclusion
d'`EntitesSynchronisables` depuis l'étape 5 ; l'ajout au registre (Step 2)
suffit à faire sortir ces 15 entités de la liste d'exclusion sans aucun
changement de code.

- [ ] **Step 4: Ajouter les 15 DbSet et configurations à GenieSoftLocalDbContext**

In `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`,
add these 15 `DbSet` properties juste après `StatutsEleves` et avant
`ChangementsSortants` (même style que les existants — nom au pluriel
identique à `GenieSoftDbContext.cs`) :
```csharp
    public DbSet<Inscription> Inscriptions => Set<Inscription>();
    public DbSet<Tuteur> Tuteurs => Set<Tuteur>();
    public DbSet<EleveTuteur> ElevesTuteurs => Set<EleveTuteur>();
    public DbSet<TypeDocument> TypesDocument => Set<TypeDocument>();
    public DbSet<DocumentEleve> DocumentsEleve => Set<DocumentEleve>();
    public DbSet<HistoriqueScolaire> HistoriquesScolaires => Set<HistoriqueScolaire>();
    public DbSet<HistoriqueStatutEleve> HistoriquesStatutsEleves => Set<HistoriqueStatutEleve>();
    public DbSet<MotifAbsence> MotifsAbsence => Set<MotifAbsence>();
    public DbSet<Presence> Presences => Set<Presence>();
    public DbSet<AutorisationSortie> AutorisationsSortie => Set<AutorisationSortie>();
    public DbSet<AlerteAbsence> AlertesAbsence => Set<AlerteAbsence>();
    public DbSet<TypeIncident> TypesIncident => Set<TypeIncident>();
    public DbSet<IncidentDisciplinaire> IncidentsDisciplinaires => Set<IncidentDisciplinaire>();
    public DbSet<TypeSanction> TypesSanction => Set<TypeSanction>();
    public DbSet<Sanction> Sanctions => Set<Sanction>();
```
(ordre choisi pour que `DocumentEleve` soit déclaré après `TypeDocument`,
qu'il référence — sans conséquence fonctionnelle, `DbSet` n'a pas d'ordre
de dépendance, mais garde la lisibilité du fichier cohérente avec l'ordre
des clés étrangères)

and add these 15 `ApplyConfiguration` calls in `OnModelCreating`, après les
17 existants (après `StatutEleveConfiguration()`, avant le bloc
`modelBuilder.Entity<ChangementSortant>(...)`) :
```csharp
        modelBuilder.ApplyConfiguration(new InscriptionConfiguration());
        modelBuilder.ApplyConfiguration(new TuteurConfiguration());
        modelBuilder.ApplyConfiguration(new EleveTuteurConfiguration());
        modelBuilder.ApplyConfiguration(new TypeDocumentConfiguration());
        modelBuilder.ApplyConfiguration(new DocumentEleveConfiguration());
        modelBuilder.ApplyConfiguration(new HistoriqueScolaireConfiguration());
        modelBuilder.ApplyConfiguration(new HistoriqueStatutEleveConfiguration());
        modelBuilder.ApplyConfiguration(new MotifAbsenceConfiguration());
        modelBuilder.ApplyConfiguration(new PresenceConfiguration());
        modelBuilder.ApplyConfiguration(new AutorisationSortieConfiguration());
        modelBuilder.ApplyConfiguration(new AlerteAbsenceConfiguration());
        modelBuilder.ApplyConfiguration(new TypeIncidentConfiguration());
        modelBuilder.ApplyConfiguration(new IncidentDisciplinaireConfiguration());
        modelBuilder.ApplyConfiguration(new TypeSanctionConfiguration());
        modelBuilder.ApplyConfiguration(new SanctionConfiguration());
```
(`TypeDocumentConfiguration` appliquée avant `DocumentEleveConfiguration`
pour la même raison de lisibilité que ci-dessus.)

Aucun nouveau `using` nécessaire (`GenieSoft.Domain.Entities` et
`GenieSoft.Persistence.Commun.Configurations` sont déjà importés). Mettre
à jour le commentaire de doc de la classe et celui de `CreerOptions` pour
refléter le nouveau périmètre (Eleve + 5 entités d'authentification + 11
entités de structure scolaire + 15 entités d'élèves et vie scolaire)
plutôt que de le laisser dire "11 entités de structure scolaire" comme
seul ajout après les entités d'authentification.

- [ ] **Step 5: Write the local-persistence test**

Read `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextTests.cs`
in full first to match its exact existing conventions (cancellation token
usage, disposal pattern via `CreerContexteAsync()`), puis ajouter à la fin
de la classe :
```csharp

    [Fact]
    public async Task Le_contexte_local_persiste_un_motif_absence_personnalise_et_systeme()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var motifSysteme = new MotifAbsence("MALADIE-TEST", "Maladie", systeme: true, etablissementId: null);
            var motifPersonnalise = new MotifAbsence("SORTIE-SCOLAIRE-TEST", "Sortie scolaire (test)", systeme: false, etablissementId);
            contexte.MotifsAbsence.Add(motifSysteme);
            contexte.MotifsAbsence.Add(motifPersonnalise);

            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(2, await contexte.MotifsAbsence.CountAsync(
                m => m.Code == "MALADIE-TEST" || m.Code == "SORTIE-SCOLAIRE-TEST", TestContext.Current.CancellationToken));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }
```

- [ ] **Step 6: Générer et vérifier la migration**

Run: `dotnet ef migrations add GeneraliserSynchronisationElevesVieScolaire --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected: crée le fichier de migration avec 60 `AddColumn` (4 colonnes ×
15 tables : `inscription`, `tuteur`, `eleve_tuteur`, `document_eleve`,
`historique_scolaire`, `historique_statut_eleve`, `motif_absence`,
`presence`, `autorisation_sortie`, `alerte_absence`, `type_incident`,
`incident_disciplinaire`, `type_sanction`, `sanction`, `type_document`),
aucun `UpdateData` (pas de seed sur ces tables). Si un `AddColumn` manque
pour l'une des 15 tables, un déplacement de configuration de l'étape 3 a
été oublié ou mal fait — corriger et régénérer
(`dotnet ef migrations remove --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
d'abord).

- [ ] **Step 7: Run tests to verify everything passes**

Run: `dotnet test tests/GenieSoft.Domain.Tests tests/GenieSoft.Application.Tests`
Expected: all pass — obligatoire (voir Global Constraints) car
`EntitesSynchronisables.cs` a changé ; ces deux suites contiennent des
témoins "table non enregistrée" (déjà stabilisés sur `"changementserveur"`
depuis la revue finale du lot 1) qui doivent rester verts.

Run: `dotnet test tests/GenieSoft.Infrastructure.Tests tests/GenieSoft.Api.Tests`
Expected: all pass — ces suites migrent une base Postgres éphémère fraîche
à chaque run, donc un passage vert prouve que la migration s'applique
proprement.

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: all pass, y compris le nouveau test et les 4 faits bout-en-bout
existants (inchangés).

- [ ] **Step 8: Apply the migration to the real local development Postgres**

Run: `dotnet ef database update --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected: succeeds. Vérifier avec
`dotnet ef migrations list --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
que `GeneraliserSynchronisationElevesVieScolaire` apparaît bien appliquée.

- [ ] **Step 9: Commit**

```bash
git add src/GenieSoft.Domain src/GenieSoft.Persistence.Commun src/GenieSoft.Infrastructure/Persistence/Migrations src/GenieSoft.Client/GenieSoft.Client.Data
git commit -m "feat(sync): généralise le registre aux 15 entités d'élèves et vie scolaire

Inscription, Tuteur, EleveTuteur, DocumentEleve, HistoriqueScolaire,
HistoriqueStatutEleve, MotifAbsence, Presence, AutorisationSortie,
AlerteAbsence, TypeIncident, IncidentDisciplinaire, TypeSanction, Sanction,
TypeDocument rejoignent EntitesSynchronisables. MotifAbsence/TypeIncident/
TypeSanction/TypeDocument marquées IEntiteHybrideEtablissement — détectées
sans changement de code par JournalisationServeurInterceptor et
PousserChangementsHandler, déjà génériques depuis le lot 1."
```

---

### Task 2: Preuve bout-en-bout — un motif d'absence personnalisé se synchronise

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Consumes: `ObtenirClientAuthentifieAsync(string suffixe)`, `CreerBaseLocale(out string cheminFichier)`, `MoteurSynchronisation.SynchroniserAsync` (existants), `GenieSoftLocalDbContext.MotifsAbsence` (Task 1).

- [ ] **Step 1: Write the failing test**

Add to `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`,
inside the `SynchronisationBoutEnBoutTests` class, after the existing
facts (after `Un_statut_eleve_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil`,
before the closing brace of the class) :
```csharp

    [Fact]
    public async Task Un_motif_absence_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var motif = new GenieSoft.Domain.Entities.MotifAbsence($"PERSO-{suffixe}", "Motif personnalisé", systeme: false, etablissementId);
        var motifIdCreeParA = motif.Id;
        contexteA.MotifsAbsence.Add(motif);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var motifRecuParB = await contexteB.MotifsAbsence.FirstOrDefaultAsync(
            m => m.Id == motifIdCreeParA, TestContext.Current.CancellationToken);
        Assert.NotNull(motifRecuParB);
        Assert.Equal($"PERSO-{suffixe}", motifRecuParB!.Code);
        Assert.Equal(etablissementId, motifRecuParB.EtablissementId);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }
```

- [ ] **Step 2: Run test to verify it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Un_motif_absence_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil`
Expected (Task 1 already done and committed): PASS immédiatement — cette
tâche n'ajoute aucun code de production, elle prouve la capacité déjà
construite par le mécanisme partagé du lot 1 et le traitement mécanique de
la Tâche 1. Si elle échoue, c'est un vrai écart à diagnostiquer (vérifier
que la migration de la Tâche 1 a bien été appliquée à la base que
`SynchronisationApiFactory` utilise — elle migre une base Testcontainers
fraîche à chaque run, donc ce n'est normalement pas un souci), pas quelque
chose à forcer au vert.

- [ ] **Step 3: Full regression run — every test project touched by this whole plan**

Run: `dotnet test tests/GenieSoft.Domain.Tests`, `dotnet test tests/GenieSoft.Application.Tests`, `dotnet test tests/GenieSoft.Infrastructure.Tests`, `dotnet test tests/GenieSoft.Api.Tests`, `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests` (all bare `dotnet`, net8.0).
Expected: all pass — ceci clôture le lot 2, un balayage complet est donc
justifié, pas seulement les projets touchés par cette tâche.

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "test(sync): prouve qu'un motif d'absence personnalisé se synchronise entre deux appareils

Preuve bout-en-bout que le mécanisme partagé (IEntiteHybrideEtablissement)
couvre aussi les 15 entités du lot 2 sans changement de code — clôture le
lot 2 (Élèves & vie scolaire) du sous-projet 2 de l'étape 6."
```

---

## Après ce plan

Mettre à jour `docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md`
pour marquer le lot 2 terminé, avec un commit dédié — cette mise à jour
n'est pas une tâche numérotée ci-dessus car elle ne produit ni code ni
test, mais elle doit suivre immédiatement la Tâche 2. Mettre aussi à jour
`COLLABORATEUR-DEMARRAGE.md` (journal des commits, section 7 ; section 3 si
le prochain lot à attaquer change) par tâche au fur et à mesure de
l'exécution.

Les 4 lots restants (Notes & évaluations, Finances, Bulletins, Emploi du
temps/divers) réutilisent le même mécanisme partagé sans nouvelle
conception — chacun n'aura plus besoin que de son propre "Task 1"
(traitement mécanique) et de sa propre preuve bout-en-bout.
