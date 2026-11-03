# Salaires des enseignants — plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** définir un salaire prévu (mensuel ou horaire) par enseignant et payer les salaires comme des dépenses, avec un onglet « Salaires » dans Finances.

**Architecture:** nouvelle entité synchronisée `RemunerationEnseignant` (une par enseignant, `Id == EnseignantId`) ; la `Depense` existante gagne `EnseignantId`, `MoisPaye`, `NombreHeures`, liés à une catégorie système fixe « Salaires des enseignants » posée par migration. Le poste écrit en local (services `*Local` gardés par `GardeDroits`), le serveur revérifie au push ; lecture limitée par `depense.consulter`.

**Tech Stack:** .NET 10, EF Core (PostgreSQL serveur, SQLite poste), MediatR/FluentValidation, Avalonia + CommunityToolkit.Mvvm, xUnit + Moq.

**Spec:** `docs/superpowers/specs/2026-11-03-salaires-enseignants-design.md`

## Global Constraints

- Droits : voir = `depense.consulter` ; définir un salaire prévu et payer = `depense.creer` ; annuler = `depense.annuler`. Aucun nouveau code de permission.
- `Montant` de la rémunération : decimal(12,2), > 0. `NombreHeures` : decimal(6,2), de 0 à 400. `MoisPaye` : premier jour du mois, UTC.
- `EnseignantId` renseigné sur une dépense ⇔ catégorie `CategorieDepense.IdSalairesEnseignants` ; `MoisPaye` alors obligatoire ; `NombreHeures` seulement avec `EnseignantId`.
- Un seul salaire prévu par enseignant : **précision d'implémentation** — l'identifiant de la ligne est celui de l'enseignant (`Id == EnseignantId`). Deux postes hors ligne qui créent la même rémunération tombent sur la même ligne au serveur (la 2e création reçoit « Applique » sans doublon) au lieu de bloquer la file d'envoi sur un index unique.
- Les messages vus par l'utilisateur sont en français ; montants affichés au format `150 000 FCFA`.
- `dotnet` : `~/.dotnet/dotnet` ; pour `dotnet ef`, d'abord `export DOTNET_ROOT=$HOME/.dotnet PATH=$HOME/.dotnet:$PATH`.
- Commits locaux uniquement, ajout de fichiers par chemin explicite (jamais `git add -A` : eCryptfs signale de faux fichiers modifiés), message terminé par `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Aucun push.
- Avant la tâche 7 (écrans), section 3 de `COLLABORATEUR-DEMARRAGE.md` mise à jour (exception de zone Saino Kader). Chaque commit est consigné en section 7 et dans `PLAN/PROGRESSION.md` (tâche 9).
- Un seul lancement filtré par série de tests ; pas de relance « pour vérifier la stabilité ».

---

## Structure des fichiers

| Fichier | Rôle |
|---|---|
| `src/GenieSoft.Domain/Enums/ModeRemuneration.cs` (nouveau) | `Mensuel = 1`, `Horaire = 2` |
| `src/GenieSoft.Domain/Entities/RemunerationEnseignant.cs` (nouveau) | salaire prévu, règles |
| `src/GenieSoft.Domain/Entities/Depense.cs` | trois champs, règle `VerifierSalaire` |
| `src/GenieSoft.Domain/Entities/CategorieDepense.cs` | constante `IdSalairesEnseignants` |
| `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs` | enregistre `RemunerationEnseignant` |
| `src/GenieSoft.Persistence.Commun/Configurations/RemunerationEnseignantConfiguration.cs` (nouveau) | table `remuneration_enseignant` |
| `src/GenieSoft.Persistence.Commun/Configurations/DepenseConfiguration.cs`, `CategorieDepenseConfiguration.cs` | colonnes, clé étrangère, `HasData` |
| `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs`, `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs` | `DbSet`, configuration (poste) |
| Migrations `SalairesEnseignants` (serveur et poste) | schéma + catégorie |
| `src/GenieSoft.Application/Synchronisation/...` | lecture, envoi, revérification |
| `src/GenieSoft.Application/Depenses/...`, `src/GenieSoft.Api/Controllers/DepensesController.cs` | `POST api/depenses` accepte les champs |
| `src/GenieSoft.Client/GenieSoft.Client/Services/ISalairesRepository.cs`, `ServiceSalairesLocal.cs` (nouveaux) | salaire prévu, paiement, lecture |
| `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Finances/CalculSalaires.cs` (nouveau) | calcul pur de l'onglet (prévu, payé, reste, état) |
| `ViewModels/Modals/DefinirRemunerationViewModel.cs` + `Views/Modals/DefinirRemunerationView.axaml` (nouveaux) | modale salaire prévu |
| `ViewModels/Modals/PayerSalaireViewModel.cs` + `Views/Modals/PayerSalaireView.axaml` (nouveaux) | modale paiement |
| `ViewModels/Finances/FinancesViewModel.cs`, `Views/Finances/FinancesView.axaml` | onglet « Salaires » |
| `ViewModels/Enseignants/EnseignantsFicheViewModel.cs`, `Views/Enseignants/EnseignantsFicheView.axaml` | carte « Rémunération » |
| `ViewModels/Modals/EnregistrerDepenseViewModel.cs` | retire la catégorie système des salaires |

---

### Task 1 : Domaine

**Files:**
- Create: `src/GenieSoft.Domain/Enums/ModeRemuneration.cs`, `src/GenieSoft.Domain/Entities/RemunerationEnseignant.cs`
- Modify: `src/GenieSoft.Domain/Entities/Depense.cs`, `src/GenieSoft.Domain/Entities/CategorieDepense.cs`
- Test: `tests/GenieSoft.Domain.Tests/Entities/RemunerationEnseignantTests.cs`, `tests/GenieSoft.Domain.Tests/Entities/DepenseSalaireTests.cs` (nouveaux)

**Interfaces — Produces:**
- `enum ModeRemuneration { Mensuel = 1, Horaire = 2 }` (namespace `GenieSoft.Domain.Enums`)
- `RemunerationEnseignant(Guid etablissementId, Guid enseignantId, ModeRemuneration mode, decimal montant)` ; `Guid EnseignantId`, `ModeRemuneration Mode`, `decimal Montant` ; `void Modifier(ModeRemuneration mode, decimal montant, DateTime maintenant)` ; `static void Verifier(Guid id, Guid enseignantId, ModeRemuneration mode, decimal montant)`
- `CategorieDepense.IdSalairesEnseignants` = `Guid.Parse("00000000-0000-0000-0006-000000000001")` ; `CategorieDepense.NomSalairesEnseignants = "Salaires des enseignants"`
- `Depense` : `Guid? EnseignantId`, `DateTime? MoisPaye`, `decimal? NombreHeures` ; constructeur avec 3 paramètres optionnels en fin (`Guid? enseignantId = null, DateTime? moisPaye = null, decimal? nombreHeures = null`) ; `static void VerifierSalaire(Guid categorieDepenseId, Guid? enseignantId, DateTime? moisPaye, decimal? nombreHeures)` ; `const decimal NombreHeuresMax = 400m`

- [ ] **Step 1 : tests qui échouent**

`tests/GenieSoft.Domain.Tests/Entities/RemunerationEnseignantTests.cs` :

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class RemunerationEnseignantTests
{
    [Fact]
    public void L_identifiant_est_celui_de_l_enseignant()
    {
        var enseignantId = Guid.NewGuid();

        var remuneration = new RemunerationEnseignant(Guid.NewGuid(), enseignantId, ModeRemuneration.Mensuel, 150_000m);

        Assert.Equal(enseignantId, remuneration.Id);
        Assert.Equal(enseignantId, remuneration.EnseignantId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Un_montant_nul_ou_negatif_est_refuse(decimal montant) =>
        Assert.Throws<DomainException>(() => new RemunerationEnseignant(Guid.NewGuid(), Guid.NewGuid(), ModeRemuneration.Horaire, montant));

    [Fact]
    public void Un_montant_trop_precis_est_refuse() =>
        Assert.Throws<DomainException>(() => new RemunerationEnseignant(Guid.NewGuid(), Guid.NewGuid(), ModeRemuneration.Mensuel, 10.123m));

    [Fact]
    public void Un_mode_inconnu_est_refuse() =>
        Assert.Throws<DomainException>(() => new RemunerationEnseignant(Guid.NewGuid(), Guid.NewGuid(), (ModeRemuneration)9, 1000m));

    [Fact]
    public void Modifier_change_le_mode_et_le_montant()
    {
        var remuneration = new RemunerationEnseignant(Guid.NewGuid(), Guid.NewGuid(), ModeRemuneration.Mensuel, 150_000m);
        var maintenant = DateTime.UtcNow;

        remuneration.Modifier(ModeRemuneration.Horaire, 2_000m, maintenant);

        Assert.Equal(ModeRemuneration.Horaire, remuneration.Mode);
        Assert.Equal(2_000m, remuneration.Montant);
        Assert.Equal(maintenant, remuneration.DateModification);
    }

    [Fact]
    public void Verifier_refuse_une_ligne_dont_l_identifiant_n_est_pas_celui_de_l_enseignant() =>
        Assert.Throws<DomainException>(() => RemunerationEnseignant.Verifier(Guid.NewGuid(), Guid.NewGuid(), ModeRemuneration.Mensuel, 1000m));
}
```

`tests/GenieSoft.Domain.Tests/Entities/DepenseSalaireTests.cs` :

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class DepenseSalaireTests
{
    private static readonly Guid Salaires = CategorieDepense.IdSalairesEnseignants;
    private static readonly DateTime Novembre = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

    private static Depense Creer(Guid categorie, Guid? enseignantId, DateTime? mois, decimal? heures = null) =>
        new(Guid.NewGuid(), categorie, Guid.NewGuid(), 50_000m, DateTime.UtcNow, "Amadou Ibrahim", null, null, null, Guid.NewGuid(),
            enseignantId, mois, heures);

    [Fact]
    public void Un_salaire_garde_l_enseignant_le_mois_et_les_heures()
    {
        var enseignantId = Guid.NewGuid();

        var depense = Creer(Salaires, enseignantId, Novembre, 12.5m);

        Assert.Equal(enseignantId, depense.EnseignantId);
        Assert.Equal(Novembre, depense.MoisPaye);
        Assert.Equal(12.5m, depense.NombreHeures);
    }

    [Fact]
    public void La_categorie_des_salaires_exige_un_enseignant() =>
        Assert.Throws<DomainException>(() => Creer(Salaires, null, null));

    [Fact]
    public void Un_enseignant_exige_la_categorie_des_salaires() =>
        Assert.Throws<DomainException>(() => Creer(Guid.NewGuid(), Guid.NewGuid(), Novembre));

    [Fact]
    public void Un_salaire_exige_le_mois_paye() =>
        Assert.Throws<DomainException>(() => Creer(Salaires, Guid.NewGuid(), null));

    [Fact]
    public void Le_mois_paye_est_le_premier_jour_du_mois() =>
        Assert.Throws<DomainException>(() => Creer(Salaires, Guid.NewGuid(), new DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Utc)));

    [Theory]
    [InlineData(-1)]
    [InlineData(400.01)]
    public void Les_heures_sont_bornees(decimal heures) =>
        Assert.Throws<DomainException>(() => Creer(Salaires, Guid.NewGuid(), Novembre, heures));

    [Fact]
    public void Des_heures_sans_enseignant_sont_refusees() =>
        Assert.Throws<DomainException>(() => Creer(Guid.NewGuid(), null, null, 3m));

    [Fact]
    public void Une_depense_ordinaire_reste_valide()
    {
        var depense = Creer(Guid.NewGuid(), null, null);

        Assert.Null(depense.EnseignantId);
    }
}
```

- [ ] **Step 2 : lancer, constater l'échec**

Run: `~/.dotnet/dotnet test tests/GenieSoft.Domain.Tests --filter "FullyQualifiedName~RemunerationEnseignantTests|FullyQualifiedName~DepenseSalaireTests"`
Expected: échec de compilation (`RemunerationEnseignant`, `ModeRemuneration`, `IdSalairesEnseignants` introuvables).

- [ ] **Step 3 : implémentation**

`src/GenieSoft.Domain/Enums/ModeRemuneration.cs` :

```csharp
namespace GenieSoft.Domain.Enums;

/// <summary>Comment le salaire prévu d'un enseignant se compte : le mois, ou l'heure (vacataire).</summary>
public enum ModeRemuneration
{
    Mensuel = 1,
    Horaire = 2,
}
```

`src/GenieSoft.Domain/Entities/RemunerationEnseignant.cs` :

```csharp
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

/// <summary>Salaire prévu d'un enseignant : salaire du mois, ou prix d'une heure. Table à part de la fiche (spec 2026-11-03) : elle ne descend
/// que sur les postes qui consultent les dépenses. Son identifiant est celui de l'enseignant : un seul salaire prévu par enseignant, même
/// quand deux postes hors ligne le définissent chacun de leur côté.</summary>
public sealed class RemunerationEnseignant : EntiteEtablissement
{
    public Guid EnseignantId { get; private set; }
    public ModeRemuneration Mode { get; private set; }
    public decimal Montant { get; private set; }

    private RemunerationEnseignant()
    {
    }

    public RemunerationEnseignant(Guid etablissementId, Guid enseignantId, ModeRemuneration mode, decimal montant)
    {
        if (enseignantId == Guid.Empty)
            throw new DomainException("L'enseignant du salaire prévu est obligatoire.");
        Verifier(enseignantId, enseignantId, mode, montant);

        Id = enseignantId;
        EtablissementId = etablissementId;
        EnseignantId = enseignantId;
        Mode = mode;
        Montant = montant;
        DateCreation = DateTime.UtcNow;
    }

    public void Modifier(ModeRemuneration mode, decimal montant, DateTime maintenant)
    {
        Verifier(Id, EnseignantId, mode, montant);
        Mode = mode;
        Montant = montant;
        MarquerModifie(maintenant);
    }

    /// <summary>Règles rejouées par le serveur au push : la fusion par réflexion contourne le constructeur.</summary>
    public static void Verifier(Guid id, Guid enseignantId, ModeRemuneration mode, decimal montant)
    {
        if (id != enseignantId)
            throw new DomainException("Le salaire prévu doit porter l'identifiant de son enseignant.");
        if (!Enum.IsDefined(mode))
            throw new DomainException("Le mode de rémunération est inconnu.");
        if (montant <= 0)
            throw new DomainException("Le salaire prévu doit être strictement positif.");
        Garde.Montant(montant, 12, 2, "Le salaire prévu");
    }
}
```

`CategorieDepense.cs`, en tête de classe :

```csharp
    /// <summary>Catégorie système « Salaires des enseignants » (spec 2026-11-03), posée par migration sur le serveur et sur le poste.</summary>
    public static readonly Guid IdSalairesEnseignants = Guid.Parse("00000000-0000-0000-0006-000000000001");
    public const string NomSalairesEnseignants = "Salaires des enseignants";
```

Avant d'utiliser ce Guid : `grep -rn "0000-0000-0006-" src` ne doit rien renvoyer (sinon prendre le premier bloc libre `000N`).

`Depense.cs` : propriétés après `MotifAnnulation` ; constante ; constructeur étendu ; méthode statique :

```csharp
    /// <summary>Paiement d'un salaire (spec 2026-11-03) : l'enseignant payé, le mois payé (1er jour, UTC), les heures d'un salaire horaire.</summary>
    public Guid? EnseignantId { get; private set; }
    public DateTime? MoisPaye { get; private set; }
    public decimal? NombreHeures { get; private set; }

    public const decimal NombreHeuresMax = 400m;
```

Signature du constructeur public (les appelants existants ne changent pas) :

```csharp
    public Depense(
        Guid etablissementId, Guid categorieDepenseId, Guid modePaiementId, decimal montant, DateTime dateDepense,
        string fournisseur, string? referenceFacture, string? cheminJustificatif, string? description, Guid? enregistrePar,
        Guid? enseignantId = null, DateTime? moisPaye = null, decimal? nombreHeures = null)
```

Dans le corps, après les `Garde.Longueur` existants : `VerifierSalaire(categorieDepenseId, enseignantId, moisPaye, nombreHeures);` puis, après `EnregistrePar = enregistrePar;` :

```csharp
        EnseignantId = enseignantId;
        MoisPaye = moisPaye is { } mois ? DateTime.SpecifyKind(mois, DateTimeKind.Utc) : null;
        NombreHeures = nombreHeures;
```

```csharp
    /// <summary>Cohérence catégorie / enseignant / mois / heures, rejouée par le serveur au push.</summary>
    public static void VerifierSalaire(Guid categorieDepenseId, Guid? enseignantId, DateTime? moisPaye, decimal? nombreHeures)
    {
        var estSalaire = categorieDepenseId == CategorieDepense.IdSalairesEnseignants;
        if (estSalaire && enseignantId is null or { } vide && vide == Guid.Empty)
            throw new DomainException("Un salaire doit indiquer l'enseignant payé.");
        if (!estSalaire && enseignantId is not null)
            throw new DomainException("Seule la catégorie « Salaires des enseignants » désigne un enseignant.");
        if (!estSalaire && (moisPaye is not null || nombreHeures is not null))
            throw new DomainException("Le mois payé et les heures ne concernent que les salaires des enseignants.");
        if (estSalaire && moisPaye is null)
            throw new DomainException("Un salaire doit indiquer le mois payé.");
        if (moisPaye is { } mois && (mois.Day != 1 || mois.TimeOfDay != TimeSpan.Zero))
            throw new DomainException("Le mois payé doit être le premier jour du mois.");
        if (nombreHeures is { } heures && (heures < 0 || heures > NombreHeuresMax))
            throw new DomainException($"Le nombre d'heures doit être compris entre 0 et {NombreHeuresMax:0}.");
        if (nombreHeures is { } h)
            Garde.Montant(h, 6, 2, "Le nombre d'heures");
    }
```

Note : écrire la première condition avec des parenthèses explicites — `if (estSalaire && (enseignantId is null || enseignantId == Guid.Empty))`.

- [ ] **Step 4 : lancer, constater la réussite**

Run: même commande que l'étape 2, puis la suite Domaine complète une fois : `~/.dotnet/dotnet test tests/GenieSoft.Domain.Tests`
Expected: tout passe (1227 + nouveaux).

- [ ] **Step 5 : commit**

```bash
git add src/GenieSoft.Domain/Enums/ModeRemuneration.cs src/GenieSoft.Domain/Entities/RemunerationEnseignant.cs \
  src/GenieSoft.Domain/Entities/Depense.cs src/GenieSoft.Domain/Entities/CategorieDepense.cs \
  tests/GenieSoft.Domain.Tests/Entities/RemunerationEnseignantTests.cs tests/GenieSoft.Domain.Tests/Entities/DepenseSalaireTests.cs
git commit -m "feat(salaires): salaire prevu de l'enseignant et paiement de salaire sur la depense (domaine)"
```

---

### Task 2 : Persistance et migrations

**Files:**
- Create: `src/GenieSoft.Persistence.Commun/Configurations/RemunerationEnseignantConfiguration.cs`
- Modify: `DepenseConfiguration.cs`, `CategorieDepenseConfiguration.cs`, `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs`, `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs`, `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`, `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextMigrationTests.cs` (nombre de migrations 36 → 37, aux 4 endroits)
- Create (générées) : migrations `SalairesEnseignants` serveur (`src/GenieSoft.Infrastructure/Persistence/Migrations/`) et poste (`src/GenieSoft.Client/GenieSoft.Client.Data/Migrations/`)
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/CategorieSalairesSeedTests.cs` (nouveau)

**Interfaces — Produces:** `GenieSoftLocalDbContext.RemunerationsEnseignants` (`DbSet<RemunerationEnseignant>`), idem `GenieSoftDbContext.RemunerationsEnseignants` ; nom de table synchronisée `remunerationenseignant` (nom de type en minuscules).

- [ ] **Step 1 : test qui échoue**

```csharp
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class CategorieSalairesSeedTests
{
    [Fact]
    public async Task Une_base_neuve_contient_la_categorie_systeme_des_salaires()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"salaires-{Guid.NewGuid():N}.db");
        try
        {
            await using var contexte = GenieSoftLocalDbContext.Ouvrir(chemin);
            var categorie = await contexte.CategoriesDepense.AsNoTracking()
                .SingleAsync(c => c.Id == CategorieDepense.IdSalairesEnseignants, TestContext.Current.CancellationToken);

            Assert.True(categorie.Systeme);
            Assert.Null(categorie.EtablissementId);
            Assert.Equal(CategorieDepense.NomSalairesEnseignants, categorie.Nom);
            Assert.Empty(await contexte.RemunerationsEnseignants.ToListAsync(TestContext.Current.CancellationToken));
        }
        finally
        {
            File.Delete(chemin);
        }
    }
}
```

Avant d'écrire le test, vérifier dans `GenieSoftLocalDbContextMigrationTests.cs` le nom exact de la fabrique qui ouvre une base sur un chemin donné (utilisée par les tests existants) et la reprendre à la place de `Ouvrir(chemin)` si le nom diffère.

- [ ] **Step 2 : lancer, constater l'échec** — `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter FullyQualifiedName~CategorieSalairesSeedTests` → échec de compilation (`RemunerationsEnseignants`).

- [ ] **Step 3 : configuration**

`RemunerationEnseignantConfiguration.cs` :

```csharp
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class RemunerationEnseignantConfiguration : IEntityTypeConfiguration<RemunerationEnseignant>
{
    public void Configure(EntityTypeBuilder<RemunerationEnseignant> builder)
    {
        builder.ToTable("remuneration_enseignant");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("remuneration_enseignant_id").ValueGeneratedNever();
        builder.Property(r => r.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(r => r.EnseignantId).HasColumnName("enseignant_id").IsRequired();
        builder.Property(r => r.Mode).HasColumnName("mode").IsRequired();
        builder.Property(r => r.Montant).HasColumnName("montant").HasColumnType("decimal(12,2)").IsRequired();
        builder.Property(r => r.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(r => r.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(r => r.EnseignantId).IsUnique();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(r => r.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Enseignant>().WithMany().HasForeignKey(r => r.EnseignantId).OnDelete(DeleteBehavior.Restrict);
    }
}
```

La clé étrangère vers `Enseignant` suffit au contrôle « lien vers une autre école » (`ControleReferencesEtablissementEf` parcourt les clés du schéma).

`DepenseConfiguration.cs`, après `MotifAnnulation` :

```csharp
        builder.Property(d => d.EnseignantId).HasColumnName("enseignant_id");
        builder.Property(d => d.MoisPaye).HasColumnName("mois_paye");
        builder.Property(d => d.NombreHeures).HasColumnName("nombre_heures").HasColumnType("decimal(6,2)");
```

et, avec les autres index et relations :

```csharp
        builder.HasIndex(d => new { d.EtablissementId, d.EnseignantId, d.MoisPaye });
        builder.HasOne<Enseignant>().WithMany().HasForeignKey(d => d.EnseignantId).OnDelete(DeleteBehavior.Restrict);
```

`CategorieDepenseConfiguration.cs`, en fin de `Configure` (même forme que `GabaritBulletinConfiguration` ; reprendre exactement la liste des propriétés de synchronisation qu'elle renseigne : `EstSupprime`, `SupprimeLe`, `SupprimeParId`, `HorodatagesChamps`) :

```csharp
        builder.HasData(new
        {
            Id = CategorieDepense.IdSalairesEnseignants,
            Nom = CategorieDepense.NomSalairesEnseignants,
            Systeme = true,
            EtablissementId = (Guid?)null,
            DateCreation = new DateTime(2026, 11, 3, 0, 0, 0, DateTimeKind.Utc),
            DateModification = (DateTime?)null,
            EstSupprime = false,
            SupprimeLe = (DateTime?)null,
            SupprimeParId = (Guid?)null,
            HorodatagesChamps = "{}",
        });
```

`EntitesSynchronisables.cs` : ajouter `typeof(RemunerationEnseignant),` juste après `typeof(Depense)` (ou en fin de la liste des finances).

`GenieSoftDbContext.cs` : `public DbSet<RemunerationEnseignant> RemunerationsEnseignants => Set<RemunerationEnseignant>();` après `Depenses` (la configuration est appliquée par `ApplyConfigurationsFromAssembly`).

`GenieSoftLocalDbContext.cs` : même `DbSet` après `Depenses`, et `modelBuilder.ApplyConfiguration(new RemunerationEnseignantConfiguration());` après `DepenseConfiguration`.

- [ ] **Step 4 : migrations**

```bash
export DOTNET_ROOT=$HOME/.dotnet PATH=$HOME/.dotnet:$PATH
dotnet ef migrations add SalairesEnseignants --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api
dotnet ef migrations add SalairesEnseignants --project src/GenieSoft.Client/GenieSoft.Client.Data
```

(reprendre les options exactes de `--startup-project`/`--context` utilisées pour `InformationsEnseignant`, visibles dans l'historique de la session ou le README des migrations.) Relire chaque migration : création de `remuneration_enseignant`, 3 colonnes de `depense`, index, clés, `InsertData` de la catégorie. Elle ne doit rien contenir d'autre ; un bruit sur `Pays` dans le snapshot se retire par `git checkout` du snapshot puis régénération.

Passer le nombre de migrations attendu de 36 à 37 aux 4 endroits de `GenieSoftLocalDbContextMigrationTests.cs`.

- [ ] **Step 5 : lancer** — `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~CategorieSalairesSeedTests|FullyQualifiedName~GenieSoftLocalDbContextMigrationTests"`
Expected : PASS. Si `Fichier_ancien_en_retard_est_rattrape_puis_adopte` échoue sur « duplicate column » pour `depense`, ajouter les colonnes `enseignant_id`, `mois_paye`, `nombre_heures` à un `RetirerColonnes` de l'étape de `MigrationsLocales` qui crée `depense` (même correctif qu'au lot 1 pour `enseignant`) ; si aucune étape ne crée `depense`, rien à faire.

Puis `~/.dotnet/dotnet build src/GenieSoft.Api` : la compilation du serveur passe.

- [ ] **Step 6 : commit**

```bash
git add src/GenieSoft.Persistence.Commun/Configurations/RemunerationEnseignantConfiguration.cs \
  src/GenieSoft.Persistence.Commun/Configurations/DepenseConfiguration.cs src/GenieSoft.Persistence.Commun/Configurations/CategorieDepenseConfiguration.cs \
  src/GenieSoft.Domain/Common/EntitesSynchronisables.cs src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs \
  src/GenieSoft.Infrastructure/Persistence/Migrations/<horodatage>_SalairesEnseignants.cs \
  src/GenieSoft.Infrastructure/Persistence/Migrations/<horodatage>_SalairesEnseignants.Designer.cs \
  src/GenieSoft.Infrastructure/Persistence/Migrations/GenieSoftDbContextModelSnapshot.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data/Migrations/<horodatage>_SalairesEnseignants.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data/Migrations/<horodatage>_SalairesEnseignants.Designer.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data/Migrations/GenieSoftLocalDbContextModelSnapshot.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data.Tests/CategorieSalairesSeedTests.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextMigrationTests.cs
git commit -m "feat(salaires): table du salaire prevu, colonnes de paiement et categorie systeme (migrations)"
```

(`<horodatage>` : remplacer par les noms réels donnés par `git status`.)

---

### Task 3 : Synchronisation (lecture, envoi, revérification)

**Files:**
- Modify: `TirerChangementsHandler.cs` (`PermissionsLectureParTable`), `DroitsPoussee.cs`, `PousserChangementsHandler.cs` (`VerifierReglesMetier`)
- Test: `tests/GenieSoft.Application.Tests/Synchronisation/PousserChangementsSalairesTests.cs` (nouveau), `TirerChangementsHandlerTests.cs`, `DroitsPousseeTests.cs`

**Interfaces — Consumes:** `RemunerationEnseignant.Verifier`, `Depense.VerifierSalaire` (tâche 1).

- [ ] **Step 1 : tests qui échouent**

`PousserChangementsSalairesTests.cs` (même préparation que `PousserChangementsEnseignantTests`) :

```csharp
using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Synchronisation;

/// <summary>Salaires poussés par un poste : la fusion contourne le constructeur, le serveur rejoue les règles (spec 2026-11-03).</summary>
public class PousserChangementsSalairesTests
{
    private static readonly Guid EtablissementId = Guid.NewGuid();

    private static PousserChangementsHandler Handler(Mock<IRegistreEntitesSynchronisables>? registre = null)
    {
        registre ??= new Mock<IRegistreEntitesSynchronisables>();
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        return new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object);
    }

    private static ChangementEntrantDto Creation(string table, Guid id, Dictionary<string, object?> valeurs) => new(
        Guid.NewGuid(), table, id, "Creation",
        valeurs.ToDictionary(v => v.Key, v => JsonSerializer.SerializeToElement(v.Value)),
        valeurs.ToDictionary(v => v.Key, _ => DateTime.UtcNow));

    private static async Task<ResultatChangementDto> Pousser(PousserChangementsHandler handler, ChangementEntrantDto changement, params string[] permissions) =>
        Assert.Single(await handler.Handle(
            new PousserChangementsCommand(EtablissementId, Guid.NewGuid(), [changement], Permissions: permissions, VersionProtocole: 2), CancellationToken.None));

    private static Dictionary<string, object?> Remuneration(Guid enseignantId, object montant, int mode = 1) => new()
    {
        [nameof(RemunerationEnseignant.EnseignantId)] = enseignantId,
        [nameof(RemunerationEnseignant.Mode)] = mode,
        [nameof(RemunerationEnseignant.Montant)] = montant,
    };

    [Fact]
    public async Task Un_salaire_prevu_valide_est_applique_avec_depense_creer()
    {
        var enseignantId = Guid.NewGuid();

        var resultat = await Pousser(Handler(), Creation("remunerationenseignant", enseignantId, Remuneration(enseignantId, 150000m)), "depense.creer");

        Assert.Equal("Applique", resultat.Statut);
    }

    [Fact]
    public async Task Un_salaire_prevu_sans_depense_creer_est_rejete()
    {
        var enseignantId = Guid.NewGuid();

        var resultat = await Pousser(Handler(), Creation("remunerationenseignant", enseignantId, Remuneration(enseignantId, 150000m)), "depense.consulter");

        Assert.Equal("Rejete", resultat.Statut);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-500, 1)]
    [InlineData(1000, 7)]
    public async Task Un_salaire_prevu_hors_regles_est_rejete(decimal montant, int mode)
    {
        var enseignantId = Guid.NewGuid();

        var resultat = await Pousser(Handler(), Creation("remunerationenseignant", enseignantId, Remuneration(enseignantId, montant, mode)), "depense.creer");

        Assert.Equal("Rejete", resultat.Statut);
    }

    [Fact]
    public async Task Un_salaire_prevu_dont_l_identifiant_n_est_pas_l_enseignant_est_rejete()
    {
        var resultat = await Pousser(Handler(), Creation("remunerationenseignant", Guid.NewGuid(), Remuneration(Guid.NewGuid(), 1000m)), "depense.creer");

        Assert.Equal("Rejete", resultat.Statut);
    }

    private static Dictionary<string, object?> Depense(Guid categorieId, Guid? enseignantId, DateTime? mois, decimal? heures = null) => new()
    {
        [nameof(GenieSoft.Domain.Entities.Depense.CategorieDepenseId)] = categorieId,
        [nameof(GenieSoft.Domain.Entities.Depense.ModePaiementId)] = Guid.NewGuid(),
        [nameof(GenieSoft.Domain.Entities.Depense.Montant)] = 50000m,
        [nameof(GenieSoft.Domain.Entities.Depense.DateDepense)] = DateTime.UtcNow,
        [nameof(GenieSoft.Domain.Entities.Depense.Fournisseur)] = "Amadou Ibrahim",
        [nameof(GenieSoft.Domain.Entities.Depense.EnseignantId)] = enseignantId,
        [nameof(GenieSoft.Domain.Entities.Depense.MoisPaye)] = mois,
        [nameof(GenieSoft.Domain.Entities.Depense.NombreHeures)] = heures,
    };

    private static readonly DateTime Novembre = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Un_paiement_de_salaire_coherent_est_applique()
    {
        var resultat = await Pousser(Handler(),
            Creation("depense", Guid.NewGuid(), Depense(CategorieDepense.IdSalairesEnseignants, Guid.NewGuid(), Novembre)), "depense.creer");

        Assert.Equal("Applique", resultat.Statut);
    }

    [Fact]
    public async Task Un_salaire_sans_enseignant_est_rejete() =>
        Assert.Equal("Rejete", (await Pousser(Handler(),
            Creation("depense", Guid.NewGuid(), Depense(CategorieDepense.IdSalairesEnseignants, null, Novembre)), "depense.creer")).Statut);

    [Fact]
    public async Task Un_enseignant_sur_une_autre_categorie_est_rejete() =>
        Assert.Equal("Rejete", (await Pousser(Handler(),
            Creation("depense", Guid.NewGuid(), Depense(Guid.NewGuid(), Guid.NewGuid(), Novembre)), "depense.creer")).Statut);

    [Fact]
    public async Task Des_heures_hors_bornes_sont_rejetees() =>
        Assert.Equal("Rejete", (await Pousser(Handler(),
            Creation("depense", Guid.NewGuid(), Depense(CategorieDepense.IdSalairesEnseignants, Guid.NewGuid(), Novembre, 401m)), "depense.creer")).Statut);
}
```

Vérifier en écrivant ce test le libellé exact du statut de rejet (`"Rejete"` dans `PousserChangementsEnseignantTests`) et la façon dont `Handle` rattrape une `DomainException` levée par `CreerEtAppliquer` sur une ligne : si la fusion lève déjà avant `VerifierReglesMetier` pour un mode inconnu, le test passe déjà — c'est attendu (contrôle générique des énumérations).

Dans `TirerChangementsHandlerTests.cs`, ajouter sur le modèle d'un test existant de `"depense"` :

```csharp
    [Fact]
    public async Task Le_salaire_prevu_ne_descend_pas_sans_depense_consulter()
    // préparer un ChangementServeur "remunerationenseignant" ; tirer avec Permissions = ["enseignant.consulter"] → aucune ligne ;
    // tirer avec ["depense.consulter"] → une ligne.
```

(recopier la préparation du test existant le plus proche qui filtre `"depense"` ; mêmes mocks, seul le nom de table change.)

`DroitsPousseeTests.Chaque_table_synchronisee_a_une_decision_ecrite` échoue déjà dès la tâche 2 : c'est le test « rouge » des droits d'envoi.

- [ ] **Step 2 : lancer, constater l'échec**

Run: `~/.dotnet/dotnet test tests/GenieSoft.Application.Tests --filter "FullyQualifiedName~PousserChangementsSalairesTests|FullyQualifiedName~TirerChangementsHandlerTests|FullyQualifiedName~DroitsPousseeTests"`
Expected : rejets « table non décidée » au lieu de « Applique », lecture non filtrée, `DroitsPousseeTests` en échec.

- [ ] **Step 3 : implémentation**

`TirerChangementsHandler.PermissionsLectureParTable`, après `"categoriedepense"` :

```csharp
        // Salaire prévu des enseignants (spec 2026-11-03) : réservé à qui voit les dépenses, comme les paiements de salaire.
        ["remunerationenseignant"] = ["depense.consulter"],
```

`DroitsPoussee.PermissionsCreationParTable`, après `"depense"` :

```csharp
        // Salaire prévu (spec 2026-11-03) : ServiceSalairesLocal.DefinirRemunerationAsync, sous le droit de créer une dépense.
        ["remunerationenseignant"] = ["depense.creer"],
```

`DroitsPoussee.PermissionsModificationParTable`, après `"depense"` :

```csharp
        ["remunerationenseignant"] = ["depense.creer"],
```

`PousserChangementsHandler.VerifierReglesMetier`, dans le `switch` :

```csharp
            case RemunerationEnseignant remuneration:
                RemunerationEnseignant.Verifier(remuneration.Id, remuneration.EnseignantId, remuneration.Mode, remuneration.Montant);
                break;
            case Depense depense:
                Depense.VerifierSalaire(depense.CategorieDepenseId, depense.EnseignantId, depense.MoisPaye, depense.NombreHeures);
                break;
```

- [ ] **Step 4 : lancer** — même commande ; puis la suite Application complète une fois : `~/.dotnet/dotnet test tests/GenieSoft.Application.Tests`. Expected : tout passe.

- [ ] **Step 5 : commit**

```bash
git add src/GenieSoft.Application/Synchronisation/Queries/TirerChangements/TirerChangementsHandler.cs \
  src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/DroitsPoussee.cs \
  src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/PousserChangementsHandler.cs \
  tests/GenieSoft.Application.Tests/Synchronisation/PousserChangementsSalairesTests.cs \
  tests/GenieSoft.Application.Tests/Synchronisation/TirerChangementsHandlerTests.cs
git commit -m "feat(salaires): droits de lecture et d'envoi, regles rejouees par le serveur"
```

---

### Task 4 : `POST api/depenses` accepte les champs de salaire

**Files:**
- Modify: `src/GenieSoft.Application/Depenses/Commands/CreerDepense/CreerDepenseCommand.cs`, `CreerDepenseHandler.cs`, `CreerDepenseValidator.cs`, `src/GenieSoft.Application/Depenses/Queries/ObtenirDepenses/DepenseDto.cs` et son handler, la requête du contrôleur `DepensesController` (corps de `POST`)
- Test: `tests/GenieSoft.Application.Tests/Depenses/CreerDepenseHandlerTests.cs`

**Interfaces — Produces:** `CreerDepenseCommand(..., Guid? EnregistrePar, Guid? EnseignantId = null, DateTime? MoisPaye = null, decimal? NombreHeures = null)` ; `DepenseDto(..., string? MotifAnnulation, Guid? EnseignantId = null, DateTime? MoisPaye = null, decimal? NombreHeures = null)`.

- [ ] **Step 1 : tests qui échouent** (dans `CreerDepenseHandlerTests`, avec les mocks existants du fichier ; ajouter un mock `IEnseignantRepository` au handler) :

```csharp
    [Fact]
    public async Task Un_salaire_d_un_enseignant_d_une_autre_ecole_est_refuse()
    // enseignants.ObtenirParIdAsync(enseignantId, etablissementId) renvoie null → RessourceReferenceeIntrouvableException("enseignant")

    [Fact]
    public async Task Un_salaire_coherent_est_enregistre_avec_l_enseignant_et_le_mois()
    // catégorie = système IdSalairesEnseignants ; enseignant trouvé ; la dépense ajoutée porte EnseignantId, MoisPaye, NombreHeures

    [Fact]
    public async Task La_categorie_des_salaires_sans_enseignant_est_refusee()
    // DomainException du domaine
```

Écrire chacun en code complet en recopiant l'arrangement du test de réussite existant du fichier (catégorie, mode de paiement, `uow`), en ajoutant l'enseignant.

- [ ] **Step 2 : lancer, constater l'échec** — `~/.dotnet/dotnet test tests/GenieSoft.Application.Tests --filter FullyQualifiedName~CreerDepenseHandlerTests`.

- [ ] **Step 3 : implémentation**

Commande : 3 paramètres optionnels en fin. Validateur :

```csharp
        RuleFor(x => x.NombreHeures).InclusiveBetween(0, Depense.NombreHeuresMax).When(x => x.NombreHeures.HasValue);
```

Handler : injecter `IEnseignantRepository _enseignants` ; avant `new Depense(...)` :

```csharp
        if (request.EnseignantId is { } enseignantId
            && await _enseignants.ObtenirParIdAsync(enseignantId, request.EtablissementId, ct) is null)
            throw new RessourceReferenceeIntrouvableException("enseignant");
```

(vérifier le nom exact de la méthode de lecture d'`IEnseignantRepository` ; la reprendre telle quelle.) Passer `request.EnseignantId, request.MoisPaye, request.NombreHeures` au constructeur ; ajouter `depense.EnseignantId, depense.MoisPaye` à `nouvellesValeurs` de l'audit. `DepenseDto` et son handler : trois champs. Contrôleur : le corps de requête de `POST` reçoit les trois champs et les transmet.

- [ ] **Step 4 : lancer** — même filtre, puis `~/.dotnet/dotnet build src/GenieSoft.Api`. Expected : PASS, build OK.

- [ ] **Step 5 : commit** — `git add` des fichiers listés, message `feat(salaires): POST api/depenses accepte l'enseignant, le mois et les heures`.

---

### Task 5 : Service local des salaires et calcul de l'onglet

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ISalairesRepository.cs`, `Services/ServiceSalairesLocal.cs`, `ViewModels/Finances/CalculSalaires.cs`
- Modify: `Services/ServiceDepenses.cs` (`DepenseApiDto` : 3 champs optionnels en fin), `Services/ServiceDepensesLocal.cs` (lecture des 3 champs), `Composition/EnregistrementServices.cs`, `GenieSoft.Client.Tests/EnregistrementServicesTests.cs` si la liste des services y est vérifiée
- Test: `GenieSoft.Client.Tests/Services/ServiceSalairesLocalTests.cs`, `GenieSoft.Client.Tests/CalculSalairesTests.cs`

**Interfaces — Produces:**

```csharp
public sealed record RemunerationApiDto(Guid EnseignantId, ModeRemuneration Mode, decimal Montant);
public sealed record PayerSalaireApiRequest(Guid EnseignantId, DateTime MoisPaye, Guid ModePaiementId, decimal Montant, DateTime DatePaiement,
    decimal? NombreHeures, string? Reference, string? Description);

public interface ISalairesRepository
{
    Task<IReadOnlyList<RemunerationApiDto>> ObtenirRemunerationsAsync(CancellationToken ct);
    Task<RemunerationApiDto?> ObtenirRemunerationAsync(Guid enseignantId, CancellationToken ct);
    Task DefinirRemunerationAsync(Guid enseignantId, ModeRemuneration mode, decimal montant, CancellationToken ct);
    Task<Guid> PayerSalaireAsync(PayerSalaireApiRequest requete, CancellationToken ct);
}

public enum EtatSalaire { Paye, Partiel, NonPaye, SansSalairePrevu, TropPaye }
public sealed record LigneSalaire(Guid EnseignantId, string Nom, RemunerationApiDto? Remuneration, decimal Paye, decimal? Reste, EtatSalaire Etat);
public sealed record EnseignantSalaire(Guid Id, string Nom, bool Actif);
public static class CalculSalaires
{
    public static DateTime Mois(DateTime date);   // 1er jour du mois, UTC
    public static IReadOnlyList<LigneSalaire> Lignes(DateTime mois, IReadOnlyList<EnseignantSalaire> enseignants,
        IReadOnlyList<RemunerationApiDto> remunerations, IReadOnlyList<DepenseApiDto> depenses);
    public static decimal? MontantPropose(RemunerationApiDto? remuneration, decimal dejaPaye, decimal? heures);
}
```

Règles de `Lignes` : enseignants actifs + archivés ayant un paiement non annulé ce mois ; `Paye` = somme des dépenses non annulées de `CategorieDepense.IdSalairesEnseignants` pour cet enseignant et ce mois ; mensuel : `Reste = Montant − Paye`, état `Paye` si reste = 0, `TropPaye` si < 0, `Partiel` si payé > 0, sinon `NonPaye` ; horaire : `Reste = null`, état `Paye` si payé > 0 sinon `NonPaye` ; sans rémunération : `SansSalairePrevu` (ou `Paye` s'il y a eu un paiement). Tri par nom. `MontantPropose` : mensuel → `max(Montant − dejaPaye, 0)` ou `null` si 0 ; horaire → `Montant × heures` arrondi à 2 décimales, `null` sans heures ; aucun → `null`.

- [ ] **Step 1 : tests qui échouent**

`CalculSalairesTests.cs` :

```csharp
using System;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Finances;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Tests;

public class CalculSalairesTests
{
    private static readonly DateTime Novembre = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly EnseignantSalaire Amadou = new(Guid.NewGuid(), "Ibrahim Amadou", true);

    private static DepenseApiDto Salaire(Guid enseignantId, decimal montant, DateTime mois, bool annulee = false) =>
        new(Guid.NewGuid(), CategorieDepense.IdSalairesEnseignants, Guid.NewGuid(), montant, mois.AddDays(4), "x", null, null, null, null,
            annulee, null, enseignantId, mois, null);

    [Fact]
    public void Un_mensuel_partiellement_paye_affiche_le_reste()
    {
        var ligne = Assert.Single(CalculSalaires.Lignes(Novembre, [Amadou],
            [new RemunerationApiDto(Amadou.Id, ModeRemuneration.Mensuel, 150_000m)], [Salaire(Amadou.Id, 100_000m, Novembre)]));

        Assert.Equal(100_000m, ligne.Paye);
        Assert.Equal(50_000m, ligne.Reste);
        Assert.Equal(EtatSalaire.Partiel, ligne.Etat);
    }

    [Fact]
    public void Un_paiement_annule_ou_d_un_autre_mois_ne_compte_pas()
    {
        var ligne = Assert.Single(CalculSalaires.Lignes(Novembre, [Amadou],
            [new RemunerationApiDto(Amadou.Id, ModeRemuneration.Mensuel, 150_000m)],
            [Salaire(Amadou.Id, 150_000m, Novembre, annulee: true), Salaire(Amadou.Id, 150_000m, Novembre.AddMonths(-1))]));

        Assert.Equal(0m, ligne.Paye);
        Assert.Equal(EtatSalaire.NonPaye, ligne.Etat);
    }

    [Fact]
    public void Deux_paiements_complets_donnent_trop_paye()
    {
        var ligne = Assert.Single(CalculSalaires.Lignes(Novembre, [Amadou],
            [new RemunerationApiDto(Amadou.Id, ModeRemuneration.Mensuel, 150_000m)],
            [Salaire(Amadou.Id, 150_000m, Novembre), Salaire(Amadou.Id, 150_000m, Novembre)]));

        Assert.Equal(-150_000m, ligne.Reste);
        Assert.Equal(EtatSalaire.TropPaye, ligne.Etat);
    }

    [Fact]
    public void Un_horaire_n_a_pas_de_reste()
    {
        var ligne = Assert.Single(CalculSalaires.Lignes(Novembre, [Amadou],
            [new RemunerationApiDto(Amadou.Id, ModeRemuneration.Horaire, 2_000m)], [Salaire(Amadou.Id, 24_000m, Novembre)]));

        Assert.Null(ligne.Reste);
        Assert.Equal(EtatSalaire.Paye, ligne.Etat);
    }

    [Fact]
    public void Un_enseignant_sans_salaire_prevu_est_signale() =>
        Assert.Equal(EtatSalaire.SansSalairePrevu, Assert.Single(CalculSalaires.Lignes(Novembre, [Amadou], [], [])).Etat);

    [Fact]
    public void Un_archive_n_apparait_que_s_il_a_ete_paye_ce_mois()
    {
        var archive = new EnseignantSalaire(Guid.NewGuid(), "Zeinabou Moussa", false);

        Assert.Empty(CalculSalaires.Lignes(Novembre, [archive], [], []));
        Assert.Single(CalculSalaires.Lignes(Novembre, [archive], [], [Salaire(archive.Id, 10_000m, Novembre)]));
    }

    [Theory]
    [InlineData(ModeRemuneration.Mensuel, 150000, 100000, null, 50000)]
    [InlineData(ModeRemuneration.Mensuel, 150000, 150000, null, null)]
    [InlineData(ModeRemuneration.Horaire, 2000, 0, 12.5, 25000)]
    [InlineData(ModeRemuneration.Horaire, 2000, 0, null, null)]
    public void Le_montant_propose_suit_le_mode(ModeRemuneration mode, double montant, double dejaPaye, double? heures, double? attendu) =>
        Assert.Equal((decimal?)attendu, CalculSalaires.MontantPropose(
            new RemunerationApiDto(Guid.NewGuid(), mode, (decimal)montant), (decimal)dejaPaye, (decimal?)heures));
}
```

`ServiceSalairesLocalTests.cs` (préparation sur le modèle de `ServiceEnseignantsLocalDroitsEtAuditTests.PreparerAsync` : établissement, utilisateur, statut, enseignant « Zeinabou Moussa », un `ModePaiement` de l'école ; `[Collection("État applicatif statique séquentiel")]`) :

```csharp
    [Fact] DefinirRemunerationAsync_sans_depense_creer_est_refuse
    // permissions [depense.consulter] → DomainException "Vous n'avez pas le droit de définir un salaire. Demandez à un administrateur de le faire."
    [Fact] PayerSalaireAsync_sans_depense_creer_est_refuse
    // → "Vous n'avez pas le droit de payer un salaire. Demandez à un administrateur de le faire."
    [Fact] ObtenirRemunerationsAsync_sans_depense_consulter_est_refuse
    // → "Vous n'avez pas le droit de voir les salaires. Demandez à un administrateur de le faire."
    [Fact] Definir_puis_redefinir_garde_une_seule_ligne_et_trace_l_ancien_et_le_nouveau_montant
    // 150 000 mensuel puis 2 000 horaire → une ligne Id == enseignantId ; 2 entrées d'audit module ModulesAudit.Depense ;
    // la 2e a AnciennesValeurs = Json({Mode="Mensuel", Montant=150000m}) et NouvellesValeurs = Json({Mode="Horaire", Montant=2000m})
    [Fact] Payer_cree_une_depense_de_la_categorie_des_salaires_au_nom_de_l_enseignant
    // MoisPaye = 1er novembre UTC même si la requête donne le 17 ; Fournisseur == "Zeinabou Moussa" ; CategorieDepenseId == IdSalairesEnseignants
    [Fact] Payer_un_enseignant_inconnu_est_refuse
    // → DomainException "Enseignant introuvable."
```

Écrire chaque test en code complet (arrangement, appel, assertions) avec les messages ci-dessus.

- [ ] **Step 2 : lancer, constater l'échec** — `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~CalculSalairesTests|FullyQualifiedName~ServiceSalairesLocalTests"` → échec de compilation.

- [ ] **Step 3 : implémentation**

`DepenseApiDto` : ajouter en fin `Guid? EnseignantId = null, DateTime? MoisPaye = null, decimal? NombreHeures = null` ; `ServiceDepensesLocal.ObtenirDepensesAsync` les renseigne.

`ServiceSalairesLocal` (patron de `ServiceDepensesLocal`) :

```csharp
public sealed class ServiceSalairesLocal : ISalairesRepository
{
    public async Task<IReadOnlyList<RemunerationApiDto>> ObtenirRemunerationsAsync(CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.DepenseConsulter, GardeDroits.MessageRefus("voir les salaires"));
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        return await contexte.RemunerationsEnseignants.AsNoTracking()
            .Where(r => r.EtablissementId == etablissementId && !r.EstSupprime)
            .Select(r => new RemunerationApiDto(r.EnseignantId, r.Mode, r.Montant)).ToListAsync(ct);
    }

    public async Task<RemunerationApiDto?> ObtenirRemunerationAsync(Guid enseignantId, CancellationToken ct) =>
        (await ObtenirRemunerationsAsync(ct)).FirstOrDefault(r => r.EnseignantId == enseignantId);

    public async Task DefinirRemunerationAsync(Guid enseignantId, ModeRemuneration mode, decimal montant, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.DepenseCreer, GardeDroits.MessageRefus("définir un salaire"));
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        _ = await contexte.Enseignants.SingleOrDefaultAsync(e => e.Id == enseignantId && e.EtablissementId == etablissementId, ct)
            ?? throw new DomainException("Enseignant introuvable.");

        var existante = await contexte.RemunerationsEnseignants.SingleOrDefaultAsync(r => r.Id == enseignantId, ct);
        var nouvelles = Valeurs(mode, montant);
        if (existante is null)
        {
            contexte.RemunerationsEnseignants.Add(new RemunerationEnseignant(etablissementId, enseignantId, mode, montant));
            JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(RemunerationEnseignant), enseignantId, nouvelles,
                module: ModulesAudit.Depense);
        }
        else
        {
            var anciennes = Valeurs(existante.Mode, existante.Montant);
            existante.Modifier(mode, montant, DateTime.UtcNow);
            JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(RemunerationEnseignant), enseignantId, nouvelles,
                anciennes, ModulesAudit.Depense);
        }

        await contexte.SaveChangesAsync(ct);
    }

    private static Dictionary<string, object?> Valeurs(ModeRemuneration mode, decimal montant) =>
        new() { ["Mode"] = mode.ToString(), ["Montant"] = montant };

    public async Task<Guid> PayerSalaireAsync(PayerSalaireApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.DepenseCreer, GardeDroits.MessageRefus("payer un salaire"));
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var enregistrePar = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible d'enregistrer un salaire.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var enseignant = await contexte.Enseignants.SingleOrDefaultAsync(e => e.Id == requete.EnseignantId && e.EtablissementId == etablissementId, ct)
            ?? throw new DomainException("Enseignant introuvable.");
        var modePaiement = await new LocalModePaiementRepository(contexte).ObtenirParIdAsync(requete.ModePaiementId, ct)
            ?? throw new DomainException("Mode de paiement introuvable.");
        if (modePaiement.EstSupprime)
            throw new DomainException($"« {modePaiement.Libelle} » a été archivé et ne peut plus être utilisé pour une nouvelle dépense.");

        var depense = new Depense(
            etablissementId, CategorieDepense.IdSalairesEnseignants, requete.ModePaiementId, requete.Montant, requete.DatePaiement,
            $"{enseignant.Prenom} {enseignant.Nom}", requete.Reference, null, requete.Description, enregistrePar,
            requete.EnseignantId, CalculSalaires.Mois(requete.MoisPaye), requete.NombreHeures);
        contexte.Depenses.Add(depense);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(Depense), depense.Id,
            new Dictionary<string, object?> { ["Enseignant"] = depense.Fournisseur, ["Mois"] = depense.MoisPaye?.ToString("MM/yyyy"), ["Montant"] = depense.Montant },
            module: ModulesAudit.Depense);
        await contexte.SaveChangesAsync(ct);
        return depense.Id;
    }
}
```

Vérifier en codant : le nom du `DbSet` d'enseignants (`contexte.Enseignants`), l'ordre `Prenom Nom` utilisé ailleurs pour le nom affiché (reprendre la même convention que `EnseignantLigne`), et que `GardeDroits.MessageRefus("voir les salaires")` produit bien « Vous n'avez pas le droit de voir les salaires… ».

`CalculSalaires.cs` : implémenter les règles décrites ci-dessus (méthodes pures, aucune dépendance).

`EnregistrementServices.cs` : `services.AddSingleton<ISalairesRepository, ServiceSalairesLocal>();`.

- [ ] **Step 4 : lancer** — même filtre, plus `FullyQualifiedName~EnregistrementServicesTests`. Expected : PASS.

- [ ] **Step 5 : commit** — fichiers listés, message `feat(salaires): service local du salaire prevu et du paiement, calcul du mois`.

---

### Task 6 : la catégorie des salaires quitte le formulaire générique

**Files:**
- Modify: `ViewModels/Modals/EnregistrerDepenseViewModel.cs`
- Test: `GenieSoft.Client.Tests/EnregistrerDepenseViewModelTests.cs`

- [ ] **Step 1 : test qui échoue**

```csharp
    [Fact]
    public void La_categorie_des_salaires_n_est_pas_proposee()
    {
        var salaires = new CategorieDepenseApiDto(CategorieDepense.IdSalairesEnseignants, CategorieDepense.NomSalairesEnseignants, Systeme: true, EtablissementId: null);

        var vm = new EnregistrerDepenseViewModel([salaires, CategorieEau], [ModeEspeces], new FakeCategorieDepenseRepository(), new FakeDepenseRepository());

        Assert.DoesNotContain(vm.CategoriesDisponibles, c => c.Id == CategorieDepense.IdSalairesEnseignants);
        Assert.Equal(CategorieEau.Id, vm.CategorieSelectionnee?.Id);
    }
```

- [ ] **Step 2 : lancer, constater l'échec** — filtre `FullyQualifiedName~EnregistrerDepenseViewModelTests`.

- [ ] **Step 3 : implémentation** — dans le constructeur :

```csharp
        // Un salaire ne passe que par « Payer » (onglet Salaires), qui garantit l'enseignant et le mois.
        CategoriesDisponibles = new ObservableCollection<CategorieDepenseApiDto>(
            categoriesDepense.Where(c => !c.EstArchive && c.Id != CategorieDepense.IdSalairesEnseignants));
```

- [ ] **Step 4 : lancer** — PASS.
- [ ] **Step 5 : commit** — `fix(salaires): la categorie des salaires n'est plus proposee dans « Enregistrer une depense »`.

---

### Task 7 : carte « Rémunération » de la fiche et modale « Définir le salaire »

Avant de commencer : section 3 de `COLLABORATEUR-DEMARRAGE.md`, ajouter l'exception « Lot salaires : `EnseignantsFicheView`, `FinancesView`, deux nouvelles modales — en cours, Claude » (même forme que l'exception du lot 1) et la commiter seule (`docs(collaborateur): exception de zone pour le lot salaires`).

**Files:**
- Create: `ViewModels/Modals/DefinirRemunerationViewModel.cs`, `Views/Modals/DefinirRemunerationView.axaml` (+ `.axaml.cs`), enregistrement de la vue au même endroit que `AnnulerDepenseView` (chercher `AnnulerDepenseViewModel` dans `Views/`/`App.axaml`/le `ViewLocator`)
- Modify: `ViewModels/Enseignants/EnseignantsFicheViewModel.cs`, `Views/Enseignants/EnseignantsFicheView.axaml`, `ViewModels/Enseignants/PresentationFicheEnseignant.cs`
- Test: `GenieSoft.Client.Tests/DefinirRemunerationViewModelTests.cs`, `GenieSoft.Client.Tests/EnseignantsFicheViewModelRemunerationTests.cs`, `PresentationFicheEnseignantTests.cs`

**Interfaces — Produces:**
- `PresentationFicheEnseignant.Remuneration(RemunerationApiDto?)` → « 150 000 FCFA par mois », « 2 000 FCFA de l'heure », « Aucun salaire prévu ».
- `DefinirRemunerationViewModel(Guid enseignantId, string nomEnseignant, RemunerationApiDto? actuelle, ISalairesRepository salaires) : ModalViewModelBase<bool>` ; `bool EstHoraire` ; `decimal? Montant` ; `string? ErreurMontant` ; `string? MessageErreur` ; `EnregistrerCommand`, `AnnulerCommand`.
- Fiche : `bool VoitRemuneration` (= `GardeDroits.Autorise(DepenseConsulter)`), `bool PeutDefinirRemuneration` (= `DepenseCreer`), `string RemunerationAffichee`, `string LibelleBoutonRemuneration` (« Définir » / « Modifier »), `DefinirRemunerationCommand`.

- [ ] **Step 1 : tests qui échouent**

```csharp
// PresentationFicheEnseignantTests
    [Theory]
    [InlineData(ModeRemuneration.Mensuel, 150000, "150 000 FCFA par mois")]
    [InlineData(ModeRemuneration.Horaire, 2000, "2 000 FCFA de l'heure")]
    public void La_remuneration_s_affiche_selon_le_mode(ModeRemuneration mode, double montant, string attendu) =>
        Assert.Equal(attendu, PresentationFicheEnseignant.Remuneration(new RemunerationApiDto(Guid.NewGuid(), mode, (decimal)montant)));

    [Fact]
    public void Sans_salaire_prevu_la_fiche_le_dit() =>
        Assert.Equal("Aucun salaire prévu", PresentationFicheEnseignant.Remuneration(null));

// DefinirRemunerationViewModelTests (faux ISalairesRepository enregistrant le dernier appel)
    [Fact] Un_montant_vide_ou_nul_affiche_une_erreur_et_n_enregistre_rien
    // Montant = null → ErreurMontant == "Le salaire doit être strictement positif." ; aucun appel
    [Fact] Enregistrer_transmet_le_mode_et_le_montant_puis_ferme
    // EstHoraire = true, Montant = 2000 → DefinirRemunerationAsync(id, Horaire, 2000) ; résultat de la modale == true
    [Fact] Une_DomainException_s_affiche_dans_MessageErreur
    [Fact] La_modale_reprend_le_salaire_actuel
    // actuelle = Mensuel 150000 → EstHoraire == false, Montant == 150000

// EnseignantsFicheViewModelRemunerationTests (support existant FicheEnseignantSupport)
    [Fact] Sans_depense_consulter_la_carte_est_masquee_et_le_salaire_n_est_pas_lu
    [Fact] Avec_depense_consulter_la_carte_affiche_le_salaire_prevu
    [Fact] Sans_depense_creer_le_bouton_definir_est_masque
```

Écrire chaque test en code complet ; pour la fiche, recopier la construction utilisée par `EnseignantsFicheViewModelStatutEtModificationTests` en ajoutant le faux `ISalairesRepository`.

- [ ] **Step 2 : lancer, constater l'échec** — filtre `FullyQualifiedName~PresentationFicheEnseignantTests|FullyQualifiedName~DefinirRemunerationViewModelTests|FullyQualifiedName~EnseignantsFicheViewModelRemunerationTests`.

- [ ] **Step 3 : implémentation**

`PresentationFicheEnseignant.Remuneration` : `FormaterFcfa` comme dans `EnregistrerDepenseViewModel` (`N0`, séparateur espace) ; « par mois » ou « de l'heure ».

`DefinirRemunerationViewModel` : patron d'`AnnulerDepenseViewModel` (validation → `EstEnCours` → appel → `Fermer(true)` ; `AppelApiEchoueException`/`DomainException` → `MessageErreur`). Validation : `Montant is null or <= 0` → « Le salaire doit être strictement positif. » ; `> 9_999_999_999.99m` → « Le salaire ne peut pas dépasser 9 999 999 999,99. ».

Vue : deux `RadioButton` (« Salaire mensuel » / « Payé à l'heure », liés à `EstHoraire`), un `NumericUpDown` montant (`Minimum=0`, `FormatString="N0"`), libellé dynamique « Salaire du mois (FCFA) » / « Prix d'une heure (FCFA) », boutons Annuler / Enregistrer ; même gabarit visuel que `AnnulerDepenseView`.

Fiche : constructeur prend un `ISalairesRepository` (constructeur sans paramètre : `ConteneurApplication.Fournisseur.GetRequiredService<ISalairesRepository>()`) ; dans `ChargerAsync`, seulement si `VoitRemuneration`, `ObtenirRemunerationAsync(enseignantId)` → `RemunerationAffichee`. `DefinirRemunerationAsync` ouvre la modale via `ServiceModal.Instance.OuvrirAsync`, puis relit la rémunération si résultat `true`. Carte XAML « Rémunération » sous la carte d'identité, `IsVisible="{Binding VoitRemuneration}"`, bouton `IsVisible="{Binding PeutDefinirRemuneration}"`.

- [ ] **Step 4 : lancer** — même filtre, PASS ; `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client` sans erreur XAML.
- [ ] **Step 5 : commit** — `feat(salaires): carte Remuneration de la fiche enseignant et modale du salaire prevu`.

---

### Task 8 : onglet « Salaires » et modale « Payer le salaire »

**Files:**
- Create: `ViewModels/Modals/PayerSalaireViewModel.cs`, `Views/Modals/PayerSalaireView.axaml` (+ `.axaml.cs`), `ViewModels/Finances/SalaireLigne.cs`
- Modify: `ViewModels/Finances/FinancesViewModel.cs`, `Views/Finances/FinancesView.axaml`
- Test: `GenieSoft.Client.Tests/PayerSalaireViewModelTests.cs`, `GenieSoft.Client.Tests/FinancesViewModelSalairesTests.cs`

**Interfaces — Consumes:** `ISalairesRepository`, `CalculSalaires`, `LigneSalaire`, `EtatSalaire` (tâche 5) ; `IEnseignantRepository` du poste pour la liste des enseignants (actifs et archivés).
**Produces:**
- `OngletFinances.Salaires` ; `EstOngletSalaires` ; `AfficherOngletSalairesCommand` ; `bool VoitSalaires` (= `DepenseConsulter`) ; `bool PeutPayerSalaire` (= `DepenseCreer`) ; `DateTimeOffset MoisSalaires` (mois en cours par défaut ; changement → recalcul) ; `ObservableCollection<SalaireLigne> LignesSalaires` ; `string TotalPrevuSalaires`, `TotalPayeSalaires`, `TotalResteSalaires` ; `PayerSalairePourLigneCommand(SalaireLigne)`.
- `SalaireLigne(LigneSalaire ligne)` : `Nom`, `PrevuAffiche` (« 150 000 FCFA », « 2 000 FCFA/h », « Aucun salaire prévu »), `PayeAffiche`, `ResteAffiche` (« Trop payé : 150 000 FCFA » si négatif, vide pour un horaire), `EtatAffiche` (« Payé », « Partiel », « Non payé », « Sans salaire prévu », « Trop payé »).
- `PayerSalaireViewModel(LigneSalaire ligne, DateTime mois, IReadOnlyList<ModePaiementApiDto> modes, ISalairesRepository salaires) : ModalViewModelBase<bool>` ; `bool EstHoraire` ; `decimal? NombreHeures` (change → `Montant = CalculSalaires.MontantPropose(...)`) ; `decimal? Montant` ; `DateTimeOffset? DatePaiement` ; `ModePaiementApiDto? ModeSelectionne` ; `string? Reference`, `Description` ; `string? DejaPayeAffiche` (« Déjà payé ce mois : 100 000 FCFA » si > 0) ; `bool DemandeConfirmationDoublePaiement` ; `EnregistrerCommand`, `ConfirmerDoublePaiementCommand`, `AnnulerCommand`.

- [ ] **Step 1 : tests qui échouent**

```csharp
// PayerSalaireViewModelTests (faux ISalairesRepository)
    [Fact] Un_mensuel_propose_le_reste_du_mois
    // ligne mensuel 150 000, payé 100 000 → Montant == 50 000 ; DejaPayeAffiche == "Déjà payé ce mois : 100 000 FCFA"
    [Fact] Un_horaire_recalcule_le_montant_avec_les_heures
    // horaire 2 000 ; NombreHeures = 12,5 → Montant == 25 000
    [Fact] Un_mois_deja_entierement_paye_demande_une_confirmation_avant_d_enregistrer
    // état Paye ; Enregistrer → DemandeConfirmationDoublePaiement == true, aucun appel ; ConfirmerDoublePaiement → un appel
    [Fact] Enregistrer_transmet_l_enseignant_le_mois_et_les_heures
    // PayerSalaireAsync reçoit EnseignantId, MoisPaye == mois, NombreHeures, ModePaiementId ; modale fermée avec true
    [Fact] Un_montant_vide_affiche_une_erreur
    // ErreurMontant == "Le montant doit être strictement positif."

// FinancesViewModelSalairesTests (construction de FinancesViewModel comme dans les tests existants de Finances + faux ISalairesRepository)
    [Fact] Sans_depense_consulter_l_onglet_salaires_est_masque_et_rien_n_est_lu
    [Fact] L_onglet_liste_les_enseignants_du_mois_avec_leurs_totaux
    // 2 enseignants mensuels 150 000 et 100 000, un paiement de 100 000 → TotalPrevuSalaires "250 000 FCFA", TotalPayeSalaires "100 000 FCFA",
    // TotalResteSalaires "150 000 FCFA"
    [Fact] Changer_de_mois_recalcule_les_lignes
```

Écrire chaque test en code complet.

- [ ] **Step 2 : lancer, constater l'échec** — filtre `FullyQualifiedName~PayerSalaireViewModelTests|FullyQualifiedName~FinancesViewModelSalairesTests`.

- [ ] **Step 3 : implémentation**

`FinancesViewModel` : ajouter `Salaires` à l'enum `OngletFinances` ; injecter `ISalairesRepository` et `IEnseignantRepository` (constructeur sans paramètre via `ConteneurApplication`) ; dans le chargement, si `VoitSalaires`, lire rémunérations et enseignants en parallèle des tâches existantes ; `RafraichirLignesSalaires()` appelle `CalculSalaires.Lignes(CalculSalaires.Mois(MoisSalaires.UtcDateTime), …, _depenses)` ; totaux : prévu = somme des mensuels, payé = somme de `Paye`, reste = somme des `Reste` positifs. `PayerSalairePourLigneAsync` ouvre `PayerSalaireViewModel` (même patron qu'`EnregistrerDepenseAsync`) puis `RechargerDonneesAsync()` si `true`.

Le contrôle d'accès du chargement (`AutoriseUnDe(PaiementConsulter, DepenseConsulter)`) reste inchangé.

`PayerSalaireViewModel` : patron d'`EnregistrerDepenseViewModel` (validation, `EstEnCours`, exceptions) ; confirmation **en ligne** (`DemandeConfirmationDoublePaiement`), jamais une 2e modale (une seule modale active : voir le commentaire de `DemandeConfirmationArchiverCategorie`).

Vue `FinancesView.axaml` : 4e bouton d'onglet « Salaires » (`IsVisible="{Binding VoitSalaires}"`), panneau `IsVisible="{Binding EstOngletSalaires}"` : `CalendarDatePicker` du mois (ou deux flèches mois précédent/suivant — reprendre le contrôle de date déjà utilisé dans la vue), bandeau des trois totaux, tableau Enseignant / Prévu / Payé ce mois / Reste / État / bouton « Payer » (`IsVisible` lié à `PeutPayerSalaire` du `DataContext` parent, comme le bouton « Annuler » d'une dépense). Mêmes styles que l'onglet Dépenses.

Vue `PayerSalaireView.axaml` : en-tête « Payer le salaire — {Nom}, {mois} », bandeau `DejaPayeAffiche`, heures (si `EstHoraire`), montant, date, mode, référence, description, bandeau de confirmation en ligne, boutons.

- [ ] **Step 4 : lancer** — même filtre, PASS ; build du client sans erreur XAML.

- [ ] **Step 5 : lancement réel** — utiliser la skill `run` pour ouvrir l'application, aller dans Finances > Salaires avec un compte administrateur, définir un salaire depuis une fiche, payer, vérifier la ligne dans Dépenses. Rapporter ce qui a été vu (ou dire explicitement que ce n'a pas pu être fait).

- [ ] **Step 6 : commit** — `feat(salaires): onglet Salaires de Finances et modale de paiement`.

---

### Task 9 : vérification d'ensemble, revue en attaquant, journaux

- [ ] **Step 1 : suites complètes, une fois chacune**

```bash
~/.dotnet/dotnet test tests/GenieSoft.Domain.Tests
~/.dotnet/dotnet test tests/GenieSoft.Application.Tests
~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests
~/.dotnet/dotnet test tests/GenieSoft.Api.Tests --filter "FullyQualifiedName~Depense"
~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests
```

Expected : tout passe, sauf les deux échecs connus de `SynchronisationBoutEnBoutTests` (`Un_bareme_notation_personnalise…`, `Un_motif_absence_personnalise…`), à signaler tels quels. La suite Data est longue (~30 min) : la lancer en arrière-plan et attendre sa fin.

- [ ] **Step 2 : revue en attaquant** (règle « sécurité prioritaire ») — vérifier et noter le résultat de chaque point :
  - poste trafiqué sans `depense.creer` qui pousse `remunerationenseignant` ou une dépense de salaire → refusé (tâche 3) ;
  - poste qui pousse une rémunération vers l'enseignant d'une autre école → `VerifierLiensDansLEcoleAsync` refuse (clé étrangère) ;
  - compte sans `depense.consulter` (enseignant, secrétariat) : rien ne descend (`remunerationenseignant`, `depense`), carte et onglet masqués, service local refuse ;
  - le tableau de bord (`dashboard-controle`) et l'export CSV des enseignants ne lisent pas les salaires (`grep -rn "Remuneration" dashboard-controle src/GenieSoft.Client/GenieSoft.Client/Services/*Export*`) ;
  - le journal d'audit des montants n'est lisible qu'avec `journal_audit.consulter` ;
  - limite connue à consigner : un compte `depense.annuler` peut pousser une modification d'autres champs d'une dépense (préexistant, hors lot) — la revérification de `VerifierSalaire` empêche seulement l'incohérence.

- [ ] **Step 3 : balayage** — `grep -rn "ObtenirCategoriesDepenseAsync\|CategoriesDisponibles" src/GenieSoft.Client` : aucun autre écran ne propose la catégorie des salaires pour une saisie libre (les filtres de l'onglet Dépenses peuvent l'afficher : c'est voulu).

- [ ] **Step 4 : journaux** — `COLLABORATEUR-DEMARRAGE.md` : section 3, exception du lot marquée terminée ; section 7, une entrée datée par commit du lot (quoi, quand, écrans de Saino Kader touchés, 37 migrations locales attendues). `PLAN/PROGRESSION.md` : section « Salaires des enseignants ».

- [ ] **Step 5 : commit** — `git add COLLABORATEUR-DEMARRAGE.md PLAN/PROGRESSION.md`, message `docs(journal): lot salaires des enseignants`. Puis `git fetch -q . main:integration/fusion-2026-09-22`. Ne pas pousser.
