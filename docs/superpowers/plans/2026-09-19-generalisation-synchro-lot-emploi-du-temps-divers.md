# Généralisation du registre de synchronisation — lot 6 (Emploi du temps / divers) — Plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Étendre le registre de synchronisation offline-first aux 6 entités du domaine "Emploi du temps / divers" (`CreneauEdt`, `DocumentGenere`, `JournalAudit`, `JournalSynchronisation`, `JournalConflit`, `Appareil`) — **dernier lot** du sous-projet 2 de l'étape 6.

**Architecture:** Le mécanisme partagé (`IEntiteHybrideEtablissement`, `EntiteEtablissementHelper`, `JournalisationServeurInterceptor`, `PousserChangementsHandler`) est réutilisé tel quel, sans aucune modification. **Aucune des 6 entités de ce lot n'est hybride** — les 6 sont des `EntiteEtablissement` classiques, contrairement à tous les lots précédents qui en comptaient au moins une.

**Particularité de ce lot** : `Appareil`, `JournalSynchronisation` et `JournalConflit` sont des entités *à propos du* mécanisme de synchronisation lui-même (registre des appareils, journal des cycles de synchro, journal des conflits détectés). Analyse faite avant d'écrire ce plan : aucune des trois n'est actuellement créée par le moteur de synchro client (`MoteurSynchronisation.cs`) — `JournalSynchronisation` en particulier est aujourd'hui **dormante** (le contrôleur `/api/journaux-synchronisation` existe mais n'est appelé par aucun code client actuel), donc son enregistrement ici ne crée aucun risque de volume immédiat. Enregistrer `JournalConflit` prépare directement l'écran "Conflits à résoudre" de l'étape 7 (pas encore construit). `JournalAudit` suit le même patron que `JournalAuditNotes` (lot 3), déjà accepté. Ce sont des points documentés dans le document d'état après ce plan, pas des blocages.

**Tech Stack:** .NET 8, EF Core 8.0.8, PostgreSQL, SQLite (client), xUnit v2 (tests backend), xUnit v3 (tests Client), Testcontainers.PostgreSql.

**Spec:** `docs/superpowers/specs/2026-09-16-generalisation-synchro-lot-structure-scolaire-design.md` (conception du mécanisme partagé, posée par le lot 1).

## Global Constraints

- Nommage français partout dans le code.
- Aucune régression sur les suites existantes, en particulier les 9 faits bout-en-bout déjà en place dans `SynchronisationBoutEnBoutTests.cs`.
- Un commit par tâche, message clair, en français.
- Les repositories forts typés existants ne sont jamais remplacés par le registre générique.
- Projets net8.0 (Domain, Application, Infrastructure, Api, Persistence.Commun, Client.Data, Client.Data.Tests, tests/*) : `dotnet` nu suffit. Projet net10.0 (`GenieSoft.Client.Tests`) : non touché par ce plan.
- **Ne PAS modifier** `JournalisationServeurInterceptor.cs`, `PousserChangementsHandler.cs`, `EntiteEtablissementHelper.cs` ni `IEntiteHybrideEtablissement.cs` — déjà génériques, aucun changement nécessaire (aucune des 6 entités de ce lot n'est hybride, donc ces fichiers ne sont même pas concernés cette fois).
- Si une tâche a besoin d'un nom de table témoin "non enregistrée dans le registre", utiliser `"changementserveur"`.
- Toute tâche qui touche `EntitesSynchronisables.cs` doit faire tourner `dotnet test tests/GenieSoft.Domain.Tests` ET `dotnet test tests/GenieSoft.Application.Tests` en entier.
- `dotnet test` ne prend qu'un seul chemin de projet à la fois sur cette configuration — toujours invoquer chaque suite séparément.
- **Mettre à jour le document d'état et le journal de `COLLABORATEUR-DEMARRAGE.md` AVANT de dispatcher la revue finale de branche** — patron des lots 4 et 5, à reconduire.

---

### Task 1: Traitement mécanique des 6 entités "Emploi du temps / divers"

**Files:**
- Modify: `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs`
- Move: `src/GenieSoft.Infrastructure/Persistence/Configurations/{CreneauEdtConfiguration,DocumentGenereConfiguration,JournalAuditConfiguration,JournalSynchronisationConfiguration,JournalConflitConfiguration,AppareilConfiguration}.cs` → `src/GenieSoft.Persistence.Commun/Configurations/`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextTests.cs`
- Create (generated): migration sous `src/GenieSoft.Infrastructure/Persistence/Migrations/`

**Interfaces:**
- Consumes: `ConfigurationEntiteBaseExtensions.ConfigurerColonnesSynchronisation<TEntite>()` (existant, `GenieSoft.Persistence.Commun.Configurations`). Cette tâche ne touche PAS `IEntiteHybrideEtablissement` ni `EntiteEtablissementHelper` — aucune des 6 entités n'en a besoin.
- Produces: les 6 entités deviennent résolubles via `EntitesSynchronisables.ObtenirType(...)` et disposent d'un `DbSet` dans `GenieSoftLocalDbContext` — consommé par la Tâche 2.

Aucune des 6 configurations n'a de `HasData`. **Trois utilisent `builder.Ignore(...)`, mais pas toutes de la même façon** — lire attentivement le Step 2 ci-dessous, l'ordre des lignes diffère d'un fichier à l'autre.

- [ ] **Step 1: Enregistrer les 6 entités dans EntitesSynchronisables**

In `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs`, the `Types` array currently ends with:
```csharp
        typeof(Bulletin),
        typeof(LigneBulletin),
        typeof(SyntheseBulletin),
    ];
```
Change it to:
```csharp
        typeof(Bulletin),
        typeof(LigneBulletin),
        typeof(SyntheseBulletin),
        typeof(CreneauEdt),
        typeof(DocumentGenere),
        typeof(JournalAudit),
        typeof(JournalSynchronisation),
        typeof(JournalConflit),
        typeof(Appareil),
    ];
```
(ne touche à rien d'autre dans le fichier — les 51 entrées existantes restent identiques, dans le même ordre.)

- [ ] **Step 2: Déplacer les 6 configurations vers Persistence.Commun**

Pour chacun des 6 fichiers ci-dessous, déplacer de
`src/GenieSoft.Infrastructure/Persistence/Configurations/` vers
`src/GenieSoft.Persistence.Commun/Configurations/` (avec `git mv`), changer
le `namespace` en `GenieSoft.Persistence.Commun.Configurations`, et
insérer `builder.ConfigurerColonnesSynchronisation();` à la position
précisée pour CHAQUE fichier ci-dessous — **attention, l'ordre des lignes
`Property`/`Ignore` diffère selon le fichier, ne pas appliquer le même
patron partout sans vérifier** :

- `CreneauEdtConfiguration.cs` : après `builder.Property(c => c.DateModification).HasColumnName("date_modification");` (dernière ligne mappée avant `HasIndex`).
- `DocumentGenereConfiguration.cs` : après `builder.Property(d => d.DateModification).HasColumnName("date_modification");`.
- `JournalAuditConfiguration.cs` : après `builder.Ignore(j => j.DateModification);` — ce fichier ignore `DateModification` (pas de colonne mappée), comme `HistoriqueScolaireConfiguration.cs` au lot 2.
- `JournalSynchronisationConfiguration.cs` : **attention, ordre inversé par rapport au fichier précédent** — ce fichier ignore `DateCreation` (`builder.Ignore(j => j.DateCreation);`) AVANT de mapper `DateModification` normalement. La dernière ligne mappée avant `HasIndex` est donc `builder.Property(j => j.DateModification).HasColumnName("date_modification");` — insérer `ConfigurerColonnesSynchronisation()` après CETTE ligne, PAS après la ligne `Ignore`.
- `JournalConflitConfiguration.cs` : même structure inversée que le fichier précédent — `builder.Ignore(c => c.DateCreation);` vient avant `builder.Property(c => c.DateModification).HasColumnName("date_modification");`, qui est la dernière ligne mappée. Insérer après cette dernière.
- `AppareilConfiguration.cs` : après `builder.Property(a => a.DateModification).HasColumnName("date_modification");`.

Exemple concret pour `JournalSynchronisationConfiguration.cs` (le cas le
plus piégeux — `Ignore` puis `Property` puis l'insertion, dans cet
ordre) :
```csharp
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class JournalSynchronisationConfiguration : IEntityTypeConfiguration<JournalSynchronisation>
{
    public void Configure(EntityTypeBuilder<JournalSynchronisation> builder)
    {
        builder.ToTable("journal_synchronisation");
        builder.HasKey(j => j.Id);
        builder.Property(j => j.Id).HasColumnName("sync_log_id");
        builder.Property(j => j.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(j => j.AppareilId).HasColumnName("appareil_id").IsRequired();
        builder.Property(j => j.DebutSync).HasColumnName("debut_sync").IsRequired();
        builder.Property(j => j.FinSync).HasColumnName("fin_sync");
        builder.Property(j => j.EnregistrementsPousses).HasColumnName("enregistrements_pousses");
        builder.Property(j => j.EnregistrementsTires).HasColumnName("enregistrements_tires");
        builder.Property(j => j.Statut).HasColumnName("statut").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Ignore(j => j.DateCreation);
        builder.Property(j => j.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(j => new { j.EtablissementId, j.AppareilId });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(j => j.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Appareil>().WithMany().HasForeignKey(j => j.AppareilId).OnDelete(DeleteBehavior.Restrict);
    }
}
```
(seuls changements par rapport à l'original : la ligne `namespace` et la
ligne `builder.ConfigurerColonnesSynchronisation();` — tout le reste,
y compris l'ordre `Ignore` puis `Property`, reste identique.)

Pour les 5 autres fichiers, appliquer le même principe (namespace changé
+ une seule ligne insérée à la position précisée ci-dessus) sans autre
changement.

**Ne PAS modifier `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs`** —
son ignore-loop dérive automatiquement son exclusion d'`EntitesSynchronisables`.

- [ ] **Step 3: Ajouter les 6 DbSet et configurations à GenieSoftLocalDbContext**

In `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`,
add these 6 `DbSet` properties juste après `SynthesesBulletin` et avant
`ChangementsSortants` (même style que les existants — nom au pluriel
identique à `GenieSoftDbContext.cs`) :
```csharp
    public DbSet<CreneauEdt> CreneauxEdt => Set<CreneauEdt>();
    public DbSet<DocumentGenere> DocumentsGeneres => Set<DocumentGenere>();
    public DbSet<JournalAudit> JournauxAudit => Set<JournalAudit>();
    public DbSet<JournalSynchronisation> JournauxSynchronisation => Set<JournalSynchronisation>();
    public DbSet<JournalConflit> JournauxConflit => Set<JournalConflit>();
    public DbSet<Appareil> Appareils => Set<Appareil>();
```

and add these 6 `ApplyConfiguration` calls in `OnModelCreating`, après les
51 existants (après `SyntheseBulletinConfiguration()`, avant le bloc
`modelBuilder.Entity<ChangementSortant>(...)`) :
```csharp
        modelBuilder.ApplyConfiguration(new CreneauEdtConfiguration());
        modelBuilder.ApplyConfiguration(new DocumentGenereConfiguration());
        modelBuilder.ApplyConfiguration(new JournalAuditConfiguration());
        modelBuilder.ApplyConfiguration(new JournalSynchronisationConfiguration());
        modelBuilder.ApplyConfiguration(new JournalConflitConfiguration());
        modelBuilder.ApplyConfiguration(new AppareilConfiguration());
```

Aucun nouveau `using` nécessaire. Mettre à jour le commentaire de doc de
la classe et celui de `CreerOptions` pour ajouter "les 6 entités d'emploi
du temps et diverses" à la liste existante — **et noter dans ce
commentaire que ceci clôt le sous-projet de généralisation du registre**
(51 + 6 = 57 entités au total, plus les 6 déjà couvertes avant ce
sous-projet).

- [ ] **Step 4: Write the local-persistence test**

Read `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextTests.cs`
in full first to match its exact existing conventions, puis ajouter à la
fin de la classe :
```csharp

    [Fact]
    public async Task Le_contexte_local_persiste_un_appareil()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var appareil = new Appareil(etablissementId, "Tablette de test", "Android");
            contexte.Appareils.Add(appareil);

            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(1, await contexte.Appareils.CountAsync(
                a => a.NomAppareil == "Tablette de test", TestContext.Current.CancellationToken));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }
```
(`Appareil` est choisi ici — comme pour la preuve bout-en-bout de la
Tâche 2 — parce que c'est la seule des 6 entités sans clé étrangère
obligatoire autre que `EtablissementId` ; les 5 autres référencent des
entités additionnelles — `Classe`/`Matiere`/`Enseignant`/`AnneeScolaire`
pour `CreneauEdt`, `Eleve`/`Utilisateur` pour `DocumentGenere`, etc. — ce
qui n'est pas un problème pour ce test purement local (les clés
étrangères SQLite sont désactivées, `Foreign Keys=False`), mais évite un
setup de test inutilement complexe.)

- [ ] **Step 5: Générer et vérifier la migration**

Run: `dotnet ef migrations add GeneraliserSynchronisationEmploiDuTempsDivers --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected: crée le fichier de migration avec 24 `AddColumn` (4 colonnes ×
6 tables : `creneau_edt`, `document_genere`, `journal_audit`,
`journal_synchronisation`, `journal_conflit`, `appareil`), aucun
`UpdateData` (aucune des 6 configurations n'a de `HasData`). Si un
`AddColumn` manque pour l'une des 6 tables, un déplacement de
configuration de l'étape 2 a été oublié ou mal fait — corriger et
régénérer (`dotnet ef migrations remove --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
d'abord).

- [ ] **Step 6: Run tests to verify everything passes**

Run separately (jamais plusieurs chemins dans la même invocation) :
`dotnet test tests/GenieSoft.Domain.Tests`
`dotnet test tests/GenieSoft.Application.Tests`
Expected: all pass — obligatoire car `EntitesSynchronisables.cs` a changé.

`dotnet test tests/GenieSoft.Infrastructure.Tests`
`dotnet test tests/GenieSoft.Api.Tests`
Expected: all pass.

`dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: all pass, y compris le nouveau test et les 9 faits bout-en-bout
existants (inchangés).

- [ ] **Step 7: Apply the migration to the real local development Postgres**

Run: `dotnet ef database update --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected: succeeds. Vérifier avec
`dotnet ef migrations list --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
que `GeneraliserSynchronisationEmploiDuTempsDivers` apparaît bien
appliquée. Si aucun Postgres local n'est accessible, démarrer un
conteneur équivalent manuellement (même image/port/identifiants que
`docker-compose.yml`) sans modifier aucun fichier du projet.

- [ ] **Step 8: Commit**

```bash
git add src/GenieSoft.Domain src/GenieSoft.Persistence.Commun src/GenieSoft.Infrastructure/Persistence/Migrations src/GenieSoft.Client/GenieSoft.Client.Data src/GenieSoft.Client/GenieSoft.Client.Data.Tests
git commit -m "feat(sync): généralise le registre aux 6 entités d'emploi du temps et diverses

CreneauEdt, DocumentGenere, JournalAudit, JournalSynchronisation,
JournalConflit, Appareil rejoignent EntitesSynchronisables — aucune n'est
hybride, contrairement aux lots précédents. Ce lot clôt le sous-projet de
généralisation du registre (57 entités couvertes au total avec les 6 de
l'étape 5)."
```

---

### Task 2: Preuve bout-en-bout — un appareil créé hors ligne se synchronise

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Consumes: `ObtenirClientAuthentifieAsync(string suffixe)`, `CreerBaseLocale(out string cheminFichier)`, `MoteurSynchronisation.SynchroniserAsync` (existants), `GenieSoftLocalDbContext.Appareils` (Task 1).

- [ ] **Step 1: Write the failing test**

Add to `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`,
inside the `SynchronisationBoutEnBoutTests` class, after the last existing
fact (`Un_gabarit_bulletin_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil`),
before the closing brace of the class :
```csharp

    [Fact]
    public async Task Un_appareil_cree_hors_ligne_arrive_sur_un_2e_appareil_apres_synchro()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var appareilCree = new GenieSoft.Domain.Entities.Appareil(etablissementId, $"Tablette {suffixe}", "Android");
        var appareilCreeId = appareilCree.Id;
        contexteA.Appareils.Add(appareilCree);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var appareilRecuParB = await contexteB.Appareils.FirstOrDefaultAsync(
            a => a.Id == appareilCreeId, TestContext.Current.CancellationToken);
        Assert.NotNull(appareilRecuParB);
        Assert.Equal($"Tablette {suffixe}", appareilRecuParB!.NomAppareil);
        Assert.Equal(etablissementId, appareilRecuParB.EtablissementId);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }
```
(`Appareil` n'est pas hybride — cette preuve exerce uniquement le chemin
`EntiteEtablissement` classique du mécanisme, pas
`IEntiteHybrideEtablissement`, ce qui est cohérent puisque aucune entité
de ce lot n'en a besoin. Les 5 preuves bout-en-bout précédentes portaient
toutes sur une entité hybride ; celle-ci referme la boucle sur le cas
classique, déjà prouvé dès le lot 4 de l'étape 5 avec `Eleve`/`Utilisateur`
mais jamais depuis pour un nouveau lot.)

- [ ] **Step 2: Run test to verify it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Un_appareil_cree_hors_ligne_arrive_sur_un_2e_appareil_apres_synchro`
Expected (Task 1 already done and committed): PASS immédiatement — cette
tâche n'ajoute aucun code de production. Si elle échoue, c'est un vrai
écart à diagnostiquer (vérifier que la migration de la Tâche 1 a bien été
appliquée à la base que `SynchronisationApiFactory` utilise), pas quelque
chose à forcer au vert.

- [ ] **Step 3: Full regression run — every test project touched by this whole plan**

Run: `dotnet test tests/GenieSoft.Domain.Tests`, `dotnet test tests/GenieSoft.Application.Tests`, `dotnet test tests/GenieSoft.Infrastructure.Tests`, `dotnet test tests/GenieSoft.Api.Tests`, `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests` (all bare `dotnet`, net8.0, chacun séparément).
Expected: all pass. **Ceci clôture le sous-projet 2 de l'étape 6** — un
balayage complet est donc justifié.

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "test(sync): prouve qu'un appareil créé hors ligne se synchronise entre deux appareils

Preuve bout-en-bout que le mécanisme partagé couvre les 6 entités du
lot 6 sans changement de code — dernière preuve du sous-projet de
généralisation du registre de synchronisation."
```

---

## Après ce plan

Mettre à jour `docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md`
pour marquer le lot 6 terminé ET le sous-projet 2 de l'étape 6
intégralement clos — **avant** de dispatcher la revue finale de branche
(patron des lots 4-5, à reconduire). Documenter explicitement dans cette
mise à jour :
- Le total final : 57 entités dans le registre, 13 entités hybrides.
- Le statut dormant de `JournalSynchronisation` (aucun appel actuel depuis
  `MoteurSynchronisation`) comme point à réexaminer si cette
  fonctionnalité est un jour câblée au cycle de synchro automatique — le
  même risque de volume/pagination déjà documenté aux lots 3-4-5
  s'appliquerait alors.
- Que le sous-projet 3 (brancher les 37 ViewModels sur de vrais
  repositories locaux) devient la prochaine étape de l'étape 6.

Mettre aussi à jour `COLLABORATEUR-DEMARRAGE.md` (journal des commits,
section 7 ; section 3 pour refléter la fin du sous-projet 2 et l'ouverture
du sous-projet 3).
