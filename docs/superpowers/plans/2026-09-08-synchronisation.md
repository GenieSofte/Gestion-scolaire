# Synchronisation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implémenter le groupe DBML 8 (`synchronisation`) : Appareil, JournalSynchronisation, JournalConflit — journalisation des appareils et des sessions de synchronisation offline-first, et journal des conflits détectés.

**Architecture:** 4-layer Clean Architecture (Domain/Application/Infrastructure/Api), MediatR CQRS, EF Core 8 + Npgsql, FluentValidation, xUnit + Moq + Testcontainers.PostgreSql.

**Tech Stack:** C#/.NET 8, ASP.NET Core, EF Core 8/Npgsql, MediatR, FluentValidation, xUnit/Moq/Testcontainers.

**Spec:** `plan/schema_geniesoft.dbml` (TableGroup `8_synchronisation` : `Appareil`, `JournalSynchronisation`, `JournalConflit` ; enums `statut_synchronisation`, `statut_conflit`).

## Décision validée avec l'utilisateur

**Portée : données uniquement.** Cette phase construit Appareil/JournalSynchronisation/JournalConflit comme des entités CRUD classiques (enregistrer un appareil, journaliser une tentative de sync, journaliser/résoudre un conflit) — **aucun vrai protocole push/pull n'est construit**. Le protocole de synchronisation réel (Outbox, idempotence, résolution automatique de conflits) attendra le début du travail client Avalonia, seul moment où il sera réellement testable. Cohérent avec la portée déjà choisie pour la phase Documents & Bulletins.

## Global Constraints

1. **Portée** : CRUD uniquement sur les 3 entités. Aucun endpoint push/pull, aucune détection automatique de conflit, aucune logique de retry/idempotence dans cette phase.
2. **Horodatages serveur** : `DebutSync`/`FinSync` (JournalSynchronisation) et `DetecteLe`/`ResoluLe` (JournalConflit) sont toujours dérivés de `DateTime.UtcNow` côté serveur — jamais acceptés en paramètre client. Une session de sync ou un conflit est journalisé au moment où l'appel API est reçu, pas à une date arbitraire fournie par le client.
3. **`Appareil.DerniereSync`** : pas de commande dédiée pour le modifier directement. Mis à jour comme effet de bord de `TerminerSynchronisation` uniquement (une synchronisation terminée avec succès met à jour l'appareil concerné, dans la même transaction) — mirroir de la mise à jour combinée Echeancier+SyntheseFinanciereEleve dans `CreerPaiement` (phase Finances). Une synchronisation échouée (`EchouerSynchronisation`) NE met PAS à jour `DerniereSync`.
4. **Workflow JournalSynchronisation en 2 phases** : `CommencerSynchronisation` crée la ligne (`Statut=EnCours`, `DebutSync=maintenant`) ; `TerminerSynchronisation` (succès) ou `EchouerSynchronisation` (échec) la clôturent — cohérent avec le champ `fin_sync` nullable du DBML et le pattern machine-à-états déjà établi (Evaluation Brouillon→Soumise→Validee). Les deux méthodes de clôture lèvent une `DomainException` si le journal n'est pas `EnCours` (pas de double clôture).
5. **JournalConflit.ChangerStatut** : transition non contrainte (mirroir du pattern `IncidentDisciplinaire.ChangerStatut`/`AlerteAbsence.ChangerStatut`, qui ne valident pas les transitions légales) — mais avec un effet de bord DBML-mandaté : passer à `Resolu` ou `Ignore` renseigne automatiquement `ResoluLe`/`ResoluParId`.
6. **`ResoluPar`** toujours issu du serveur (`ICurrentUserService.UtilisateurId`), jamais du corps de la requête — même convention que `GenerePar`/`EnregistrePar` dans les phases précédentes.
7. **`JournalConflit.JournalAuditId`** existe dans le schéma (nullable) mais **aucune commande ne le renseigne** dans cette phase — `JournalAudit` n'a même pas de méthode de lecture dans ce projet (`IJournalAuditRepository` n'expose que `Ajouter`), donc câbler un lien vers lui serait spéculatif (YAGNI). Colonne mappée mais toujours `null`, sans relation EF configurée — mirroir de `LigneBulletin.Appreciation` (phase Documents & Bulletins).
8. **Fidélité DBML — colonnes manquantes** : contrairement à toutes les autres tables du projet, `JournalSynchronisation` et `JournalConflit` n'ont **pas** de colonne `date_creation` dans le DBML (seulement `date_modification`) — `debut_sync`/`detecte_le` en tiennent lieu. `AppareilConfiguration` mappe normalement les deux colonnes `EntiteBase` ; `JournalSynchronisationConfiguration`/`JournalConflitConfiguration` font `builder.Ignore(x => x.DateCreation)` — mirroir exact de `JournalAuditConfiguration`, qui ignore `DateModification` pour la raison symétrique (elle n'existe pas non plus sur `JournalAudit`). Les constructeurs continuent d'assigner `DateCreation = DateTime.UtcNow` pour rester visuellement uniformes avec toutes les autres entités du projet ; la valeur ne sera simplement jamais persistée.
9. **`AppareilSource1Id`/`AppareilSource2Id`** (JournalConflit) : deux FK optionnelles indépendantes vers `Appareil` — `DeleteBehavior.SetNull`, cohérent avec le traitement des références historiques/informationnelles ailleurs dans le projet (`Bulletin.GenerePar`, `LigneBulletin.MatiereId`). Si fournies, vérifiées par appartenance à l'établissement (anti-IDOR) ; si `null`, aucune vérification.
10. **Pas de nouvelle méthode de repository filtrée** au-delà de ce qui est listé dans chaque interface — recherche via `ObtenirTousAsync` + filtre en mémoire, comme dans toutes les phases précédentes. `ObtenirJournauxSynchronisation` accepte un `AppareilId?` optionnel, `ObtenirJournauxConflit` accepte un `Statut?` optionnel — filtrés en mémoire dans le handler, mirroir du pattern déjà établi pour `ObtenirBulletins`.
11. `EtablissementId` toujours issu du serveur (`ICurrentUserService`), jamais du client — vérifications anti-IDOR habituelles sur toutes les FK.
12. 8 nouvelles permissions RBAC (100→108) : `appareil.consulter`, `appareil.creer`, `journal_synchronisation.consulter`, `journal_synchronisation.commencer`, `journal_synchronisation.terminer` (couvre à la fois `TerminerSynchronisation` et `EchouerSynchronisation` — les deux sont la clôture, côté client, d'une session déjà commencée par ce même client ; pas besoin d'une permission élevée séparée pour l'échec), `journal_conflit.consulter`, `journal_conflit.creer`, `journal_conflit.changer_statut`.
13. `TypeAppareil` reste une chaîne libre (pas d'enum) — le DBML le déclare `string`, pas de table de référence ni de liste fermée de valeurs suggérée nulle part dans les documents de conception.

## Surface CRUD

| Entité | Créer | Lister | Autre |
|---|---|---|---|
| Appareil | ✅ | ✅ | — (DerniereSync mis à jour uniquement en effet de bord) |
| JournalSynchronisation | — (via Commencer) | ✅ | Commencer, Terminer, Échouer |
| JournalConflit | ✅ | ✅ | ChangerStatut |

---

## Task 1: Domain — Appareil

**Files:**
- Create: `backend/src/GenieSoft.Domain/Entities/Appareil.cs`
- Create: `backend/src/GenieSoft.Domain/Interfaces/IAppareilRepository.cs`
- Test: `backend/tests/GenieSoft.Domain.Tests/Entities/AppareilTests.cs`

**Interfaces:**
- Produces: `Appareil(Guid etablissementId, string nomAppareil, string typeAppareil)` + `MarquerSynchronise(DateTime dateSync, DateTime maintenant)` ; `IAppareilRepository.ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct)`, `.ObtenirTousAsync(Guid etablissementId, CancellationToken ct)`, `.Ajouter(Appareil appareil)`.

- [ ] **Step 1: Écrire l'entité**

```csharp
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Appareil : EntiteEtablissement
{
    public string NomAppareil { get; private set; } = null!;
    public string TypeAppareil { get; private set; } = null!;
    public DateTime? DerniereSync { get; private set; }

    private Appareil()
    {
    }

    public Appareil(Guid etablissementId, string nomAppareil, string typeAppareil)
    {
        if (string.IsNullOrWhiteSpace(nomAppareil))
            throw new DomainException("Le nom de l'appareil est obligatoire.");
        if (string.IsNullOrWhiteSpace(typeAppareil))
            throw new DomainException("Le type d'appareil est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        NomAppareil = nomAppareil;
        TypeAppareil = typeAppareil;
        DateCreation = DateTime.UtcNow;
    }

    public void MarquerSynchronise(DateTime dateSync, DateTime maintenant)
    {
        DerniereSync = dateSync;
        MarquerModifie(maintenant);
    }
}
```

- [ ] **Step 2: Écrire l'interface de repository**

```csharp
using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IAppareilRepository
{
    Task<Appareil?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Appareil>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Appareil appareil);
}
```

- [ ] **Step 3: Écrire les tests**

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class AppareilTests
{
    [Fact]
    public void Constructeur_cree_un_appareil_valide()
    {
        var etablissementId = Guid.NewGuid();
        var appareil = new Appareil(etablissementId, "Tablette Direction", "android");

        Assert.NotEqual(Guid.Empty, appareil.Id);
        Assert.Equal("Tablette Direction", appareil.NomAppareil);
        Assert.Equal("android", appareil.TypeAppareil);
        Assert.Null(appareil.DerniereSync);
    }

    [Fact]
    public void Constructeur_refuse_nom_vide()
    {
        Assert.Throws<DomainException>(() => new Appareil(Guid.NewGuid(), "", "android"));
    }

    [Fact]
    public void Constructeur_refuse_type_vide()
    {
        Assert.Throws<DomainException>(() => new Appareil(Guid.NewGuid(), "Tablette", ""));
    }

    [Fact]
    public void MarquerSynchronise_met_a_jour_derniere_sync()
    {
        var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
        var dateSync = DateTime.UtcNow;

        appareil.MarquerSynchronise(dateSync, dateSync);

        Assert.Equal(dateSync, appareil.DerniereSync);
        Assert.NotNull(appareil.DateModification);
    }
}
```

- [ ] **Step 4: Run tests**

Run: `dotnet test backend/tests/GenieSoft.Domain.Tests`
Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add backend/src/GenieSoft.Domain/Entities/Appareil.cs backend/src/GenieSoft.Domain/Interfaces/IAppareilRepository.cs backend/tests/GenieSoft.Domain.Tests/Entities/AppareilTests.cs
git commit -m "feat(domain): add Appareil entity with MarquerSynchronise"
```

---

## Task 2: Domain — StatutSynchronisation, JournalSynchronisation

**Files:**
- Create: `backend/src/GenieSoft.Domain/Enums/StatutSynchronisation.cs`
- Create: `backend/src/GenieSoft.Domain/Entities/JournalSynchronisation.cs`
- Create: `backend/src/GenieSoft.Domain/Interfaces/IJournalSynchronisationRepository.cs`
- Test: `backend/tests/GenieSoft.Domain.Tests/Entities/JournalSynchronisationTests.cs`

**Interfaces:**
- Produces: `StatutSynchronisation { EnCours, Terminee, Echouee }` ; `JournalSynchronisation(Guid etablissementId, Guid appareilId, DateTime debutSync)` + `Terminer(int enregistrementsPousses, int enregistrementsTires, DateTime finSync, DateTime maintenant)` + `Echouer(DateTime finSync, DateTime maintenant)` ; `IJournalSynchronisationRepository.ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct)`, `.ObtenirTousAsync(Guid etablissementId, CancellationToken ct)`, `.Ajouter(JournalSynchronisation journalSynchronisation)`.

- [ ] **Step 1: Écrire l'enum**

```csharp
namespace GenieSoft.Domain.Enums;

public enum StatutSynchronisation
{
    EnCours,
    Terminee,
    Echouee
}
```

- [ ] **Step 2: Écrire l'entité**

```csharp
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class JournalSynchronisation : EntiteEtablissement
{
    public Guid AppareilId { get; private set; }
    public DateTime DebutSync { get; private set; }
    public DateTime? FinSync { get; private set; }
    public int? EnregistrementsPousses { get; private set; }
    public int? EnregistrementsTires { get; private set; }
    public StatutSynchronisation Statut { get; private set; }

    private JournalSynchronisation()
    {
    }

    public JournalSynchronisation(Guid etablissementId, Guid appareilId, DateTime debutSync)
    {
        if (appareilId == Guid.Empty)
            throw new DomainException("L'appareil est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        AppareilId = appareilId;
        DebutSync = debutSync;
        Statut = StatutSynchronisation.EnCours;
        DateCreation = DateTime.UtcNow;
    }

    public void Terminer(int enregistrementsPousses, int enregistrementsTires, DateTime finSync, DateTime maintenant)
    {
        if (Statut != StatutSynchronisation.EnCours)
            throw new DomainException("Seule une synchronisation en cours peut être terminée.");
        if (enregistrementsPousses < 0)
            throw new DomainException("Le nombre d'enregistrements poussés ne peut pas être négatif.");
        if (enregistrementsTires < 0)
            throw new DomainException("Le nombre d'enregistrements tirés ne peut pas être négatif.");

        EnregistrementsPousses = enregistrementsPousses;
        EnregistrementsTires = enregistrementsTires;
        FinSync = finSync;
        Statut = StatutSynchronisation.Terminee;
        MarquerModifie(maintenant);
    }

    public void Echouer(DateTime finSync, DateTime maintenant)
    {
        if (Statut != StatutSynchronisation.EnCours)
            throw new DomainException("Seule une synchronisation en cours peut être marquée en échec.");

        FinSync = finSync;
        Statut = StatutSynchronisation.Echouee;
        MarquerModifie(maintenant);
    }
}
```

- [ ] **Step 3: Écrire l'interface de repository**

```csharp
using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IJournalSynchronisationRepository
{
    Task<JournalSynchronisation?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<JournalSynchronisation>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(JournalSynchronisation journalSynchronisation);
}
```

- [ ] **Step 4: Écrire les tests**

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class JournalSynchronisationTests
{
    [Fact]
    public void Constructeur_cree_un_journal_en_cours()
    {
        var appareilId = Guid.NewGuid();
        var debut = DateTime.UtcNow;
        var journal = new JournalSynchronisation(Guid.NewGuid(), appareilId, debut);

        Assert.NotEqual(Guid.Empty, journal.Id);
        Assert.Equal(appareilId, journal.AppareilId);
        Assert.Equal(debut, journal.DebutSync);
        Assert.Equal(StatutSynchronisation.EnCours, journal.Statut);
        Assert.Null(journal.FinSync);
    }

    [Fact]
    public void Constructeur_refuse_appareil_vide()
    {
        Assert.Throws<DomainException>(() => new JournalSynchronisation(Guid.NewGuid(), Guid.Empty, DateTime.UtcNow));
    }

    [Fact]
    public void Terminer_met_a_jour_les_compteurs_et_le_statut()
    {
        var journal = new JournalSynchronisation(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        var fin = DateTime.UtcNow;

        journal.Terminer(10, 5, fin, fin);

        Assert.Equal(StatutSynchronisation.Terminee, journal.Statut);
        Assert.Equal(10, journal.EnregistrementsPousses);
        Assert.Equal(5, journal.EnregistrementsTires);
        Assert.Equal(fin, journal.FinSync);
    }

    [Fact]
    public void Terminer_refuse_des_compteurs_negatifs()
    {
        var journal = new JournalSynchronisation(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);

        Assert.Throws<DomainException>(() => journal.Terminer(-1, 0, DateTime.UtcNow, DateTime.UtcNow));
    }

    [Fact]
    public void Terminer_refuse_un_journal_deja_termine()
    {
        var journal = new JournalSynchronisation(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        journal.Terminer(1, 1, DateTime.UtcNow, DateTime.UtcNow);

        Assert.Throws<DomainException>(() => journal.Terminer(2, 2, DateTime.UtcNow, DateTime.UtcNow));
    }

    [Fact]
    public void Echouer_met_a_jour_le_statut()
    {
        var journal = new JournalSynchronisation(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        var fin = DateTime.UtcNow;

        journal.Echouer(fin, fin);

        Assert.Equal(StatutSynchronisation.Echouee, journal.Statut);
        Assert.Equal(fin, journal.FinSync);
    }

    [Fact]
    public void Echouer_refuse_un_journal_deja_termine()
    {
        var journal = new JournalSynchronisation(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        journal.Terminer(1, 1, DateTime.UtcNow, DateTime.UtcNow);

        Assert.Throws<DomainException>(() => journal.Echouer(DateTime.UtcNow, DateTime.UtcNow));
    }
}
```

- [ ] **Step 5: Run tests**

Run: `dotnet test backend/tests/GenieSoft.Domain.Tests`
Expected: PASS

- [ ] **Step 6: Commit**

```bash
git add backend/src/GenieSoft.Domain/Enums/StatutSynchronisation.cs backend/src/GenieSoft.Domain/Entities/JournalSynchronisation.cs backend/src/GenieSoft.Domain/Interfaces/IJournalSynchronisationRepository.cs backend/tests/GenieSoft.Domain.Tests/Entities/JournalSynchronisationTests.cs
git commit -m "feat(domain): add StatutSynchronisation enum and JournalSynchronisation entity"
```

---

## Task 3: Domain — StatutConflit, JournalConflit

**Files:**
- Create: `backend/src/GenieSoft.Domain/Enums/StatutConflit.cs`
- Create: `backend/src/GenieSoft.Domain/Entities/JournalConflit.cs`
- Create: `backend/src/GenieSoft.Domain/Interfaces/IJournalConflitRepository.cs`
- Test: `backend/tests/GenieSoft.Domain.Tests/Entities/JournalConflitTests.cs`

**Interfaces:**
- Produces: `StatutConflit { Detecte, EnAnalyse, Resolu, Ignore }` ; `JournalConflit(Guid etablissementId, string nomTable, Guid enregistrementId, Guid? appareilSource1Id, Guid? appareilSource2Id, string? donneesConflit, DateTime detecteLe)` + `ChangerStatut(StatutConflit nouveauStatut, Guid? resoluPar, DateTime maintenant)` ; `IJournalConflitRepository.ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct)`, `.ObtenirTousAsync(Guid etablissementId, CancellationToken ct)`, `.Ajouter(JournalConflit journalConflit)`.

- [ ] **Step 1: Écrire l'enum**

```csharp
namespace GenieSoft.Domain.Enums;

public enum StatutConflit
{
    Detecte,
    EnAnalyse,
    Resolu,
    Ignore
}
```

- [ ] **Step 2: Écrire l'entité**

```csharp
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class JournalConflit : EntiteEtablissement
{
    public string NomTable { get; private set; } = null!;
    public Guid EnregistrementId { get; private set; }
    public Guid? AppareilSource1Id { get; private set; }
    public Guid? AppareilSource2Id { get; private set; }
    public string? DonneesConflit { get; private set; }
    public StatutConflit Statut { get; private set; }
    public DateTime DetecteLe { get; private set; }
    public DateTime? ResoluLe { get; private set; }
    public Guid? ResoluParId { get; private set; }
    public Guid? JournalAuditId { get; private set; }

    private JournalConflit()
    {
    }

    public JournalConflit(
        Guid etablissementId, string nomTable, Guid enregistrementId, Guid? appareilSource1Id,
        Guid? appareilSource2Id, string? donneesConflit, DateTime detecteLe)
    {
        if (string.IsNullOrWhiteSpace(nomTable))
            throw new DomainException("Le nom de la table est obligatoire.");
        if (enregistrementId == Guid.Empty)
            throw new DomainException("L'identifiant de l'enregistrement en conflit est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        NomTable = nomTable;
        EnregistrementId = enregistrementId;
        AppareilSource1Id = appareilSource1Id;
        AppareilSource2Id = appareilSource2Id;
        DonneesConflit = donneesConflit;
        Statut = StatutConflit.Detecte;
        DetecteLe = detecteLe;
        DateCreation = DateTime.UtcNow;
    }

    public void ChangerStatut(StatutConflit nouveauStatut, Guid? resoluPar, DateTime maintenant)
    {
        Statut = nouveauStatut;
        if (nouveauStatut is StatutConflit.Resolu or StatutConflit.Ignore)
        {
            ResoluLe = maintenant;
            ResoluParId = resoluPar;
        }
        MarquerModifie(maintenant);
    }
}
```

- [ ] **Step 3: Écrire l'interface de repository**

```csharp
using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IJournalConflitRepository
{
    Task<JournalConflit?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<JournalConflit>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(JournalConflit journalConflit);
}
```

- [ ] **Step 4: Écrire les tests**

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class JournalConflitTests
{
    [Fact]
    public void Constructeur_cree_un_conflit_detecte()
    {
        var appareil1 = Guid.NewGuid();
        var appareil2 = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();
        var detecteLe = DateTime.UtcNow;

        var conflit = new JournalConflit(Guid.NewGuid(), "eleve", enregistrementId, appareil1, appareil2, "{\"champ\":\"nom\"}", detecteLe);

        Assert.NotEqual(Guid.Empty, conflit.Id);
        Assert.Equal("eleve", conflit.NomTable);
        Assert.Equal(enregistrementId, conflit.EnregistrementId);
        Assert.Equal(appareil1, conflit.AppareilSource1Id);
        Assert.Equal(appareil2, conflit.AppareilSource2Id);
        Assert.Equal(StatutConflit.Detecte, conflit.Statut);
        Assert.Equal(detecteLe, conflit.DetecteLe);
        Assert.Null(conflit.ResoluLe);
        Assert.Null(conflit.ResoluParId);
        Assert.Null(conflit.JournalAuditId);
    }

    [Fact]
    public void Constructeur_accepte_appareils_sources_nuls()
    {
        var conflit = new JournalConflit(Guid.NewGuid(), "eleve", Guid.NewGuid(), null, null, null, DateTime.UtcNow);

        Assert.Null(conflit.AppareilSource1Id);
        Assert.Null(conflit.AppareilSource2Id);
    }

    [Fact]
    public void Constructeur_refuse_nom_table_vide()
    {
        Assert.Throws<DomainException>(() => new JournalConflit(Guid.NewGuid(), "", Guid.NewGuid(), null, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void Constructeur_refuse_enregistrement_id_vide()
    {
        Assert.Throws<DomainException>(() => new JournalConflit(Guid.NewGuid(), "eleve", Guid.Empty, null, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void ChangerStatut_vers_EnAnalyse_ne_renseigne_pas_resolu()
    {
        var conflit = new JournalConflit(Guid.NewGuid(), "eleve", Guid.NewGuid(), null, null, null, DateTime.UtcNow);

        conflit.ChangerStatut(StatutConflit.EnAnalyse, null, DateTime.UtcNow);

        Assert.Equal(StatutConflit.EnAnalyse, conflit.Statut);
        Assert.Null(conflit.ResoluLe);
        Assert.Null(conflit.ResoluParId);
    }

    [Fact]
    public void ChangerStatut_vers_Resolu_renseigne_resolu_le_et_resolu_par()
    {
        var conflit = new JournalConflit(Guid.NewGuid(), "eleve", Guid.NewGuid(), null, null, null, DateTime.UtcNow);
        var resoluPar = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;

        conflit.ChangerStatut(StatutConflit.Resolu, resoluPar, maintenant);

        Assert.Equal(StatutConflit.Resolu, conflit.Statut);
        Assert.Equal(maintenant, conflit.ResoluLe);
        Assert.Equal(resoluPar, conflit.ResoluParId);
    }

    [Fact]
    public void ChangerStatut_vers_Ignore_renseigne_aussi_resolu_le()
    {
        var conflit = new JournalConflit(Guid.NewGuid(), "eleve", Guid.NewGuid(), null, null, null, DateTime.UtcNow);
        var maintenant = DateTime.UtcNow;

        conflit.ChangerStatut(StatutConflit.Ignore, null, maintenant);

        Assert.Equal(StatutConflit.Ignore, conflit.Statut);
        Assert.Equal(maintenant, conflit.ResoluLe);
    }
}
```

- [ ] **Step 5: Run tests**

Run: `dotnet test backend/tests/GenieSoft.Domain.Tests`
Expected: PASS

- [ ] **Step 6: Commit**

```bash
git add backend/src/GenieSoft.Domain/Enums/StatutConflit.cs backend/src/GenieSoft.Domain/Entities/JournalConflit.cs backend/src/GenieSoft.Domain/Interfaces/IJournalConflitRepository.cs backend/tests/GenieSoft.Domain.Tests/Entities/JournalConflitTests.cs
git commit -m "feat(domain): add StatutConflit enum and JournalConflit entity"
```

---

## Task 4: Application — CreerAppareil, ObtenirAppareils

**Files:**
- Create: `backend/src/GenieSoft.Application/Appareils/Commands/CreerAppareil/CreerAppareilCommand.cs`
- Create: `backend/src/GenieSoft.Application/Appareils/Commands/CreerAppareil/CreerAppareilHandler.cs`
- Create: `backend/src/GenieSoft.Application/Appareils/Commands/CreerAppareil/CreerAppareilValidator.cs`
- Create: `backend/src/GenieSoft.Application/Appareils/Queries/ObtenirAppareils/ObtenirAppareilsQuery.cs`
- Create: `backend/src/GenieSoft.Application/Appareils/Queries/ObtenirAppareils/ObtenirAppareilsHandler.cs`
- Create: `backend/src/GenieSoft.Application/Appareils/Queries/ObtenirAppareils/AppareilDto.cs`
- Test: `backend/tests/GenieSoft.Application.Tests/Appareils/CreerAppareilHandlerTests.cs`

**Interfaces:**
- Consumes: `Appareil`, `IAppareilRepository` (Task 1).
- Produces: `CreerAppareilCommand(Guid EtablissementId, string NomAppareil, string TypeAppareil) : IRequest<Guid>` ; `ObtenirAppareilsQuery(Guid EtablissementId) : IRequest<IReadOnlyList<AppareilDto>>`.

- [ ] **Step 1: Écrire la commande**

```csharp
using MediatR;

namespace GenieSoft.Application.Appareils.Commands.CreerAppareil;

public sealed record CreerAppareilCommand(Guid EtablissementId, string NomAppareil, string TypeAppareil) : IRequest<Guid>;
```

```csharp
using FluentValidation;

namespace GenieSoft.Application.Appareils.Commands.CreerAppareil;

public sealed class CreerAppareilValidator : AbstractValidator<CreerAppareilCommand>
{
    public CreerAppareilValidator()
    {
        RuleFor(x => x.NomAppareil).NotEmpty().MaximumLength(150);
        RuleFor(x => x.TypeAppareil).NotEmpty().MaximumLength(50);
    }
}
```

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Appareils.Commands.CreerAppareil;

public sealed class CreerAppareilHandler : IRequestHandler<CreerAppareilCommand, Guid>
{
    private readonly IAppareilRepository _appareils;
    private readonly IUnitOfWork _uow;

    public CreerAppareilHandler(IAppareilRepository appareils, IUnitOfWork uow)
    {
        _appareils = appareils;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerAppareilCommand request, CancellationToken ct)
    {
        var appareil = new Appareil(request.EtablissementId, request.NomAppareil, request.TypeAppareil);

        _appareils.Ajouter(appareil);
        await _uow.EnregistrerAsync(ct);

        return appareil.Id;
    }
}
```

- [ ] **Step 2: Écrire la query**

```csharp
namespace GenieSoft.Application.Appareils.Queries.ObtenirAppareils;

public sealed record AppareilDto(Guid Id, string NomAppareil, string TypeAppareil, DateTime? DerniereSync);
```

```csharp
using MediatR;

namespace GenieSoft.Application.Appareils.Queries.ObtenirAppareils;

public sealed record ObtenirAppareilsQuery(Guid EtablissementId) : IRequest<IReadOnlyList<AppareilDto>>;
```

```csharp
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Appareils.Queries.ObtenirAppareils;

public sealed class ObtenirAppareilsHandler : IRequestHandler<ObtenirAppareilsQuery, IReadOnlyList<AppareilDto>>
{
    private readonly IAppareilRepository _appareils;

    public ObtenirAppareilsHandler(IAppareilRepository appareils) => _appareils = appareils;

    public async Task<IReadOnlyList<AppareilDto>> Handle(ObtenirAppareilsQuery request, CancellationToken ct)
    {
        var appareils = await _appareils.ObtenirTousAsync(request.EtablissementId, ct);
        return appareils.Select(a => new AppareilDto(a.Id, a.NomAppareil, a.TypeAppareil, a.DerniereSync)).ToList();
    }
}
```

- [ ] **Step 3: Écrire les tests**

```csharp
using GenieSoft.Application.Appareils.Commands.CreerAppareil;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Appareils;

public class CreerAppareilHandlerTests
{
    [Fact]
    public async Task Handle_cree_et_persiste_un_appareil()
    {
        var repoMock = new Mock<IAppareilRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerAppareilHandler(repoMock.Object, uowMock.Object);
        var commande = new CreerAppareilCommand(Guid.NewGuid(), "Tablette Direction", "android");

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repoMock.Verify(r => r.Ajouter(It.Is<Domain.Entities.Appareil>(a => a.NomAppareil == "Tablette Direction" && a.Id == id)), Times.Once);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
```

- [ ] **Step 4: Run tests**

Run: `dotnet test backend/tests/GenieSoft.Application.Tests`
Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add backend/src/GenieSoft.Application/Appareils backend/tests/GenieSoft.Application.Tests/Appareils
git commit -m "feat(application): add CreerAppareil command and ObtenirAppareils query"
```

---

## Task 5: Application — CommencerSynchronisation, ObtenirJournauxSynchronisation

**Files:**
- Create: `backend/src/GenieSoft.Application/JournauxSynchronisation/Commands/CommencerSynchronisation/CommencerSynchronisationCommand.cs`
- Create: `backend/src/GenieSoft.Application/JournauxSynchronisation/Commands/CommencerSynchronisation/CommencerSynchronisationHandler.cs`
- Create: `backend/src/GenieSoft.Application/JournauxSynchronisation/Commands/CommencerSynchronisation/CommencerSynchronisationValidator.cs`
- Create: `backend/src/GenieSoft.Application/JournauxSynchronisation/Queries/ObtenirJournauxSynchronisation/ObtenirJournauxSynchronisationQuery.cs`
- Create: `backend/src/GenieSoft.Application/JournauxSynchronisation/Queries/ObtenirJournauxSynchronisation/ObtenirJournauxSynchronisationHandler.cs`
- Create: `backend/src/GenieSoft.Application/JournauxSynchronisation/Queries/ObtenirJournauxSynchronisation/JournalSynchronisationDto.cs`
- Test: `backend/tests/GenieSoft.Application.Tests/JournauxSynchronisation/CommencerSynchronisationHandlerTests.cs`

**Interfaces:**
- Consumes: `JournalSynchronisation`, `IJournalSynchronisationRepository` (Task 2) ; `IAppareilRepository` (Task 1, pour la vérification FK par appartenance à l'établissement).
- Produces: `CommencerSynchronisationCommand(Guid EtablissementId, Guid AppareilId) : IRequest<Guid>` ; `ObtenirJournauxSynchronisationQuery(Guid EtablissementId, Guid? AppareilId) : IRequest<IReadOnlyList<JournalSynchronisationDto>>`.

- [ ] **Step 1: Écrire la commande**

```csharp
using MediatR;

namespace GenieSoft.Application.JournauxSynchronisation.Commands.CommencerSynchronisation;

public sealed record CommencerSynchronisationCommand(Guid EtablissementId, Guid AppareilId) : IRequest<Guid>;
```

```csharp
using FluentValidation;

namespace GenieSoft.Application.JournauxSynchronisation.Commands.CommencerSynchronisation;

public sealed class CommencerSynchronisationValidator : AbstractValidator<CommencerSynchronisationCommand>
{
    public CommencerSynchronisationValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.AppareilId).NotEmpty();
    }
}
```

```csharp
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.JournauxSynchronisation.Commands.CommencerSynchronisation;

public sealed class CommencerSynchronisationHandler : IRequestHandler<CommencerSynchronisationCommand, Guid>
{
    private readonly IAppareilRepository _appareils;
    private readonly IJournalSynchronisationRepository _journaux;
    private readonly IUnitOfWork _uow;

    public CommencerSynchronisationHandler(IAppareilRepository appareils, IJournalSynchronisationRepository journaux, IUnitOfWork uow)
    {
        _appareils = appareils;
        _journaux = journaux;
        _uow = uow;
    }

    public async Task<Guid> Handle(CommencerSynchronisationCommand request, CancellationToken ct)
    {
        var appareil = await _appareils.ObtenirParIdAsync(request.AppareilId, request.EtablissementId, ct);
        if (appareil is null)
            throw new RessourceReferenceeIntrouvableException("appareil");

        var journal = new JournalSynchronisation(request.EtablissementId, request.AppareilId, DateTime.UtcNow);

        _journaux.Ajouter(journal);
        await _uow.EnregistrerAsync(ct);

        return journal.Id;
    }
}
```

- [ ] **Step 2: Écrire la query**

```csharp
using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.JournauxSynchronisation.Queries.ObtenirJournauxSynchronisation;

public sealed record JournalSynchronisationDto(
    Guid Id, Guid AppareilId, DateTime DebutSync, DateTime? FinSync,
    int? EnregistrementsPousses, int? EnregistrementsTires, StatutSynchronisation Statut);
```

```csharp
using MediatR;

namespace GenieSoft.Application.JournauxSynchronisation.Queries.ObtenirJournauxSynchronisation;

public sealed record ObtenirJournauxSynchronisationQuery(Guid EtablissementId, Guid? AppareilId) : IRequest<IReadOnlyList<JournalSynchronisationDto>>;
```

```csharp
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.JournauxSynchronisation.Queries.ObtenirJournauxSynchronisation;

public sealed class ObtenirJournauxSynchronisationHandler : IRequestHandler<ObtenirJournauxSynchronisationQuery, IReadOnlyList<JournalSynchronisationDto>>
{
    private readonly IJournalSynchronisationRepository _journaux;

    public ObtenirJournauxSynchronisationHandler(IJournalSynchronisationRepository journaux) => _journaux = journaux;

    public async Task<IReadOnlyList<JournalSynchronisationDto>> Handle(ObtenirJournauxSynchronisationQuery request, CancellationToken ct)
    {
        var journaux = await _journaux.ObtenirTousAsync(request.EtablissementId, ct);

        return journaux
            .Where(j => !request.AppareilId.HasValue || j.AppareilId == request.AppareilId)
            .Select(j => new JournalSynchronisationDto(
                j.Id, j.AppareilId, j.DebutSync, j.FinSync, j.EnregistrementsPousses, j.EnregistrementsTires, j.Statut))
            .ToList();
    }
}
```

- [ ] **Step 3: Écrire les tests**

```csharp
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.JournauxSynchronisation.Commands.CommencerSynchronisation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.JournauxSynchronisation;

public class CommencerSynchronisationHandlerTests
{
    [Fact]
    public async Task Handle_cree_un_journal_en_cours_pour_lappareil()
    {
        var etablissementId = Guid.NewGuid();
        var appareil = new Appareil(etablissementId, "Tablette", "android");
        var appareils = new Mock<IAppareilRepository>();
        var journaux = new Mock<IJournalSynchronisationRepository>();
        var uow = new Mock<IUnitOfWork>();
        appareils.Setup(a => a.ObtenirParIdAsync(appareil.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil);

        var handler = new CommencerSynchronisationHandler(appareils.Object, journaux.Object, uow.Object);
        var commande = new CommencerSynchronisationCommand(etablissementId, appareil.Id);

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        journaux.Verify(j => j.Ajouter(It.Is<JournalSynchronisation>(x => x.AppareilId == appareil.Id && x.Id == id)), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_appareil_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var appareils = new Mock<IAppareilRepository>();
        var journaux = new Mock<IJournalSynchronisationRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CommencerSynchronisationHandler(appareils.Object, journaux.Object, uow.Object);
        var commande = new CommencerSynchronisationCommand(etablissementId, Guid.NewGuid());

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
```

- [ ] **Step 4: Run tests**

Run: `dotnet test backend/tests/GenieSoft.Application.Tests`
Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add backend/src/GenieSoft.Application/JournauxSynchronisation/Commands/CommencerSynchronisation backend/src/GenieSoft.Application/JournauxSynchronisation/Queries backend/tests/GenieSoft.Application.Tests/JournauxSynchronisation
git commit -m "feat(application): add CommencerSynchronisation command and ObtenirJournauxSynchronisation query"
```

---

## Task 6: Application — TerminerSynchronisation, EchouerSynchronisation

**Files:**
- Create: `backend/src/GenieSoft.Application/JournauxSynchronisation/Commands/TerminerSynchronisation/TerminerSynchronisationCommand.cs`
- Create: `backend/src/GenieSoft.Application/JournauxSynchronisation/Commands/TerminerSynchronisation/TerminerSynchronisationHandler.cs`
- Create: `backend/src/GenieSoft.Application/JournauxSynchronisation/Commands/TerminerSynchronisation/TerminerSynchronisationValidator.cs`
- Create: `backend/src/GenieSoft.Application/JournauxSynchronisation/Commands/EchouerSynchronisation/EchouerSynchronisationCommand.cs`
- Create: `backend/src/GenieSoft.Application/JournauxSynchronisation/Commands/EchouerSynchronisation/EchouerSynchronisationHandler.cs`
- Create: `backend/src/GenieSoft.Application/JournauxSynchronisation/Commands/EchouerSynchronisation/EchouerSynchronisationValidator.cs`
- Test: `backend/tests/GenieSoft.Application.Tests/JournauxSynchronisation/TerminerSynchronisationHandlerTests.cs`
- Test: `backend/tests/GenieSoft.Application.Tests/JournauxSynchronisation/EchouerSynchronisationHandlerTests.cs`

**Interfaces:**
- Consumes: `IJournalSynchronisationRepository` (Task 2), `IAppareilRepository` (Task 1).
- Produces: `TerminerSynchronisationCommand(Guid EtablissementId, Guid JournalSynchronisationId, int EnregistrementsPousses, int EnregistrementsTires) : IRequest<Unit>` ; `EchouerSynchronisationCommand(Guid EtablissementId, Guid JournalSynchronisationId) : IRequest<Unit>`.

- [ ] **Step 1: Écrire TerminerSynchronisation**

Note globale contraignante 3 : `TerminerSynchronisation` met aussi à jour `Appareil.DerniereSync`, dans la même transaction. Note 2 : recherche défensive de l'appareil (skip silencieux si introuvable — ne doit pas bloquer la clôture du journal, qui est l'action principale).

```csharp
using MediatR;

namespace GenieSoft.Application.JournauxSynchronisation.Commands.TerminerSynchronisation;

public sealed record TerminerSynchronisationCommand(
    Guid EtablissementId, Guid JournalSynchronisationId, int EnregistrementsPousses, int EnregistrementsTires) : IRequest<Unit>;
```

```csharp
using FluentValidation;

namespace GenieSoft.Application.JournauxSynchronisation.Commands.TerminerSynchronisation;

public sealed class TerminerSynchronisationValidator : AbstractValidator<TerminerSynchronisationCommand>
{
    public TerminerSynchronisationValidator()
    {
        RuleFor(x => x.JournalSynchronisationId).NotEmpty();
        RuleFor(x => x.EnregistrementsPousses).GreaterThanOrEqualTo(0);
        RuleFor(x => x.EnregistrementsTires).GreaterThanOrEqualTo(0);
    }
}
```

```csharp
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.JournauxSynchronisation.Commands.TerminerSynchronisation;

public sealed class TerminerSynchronisationHandler : IRequestHandler<TerminerSynchronisationCommand, Unit>
{
    private readonly IJournalSynchronisationRepository _journaux;
    private readonly IAppareilRepository _appareils;
    private readonly IUnitOfWork _uow;

    public TerminerSynchronisationHandler(IJournalSynchronisationRepository journaux, IAppareilRepository appareils, IUnitOfWork uow)
    {
        _journaux = journaux;
        _appareils = appareils;
        _uow = uow;
    }

    public async Task<Unit> Handle(TerminerSynchronisationCommand request, CancellationToken ct)
    {
        var journal = await _journaux.ObtenirParIdAsync(request.JournalSynchronisationId, request.EtablissementId, ct);
        if (journal is null)
            throw new RessourceReferenceeIntrouvableException("journal de synchronisation");

        var maintenant = DateTime.UtcNow;
        journal.Terminer(request.EnregistrementsPousses, request.EnregistrementsTires, maintenant, maintenant);

        var appareil = await _appareils.ObtenirParIdAsync(journal.AppareilId, request.EtablissementId, ct);
        appareil?.MarquerSynchronise(maintenant, maintenant);

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
```

- [ ] **Step 2: Écrire EchouerSynchronisation**

```csharp
using MediatR;

namespace GenieSoft.Application.JournauxSynchronisation.Commands.EchouerSynchronisation;

public sealed record EchouerSynchronisationCommand(Guid EtablissementId, Guid JournalSynchronisationId) : IRequest<Unit>;
```

```csharp
using FluentValidation;

namespace GenieSoft.Application.JournauxSynchronisation.Commands.EchouerSynchronisation;

public sealed class EchouerSynchronisationValidator : AbstractValidator<EchouerSynchronisationCommand>
{
    public EchouerSynchronisationValidator()
    {
        RuleFor(x => x.JournalSynchronisationId).NotEmpty();
    }
}
```

```csharp
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.JournauxSynchronisation.Commands.EchouerSynchronisation;

public sealed class EchouerSynchronisationHandler : IRequestHandler<EchouerSynchronisationCommand, Unit>
{
    private readonly IJournalSynchronisationRepository _journaux;
    private readonly IUnitOfWork _uow;

    public EchouerSynchronisationHandler(IJournalSynchronisationRepository journaux, IUnitOfWork uow)
    {
        _journaux = journaux;
        _uow = uow;
    }

    public async Task<Unit> Handle(EchouerSynchronisationCommand request, CancellationToken ct)
    {
        var journal = await _journaux.ObtenirParIdAsync(request.JournalSynchronisationId, request.EtablissementId, ct);
        if (journal is null)
            throw new RessourceReferenceeIntrouvableException("journal de synchronisation");

        var maintenant = DateTime.UtcNow;
        journal.Echouer(maintenant, maintenant);

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
```

- [ ] **Step 3: Écrire les tests**

```csharp
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.JournauxSynchronisation.Commands.TerminerSynchronisation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.JournauxSynchronisation;

public class TerminerSynchronisationHandlerTests
{
    private readonly Guid _etablissementId = Guid.NewGuid();

    private (Mock<IJournalSynchronisationRepository> journaux, Mock<IAppareilRepository> appareils, Mock<IUnitOfWork> uow,
        TerminerSynchronisationHandler handler, JournalSynchronisation journal, Appareil appareil) CreerHandler()
    {
        var appareil = new Appareil(_etablissementId, "Tablette", "android");
        var journal = new JournalSynchronisation(_etablissementId, appareil.Id, DateTime.UtcNow);
        var journaux = new Mock<IJournalSynchronisationRepository>();
        var appareils = new Mock<IAppareilRepository>();
        var uow = new Mock<IUnitOfWork>();
        journaux.Setup(j => j.ObtenirParIdAsync(journal.Id, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(journal);
        appareils.Setup(a => a.ObtenirParIdAsync(appareil.Id, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil);

        var handler = new TerminerSynchronisationHandler(journaux.Object, appareils.Object, uow.Object);
        return (journaux, appareils, uow, handler, journal, appareil);
    }

    [Fact]
    public async Task Handle_termine_le_journal_et_met_a_jour_lappareil()
    {
        var (_, _, uow, handler, journal, appareil) = CreerHandler();
        var commande = new TerminerSynchronisationCommand(_etablissementId, journal.Id, 10, 5);

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(StatutSynchronisation.Terminee, journal.Statut);
        Assert.Equal(10, journal.EnregistrementsPousses);
        Assert.NotNull(appareil.DerniereSync);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_journal_introuvable()
    {
        var (journaux, appareils, uow, _, _, _) = CreerHandler();
        var handler = new TerminerSynchronisationHandler(journaux.Object, appareils.Object, uow.Object);
        var commande = new TerminerSynchronisationCommand(_etablissementId, Guid.NewGuid(), 1, 1);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_journal_deja_termine()
    {
        var (_, _, _, handler, journal, _) = CreerHandler();
        journal.Terminer(1, 1, DateTime.UtcNow, DateTime.UtcNow);
        var commande = new TerminerSynchronisationCommand(_etablissementId, journal.Id, 2, 2);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
```

```csharp
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.JournauxSynchronisation.Commands.EchouerSynchronisation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.JournauxSynchronisation;

public class EchouerSynchronisationHandlerTests
{
    [Fact]
    public async Task Handle_marque_le_journal_en_echec()
    {
        var etablissementId = Guid.NewGuid();
        var journal = new JournalSynchronisation(etablissementId, Guid.NewGuid(), DateTime.UtcNow);
        var journaux = new Mock<IJournalSynchronisationRepository>();
        var uow = new Mock<IUnitOfWork>();
        journaux.Setup(j => j.ObtenirParIdAsync(journal.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(journal);

        var handler = new EchouerSynchronisationHandler(journaux.Object, uow.Object);
        var commande = new EchouerSynchronisationCommand(etablissementId, journal.Id);

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(StatutSynchronisation.Echouee, journal.Statut);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_journal_introuvable()
    {
        var journaux = new Mock<IJournalSynchronisationRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new EchouerSynchronisationHandler(journaux.Object, uow.Object);
        var commande = new EchouerSynchronisationCommand(Guid.NewGuid(), Guid.NewGuid());

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
```

- [ ] **Step 4: Run tests**

Run: `dotnet test backend/tests/GenieSoft.Application.Tests`
Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add backend/src/GenieSoft.Application/JournauxSynchronisation/Commands/TerminerSynchronisation backend/src/GenieSoft.Application/JournauxSynchronisation/Commands/EchouerSynchronisation backend/tests/GenieSoft.Application.Tests/JournauxSynchronisation/TerminerSynchronisationHandlerTests.cs backend/tests/GenieSoft.Application.Tests/JournauxSynchronisation/EchouerSynchronisationHandlerTests.cs
git commit -m "feat(application): add TerminerSynchronisation and EchouerSynchronisation commands"
```

---

## Task 7: Application — CreerJournalConflit, ObtenirJournauxConflit

**Files:**
- Create: `backend/src/GenieSoft.Application/JournauxConflit/Commands/CreerJournalConflit/CreerJournalConflitCommand.cs`
- Create: `backend/src/GenieSoft.Application/JournauxConflit/Commands/CreerJournalConflit/CreerJournalConflitHandler.cs`
- Create: `backend/src/GenieSoft.Application/JournauxConflit/Commands/CreerJournalConflit/CreerJournalConflitValidator.cs`
- Create: `backend/src/GenieSoft.Application/JournauxConflit/Queries/ObtenirJournauxConflit/ObtenirJournauxConflitQuery.cs`
- Create: `backend/src/GenieSoft.Application/JournauxConflit/Queries/ObtenirJournauxConflit/ObtenirJournauxConflitHandler.cs`
- Create: `backend/src/GenieSoft.Application/JournauxConflit/Queries/ObtenirJournauxConflit/JournalConflitDto.cs`
- Test: `backend/tests/GenieSoft.Application.Tests/JournauxConflit/CreerJournalConflitHandlerTests.cs`

**Interfaces:**
- Consumes: `JournalConflit`, `IJournalConflitRepository` (Task 3) ; `IAppareilRepository` (Task 1, vérification FK optionnelle des deux appareils sources).
- Produces: `CreerJournalConflitCommand(Guid EtablissementId, string NomTable, Guid EnregistrementId, Guid? AppareilSource1Id, Guid? AppareilSource2Id, string? DonneesConflit) : IRequest<Guid>` ; `ObtenirJournauxConflitQuery(Guid EtablissementId, StatutConflit? Statut) : IRequest<IReadOnlyList<JournalConflitDto>>`.

- [ ] **Step 1: Écrire la commande**

Note globale contraignante 9 : `AppareilSource1Id`/`AppareilSource2Id` sont optionnels — vérifiés par appartenance à l'établissement seulement s'ils sont fournis.

```csharp
using MediatR;

namespace GenieSoft.Application.JournauxConflit.Commands.CreerJournalConflit;

public sealed record CreerJournalConflitCommand(
    Guid EtablissementId, string NomTable, Guid EnregistrementId, Guid? AppareilSource1Id, Guid? AppareilSource2Id, string? DonneesConflit) : IRequest<Guid>;
```

```csharp
using FluentValidation;

namespace GenieSoft.Application.JournauxConflit.Commands.CreerJournalConflit;

public sealed class CreerJournalConflitValidator : AbstractValidator<CreerJournalConflitCommand>
{
    public CreerJournalConflitValidator()
    {
        RuleFor(x => x.NomTable).NotEmpty().MaximumLength(100);
        RuleFor(x => x.EnregistrementId).NotEmpty();
    }
}
```

```csharp
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.JournauxConflit.Commands.CreerJournalConflit;

public sealed class CreerJournalConflitHandler : IRequestHandler<CreerJournalConflitCommand, Guid>
{
    private readonly IJournalConflitRepository _conflits;
    private readonly IAppareilRepository _appareils;
    private readonly IUnitOfWork _uow;

    public CreerJournalConflitHandler(IJournalConflitRepository conflits, IAppareilRepository appareils, IUnitOfWork uow)
    {
        _conflits = conflits;
        _appareils = appareils;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerJournalConflitCommand request, CancellationToken ct)
    {
        if (request.AppareilSource1Id.HasValue
            && await _appareils.ObtenirParIdAsync(request.AppareilSource1Id.Value, request.EtablissementId, ct) is null)
            throw new RessourceReferenceeIntrouvableException("appareil source 1");

        if (request.AppareilSource2Id.HasValue
            && await _appareils.ObtenirParIdAsync(request.AppareilSource2Id.Value, request.EtablissementId, ct) is null)
            throw new RessourceReferenceeIntrouvableException("appareil source 2");

        var conflit = new JournalConflit(
            request.EtablissementId, request.NomTable, request.EnregistrementId,
            request.AppareilSource1Id, request.AppareilSource2Id, request.DonneesConflit, DateTime.UtcNow);

        _conflits.Ajouter(conflit);
        await _uow.EnregistrerAsync(ct);

        return conflit.Id;
    }
}
```

- [ ] **Step 2: Écrire la query**

```csharp
using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.JournauxConflit.Queries.ObtenirJournauxConflit;

public sealed record JournalConflitDto(
    Guid Id, string NomTable, Guid EnregistrementId, Guid? AppareilSource1Id, Guid? AppareilSource2Id,
    string? DonneesConflit, StatutConflit Statut, DateTime DetecteLe, DateTime? ResoluLe, Guid? ResoluParId);
```

```csharp
using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.JournauxConflit.Queries.ObtenirJournauxConflit;

public sealed record ObtenirJournauxConflitQuery(Guid EtablissementId, StatutConflit? Statut) : IRequest<IReadOnlyList<JournalConflitDto>>;
```

```csharp
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.JournauxConflit.Queries.ObtenirJournauxConflit;

public sealed class ObtenirJournauxConflitHandler : IRequestHandler<ObtenirJournauxConflitQuery, IReadOnlyList<JournalConflitDto>>
{
    private readonly IJournalConflitRepository _conflits;

    public ObtenirJournauxConflitHandler(IJournalConflitRepository conflits) => _conflits = conflits;

    public async Task<IReadOnlyList<JournalConflitDto>> Handle(ObtenirJournauxConflitQuery request, CancellationToken ct)
    {
        var conflits = await _conflits.ObtenirTousAsync(request.EtablissementId, ct);

        return conflits
            .Where(c => !request.Statut.HasValue || c.Statut == request.Statut)
            .Select(c => new JournalConflitDto(
                c.Id, c.NomTable, c.EnregistrementId, c.AppareilSource1Id, c.AppareilSource2Id,
                c.DonneesConflit, c.Statut, c.DetecteLe, c.ResoluLe, c.ResoluParId))
            .ToList();
    }
}
```

- [ ] **Step 3: Écrire les tests**

```csharp
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.JournauxConflit.Commands.CreerJournalConflit;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.JournauxConflit;

public class CreerJournalConflitHandlerTests
{
    [Fact]
    public async Task Handle_cree_un_conflit_sans_appareils_sources()
    {
        var etablissementId = Guid.NewGuid();
        var conflits = new Mock<IJournalConflitRepository>();
        var appareils = new Mock<IAppareilRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerJournalConflitHandler(conflits.Object, appareils.Object, uow.Object);
        var commande = new CreerJournalConflitCommand(etablissementId, "eleve", Guid.NewGuid(), null, null, null);

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        conflits.Verify(c => c.Ajouter(It.Is<JournalConflit>(x => x.NomTable == "eleve" && x.Id == id)), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_cree_un_conflit_avec_deux_appareils_sources_valides()
    {
        var etablissementId = Guid.NewGuid();
        var appareil1 = new Appareil(etablissementId, "Tablette 1", "android");
        var appareil2 = new Appareil(etablissementId, "Tablette 2", "android");
        var conflits = new Mock<IJournalConflitRepository>();
        var appareils = new Mock<IAppareilRepository>();
        var uow = new Mock<IUnitOfWork>();
        appareils.Setup(a => a.ObtenirParIdAsync(appareil1.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil1);
        appareils.Setup(a => a.ObtenirParIdAsync(appareil2.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil2);
        var handler = new CreerJournalConflitHandler(conflits.Object, appareils.Object, uow.Object);
        var commande = new CreerJournalConflitCommand(etablissementId, "eleve", Guid.NewGuid(), appareil1.Id, appareil2.Id, "{}");

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
    }

    [Fact]
    public async Task Handle_refuse_si_appareil_source_1_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var conflits = new Mock<IJournalConflitRepository>();
        var appareils = new Mock<IAppareilRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerJournalConflitHandler(conflits.Object, appareils.Object, uow.Object);
        var commande = new CreerJournalConflitCommand(etablissementId, "eleve", Guid.NewGuid(), Guid.NewGuid(), null, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
```

- [ ] **Step 4: Run tests**

Run: `dotnet test backend/tests/GenieSoft.Application.Tests`
Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add backend/src/GenieSoft.Application/JournauxConflit/Commands/CreerJournalConflit backend/src/GenieSoft.Application/JournauxConflit/Queries backend/tests/GenieSoft.Application.Tests/JournauxConflit
git commit -m "feat(application): add CreerJournalConflit command and ObtenirJournauxConflit query"
```

---

## Task 8: Application — ChangerStatutJournalConflit

**Files:**
- Create: `backend/src/GenieSoft.Application/JournauxConflit/Commands/ChangerStatutJournalConflit/ChangerStatutJournalConflitCommand.cs`
- Create: `backend/src/GenieSoft.Application/JournauxConflit/Commands/ChangerStatutJournalConflit/ChangerStatutJournalConflitHandler.cs`
- Create: `backend/src/GenieSoft.Application/JournauxConflit/Commands/ChangerStatutJournalConflit/ChangerStatutJournalConflitValidator.cs`
- Test: `backend/tests/GenieSoft.Application.Tests/JournauxConflit/ChangerStatutJournalConflitHandlerTests.cs`

**Interfaces:**
- Consumes: `IJournalConflitRepository` (Task 3).
- Produces: `ChangerStatutJournalConflitCommand(Guid EtablissementId, Guid ConflitId, StatutConflit NouveauStatut, Guid? ResoluPar) : IRequest<Unit>`. C'est le dernier endpoint Application de la phase.

- [ ] **Step 1: Écrire la commande**

Note globale contraignante 6 : `ResoluPar` toujours issu du serveur (`ICurrentUserService.UtilisateurId`) — le contrôleur (Task 12) le fournit, jamais le corps de la requête client.

```csharp
using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.JournauxConflit.Commands.ChangerStatutJournalConflit;

public sealed record ChangerStatutJournalConflitCommand(Guid EtablissementId, Guid ConflitId, StatutConflit NouveauStatut, Guid? ResoluPar) : IRequest<Unit>;
```

```csharp
using FluentValidation;

namespace GenieSoft.Application.JournauxConflit.Commands.ChangerStatutJournalConflit;

public sealed class ChangerStatutJournalConflitValidator : AbstractValidator<ChangerStatutJournalConflitCommand>
{
    public ChangerStatutJournalConflitValidator()
    {
        RuleFor(x => x.ConflitId).NotEmpty();
    }
}
```

```csharp
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.JournauxConflit.Commands.ChangerStatutJournalConflit;

public sealed class ChangerStatutJournalConflitHandler : IRequestHandler<ChangerStatutJournalConflitCommand, Unit>
{
    private readonly IJournalConflitRepository _conflits;
    private readonly IUnitOfWork _uow;

    public ChangerStatutJournalConflitHandler(IJournalConflitRepository conflits, IUnitOfWork uow)
    {
        _conflits = conflits;
        _uow = uow;
    }

    public async Task<Unit> Handle(ChangerStatutJournalConflitCommand request, CancellationToken ct)
    {
        var conflit = await _conflits.ObtenirParIdAsync(request.ConflitId, request.EtablissementId, ct);
        if (conflit is null)
            throw new RessourceReferenceeIntrouvableException("journal de conflit");

        conflit.ChangerStatut(request.NouveauStatut, request.ResoluPar, DateTime.UtcNow);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
```

- [ ] **Step 2: Écrire les tests**

```csharp
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.JournauxConflit.Commands.ChangerStatutJournalConflit;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.JournauxConflit;

public class ChangerStatutJournalConflitHandlerTests
{
    [Fact]
    public async Task Handle_change_le_statut_vers_Resolu_et_renseigne_resolu_par()
    {
        var etablissementId = Guid.NewGuid();
        var conflit = new JournalConflit(etablissementId, "eleve", Guid.NewGuid(), null, null, null, DateTime.UtcNow);
        var conflits = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        conflits.Setup(c => c.ObtenirParIdAsync(conflit.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(conflit);
        var resoluPar = Guid.NewGuid();

        var handler = new ChangerStatutJournalConflitHandler(conflits.Object, uow.Object);
        var commande = new ChangerStatutJournalConflitCommand(etablissementId, conflit.Id, StatutConflit.Resolu, resoluPar);

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(StatutConflit.Resolu, conflit.Statut);
        Assert.Equal(resoluPar, conflit.ResoluParId);
        Assert.NotNull(conflit.ResoluLe);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_conflit_introuvable()
    {
        var conflits = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ChangerStatutJournalConflitHandler(conflits.Object, uow.Object);
        var commande = new ChangerStatutJournalConflitCommand(Guid.NewGuid(), Guid.NewGuid(), StatutConflit.EnAnalyse, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
```

- [ ] **Step 3: Run tests**

Run: `dotnet test backend/tests/GenieSoft.Application.Tests`
Expected: PASS

- [ ] **Step 4: Commit**

```bash
git add backend/src/GenieSoft.Application/JournauxConflit/Commands/ChangerStatutJournalConflit backend/tests/GenieSoft.Application.Tests/JournauxConflit/ChangerStatutJournalConflitHandlerTests.cs
git commit -m "feat(application): add ChangerStatutJournalConflit command"
```

---

## Task 9: Infrastructure — DbContext, EF configs, permissions

**Files:**
- Modify: `backend/src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs`
- Create: `backend/src/GenieSoft.Infrastructure/Persistence/Configurations/AppareilConfiguration.cs`
- Create: `backend/src/GenieSoft.Infrastructure/Persistence/Configurations/JournalSynchronisationConfiguration.cs`
- Create: `backend/src/GenieSoft.Infrastructure/Persistence/Configurations/JournalConflitConfiguration.cs`
- Modify: `backend/src/GenieSoft.Infrastructure/Persistence/Configurations/PermissionConfiguration.cs`
- Modify: `backend/src/GenieSoft.Infrastructure/Persistence/Configurations/RolePermissionConfiguration.cs`

**Interfaces:**
- Consumes: `Appareil`, `JournalSynchronisation`, `JournalConflit` (Tasks 1-3).
- Produces: 3 nouveaux `DbSet<>`, 3 configurations EF, 8 nouvelles permissions (index 101-108).

- [ ] **Step 1: Ajouter les 3 DbSet dans GenieSoftDbContext.cs**

Juste après `public DbSet<SyntheseFinanciereEleve> SynthesesFinancieresEleve => Set<SyntheseFinanciereEleve>();` (dernière ligne de DbSet avant `OnModelCreating`), ajouter :

```csharp
    public DbSet<Appareil> Appareils => Set<Appareil>();
    public DbSet<JournalSynchronisation> JournauxSynchronisation => Set<JournalSynchronisation>();
    public DbSet<JournalConflit> JournauxConflit => Set<JournalConflit>();
```

- [ ] **Step 2: Écrire AppareilConfiguration**

```csharp
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Infrastructure.Persistence.Configurations;

public sealed class AppareilConfiguration : IEntityTypeConfiguration<Appareil>
{
    public void Configure(EntityTypeBuilder<Appareil> builder)
    {
        builder.ToTable("appareil");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("appareil_id");
        builder.Property(a => a.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(a => a.NomAppareil).HasColumnName("nom_appareil").IsRequired().HasMaxLength(150);
        builder.Property(a => a.TypeAppareil).HasColumnName("type_appareil").IsRequired().HasMaxLength(50);
        builder.Property(a => a.DerniereSync).HasColumnName("derniere_sync");
        builder.Property(a => a.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(a => a.DateModification).HasColumnName("date_modification");

        builder.HasIndex(a => a.EtablissementId);

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(a => a.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
```

- [ ] **Step 3: Écrire JournalSynchronisationConfiguration**

Note globale contraignante 8 : cette table n'a pas de colonne `date_creation` dans le DBML — `builder.Ignore(j => j.DateCreation)`.

```csharp
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Infrastructure.Persistence.Configurations;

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

        builder.HasIndex(j => new { j.EtablissementId, j.AppareilId });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(j => j.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Appareil>().WithMany().HasForeignKey(j => j.AppareilId).OnDelete(DeleteBehavior.Restrict);
    }
}
```

- [ ] **Step 4: Écrire JournalConflitConfiguration**

Note globale contraignante 7 : `JournalAuditId` mappé en colonne simple, sans relation EF (aucune commande ne le renseigne dans cette phase). Note 9 : deux FK indépendantes vers `Appareil`, `DeleteBehavior.SetNull`.

```csharp
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Infrastructure.Persistence.Configurations;

public sealed class JournalConflitConfiguration : IEntityTypeConfiguration<JournalConflit>
{
    public void Configure(EntityTypeBuilder<JournalConflit> builder)
    {
        builder.ToTable("journal_conflit");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("conflit_id");
        builder.Property(c => c.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(c => c.NomTable).HasColumnName("nom_table").IsRequired().HasMaxLength(100);
        builder.Property(c => c.EnregistrementId).HasColumnName("enregistrement_id").IsRequired();
        builder.Property(c => c.AppareilSource1Id).HasColumnName("appareil_source_1");
        builder.Property(c => c.AppareilSource2Id).HasColumnName("appareil_source_2");
        builder.Property(c => c.DonneesConflit).HasColumnName("donnees_conflit").HasColumnType("jsonb");
        builder.Property(c => c.Statut).HasColumnName("statut").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(c => c.DetecteLe).HasColumnName("detecte_le").IsRequired();
        builder.Property(c => c.ResoluLe).HasColumnName("resolu_le");
        builder.Property(c => c.ResoluParId).HasColumnName("resolu_par");
        builder.Property(c => c.JournalAuditId).HasColumnName("journal_audit_id");
        builder.Ignore(c => c.DateCreation);
        builder.Property(c => c.DateModification).HasColumnName("date_modification");

        builder.HasIndex(c => new { c.EtablissementId, c.Statut });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(c => c.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Appareil>().WithMany().HasForeignKey(c => c.AppareilSource1Id).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Appareil>().WithMany().HasForeignKey(c => c.AppareilSource2Id).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(c => c.ResoluParId).OnDelete(DeleteBehavior.SetNull);
    }
}
```

- [ ] **Step 5: Ajouter les 8 permissions dans PermissionConfiguration.cs**

Ajouter ces 8 constantes après `IdBulletinConsulter` (index 100) :

```csharp
    public static readonly Guid IdAppareilConsulter = Guid.Parse("00000000-0000-0000-0003-000000000101");
    public static readonly Guid IdAppareilCreer = Guid.Parse("00000000-0000-0000-0003-000000000102");
    public static readonly Guid IdJournalSynchronisationConsulter = Guid.Parse("00000000-0000-0000-0003-000000000103");
    public static readonly Guid IdJournalSynchronisationCommencer = Guid.Parse("00000000-0000-0000-0003-000000000104");
    public static readonly Guid IdJournalSynchronisationTerminer = Guid.Parse("00000000-0000-0000-0003-000000000105");
    public static readonly Guid IdJournalConflitConsulter = Guid.Parse("00000000-0000-0000-0003-000000000106");
    public static readonly Guid IdJournalConflitCreer = Guid.Parse("00000000-0000-0000-0003-000000000107");
    public static readonly Guid IdJournalConflitChangerStatut = Guid.Parse("00000000-0000-0000-0003-000000000108");
```

Et ajouter ces 8 `Seed(...)` après `Seed(IdBulletinConsulter, "bulletin", "consulter")` dans le tableau passé à `HasData` (la parenthèse fermante `)` qui suivait auparavant `Seed(IdBulletinConsulter, ...)` se déplace maintenant à la fin de `Seed(IdJournalConflitChangerStatut, ...)`) :

```csharp
            Seed(IdAppareilConsulter, "appareil", "consulter"),
            Seed(IdAppareilCreer, "appareil", "creer"),
            Seed(IdJournalSynchronisationConsulter, "journal_synchronisation", "consulter"),
            Seed(IdJournalSynchronisationCommencer, "journal_synchronisation", "commencer"),
            Seed(IdJournalSynchronisationTerminer, "journal_synchronisation", "terminer"),
            Seed(IdJournalConflitConsulter, "journal_conflit", "consulter"),
            Seed(IdJournalConflitCreer, "journal_conflit", "creer"),
            Seed(IdJournalConflitChangerStatut, "journal_conflit", "changer_statut"));
```

- [ ] **Step 6: Étendre RolePermissionConfiguration.cs**

Ajouter ces 8 lignes à la fin du tableau `permissionIds` (juste avant le `};` qui le referme, après `PermissionConfiguration.IdBulletinConsulter`) :

```csharp
            PermissionConfiguration.IdAppareilConsulter,
            PermissionConfiguration.IdAppareilCreer,
            PermissionConfiguration.IdJournalSynchronisationConsulter,
            PermissionConfiguration.IdJournalSynchronisationCommencer,
            PermissionConfiguration.IdJournalSynchronisationTerminer,
            PermissionConfiguration.IdJournalConflitConsulter,
            PermissionConfiguration.IdJournalConflitCreer,
            PermissionConfiguration.IdJournalConflitChangerStatut
```

Le `Select((permissionId, index) => ...)` existant régénère automatiquement les GUID de `RolePermission` pour tout le tableau — aucune autre modification n'est nécessaire.

- [ ] **Step 7: Build**

Run: `dotnet build backend/GenieSoft.sln`
Expected: 0 Warnings, 0 Errors

- [ ] **Step 8: Commit**

```bash
git add backend/src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs backend/src/GenieSoft.Infrastructure/Persistence/Configurations/AppareilConfiguration.cs backend/src/GenieSoft.Infrastructure/Persistence/Configurations/JournalSynchronisationConfiguration.cs backend/src/GenieSoft.Infrastructure/Persistence/Configurations/JournalConflitConfiguration.cs backend/src/GenieSoft.Infrastructure/Persistence/Configurations/PermissionConfiguration.cs backend/src/GenieSoft.Infrastructure/Persistence/Configurations/RolePermissionConfiguration.cs
git commit -m "feat(infrastructure): add DbContext sets, EF configurations, and 8 RBAC permissions for Synchronisation"
```

---

## Task 10: Infrastructure — repositories, DI et tests représentatifs

**Files:**
- Create: `backend/src/GenieSoft.Infrastructure/Persistence/Repositories/EfAppareilRepository.cs`
- Create: `backend/src/GenieSoft.Infrastructure/Persistence/Repositories/EfJournalSynchronisationRepository.cs`
- Create: `backend/src/GenieSoft.Infrastructure/Persistence/Repositories/EfJournalConflitRepository.cs`
- Modify: `backend/src/GenieSoft.Infrastructure/DependencyInjection.cs`
- Test: `backend/tests/GenieSoft.Infrastructure.Tests/EfJournalSynchronisationRepositoryTests.cs`
- Test: `backend/tests/GenieSoft.Infrastructure.Tests/EfJournalConflitRepositoryTests.cs`

**Interfaces:**
- Consumes: `IAppareilRepository`, `IJournalSynchronisationRepository`, `IJournalConflitRepository` (Tasks 1-3).
- Produces: 3 implémentations EF + leur enregistrement DI.

- [ ] **Step 1: Écrire les 3 repositories**

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfAppareilRepository : IAppareilRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfAppareilRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Appareil?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Appareils.SingleOrDefaultAsync(a => a.Id == id && a.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Appareil>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Appareils.Where(a => a.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Appareil appareil) => _contexte.Appareils.Add(appareil);
}
```

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfJournalSynchronisationRepository : IJournalSynchronisationRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfJournalSynchronisationRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<JournalSynchronisation?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.JournauxSynchronisation.SingleOrDefaultAsync(j => j.Id == id && j.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<JournalSynchronisation>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.JournauxSynchronisation.Where(j => j.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(JournalSynchronisation journalSynchronisation) => _contexte.JournauxSynchronisation.Add(journalSynchronisation);
}
```

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfJournalConflitRepository : IJournalConflitRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfJournalConflitRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<JournalConflit?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.JournauxConflit.SingleOrDefaultAsync(c => c.Id == id && c.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<JournalConflit>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.JournauxConflit.Where(c => c.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(JournalConflit journalConflit) => _contexte.JournauxConflit.Add(journalConflit);
}
```

- [ ] **Step 2: Enregistrer les 3 repositories dans DependencyInjection.cs**

Ajouter, juste après `services.AddScoped<ISyntheseBulletinRepository, EfSyntheseBulletinRepository>();` :

```csharp
        services.AddScoped<IAppareilRepository, EfAppareilRepository>();
        services.AddScoped<IJournalSynchronisationRepository, EfJournalSynchronisationRepository>();
        services.AddScoped<IJournalConflitRepository, EfJournalConflitRepository>();
```

- [ ] **Step 3: Écrire les tests représentatifs (Testcontainers)**

Le premier confirme que l'effet de bord `TerminerSynchronisation → Appareil.DerniereSync` persiste réellement en base (pas seulement en mémoire, comme déjà vérifié par les tests unitaires mockés). Le second confirme que `DeleteBehavior.SetNull` sur `AppareilSource1Id`/`AppareilSource2Id` fonctionne réellement au niveau base de données (pas juste une convention EF non vérifiée).

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfJournalSynchronisationRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfJournalSynchronisationRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<(Guid etablissementId, Guid appareilId)> CreerDependancesAsync()
    {
        await using var contexte = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        var appareil = new Appareil(etablissement.Id, "Tablette Direction", "android");

        contexte.Etablissements.Add(etablissement);
        contexte.Appareils.Add(appareil);
        await contexte.SaveChangesAsync();

        return (etablissement.Id, appareil.Id);
    }

    [Fact]
    public async Task Terminer_met_a_jour_lappareil_et_persiste_apres_relecture_depuis_un_nouveau_contexte()
    {
        var (etablissementId, appareilId) = await CreerDependancesAsync();
        Guid journalId;

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfJournalSynchronisationRepository(contexte);
            var journal = new JournalSynchronisation(etablissementId, appareilId, DateTime.UtcNow);
            journalId = journal.Id;
            depot.Ajouter(journal);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var journal = await contexte.JournauxSynchronisation.SingleAsync(j => j.Id == journalId);
            var appareil = await contexte.Appareils.SingleAsync(a => a.Id == appareilId);
            var maintenant = DateTime.UtcNow;
            journal.Terminer(10, 5, maintenant, maintenant);
            appareil.MarquerSynchronise(maintenant, maintenant);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var journal = await contexte.JournauxSynchronisation.SingleAsync(j => j.Id == journalId);
            var appareil = await contexte.Appareils.SingleAsync(a => a.Id == appareilId);
            Assert.Equal(StatutSynchronisation.Terminee, journal.Statut);
            Assert.Equal(10, journal.EnregistrementsPousses);
            Assert.NotNull(appareil.DerniereSync);
        }
    }
}
```

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfJournalConflitRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfJournalConflitRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task ChangerStatut_vers_Resolu_persiste_resolu_le_et_resolu_par_apres_relecture()
    {
        Guid etablissementId;
        Guid conflitId;
        var resoluPar = Guid.NewGuid();

        await using (var contexte = _fixture.CreerContexte())
        {
            var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
            contexte.Etablissements.Add(etablissement);
            await contexte.SaveChangesAsync();
            etablissementId = etablissement.Id;

            var depot = new EfJournalConflitRepository(contexte);
            var conflit = new JournalConflit(etablissementId, "eleve", Guid.NewGuid(), null, null, "{\"champ\":\"nom\"}", DateTime.UtcNow);
            conflitId = conflit.Id;
            depot.Ajouter(conflit);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var conflit = await contexte.JournauxConflit.SingleAsync(c => c.Id == conflitId);
            conflit.ChangerStatut(StatutConflit.Resolu, resoluPar, DateTime.UtcNow);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var conflit = await contexte.JournauxConflit.SingleAsync(c => c.Id == conflitId);
            Assert.Equal(StatutConflit.Resolu, conflit.Statut);
            Assert.Equal(resoluPar, conflit.ResoluParId);
            Assert.NotNull(conflit.ResoluLe);
        }
    }

    [Fact]
    public async Task Supprimer_un_appareil_source_met_la_reference_a_null_grace_a_DeleteBehavior_SetNull()
    {
        Guid etablissementId;
        Guid appareilId;
        Guid conflitId;

        await using (var contexte = _fixture.CreerContexte())
        {
            var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test 2", Secteur.Public);
            var appareil = new Appareil(etablissement.Id, "Tablette perdue", "android");
            contexte.Etablissements.Add(etablissement);
            contexte.Appareils.Add(appareil);
            await contexte.SaveChangesAsync();
            etablissementId = etablissement.Id;
            appareilId = appareil.Id;

            var depot = new EfJournalConflitRepository(contexte);
            var conflit = new JournalConflit(etablissementId, "eleve", Guid.NewGuid(), appareilId, null, null, DateTime.UtcNow);
            conflitId = conflit.Id;
            depot.Ajouter(conflit);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var appareil = await contexte.Appareils.SingleAsync(a => a.Id == appareilId);
            contexte.Appareils.Remove(appareil);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var conflit = await contexte.JournauxConflit.SingleAsync(c => c.Id == conflitId);
            Assert.Null(conflit.AppareilSource1Id);
        }
    }
}
```

- [ ] **Step 4: Run tests**

Run: `dotnet test backend/GenieSoft.sln`
Expected: PASS (tous les tests, y compris `GenieSoft.Api.Tests` qui redevient vert — la lacune de DI ouverte depuis la Task 5 est comblée).

- [ ] **Step 5: Commit**

```bash
git add backend/src/GenieSoft.Infrastructure/Persistence/Repositories/EfAppareilRepository.cs backend/src/GenieSoft.Infrastructure/Persistence/Repositories/EfJournalSynchronisationRepository.cs backend/src/GenieSoft.Infrastructure/Persistence/Repositories/EfJournalConflitRepository.cs backend/src/GenieSoft.Infrastructure/DependencyInjection.cs backend/tests/GenieSoft.Infrastructure.Tests/EfJournalSynchronisationRepositoryTests.cs backend/tests/GenieSoft.Infrastructure.Tests/EfJournalConflitRepositoryTests.cs
git commit -m "feat(infrastructure): add EF repositories for Synchronisation, register in DI"
```

---

## Task 11: Infrastructure — migration EF

**Files:**
- Create: `backend/src/GenieSoft.Infrastructure/Persistence/Migrations/<timestamp>_Synchronisation.cs` (+ `.Designer.cs`)
- Modify: `backend/src/GenieSoft.Infrastructure/Persistence/Migrations/GenieSoftDbContextModelSnapshot.cs`

**Interfaces:**
- Consumes: le modèle EF complet des Tasks 9-10 (3 nouvelles tables, 3 DbSet, 8 nouvelles permissions, 8 lignes `role_permission`).

- [ ] **Step 1: Générer la migration**

Run (depuis `backend/src/GenieSoft.Infrastructure`) :

```bash
dotnet ef migrations add Synchronisation --startup-project ../GenieSoft.Api --context GenieSoftDbContext
```

Expected: un nouveau fichier `<timestamp>_Synchronisation.cs` contenant 3 `CreateTable` (`appareil`, `journal_synchronisation`, `journal_conflit`), les index, et 8 nouvelles lignes `permission`/`role_permission`. Vérifier que `journal_synchronisation` et `journal_conflit` n'ont PAS de colonne `date_creation` (conformément à la contrainte globale 8) alors qu'`appareil` en a une.

- [ ] **Step 2: Vérifier qu'aucun changement de modèle n'est en attente**

Run: `dotnet ef migrations has-pending-model-changes --startup-project ../GenieSoft.Api --context GenieSoftDbContext`
Expected: `No changes have been made to the model since the last migration.`

- [ ] **Step 3: Appliquer la migration à la base de développement**

Run: `dotnet ef database update --startup-project ../GenieSoft.Api --context GenieSoftDbContext`
Expected: succès, aucune erreur.

- [ ] **Step 4: Vérifier le résultat en base**

```sql
SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public';  -- attendu : 58 (55 + 3)
SELECT count(*) FROM permission;        -- attendu : 108 (100 + 8)
SELECT count(*) FROM role_permission;   -- attendu : 108 (100 + 8)
SELECT column_name FROM information_schema.columns WHERE table_name = 'journal_synchronisation' AND column_name = 'date_creation';  -- attendu : aucune ligne
SELECT column_name FROM information_schema.columns WHERE table_name = 'journal_conflit' AND column_name = 'date_creation';          -- attendu : aucune ligne
SELECT column_name FROM information_schema.columns WHERE table_name = 'appareil' AND column_name = 'date_creation';                 -- attendu : 1 ligne
```

- [ ] **Step 5: Run the full test suite**

Run: `dotnet test backend/GenieSoft.sln`
Expected: PASS (tous les tests, aucune régression)

- [ ] **Step 6: Commit**

```bash
git add backend/src/GenieSoft.Infrastructure/Persistence/Migrations
git commit -m "feat(infrastructure): add Synchronisation EF migration"
```

---

## Task 12: Api — 3 contrôleurs et tests e2e

**Files:**
- Create: `backend/src/GenieSoft.Api/Controllers/AppareilsController.cs`
- Create: `backend/src/GenieSoft.Api/Controllers/JournauxSynchronisationController.cs`
- Create: `backend/src/GenieSoft.Api/Controllers/JournauxConflitController.cs`
- Test: `backend/tests/GenieSoft.Api.Tests/SynchronisationControllerTests.cs`

**Interfaces:**
- Consumes: toutes les commandes/queries des Tasks 4-8. Convention e2e du projet : `GenieSoftApiFactory` + `[Collection("Api")]`, client authentifié via `ObtenirClientAuthentifieAsync(string suffixe)` (amorçage + login), aucun accès direct au `DbContext` depuis les tests Api.
- Mapping HTTP des exceptions (middleware existant, inchangé) : `DomainException` → 400, `ErreurValidationException` → 400, `RessourceReferenceeIntrouvableException` → 404.
- C'est la **dernière tâche du plan** (12/12).

- [ ] **Step 1: Écrire les 3 contrôleurs**

```csharp
using GenieSoft.Api.Authorization;
using GenieSoft.Application.Appareils.Commands.CreerAppareil;
using GenieSoft.Application.Appareils.Queries.ObtenirAppareils;
using GenieSoft.Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

[ApiController]
[Route("api/appareils")]
public sealed class AppareilsController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    public AppareilsController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    [HttpGet]
    [RequierPermission("appareil.consulter")]
    public async Task<ActionResult<IReadOnlyList<AppareilDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirAppareilsQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    [HttpPost]
    [RequierPermission("appareil.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerAppareilRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerAppareilCommand(_utilisateurCourant.EtablissementId!.Value, requete.NomAppareil, requete.TypeAppareil);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

public sealed record CreerAppareilRequeteApi(string NomAppareil, string TypeAppareil);
```

```csharp
using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.JournauxSynchronisation.Commands.CommencerSynchronisation;
using GenieSoft.Application.JournauxSynchronisation.Commands.EchouerSynchronisation;
using GenieSoft.Application.JournauxSynchronisation.Commands.TerminerSynchronisation;
using GenieSoft.Application.JournauxSynchronisation.Queries.ObtenirJournauxSynchronisation;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

[ApiController]
[Route("api/journaux-synchronisation")]
public sealed class JournauxSynchronisationController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    public JournauxSynchronisationController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    [HttpGet]
    [RequierPermission("journal_synchronisation.consulter")]
    public async Task<ActionResult<IReadOnlyList<JournalSynchronisationDto>>> ObtenirListe([FromQuery] Guid? appareilId, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirJournauxSynchronisationQuery(_utilisateurCourant.EtablissementId!.Value, appareilId), ct);
        return Ok(resultat);
    }

    [HttpPost("commencer")]
    [RequierPermission("journal_synchronisation.commencer")]
    public async Task<ActionResult<Guid>> Commencer(CommencerSynchronisationRequeteApi requete, CancellationToken ct)
    {
        var commande = new CommencerSynchronisationCommand(_utilisateurCourant.EtablissementId!.Value, requete.AppareilId);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    [HttpPost("{id:guid}/terminer")]
    [RequierPermission("journal_synchronisation.terminer")]
    public async Task<IActionResult> Terminer(Guid id, TerminerSynchronisationRequeteApi requete, CancellationToken ct)
    {
        var commande = new TerminerSynchronisationCommand(
            _utilisateurCourant.EtablissementId!.Value, id, requete.EnregistrementsPousses, requete.EnregistrementsTires);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/echouer")]
    [RequierPermission("journal_synchronisation.terminer")]
    public async Task<IActionResult> Echouer(Guid id, CancellationToken ct)
    {
        var commande = new EchouerSynchronisationCommand(_utilisateurCourant.EtablissementId!.Value, id);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

public sealed record CommencerSynchronisationRequeteApi(Guid AppareilId);
public sealed record TerminerSynchronisationRequeteApi(int EnregistrementsPousses, int EnregistrementsTires);
```

```csharp
using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.JournauxConflit.Commands.ChangerStatutJournalConflit;
using GenieSoft.Application.JournauxConflit.Commands.CreerJournalConflit;
using GenieSoft.Application.JournauxConflit.Queries.ObtenirJournauxConflit;
using GenieSoft.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

[ApiController]
[Route("api/journaux-conflit")]
public sealed class JournauxConflitController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    public JournauxConflitController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    [HttpGet]
    [RequierPermission("journal_conflit.consulter")]
    public async Task<ActionResult<IReadOnlyList<JournalConflitDto>>> ObtenirListe([FromQuery] StatutConflit? statut, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirJournauxConflitQuery(_utilisateurCourant.EtablissementId!.Value, statut), ct);
        return Ok(resultat);
    }

    [HttpPost]
    [RequierPermission("journal_conflit.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerJournalConflitRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerJournalConflitCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.NomTable, requete.EnregistrementId,
            requete.AppareilSource1Id, requete.AppareilSource2Id, requete.DonneesConflit);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    [HttpPost("{id:guid}/changer-statut")]
    [RequierPermission("journal_conflit.changer_statut")]
    public async Task<IActionResult> ChangerStatut(Guid id, ChangerStatutJournalConflitRequeteApi requete, CancellationToken ct)
    {
        var commande = new ChangerStatutJournalConflitCommand(
            _utilisateurCourant.EtablissementId!.Value, id, requete.NouveauStatut, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

public sealed record CreerJournalConflitRequeteApi(
    string NomTable, Guid EnregistrementId, Guid? AppareilSource1Id, Guid? AppareilSource2Id, string? DonneesConflit);
public sealed record ChangerStatutJournalConflitRequeteApi(StatutConflit NouveauStatut);
```

- [ ] **Step 2: Écrire les tests e2e**

```csharp
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Appareils.Queries.ObtenirAppareils;
using GenieSoft.Application.JournauxConflit.Queries.ObtenirJournauxConflit;
using GenieSoft.Application.JournauxSynchronisation.Queries.ObtenirJournauxSynchronisation;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class SynchronisationControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public SynchronisationControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

    private async Task<HttpClient> ObtenirClientAuthentifieAsync(string suffixe)
    {
        var client = _fabrique.CreateClient();

        var requeteAmorcage = new HttpRequestMessage(HttpMethod.Post, "/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(new AmorcerEtablissementCommand(
                "NE", $"École {suffixe}", Secteur.Public, $"admin.{suffixe}", "MotDePasseSolide123!", "Administrateur de Test"))
        };
        requeteAmorcage.Headers.Add("X-Cle-Amorcage", GenieSoftApiFactory.CleAmorcageDeTest);
        var reponseAmorcage = await client.SendAsync(requeteAmorcage);
        reponseAmorcage.EnsureSuccessStatusCode();
        var etablissement = await reponseAmorcage.Content.ReadFromJsonAsync<AmorcerEtablissementResult>();

        var reponseLogin = await client.PostAsJsonAsync("/api/auth/login",
            new AuthentifierUtilisateurCommand($"admin.{suffixe}", "MotDePasseSolide123!", etablissement!.EtablissementId));
        reponseLogin.EnsureSuccessStatusCode();
        var resultatLogin = await reponseLogin.Content.ReadFromJsonAsync<AuthentifierUtilisateurResult>();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", resultatLogin!.Token);
        return client;
    }

    private async Task<Guid> CreerAppareilAsync(HttpClient client, string suffixe)
    {
        var reponse = await client.PostAsJsonAsync("/api/appareils", new CreerAppareilRequeteApi($"Tablette {suffixe}", "android"));
        reponse.EnsureSuccessStatusCode();
        return await reponse.Content.ReadFromJsonAsync<Guid>();
    }

    [Fact]
    public async Task Terminer_une_synchronisation_met_a_jour_le_journal_et_la_derniere_sync_de_lappareil()
    {
        var client = await ObtenirClientAuthentifieAsync("sync-terminer");
        var appareilId = await CreerAppareilAsync(client, "sync-terminer");

        var reponseCommencer = await client.PostAsJsonAsync("/api/journaux-synchronisation/commencer", new CommencerSynchronisationRequeteApi(appareilId));
        reponseCommencer.EnsureSuccessStatusCode();
        var journalId = await reponseCommencer.Content.ReadFromJsonAsync<Guid>();

        var reponseTerminer = await client.PostAsJsonAsync(
            $"/api/journaux-synchronisation/{journalId}/terminer", new TerminerSynchronisationRequeteApi(12, 7));
        Assert.Equal(HttpStatusCode.NoContent, reponseTerminer.StatusCode);

        var journaux = await client.GetFromJsonAsync<List<JournalSynchronisationDto>>($"/api/journaux-synchronisation?appareilId={appareilId}");
        var journal = journaux!.Single(j => j.Id == journalId);
        Assert.Equal(StatutSynchronisation.Terminee, journal.Statut);
        Assert.Equal(12, journal.EnregistrementsPousses);
        Assert.Equal(7, journal.EnregistrementsTires);

        var appareils = await client.GetFromJsonAsync<List<AppareilDto>>("/api/appareils");
        var appareil = appareils!.Single(a => a.Id == appareilId);
        Assert.NotNull(appareil.DerniereSync);
    }

    [Fact]
    public async Task Echouer_une_synchronisation_ne_met_pas_a_jour_la_derniere_sync_de_lappareil()
    {
        var client = await ObtenirClientAuthentifieAsync("sync-echouer");
        var appareilId = await CreerAppareilAsync(client, "sync-echouer");

        var reponseCommencer = await client.PostAsJsonAsync("/api/journaux-synchronisation/commencer", new CommencerSynchronisationRequeteApi(appareilId));
        var journalId = await reponseCommencer.Content.ReadFromJsonAsync<Guid>();

        var reponseEchouer = await client.PostAsync($"/api/journaux-synchronisation/{journalId}/echouer", content: null);
        Assert.Equal(HttpStatusCode.NoContent, reponseEchouer.StatusCode);

        var journaux = await client.GetFromJsonAsync<List<JournalSynchronisationDto>>($"/api/journaux-synchronisation?appareilId={appareilId}");
        Assert.Equal(StatutSynchronisation.Echouee, journaux!.Single(j => j.Id == journalId).Statut);

        var appareils = await client.GetFromJsonAsync<List<AppareilDto>>("/api/appareils");
        Assert.Null(appareils!.Single(a => a.Id == appareilId).DerniereSync);
    }

    [Fact]
    public async Task Terminer_refuse_avec_400_une_synchronisation_deja_terminee()
    {
        var client = await ObtenirClientAuthentifieAsync("sync-double-terminer");
        var appareilId = await CreerAppareilAsync(client, "sync-double-terminer");
        var reponseCommencer = await client.PostAsJsonAsync("/api/journaux-synchronisation/commencer", new CommencerSynchronisationRequeteApi(appareilId));
        var journalId = await reponseCommencer.Content.ReadFromJsonAsync<Guid>();
        (await client.PostAsJsonAsync($"/api/journaux-synchronisation/{journalId}/terminer", new TerminerSynchronisationRequeteApi(1, 1))).EnsureSuccessStatusCode();

        var deuxiemeTerminer = await client.PostAsJsonAsync($"/api/journaux-synchronisation/{journalId}/terminer", new TerminerSynchronisationRequeteApi(2, 2));

        Assert.Equal(HttpStatusCode.BadRequest, deuxiemeTerminer.StatusCode);
    }

    [Fact]
    public async Task Creer_puis_changer_statut_dun_conflit_renseigne_resolu_par_et_resolu_le()
    {
        var client = await ObtenirClientAuthentifieAsync("conflit");
        var appareilId = await CreerAppareilAsync(client, "conflit");

        var reponseCreer = await client.PostAsJsonAsync("/api/journaux-conflit", new CreerJournalConflitRequeteApi(
            "eleve", Guid.NewGuid(), appareilId, null, "{\"champ\":\"nom\"}"));
        reponseCreer.EnsureSuccessStatusCode();
        var conflitId = await reponseCreer.Content.ReadFromJsonAsync<Guid>();

        var reponseChanger = await client.PostAsJsonAsync(
            $"/api/journaux-conflit/{conflitId}/changer-statut", new ChangerStatutJournalConflitRequeteApi(StatutConflit.Resolu));
        Assert.Equal(HttpStatusCode.NoContent, reponseChanger.StatusCode);

        var conflits = await client.GetFromJsonAsync<List<JournalConflitDto>>("/api/journaux-conflit?statut=Resolu");
        var conflit = conflits!.Single(c => c.Id == conflitId);
        Assert.Equal(StatutConflit.Resolu, conflit.Statut);
        Assert.NotNull(conflit.ResoluLe);
        Assert.NotNull(conflit.ResoluParId);
    }

    [Fact]
    public async Task Creer_conflit_refuse_avec_404_un_appareil_source_dun_autre_etablissement()
    {
        var clientProprietaire = await ObtenirClientAuthentifieAsync("conflit-proprietaire");
        var appareilProprietaire = await CreerAppareilAsync(clientProprietaire, "conflit-proprietaire");

        var clientAutre = await ObtenirClientAuthentifieAsync("conflit-autre");

        var reponse = await clientAutre.PostAsJsonAsync("/api/journaux-conflit", new CreerJournalConflitRequeteApi(
            "eleve", Guid.NewGuid(), appareilProprietaire, null, null));

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
    }
}
```

- [ ] **Step 3: Run the full test suite**

Run: `dotnet test backend/GenieSoft.sln`
Expected: PASS (tous les tests, y compris les 5 nouveaux e2e ci-dessus)

Run: `dotnet build backend/GenieSoft.sln`
Expected: 0 Warnings, 0 Errors

- [ ] **Step 4: Commit**

```bash
git add backend/src/GenieSoft.Api/Controllers/AppareilsController.cs backend/src/GenieSoft.Api/Controllers/JournauxSynchronisationController.cs backend/src/GenieSoft.Api/Controllers/JournauxConflitController.cs backend/tests/GenieSoft.Api.Tests/SynchronisationControllerTests.cs
git commit -m "feat(api): add controllers for Synchronisation phase with e2e coverage"
```

Toutes les tâches du plan sont terminées (12/12).
