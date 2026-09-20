# Lot 3d (reconstruction de l'écran Finances) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Reconstruire `FinancesViewModel`/`FinancesView.axaml` (actuellement 100 % figés) pour fonctionner sur de vrais repositories locaux SQLite : tableau des soldes par élève, formulaire réel d'enregistrement d'un paiement.

**Architecture:** 3 nouvelles paires `Local<Entité>Repository` (`GenieSoft.Client.Data`) / `Service<Entité>Local` (`GenieSoft.Client/Services/`) pour `ModePaiement`, `Echeancier`, `Paiement` (+ un `LocalRecuRepository` interne, sans façade publique), en miroir exact des `Ef<Entité>Repository` serveur déjà existants. Réutilisation de `ISyntheseFinanciereRepository`/`ServiceSynthesesFinancieresLocal` déjà local. `ServicePaiementsLocal.CreerPaiementAsync` reproduit fidèlement `CreerPaiementHandler` (Application) : applique le paiement sur l'échéancier, crée le paiement et son reçu, recalcule la synthèse financière — en une seule transaction locale.

**Tech Stack:** .NET 10 (Avalonia, `GenieSoft.Client`), .NET 8 (`GenieSoft.Client.Data`, `GenieSoft.Domain`), EF Core + SQLite (local) / PostgreSQL (serveur), CommunityToolkit.Mvvm, xUnit.

**Spec:** `docs/superpowers/specs/2026-09-20-lot-3d-finances-design.md`

## Global Constraints

- Nommage français partout (classes, méthodes, variables, messages).
- Un commit par tâche. TDD pour toute nouvelle validation de domaine.
- Dual SDK : `dotnet` (8.0.425) pour les projets `net8.0` (`GenieSoft.Domain`, `GenieSoft.Client.Data`, leurs projets de tests) ; `~/.dotnet/dotnet` (10.0.301) pour les projets `net10.0` (`GenieSoft.Client`, `GenieSoft.Client.Tests`).
- Aucun conteneur DI : les ViewModels composent des classes `*Local` concrètes directement dans leur constructeur par défaut.
- **Bornes de validation à mirroriser exactement** (3ᵉ fois que ce projet ajoute ce type de contrôle — SQLite n'impose pas les mêmes contraintes que Postgres, un dépassement silencieux bloque la synchro de l'appareil en boucle) :
  - `ModePaiement` : `Code` ≤ 50 caractères, `Libelle` ≤ 150 caractères (`ModePaiementConfiguration.cs`).
  - `Echeancier` : `MontantTotal` ≤ 9 999 999 999,99 (colonne `decimal(12,2)`, `EcheancierConfiguration.cs`).
  - `Paiement` : `Montant` ≤ 9 999 999 999,99 (`decimal(12,2)`), `ReferenceTransaction` ≤ 100 caractères (`PaiementConfiguration.cs`).
  - `Recu` : `NumeroRecu` ≤ 50 caractères, `Montant` ≤ 9 999 999 999,99 (`decimal(12,2)`), `Motif` ≤ 250 caractères (`RecuConfiguration.cs`).
- **Numéro de reçu** : aucune génération serveur n'existe (`NumeroRecu` est un paramètre fourni par l'appelant dans `CreerPaiementCommand`). Convention retenue pour ce lot, sans collision entre appareils hors-ligne : `$"REC-{maintenant:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}"` (~24 caractères, largement sous la limite de 50).
- **Portée volontairement réduite de `CreerPaiementAsync`** par rapport à `CreerPaiementHandler` : le handler serveur revérifie l'existence de l'élève/l'échéancier/le mode de paiement (défense en profondeur d'un point d'entrée HTTP public). Ce lot ne reproduit PAS ces relectures d'existence : l'échéancier et le mode de paiement viennent tous deux de collections déjà chargées localement par le ViewModel (jamais d'ID arbitraire), même choix de portée que `CreerNoteAsync`/`CreerEvaluationAsync` au lot 3c vis-à-vis de leurs propres handlers. Seules les mutations métier (`AppliquerPaiement`, création du reçu, recalcul de synthèse) sont mirroriées.

---

### Task 1: ModePaiement — repository local, service, validation de domaine

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalModePaiementRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/IModePaiementRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceModesPaiementLocal.cs`
- Modify: `src/GenieSoft.Domain/Entities/ModePaiement.cs`
- Modify: `tests/GenieSoft.Domain.Tests/Entities/ModePaiementTests.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalModePaiementRepositoryTests.cs`

**Interfaces:**
- Consumes : `GenieSoft.Domain.Entities.ModePaiement` (ctor `(string code, string libelle, bool systeme, Guid? etablissementId)`), `GenieSoft.Domain.Interfaces.IModePaiementRepository` (`ObtenirParIdAsync(Guid id, CancellationToken)`, `ObtenirTousAsync(Guid? etablissementId, CancellationToken)`, `Ajouter(ModePaiement)`), `GenieSoftLocalDbContext.ModesPaiement` (DbSet déjà déclaré), `ConfigurationClient.Actuelle.EtablissementId`.
- Produces : `GenieSoft.Client.Services.IModePaiementRepository.ObtenirModesPaiementAsync(CancellationToken) : Task<IReadOnlyList<ModePaiementApiDto>>` et `ModePaiementApiDto(Guid Id, string Code, string Libelle, bool Systeme)`, consommés par la Task 4 (`FinancesViewModel`).

- [ ] **Step 1 : écrire les tests de bornes qui échouent (RED)**

Ajouter à la fin de `tests/GenieSoft.Domain.Tests/Entities/ModePaiementTests.cs` (avant l'accolade fermante de la classe) :

```csharp
    [Fact]
    public void Constructeur_refuse_un_code_trop_long()
    {
        var code = new string('a', 51);
        Assert.Throws<DomainException>(() => new ModePaiement(code, "Libelle", true, null));
    }

    [Fact]
    public void Constructeur_accepte_un_code_de_exactement_50_caracteres()
    {
        var code = new string('a', 50);
        var mode = new ModePaiement(code, "Libelle", true, null);
        Assert.Equal(code, mode.Code);
    }

    [Fact]
    public void Constructeur_refuse_un_libelle_trop_long()
    {
        var libelle = new string('a', 151);
        Assert.Throws<DomainException>(() => new ModePaiement("CODE", libelle, true, null));
    }

    [Fact]
    public void Constructeur_accepte_un_libelle_de_exactement_150_caracteres()
    {
        var libelle = new string('a', 150);
        var mode = new ModePaiement("CODE", libelle, true, null);
        Assert.Equal(libelle, mode.Libelle);
    }
```

- [ ] **Step 2 : lancer les tests, confirmer l'échec**

Run: `dotnet test tests/GenieSoft.Domain.Tests --filter "FullyQualifiedName~ModePaiementTests"`
Expected: les 2 tests `_refuse_` échouent (`Assert.Throws() Failure: No exception was thrown`), les 2 tests `_accepte_` passent trivialement (aucune validation n'existe encore).

- [ ] **Step 3 : ajouter les bornes au constructeur (GREEN)**

Dans `src/GenieSoft.Domain/Entities/ModePaiement.cs`, ajouter ces deux vérifications juste avant les vérifications `systeme`/`etablissementId` existantes (donc juste après les deux `IsNullOrWhiteSpace`) :

```csharp
        if (code.Length > 50)
            throw new DomainException("Le code du mode de paiement ne peut pas dépasser 50 caractères.");
        if (libelle.Length > 150)
            throw new DomainException("Le libellé du mode de paiement ne peut pas dépasser 150 caractères.");
```

- [ ] **Step 4 : relancer les tests, confirmer le succès**

Run: `dotnet test tests/GenieSoft.Domain.Tests --filter "FullyQualifiedName~ModePaiementTests"`
Expected: PASS (10/10).

- [ ] **Step 5 : créer le repository local**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalModePaiementRepository.cs` :

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfModePaiementRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalModePaiementRepository : IModePaiementRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalModePaiementRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<ModePaiement?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.ModesPaiement.SingleOrDefaultAsync(m => m.Id == id, ct);

    public async Task<IReadOnlyList<ModePaiement>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.ModesPaiement.Where(m => m.EtablissementId == null || m.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(ModePaiement modePaiement) => _contexte.ModesPaiement.Add(modePaiement);
}
```

- [ ] **Step 6 : test du repository (TDD)**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalModePaiementRepositoryTests.cs` :

```csharp
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalModePaiementRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localmodepaiement-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_les_modes_systeme_et_ceux_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalModePaiementRepository(contexte);
            repository.Ajouter(new ModePaiement("ESPECES-TEST", "Espèces", systeme: true, etablissementId: null));
            repository.Ajouter(new ModePaiement("MOBILE-TEST", "Mobile Money", systeme: false, etablissementId));
            repository.Ajouter(new ModePaiement("AUTRE-TEST", "D'un autre établissement", systeme: false, Guid.NewGuid()));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var modes = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            Assert.Equal(2, modes.Count(m => m.Code is "ESPECES-TEST" or "MOBILE-TEST"));
            Assert.DoesNotContain(modes, m => m.Code == "AUTRE-TEST");
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
```

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~LocalModePaiementRepositoryTests"`
Expected: PASS (1/1).

- [ ] **Step 7 : créer le contrat Client.Services**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/IModePaiementRepository.cs` :

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des modes de paiement (ex. "Espèces", "Mobile Money"), lecture seule — aucun écran ne crée de mode de paiement dans ce lot.</summary>
public interface IModePaiementRepository
{
    Task<IReadOnlyList<ModePaiementApiDto>> ObtenirModesPaiementAsync(CancellationToken ct);
}

public sealed record ModePaiementApiDto(Guid Id, string Code, string Libelle, bool Systeme);
```

- [ ] **Step 8 : créer le service local**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceModesPaiementLocal.cs` :

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IModePaiementRepository.</summary>
public sealed class ServiceModesPaiementLocal : IModePaiementRepository
{
    public async Task<IReadOnlyList<ModePaiementApiDto>> ObtenirModesPaiementAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalModePaiementRepository(contexte);
        var modes = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return modes.Select(m => new ModePaiementApiDto(m.Id, m.Code, m.Libelle, m.Systeme)).ToList();
    }
}
```

- [ ] **Step 9 : vérifier la compilation des deux projets**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client.Data` (net8.0)
Run: `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client` (net10.0)
Expected: 0 erreur sur les deux.

- [ ] **Step 10 : commit**

```bash
git add src/GenieSoft.Domain/Entities/ModePaiement.cs tests/GenieSoft.Domain.Tests/Entities/ModePaiementTests.cs \
        src/GenieSoft.Client/GenieSoft.Client.Data/LocalModePaiementRepository.cs \
        src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalModePaiementRepositoryTests.cs \
        src/GenieSoft.Client/GenieSoft.Client/Services/IModePaiementRepository.cs \
        src/GenieSoft.Client/GenieSoft.Client/Services/ServiceModesPaiementLocal.cs
git commit -m "feat(client): repository local et validation de bornes pour ModePaiement"
```

---

### Task 2: Echeancier — repository local, service, validation de domaine

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalEcheancierRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/IEcheancierRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEcheanciersLocal.cs`
- Modify: `src/GenieSoft.Domain/Entities/Echeancier.cs`
- Modify: `tests/GenieSoft.Domain.Tests/Entities/EcheancierTests.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalEcheancierRepositoryTests.cs`

**Interfaces:**
- Consumes : `GenieSoft.Domain.Entities.Echeancier` (ctor `(Guid etablissementId, Guid eleveId, Guid typeFraisId, Guid periodeFraisId, decimal montantTotal, DateTime? echeance)`, propriétés `MontantTotal/Echeance/MontantPaye/Solde/Statut`), `GenieSoft.Domain.Enums.StatutEcheancier` (`Actif, Solde, EnRetard`), `GenieSoft.Domain.Interfaces.IEcheancierRepository`.
- Produces : `GenieSoft.Client.Services.IEcheancierRepository.ObtenirEcheanciersAsync(CancellationToken) : Task<IReadOnlyList<EcheancierApiDto>>`, `EcheancierApiDto(Guid Id, Guid EleveId, Guid TypeFraisId, Guid PeriodeFraisId, decimal MontantTotal, DateTime? Echeance, decimal MontantPaye, decimal Solde, StatutEcheancierApi Statut)`, `StatutEcheancierApi` (`Actif, Solde, EnRetard`, même ordre que le domaine) — consommés par la Task 3 (`ServicePaiementsLocal`, pour la mutation) et la Task 4 (`FinancesViewModel`, pour le tableau et le formulaire).

- [ ] **Step 1 : écrire les tests de bornes qui échouent (RED)**

Ajouter à la fin de `tests/GenieSoft.Domain.Tests/Entities/EcheancierTests.cs` (avant l'accolade fermante) :

```csharp
    [Fact]
    public void Constructeur_refuse_un_montant_total_trop_grand()
    {
        Assert.Throws<DomainException>(() => new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 10_000_000_000m, null));
    }

    [Fact]
    public void Constructeur_accepte_un_montant_total_de_exactement_9_999_999_999_99()
    {
        var echeancier = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 9_999_999_999.99m, null);
        Assert.Equal(9_999_999_999.99m, echeancier.MontantTotal);
    }
```

- [ ] **Step 2 : lancer les tests, confirmer l'échec**

Run: `dotnet test tests/GenieSoft.Domain.Tests --filter "FullyQualifiedName~EcheancierTests"`
Expected: `Constructeur_refuse_un_montant_total_trop_grand` échoue (aucune exception levée), l'autre passe trivialement.

- [ ] **Step 3 : ajouter la borne au constructeur (GREEN)**

Dans `src/GenieSoft.Domain/Entities/Echeancier.cs`, ajouter juste après la vérification `montantTotal <= 0` existante :

```csharp
        if (montantTotal > 9_999_999_999.99m)
            throw new DomainException("Le montant total ne peut pas dépasser 9 999 999 999,99.");
```

- [ ] **Step 4 : relancer les tests, confirmer le succès**

Run: `dotnet test tests/GenieSoft.Domain.Tests --filter "FullyQualifiedName~EcheancierTests"`
Expected: PASS (13/13).

- [ ] **Step 5 : créer le repository local**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalEcheancierRepository.cs` :

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfEcheancierRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalEcheancierRepository : IEcheancierRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalEcheancierRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Echeancier?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Echeanciers.SingleOrDefaultAsync(e => e.Id == id && e.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Echeancier>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Echeanciers.Where(e => e.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Echeancier echeancier) => _contexte.Echeanciers.Add(echeancier);
}
```

- [ ] **Step 6 : test du repository (TDD)**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalEcheancierRepositoryTests.cs` :

```csharp
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalEcheancierRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localecheancier-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_uniquement_les_echeanciers_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var eleveId = Guid.NewGuid();
            var repository = new LocalEcheancierRepository(contexte);
            var echeancier = new Echeancier(etablissementId, eleveId, Guid.NewGuid(), Guid.NewGuid(), 50000m, new DateTime(2026, 10, 1));
            repository.Ajouter(echeancier);
            repository.Ajouter(new Echeancier(Guid.NewGuid(), eleveId, Guid.NewGuid(), Guid.NewGuid(), 30000m, null));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var echeanciers = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            var recu = Assert.Single(echeanciers);
            Assert.Equal(echeancier.Id, recu.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirParIdAsync_retourne_null_si_l_echeancier_appartient_a_un_autre_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalEcheancierRepository(contexte);
            var echeancier = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 50000m, null);
            repository.Ajouter(echeancier);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var recu = await repository.ObtenirParIdAsync(echeancier.Id, Guid.NewGuid(), TestContext.Current.CancellationToken);

            Assert.Null(recu);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
```

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~LocalEcheancierRepositoryTests"`
Expected: PASS (2/2).

- [ ] **Step 7 : créer le contrat Client.Services**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/IEcheancierRepository.cs` :

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Statut d'un échéancier. L'ordre DOIT rester identique à
/// GenieSoft.Domain.Enums.StatutEcheancier (cast direct entre les deux).</summary>
public enum StatutEcheancierApi
{
    Actif,
    Solde,
    EnRetard,
}

/// <summary>Abstraction des échéanciers de frais scolaires, lecture seule dans ce lot — aucun écran ne crée d'échéancier, seulement des paiements contre des échéanciers déjà existants.</summary>
public interface IEcheancierRepository
{
    Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct);
}

public sealed record EcheancierApiDto(
    Guid Id, Guid EleveId, Guid TypeFraisId, Guid PeriodeFraisId,
    decimal MontantTotal, DateTime? Echeance, decimal MontantPaye, decimal Solde, StatutEcheancierApi Statut);
```

- [ ] **Step 8 : créer le service local**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEcheanciersLocal.cs` :

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IEcheancierRepository.</summary>
public sealed class ServiceEcheanciersLocal : IEcheancierRepository
{
    public async Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEcheancierRepository(contexte);
        var echeanciers = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return echeanciers.Select(e => new EcheancierApiDto(
            e.Id, e.EleveId, e.TypeFraisId, e.PeriodeFraisId, e.MontantTotal, e.Echeance, e.MontantPaye, e.Solde, (StatutEcheancierApi)e.Statut)).ToList();
    }
}
```

- [ ] **Step 9 : vérifier la compilation des deux projets**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client.Data` (net8.0)
Run: `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client` (net10.0)
Expected: 0 erreur sur les deux.

- [ ] **Step 10 : commit**

```bash
git add src/GenieSoft.Domain/Entities/Echeancier.cs tests/GenieSoft.Domain.Tests/Entities/EcheancierTests.cs \
        src/GenieSoft.Client/GenieSoft.Client.Data/LocalEcheancierRepository.cs \
        src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalEcheancierRepositoryTests.cs \
        src/GenieSoft.Client/GenieSoft.Client/Services/IEcheancierRepository.cs \
        src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEcheanciersLocal.cs
git commit -m "feat(client): repository local et validation de bornes pour Echeancier"
```

---

### Task 3: Paiement + Recu — repositories locaux, service d'enregistrement, validation de domaine

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalPaiementRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalRecuRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/IPaiementRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServicePaiementsLocal.cs`
- Modify: `src/GenieSoft.Domain/Entities/Paiement.cs`
- Modify: `src/GenieSoft.Domain/Entities/Recu.cs`
- Modify: `tests/GenieSoft.Domain.Tests/Entities/PaiementTests.cs`
- Modify: `tests/GenieSoft.Domain.Tests/Entities/RecuTests.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalPaiementRepositoryTests.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalRecuRepositoryTests.cs`

**Interfaces:**
- Consumes : `GenieSoft.Domain.Entities.Paiement` (ctor `(Guid etablissementId, Guid eleveId, Guid echeancierId, decimal montant, DateTime datePaiement, Guid modePaiementId, string? referenceTransaction, Guid? enregistrePar)`, méthode `LierRecu(Guid recuId, DateTime maintenant)`), `GenieSoft.Domain.Entities.Recu` (ctor `(Guid etablissementId, string numeroRecu, Guid eleveId, Guid? paiementId, decimal montant, string? motif, DateTime dateEmission, Guid? emisPar)`), `GenieSoft.Domain.Entities.Echeancier.AppliquerPaiement(decimal montant, DateTime maintenant)` (lève `DomainException` AVANT toute mutation si `montant > Solde`), `GenieSoft.Domain.Entities.SyntheseFinanciereEleve` (ctor + méthode `Recalculer(decimal totalDu, decimal totalPaye, decimal soldeRestant, StatutPaiementEleve statutPaiement, DateTime maintenant)`), `GenieSoft.Domain.Enums.StatutPaiementEleve` (`AJour, Partiel, EnRetard, Solde`), `LocalEcheancierRepository`/`LocalSyntheseFinanciereEleveRepository` (Task 2, déjà existant), `SessionUtilisateur.UtilisateurId : Guid?`.
- Produces : `GenieSoft.Client.Services.IPaiementRepository.ObtenirPaiementsAsync(CancellationToken)`/`CreerPaiementAsync(CreerPaiementApiRequest, CancellationToken) : Task<Guid>`, `PaiementApiDto`, `CreerPaiementApiRequest(Guid EleveId, Guid EcheancierId, decimal Montant, DateTime DatePaiement, Guid ModePaiementId, string? ReferenceTransaction, string? MotifRecu)` — consommés par la Task 4 (`FinancesViewModel`).

- [ ] **Step 1 : écrire les tests de bornes qui échouent (RED) — Paiement**

Ajouter à la fin de `tests/GenieSoft.Domain.Tests/Entities/PaiementTests.cs` (avant l'accolade fermante) :

```csharp
    [Fact]
    public void Constructeur_refuse_un_montant_trop_grand()
    {
        Assert.Throws<DomainException>(() => new Paiement(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 10_000_000_000m, DateTime.UtcNow, Guid.NewGuid(), null, null));
    }

    [Fact]
    public void Constructeur_accepte_un_montant_de_exactement_9_999_999_999_99()
    {
        var paiement = new Paiement(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 9_999_999_999.99m, DateTime.UtcNow, Guid.NewGuid(), null, null);
        Assert.Equal(9_999_999_999.99m, paiement.Montant);
    }

    [Fact]
    public void Constructeur_refuse_une_reference_transaction_trop_longue()
    {
        var reference = new string('a', 101);
        Assert.Throws<DomainException>(() => new Paiement(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1000m, DateTime.UtcNow, Guid.NewGuid(), reference, null));
    }

    [Fact]
    public void Constructeur_accepte_une_reference_transaction_de_exactement_100_caracteres()
    {
        var reference = new string('a', 100);
        var paiement = new Paiement(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1000m, DateTime.UtcNow, Guid.NewGuid(), reference, null);
        Assert.Equal(reference, paiement.ReferenceTransaction);
    }
```

- [ ] **Step 2 : écrire les tests de bornes qui échouent (RED) — Recu**

Ajouter à la fin de `tests/GenieSoft.Domain.Tests/Entities/RecuTests.cs` (avant l'accolade fermante) :

```csharp
    [Fact]
    public void Constructeur_refuse_un_numero_recu_trop_long()
    {
        var numero = new string('a', 51);
        Assert.Throws<DomainException>(() => new Recu(Guid.NewGuid(), numero, Guid.NewGuid(), null, 1000m, null, DateTime.UtcNow, null));
    }

    [Fact]
    public void Constructeur_accepte_un_numero_recu_de_exactement_50_caracteres()
    {
        var numero = new string('a', 50);
        var recu = new Recu(Guid.NewGuid(), numero, Guid.NewGuid(), null, 1000m, null, DateTime.UtcNow, null);
        Assert.Equal(numero, recu.NumeroRecu);
    }

    [Fact]
    public void Constructeur_refuse_un_montant_trop_grand()
    {
        Assert.Throws<DomainException>(() => new Recu(Guid.NewGuid(), "REC-0010", Guid.NewGuid(), null, 10_000_000_000m, null, DateTime.UtcNow, null));
    }

    [Fact]
    public void Constructeur_refuse_un_motif_trop_long()
    {
        var motif = new string('a', 251);
        Assert.Throws<DomainException>(() => new Recu(Guid.NewGuid(), "REC-0011", Guid.NewGuid(), null, 1000m, motif, DateTime.UtcNow, null));
    }

    [Fact]
    public void Constructeur_accepte_un_motif_de_exactement_250_caracteres()
    {
        var motif = new string('a', 250);
        var recu = new Recu(Guid.NewGuid(), "REC-0012", Guid.NewGuid(), null, 1000m, motif, DateTime.UtcNow, null);
        Assert.Equal(motif, recu.Motif);
    }
```

- [ ] **Step 3 : lancer les tests, confirmer l'échec**

Run: `dotnet test tests/GenieSoft.Domain.Tests --filter "FullyQualifiedName~PaiementTests|FullyQualifiedName~RecuTests"`
Expected: les tests `_refuse_*_trop_*` échouent, les `_accepte_*` passent trivialement.

- [ ] **Step 4 : ajouter les bornes aux constructeurs (GREEN)**

Dans `src/GenieSoft.Domain/Entities/Paiement.cs`, ajouter juste après `if (montant <= 0) throw new DomainException(...)` existant :

```csharp
        if (montant > 9_999_999_999.99m)
            throw new DomainException("Le montant du paiement ne peut pas dépasser 9 999 999 999,99.");
        if (referenceTransaction is { Length: > 100 })
            throw new DomainException("La référence de transaction ne peut pas dépasser 100 caractères.");
```

Dans `src/GenieSoft.Domain/Entities/Recu.cs`, ajouter juste après les vérifications existantes (`numeroRecu`/`eleveId`/`montant`) :

```csharp
        if (numeroRecu.Length > 50)
            throw new DomainException("Le numéro de reçu ne peut pas dépasser 50 caractères.");
        if (montant > 9_999_999_999.99m)
            throw new DomainException("Le montant du reçu ne peut pas dépasser 9 999 999 999,99.");
        if (motif is { Length: > 250 })
            throw new DomainException("Le motif ne peut pas dépasser 250 caractères.");
```

Attention à l'ordre : ces nouveaux `if` doivent s'insérer AVANT les affectations (`Id = Guid.NewGuid(); ...`), au même endroit que les vérifications déjà présentes dans chaque constructeur.

- [ ] **Step 5 : relancer les tests, confirmer le succès**

Run: `dotnet test tests/GenieSoft.Domain.Tests --filter "FullyQualifiedName~PaiementTests|FullyQualifiedName~RecuTests"`
Expected: PASS (11/11 pour PaiementTests, 12/12 pour RecuTests).

- [ ] **Step 6 : créer les deux repositories locaux**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalPaiementRepository.cs` :

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfPaiementRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalPaiementRepository : IPaiementRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalPaiementRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Paiement?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Paiements.SingleOrDefaultAsync(p => p.Id == id && p.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Paiement>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Paiements.Where(p => p.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Paiement paiement) => _contexte.Paiements.Add(paiement);
}
```

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalRecuRepository.cs` :

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfRecuRepository (Infrastructure) — même contrat, même comportement. Composé uniquement en interne par ServicePaiementsLocal : aucune façade Client.Services publique n'existe pour Recu dans ce lot (aucun écran ne lit de reçu).</summary>
public sealed class LocalRecuRepository : IRecuRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalRecuRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Recu?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Recus.SingleOrDefaultAsync(r => r.Id == id && r.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Recu>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Recus.Where(r => r.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Recu recu) => _contexte.Recus.Add(recu);
}
```

- [ ] **Step 7 : tests des deux repositories (TDD)**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalPaiementRepositoryTests.cs` :

```csharp
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalPaiementRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localpaiement-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_uniquement_les_paiements_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalPaiementRepository(contexte);
            var paiement = new Paiement(etablissementId, Guid.NewGuid(), Guid.NewGuid(), 15000m, DateTime.UtcNow, Guid.NewGuid(), null, null);
            repository.Ajouter(paiement);
            repository.Ajouter(new Paiement(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 5000m, DateTime.UtcNow, Guid.NewGuid(), null, null));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var paiements = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            var recu = Assert.Single(paiements);
            Assert.Equal(paiement.Id, recu.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
```

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalRecuRepositoryTests.cs` :

```csharp
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalRecuRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localrecu-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_uniquement_les_recus_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalRecuRepository(contexte);
            var recu = new Recu(etablissementId, "REC-TEST-1", Guid.NewGuid(), null, 15000m, null, DateTime.UtcNow, null);
            repository.Ajouter(recu);
            repository.Ajouter(new Recu(Guid.NewGuid(), "REC-TEST-2", Guid.NewGuid(), null, 5000m, null, DateTime.UtcNow, null));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var recus = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            var trouve = Assert.Single(recus);
            Assert.Equal(recu.Id, trouve.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
```

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~LocalPaiementRepositoryTests|FullyQualifiedName~LocalRecuRepositoryTests"`
Expected: PASS (2/2).

- [ ] **Step 8 : créer le contrat Client.Services**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/IPaiementRepository.cs` :

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des paiements de frais scolaires, portée aujourd'hui uniquement par une implémentation locale (SQLite) — aucun écran HTTP n'a jamais existé pour ce domaine.</summary>
public interface IPaiementRepository
{
    Task<IReadOnlyList<PaiementApiDto>> ObtenirPaiementsAsync(CancellationToken ct);
    Task<Guid> CreerPaiementAsync(CreerPaiementApiRequest requete, CancellationToken ct);
}

public sealed record PaiementApiDto(
    Guid Id, Guid EleveId, Guid EcheancierId, decimal Montant, DateTime DatePaiement,
    Guid ModePaiementId, string? ReferenceTransaction, Guid? RecuId);

/// <param name="MotifRecu">Motif à inscrire sur le reçu généré (optionnel) — distinct de ReferenceTransaction (référence de transaction bancaire/mobile money). Non exposé dans le formulaire de ce lot (toujours null depuis FinancesViewModel), présent ici pour fidélité au contrat serveur (CreerPaiementRequeteApi).</param>
public sealed record CreerPaiementApiRequest(
    Guid EleveId, Guid EcheancierId, decimal Montant, DateTime DatePaiement,
    Guid ModePaiementId, string? ReferenceTransaction, string? MotifRecu);
```

- [ ] **Step 9 : créer le service local (la transaction complète)**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServicePaiementsLocal.cs` :

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IPaiementRepository. CreerPaiementAsync
/// reproduit fidèlement CreerPaiementHandler (Application, côté serveur) : applique
/// le paiement sur l'échéancier (lève DomainException AVANT toute mutation en cas de
/// surpaiement), crée le paiement et son reçu, recalcule la synthèse financière de
/// l'élève — le tout dans une seule transaction locale (un seul SaveChangesAsync).
///
/// Ne revérifie PAS l'existence de l'élève ni du mode de paiement (portée réduite
/// assumée, voir les Global Constraints du plan) : l'échéancier et le mode de
/// paiement viennent tous deux de collections déjà chargées localement par
/// FinancesViewModel.</summary>
public sealed class ServicePaiementsLocal : IPaiementRepository
{
    public async Task<IReadOnlyList<PaiementApiDto>> ObtenirPaiementsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPaiementRepository(contexte);
        var paiements = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return paiements.Select(p => new PaiementApiDto(
            p.Id, p.EleveId, p.EcheancierId, p.Montant, p.DatePaiement, p.ModePaiementId, p.ReferenceTransaction, p.RecuId)).ToList();
    }

    public async Task<Guid> CreerPaiementAsync(CreerPaiementApiRequest requete, CancellationToken ct)
    {
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var enregistrePar = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible d'enregistrer un paiement.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var echeanciers = new LocalEcheancierRepository(contexte);
        var paiements = new LocalPaiementRepository(contexte);
        var recus = new LocalRecuRepository(contexte);

        var echeancier = await echeanciers.ObtenirParIdAsync(requete.EcheancierId, etablissementId, ct)
            ?? throw new DomainException("Échéancier introuvable.");

        var maintenant = DateTime.UtcNow;

        // Lève DomainException AVANT toute mutation si le montant dépasse le solde — surpaiement refusé, même règle que CreerPaiementHandler/Echeancier.AppliquerPaiement.
        echeancier.AppliquerPaiement(requete.Montant, maintenant);

        var paiement = new Paiement(
            etablissementId, requete.EleveId, requete.EcheancierId, requete.Montant, requete.DatePaiement,
            requete.ModePaiementId, requete.ReferenceTransaction, enregistrePar);
        paiements.Ajouter(paiement);

        var numeroRecu = $"REC-{maintenant:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var recu = new Recu(etablissementId, numeroRecu, requete.EleveId, paiement.Id, requete.Montant, requete.MotifRecu, requete.DatePaiement, enregistrePar);
        recus.Ajouter(recu);
        paiement.LierRecu(recu.Id, maintenant);

        // Recalcul de la synthèse : même calcul que SyntheseFinanciereCalculateur.Calculer
        // (Application, côté serveur) — dupliqué ici plutôt que référencé, GenieSoft.Client
        // ne référence pas GenieSoft.Application (celui-ci dépend de MediatR/FluentValidation,
        // inutiles côté client).
        var tousEcheanciers = await echeanciers.ObtenirTousAsync(etablissementId, ct);
        var echeanciersEleve = tousEcheanciers.Where(e => e.EleveId == requete.EleveId).ToList();
        var totalDu = echeanciersEleve.Sum(e => e.MontantTotal);
        var totalPaye = echeanciersEleve.Sum(e => e.MontantPaye);
        var soldeRestant = Math.Max(0m, totalDu - totalPaye);
        var statut = totalDu == 0m || totalPaye == 0m
            ? StatutPaiementEleve.AJour
            : totalPaye >= totalDu ? StatutPaiementEleve.Solde : StatutPaiementEleve.Partiel;

        var syntheses = new LocalSyntheseFinanciereEleveRepository(contexte);
        var synthesesExistantes = await syntheses.ObtenirTousAsync(etablissementId, ct);
        var syntheseExistante = synthesesExistantes.FirstOrDefault(s => s.EleveId == requete.EleveId);
        if (syntheseExistante is null)
            syntheses.Ajouter(new SyntheseFinanciereEleve(etablissementId, requete.EleveId, totalDu, totalPaye, soldeRestant, statut));
        else
            syntheseExistante.Recalculer(totalDu, totalPaye, soldeRestant, statut, maintenant);

        await contexte.SaveChangesAsync(ct);

        return paiement.Id;
    }
}
```

- [ ] **Step 10 : vérifier la compilation des deux projets**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client.Data` (net8.0)
Run: `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client` (net10.0)
Expected: 0 erreur sur les deux.

- [ ] **Step 11 : commit**

```bash
git add src/GenieSoft.Domain/Entities/Paiement.cs src/GenieSoft.Domain/Entities/Recu.cs \
        tests/GenieSoft.Domain.Tests/Entities/PaiementTests.cs tests/GenieSoft.Domain.Tests/Entities/RecuTests.cs \
        src/GenieSoft.Client/GenieSoft.Client.Data/LocalPaiementRepository.cs \
        src/GenieSoft.Client/GenieSoft.Client.Data/LocalRecuRepository.cs \
        src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalPaiementRepositoryTests.cs \
        src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalRecuRepositoryTests.cs \
        src/GenieSoft.Client/GenieSoft.Client/Services/IPaiementRepository.cs \
        src/GenieSoft.Client/GenieSoft.Client/Services/ServicePaiementsLocal.cs
git commit -m "feat(client): enregistrement local d'un paiement (échéancier + reçu + synthèse), validation de bornes"
```

---

### Task 4: FinancesViewModel + PaiementLigne — reconstruction complète (C# uniquement)

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Finances/FinancesViewModel.cs` (réécriture complète)
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Finances/PaiementLigne.cs` (réécriture complète)

**Interfaces:**
- Consumes : `ISyntheseFinanciereRepository.ObtenirSynthesesFinancieresAsync` (déjà local, `SyntheseFinanciereApiDto(Guid Id, Guid EleveId, decimal TotalDu, decimal TotalPaye, decimal SoldeRestant, StatutPaiementEleveApi StatutPaiement)`), `IEleveRepository.ObtenirElevesAsync` (`EleveApiDto(Guid Id, string NumeroMatricule, string Prenom, string Nom, Guid StatutEleveId, bool Actif)`), `IInscriptionRepository.ObtenirInscriptionsAsync` (`InscriptionApiDto(Guid Id, Guid EleveId, Guid AnneeScolaireId, Guid ClasseId, TypeInscriptionApi TypeInscription, StatutInscriptionApi StatutInscription)`), `IClasseRepository.ObtenirClassesAsync` (`ClasseApiDto(Guid Id, string Nom, ...)`), `IAnneeScolaireRepository.ObtenirAnneesScolairesAsync` (`AnneeScolaireApiDto(Guid Id, string Libelle, DateTime DateDebut, DateTime DateFin)`), `IEcheancierRepository.ObtenirEcheanciersAsync` (Task 2), `IModePaiementRepository.ObtenirModesPaiementAsync` (Task 1), `IPaiementRepository.ObtenirPaiementsAsync`/`CreerPaiementAsync` (Task 3), `SessionUtilisateur.EstConnecte`, `AppelApiEchoueException`, `DomainException`.
- Produces : rien de nouveau consommé ailleurs (feuille de l'arbre de dépendances) — cette tâche ne change que ces deux fichiers.

**Décisions de conception, à appliquer telles quelles (déjà validées, ne pas re-décider) :**
1. **Résolution de la classe courante d'un élève** : aucun signal "année en cours" n'existe sur `AnneeScolaireApiDto` ni `InscriptionApiDto` — on prend l'inscription dont l'année scolaire a le `DateDebut` le plus récent parmi toutes les inscriptions de l'élève (simplification documentée, pas un flag serveur).
2. **Correspondance statut → classe de badge** : `AJour` et `Solde` → visuellement "bon état" (les deux signifient "rien à signaler") ; `Partiel` → "attention" ; `EnRetard` → "danger" (jamais produit aujourd'hui par le calcul serveur, mais mappé par cohérence si cela change un jour).
3. **Formatage FCFA** : `decimal.ToString("N0", CultureInfo.GetCultureInfo("fr-FR"))` puis `.Replace(' ', ' ')` (la culture fr-FR utilise l'espace insécable comme séparateur de milliers ; ce projet n'a pas encore de convertisseur FCFA partagé, voir le commentaire déjà présent dans l'ancien `PaiementLigne.cs`).
4. **Deux points d'entrée pour le même formulaire** : le bouton d'en-tête ouvre le formulaire avec un champ "Élève" visible (`AffichageChampEleve = true`) ; l'action de menu par ligne ouvre le même formulaire avec l'élève déjà déterminé (`AffichageChampEleve = false`), sans champ à remplir pour ça.

- [ ] **Step 1 : réécrire `PaiementLigne.cs`**

Remplacer entièrement le contenu de `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Finances/PaiementLigne.cs` par :

```csharp
using System;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Finances;

/// <summary>
/// Une ligne du tableau Finances — une par élève ayant une synthèse
/// financière (SyntheseFinanciereEleve, calculée côté serveur). Reconstruite
/// dans ce lot pour porter de vraies valeurs (plus de chaînes déjà
/// formatées) : voir la spec 2026-09-20-lot-3d-finances-design.md.
///
/// Statut : StatutPaiementEleveApi (domaine), pas un enum propre à l'écran
/// comme avant ce lot — 4 valeurs réelles (AJour/Partiel/EnRetard/Solde),
/// pas 3 inventées. Note assumée sur AJour : le calcul serveur
/// (SyntheseFinanciereCalculateur) classe aussi "AJour" un élève qui doit de
/// l'argent mais n'a encore rien payé (TotalPaye == 0) — pas seulement un
/// élève sans dette. Ce n'est pas un bug de cet écran, c'est le sens réel du
/// statut tel que le serveur le calcule aujourd'hui (aucune comparaison à
/// une date d'échéance n'existe encore).
/// </summary>
public partial class PaiementLigne : ObservableObject
{
    private static readonly CultureInfo CultureFcfa = CultureInfo.GetCultureInfo("fr-FR");

    public Guid EleveId { get; }
    public string Nom { get; }
    public string Initiales { get; }
    public string Matricule { get; }
    public string Classe { get; }
    public decimal TotalPaye { get; }
    public decimal TotalDu { get; }
    public decimal SoldeRestant { get; }
    public DateTime? Echeance { get; }
    public StatutPaiementEleveApi Statut { get; }

    /// <summary>Colonne "Payé / Dû", ex. "60 000 / 60 000 FCFA".</summary>
    public string PayeDuLibelle => $"{Formater(TotalPaye)} / {Formater(TotalDu)} FCFA";

    /// <summary>Colonne "Solde", ex. "0 FCFA".</summary>
    public string SoldeLibelle => $"{Formater(SoldeRestant)} FCFA";

    /// <summary>Colonne "Échéance" : "Réglée" si plus aucun solde, sinon la
    /// date de l'échéance non soldée la plus proche (ou "—" si aucune date
    /// connue).</summary>
    public string EcheanceLibelle => SoldeRestant <= 0m
        ? "Réglée"
        : Echeance?.ToString("d MMM yyyy", CultureFcfa) ?? "—";

    public string StatutLibelle => Statut switch
    {
        StatutPaiementEleveApi.AJour => "À jour",
        StatutPaiementEleveApi.Partiel => "Partiel",
        StatutPaiementEleveApi.EnRetard => "En retard",
        StatutPaiementEleveApi.Solde => "Soldé",
        _ => string.Empty,
    };

    /// <summary>AJour et Solde sont tous deux un "bon état" (rien à
    /// signaler) — voir la décision 2 du brief de cette tâche.</summary>
    public bool EstBonEtat => Statut is StatutPaiementEleveApi.AJour or StatutPaiementEleveApi.Solde;

    public bool EstPartiel => Statut == StatutPaiementEleveApi.Partiel;

    public bool EstEnRetard => Statut == StatutPaiementEleveApi.EnRetard;

    /// <summary>Condition de visibilité de l'item "Voir le reçu" du dropdown : visible seulement si au moins un paiement a été enregistré.</summary>
    public bool EstPaye => TotalPaye > 0m;

    /// <summary>Condition de visibilité de l'item "Envoyer un rappel" du dropdown : visible seulement si le paiement n'est pas à jour.</summary>
    public bool EstNonAJour => Statut != StatutPaiementEleveApi.AJour;

    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    public PaiementLigne(
        Guid eleveId, string nom, string initiales, string matricule, string classe,
        decimal totalPaye, decimal totalDu, decimal soldeRestant, DateTime? echeance, StatutPaiementEleveApi statut)
    {
        EleveId = eleveId;
        Nom = nom;
        Initiales = initiales;
        Matricule = matricule;
        Classe = classe;
        TotalPaye = totalPaye;
        TotalDu = totalDu;
        SoldeRestant = soldeRestant;
        Echeance = echeance;
        Statut = statut;
    }

    private static string Formater(decimal montant) => montant.ToString("N0", CultureFcfa).Replace(' ', ' ');
}
```

- [ ] **Step 2 : réécrire `FinancesViewModel.cs`**

Remplacer entièrement le contenu de `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Finances/FinancesViewModel.cs` par :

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

namespace GenieSoft.Client.ViewModels.Finances;

/// <summary>
/// Alimente FinancesView : le tableau des soldes par élève (reconstruit dans
/// ce lot pour fonctionner réellement, voir la spec
/// 2026-09-20-lot-3d-finances-design.md) et le formulaire "Enregistrer un
/// paiement" (deux points d'entrée : bouton d'en-tête avec sélection
/// d'élève, action de menu par ligne avec élève déjà déterminé).
/// </summary>
public partial class FinancesViewModel : ViewModelBase
{
    private readonly ISyntheseFinanciereRepository _serviceSyntheses;
    private readonly IEleveRepository _serviceEleves;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IClasseRepository _serviceClasses;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IEcheancierRepository _serviceEcheanciers;
    private readonly IModePaiementRepository _serviceModesPaiement;
    private readonly IPaiementRepository _servicePaiements;

    private IReadOnlyList<EleveApiDto> _eleves = [];
    private IReadOnlyList<InscriptionApiDto> _inscriptions = [];
    private IReadOnlyList<ClasseApiDto> _classes = [];
    private IReadOnlyList<AnneeScolaireApiDto> _anneesScolaires = [];
    private IReadOnlyList<EcheancierApiDto> _echeanciers = [];
    private Guid? _eleveCiblePourFormulaire;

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

    // ---------- Tableau principal ----------

    public ObservableCollection<PaiementLigne> Lignes { get; } = [];

    /// <summary>Champ de recherche de la barre d'outils : lié pour que la saisie fonctionne, mais ne filtre aucune ligne (aucun filtrage réel demandé dans ce lot, même limite assumée que sur d'autres écrans liste).</summary>
    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool FiltreStatutVisible { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    public bool BarreSelectionVisible => NombreSelectionnes > 0;

    public string TexteSelection => $"{NombreSelectionnes} élève(s) sélectionné(s)";

    public bool ToutSelectionne
    {
        get => Lignes.Count > 0 && Lignes.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in Lignes) ligne.EstSelectionne = value;
        }
    }

    // ---------- Formulaire "Enregistrer un paiement" ----------

    [ObservableProperty]
    public partial bool EstFormulaireOuvert { get; set; }

    /// <summary>true si ouvert via le bouton d'en-tête (le champ Élève est visible et à remplir) ; false si ouvert depuis l'action de menu d'une ligne (l'élève est déjà déterminé).</summary>
    [ObservableProperty]
    public partial bool AffichageChampEleve { get; set; }

    public ObservableCollection<EleveApiDto> ElevesDisponibles { get; } = [];

    [ObservableProperty]
    public partial EleveApiDto? EleveSelectionne { get; set; }

    [ObservableProperty]
    public partial string? EleveErreur { get; set; }

    public ObservableCollection<EcheancierApiDto> EcheanciersDisponibles { get; } = [];

    [ObservableProperty]
    public partial EcheancierApiDto? EcheancierSelectionne { get; set; }

    [ObservableProperty]
    public partial string? EcheancierErreur { get; set; }

    public ObservableCollection<ModePaiementApiDto> ModesPaiementDisponibles { get; } = [];

    [ObservableProperty]
    public partial ModePaiementApiDto? ModePaiementSelectionne { get; set; }

    [ObservableProperty]
    public partial string? ModePaiementErreur { get; set; }

    [ObservableProperty]
    public partial decimal? NouveauMontant { get; set; }

    [ObservableProperty]
    public partial string? MontantErreur { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? NouvelleDatePaiement { get; set; } = DateTimeOffset.Now.Date;

    [ObservableProperty]
    public partial string? DateErreur { get; set; }

    [ObservableProperty]
    public partial string NouvelleReferenceTransaction { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool EstEnregistrementEnCours { get; set; }

    [ObservableProperty]
    public partial string StatutFormulaire { get; set; } = string.Empty;

    partial void OnEleveSelectionneChanged(EleveApiDto? value) => RafraichirEcheanciersDisponibles(value?.Id);

    public FinancesViewModel()
        : this(
            new ServiceSynthesesFinancieresLocal(), new ServiceElevesLocal(), new ServiceInscriptionsLocal(),
            new ServiceClassesLocal(), new ServiceAnneesScolairesLocal(), new ServiceEcheanciersLocal(),
            new ServiceModesPaiementLocal(), new ServicePaiementsLocal())
    {
    }

    public FinancesViewModel(
        ISyntheseFinanciereRepository serviceSyntheses, IEleveRepository serviceEleves, IInscriptionRepository serviceInscriptions,
        IClasseRepository serviceClasses, IAnneeScolaireRepository serviceAnneesScolaires, IEcheancierRepository serviceEcheanciers,
        IModePaiementRepository serviceModesPaiement, IPaiementRepository servicePaiements)
    {
        _serviceSyntheses = serviceSyntheses;
        _serviceEleves = serviceEleves;
        _serviceInscriptions = serviceInscriptions;
        _serviceClasses = serviceClasses;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _serviceEcheanciers = serviceEcheanciers;
        _serviceModesPaiement = serviceModesPaiement;
        _servicePaiements = servicePaiements;
        _ = ChargerDonneesInitialesAsync();
    }

    private async Task ChargerDonneesInitialesAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter les finances.";
            EstChargement = false;
            return;
        }

        try
        {
            var syntheses = await _serviceSyntheses.ObtenirSynthesesFinancieresAsync(CancellationToken.None);
            _eleves = await _serviceEleves.ObtenirElevesAsync(CancellationToken.None);
            _inscriptions = await _serviceInscriptions.ObtenirInscriptionsAsync(CancellationToken.None);
            _classes = await _serviceClasses.ObtenirClassesAsync(CancellationToken.None);
            _anneesScolaires = await _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(CancellationToken.None);
            _echeanciers = await _serviceEcheanciers.ObtenirEcheanciersAsync(CancellationToken.None);
            var modesPaiement = await _serviceModesPaiement.ObtenirModesPaiementAsync(CancellationToken.None);

            ModesPaiementDisponibles.Clear();
            foreach (var mode in modesPaiement) ModesPaiementDisponibles.Add(mode);

            ElevesDisponibles.Clear();
            foreach (var eleve in _eleves.Where(e => e.Actif)) ElevesDisponibles.Add(eleve);

            ReconstruireLignes(syntheses);

            EstChargement = false;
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

    private void ReconstruireLignes(IReadOnlyList<SyntheseFinanciereApiDto> syntheses)
    {
        foreach (var ancienneLigne in Lignes) ancienneLigne.PropertyChanged -= SurChangementLigne;
        Lignes.Clear();

        foreach (var synthese in syntheses)
        {
            var eleve = _eleves.FirstOrDefault(e => e.Id == synthese.EleveId);
            if (eleve is null) continue;

            var classe = ResoudreClasseCourante(eleve.Id);
            var echeanceProche = _echeanciers
                .Where(e => e.EleveId == eleve.Id && e.Statut != StatutEcheancierApi.Solde && e.Echeance.HasValue)
                .OrderBy(e => e.Echeance)
                .Select(e => e.Echeance)
                .FirstOrDefault();

            var ligne = new PaiementLigne(
                eleve.Id, $"{eleve.Prenom} {eleve.Nom}", CalculerInitiales(eleve.Prenom, eleve.Nom), eleve.NumeroMatricule,
                classe?.Nom ?? "—", synthese.TotalPaye, synthese.TotalDu, synthese.SoldeRestant, echeanceProche, synthese.StatutPaiement);
            ligne.PropertyChanged += SurChangementLigne;
            Lignes.Add(ligne);
        }

        RecalculerSelection();
    }

    private void SurChangementLigne(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PaiementLigne.EstSelectionne)) RecalculerSelection();
    }

    /// <summary>Prend l'inscription dont l'année scolaire a la date de début
    /// la plus récente parmi toutes les inscriptions de l'élève — aucun
    /// signal "année en cours" n'existe sur AnneeScolaireApiDto/
    /// InscriptionApiDto (décision 1 du brief de cette tâche).</summary>
    private ClasseApiDto? ResoudreClasseCourante(Guid eleveId)
    {
        var inscriptionRecente = _inscriptions
            .Where(i => i.EleveId == eleveId)
            .Select(i => (Inscription: i, Annee: _anneesScolaires.FirstOrDefault(a => a.Id == i.AnneeScolaireId)))
            .Where(x => x.Annee is not null)
            .OrderByDescending(x => x.Annee!.DateDebut)
            .Select(x => x.Inscription)
            .FirstOrDefault();

        return inscriptionRecente is null ? null : _classes.FirstOrDefault(c => c.Id == inscriptionRecente.ClasseId);
    }

    private void RecalculerSelection()
    {
        NombreSelectionnes = Lignes.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    [RelayCommand]
    private void RetirerFiltreStatut() => FiltreStatutVisible = false;

    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var ligne in Lignes) ligne.EstSelectionne = false;
    }

    [RelayCommand]
    private void OuvrirFormulaireGlobal()
    {
        AffichageChampEleve = true;
        _eleveCiblePourFormulaire = null;
        EstFormulaireOuvert = true;
    }

    [RelayCommand]
    private void OuvrirFormulairePourEleve(PaiementLigne ligne)
    {
        AffichageChampEleve = false;
        _eleveCiblePourFormulaire = ligne.EleveId;
        RafraichirEcheanciersDisponibles(ligne.EleveId);
        EstFormulaireOuvert = true;
    }

    private void RafraichirEcheanciersDisponibles(Guid? eleveId)
    {
        EcheancierSelectionne = null;
        EcheanciersDisponibles.Clear();
        if (eleveId is null) return;

        var echeanciers = _echeanciers
            .Where(e => e.EleveId == eleveId && e.Statut != StatutEcheancierApi.Solde)
            .OrderBy(e => e.Echeance);
        foreach (var echeancier in echeanciers) EcheanciersDisponibles.Add(echeancier);
    }

    [RelayCommand]
    private void FermerFormulaire()
    {
        EstFormulaireOuvert = false;
        EleveSelectionne = null;
        EcheancierSelectionne = null;
        ModePaiementSelectionne = null;
        NouveauMontant = null;
        NouvelleDatePaiement = DateTimeOffset.Now.Date;
        NouvelleReferenceTransaction = string.Empty;
        EleveErreur = null;
        EcheancierErreur = null;
        ModePaiementErreur = null;
        MontantErreur = null;
        DateErreur = null;
        StatutFormulaire = string.Empty;
        _eleveCiblePourFormulaire = null;
        EcheanciersDisponibles.Clear();
    }

    [RelayCommand]
    private async Task EnregistrerPaiement()
    {
        EleveErreur = AffichageChampEleve && EleveSelectionne is null ? "L'élève est obligatoire." : null;
        EcheancierErreur = EcheancierSelectionne is null ? "L'échéancier est obligatoire." : null;
        ModePaiementErreur = ModePaiementSelectionne is null ? "Le mode de paiement est obligatoire." : null;
        MontantErreur = NouveauMontant is null || NouveauMontant <= 0
            ? "Le montant doit être strictement positif."
            : EcheancierSelectionne is not null && NouveauMontant > EcheancierSelectionne.Solde
                ? $"Le montant dépasse le solde restant ({EcheancierSelectionne.Solde:N0} FCFA)."
                : null;
        DateErreur = NouvelleDatePaiement is null ? "La date est obligatoire." : null;

        if (EleveErreur is not null || EcheancierErreur is not null || ModePaiementErreur is not null || MontantErreur is not null || DateErreur is not null)
        {
            StatutFormulaire = "Corrigez les champs en rouge avant d’enregistrer";
            return;
        }

        var eleveId = AffichageChampEleve ? EleveSelectionne!.Id : _eleveCiblePourFormulaire!.Value;

        EstEnregistrementEnCours = true;
        StatutFormulaire = "Enregistrement…";
        try
        {
            var requete = new CreerPaiementApiRequest(
                eleveId, EcheancierSelectionne!.Id, NouveauMontant!.Value, NouvelleDatePaiement!.Value.Date,
                ModePaiementSelectionne!.Id,
                string.IsNullOrWhiteSpace(NouvelleReferenceTransaction) ? null : NouvelleReferenceTransaction,
                MotifRecu: null);
            await _servicePaiements.CreerPaiementAsync(requete, CancellationToken.None);

            var syntheses = await _serviceSyntheses.ObtenirSynthesesFinancieresAsync(CancellationToken.None);
            _echeanciers = await _serviceEcheanciers.ObtenirEcheanciersAsync(CancellationToken.None);
            ReconstruireLignes(syntheses);
            FermerFormulaire();
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = ex.Message;
        }
        catch (DomainException ex)
        {
            StatutFormulaire = ex.Message;
        }
        finally
        {
            EstEnregistrementEnCours = false;
        }
    }

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }
}
```

- [ ] **Step 3 : vérifier la compilation (net10.0 — l'AXAML référence encore l'ancienne forme, des erreurs AVLN2000 dans FinancesView.axaml sont ATTENDUES et normales à ce stade, résolues par la Task 5 ; seules des erreurs CS#### dans FinancesViewModel.cs/PaiementLigne.cs seraient un problème)**

Run: `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client`
Expected: des erreurs `AVLN2000` dans `FinancesView.axaml` (état intermédiaire attendu, comme au lot 3c Task 4/5), zéro erreur `CS####`.

- [ ] **Step 4 : commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Finances/FinancesViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Finances/PaiementLigne.cs
git commit -m "feat(client): reconstruit FinancesViewModel (tableau réel + formulaire de paiement)"
```

---

### Task 5: FinancesView.axaml — câblage réel (AXAML uniquement)

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Views/Finances/FinancesView.axaml`

**Interfaces:**
- Consumes : tous les membres publics de `FinancesViewModel`/`PaiementLigne` posés à la Task 4 (compilation validée par les *compiled bindings* `x:DataType` — toute faute de frappe dans un chemin de binding empêche `~/.dotnet/dotnet build` de réussir).

**Étapes, dans l'ordre du fichier existant (578 lignes avant cette tâche) :**

- [ ] **Step 1 : ajouter le bloc chargement/erreur, même patron que PresencesView.axaml/NotesView.axaml**

Le fichier a la structure `<ScrollViewer><Border MaxWidth=... HorizontalAlignment="Center"><Border.Padding>...</Border.Padding><StackPanel>` puis, juste après cette balise `<StackPanel>` ouvrante, le commentaire `<!-- .page-header (finances.html:78-86)... -->` suivi de `<controls:PageHeader Title="Finances">`. Insérer le bloc suivant juste après cette `<StackPanel>` ouvrante et avant ce commentaire :

```xml
        <StackPanel IsVisible="{Binding EstChargement}" Orientation="Horizontal"
                    Spacing="{DynamicResource Space2}" HorizontalAlignment="Center">
          <StackPanel.Margin>
            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnMargeHaute}" ConverterParameter="Space8" />
          </StackPanel.Margin>
          <controls:Spinner />
          <TextBlock Classes="small" Text="Chargement…" VerticalAlignment="Center" />
        </StackPanel>

        <controls:EmptyState IsVisible="{Binding AErreur}"
                              Icon="{DynamicResource IconAlertCircle}"
                              Title="Impossible de charger les finances"
                              Text="{Binding ErreurChargement}" />

        <StackPanel IsVisible="{Binding EstPret}">
```

Puis, juste avant la fermeture `</StackPanel></Border></ScrollViewer></UserControl>` finale du fichier, ajouter un `</StackPanel>` supplémentaire pour refermer ce wrapper — il doit envelopper la TOTALITÉ du contenu existant (en-tête, cartes de stats, barre d'outils, tableau, pagination, barre de sélection groupée), à l'identique du patron déjà posé au lot 3c (`NotesView.axaml`, `IsVisible="{Binding EstPret}"` enveloppant tout le corps de l'onglet).

- [ ] **Step 2 : câbler le bouton d'en-tête "Enregistrer un paiement"**

Remplacer :
```xml
            <Button Classes="primary">
              <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
                <controls:Icon Data="{DynamicResource IconPlus}" Size="{DynamicResource IconSm}" />
                <TextBlock Text="Enregistrer un paiement" />
              </StackPanel>
            </Button>
```
par :
```xml
            <Button Classes="primary" Command="{Binding OuvrirFormulaireGlobalCommand}">
              <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
                <controls:Icon Data="{DynamicResource IconPlus}" Size="{DynamicResource IconSm}" />
                <TextBlock Text="Enregistrer un paiement" />
              </StackPanel>
            </Button>
```
Et retirer le commentaire XML "Bouton 'Enregistrer un paiement' INERTE : cible #modal-paiement..." (lignes 96-100) — il ne décrit plus l'état réel après cette tâche.

- [ ] **Step 3 : nommer le ListBox et câbler l'action de menu par ligne**

Ajouter `x:Name="ListePaiements"` au `<ListBox ItemsSource="{Binding Lignes}" ...>` existant (ligne 329).

Remplacer le bouton "Enregistrer un paiement" du dropdown par ligne :
```xml
                                <Button Classes="dropdown-item">
                                  <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
                                    <controls:Icon Data="{DynamicResource IconWallet}" />
                                    <TextBlock Text="Enregistrer un paiement" />
                                  </StackPanel>
                                </Button>
```
par :
```xml
                                <Button Classes="dropdown-item"
                                        Command="{Binding ((vm:FinancesViewModel)DataContext).OuvrirFormulairePourEleveCommand, ElementName=ListePaiements}"
                                        CommandParameter="{Binding}">
                                  <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
                                    <controls:Icon Data="{DynamicResource IconWallet}" />
                                    <TextBlock Text="Enregistrer un paiement" />
                                  </StackPanel>
                                </Button>
```

Ne PAS toucher le bouton "Voir le reçu" (reste inerte, hors périmètre — voir la spec) ni "Envoyer un rappel" (idem).

- [ ] **Step 4 : remplacer le badge à 3 classes par les 3 classes réelles du domaine**

Remplacer :
```xml
                        <controls:Badge Classes.success="{Binding EstAJour}"
                                        Classes.warn="{Binding EstEnRetard}"
                                        Classes.danger="{Binding EstImpaye}"
                                        Content="{Binding StatutLibelle}" />
```
par :
```xml
                        <controls:Badge Classes.success="{Binding EstBonEtat}"
                                        Classes.warn="{Binding EstPartiel}"
                                        Classes.danger="{Binding EstEnRetard}"
                                        Content="{Binding StatutLibelle}" />
```

- [ ] **Step 5 : mettre à jour le commentaire de tête du fichier**

Le commentaire XML en tête de fichier (lignes 7-24) décrit un écran figé avec un modal hors périmètre — le remplacer par une description fidèle à l'état réel (tableau réel construit depuis les synthèses financières, formulaire de paiement inline avec deux points d'entrée, "Voir le reçu"/"Envoyer un rappel" toujours inertes), dans le même style que les commentaires de tête déjà mis à jour à la Task 4/5 du lot 3c (`NotesView.axaml`).

- [ ] **Step 6 : ajouter le formulaire "Enregistrer un paiement"**

Juste après le `<StackPanel IsVisible="{Binding EstPret}">` ouvert au Step 1 et avant le `<controls:PageHeader Title="Finances">` existant, insérer :

```xml
        <Border IsVisible="{Binding EstFormulaireOuvert}"
                Background="{DynamicResource SurfaceBrush}"
                BorderBrush="{DynamicResource LineBrush}"
                BorderThickness="1"
                CornerRadius="{DynamicResource RadiusCard}">
          <Border.Padding>
            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space6,Space6" />
          </Border.Padding>
          <Border.Margin>
            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnMargeBasse}" ConverterParameter="Space4" />
          </Border.Margin>
          <StackPanel Spacing="{DynamicResource Space4}">
            <TextBlock Text="Enregistrer un paiement" FontWeight="{DynamicResource WeightSemibold}" />

            <controls:Field Label="Élève" Error="{Binding EleveErreur}" IsRequired="True" IsVisible="{Binding AffichageChampEleve}">
              <ComboBox ItemsSource="{Binding ElevesDisponibles}"
                        SelectedItem="{Binding EleveSelectionne}"
                        PlaceholderText="Sélectionner…"
                        HorizontalAlignment="Stretch">
                <ComboBox.ItemTemplate>
                  <DataTemplate DataType="services:EleveApiDto">
                    <TextBlock>
                      <TextBlock.Text>
                        <MultiBinding StringFormat="{}{0} {1} ({2})">
                          <Binding Path="Prenom" />
                          <Binding Path="Nom" />
                          <Binding Path="NumeroMatricule" />
                        </MultiBinding>
                      </TextBlock.Text>
                    </TextBlock>
                  </DataTemplate>
                </ComboBox.ItemTemplate>
              </ComboBox>
            </controls:Field>

            <controls:Field Label="Échéancier à payer" Error="{Binding EcheancierErreur}" IsRequired="True">
              <ComboBox ItemsSource="{Binding EcheanciersDisponibles}"
                        SelectedItem="{Binding EcheancierSelectionne}"
                        PlaceholderText="Sélectionner…"
                        HorizontalAlignment="Stretch">
                <ComboBox.ItemTemplate>
                  <DataTemplate DataType="services:EcheancierApiDto">
                    <TextBlock>
                      <TextBlock.Text>
                        <MultiBinding StringFormat="{}{0:N0} FCFA restants — échéance {1:d}">
                          <Binding Path="Solde" />
                          <Binding Path="Echeance" />
                        </MultiBinding>
                      </TextBlock.Text>
                    </TextBlock>
                  </DataTemplate>
                </ComboBox.ItemTemplate>
              </ComboBox>
            </controls:Field>

            <Grid ColumnDefinitions="*,*" ColumnSpacing="{DynamicResource Space4}">
              <controls:Field Grid.Column="0" Label="Mode de paiement" Error="{Binding ModePaiementErreur}" IsRequired="True">
                <ComboBox ItemsSource="{Binding ModesPaiementDisponibles}"
                          SelectedItem="{Binding ModePaiementSelectionne}"
                          PlaceholderText="Sélectionner…"
                          HorizontalAlignment="Stretch">
                  <ComboBox.ItemTemplate>
                    <DataTemplate DataType="services:ModePaiementApiDto">
                      <TextBlock Text="{Binding Libelle}" />
                    </DataTemplate>
                  </ComboBox.ItemTemplate>
                </ComboBox>
              </controls:Field>
              <controls:Field Grid.Column="1" Label="Montant (FCFA)" Error="{Binding MontantErreur}" IsRequired="True">
                <NumericUpDown Value="{Binding NouveauMontant}" Minimum="0" Maximum="9999999999.99" Increment="1000" FormatString="0" />
              </controls:Field>
            </Grid>

            <Grid ColumnDefinitions="*,*" ColumnSpacing="{DynamicResource Space4}">
              <controls:Field Grid.Column="0" Label="Date" Error="{Binding DateErreur}" IsRequired="True">
                <DatePicker SelectedDate="{Binding NouvelleDatePaiement}" HorizontalAlignment="Stretch" />
              </controls:Field>
              <controls:Field Grid.Column="1" Label="Référence de transaction">
                <TextBox Text="{Binding NouvelleReferenceTransaction}" />
              </controls:Field>
            </Grid>

            <StackPanel Orientation="Horizontal" HorizontalAlignment="Right" Spacing="{DynamicResource Space2}">
              <TextBlock Text="{Binding StatutFormulaire}" VerticalAlignment="Center" Classes="xs" />
              <Button Classes="ghost sm" Content="Annuler" Command="{Binding FermerFormulaireCommand}" />
              <Button Classes="primary sm" Content="Enregistrer" Command="{Binding EnregistrerPaiementCommand}" IsEnabled="{Binding !EstEnregistrementEnCours}" />
            </StackPanel>
          </StackPanel>
        </Border>
```

Ajouter `xmlns:services="using:GenieSoft.Client.Services"` aux attributs du `<UserControl>` en tête de fichier (à côté de `xmlns:vm="using:GenieSoft.Client.ViewModels.Finances"`) — nécessaire pour les `DataType="services:..."` ci-dessus, même import que `NotesView.axaml` depuis le lot 3c.

`RessourcesEnEpaisseurHorizontaleVerticale` (2 paramètres, horizontal puis vertical) est le convertisseur déjà utilisé ailleurs dans le projet pour un `Border.Padding` — confirmé par lecture directe de `ParametresView.axaml`. Aucun convertisseur à un seul paramètre "padding égal sur les 4 côtés" n'existe dans ce projet ; `"Space6,Space6"` (même valeur des deux côtés) en tient lieu.

- [ ] **Step 7 : vérifier la compilation**

Run: `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client`
Expected: 0 erreur (ni `AVLN2000` ni `CS####`).

- [ ] **Step 8 : relecture manuelle exhaustive des chemins de binding**

Relire `FinancesView.axaml` intégralement et vérifier, pour chaque `{Binding ...}` du fichier (nouveau ou déjà existant), qu'il correspond à un membre réel de `FinancesViewModel`/`PaiementLigne`/`EleveApiDto`/`EcheancierApiDto`/`ModePaiementApiDto` — même démarche que la Task 5 du lot 3c (les *compiled bindings* détectent une propriété inexistante à la compilation, mais pas un `CommandParameter` du mauvais type ou un chemin de `MultiBinding` mal formé). Documenter dans le rapport de tâche, comme au lot 3c, les limites résiduelles qu'un agent sans outil GUI ne peut pas vérifier (mise en page réelle, bascule `IsVisible` à l'exécution entre formulaire ouvert/fermé, aller-retour `NumericUpDown`/`decimal?`, fiabilité de `ComboBox.SelectedItem` par égalité de référence) — signalées, pas cachées.

- [ ] **Step 9 : commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Views/Finances/FinancesView.axaml
git commit -m "feat(client): câble FinancesView.axaml sur le FinancesViewModel reconstruit"
```

---

### Task 6: Preuve bout-en-bout

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Consumes : `LocalEcheancierRepository`/`LocalPaiementRepository`/`LocalRecuRepository`/`LocalSyntheseFinanciereEleveRepository` (Tasks 2/3, déjà existant pour ce dernier), `Echeancier.AppliquerPaiement`, `Paiement.LierRecu`, `MoteurSynchronisation.SynchroniserAsync`, `CreerStatutEleveRequeteApi`/`CreerEleveRequeteApi` (déjà utilisés ailleurs dans ce fichier), `CreerModePaiementRequeteApi` (`GenieSoft.Api.Controllers`, Code+Libelle).
- Produces : rien de nouveau consommé ailleurs — dernière tâche du lot.

**Note de conception** : `TypeFrais`/`PeriodeFrais` n'ont aucun endpoint Api de création (vérifié : aucun contrôleur `TypeFrais`/`PeriodeFrais` n'existe) — même situation déjà rencontrée dans ce fichier pour `TypeFrais` au test `Un_type_frais_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil` (ligne ~297) : créés directement via le `DbSet` du contexte local, synchronisés une première fois, puis leur `Id` (maintenant connu du serveur) sert de clé étrangère pour l'`Echeancier`. Ce test suit le même principe. Le test travaille au niveau repository (comme tous les tests de ce fichier), pas au niveau `ServicePaiementsLocal` : il reproduit manuellement la même séquence de mutations que `CreerPaiementAsync` (Task 3) pour prouver que la SYNCHRONISATION des 4 entités touchées (Echeancier modifié, Paiement, Recu, SyntheseFinanciereEleve) fonctionne — la logique métier de `CreerPaiementAsync` elle-même est déjà couverte par les tests de domaine des Tasks 1-3.

- [ ] **Step 1 : écrire le test**

Ajouter à la fin de la classe `SynchronisationBoutEnBoutTests` (juste avant l'accolade fermante finale du fichier, après le dernier test existant) :

```csharp
    [Fact]
    public async Task Un_paiement_et_son_echeancier_crees_via_le_repository_local_se_synchronisent_et_restent_coherents()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatutEleve = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"ACTIF-{suffixe}", "Actif"), TestContext.Current.CancellationToken);
        reponseStatutEleve.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatutEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi($"NE-{suffixe}", "Test", "Finances", new DateTime(2012, 1, 1), statutEleveId, null), TestContext.Current.CancellationToken);
        reponseEleve.EnsureSuccessStatusCode();
        var eleveId = await reponseEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseModePaiement = await client.PostAsJsonAsync("/api/modes-paiement", new CreerModePaiementRequeteApi($"ESPECES-{suffixe}", "Espèces"), TestContext.Current.CancellationToken);
        reponseModePaiement.EnsureSuccessStatusCode();
        var modePaiementId = await reponseModePaiement.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var moteurA = new MoteurSynchronisation(contexteA);

        // TypeFrais/PeriodeFrais n'ont pas d'endpoint Api de création (même situation que TypeFrais plus haut dans ce fichier) : créés directement, synchronisés une première fois pour exister côté serveur avant que l'Echeancier ne les référence.
        var typeFrais = new GenieSoft.Domain.Entities.TypeFrais($"Frais-{suffixe}", $"FRAIS-{suffixe}", obligatoire: true, recurrent: false, montantDefaut: null, systeme: false, etablissementId);
        var periodeFrais = new GenieSoft.Domain.Entities.PeriodeFrais($"PERIODE-{suffixe}", $"Periode {suffixe}", systeme: false, etablissementId);
        contexteA.TypesFrais.Add(typeFrais);
        contexteA.PeriodesFrais.Add(periodeFrais);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var resultatSeed = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(2, resultatSeed.EnvoyesAvecSucces);
        Assert.Equal(0, resultatSeed.Conflits);

        // Échéancier + paiement + reçu + synthèse : même séquence de mutations que ServicePaiementsLocal.CreerPaiementAsync (Task 3), dans la même base locale.
        var repositoryEcheancierA = new LocalEcheancierRepository(contexteA);
        var echeancier = new GenieSoft.Domain.Entities.Echeancier(etablissementId, eleveId, typeFrais.Id, periodeFrais.Id, 50000m, new DateTime(2025, 12, 1));
        var echeancierIdCreeParA = echeancier.Id;
        repositoryEcheancierA.Ajouter(echeancier);

        var maintenant = DateTime.UtcNow;
        echeancier.AppliquerPaiement(20000m, maintenant);

        var repositoryPaiementA = new LocalPaiementRepository(contexteA);
        var paiement = new GenieSoft.Domain.Entities.Paiement(etablissementId, eleveId, echeancierIdCreeParA, 20000m, maintenant, modePaiementId, "TXN-TEST", enregistrePar: null);
        var paiementIdCreeParA = paiement.Id;
        repositoryPaiementA.Ajouter(paiement);

        var repositoryRecuA = new LocalRecuRepository(contexteA);
        var recu = new GenieSoft.Domain.Entities.Recu(etablissementId, $"REC-{suffixe}", eleveId, paiementIdCreeParA, 20000m, null, maintenant, null);
        var recuIdCreeParA = recu.Id;
        repositoryRecuA.Ajouter(recu);
        paiement.LierRecu(recuIdCreeParA, maintenant);

        var repositorySyntheseA = new LocalSyntheseFinanciereEleveRepository(contexteA);
        repositorySyntheseA.Ajouter(new GenieSoft.Domain.Entities.SyntheseFinanciereEleve(
            etablissementId, eleveId, totalDu: 50000m, totalPaye: 20000m, soldeRestant: 30000m, GenieSoft.Domain.Enums.StatutPaiementEleve.Partiel));

        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var resultatPaiement = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(4, resultatPaiement.EnvoyesAvecSucces);
        Assert.Equal(0, resultatPaiement.Conflits);

        // Appareil B : synchronise, doit recevoir les 4 entités et les retrouver cohérentes entre elles.
        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryEcheancierB = new LocalEcheancierRepository(contexteB);
        var echeancierRecu = await repositoryEcheancierB.ObtenirParIdAsync(echeancierIdCreeParA, etablissementId, TestContext.Current.CancellationToken);
        Assert.NotNull(echeancierRecu);
        Assert.Equal(20000m, echeancierRecu!.MontantPaye);
        Assert.Equal(30000m, echeancierRecu.Solde);
        Assert.Equal(GenieSoft.Domain.Enums.StatutEcheancier.Actif, echeancierRecu.Statut);

        var repositoryPaiementB = new LocalPaiementRepository(contexteB);
        var paiementsRecusParB = await repositoryPaiementB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var paiementRecu = Assert.Single(paiementsRecusParB);
        Assert.Equal(paiementIdCreeParA, paiementRecu.Id);
        Assert.Equal(recuIdCreeParA, paiementRecu.RecuId);

        var repositoryRecuB = new LocalRecuRepository(contexteB);
        var recusRecusParB = await repositoryRecuB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var recuRecu = Assert.Single(recusRecusParB);
        Assert.Equal($"REC-{suffixe}", recuRecu.NumeroRecu);

        var repositorySyntheseB = new LocalSyntheseFinanciereEleveRepository(contexteB);
        var synthesesRecuesParB = await repositorySyntheseB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var syntheseRecue = Assert.Single(synthesesRecuesParB);
        Assert.Equal(30000m, syntheseRecue.SoldeRestant);
        Assert.Equal(GenieSoft.Domain.Enums.StatutPaiementEleve.Partiel, syntheseRecue.StatutPaiement);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }
```

- [ ] **Step 2 : lancer le test**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~Un_paiement_et_son_echeancier"`
Expected: PASS (1/1).

- [ ] **Step 3 : lancer la suite complète du projet (pas de régression)**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: tous les tests passent (aucune régression sur les tests existants du fichier).

- [ ] **Step 4 : commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "test(client): prouve que le domaine Finances (échéancier + paiement + reçu + synthèse) fonctionne offline-first de bout en bout"
```
