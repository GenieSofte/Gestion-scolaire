# Lot 3c (reconstruction de l'écran Notes) — Plan d'implémentation

> **Pour les exécutants agentiques :** SOUS-SKILL REQUIS : utiliser superpowers:subagent-driven-development (recommandé) ou superpowers:executing-plans pour exécuter ce plan tâche par tâche. Les étapes utilisent la syntaxe case à cocher (`- [ ]`) pour le suivi.

**Objectif :** Reconstruire l'écran Notes (`NotesViewModel`/`NotesView.axaml`) pour qu'il fonctionne réellement sur des repositories locaux, en remplaçant sa structure figée (3 évaluations fixes par matière, ComboBox sans effet) par un flux réel : sélection classe/matière/période → liste des évaluations existantes → création d'évaluation → saisie de notes par élève.

**Architecture :** 4 nouvelles paires `Local<Entité>Repository`/`Service<Entité>Local` (Evaluation, Note, TypeEvaluation, PeriodeNotation), suivant exactement le patron des lots 3a/3b. Contrairement à ces lots, **aucun contrat `Client.Services` n'existe encore pour ce domaine** — ce plan le crée de zéro, en miroir des DTO serveur déjà stables. Le ViewModel et la vue sont reconstruits (pas un simple remplacement de service) pour refléter le vrai modèle (nombre arbitraire d'évaluations, sélection réelle).

**Tech Stack :** .NET 8 (`GenieSoft.Client.Data`, `.Data.Tests`, bare `dotnet`) / .NET 10 (`GenieSoft.Client`, `.Tests`, `~/.dotnet/dotnet`), EF Core + SQLite côté client, CommunityToolkit.Mvvm, Avalonia, xUnit.

**Spec :** `docs/superpowers/specs/2026-09-20-lot-3c-notes-evaluations-design.md`.

## Global Constraints

- **Nommage français partout** (classes, méthodes, propriétés, tests).
- **TDD** sur toute la couche repository (Tâches 1-3) ; le ViewModel (Tâche 4) est vérifié par le patron déjà établi (pas de nouveaux tests unitaires de ViewModel dans ce projet — convention confirmée aux lots 3a/3b) mais la Tâche 5 (vue) exige une vérification manuelle explicite de l'écran, contrairement aux lots précédents qui ne touchaient jamais l'AXAML.
- **Un commit par tâche.**
- **Aucun conteneur d'injection de dépendances** — le constructeur par défaut de `NotesViewModel` compose directement ses dépendances concrètes.
- **Écrans "Fiche" et "Emploi du temps" hors périmètre** — non concernés par ce lot, ne pas y toucher.
- **Onglet "Bulletins" de `NotesViewModel` hors périmètre de ce lot** — `ClasseBulletinLigne` et sa vue restent inchangés, aucune tâche ne les touche.
- **Contrat d'exceptions** : chaque site du nouveau `NotesViewModel` qui appelle un service local doit capturer `GenieSoft.Domain.Exceptions.DomainException` en plus des exceptions déjà prévues, même patron que les lots 3a/3b (le fichier étant entièrement nouveau/reconstruit, ce patron s'applique dès l'écriture, pas en correctif après coup).
- **Conversion d'énumération** : `StatutEvaluationApi` (nouveau, à créer) doit être déclarée avec exactement le même ordre que `GenieSoft.Domain.Enums.StatutEvaluation` (`Brouillon, Soumise, Validee`, vérifié directement dans le code avant d'écrire ce plan) — cast direct, jamais de table de correspondance.
- **`Utilisateur` et `Enseignant` sont des entités sans lien** (vérifié : aucune FK dans un sens ou l'autre) — le formulaire de création d'évaluation a son propre menu déroulant "Enseignant" peuplé via `ServiceEnseignantsLocal`, jamais déduit de `SessionUtilisateur`.
- **`GenieSoftLocalDbContext` a déjà tous les `DbSet<T>` nécessaires** (`Evaluations`, `Notes`, `TypesEvaluation`, `PeriodesNotation`) et toutes les entités sont déjà dans `EntitesSynchronisables` (fait par un lot antérieur du sous-projet 2) — aucune modification EF Core ni migration nécessaire dans ce lot.
- **Défaut d'environnement préexistant, sans rapport avec ce lot** : `PerformanceListeTests.LaPremiereMiseEnPageDeCinqCentsLignesEstRapide` (`GenieSoft.Client.Tests`) échoue de façon intermittente — à ignorer explicitement, ne jamais le confondre avec une régression.
- **Frontière de test entre projets** (héritée des lots 3a/3b) : les nouveaux `Service*Local` de `GenieSoft.Client/Services/` restent sans test unitaire dédié — seuls les `Local*Repository` et la preuve bout-en-bout sont testés.

---

### Task 1: Repositories locaux des entités de référence (TypeEvaluation, PeriodeNotation)

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalTypeEvaluationRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalPeriodeNotationRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ITypeEvaluationRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/IPeriodeNotationRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceTypesEvaluationLocal.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServicePeriodesNotationLocal.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalTypeEvaluationRepositoryTests.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalPeriodeNotationRepositoryTests.cs`

**Interfaces:**
- Consomme : `GenieSoft.Domain.Interfaces.ITypeEvaluationRepository`/`IPeriodeNotationRepository` (existants, vérifiés), `GenieSoft.Domain.Entities.TypeEvaluation`/`PeriodeNotation` (existants).
- Produit : `Client.Services.ITypeEvaluationRepository`/`IPeriodeNotationRepository` (nouveaux, ce lot n'a aucun chemin HTTP existant à mirroriser — ces deux interfaces sont créées ici pour la première fois). Consommés par les Tâches 2 et 4.

**Contexte** : `TypeEvaluation` est une entité hybride (système/établissement, `IEntiteHybrideEtablissement`) — `ObtenirTousAsync` prend un `Guid? etablissementId`, filtre `t.EtablissementId == null || t.EtablissementId == etablissementId` (vérifié dans `EfTypeEvaluationRepository.cs`, même patron que `StatutEnseignant`). `PeriodeNotation` est établissement simple (pas hybride), même patron que `Matiere`/`NiveauClasse`. Aucun des deux n'a d'écran de création dans ce lot — lecture seule côté client.

- [ ] **Step 1: Write the failing tests for both repositories**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalTypeEvaluationRepositoryTests.cs`:
```csharp
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalTypeEvaluationRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localtypeevaluation-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_les_types_systeme_et_ceux_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalTypeEvaluationRepository(contexte);
            repository.Ajouter(new TypeEvaluation("DEVOIR-TEST", "Devoir", systeme: true, etablissementId: null));
            repository.Ajouter(new TypeEvaluation("ORAL-TEST", "Oral", systeme: false, etablissementId));
            repository.Ajouter(new TypeEvaluation("AUTRE-TEST", "D'un autre établissement", systeme: false, Guid.NewGuid()));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var types = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            Assert.Equal(2, types.Count(t => t.Code is "DEVOIR-TEST" or "ORAL-TEST"));
            Assert.DoesNotContain(types, t => t.Code == "AUTRE-TEST");
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
```

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalPeriodeNotationRepositoryTests.cs`:
```csharp
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalPeriodeNotationRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localperiodenotation-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirToutesAsync_retourne_la_periode_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalPeriodeNotationRepository(contexte);
            var periode = new PeriodeNotation(etablissementId, Guid.NewGuid(), "Trimestre 1 Test", new DateTime(2025, 9, 1), new DateTime(2025, 12, 20));

            repository.Ajouter(periode);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var periodes = await repository.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(periodes);
            Assert.Equal("Trimestre 1 Test", periodes[0].Nom);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
```
Vérifier avant d'écrire le constructeur de `PeriodeNotation(etablissementId, anneeScolaireId, nom, dateDebut, dateFin)` contre le fichier réel `src/GenieSoft.Domain/Entities/PeriodeNotation.cs` — déjà vérifié une fois pendant la conception, mais reconfirmer avant d'écrire le test.

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "LocalTypeEvaluationRepositoryTests|LocalPeriodeNotationRepositoryTests"`
Expected: FAIL to compile — les deux classes n'existent pas encore.

- [ ] **Step 3: Implement the two repositories**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalTypeEvaluationRepository.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfTypeEvaluationRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalTypeEvaluationRepository : ITypeEvaluationRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalTypeEvaluationRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<TypeEvaluation?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.TypesEvaluation.SingleOrDefaultAsync(t => t.Id == id, ct);

    public async Task<IReadOnlyList<TypeEvaluation>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.TypesEvaluation.Where(t => t.EtablissementId == null || t.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(TypeEvaluation typeEvaluation) => _contexte.TypesEvaluation.Add(typeEvaluation);
}
```

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalPeriodeNotationRepository.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfPeriodeNotationRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalPeriodeNotationRepository : IPeriodeNotationRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalPeriodeNotationRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<PeriodeNotation?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.PeriodesNotation.SingleOrDefaultAsync(p => p.Id == id && p.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<PeriodeNotation>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.PeriodesNotation.Where(p => p.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(PeriodeNotation periodeNotation) => _contexte.PeriodesNotation.Add(periodeNotation);
}
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "LocalTypeEvaluationRepositoryTests|LocalPeriodeNotationRepositoryTests"`
Expected: PASS, 2/2.

- [ ] **Step 5: Create the two NEW `Client.Services` interfaces + DTOs, and their `Service*Local` implementations**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ITypeEvaluationRepository.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des types d'évaluation (ex. "Devoir", "Composition"), lecture seule — aucun écran ne crée de type d'évaluation dans ce lot.</summary>
public interface ITypeEvaluationRepository
{
    Task<IReadOnlyList<TypeEvaluationApiDto>> ObtenirTypesEvaluationAsync(CancellationToken ct);
}

public sealed record TypeEvaluationApiDto(Guid Id, string Code, string Libelle, bool Systeme);
```

Create `src/GenieSoft.Client/GenieSoft.Client/Services/IPeriodeNotationRepository.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des périodes de notation (trimestres/semestres), lecture seule — aucun écran ne crée de période dans ce lot.</summary>
public interface IPeriodeNotationRepository
{
    Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct);
}

public sealed record PeriodeNotationApiDto(Guid Id, Guid AnneeScolaireId, string Nom, DateTime DateDebut, DateTime DateFin, bool Cloturee, bool EnCours);
```

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceTypesEvaluationLocal.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'ITypeEvaluationRepository.</summary>
public sealed class ServiceTypesEvaluationLocal : ITypeEvaluationRepository
{
    public async Task<IReadOnlyList<TypeEvaluationApiDto>> ObtenirTypesEvaluationAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeEvaluationRepository(contexte);
        var types = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return types.Select(t => new TypeEvaluationApiDto(t.Id, t.Code, t.Libelle, t.Systeme)).ToList();
    }
}
```

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServicePeriodesNotationLocal.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IPeriodeNotationRepository.</summary>
public sealed class ServicePeriodesNotationLocal : IPeriodeNotationRepository
{
    public async Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeNotationRepository(contexte);
        var periodes = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return periodes.Select(p => new PeriodeNotationApiDto(p.Id, p.AnneeScolaireId, p.Nom, p.DateDebut, p.DateFin, p.Cloturee, p.EnCours)).ToList();
    }
}
```

- [ ] **Step 6: Run a compile check**

Run: `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client`
Expected: SUCCESS.

- [ ] **Step 7: Run full regression on the Data project**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: all pass.

- [ ] **Step 8: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/LocalTypeEvaluationRepository.cs src/GenieSoft.Client/GenieSoft.Client.Data/LocalPeriodeNotationRepository.cs src/GenieSoft.Client/GenieSoft.Client/Services/ITypeEvaluationRepository.cs src/GenieSoft.Client/GenieSoft.Client/Services/IPeriodeNotationRepository.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServiceTypesEvaluationLocal.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServicePeriodesNotationLocal.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalTypeEvaluationRepositoryTests.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalPeriodeNotationRepositoryTests.cs
git commit -m "feat(client): repositories locaux des données de référence Notes (TypeEvaluation, PeriodeNotation)"
```

---

### Task 2: Domaine Evaluation — repository local + nouveau contrat Client.Services

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalEvaluationRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/IEvaluationRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEvaluationsLocal.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalEvaluationRepositoryTests.cs`

**Interfaces:**
- Consomme : `GenieSoft.Domain.Interfaces.IEvaluationRepository` (existant), `GenieSoft.Domain.Entities.Evaluation` (existant), `Client.Services.ITypeEvaluationRepository`... non — `ServiceEvaluationsLocal` ne compose PAS `ServiceTypesEvaluationLocal` (le type est fourni par l'appelant via `CreerEvaluationApiRequest.TypeEvaluationId`, pas résolu ici).
- Produit : `Client.Services.IEvaluationRepository`/`EvaluationApiDto`/`CreerEvaluationApiRequest`/`StatutEvaluationApi` (nouveaux). Consommés par la Tâche 4 (`NotesViewModel`).

**Contexte** : `Evaluation` est établissement simple (pas hybride). Pas de méthode de modification/soumission/validation dans ce lot (`Evaluation.Soumettre`/`Valider` existent côté domaine mais restent hors périmètre — création uniquement).

- [ ] **Step 1: Write the failing test for `LocalEvaluationRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalEvaluationRepositoryTests.cs`:
```csharp
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalEvaluationRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localevaluation-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirToutesAsync_retourne_l_evaluation_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalEvaluationRepository(contexte);
            var evaluation = new Evaluation(
                etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                "Devoir surveillé n°1", new DateTime(2025, 10, 15), noteMaximale: 20m, coefficient: 2m);

            repository.Ajouter(evaluation);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var evaluations = await repository.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(evaluations);
            Assert.Equal("Devoir surveillé n°1", evaluations[0].Nom);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirParIdAsync_retourne_null_si_absent()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalEvaluationRepository(contexte);
            var evaluation = await repository.ObtenirParIdAsync(Guid.NewGuid(), Guid.NewGuid(), TestContext.Current.CancellationToken);
            Assert.Null(evaluation);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
```
Vérifié : `Evaluation(Guid etablissementId, Guid periodeId, Guid classeId, Guid matiereId, Guid enseignantId, Guid typeEvaluationId, string nom, DateTime dateEvaluation, decimal? noteMaximale = null, decimal? coefficient = null)` — ordre des paramètres correspondant exactement à ce que le test ci-dessus utilise (periodeId, classeId, matiereId, enseignantId, typeEvaluationId, dans cet ordre, tous des `Guid.NewGuid()` distincts pour ce test unitaire — l'ordre relatif entre eux n'a pas d'importance pour ce test, seul l'ordre positionnel dans l'appel du constructeur compte).

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalEvaluationRepositoryTests`
Expected: FAIL to compile.

- [ ] **Step 3: Implement `LocalEvaluationRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalEvaluationRepository.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfEvaluationRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalEvaluationRepository : IEvaluationRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalEvaluationRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Evaluation?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Evaluations.SingleOrDefaultAsync(e => e.Id == id && e.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Evaluation>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Evaluations.Where(e => e.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Evaluation evaluation) => _contexte.Evaluations.Add(evaluation);
}
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalEvaluationRepositoryTests`
Expected: PASS, 2/2.

- [ ] **Step 5: Create the new `Client.Services.IEvaluationRepository` contract and `ServiceEvaluationsLocal`**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/IEvaluationRepository.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Statut d'une évaluation. L'ordre DOIT rester identique à
/// GenieSoft.Domain.Enums.StatutEvaluation (vérifié : Brouillon, Soumise, Validee).</summary>
public enum StatutEvaluationApi
{
    Brouillon,
    Soumise,
    Validee,
}

/// <summary>Une évaluation telle que renvoyée par GET /api/evaluations (voir GenieSoft.Api.Controllers.EvaluationsController).</summary>
public sealed record EvaluationApiDto(
    Guid Id, Guid PeriodeId, Guid ClasseId, Guid MatiereId, Guid EnseignantId, Guid TypeEvaluationId,
    string Nom, DateTime DateEvaluation, decimal? NoteMaximale, decimal? Coefficient, StatutEvaluationApi Statut);

/// <summary>Corps de la requête de création d'une évaluation (voir CreerEvaluationRequeteApi côté serveur).</summary>
public sealed record CreerEvaluationApiRequest(
    Guid PeriodeId, Guid ClasseId, Guid MatiereId, Guid EnseignantId, Guid TypeEvaluationId,
    string Nom, DateTime DateEvaluation, decimal? NoteMaximale, decimal? Coefficient);

/// <summary>Abstraction des opérations sur les évaluations — création uniquement dans ce lot (pas de soumission/validation).</summary>
public interface IEvaluationRepository
{
    Task<IReadOnlyList<EvaluationApiDto>> ObtenirEvaluationsAsync(CancellationToken ct);
    Task<Guid> CreerEvaluationAsync(CreerEvaluationApiRequest requete, CancellationToken ct);
}
```

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEvaluationsLocal.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IEvaluationRepository.</summary>
public sealed class ServiceEvaluationsLocal : IEvaluationRepository
{
    public async Task<IReadOnlyList<EvaluationApiDto>> ObtenirEvaluationsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEvaluationRepository(contexte);
        var evaluations = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return evaluations.Select(e => new EvaluationApiDto(
            e.Id, e.PeriodeId, e.ClasseId, e.MatiereId, e.EnseignantId, e.TypeEvaluationId,
            e.Nom, e.DateEvaluation, e.NoteMaximale, e.Coefficient, (StatutEvaluationApi)e.Statut)).ToList();
    }

    public async Task<Guid> CreerEvaluationAsync(CreerEvaluationApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEvaluationRepository(contexte);
        var evaluation = new Evaluation(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.PeriodeId, requete.ClasseId, requete.MatiereId, requete.EnseignantId, requete.TypeEvaluationId,
            requete.Nom, requete.DateEvaluation, requete.NoteMaximale, requete.Coefficient);

        repository.Ajouter(evaluation);
        await contexte.SaveChangesAsync(ct);

        return evaluation.Id;
    }
}
```
`(StatutEvaluationApi)e.Statut` : cast direct, sûr (voir Contraintes globales). Ajouter `using GenieSoft.Domain.Enums;` si `Statut` (type `GenieSoft.Domain.Enums.StatutEvaluation`) n'est pas déjà résolu — vérifier les `using` déjà présents via `GenieSoft.Domain.Entities` (le type de la propriété est exposé mais pas forcément son enum, à vérifier lors de la compilation).

- [ ] **Step 6: Run a compile check**

Run: `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client`
Expected: SUCCESS.

- [ ] **Step 7: Run full regression on the Data project**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: all pass.

- [ ] **Step 8: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/LocalEvaluationRepository.cs src/GenieSoft.Client/GenieSoft.Client/Services/IEvaluationRepository.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEvaluationsLocal.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalEvaluationRepositoryTests.cs
git commit -m "feat(client): repository local et contrat Evaluation (création uniquement)"
```

---

### Task 3: Domaine Note — repository local + nouveau contrat Client.Services

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalNoteRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/INoteRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceNotesLocal.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalNoteRepositoryTests.cs`

**Interfaces:**
- Consomme : `GenieSoft.Domain.Interfaces.INoteRepository` (existant), `GenieSoft.Domain.Entities.Note` (existant, porte déjà `Modifier(decimal?, bool, Guid, DateTime)`).
- Produit : `Client.Services.INoteRepository`/`NoteApiDto`/`CreerNoteApiRequest`/`ModifierNoteApiRequest` (nouveaux). Consommés par la Tâche 4.

**Contexte** : `ObtenirNotesAsync` retourne **toutes** les notes de l'établissement (comme `GET api/notes` côté serveur, aucun filtre par évaluation n'existe côté Api) — le filtrage par `EvaluationId` se fera côté client dans `NotesViewModel` (Tâche 4), même patron que `PresencesViewModel` filtre déjà ses inscriptions localement aujourd'hui. `Note.Absent` existe mais reste hors périmètre de ce lot (toujours `false`).

- [ ] **Step 1: Write the failing tests for `LocalNoteRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalNoteRepositoryTests.cs`:
```csharp
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalNoteRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localnote-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirToutesAsync_retourne_la_note_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalNoteRepository(contexte);
            var note = new Note(etablissementId, Guid.NewGuid(), Guid.NewGuid(), valeur: 14.5m);

            repository.Ajouter(note);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var notes = await repository.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(notes);
            Assert.Equal(14.5m, notes[0].Valeur);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirParIdAsync_retourne_null_si_absent()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalNoteRepository(contexte);
            var note = await repository.ObtenirParIdAsync(Guid.NewGuid(), Guid.NewGuid(), TestContext.Current.CancellationToken);
            Assert.Null(note);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
```
Vérifié : `Note(Guid etablissementId, Guid evaluationId, Guid eleveId, decimal? valeur = null, bool absent = false, Guid? creePar = null)`.

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalNoteRepositoryTests`
Expected: FAIL to compile.

- [ ] **Step 3: Implement `LocalNoteRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalNoteRepository.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfNoteRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalNoteRepository : INoteRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalNoteRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Note?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Notes.SingleOrDefaultAsync(n => n.Id == id && n.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Note>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Notes.Where(n => n.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Note note) => _contexte.Notes.Add(note);
}
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalNoteRepositoryTests`
Expected: PASS, 2/2.

- [ ] **Step 5: Create the new `Client.Services.INoteRepository` contract and `ServiceNotesLocal`**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/INoteRepository.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

public sealed record NoteApiDto(Guid Id, Guid EvaluationId, Guid EleveId, decimal? Valeur, bool Absent);
public sealed record CreerNoteApiRequest(Guid EvaluationId, Guid EleveId, decimal? Valeur, bool Absent);
public sealed record ModifierNoteApiRequest(decimal? NouvelleValeur, bool Absent, string? Motif);

/// <summary>Abstraction des opérations sur les notes. ObtenirNotesAsync retourne toutes les notes de l'établissement — le filtrage par évaluation se fait côté appelant.</summary>
public interface INoteRepository
{
    Task<IReadOnlyList<NoteApiDto>> ObtenirNotesAsync(CancellationToken ct);
    Task<Guid> CreerNoteAsync(CreerNoteApiRequest requete, CancellationToken ct);
    Task ModifierNoteAsync(Guid id, ModifierNoteApiRequest requete, CancellationToken ct);
}
```

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceNotesLocal.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'INoteRepository.</summary>
public sealed class ServiceNotesLocal : INoteRepository
{
    public async Task<IReadOnlyList<NoteApiDto>> ObtenirNotesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalNoteRepository(contexte);
        var notes = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return notes.Select(n => new NoteApiDto(n.Id, n.EvaluationId, n.EleveId, n.Valeur, n.Absent)).ToList();
    }

    public async Task<Guid> CreerNoteAsync(CreerNoteApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalNoteRepository(contexte);
        var note = new Note(ConfigurationClient.Actuelle.EtablissementId, requete.EvaluationId, requete.EleveId, requete.Valeur, requete.Absent);

        repository.Ajouter(note);
        await contexte.SaveChangesAsync(ct);

        return note.Id;
    }

    public async Task ModifierNoteAsync(Guid id, ModifierNoteApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalNoteRepository(contexte);
        var note = await repository.ObtenirParIdAsync(id, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Note introuvable.");

        note.Modifier(requete.NouvelleValeur, requete.Absent, ConfigurationClient.Actuelle.EtablissementId, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
```
**Attention** : `Note.Modifier(decimal? nouvelleValeur, bool absent, Guid modifiePar, DateTime maintenant)` attend un `Guid modifiePar` (l'utilisateur qui modifie), pas un `EtablissementId`. Avant d'écrire ce fichier, vérifier `SessionUtilisateur.UtilisateurId` (`Guid?`) et l'utiliser à la place de `ConfigurationClient.Actuelle.EtablissementId` dans l'appel à `Modifier` — si `SessionUtilisateur.UtilisateurId` est `null` (session non ouverte), envisager `Guid.Empty` comme repli ou lever une `DomainException` explicite ; trancher au moment de l'implémentation selon ce que fait déjà `ServiceAuthentification`/`SessionUtilisateur` dans un cas similaire (aucun précédent exact trouvé pendant la conception — décision de l'implémenteur, documentée dans son rapport).

- [ ] **Step 6: Run a compile check**

Run: `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client`
Expected: SUCCESS.

- [ ] **Step 7: Run full regression on the Data project**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: all pass.

- [ ] **Step 8: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/LocalNoteRepository.cs src/GenieSoft.Client/GenieSoft.Client/Services/INoteRepository.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServiceNotesLocal.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalNoteRepositoryTests.cs
git commit -m "feat(client): repository local et contrat Note (création + modification)"
```

---

### Task 4: Reconstruire `NotesViewModel` (logique C#, onglet "Saisie des notes")

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Notes/NotesViewModel.cs`
- Delete: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Notes/NoteEleveLigne.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Notes/NoteSaisieLigne.cs`

**Interfaces:**
- Consomme : `ServiceClassesLocal`, `ServiceMatieresLocal`, `ServiceElevesLocal`, `ServiceInscriptionsLocal`, `ServiceEnseignantsLocal` (tous déjà locaux depuis les lots 3a/3b), `ServiceTypesEvaluationLocal`/`ServicePeriodesNotationLocal` (Tâche 1), `ServiceEvaluationsLocal` (Tâche 2), `ServiceNotesLocal` (Tâche 3).
- Produit : le nouveau `NotesViewModel` (onglet "Saisie des notes" entièrement reconstruit), `NoteSaisieLigne` (nouveau type de ligne). L'onglet "Bulletins" (`LignesBulletins`, `ClasseBulletinLigne`, `ConstruireLignesBulletins`) **reste inchangé, ne pas y toucher**.

**Contexte** : `ClasseBulletinLigne.cs` n'est PAS supprimé — seul `NoteEleveLigne.cs` (propre à l'ancien tableau à 3 colonnes fixes) est remplacé par `NoteSaisieLigne.cs` (une note unique par ligne, propre à une évaluation choisie). Pas de test unitaire de ViewModel dans ce projet (convention déjà établie) — cette tâche est vérifiée par compilation + exécution manuelle à la Tâche 5 (une fois la vue reconstruite en même temps).

- [ ] **Step 1: Create `NoteSaisieLigne`**

Create `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Notes/NoteSaisieLigne.cs`:
```csharp
using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>
/// Une ligne du mode saisie (un élève, une valeur de note pour l'évaluation
/// actuellement sélectionnée). Remplace NoteEleveLigne (3 colonnes fixes,
/// hors périmètre du modèle réel) — voir NotesViewModel.
/// </summary>
public partial class NoteSaisieLigne : ObservableObject
{
    public Guid EleveId { get; }
    public string Nom { get; }
    public string Initiales { get; }
    public string Matricule { get; }

    /// <summary>Identifiant de la Note déjà enregistrée pour cet élève sur
    /// cette évaluation, ou null si aucune note n'existe encore — détermine
    /// si l'enregistrement appelle CreerNoteAsync ou ModifierNoteAsync.</summary>
    public Guid? NoteId { get; private set; }

    [ObservableProperty]
    public partial decimal? Valeur { get; set; }

    public NoteSaisieLigne(Guid eleveId, string nom, string initiales, string matricule, Guid? noteId, decimal? valeur)
    {
        EleveId = eleveId;
        Nom = nom;
        Initiales = initiales;
        Matricule = matricule;
        NoteId = noteId;
        Valeur = valeur;
    }

    /// <summary>Appelé après une création réussie, pour que les enregistrements suivants de cette ligne appellent ModifierNoteAsync plutôt que CreerNoteAsync.</summary>
    public void MarquerEnregistree(Guid noteId) => NoteId = noteId;
}
```

- [ ] **Step 2: Delete `NoteEleveLigne.cs`**

```bash
git rm src/GenieSoft.Client/GenieSoft.Client/ViewModels/Notes/NoteEleveLigne.cs
```

- [ ] **Step 3: Rewrite `NotesViewModel.cs`**

Replace the ENTIRE file `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Notes/NotesViewModel.cs` with:
```csharp
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>
/// Alimente NotesView : le contenu à 2 onglets — "Saisie des notes"
/// (reconstruit dans ce lot pour fonctionner réellement, voir la spec
/// 2026-09-20-lot-3c-notes-evaluations-design.md) et "Bulletins" (inchangé,
/// hors périmètre de ce lot — voir ConstruireLignesBulletins ci-dessous).
///
/// Onglet "Saisie des notes" — flux réel : Classe/Matière/Période pilotent
/// une vraie liste d'évaluations (ObtenirEvaluationsAsync, filtrée côté
/// client par les 3 identifiants sélectionnés — aucun filtre de ce type
/// n'existe côté Api). Choisir une évaluation bascule en mode saisie : une
/// ligne par élève inscrit dans la classe pour l'année scolaire de la
/// période sélectionnée (même croisement Inscription+Élève que
/// PresencesViewModel), avec la note déjà enregistrée pré-remplie si elle
/// existe. "Nouvelle évaluation" est un formulaire local (pas un modal) —
/// nom/type/enseignant/coefficient/note max/date, créé via
/// ServiceEvaluationsLocal.
/// </summary>
public partial class NotesViewModel : ViewModelBase
{
    private readonly IClasseRepository _serviceClasses;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IPeriodeNotationRepository _servicePeriodesNotation;
    private readonly IEleveRepository _serviceEleves;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly ITypeEvaluationRepository _serviceTypesEvaluation;
    private readonly IEvaluationRepository _serviceEvaluations;
    private readonly INoteRepository _serviceNotes;

    private IReadOnlyList<EleveApiDto> _eleves = [];
    private IReadOnlyList<InscriptionApiDto> _inscriptions = [];
    private IReadOnlyList<EvaluationApiDto> _evaluationsToutes = [];
    private IReadOnlyList<NoteApiDto> _notesToutes = [];

    // ---------- Chargement initial ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool AErreur => ErreurChargement is not null;

    // ---------- Sélection Classe/Matière/Période ----------

    public ObservableCollection<ClasseApiDto> ClassesDisponibles { get; } = [];
    public ObservableCollection<MatiereApiDto> MatieresDisponibles { get; } = [];
    public ObservableCollection<PeriodeNotationApiDto> PeriodesDisponibles { get; } = [];

    [ObservableProperty]
    public partial ClasseApiDto? ClasseSelectionnee { get; set; }

    [ObservableProperty]
    public partial MatiereApiDto? MatiereSelectionnee { get; set; }

    [ObservableProperty]
    public partial PeriodeNotationApiDto? PeriodeSelectionnee { get; set; }

    partial void OnClasseSelectionneeChanged(ClasseApiDto? value) => RafraichirEvaluationsDisponibles();
    partial void OnMatiereSelectionneeChanged(MatiereApiDto? value) => RafraichirEvaluationsDisponibles();
    partial void OnPeriodeSelectionneeChanged(PeriodeNotationApiDto? value) => RafraichirEvaluationsDisponibles();

    // ---------- Liste des évaluations (mode "liste") ----------

    public ObservableCollection<EvaluationApiDto> EvaluationsDisponibles { get; } = [];

    [ObservableProperty]
    public partial string TexteEvaluations { get; set; } = string.Empty;

    // ---------- Formulaire "Nouvelle évaluation" ----------

    [ObservableProperty]
    public partial bool EstFormulaireOuvert { get; set; }

    public ObservableCollection<TypeEvaluationApiDto> TypesEvaluationDisponibles { get; } = [];
    public ObservableCollection<EnseignantApiDto> EnseignantsDisponibles { get; } = [];

    [ObservableProperty]
    public partial string NouveauNom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NouveauNomErreur { get; set; }

    [ObservableProperty]
    public partial TypeEvaluationApiDto? NouveauTypeSelectionne { get; set; }

    [ObservableProperty]
    public partial string? NouveauTypeErreur { get; set; }

    [ObservableProperty]
    public partial EnseignantApiDto? NouvelEnseignantSelectionne { get; set; }

    [ObservableProperty]
    public partial string? NouvelEnseignantErreur { get; set; }

    [ObservableProperty]
    public partial decimal? NouveauCoefficient { get; set; }

    [ObservableProperty]
    public partial decimal? NouvelleNoteMaximale { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? NouvelleDateEvaluation { get; set; } = DateTimeOffset.Now.Date;

    [ObservableProperty]
    public partial string? NouvelleDateErreur { get; set; }

    [ObservableProperty]
    public partial bool EstCreationEnCours { get; set; }

    [ObservableProperty]
    public partial string StatutFormulaireEvaluation { get; set; } = string.Empty;

    // ---------- Mode saisie ----------

    [ObservableProperty]
    public partial EvaluationApiDto? EvaluationSelectionnee { get; set; }

    public ObservableCollection<NoteSaisieLigne> LignesSaisie { get; } = [];

    [ObservableProperty]
    public partial bool EstEnregistrementSaisieEnCours { get; set; }

    [ObservableProperty]
    public partial string StatutSaisie { get; set; } = string.Empty;

    // ---------- Onglet "Bulletins" (inchangé) ----------

    public ObservableCollection<ClasseBulletinLigne> LignesBulletins { get; } = ConstruireLignesBulletins();

    public NotesViewModel()
        : this(
            new ServiceClassesLocal(), new ServiceMatieresLocal(), new ServicePeriodesNotationLocal(),
            new ServiceElevesLocal(), new ServiceInscriptionsLocal(), new ServiceEnseignantsLocal(),
            new ServiceTypesEvaluationLocal(), new ServiceEvaluationsLocal(), new ServiceNotesLocal())
    {
    }

    public NotesViewModel(
        IClasseRepository serviceClasses, IMatiereRepository serviceMatieres, IPeriodeNotationRepository servicePeriodesNotation,
        IEleveRepository serviceEleves, IInscriptionRepository serviceInscriptions, IEnseignantRepository serviceEnseignants,
        ITypeEvaluationRepository serviceTypesEvaluation, IEvaluationRepository serviceEvaluations, INoteRepository serviceNotes)
    {
        _serviceClasses = serviceClasses;
        _serviceMatieres = serviceMatieres;
        _servicePeriodesNotation = servicePeriodesNotation;
        _serviceEleves = serviceEleves;
        _serviceInscriptions = serviceInscriptions;
        _serviceEnseignants = serviceEnseignants;
        _serviceTypesEvaluation = serviceTypesEvaluation;
        _serviceEvaluations = serviceEvaluations;
        _serviceNotes = serviceNotes;
        _ = ChargerDonneesInitialesAsync();
    }

    private async Task ChargerDonneesInitialesAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter les notes.";
            EstChargement = false;
            return;
        }

        try
        {
            var classes = await _serviceClasses.ObtenirClassesAsync(CancellationToken.None);
            var matieres = await _serviceMatieres.ObtenirMatieresAsync(CancellationToken.None);
            var periodes = await _servicePeriodesNotation.ObtenirPeriodesNotationAsync(CancellationToken.None);
            _eleves = await _serviceEleves.ObtenirElevesAsync(CancellationToken.None);
            _inscriptions = await _serviceInscriptions.ObtenirInscriptionsAsync(CancellationToken.None);
            var enseignants = await _serviceEnseignants.ObtenirEnseignantsAsync(CancellationToken.None);
            var typesEvaluation = await _serviceTypesEvaluation.ObtenirTypesEvaluationAsync(CancellationToken.None);
            _evaluationsToutes = await _serviceEvaluations.ObtenirEvaluationsAsync(CancellationToken.None);
            _notesToutes = await _serviceNotes.ObtenirNotesAsync(CancellationToken.None);

            ClassesDisponibles.Clear();
            foreach (var classe in classes) ClassesDisponibles.Add(classe);

            MatieresDisponibles.Clear();
            foreach (var matiere in matieres) MatieresDisponibles.Add(matiere);

            PeriodesDisponibles.Clear();
            foreach (var periode in periodes) PeriodesDisponibles.Add(periode);

            EnseignantsDisponibles.Clear();
            foreach (var enseignant in enseignants.Where(e => e.Actif)) EnseignantsDisponibles.Add(enseignant);

            TypesEvaluationDisponibles.Clear();
            foreach (var type in typesEvaluation) TypesEvaluationDisponibles.Add(type);

            EstChargement = false;
            ClasseSelectionnee = ClassesDisponibles.FirstOrDefault();
            MatiereSelectionnee = MatieresDisponibles.FirstOrDefault();
            PeriodeSelectionnee = PeriodesDisponibles.FirstOrDefault();
            if (ClasseSelectionnee is null || MatiereSelectionnee is null || PeriodeSelectionnee is null)
                RafraichirEvaluationsDisponibles();
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
            EstChargement = false;
        }
        catch (DomainException ex)
        {
            ErreurChargement = ex.Message;
            EstChargement = false;
        }
    }

    /// <summary>Reconstruit EvaluationsDisponibles à partir du cache déjà
    /// chargé (aucun appel réseau), filtré sur la classe/matière/période
    /// actuellement sélectionnées. Referme le mode saisie si ouvert : changer
    /// la sélection pendant la saisie d'une évaluation qui n'est plus dans la
    /// liste filtrée n'a pas de sens.</summary>
    private void RafraichirEvaluationsDisponibles()
    {
        EvaluationSelectionnee = null;
        LignesSaisie.Clear();
        EvaluationsDisponibles.Clear();

        var classe = ClasseSelectionnee;
        var matiere = MatiereSelectionnee;
        var periode = PeriodeSelectionnee;

        if (classe is null || matiere is null || periode is null)
        {
            TexteEvaluations = "Sélectionnez une classe, une matière et une période.";
            return;
        }

        var evaluations = _evaluationsToutes
            .Where(e => e.ClasseId == classe.Id && e.MatiereId == matiere.Id && e.PeriodeId == periode.Id)
            .OrderBy(e => e.DateEvaluation)
            .ToList();

        foreach (var evaluation in evaluations) EvaluationsDisponibles.Add(evaluation);

        TexteEvaluations = evaluations.Count switch
        {
            0 => "Aucune évaluation pour cette sélection.",
            1 => "1 évaluation",
            _ => $"{evaluations.Count} évaluations",
        };
    }

    [RelayCommand]
    private void OuvrirFormulaireNouvelleEvaluation() => EstFormulaireOuvert = true;

    [RelayCommand]
    private void FermerFormulaireNouvelleEvaluation()
    {
        EstFormulaireOuvert = false;
        NouveauNom = string.Empty;
        NouveauNomErreur = null;
        NouveauTypeSelectionne = null;
        NouveauTypeErreur = null;
        NouvelEnseignantSelectionne = null;
        NouvelEnseignantErreur = null;
        NouveauCoefficient = null;
        NouvelleNoteMaximale = null;
        NouvelleDateEvaluation = DateTimeOffset.Now.Date;
        NouvelleDateErreur = null;
        StatutFormulaireEvaluation = string.Empty;
    }

    [RelayCommand]
    private async Task CreerEvaluation()
    {
        NouveauNomErreur = string.IsNullOrWhiteSpace(NouveauNom) ? "Le nom de l'évaluation est obligatoire." : null;
        NouveauTypeErreur = NouveauTypeSelectionne is null ? "Le type d'évaluation est obligatoire." : null;
        NouvelEnseignantErreur = NouvelEnseignantSelectionne is null ? "L'enseignant est obligatoire." : null;
        NouvelleDateErreur = NouvelleDateEvaluation is null ? "La date est obligatoire." : null;

        if (NouveauNomErreur is not null || NouveauTypeErreur is not null
            || NouvelEnseignantErreur is not null || NouvelleDateErreur is not null)
        {
            StatutFormulaireEvaluation = "Corrigez les champs en rouge avant d’enregistrer";
            return;
        }

        if (ClasseSelectionnee is null || MatiereSelectionnee is null || PeriodeSelectionnee is null)
        {
            StatutFormulaireEvaluation = "Sélectionnez une classe, une matière et une période avant de créer une évaluation.";
            return;
        }

        EstCreationEnCours = true;
        StatutFormulaireEvaluation = "Enregistrement…";
        try
        {
            var requete = new CreerEvaluationApiRequest(
                PeriodeSelectionnee.Id, ClasseSelectionnee.Id, MatiereSelectionnee.Id,
                NouvelEnseignantSelectionne!.Id, NouveauTypeSelectionne!.Id,
                NouveauNom, NouvelleDateEvaluation!.Value.Date, NouvelleNoteMaximale, NouveauCoefficient);
            await _serviceEvaluations.CreerEvaluationAsync(requete, CancellationToken.None);

            _evaluationsToutes = await _serviceEvaluations.ObtenirEvaluationsAsync(CancellationToken.None);
            RafraichirEvaluationsDisponibles();
            FermerFormulaireNouvelleEvaluation();
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaireEvaluation = ex.Message;
        }
        catch (DomainException ex)
        {
            StatutFormulaireEvaluation = ex.Message;
        }
        finally
        {
            EstCreationEnCours = false;
        }
    }

    /// <summary>Bascule en mode saisie pour l'évaluation choisie : une ligne
    /// par élève inscrit dans la classe sélectionnée pour l'année scolaire
    /// de la période sélectionnée, avec sa note déjà enregistrée si elle
    /// existe.</summary>
    [RelayCommand]
    private void OuvrirSaisie(EvaluationApiDto evaluation)
    {
        EvaluationSelectionnee = evaluation;
        LignesSaisie.Clear();

        var classe = ClasseSelectionnee;
        var periode = PeriodeSelectionnee;
        if (classe is null || periode is null) return;

        var elevesInscrits = _inscriptions
            .Where(i => i.ClasseId == classe.Id && i.AnneeScolaireId == periode.AnneeScolaireId)
            .Select(i => _eleves.FirstOrDefault(e => e.Id == i.EleveId))
            .Where(e => e is not null)
            .Select(e => e!)
            .OrderBy(e => e.Nom).ThenBy(e => e.Prenom)
            .ToList();

        foreach (var eleve in elevesInscrits)
        {
            var noteExistante = _notesToutes.FirstOrDefault(n => n.EvaluationId == evaluation.Id && n.EleveId == eleve.Id);
            LignesSaisie.Add(new NoteSaisieLigne(
                eleve.Id, $"{eleve.Prenom} {eleve.Nom}", CalculerInitiales(eleve.Prenom, eleve.Nom),
                eleve.NumeroMatricule, noteExistante?.Id, noteExistante?.Valeur));
        }

        StatutSaisie = string.Empty;
    }

    [RelayCommand]
    private void RetournerALaListe()
    {
        EvaluationSelectionnee = null;
        LignesSaisie.Clear();
        StatutSaisie = string.Empty;
    }

    /// <summary>Enregistre chaque ligne dont une valeur est saisie : crée une
    /// Note si elle n'en a pas encore, modifie l'existante sinon.</summary>
    [RelayCommand]
    private async Task EnregistrerNotes()
    {
        var evaluation = EvaluationSelectionnee;
        if (evaluation is null) return;

        var aEnregistrer = LignesSaisie.Where(l => l.Valeur is not null).ToList();
        if (aEnregistrer.Count == 0)
        {
            StatutSaisie = "Aucune note à enregistrer.";
            return;
        }

        EstEnregistrementSaisieEnCours = true;
        StatutSaisie = "Enregistrement…";
        try
        {
            foreach (var ligne in aEnregistrer)
            {
                if (ligne.NoteId is { } noteId)
                {
                    await _serviceNotes.ModifierNoteAsync(noteId, new ModifierNoteApiRequest(ligne.Valeur, Absent: false, Motif: null), CancellationToken.None);
                }
                else
                {
                    var requete = new CreerNoteApiRequest(evaluation.Id, ligne.EleveId, ligne.Valeur, Absent: false);
                    var idCree = await _serviceNotes.CreerNoteAsync(requete, CancellationToken.None);
                    ligne.MarquerEnregistree(idCree);
                }
            }

            _notesToutes = await _serviceNotes.ObtenirNotesAsync(CancellationToken.None);
            StatutSaisie = $"{aEnregistrer.Count} note(s) enregistrée(s).";
        }
        catch (AppelApiEchoueException ex)
        {
            StatutSaisie = ex.Message;
        }
        catch (DomainException ex)
        {
            StatutSaisie = ex.Message;
        }
        finally
        {
            EstEnregistrementSaisieEnCours = false;
        }
    }

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }

    /// <summary>Les 11 lignes de démonstration de l'onglet "Bulletins" —
    /// INCHANGÉ, hors périmètre de ce lot (voir la spec).</summary>
    private static ObservableCollection<ClasseBulletinLigne> ConstruireLignesBulletins() =>
    [
        new("6ème A", 52, "—", false, "Générer"),
        new("6ème B", 49, "—", false, "Générer"),
        new("5ème A", 47, "—", false, "Générer"),
        new("5ème B", 44, "—", false, "Générer"),
        new("4ème A", 41, "—", false, "Générer"),
        new("4ème B", 38, "—", false, "Générer"),
        new("3ème A", 40, "12,4", true, "Continuer"),
        new("3ème B", 36, "—", false, "Générer"),
        new("2nde A", 35, "—", false, "Générer"),
        new("1ère A", 29, "—", false, "Générer"),
        new("Terminale A", 26, "—", false, "Générer"),
    ];
}
```
**Avant d'écrire ce fichier**, relire `ServiceInscriptionsLocal.cs` pour confirmer son constructeur sans paramètre existe déjà (composé par `PresencesViewModel` de la même façon) — déjà confirmé pendant la recherche, aucun changement attendu, juste une vérification finale de routine. Confirmer aussi que `IEleveRepository.ObtenirElevesAsync`/`IClasseRepository.ObtenirClassesAsync`/`IMatiereRepository.ObtenirMatieresAsync`/`IEnseignantRepository.ObtenirEnseignantsAsync`/`IInscriptionRepository.ObtenirInscriptionsAsync` ont bien ces noms exacts (tous déjà utilisés par `PresencesViewModel`/`ClassesNouveauViewModel`, donc déjà vérifiés dans ce plan).

- [ ] **Step 4: Run a compile check**

Run: `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client`
Expected: SUCCESS. Si `ClasseBulletinLigne`/`NotesView.axaml` (encore l'ancienne version à ce stade) génèrent des erreurs de compilation à cause du retrait de `NoteEleveLigne`/`LignesNotes`/`ClasseIndex`/`MatiereIndex`/`PeriodeIndex`/`MoyenneAffichee`/`NoteMaxAffichee`/`NoteMinAffichee` (propriétés supprimées par cette réécriture), **c'est attendu** — la Tâche 5 reconstruit la vue en même temps. Ne pas essayer de faire compiler `NotesView.axaml` dans cette tâche ; si le build du projet entier échoue à cause de la vue seule (pas du ViewModel lui-même), documenter cela dans le rapport et laisser la Tâche 5 le résoudre immédiatement après.

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Notes/NotesViewModel.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/Notes/NoteSaisieLigne.cs
git rm src/GenieSoft.Client/GenieSoft.Client/ViewModels/Notes/NoteEleveLigne.cs
git commit -m "feat(client): reconstruit NotesViewModel (onglet Saisie des notes) sur le local"
```
(Si `git rm` a déjà été fait à l'Étape 2, l'inclure simplement dans le même commit que le reste — un seul commit pour cette tâche.)

---

### Task 5: Reconstruire `NotesView.axaml` (onglet "Saisie des notes")

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Views/Notes/NotesView.axaml`

**Interfaces:**
- Consomme : les propriétés/commandes de `NotesViewModel` (Tâche 4). Ne modifie PAS l'onglet "Bulletins" (deuxième `TabItem`), qui reste tel quel dans le fichier.

**Contexte** : contrairement à toutes les tâches précédentes de ce sous-projet (3a/3b), cette tâche modifie une vue AXAML de façon substantielle — pas juste un remplacement de service. Remplace le contenu du premier `TabItem` ("Saisie des notes") en trois blocs visuels séquentiels contrôlés par l'état du ViewModel : (1) sélection Classe/Matière/Période + liste des évaluations + bouton "Nouvelle évaluation", (2) formulaire de création (visible seulement si `EstFormulaireOuvert`), (3) mode saisie (visible seulement si `EvaluationSelectionnee` n'est pas `null`) — le tout dans le même `TabItem`, chaque bloc conditionné par un `IsVisible` lié au ViewModel plutôt que remplacé par une navigation.

- [ ] **Step 1: Locate the current first `TabItem` and replace its content**

Read the current file in full first (déjà lu pendant la conception — le contenu de l'onglet "Bulletins", deuxième `TabItem`, ne change pas et doit rester identique). Remplacer uniquement le contenu du premier `TabItem` (`Header="Saisie des notes"`) par la structure suivante (garder l'idiome déjà établi ailleurs dans ce même fichier pour les `Border Classes="card card-pad"`, les convertisseurs de marge/padding `Ressource*`, et les contrôles `controls:Field`/`controls:PageHeader` — ne pas réinventer un style différent) :

```xml
<TabItem Header="Saisie des notes">
  <StackPanel>

    <!-- Bloc 1 : sélection + liste des évaluations. Visible seulement hors mode saisie. -->
    <StackPanel IsVisible="{Binding EvaluationSelectionnee, Converter={x:Static ObjectConverters.IsNull}}">

      <Border Classes="card card-pad">
        <Border.Margin>
          <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnMargeBasse}" ConverterParameter="Space6" />
        </Border.Margin>
        <Grid ColumnDefinitions="*,*,*" ColumnSpacing="{DynamicResource Space4}">
          <controls:Field Grid.Column="0" Label="Classe">
            <ComboBox ItemsSource="{Binding ClassesDisponibles}" SelectedItem="{Binding ClasseSelectionnee}" PlaceholderText="Sélectionner…" HorizontalAlignment="Stretch">
              <ComboBox.ItemTemplate>
                <DataTemplate><TextBlock Text="{Binding Nom}" /></DataTemplate>
              </ComboBox.ItemTemplate>
            </ComboBox>
          </controls:Field>
          <controls:Field Grid.Column="1" Label="Matière">
            <ComboBox ItemsSource="{Binding MatieresDisponibles}" SelectedItem="{Binding MatiereSelectionnee}" PlaceholderText="Sélectionner…" HorizontalAlignment="Stretch">
              <ComboBox.ItemTemplate>
                <DataTemplate><TextBlock Text="{Binding Nom}" /></DataTemplate>
              </ComboBox.ItemTemplate>
            </ComboBox>
          </controls:Field>
          <controls:Field Grid.Column="2" Label="Période">
            <ComboBox ItemsSource="{Binding PeriodesDisponibles}" SelectedItem="{Binding PeriodeSelectionnee}" PlaceholderText="Sélectionner…" HorizontalAlignment="Stretch">
              <ComboBox.ItemTemplate>
                <DataTemplate><TextBlock Text="{Binding Nom}" /></DataTemplate>
              </ComboBox.ItemTemplate>
            </ComboBox>
          </controls:Field>
        </Grid>
      </Border>

      <Border Classes="card card-pad">
        <Border.Margin>
          <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnMargeHaute}" ConverterParameter="Space4" />
        </Border.Margin>
        <StackPanel>
          <Grid ColumnDefinitions="*,Auto">
            <TextBlock Grid.Column="0" Classes="card-title" Text="{Binding TexteEvaluations}" VerticalAlignment="Center" />
            <Button Grid.Column="1" Classes="ghost sm" Command="{Binding OuvrirFormulaireNouvelleEvaluationCommand}">
              <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
                <controls:Icon Data="{DynamicResource IconPlus}" Size="{DynamicResource IconSm}" />
                <TextBlock Text="Nouvelle évaluation" />
              </StackPanel>
            </Button>
          </Grid>

          <!-- Formulaire de création, visible seulement si EstFormulaireOuvert. -->
          <Border Classes="card card-pad" IsVisible="{Binding EstFormulaireOuvert}" Background="{DynamicResource SurfaceSunkenBrush}">
            <Border.Margin>
              <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnMargeHaute}" ConverterParameter="Space3" />
            </Border.Margin>
            <StackPanel Spacing="{DynamicResource Space3}">
              <controls:Field Label="Nom" Error="{Binding NouveauNomErreur}" IsRequired="True">
                <TextBox Text="{Binding NouveauNom}" />
              </controls:Field>
              <Grid ColumnDefinitions="*,*" ColumnSpacing="{DynamicResource Space4}">
                <controls:Field Grid.Column="0" Label="Type" Error="{Binding NouveauTypeErreur}" IsRequired="True">
                  <ComboBox ItemsSource="{Binding TypesEvaluationDisponibles}" SelectedItem="{Binding NouveauTypeSelectionne}" PlaceholderText="Sélectionner…" HorizontalAlignment="Stretch">
                    <ComboBox.ItemTemplate>
                      <DataTemplate><TextBlock Text="{Binding Libelle}" /></DataTemplate>
                    </ComboBox.ItemTemplate>
                  </ComboBox>
                </controls:Field>
                <controls:Field Grid.Column="1" Label="Enseignant" Error="{Binding NouvelEnseignantErreur}" IsRequired="True">
                  <ComboBox ItemsSource="{Binding EnseignantsDisponibles}" SelectedItem="{Binding NouvelEnseignantSelectionne}" PlaceholderText="Sélectionner…" HorizontalAlignment="Stretch">
                    <ComboBox.ItemTemplate>
                      <DataTemplate>
                        <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space1}">
                          <TextBlock Text="{Binding Prenom}" />
                          <TextBlock Text="{Binding Nom}" />
                        </StackPanel>
                      </DataTemplate>
                    </ComboBox.ItemTemplate>
                  </ComboBox>
                </controls:Field>
              </Grid>
              <Grid ColumnDefinitions="*,*,*" ColumnSpacing="{DynamicResource Space4}">
                <controls:Field Grid.Column="0" Label="Coefficient">
                  <NumericUpDown Value="{Binding NouveauCoefficient}" Minimum="0" Increment="1" FormatString="0.#" />
                </controls:Field>
                <controls:Field Grid.Column="1" Label="Note maximale">
                  <NumericUpDown Value="{Binding NouvelleNoteMaximale}" Minimum="0" Increment="1" FormatString="0.#" />
                </controls:Field>
                <controls:Field Grid.Column="2" Label="Date" Error="{Binding NouvelleDateErreur}" IsRequired="True">
                  <DatePicker SelectedDate="{Binding NouvelleDateEvaluation}" HorizontalAlignment="Stretch" />
                </controls:Field>
              </Grid>
              <StackPanel Orientation="Horizontal" HorizontalAlignment="Right" Spacing="{DynamicResource Space2}">
                <TextBlock Text="{Binding StatutFormulaireEvaluation}" VerticalAlignment="Center" Classes="xs" />
                <Button Classes="ghost sm" Content="Annuler" Command="{Binding FermerFormulaireNouvelleEvaluationCommand}" />
                <Button Classes="primary sm" Content="Créer" Command="{Binding CreerEvaluationCommand}" IsEnabled="{Binding !EstCreationEnCours}" />
              </StackPanel>
            </StackPanel>
          </Border>

          <!-- Liste des évaluations existantes pour la sélection courante.
               x:Name="ListeEvaluations" + ElementName ci-dessous : même
               patron déjà établi (ElevesListeView.axaml:418,
               PresencesView.axaml:620, ParametresView.axaml:597) pour
               qu'un bouton dans un DataTemplate atteigne une commande du
               ViewModel parent, pas de la ligne elle-même — DataContext est
               typé object pour les compiled bindings, d'où le cast
               explicite. -->
          <ListBox x:Name="ListeEvaluations" ItemsSource="{Binding EvaluationsDisponibles}" Background="Transparent" BorderThickness="0">
            <ListBox.Margin>
              <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnMargeHaute}" ConverterParameter="Space3" />
            </ListBox.Margin>
            <ListBox.ItemTemplate>
              <DataTemplate DataType="vm:EvaluationApiDto">
                <Border BorderBrush="{DynamicResource LineBrush}" BorderThickness="0,0,0,1">
                  <Grid ColumnDefinitions="2*,1*,1*,Auto">
                    <TextBlock Grid.Column="0" Text="{Binding Nom}" VerticalAlignment="Center">
                      <TextBlock.Padding>
                        <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                      </TextBlock.Padding>
                    </TextBlock>
                    <TextBlock Grid.Column="1" Text="{Binding DateEvaluation, StringFormat='d MMM yyyy'}" VerticalAlignment="Center">
                      <TextBlock.Padding>
                        <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                      </TextBlock.Padding>
                    </TextBlock>
                    <TextBlock Grid.Column="2" Text="{Binding Coefficient, StringFormat='coeff. {0}'}" VerticalAlignment="Center">
                      <TextBlock.Padding>
                        <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                      </TextBlock.Padding>
                    </TextBlock>
                    <Button Grid.Column="3" Classes="secondary sm" Content="Saisir les notes"
                            Command="{Binding ((vm:NotesViewModel)DataContext).OuvrirSaisieCommand, ElementName=ListeEvaluations}"
                            CommandParameter="{Binding}" VerticalAlignment="Center">
                      <Button.Margin>
                        <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnPaddingHorizontal}" ConverterParameter="Space4" />
                      </Button.Margin>
                    </Button>
                  </Grid>
                </Border>
              </DataTemplate>
            </ListBox.ItemTemplate>
          </ListBox>
        </StackPanel>
      </Border>
    </StackPanel>

    <!-- Bloc 2 : mode saisie. Visible seulement si une évaluation est choisie. -->
    <Border Classes="card card-pad" IsVisible="{Binding EvaluationSelectionnee, Converter={x:Static ObjectConverters.IsNotNull}}">
      <StackPanel>
        <Grid ColumnDefinitions="*,Auto">
          <TextBlock Grid.Column="0" Classes="card-title" Text="{Binding EvaluationSelectionnee.Nom}" VerticalAlignment="Center" />
          <Button Grid.Column="1" Classes="ghost sm" Content="Retour à la liste" Command="{Binding RetournerALaListeCommand}" />
        </Grid>

        <ListBox ItemsSource="{Binding LignesSaisie}" Background="Transparent" BorderThickness="0">
          <ListBox.Margin>
            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnMargeHaute}" ConverterParameter="Space3" />
          </ListBox.Margin>
          <ListBox.ItemTemplate>
            <DataTemplate DataType="vm:NoteSaisieLigne">
              <Border BorderBrush="{DynamicResource LineBrush}" BorderThickness="0,0,0,1">
                <Grid ColumnDefinitions="3*,1*">
                  <StackPanel Grid.Column="0" Orientation="Horizontal" Spacing="{DynamicResource Space3}" VerticalAlignment="Center">
                    <StackPanel.Margin>
                      <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                    </StackPanel.Margin>
                    <Border Classes="avatar avatar-sm"><TextBlock Text="{Binding Initiales}" /></Border>
                    <StackPanel Spacing="0">
                      <TextBlock Text="{Binding Nom}" FontWeight="{DynamicResource WeightMedium}" />
                      <TextBlock Classes="xs" Text="{Binding Matricule}" />
                    </StackPanel>
                  </StackPanel>
                  <Border Grid.Column="1" HorizontalAlignment="Right" VerticalAlignment="Center">
                    <Border.Padding>
                      <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                    </Border.Padding>
                    <NumericUpDown Value="{Binding Valeur}" Minimum="0" Maximum="20" Increment="0.5" Width="76" FormatString="0.#" />
                  </Border>
                </Grid>
              </Border>
            </DataTemplate>
          </ListBox.ItemTemplate>
        </ListBox>

        <StackPanel Orientation="Horizontal" HorizontalAlignment="Right" Spacing="{DynamicResource Space2}">
          <StackPanel.Margin>
            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnMargeHaute}" ConverterParameter="Space4" />
          </StackPanel.Margin>
          <TextBlock Text="{Binding StatutSaisie}" VerticalAlignment="Center" Classes="xs" />
          <Button Classes="primary" Command="{Binding EnregistrerNotesCommand}" IsEnabled="{Binding !EstEnregistrementSaisieEnCours}">
            <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
              <controls:Icon Data="{DynamicResource IconCheck}" Size="{DynamicResource IconSm}" />
              <TextBlock Text="Enregistrer les notes" />
            </StackPanel>
          </Button>
        </StackPanel>
      </StackPanel>
    </Border>

  </StackPanel>
</TabItem>
```
**Notes d'implémentation importantes :**
- `ObjectConverters` (`{x:Static ObjectConverters.IsNull}`/`IsNotNull`) : vérifié, déjà utilisé tel quel sans import `xmlns` supplémentaire dans `MainView.axaml` (lignes 22/51) — même syntaxe à reproduire ici, aucun nouvel import nécessaire.
- Le `Button` "Saisir les notes" utilise le patron `ElementName` déjà établi et vérifié (3 précédents exacts : `ElevesListeView.axaml:418`, `PresencesView.axaml:620`, `ParametresView.axaml:597`) — le `ListBox` doit porter `x:Name="ListeEvaluations"` (déjà inclus dans le bloc ci-dessus) pour que le binding `ElementName=ListeEvaluations` fonctionne.
- `IsRequired="True"` sur `controls:Field` : confirmé déjà utilisé par `ClassesNouveauView.axaml` — syntaxe correcte.

- [ ] **Step 2: Manual verification (obligatoire pour cette tâche, contrairement aux lots précédents)**

Lancer l'application (`~/.dotnet/dotnet run --project src/GenieSoft.Client/GenieSoft.Client`), se connecter, naviguer vers l'écran Notes, et vérifier manuellement chacune des 5 étapes du flux décrites dans la spec (section 2) :
1. Les 3 `ComboBox` Classe/Matière/Période affichent de vraies données (pas des libellés figés) et sont sélectionnables.
2. La liste des évaluations se met à jour quand on change une sélection.
3. "Nouvelle évaluation" ouvre le formulaire, le valide, et crée réellement une évaluation visible ensuite dans la liste.
4. Cliquer sur "Saisir les notes" d'une évaluation bascule en mode saisie avec la liste des élèves de la classe.
5. Saisir une note et "Enregistrer les notes" fonctionne ; revenir en mode saisie sur la même évaluation montre la note déjà enregistrée ; "Retour à la liste" revient à l'étape 2.

Documenter le résultat de cette vérification manuelle dans le rapport de tâche (captures d'écran non nécessaires, mais chaque étape doit être confirmée explicitement comme fonctionnelle ou, sinon, le problème rencontré et comment il a été résolu).

- [ ] **Step 3: Run full regression on both affected projects**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: all pass (à l'exception du défaut connu `PerformanceListeTests`).

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Views/Notes/NotesView.axaml
git commit -m "feat(client): reconstruit NotesView.axaml (onglet Saisie des notes) sur le local"
```

---

### Task 6: Preuve bout-en-bout — le domaine Notes fonctionne offline-first

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Consomme : `LocalEvaluationRepository` (Tâche 2), `LocalNoteRepository` (Tâche 3), `MoteurSynchronisation.SynchroniserAsync` (existant).

- [ ] **Step 1: Write the failing test**

Append to `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`, après le dernier test existant (celui du Tableau de bord n'a pas ajouté de test — le dernier test réel dans ce fichier est celui de Présences du lot 3b, `Une_presence_creee_via_le_repository_local_...`) :
```csharp

    [Fact]
    public async Task Une_evaluation_et_sa_note_creees_via_le_repository_local_se_synchronisent_et_restent_lisibles_par_le_repository()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatutEleve = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"ACTIF-{suffixe}", "Actif"), TestContext.Current.CancellationToken);
        reponseStatutEleve.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatutEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi($"NE-{suffixe}", "Test", "Notes", new DateTime(2012, 1, 1), statutEleveId, null), TestContext.Current.CancellationToken);
        reponseEleve.EnsureSuccessStatusCode();
        var eleveId = await reponseEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseNiveau = await client.PostAsJsonAsync("/api/niveaux-classes", new CreerNiveauClasseRequeteApi($"Niveau-{suffixe}", Cycle.College), TestContext.Current.CancellationToken);
        reponseNiveau.EnsureSuccessStatusCode();
        var niveauClasseId = await reponseNiveau.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseAnnee = await client.PostAsJsonAsync("/api/annees-scolaires", new CreerAnneeScolaireRequeteApi($"Annee-{suffixe}", new DateTime(2025, 9, 1), new DateTime(2026, 6, 30)), TestContext.Current.CancellationToken);
        reponseAnnee.EnsureSuccessStatusCode();
        var anneeScolaireId = await reponseAnnee.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseClasse = await client.PostAsJsonAsync("/api/classes", new CreerClasseRequeteApi($"6A-{suffixe}", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null), TestContext.Current.CancellationToken);
        reponseClasse.EnsureSuccessStatusCode();
        var classeId = await reponseClasse.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseMatiere = await client.PostAsJsonAsync("/api/matieres", new CreerMatiereRequeteApi($"Matiere-{suffixe}", null), TestContext.Current.CancellationToken);
        reponseMatiere.EnsureSuccessStatusCode();
        var matiereId = await reponseMatiere.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseStatutEnseignant = await client.PostAsJsonAsync("/api/statuts-enseignants", new CreerStatutEnseignantRequeteApi($"TITULAIRE-{suffixe}", "Titulaire"), TestContext.Current.CancellationToken);
        reponseStatutEnseignant.EnsureSuccessStatusCode();
        var statutEnseignantId = await reponseStatutEnseignant.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseEnseignant = await client.PostAsJsonAsync("/api/enseignants", new CreerEnseignantRequeteApi("Test", $"Enseignant-{suffixe}", statutEnseignantId, null, null, null, null, null), TestContext.Current.CancellationToken);
        reponseEnseignant.EnsureSuccessStatusCode();
        var enseignantId = await reponseEnseignant.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponsePeriode = await client.PostAsJsonAsync("/api/periodes-notation", new CreerPeriodeNotationRequeteApi(anneeScolaireId, $"Periode-{suffixe}", new DateTime(2025, 9, 1), new DateTime(2025, 12, 20)), TestContext.Current.CancellationToken);
        reponsePeriode.EnsureSuccessStatusCode();
        var periodeId = await reponsePeriode.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseType = await client.PostAsJsonAsync("/api/types-evaluation", new CreerTypeEvaluationRequeteApi($"DEVOIR-{suffixe}", "Devoir"), TestContext.Current.CancellationToken);
        reponseType.EnsureSuccessStatusCode();
        var typeEvaluationId = await reponseType.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryEvaluationA = new LocalEvaluationRepository(contexteA);
        var evaluation = new GenieSoft.Domain.Entities.Evaluation(
            etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId,
            $"Evaluation-{suffixe}", new DateTime(2025, 10, 15), noteMaximale: 20m, coefficient: 1m);
        var evaluationIdCreeParA = evaluation.Id;
        repositoryEvaluationA.Ajouter(evaluation);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var repositoryNoteA = new LocalNoteRepository(contexteA);
        var note = new GenieSoft.Domain.Entities.Note(etablissementId, evaluationIdCreeParA, eleveId, valeur: 15.5m);
        var noteIdCreeParA = note.Id;
        repositoryNoteA.Ajouter(note);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(2, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryEvaluationB = new LocalEvaluationRepository(contexteB);
        var evaluationsRecuesParB = await repositoryEvaluationB.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
        var evaluationRecue = Assert.Single(evaluationsRecuesParB);
        Assert.Equal(evaluationIdCreeParA, evaluationRecue.Id);

        var repositoryNoteB = new LocalNoteRepository(contexteB);
        var notesRecuesParB = await repositoryNoteB.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
        var noteRecue = Assert.Single(notesRecuesParB);
        Assert.Equal(noteIdCreeParA, noteRecue.Id);
        Assert.Equal(15.5m, noteRecue.Valeur);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }
```
Vérifié directement dans les contrôleurs réels avant de finaliser ce plan : `CreerMatiereRequeteApi(string Nom, string? Code)`, `CreerEnseignantRequeteApi(string Prenom, string Nom, Guid StatutEnseignantId, string? CodeEnseignant, string? Sexe, string? Telephone, string? Qualification, string? Specialite)`, `CreerPeriodeNotationRequeteApi(Guid AnneeScolaireId, string Nom, DateTime DateDebut, DateTime DateFin)`, `CreerTypeEvaluationRequeteApi(string Code, string Libelle)` — tous dans `GenieSoft.Api.Controllers`, même namespace déjà utilisé sans `using` supplémentaire par les tests des lots précédents dans ce même fichier. `StatutEnseignantId` est un `Guid` non-nullable sans valeur par défaut — confirmé qu'un `StatutEnseignant` doit être seedé au préalable (`POST /api/statuts-enseignants`), exactement comme à la Tâche 4 du lot 3b ; le test ci-dessus le fait déjà.

- [ ] **Step 2: Run test to verify it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Une_evaluation_et_sa_note_creees_via_le_repository_local_se_synchronisent_et_restent_lisibles_par_le_repository`
Expected: PASS.

- [ ] **Step 3: Run full regression on both affected projects**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: all pass.

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "test(client): prouve que le domaine Notes fonctionne offline-first de bout en bout"
```

---

## Après ce plan

Mettre à jour `docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md` (nouvelle section, lot 3c terminé) et `COLLABORATEUR-DEMARRAGE.md` (zone de travail active, fichiers concernés) **avant** de dispatcher la revue finale de branche — patron déjà établi et reconduit à chaque lot précédent.
