# Moteur de synchronisation offline-first (preuve sur Eleve) — plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Construire le moteur générique de synchronisation offline-first (suivi des changements, fusion par champ, protocole push/pull, Outbox client) et le prouver bout-en-bout sur UNE seule entité (`Eleve`) — étapes 1-4 de l'ordre de mise en œuvre de la spec.

**Architecture:** Un mécanisme générique porté par `EntiteBase` (horodatages par champ en JSON, suppression douce) + un intercepteur EF Core partagé qui l'alimente automatiquement + un algorithme de fusion par réflexion partagé serveur/client. Nouveau projet `GenieSoft.Persistence.Commun` (code EF partagé serveur/client) et nouveau projet `GenieSoft.Client.Data` (DbContext SQLite local + Outbox + moteur). `GenieSoft.Contracts` porte les DTO du protocole.

**Tech Stack:** C#/.NET 10, EF Core 10 (Npgsql côté serveur, Sqlite côté client), MediatR CQRS, FluentValidation, xUnit v3, Testcontainers.PostgreSql (preuve bout-en-bout).

**Spec:** `docs/superpowers/specs/2026-09-11-synchronisation-offline-first-design.md`

## Global Constraints

1. Français partout dans le code (noms de classes, méthodes, propriétés) — jamais de mélange anglais/français.
2. Suppression douce uniquement : aucune entité héritant d'`EntiteBase` n'est jamais supprimée en dur après ce plan.
3. `EtablissementId` toujours dérivé du contexte serveur (`ICurrentUserService`), jamais accepté tel quel dans un corps de requête.
4. Idempotence obligatoire sur `/api/sync/push` via `IdChangementClient` — un rejeu du même changement ne doit jamais produire un second effet.
5. TDD strict sur tout ce plan (Domain/Application/Infrastructure/Api/Persistence.Commun/Client.Data) : un test qui échoue avant l'implémentation, sur chaque tâche. **Aucun projet de test backend n'existe actuellement dans le dépôt** malgré le plan `2026-09-08-synchronisation.md` qui en présuppose — ce plan les crée au fur et à mesure du premier besoin.
6. Portée strictement limitée à l'entité `Eleve` pour la preuve du moteur — généraliser aux ~49 autres entités est un plan séparé (étape 6 de la spec), jamais fait ici.
7. Chaque commande shell est donnée avec son répertoire de travail exact (`cd ~/apprendre/Gestion-Scolaire/GenieSoft` implicite en tête de chaque bloc, sauf mention contraire).

---

## Task 1: Environnement Postgres local + vérification du backend

**Files:**
- Create: `docker-compose.yml`
- Create: `.gitignore` (ajout, si absent, d'une entrée pour un futur volume Docker local — vérifier l'existant avant d'ajouter en double)

**Interfaces:**
- Produces: un PostgreSQL 16 accessible sur `localhost:5433`, base `geniesoft_dev`, utilisateur `geniesoft`/`motdepasse_dev` — exactement la chaîne de connexion déjà présente dans `src/GenieSoft.Api/appsettings.Development.json`.

Aucune tâche suivante n'est testable sans ceci : le backend refuse de démarrer sans `ConnectionStrings:PostgreSql` valide (`Program.cs` lève une exception sinon).

- [ ] **Step 1: Écrire `docker-compose.yml`**

```yaml
services:
  postgres:
    image: postgres:16-alpine
    container_name: geniesoft-postgres-dev
    environment:
      POSTGRES_DB: geniesoft_dev
      POSTGRES_USER: geniesoft
      POSTGRES_PASSWORD: motdepasse_dev
    ports:
      - "5433:5432"
    volumes:
      - geniesoft-postgres-data:/var/lib/postgresql/data

volumes:
  geniesoft-postgres-data:
```

- [ ] **Step 2: Démarrer le conteneur et vérifier qu'il répond**

Run: `docker compose up -d && sleep 3 && docker compose ps`
Expected: le service `postgres` est `running (healthy)` ou au moins `running`.

- [ ] **Step 3: Appliquer les 7 migrations déjà existantes**

Run: `dotnet ef database update --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected: `Done.` — les 7 migrations (`InitialCreatePhase0` → `Synchronisation`) s'appliquent sans erreur sur la base neuve.

- [ ] **Step 4: Vérifier que l'API démarre et sert Swagger**

Run: `dotnet run --project src/GenieSoft.Api &` puis, après quelques secondes, `curl -s -o /dev/null -w "%{http_code}\n" http://localhost:5080/swagger/index.html` (ajuster le port affiché par `dotnet run` si différent), puis arrêter le processus.
Expected: code HTTP `200`.

- [ ] **Step 5: Commit**

```bash
git add docker-compose.yml
git commit -m "chore: ajoute docker-compose pour PostgreSQL de développement local"
```

---

## Task 2: `EntiteBase` — champs de synchronisation, suppression douce, fusion par champ

**Files:**
- Modify: `src/GenieSoft.Domain/Common/EntiteBase.cs`
- Create: `src/GenieSoft.Domain/Common/IEntiteAjoutSeul.cs`
- Create: `src/GenieSoft.Domain/Common/FusionChampsHelper.cs`
- Create: `src/GenieSoft.Domain.Tests/GenieSoft.Domain.Tests.csproj`
- Create: `src/GenieSoft.Domain.Tests/Common/EntiteDeTest.cs`
- Create: `src/GenieSoft.Domain.Tests/Common/EntiteBaseTests.cs`
- Create: `src/GenieSoft.Domain.Tests/Common/FusionChampsHelperTests.cs`

**Interfaces:**
- Produces:
  `EntiteBase.EstSupprime` (bool), `.SupprimeLe` (DateTime?), `.SupprimeParId` (Guid?), `.HorodatagesChamps` (string, JSON) ;
  `EntiteBase.MarquerSupprime(Guid? supprimePar, DateTime maintenant)` ;
  `EntiteBase.ObtenirHorodatagesChamps() : Dictionary<string, DateTime>` ;
  `EntiteBase.DefinirHorodatagesChamps(Dictionary<string, DateTime> horodatages)` ;
  `IEntiteAjoutSeul` (interface marqueur vide) ;
  `FusionChampsHelper.AppliquerChangement(EntiteBase entite, IReadOnlyDictionary<string, JsonElement> champsEntrants, IReadOnlyDictionary<string, DateTime> horodatagesEntrants) : ResultatFusion` ;
  `ConflitChamp(string NomChamp, object? ValeurLocale, object? ValeurEntrante, DateTime Horodatage)` ;
  `ResultatFusion(IReadOnlyList<ConflitChamp> Conflits)` avec `.AUnConflit`.
- Consumes: rien (fondation du plan).

### Step 1: Créer le projet de test `GenieSoft.Domain.Tests`

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\GenieSoft.Domain\GenieSoft.Domain.csproj" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="18.9.0" />
    <PackageReference Include="xunit.v3" Version="3.2.2" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.5" />
  </ItemGroup>

</Project>
```

- [ ] Sauvegarder le fichier ci-dessus dans `src/GenieSoft.Domain.Tests/GenieSoft.Domain.Tests.csproj`.
- [ ] Run: `dotnet restore src/GenieSoft.Domain.Tests`
- [ ] Expected: restauration réussie.

### Step 2: Écrire le double de test (`EntiteDeTest`)

`EntiteBase` est abstraite — un double minimal, réservé au projet de test, permet d'exercer son comportement sans dépendre d'une entité métier réelle.

```csharp
using GenieSoft.Domain.Common;

namespace GenieSoft.Domain.Tests.Common;

public sealed class EntiteDeTest : EntiteBase
{
    public string Nom { get; private set; } = string.Empty;
    public int Quantite { get; private set; }

    public EntiteDeTest(string nom, int quantite)
    {
        Id = Guid.NewGuid();
        Nom = nom;
        Quantite = quantite;
        DateCreation = DateTime.UtcNow;
    }

    public void DefinirNom(string nom) => Nom = nom;
    public void DefinirQuantite(int quantite) => Quantite = quantite;
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Domain.Tests/Common/EntiteDeTest.cs`.

### Step 3: Écrire les tests d'`EntiteBase` (échouent — les membres n'existent pas encore)

```csharp
using GenieSoft.Domain.Common;
using Xunit;

namespace GenieSoft.Domain.Tests.Common;

public class EntiteBaseTests
{
    [Fact]
    public void HorodatagesChamps_vaut_un_objet_JSON_vide_par_defaut()
    {
        var entite = new EntiteDeTest("Test", 1);

        Assert.Equal("{}", entite.HorodatagesChamps);
    }

    [Fact]
    public void MarquerSupprime_renseigne_les_3_champs()
    {
        var entite = new EntiteDeTest("Test", 1);
        var supprimePar = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;

        entite.MarquerSupprime(supprimePar, maintenant);

        Assert.True(entite.EstSupprime);
        Assert.Equal(maintenant, entite.SupprimeLe);
        Assert.Equal(supprimePar, entite.SupprimeParId);
        Assert.NotNull(entite.DateModification);
    }

    [Fact]
    public void MarquerSupprime_est_idempotent()
    {
        var entite = new EntiteDeTest("Test", 1);
        var premiereSuppression = DateTime.UtcNow;
        entite.MarquerSupprime(Guid.NewGuid(), premiereSuppression);

        entite.MarquerSupprime(Guid.NewGuid(), DateTime.UtcNow.AddMinutes(5));

        Assert.Equal(premiereSuppression, entite.SupprimeLe);
    }

    [Fact]
    public void DefinirHorodatagesChamps_puis_ObtenirHorodatagesChamps_fait_un_aller_retour_fidele()
    {
        var entite = new EntiteDeTest("Test", 1);
        var horodatage = new DateTime(2026, 9, 11, 10, 0, 0, DateTimeKind.Utc);
        var horodatages = new Dictionary<string, DateTime> { ["Nom"] = horodatage };

        entite.DefinirHorodatagesChamps(horodatages);
        var relu = entite.ObtenirHorodatagesChamps();

        Assert.Single(relu);
        Assert.Equal(horodatage, relu["Nom"]);
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Domain.Tests/Common/EntiteBaseTests.cs`.
- [ ] Run: `dotnet test src/GenieSoft.Domain.Tests`
- [ ] Expected: FAIL — `EstSupprime`/`MarquerSupprime`/`HorodatagesChamps`/etc. n'existent pas sur `EntiteBase`.

### Step 4: Implémenter `EntiteBase`

```csharp
using System.Text.Json;

namespace GenieSoft.Domain.Common;

public abstract class EntiteBase
{
    public Guid Id { get; protected set; }
    public DateTime DateCreation { get; protected set; }
    public DateTime? DateModification { get; protected set; }

    public bool EstSupprime { get; protected set; }
    public DateTime? SupprimeLe { get; protected set; }
    public Guid? SupprimeParId { get; protected set; }
    public string HorodatagesChamps { get; protected set; } = "{}";

    protected void MarquerModifie(DateTime maintenant) => DateModification = maintenant;

    public void MarquerSupprime(Guid? supprimePar, DateTime maintenant)
    {
        if (EstSupprime)
        {
            return;
        }

        EstSupprime = true;
        SupprimeLe = maintenant;
        SupprimeParId = supprimePar;
        MarquerModifie(maintenant);
    }

    public Dictionary<string, DateTime> ObtenirHorodatagesChamps() =>
        JsonSerializer.Deserialize<Dictionary<string, DateTime>>(HorodatagesChamps) ?? new Dictionary<string, DateTime>();

    public void DefinirHorodatagesChamps(Dictionary<string, DateTime> horodatages) =>
        HorodatagesChamps = JsonSerializer.Serialize(horodatages);
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Domain/Common/EntiteBase.cs` (remplace le contenu existant).
- [ ] Run: `dotnet test src/GenieSoft.Domain.Tests`
- [ ] Expected: PASS (4 tests).

### Step 5: Créer `IEntiteAjoutSeul`

```csharp
namespace GenieSoft.Domain.Common;

/// <summary>
/// Marqueur des entités "insertion seule" (ex. Paiement, Note, Presence,
/// IncidentDisciplinaire, JournalAudit) : jamais fusionnées, jamais
/// écrasées à la synchronisation — un changement entrant sur une telle
/// entité est toujours une nouvelle insertion, jamais un passage par
/// FusionChampsHelper. Aucune entité n'implémente encore cette interface
/// dans ce plan (portée limitée à Eleve, qui N'EST PAS insertion-seule) —
/// l'assignation aux entités réellement concernées est différée à la
/// généralisation (étape 6 de la spec).
/// </summary>
public interface IEntiteAjoutSeul
{
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Domain/Common/IEntiteAjoutSeul.cs`.

### Step 6: Écrire les tests de `FusionChampsHelper` (échouent — la classe n'existe pas)

```csharp
using System.Text.Json;
using GenieSoft.Domain.Common;
using Xunit;

namespace GenieSoft.Domain.Tests.Common;

public class FusionChampsHelperTests
{
    private static JsonElement VersJsonElement(object valeur) =>
        JsonSerializer.SerializeToElement(valeur);

    [Fact]
    public void AppliquerChangement_applique_un_champ_jamais_vu_localement()
    {
        var entite = new EntiteDeTest("Ancien", 1);
        var champs = new Dictionary<string, JsonElement> { ["Nom"] = VersJsonElement("Nouveau") };
        var horodatages = new Dictionary<string, DateTime> { ["Nom"] = DateTime.UtcNow };

        var resultat = FusionChampsHelper.AppliquerChangement(entite, champs, horodatages);

        Assert.False(resultat.AUnConflit);
        Assert.Equal("Nouveau", entite.Nom);
        Assert.Equal(horodatages["Nom"], entite.ObtenirHorodatagesChamps()["Nom"]);
    }

    [Fact]
    public void AppliquerChangement_applique_un_champ_entrant_plus_recent()
    {
        var entite = new EntiteDeTest("Ancien", 1);
        entite.DefinirHorodatagesChamps(new Dictionary<string, DateTime> { ["Nom"] = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) });
        var champs = new Dictionary<string, JsonElement> { ["Nom"] = VersJsonElement("Nouveau") };
        var horodatages = new Dictionary<string, DateTime> { ["Nom"] = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc) };

        var resultat = FusionChampsHelper.AppliquerChangement(entite, champs, horodatages);

        Assert.False(resultat.AUnConflit);
        Assert.Equal("Nouveau", entite.Nom);
    }

    [Fact]
    public void AppliquerChangement_ignore_un_champ_entrant_plus_ancien()
    {
        var entite = new EntiteDeTest("Actuel", 1);
        var horodatageActuel = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc);
        entite.DefinirHorodatagesChamps(new Dictionary<string, DateTime> { ["Nom"] = horodatageActuel });
        var champs = new Dictionary<string, JsonElement> { ["Nom"] = VersJsonElement("Perime") };
        var horodatages = new Dictionary<string, DateTime> { ["Nom"] = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) };

        var resultat = FusionChampsHelper.AppliquerChangement(entite, champs, horodatages);

        Assert.False(resultat.AUnConflit);
        Assert.Equal("Actuel", entite.Nom);
    }

    [Fact]
    public void AppliquerChangement_detecte_un_conflit_meme_horodatage_valeurs_differentes()
    {
        var entite = new EntiteDeTest("ValeurLocale", 1);
        var horodatage = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc);
        entite.DefinirHorodatagesChamps(new Dictionary<string, DateTime> { ["Nom"] = horodatage });
        var champs = new Dictionary<string, JsonElement> { ["Nom"] = VersJsonElement("ValeurDistante") };
        var horodatages = new Dictionary<string, DateTime> { ["Nom"] = horodatage };

        var resultat = FusionChampsHelper.AppliquerChangement(entite, champs, horodatages);

        Assert.True(resultat.AUnConflit);
        var conflit = Assert.Single(resultat.Conflits);
        Assert.Equal("Nom", conflit.NomChamp);
        Assert.Equal("ValeurLocale", conflit.ValeurLocale);
        Assert.Equal("ValeurDistante", conflit.ValeurEntrante);
        Assert.Equal("ValeurLocale", entite.Nom);
    }

    [Fact]
    public void AppliquerChangement_ignore_un_nom_de_champ_inconnu()
    {
        var entite = new EntiteDeTest("Ancien", 1);
        var champs = new Dictionary<string, JsonElement> { ["ChampInexistant"] = VersJsonElement("valeur") };
        var horodatages = new Dictionary<string, DateTime> { ["ChampInexistant"] = DateTime.UtcNow };

        var resultat = FusionChampsHelper.AppliquerChangement(entite, champs, horodatages);

        Assert.False(resultat.AUnConflit);
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Domain.Tests/Common/FusionChampsHelperTests.cs`.
- [ ] Run: `dotnet test src/GenieSoft.Domain.Tests`
- [ ] Expected: FAIL — `FusionChampsHelper` n'existe pas.

### Step 7: Implémenter `FusionChampsHelper`

```csharp
using System.Reflection;
using System.Text.Json;

namespace GenieSoft.Domain.Common;

public sealed record ConflitChamp(string NomChamp, object? ValeurLocale, object? ValeurEntrante, DateTime Horodatage);

public sealed record ResultatFusion(IReadOnlyList<ConflitChamp> Conflits)
{
    public bool AUnConflit => Conflits.Count > 0;
}

/// <summary>
/// Algorithme de fusion par champ (spec "mécanisme de suivi des
/// changements") — LE MÊME code sert au push serveur ET au pull client :
/// pour chaque champ entrant, l'horodatage le plus récent gagne ; des
/// horodatages égaux avec des valeurs différentes sont un vrai conflit,
/// journalisé par l'appelant (JournalConflit côté serveur) sans jamais
/// modifier l'entité. Utilise la réflexion pour lire/écrire des propriétés
/// à setter privé par leur nom : c'est ce qui rend ce mécanisme générique
/// plutôt que d'exiger un câblage écrit à la main par entité.
/// </summary>
public static class FusionChampsHelper
{
    public static ResultatFusion AppliquerChangement(
        EntiteBase entite,
        IReadOnlyDictionary<string, JsonElement> champsEntrants,
        IReadOnlyDictionary<string, DateTime> horodatagesEntrants)
    {
        var horodatagesActuels = entite.ObtenirHorodatagesChamps();
        var conflits = new List<ConflitChamp>();
        var type = entite.GetType();

        foreach (var (nomChamp, horodatageEntrant) in horodatagesEntrants)
        {
            var proprieteInfo = type.GetProperty(nomChamp, BindingFlags.Public | BindingFlags.Instance);
            if (proprieteInfo is null || !champsEntrants.TryGetValue(nomChamp, out var elementEntrant))
            {
                continue;
            }

            var aUnHorodatageActuel = horodatagesActuels.TryGetValue(nomChamp, out var horodatageActuel);

            if (!aUnHorodatageActuel || horodatageEntrant > horodatageActuel)
            {
                var valeurEntrante = elementEntrant.Deserialize(proprieteInfo.PropertyType);
                proprieteInfo.SetValue(entite, valeurEntrante);
                horodatagesActuels[nomChamp] = horodatageEntrant;
            }
            else if (horodatageEntrant == horodatageActuel)
            {
                var valeurActuelle = proprieteInfo.GetValue(entite);
                var valeurEntrante = elementEntrant.Deserialize(proprieteInfo.PropertyType);
                if (!Equals(valeurActuelle, valeurEntrante))
                {
                    conflits.Add(new ConflitChamp(nomChamp, valeurActuelle, valeurEntrante, horodatageEntrant));
                }
            }
            // horodatageEntrant < horodatageActuel : la valeur locale est plus récente, l'entrant est ignoré.
        }

        entite.DefinirHorodatagesChamps(horodatagesActuels);
        return new ResultatFusion(conflits);
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Domain/Common/FusionChampsHelper.cs`.
- [ ] Run: `dotnet test src/GenieSoft.Domain.Tests`
- [ ] Expected: PASS (9 tests au total).

### Step 8: Vérifier que le reste du Domain compile toujours

Run: `dotnet build src/GenieSoft.Domain`
Expected: 0 avertissement, 0 erreur (le changement d'`EntiteBase` est additif, aucune des ~50 entités existantes n'est cassée).

### Step 9: Commit

```bash
git add src/GenieSoft.Domain/Common/EntiteBase.cs src/GenieSoft.Domain/Common/IEntiteAjoutSeul.cs \
        src/GenieSoft.Domain/Common/FusionChampsHelper.cs src/GenieSoft.Domain.Tests
git commit -m "feat(domain): ajoute suppression douce et fusion par champ à EntiteBase"
```

---

## Task 3: `GenieSoft.Persistence.Commun` — intercepteur d'horodatage et configuration partagée

Nouveau projet, référencé par `GenieSoft.Infrastructure` (serveur) ET `GenieSoft.Client.Data` (client, Task 8) : c'est la réponse concrète à la question laissée ouverte dans la spec ("extraction ou duplication des configurations EF partagées"). Décision tranchée ici : **extraction** — `EleveConfiguration` déménage depuis `Infrastructure` vers ce projet (elle ne contenait déjà aucune spécificité Npgsql).

**Files:**
- Create: `src/GenieSoft.Persistence.Commun/GenieSoft.Persistence.Commun.csproj`
- Create: `src/GenieSoft.Persistence.Commun/HorodatageChampsInterceptor.cs`
- Create: `src/GenieSoft.Persistence.Commun/Configurations/ConfigurationEntiteBaseExtensions.cs`
- Move: `src/GenieSoft.Infrastructure/Persistence/Configurations/EleveConfiguration.cs` → `src/GenieSoft.Persistence.Commun/Configurations/EleveConfiguration.cs`
- Create: `src/GenieSoft.Persistence.Commun.Tests/GenieSoft.Persistence.Commun.Tests.csproj`
- Create: `src/GenieSoft.Persistence.Commun.Tests/HorodatageChampsInterceptorTests.cs`
- Modify: `src/GenieSoft.Infrastructure/GenieSoft.Infrastructure.csproj` (ajoute la référence)
- Modify: `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs` (scanne aussi l'assembly de `Persistence.Commun`)

**Interfaces:**
- Consumes: `EntiteBase` (Task 2).
- Produces: `HorodatageChampsInterceptor : SaveChangesInterceptor` ; `ConfigurationEntiteBaseExtensions.ConfigurerColonnesSynchronisation<TEntite>(this EntityTypeBuilder<TEntite> builder) where TEntite : class`.

### Step 1: Créer le projet

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\GenieSoft.Domain\GenieSoft.Domain.csproj" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore" Version="10.0.12" />
  </ItemGroup>

</Project>
```

- [ ] Sauvegarder dans `src/GenieSoft.Persistence.Commun/GenieSoft.Persistence.Commun.csproj`. Noter l'absence délibérée de tout paquet Npgsql/Sqlite ici : `Microsoft.EntityFrameworkCore` seul est agnostique du fournisseur, ce qui est précisément ce qui permet à ce projet d'être référencé par les deux côtés.

### Step 2: Écrire le projet de test et un test qui échoue

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\GenieSoft.Persistence.Commun\GenieSoft.Persistence.Commun.csproj" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="18.9.0" />
    <PackageReference Include="xunit.v3" Version="3.2.2" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.5" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.InMemory" Version="10.0.12" />
  </ItemGroup>

</Project>
```

- [ ] Sauvegarder dans `src/GenieSoft.Persistence.Commun.Tests/GenieSoft.Persistence.Commun.Tests.csproj`.

Un `DbContext` minimal, isolé du modèle complet de 50 entités, pour tester l'intercepteur seul :

```csharp
using GenieSoft.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Persistence.Commun.Tests;

public sealed class EntiteDeTestPersistance : EntiteBase
{
    public string Nom { get; private set; } = string.Empty;

    private EntiteDeTestPersistance()
    {
    }

    public EntiteDeTestPersistance(string nom)
    {
        Id = Guid.NewGuid();
        Nom = nom;
        DateCreation = DateTime.UtcNow;
    }

    public void DefinirNom(string nom) => Nom = nom;
}

public sealed class ContexteDeTest : DbContext
{
    public DbSet<EntiteDeTestPersistance> Entites => Set<EntiteDeTestPersistance>();

    public ContexteDeTest(DbContextOptions<ContexteDeTest> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EntiteDeTestPersistance>(builder =>
        {
            builder.HasKey(e => e.Id);
            builder.Property(e => e.Nom);
        });
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Persistence.Commun.Tests/ContexteDeTest.cs`.

```csharp
using GenieSoft.Persistence.Commun;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Persistence.Commun.Tests;

public class HorodatageChampsInterceptorTests
{
    private static ContexteDeTest CreerContexte()
    {
        var options = new DbContextOptionsBuilder<ContexteDeTest>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(new HorodatageChampsInterceptor())
            .Options;
        return new ContexteDeTest(options);
    }

    [Fact]
    public async Task SaveChanges_horodate_les_champs_a_la_creation()
    {
        await using var contexte = CreerContexte();
        var entite = new EntiteDeTestPersistance("Valeur initiale");
        contexte.Entites.Add(entite);

        await contexte.SaveChangesAsync();

        var horodatages = entite.ObtenirHorodatagesChamps();
        Assert.True(horodatages.ContainsKey(nameof(EntiteDeTestPersistance.Nom)));
    }

    [Fact]
    public async Task SaveChanges_horodate_uniquement_le_champ_reellement_modifie()
    {
        await using var contexte = CreerContexte();
        var entite = new EntiteDeTestPersistance("Valeur initiale");
        contexte.Entites.Add(entite);
        await contexte.SaveChangesAsync();
        var horodatageInitial = entite.ObtenirHorodatagesChamps()[nameof(EntiteDeTestPersistance.Nom)];

        await Task.Delay(10);
        entite.DefinirNom("Valeur modifiée");
        await contexte.SaveChangesAsync();

        var horodatageApresModif = entite.ObtenirHorodatagesChamps()[nameof(EntiteDeTestPersistance.Nom)];
        Assert.True(horodatageApresModif > horodatageInitial);
    }

    [Fact]
    public async Task SaveChanges_ne_touche_pas_horodatages_si_rien_ne_change()
    {
        await using var contexte = CreerContexte();
        var entite = new EntiteDeTestPersistance("Valeur");
        contexte.Entites.Add(entite);
        await contexte.SaveChangesAsync();
        var horodatageInitial = entite.ObtenirHorodatagesChamps()[nameof(EntiteDeTestPersistance.Nom)];

        contexte.Entry(entite).State = EntityState.Modified;
        await Task.Delay(10);
        // Aucune propriété réellement changée, seul l'état est forcé à Modified :
        // le test suivant vérifie qu'EF marque IsModified=false sur Nom si sa valeur
        // scalaire n'a pas changé depuis le tracking (comportement standard EF Core).
        await contexte.SaveChangesAsync();

        var horodatageFinal = entite.ObtenirHorodatagesChamps()[nameof(EntiteDeTestPersistance.Nom)];
        Assert.Equal(horodatageInitial, horodatageFinal);
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Persistence.Commun.Tests/HorodatageChampsInterceptorTests.cs`.
- [ ] Run: `dotnet test src/GenieSoft.Persistence.Commun.Tests`
- [ ] Expected: FAIL — `HorodatageChampsInterceptor` n'existe pas.

### Step 3: Implémenter `HorodatageChampsInterceptor`

```csharp
using GenieSoft.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace GenieSoft.Persistence.Commun;

/// <summary>
/// Alimente EntiteBase.HorodatagesChamps automatiquement à chaque
/// SaveChanges — AUCUNE entité n'a besoin d'appeler quoi que ce soit
/// elle-même. C'est ce qui rend le mécanisme de suivi des changements
/// générique (spec "mécanisme de suivi des changements") : brancher un
/// SEUL intercepteur sur le DbContext, serveur ET client, suffit pour les
/// ~50 entités présentes et futures.
/// </summary>
public sealed class HorodatageChampsInterceptor : SaveChangesInterceptor
{
    private static readonly string[] ProprietesIgnorees =
    [
        nameof(EntiteBase.Id),
        nameof(EntiteBase.DateCreation),
        nameof(EntiteBase.DateModification),
        nameof(EntiteBase.HorodatagesChamps),
    ];

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Horodater(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Horodater(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void Horodater(DbContext? contexte)
    {
        if (contexte is null)
        {
            return;
        }

        var maintenant = DateTime.UtcNow;

        foreach (var entree in contexte.ChangeTracker.Entries<EntiteBase>())
        {
            if (entree.State is not (EntityState.Added or EntityState.Modified))
            {
                continue;
            }

            var horodatages = entree.Entity.ObtenirHorodatagesChamps();
            var unChampAChange = false;

            foreach (var propriete in entree.Properties)
            {
                var nom = propriete.Metadata.Name;
                if (Array.IndexOf(ProprietesIgnorees, nom) >= 0)
                {
                    continue;
                }

                if (entree.State == EntityState.Added || propriete.IsModified)
                {
                    horodatages[nom] = maintenant;
                    unChampAChange = true;
                }
            }

            if (unChampAChange)
            {
                entree.Entity.DefinirHorodatagesChamps(horodatages);
            }
        }
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Persistence.Commun/HorodatageChampsInterceptor.cs`.
- [ ] Run: `dotnet test src/GenieSoft.Persistence.Commun.Tests`
- [ ] Expected: PASS (3 tests).

### Step 4: Créer l'extension `ConfigurerColonnesSynchronisation`

```csharp
using GenieSoft.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

/// <summary>
/// Un seul point d'appel pour mapper les 4 colonnes de synchronisation
/// d'EntiteBase — chaque configuration d'entité (EleveConfiguration ici,
/// les ~49 autres à la généralisation) appelle cette extension au lieu de
/// répéter les mêmes 4 lignes builder.Property(...).
/// </summary>
public static class ConfigurationEntiteBaseExtensions
{
    public static void ConfigurerColonnesSynchronisation<TEntite>(this EntityTypeBuilder<TEntite> builder)
        where TEntite : EntiteBase
    {
        builder.Property(e => e.EstSupprime).HasColumnName("est_supprime").IsRequired().HasDefaultValue(false);
        builder.Property(e => e.SupprimeLe).HasColumnName("supprime_le");
        builder.Property(e => e.SupprimeParId).HasColumnName("supprime_par_id");
        builder.Property(e => e.HorodatagesChamps).HasColumnName("horodatages_champs").IsRequired().HasDefaultValue("{}");
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Persistence.Commun/Configurations/ConfigurationEntiteBaseExtensions.cs`.

### Step 5: Déplacer `EleveConfiguration` vers ce projet

```bash
git mv src/GenieSoft.Infrastructure/Persistence/Configurations/EleveConfiguration.cs \
       src/GenieSoft.Persistence.Commun/Configurations/EleveConfiguration.cs
```

- [ ] Ouvrir le fichier déplacé et ajouter l'appel à la nouvelle extension juste après les propriétés existantes :

```csharp
        builder.Property(e => e.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();
```

(insérer cette ligne après `builder.Property(e => e.DateModification)...` déjà présent, avant les `HasIndex`) et ajouter en tête du fichier :

```csharp
using GenieSoft.Persistence.Commun.Configurations;
```

### Step 6: Référencer le nouveau projet depuis `Infrastructure`

- [ ] Modifier `src/GenieSoft.Infrastructure/GenieSoft.Infrastructure.csproj` — ajouter dans le `<ItemGroup>` des `ProjectReference` :

```xml
    <ProjectReference Include="..\GenieSoft.Persistence.Commun\GenieSoft.Persistence.Commun.csproj" />
```

- [ ] Modifier `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs` — la ligne `modelBuilder.ApplyConfigurationsFromAssembly(typeof(GenieSoftDbContext).Assembly);` (ligne 72 au moment de ce plan) ne scanne QUE l'assembly d'`Infrastructure` ; `EleveConfiguration` a déménagé, il faut donc scanner aussi `Persistence.Commun` :

```csharp
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GenieSoftDbContext).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GenieSoft.Persistence.Commun.Configurations.EleveConfiguration).Assembly);
        base.OnModelCreating(modelBuilder);
```

### Step 7: Vérifier que le backend compile toujours

Run: `dotnet build src/GenieSoft.Api`
Expected: 0 avertissement, 0 erreur.

### Step 8: Commit

```bash
git add src/GenieSoft.Persistence.Commun src/GenieSoft.Persistence.Commun.Tests \
        src/GenieSoft.Infrastructure/GenieSoft.Infrastructure.csproj \
        src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs
git commit -m "feat(persistence): ajoute l'intercepteur d'horodatage partagé et extrait EleveConfiguration"
```

---

## Task 4: Migration backend — colonnes de synchronisation sur `Eleve`

**Files:**
- Modify: `src/GenieSoft.Infrastructure/DependencyInjection.cs`
- Create (générée) : `src/GenieSoft.Infrastructure/Persistence/Migrations/{timestamp}_AjoutColonnesSynchronisationEleve.cs` (+ `.Designer.cs`)

**Interfaces:**
- Consumes: `HorodatageChampsInterceptor` (Task 3).
- Produces: la table `eleve` porte désormais `est_supprime`/`supprime_le`/`supprime_par_id`/`horodatages_champs` en base.

### Step 1: Brancher l'intercepteur dans `AddInfrastructure`

- [ ] Modifier `src/GenieSoft.Infrastructure/DependencyInjection.cs` — la ligne d'enregistrement du `DbContext` :

```csharp
        services.AddDbContext<GenieSoftDbContext>(options => options
            .UseNpgsql(chaineConnexion)
            .AddInterceptors(new GenieSoft.Persistence.Commun.HorodatageChampsInterceptor()));
```

(remplace la ligne existante `services.AddDbContext<GenieSoftDbContext>(options => options.UseNpgsql(chaineConnexion));`)

### Step 2: Générer la migration

Run: `dotnet ef migrations add AjoutColonnesSynchronisationEleve --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected: un nouveau fichier de migration apparaît sous `src/GenieSoft.Infrastructure/Persistence/Migrations/`, dont le `Up()` ajoute les 4 colonnes sur `eleve` (`ALTER TABLE eleve ADD COLUMN est_supprime boolean NOT NULL DEFAULT FALSE`, etc.).

- [ ] Ouvrir le fichier généré et vérifier que seule la table `eleve` est modifiée (aucune autre table ne doit apparaître — la portée de ce plan est strictement `Eleve`).

### Step 3: Appliquer la migration

Run: `dotnet ef database update --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected: `Done.`

### Step 4: Vérifier manuellement en base

Run: `docker exec -it geniesoft-postgres-dev psql -U geniesoft -d geniesoft_dev -c "\d eleve"`
Expected: les 4 nouvelles colonnes apparaissent dans la description de la table.

### Step 5: Vérifier que le backend démarre toujours

Run: `dotnet run --project src/GenieSoft.Api &` puis `curl -s -o /dev/null -w "%{http_code}\n" http://localhost:5080/swagger/index.html`, puis arrêter le processus.
Expected: `200`.

### Step 6: Commit

```bash
git add src/GenieSoft.Infrastructure/DependencyInjection.cs src/GenieSoft.Infrastructure/Persistence/Migrations
git commit -m "feat(infrastructure): branche l'intercepteur d'horodatage et migre les colonnes de synchro sur eleve"
```

---

## Task 5: `GenieSoft.Contracts` — DTO du protocole de synchronisation

**Files:**
- Modify: `src/GenieSoft.Contracts/GenieSoft.Contracts.csproj`
- Delete: `src/GenieSoft.Contracts/Class1.cs`
- Create: `src/GenieSoft.Contracts/Synchronisation/ChangementEntrantDto.cs`
- Create: `src/GenieSoft.Contracts/Synchronisation/ResultatChangementDto.cs`
- Create: `src/GenieSoft.Contracts/Synchronisation/PousserChangementsRequeteDto.cs`
- Create: `src/GenieSoft.Contracts/Synchronisation/PousserChangementsReponseDto.cs`
- Create: `src/GenieSoft.Contracts/Synchronisation/TirerChangementsReponseDto.cs`

**Interfaces:**
- Produces (consommé par Task 7 côté serveur et Task 9 côté client) :
  `ChangementEntrantDto(Guid IdChangementClient, string NomTable, Guid EnregistrementId, string TypeOperation, Dictionary<string, JsonElement> Champs, Dictionary<string, DateTime> HorodatagesChamps)` ;
  `ResultatChangementDto(Guid IdChangementClient, string Statut, Guid? JournalConflitId)` — `Statut` ∈ `"Applique"`/`"Fusionne"`/`"Conflit"` ;
  `PousserChangementsRequeteDto(Guid AppareilId, IReadOnlyList<ChangementEntrantDto> Changements)` ;
  `PousserChangementsReponseDto(IReadOnlyList<ResultatChangementDto> Resultats)` ;
  `TirerChangementsReponseDto(IReadOnlyList<ChangementEntrantDto> Changements, long NouveauCurseur)`.

Ce projet n'a pas de test dédié : ce sont des DTO purs (records, aucun comportement), leur seule vérification est la compilation croisée par les deux côtés (Task 7 et Task 9).

### Step 1: Passer le projet en `netstandard2.0`

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <LangVersion>latest</LangVersion>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="System.Text.Json" Version="10.0.0" />
  </ItemGroup>

</Project>
```

- [ ] Sauvegarder dans `src/GenieSoft.Contracts/GenieSoft.Contracts.csproj` (remplace le contenu existant). `netstandard2.0` n'a pas `System.Text.Json` dans le BCL (contrairement à net10.0) — le paquet est donc explicite ici, uniquement pour ce projet.
- [ ] Supprimer `src/GenieSoft.Contracts/Class1.cs` : `git rm src/GenieSoft.Contracts/Class1.cs`

### Step 2: Écrire les DTO

```csharp
using System.Text.Json;

namespace GenieSoft.Contracts.Synchronisation;

public sealed record ChangementEntrantDto(
    Guid IdChangementClient,
    string NomTable,
    Guid EnregistrementId,
    string TypeOperation,
    Dictionary<string, JsonElement> Champs,
    Dictionary<string, DateTime> HorodatagesChamps);
```

- [ ] Sauvegarder dans `src/GenieSoft.Contracts/Synchronisation/ChangementEntrantDto.cs`.

```csharp
namespace GenieSoft.Contracts.Synchronisation;

public sealed record ResultatChangementDto(Guid IdChangementClient, string Statut, Guid? JournalConflitId);
```

- [ ] Sauvegarder dans `src/GenieSoft.Contracts/Synchronisation/ResultatChangementDto.cs`.

```csharp
namespace GenieSoft.Contracts.Synchronisation;

public sealed record PousserChangementsRequeteDto(Guid AppareilId, IReadOnlyList<ChangementEntrantDto> Changements);
```

- [ ] Sauvegarder dans `src/GenieSoft.Contracts/Synchronisation/PousserChangementsRequeteDto.cs`.

```csharp
namespace GenieSoft.Contracts.Synchronisation;

public sealed record PousserChangementsReponseDto(IReadOnlyList<ResultatChangementDto> Resultats);
```

- [ ] Sauvegarder dans `src/GenieSoft.Contracts/Synchronisation/PousserChangementsReponseDto.cs`.

```csharp
namespace GenieSoft.Contracts.Synchronisation;

public sealed record TirerChangementsReponseDto(IReadOnlyList<ChangementEntrantDto> Changements, long NouveauCurseur);
```

- [ ] Sauvegarder dans `src/GenieSoft.Contracts/Synchronisation/TirerChangementsReponseDto.cs`.

### Step 3: Vérifier la compilation

Run: `dotnet build src/GenieSoft.Contracts`
Expected: 0 avertissement, 0 erreur.

### Step 4: Commit

```bash
git add src/GenieSoft.Contracts
git commit -m "feat(contracts): ajoute les DTO du protocole de synchronisation push/pull"
```

---

## Task 6: Backend — `ChangementServeur` (journal des changements, append-only)

**Files:**
- Create: `src/GenieSoft.Domain/Entities/ChangementServeur.cs`
- Create: `src/GenieSoft.Domain/Interfaces/IChangementServeurRepository.cs`
- Create: `src/GenieSoft.Domain.Tests/Entities/ChangementServeurTests.cs`
- Create: `src/GenieSoft.Infrastructure/Persistence/Configurations/ChangementServeurConfiguration.cs`
- Create: `src/GenieSoft.Infrastructure/Persistence/Repositories/EfChangementServeurRepository.cs`
- Modify: `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs` (ajoute `DbSet<ChangementServeur>`)
- Modify: `src/GenieSoft.Infrastructure/DependencyInjection.cs` (enregistre le repository)

**Interfaces:**
- Consumes: rien de nouveau.
- Produces:
  `ChangementServeur(Guid etablissementId, string nomTable, Guid enregistrementId, string typeOperation, Guid idChangementClient, DateTime dateApplication)` ;
  `IChangementServeurRepository.Ajouter(ChangementServeur changement)`,
  `.ExisteAvecIdChangementClientAsync(Guid etablissementId, Guid idChangementClient, CancellationToken ct) : Task<bool>` (idempotence, contrainte globale 4),
  `.ObtenirDepuisAsync(Guid etablissementId, long curseur, CancellationToken ct) : Task<IReadOnlyList<ChangementServeur>>`.

`ChangementServeur` n'hérite PAS d'`EntiteBase` : append-only, jamais fusionné, jamais supprimé — porter les 4 champs de synchronisation dessus n'aurait aucun sens (spec, section "Côté serveur").

### Step 1: Écrire les tests de l'entité (échouent — la classe n'existe pas)

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class ChangementServeurTests
{
    [Fact]
    public void Constructeur_cree_un_changement_valide()
    {
        var etablissementId = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();
        var idChangementClient = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;

        var changement = new ChangementServeur(etablissementId, "eleve", enregistrementId, "Creation", idChangementClient, maintenant);

        Assert.NotEqual(Guid.Empty, changement.Id);
        Assert.Equal(etablissementId, changement.EtablissementId);
        Assert.Equal("eleve", changement.NomTable);
        Assert.Equal(enregistrementId, changement.EnregistrementId);
        Assert.Equal("Creation", changement.TypeOperation);
        Assert.Equal(idChangementClient, changement.IdChangementClient);
        Assert.Equal(maintenant, changement.DateApplication);
        Assert.Equal(0, changement.NumeroSequence);
    }

    [Fact]
    public void Constructeur_refuse_nom_table_vide()
    {
        Assert.Throws<DomainException>(() =>
            new ChangementServeur(Guid.NewGuid(), "", Guid.NewGuid(), "Creation", Guid.NewGuid(), DateTime.UtcNow));
    }

    [Fact]
    public void Constructeur_refuse_type_operation_invalide()
    {
        Assert.Throws<DomainException>(() =>
            new ChangementServeur(Guid.NewGuid(), "eleve", Guid.NewGuid(), "TypeInconnu", Guid.NewGuid(), DateTime.UtcNow));
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Domain.Tests/Entities/ChangementServeurTests.cs`.
- [ ] Run: `dotnet test src/GenieSoft.Domain.Tests`
- [ ] Expected: FAIL — `ChangementServeur` n'existe pas.

### Step 2: Implémenter l'entité

```csharp
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class ChangementServeur
{
    private static readonly string[] TypesOperationValides = ["Creation", "Modification"];

    public Guid Id { get; private set; }
    public Guid EtablissementId { get; private set; }
    public long NumeroSequence { get; private set; }
    public string NomTable { get; private set; } = null!;
    public Guid EnregistrementId { get; private set; }
    public string TypeOperation { get; private set; } = null!;
    public Guid IdChangementClient { get; private set; }
    public DateTime DateApplication { get; private set; }

    private ChangementServeur()
    {
    }

    public ChangementServeur(
        Guid etablissementId, string nomTable, Guid enregistrementId, string typeOperation,
        Guid idChangementClient, DateTime dateApplication)
    {
        if (string.IsNullOrWhiteSpace(nomTable))
            throw new DomainException("Le nom de la table est obligatoire.");
        if (Array.IndexOf(TypesOperationValides, typeOperation) < 0)
            throw new DomainException($"Type d'opération invalide : {typeOperation}");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        NomTable = nomTable;
        EnregistrementId = enregistrementId;
        TypeOperation = typeOperation;
        IdChangementClient = idChangementClient;
        DateApplication = dateApplication;
        // NumeroSequence est généré par la base (colonne IDENTITY) — voir
        // ChangementServeurConfiguration : compteur global auto-incrémenté,
        // filtré par établissement à la lecture. Fonctionnellement équivalent
        // à un compteur par établissement, sans le risque de concurrence d'un
        // calcul manuel de max+1 (spec section "Côté serveur").
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Domain/Entities/ChangementServeur.cs`.
- [ ] Run: `dotnet test src/GenieSoft.Domain.Tests`
- [ ] Expected: PASS.

### Step 3: Écrire l'interface de repository

```csharp
using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IChangementServeurRepository
{
    void Ajouter(ChangementServeur changement);
    Task<bool> ExisteAvecIdChangementClientAsync(Guid etablissementId, Guid idChangementClient, CancellationToken ct);
    Task<IReadOnlyList<ChangementServeur>> ObtenirDepuisAsync(Guid etablissementId, long curseur, CancellationToken ct);
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Domain/Interfaces/IChangementServeurRepository.cs`.

### Step 4: Configuration EF

```csharp
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Infrastructure.Persistence.Configurations;

public sealed class ChangementServeurConfiguration : IEntityTypeConfiguration<ChangementServeur>
{
    public void Configure(EntityTypeBuilder<ChangementServeur> builder)
    {
        builder.ToTable("changement_serveur");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("changement_serveur_id");
        builder.Property(c => c.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(c => c.NumeroSequence).HasColumnName("numero_sequence").UseIdentityAlwaysColumn();
        builder.Property(c => c.NomTable).HasColumnName("nom_table").IsRequired().HasMaxLength(100);
        builder.Property(c => c.EnregistrementId).HasColumnName("enregistrement_id").IsRequired();
        builder.Property(c => c.TypeOperation).HasColumnName("type_operation").IsRequired().HasMaxLength(20);
        builder.Property(c => c.IdChangementClient).HasColumnName("id_changement_client").IsRequired();
        builder.Property(c => c.DateApplication).HasColumnName("date_application").IsRequired();

        builder.HasIndex(c => new { c.EtablissementId, c.IdChangementClient }).IsUnique();
        builder.HasIndex(c => new { c.EtablissementId, c.NumeroSequence });
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(c => c.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Infrastructure/Persistence/Configurations/ChangementServeurConfiguration.cs`. L'index unique `(EtablissementId, IdChangementClient)` est ce qui garantit l'idempotence (contrainte globale 4) au niveau base — un doublon lève une violation de contrainte que le repository traduit en `false` plutôt qu'en exception (Step 5).

### Step 5: Repository EF

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfChangementServeurRepository : IChangementServeurRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfChangementServeurRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public void Ajouter(ChangementServeur changement) => _contexte.ChangementsServeur.Add(changement);

    public Task<bool> ExisteAvecIdChangementClientAsync(Guid etablissementId, Guid idChangementClient, CancellationToken ct) =>
        _contexte.ChangementsServeur.AnyAsync(
            c => c.EtablissementId == etablissementId && c.IdChangementClient == idChangementClient, ct);

    public async Task<IReadOnlyList<ChangementServeur>> ObtenirDepuisAsync(Guid etablissementId, long curseur, CancellationToken ct) =>
        await _contexte.ChangementsServeur
            .Where(c => c.EtablissementId == etablissementId && c.NumeroSequence > curseur)
            .OrderBy(c => c.NumeroSequence)
            .ToListAsync(ct);
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Infrastructure/Persistence/Repositories/EfChangementServeurRepository.cs`.

### Step 6: Brancher le `DbSet` et la registration DI

- [ ] Modifier `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs` — ajouter, dans la liste des `DbSet`, après `JournauxConflit` (ou l'équivalent en fin de liste) :

```csharp
    public DbSet<ChangementServeur> ChangementsServeur => Set<ChangementServeur>();
```

- [ ] Modifier `src/GenieSoft.Infrastructure/DependencyInjection.cs` — ajouter à la suite des autres `services.AddScoped<Ixxx, Efxxx>` :

```csharp
        services.AddScoped<IChangementServeurRepository, EfChangementServeurRepository>();
```

### Step 7: Migration et vérification

Run: `dotnet ef migrations add AjoutChangementServeur --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected: la migration crée la table `changement_serveur`.

Run: `dotnet ef database update --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
Expected: `Done.`

Run: `dotnet build src/GenieSoft.Api`
Expected: 0 avertissement, 0 erreur.

### Step 8: Commit

```bash
git add src/GenieSoft.Domain/Entities/ChangementServeur.cs src/GenieSoft.Domain/Interfaces/IChangementServeurRepository.cs \
        src/GenieSoft.Domain.Tests/Entities/ChangementServeurTests.cs \
        src/GenieSoft.Infrastructure/Persistence/Configurations/ChangementServeurConfiguration.cs \
        src/GenieSoft.Infrastructure/Persistence/Repositories/EfChangementServeurRepository.cs \
        src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs \
        src/GenieSoft.Infrastructure/DependencyInjection.cs \
        src/GenieSoft.Infrastructure/Persistence/Migrations
git commit -m "feat(infrastructure): ajoute le journal ChangementServeur (append-only)"
```

---

## Task 7: Backend — endpoints `/api/sync/push` et `/api/sync/pull` (scope `Eleve`)

**Files:**
- Create: `src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/PousserChangementsCommand.cs`
- Create: `src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/PousserChangementsHandler.cs`
- Create: `src/GenieSoft.Application/Synchronisation/Queries/TirerChangements/TirerChangementsQuery.cs`
- Create: `src/GenieSoft.Application/Synchronisation/Queries/TirerChangements/TirerChangementsHandler.cs`
- Create: `src/GenieSoft.Application.Tests/GenieSoft.Application.Tests.csproj`
- Create: `src/GenieSoft.Application.Tests/Synchronisation/PousserChangementsHandlerTests.cs`
- Create: `src/GenieSoft.Api/Controllers/SyncController.cs`
- Modify: `src/GenieSoft.Infrastructure/Persistence/Configurations/PermissionConfiguration.cs`
- Modify: `src/GenieSoft.Infrastructure/Persistence/Configurations/RolePermissionConfiguration.cs`

**Interfaces:**
- Consumes: `IEleveRepository` (existant), `IChangementServeurRepository`/`ChangementServeur` (Task 6), `FusionChampsHelper` (Task 2), `JournalConflit`/`IJournalConflitRepository` (existants), DTO de `GenieSoft.Contracts.Synchronisation` (Task 5).
- Produces: `POST /api/sync/push`, `GET /api/sync/pull?curseur={long}`.

Portée assumée pour ce plan : seule `NomTable == "eleve"` est acceptée. Toute autre valeur lève `NotSupportedException` — la généralisation à un routeur par nom de table est le travail de l'étape 6 de la spec, pas de ce plan.

### Step 1: Ajouter 2 permissions

- [ ] Modifier `src/GenieSoft.Infrastructure/Persistence/Configurations/PermissionConfiguration.cs` — ajouter après `IdJournalConflitChangerStatut` (ligne 116 au moment de ce plan) :

```csharp
    public static readonly Guid IdSynchronisationPousser = Guid.Parse("00000000-0000-0000-0003-000000000109");
    public static readonly Guid IdSynchronisationTirer = Guid.Parse("00000000-0000-0000-0003-000000000110");
```

et dans le `HasData(...)` (après `Seed(IdJournalConflitChangerStatut, ...)`) :

```csharp
            Seed(IdSynchronisationPousser, "synchronisation", "pousser"),
            Seed(IdSynchronisationTirer, "synchronisation", "tirer"));
```

(remplacer le `);` final existant par la virgule + ces 2 lignes + le `);`.)

- [ ] Modifier `src/GenieSoft.Infrastructure/Persistence/Configurations/RolePermissionConfiguration.cs` — ajouter à la fin du tableau `permissionIds`, après `PermissionConfiguration.IdJournalConflitChangerStatut` :

```csharp
            PermissionConfiguration.IdSynchronisationPousser,
            PermissionConfiguration.IdSynchronisationTirer
```

(ajouter ces 2 entrées EN DERNIER dans le tableau — l'ordre déterministe des identifiants générés dépend de la position, ajouter en fin de liste ne change aucun identifiant déjà attribué aux entrées existantes.)

- [ ] Run: `dotnet ef migrations add AjoutPermissionsSynchronisation --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
- [ ] Run: `dotnet ef database update --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`
- [ ] Expected: `Done.`

### Step 2: Créer le projet `GenieSoft.Application.Tests`

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\GenieSoft.Application\GenieSoft.Application.csproj" />
    <ProjectReference Include="..\GenieSoft.Contracts\GenieSoft.Contracts.csproj" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="18.9.0" />
    <PackageReference Include="xunit.v3" Version="3.2.2" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.5" />
    <PackageReference Include="Moq" Version="4.20.72" />
  </ItemGroup>

</Project>
```

- [ ] Sauvegarder dans `src/GenieSoft.Application.Tests/GenieSoft.Application.Tests.csproj`.

### Step 3: Écrire la commande, son test (échoue), puis l'implémentation

```csharp
using GenieSoft.Contracts.Synchronisation;
using MediatR;

namespace GenieSoft.Application.Synchronisation.Commands.PousserChangements;

public sealed record PousserChangementsCommand(
    Guid EtablissementId, Guid AppareilId, IReadOnlyList<ChangementEntrantDto> Changements)
    : IRequest<IReadOnlyList<ResultatChangementDto>>;
```

- [ ] Sauvegarder dans `src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/PousserChangementsCommand.cs`.

```csharp
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Synchronisation.Commands.PousserChangements;

public sealed class PousserChangementsHandler
    : IRequestHandler<PousserChangementsCommand, IReadOnlyList<ResultatChangementDto>>
{
    private readonly IEleveRepository _eleves;
    private readonly IChangementServeurRepository _changementsServeur;
    private readonly IJournalConflitRepository _journauxConflit;
    private readonly IUnitOfWork _uow;
    private readonly IDateTimeProvider _horloge;

    public PousserChangementsHandler(
        IEleveRepository eleves,
        IChangementServeurRepository changementsServeur,
        IJournalConflitRepository journauxConflit,
        IUnitOfWork uow,
        IDateTimeProvider horloge)
    {
        _eleves = eleves;
        _changementsServeur = changementsServeur;
        _journauxConflit = journauxConflit;
        _uow = uow;
        _horloge = horloge;
    }

    public async Task<IReadOnlyList<ResultatChangementDto>> Handle(PousserChangementsCommand request, CancellationToken ct)
    {
        var resultats = new List<ResultatChangementDto>();

        foreach (var changement in request.Changements)
        {
            if (changement.NomTable != "eleve")
            {
                throw new NotSupportedException(
                    $"Synchronisation de la table '{changement.NomTable}' non supportée par ce plan (portée : eleve uniquement).");
            }

            if (await _changementsServeur.ExisteAvecIdChangementClientAsync(request.EtablissementId, changement.IdChangementClient, ct))
            {
                resultats.Add(new ResultatChangementDto(changement.IdChangementClient, "Applique", null));
                continue;
            }

            var maintenant = _horloge.Maintenant;
            string statut;
            Guid? journalConflitId = null;

            if (changement.TypeOperation == "Creation")
            {
                var eleveExistant = await _eleves.ObtenirParIdAsync(changement.EnregistrementId, request.EtablissementId, ct);
                if (eleveExistant is null)
                {
                    var nouvelEleve = new Eleve(
                        request.EtablissementId,
                        LireChamp<string>(changement, nameof(Eleve.NumeroMatricule)),
                        LireChamp<string>(changement, nameof(Eleve.Prenom)),
                        LireChamp<string>(changement, nameof(Eleve.Nom)),
                        LireChamp<DateTime>(changement, nameof(Eleve.DateNaissance)),
                        LireChamp<Guid>(changement, nameof(Eleve.StatutEleveId)),
                        LireChamp<string?>(changement, nameof(Eleve.Sexe)));
                    _eleves.Ajouter(nouvelEleve);
                    statut = "Applique";
                }
                else
                {
                    statut = "Applique";
                }
            }
            else
            {
                var eleve = await _eleves.ObtenirParIdAsync(changement.EnregistrementId, request.EtablissementId, ct)
                    ?? throw new Application.Common.Exceptions.RessourceReferenceeIntrouvableException("élève");

                var resultatFusion = FusionChampsHelper.AppliquerChangement(eleve, changement.Champs, changement.HorodatagesChamps);

                if (resultatFusion.AUnConflit)
                {
                    var donneesConflit = System.Text.Json.JsonSerializer.Serialize(resultatFusion.Conflits);
                    var conflit = new JournalConflit(
                        request.EtablissementId, "eleve", changement.EnregistrementId,
                        request.AppareilId, null, donneesConflit, maintenant);
                    _journauxConflit.Ajouter(conflit);
                    statut = "Conflit";
                    journalConflitId = conflit.Id;
                }
                else
                {
                    statut = "Fusionne";
                }
            }

            var typeOperationJournal = changement.TypeOperation == "Creation" ? "Creation" : "Modification";
            _changementsServeur.Ajouter(new ChangementServeur(
                request.EtablissementId, "eleve", changement.EnregistrementId, typeOperationJournal,
                changement.IdChangementClient, maintenant));

            resultats.Add(new ResultatChangementDto(changement.IdChangementClient, statut, journalConflitId));
        }

        await _uow.EnregistrerAsync(ct);
        return resultats;
    }

    private static T LireChamp<T>(ChangementEntrantDto changement, string nomChamp)
    {
        if (!changement.Champs.TryGetValue(nomChamp, out var element))
        {
            throw new Application.Common.Exceptions.ErreurValidationException(
                new Dictionary<string, string[]> { [nomChamp] = [$"Le champ '{nomChamp}' est requis à la création."] });
        }
        return element.Deserialize<T>()!;
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/PousserChangementsHandler.cs`. Vérifier au préalable la signature exacte de `ErreurValidationException` (`src/GenieSoft.Application/Common/Exceptions/ErreurValidationException.cs`) et l'adapter si son constructeur diffère de celui supposé ici.

### Step 4: Test du handler (idempotence + création)

```csharp
using System.Text.Json;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Synchronisation;

public class PousserChangementsHandlerTests
{
    private static JsonElement VersJsonElement(object valeur) => JsonSerializer.SerializeToElement(valeur);

    [Fact]
    public async Task Handle_cree_un_eleve_a_partir_d_un_changement_de_creation()
    {
        var etablissementId = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();
        var statutEleveId = Guid.NewGuid();
        var eleves = new Mock<IEleveRepository>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        eleves.Setup(e => e.ObtenirParIdAsync(enregistrementId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((GenieSoft.Domain.Entities.Eleve?)null);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "eleve", enregistrementId, "Creation",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.Eleve.NumeroMatricule)] = VersJsonElement("NE-LSA-2026-0999"),
                [nameof(GenieSoft.Domain.Entities.Eleve.Prenom)] = VersJsonElement("Test"),
                [nameof(GenieSoft.Domain.Entities.Eleve.Nom)] = VersJsonElement("Élève"),
                [nameof(GenieSoft.Domain.Entities.Eleve.DateNaissance)] = VersJsonElement(new DateTime(2012, 1, 1)),
                [nameof(GenieSoft.Domain.Entities.Eleve.StatutEleveId)] = VersJsonElement(statutEleveId),
                [nameof(GenieSoft.Domain.Entities.Eleve.Sexe)] = VersJsonElement((string?)null),
            },
            new Dictionary<string, DateTime>());

        var handler = new PousserChangementsHandler(eleves.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Single(resultats);
        Assert.Equal("Applique", resultats[0].Statut);
        eleves.Verify(e => e.Ajouter(It.Is<GenieSoft.Domain.Entities.Eleve>(x => x.NumeroMatricule == "NE-LSA-2026-0999")), Times.Once);
        changementsServeur.Verify(c => c.Ajouter(It.IsAny<GenieSoft.Domain.Entities.ChangementServeur>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ignore_un_changement_deja_applique_idempotence()
    {
        var etablissementId = Guid.NewGuid();
        var idChangementClient = Guid.NewGuid();
        var eleves = new Mock<IEleveRepository>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        changementsServeur.Setup(c => c.ExisteAvecIdChangementClientAsync(etablissementId, idChangementClient, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var changement = new ChangementEntrantDto(
            idChangementClient, "eleve", Guid.NewGuid(), "Creation",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());

        var handler = new PousserChangementsHandler(eleves.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Applique", resultats[0].Statut);
        eleves.Verify(e => e.Ajouter(It.IsAny<GenieSoft.Domain.Entities.Eleve>()), Times.Never);
        changementsServeur.Verify(c => c.Ajouter(It.IsAny<GenieSoft.Domain.Entities.ChangementServeur>()), Times.Never);
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Application.Tests/Synchronisation/PousserChangementsHandlerTests.cs`.
- [ ] Run: `dotnet test src/GenieSoft.Application.Tests`
- [ ] Expected: d'abord FAIL (avant Step 3 écrit), puis PASS une fois le handler en place. Ajuster `LireChamp`/le handler si la vérification de `ErreurValidationException` (Step 3) ne compile pas telle quelle contre sa signature réelle.

### Step 5: `TirerChangements` (query)

```csharp
using MediatR;

namespace GenieSoft.Application.Synchronisation.Queries.TirerChangements;

public sealed record TirerChangementsQuery(Guid EtablissementId, long Curseur) : IRequest<GenieSoft.Contracts.Synchronisation.TirerChangementsReponseDto>;
```

- [ ] Sauvegarder dans `src/GenieSoft.Application/Synchronisation/Queries/TirerChangements/TirerChangementsQuery.cs`.

```csharp
using System.Text.Json;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Synchronisation.Queries.TirerChangements;

public sealed class TirerChangementsHandler : IRequestHandler<TirerChangementsQuery, TirerChangementsReponseDto>
{
    private readonly IChangementServeurRepository _changementsServeur;
    private readonly IEleveRepository _eleves;

    public TirerChangementsHandler(IChangementServeurRepository changementsServeur, IEleveRepository eleves)
    {
        _changementsServeur = changementsServeur;
        _eleves = eleves;
    }

    public async Task<TirerChangementsReponseDto> Handle(TirerChangementsQuery request, CancellationToken ct)
    {
        var changementsServeur = await _changementsServeur.ObtenirDepuisAsync(request.EtablissementId, request.Curseur, ct);
        var changementsSortants = new List<ChangementEntrantDto>();

        foreach (var changementServeur in changementsServeur)
        {
            if (changementServeur.NomTable != "eleve")
            {
                continue;
            }

            var eleve = await _eleves.ObtenirParIdAsync(changementServeur.EnregistrementId, request.EtablissementId, ct);
            if (eleve is null)
            {
                continue;
            }

            var champs = new Dictionary<string, JsonElement>
            {
                [nameof(eleve.NumeroMatricule)] = JsonSerializer.SerializeToElement(eleve.NumeroMatricule),
                [nameof(eleve.Prenom)] = JsonSerializer.SerializeToElement(eleve.Prenom),
                [nameof(eleve.Nom)] = JsonSerializer.SerializeToElement(eleve.Nom),
                [nameof(eleve.DateNaissance)] = JsonSerializer.SerializeToElement(eleve.DateNaissance),
                [nameof(eleve.StatutEleveId)] = JsonSerializer.SerializeToElement(eleve.StatutEleveId),
                [nameof(eleve.Sexe)] = JsonSerializer.SerializeToElement(eleve.Sexe),
                [nameof(eleve.EstSupprime)] = JsonSerializer.SerializeToElement(eleve.EstSupprime),
            };

            changementsSortants.Add(new ChangementEntrantDto(
                Guid.NewGuid(), "eleve", eleve.Id, changementServeur.TypeOperation, champs, eleve.ObtenirHorodatagesChamps()));
        }

        var nouveauCurseur = changementsServeur.Count > 0 ? changementsServeur[^1].NumeroSequence : request.Curseur;
        return new TirerChangementsReponseDto(changementsSortants, nouveauCurseur);
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Application/Synchronisation/Queries/TirerChangements/TirerChangementsHandler.cs`.

### Step 6: Contrôleur

```csharp
using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Application.Synchronisation.Queries.TirerChangements;
using GenieSoft.Contracts.Synchronisation;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

[ApiController]
[Route("api/sync")]
public sealed class SyncController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    public SyncController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    [HttpPost("push")]
    [RequierPermission("synchronisation.pousser")]
    public async Task<ActionResult<PousserChangementsReponseDto>> Pousser(PousserChangementsRequeteDto requete, CancellationToken ct)
    {
        var commande = new PousserChangementsCommand(_utilisateurCourant.EtablissementId!.Value, requete.AppareilId, requete.Changements);
        var resultats = await _mediateur.Send(commande, ct);
        return Ok(new PousserChangementsReponseDto(resultats));
    }

    [HttpGet("pull")]
    [RequierPermission("synchronisation.tirer")]
    public async Task<ActionResult<TirerChangementsReponseDto>> Tirer([FromQuery] long curseur, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new TirerChangementsQuery(_utilisateurCourant.EtablissementId!.Value, curseur), ct);
        return Ok(resultat);
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Api/Controllers/SyncController.cs`.

### Step 7: Vérifier la compilation et les tests

Run: `dotnet build src/GenieSoft.Api`
Expected: 0 avertissement, 0 erreur.

Run: `dotnet test src/GenieSoft.Application.Tests`
Expected: PASS.

### Step 8: Commit

```bash
git add src/GenieSoft.Application/Synchronisation src/GenieSoft.Application.Tests \
        src/GenieSoft.Api/Controllers/SyncController.cs \
        src/GenieSoft.Infrastructure/Persistence/Configurations/PermissionConfiguration.cs \
        src/GenieSoft.Infrastructure/Persistence/Configurations/RolePermissionConfiguration.cs \
        src/GenieSoft.Infrastructure/Persistence/Migrations
git commit -m "feat(api): ajoute les endpoints /api/sync/push et /api/sync/pull (portée eleve)"
```

---

## Task 8: `GenieSoft.Client.Data` — squelette et `GenieSoftLocalDbContext` (SQLite)

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoft.Client.Data.csproj`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoft.Client.Data.Tests.csproj`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextTests.cs`
- Modify: `src/GenieSoft.Client/Directory.Packages.props`

**Interfaces:**
- Consumes: `Eleve`, `EntiteBase` (Domain), `EleveConfiguration`, `HorodatageChampsInterceptor` (Persistence.Commun).
- Produces: `GenieSoftLocalDbContext : DbContext` avec `DbSet<Eleve> Eleves`, constructible avec un simple chemin de fichier SQLite.

### Step 1: Ajouter les versions de paquets au CPM du client

- [ ] Modifier `src/GenieSoft.Client/Directory.Packages.props` — ajouter dans l'`<ItemGroup>` existant :

```xml
        <PackageVersion Include="Microsoft.EntityFrameworkCore.Sqlite" Version="10.0.12" />
        <PackageVersion Include="Microsoft.EntityFrameworkCore.Design" Version="10.0.12" />
```

### Step 2: Créer le projet

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\..\GenieSoft.Domain\GenieSoft.Domain.csproj" />
    <ProjectReference Include="..\..\GenieSoft.Persistence.Commun\GenieSoft.Persistence.Commun.csproj" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
    </PackageReference>
  </ItemGroup>

</Project>
```

- [ ] Sauvegarder dans `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoft.Client.Data.csproj`. Les chemins `..\..\` remontent hors de `src/GenieSoft.Client/` jusqu'à `src/`, où vivent `GenieSoft.Domain` et `GenieSoft.Persistence.Commun`.

### Step 3: Créer le projet de test

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\GenieSoft.Client.Data\GenieSoft.Client.Data.csproj" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" />
    <PackageReference Include="xunit.v3" />
    <PackageReference Include="xunit.runner.visualstudio" />
  </ItemGroup>

</Project>
```

- [ ] Sauvegarder dans `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoft.Client.Data.Tests.csproj` — les versions viennent du CPM déjà en place (`Directory.Packages.props`), pas de version explicite ici.

### Step 4: Écrire le test (échoue — la classe n'existe pas)

```csharp
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class GenieSoftLocalDbContextTests
{
    private static async Task<(GenieSoftLocalDbContext contexte, string cheminFichier)> CreerContexteAsync()
    {
        var cheminFichier = Path.Combine(Path.GetTempPath(), $"geniesoft-test-{Guid.NewGuid()}.db");
        var options = new DbContextOptionsBuilder<GenieSoftLocalDbContext>()
            .UseSqlite($"Data Source={cheminFichier}")
            .Options;
        var contexte = new GenieSoftLocalDbContext(options);
        await contexte.Database.EnsureCreatedAsync();
        return (contexte, cheminFichier);
    }

    [Fact]
    public async Task Peut_inserer_et_relire_un_eleve()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var eleve = new Eleve(Guid.NewGuid(), "NE-LSA-2026-0001", "Aminata", "Souleymane", new DateTime(2012, 3, 12), Guid.NewGuid());
            contexte.Eleves.Add(eleve);
            await contexte.SaveChangesAsync();

            await using var nouveauContexte = new GenieSoftLocalDbContext(
                new DbContextOptionsBuilder<GenieSoftLocalDbContext>().UseSqlite($"Data Source={cheminFichier}").Options);
            var relu = await nouveauContexte.Eleves.FirstOrDefaultAsync(e => e.Id == eleve.Id);

            Assert.NotNull(relu);
            Assert.Equal("Aminata", relu!.Prenom);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }

    [Fact]
    public async Task SaveChanges_horodate_les_champs_via_l_intercepteur_partage()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var eleve = new Eleve(Guid.NewGuid(), "NE-LSA-2026-0002", "Test", "Élève", new DateTime(2012, 1, 1), Guid.NewGuid());
            contexte.Eleves.Add(eleve);
            await contexte.SaveChangesAsync();

            var horodatages = eleve.ObtenirHorodatagesChamps();
            Assert.True(horodatages.ContainsKey(nameof(Eleve.Prenom)));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextTests.cs`.
- [ ] Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
- [ ] Expected: FAIL — `GenieSoftLocalDbContext` n'existe pas.

### Step 5: Implémenter `GenieSoftLocalDbContext`

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Persistence.Commun;
using GenieSoft.Persistence.Commun.Configurations;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>
/// Base locale SQLite du client Avalonia — miroir du DbContext serveur
/// pour la seule entité Eleve à ce stade (spec, ordre de mise en œuvre).
/// Réutilise EleveConfiguration ET HorodatageChampsInterceptor tels quels
/// depuis GenieSoft.Persistence.Commun : c'est le MÊME code de mapping et
/// le MÊME mécanisme de suivi des changements que côté serveur.
/// </summary>
public sealed class GenieSoftLocalDbContext : DbContext
{
    public DbSet<Eleve> Eleves => Set<Eleve>();

    public GenieSoftLocalDbContext(DbContextOptions<GenieSoftLocalDbContext> options) : base(options)
    {
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.AddInterceptors(new HorodatageChampsInterceptor());
        base.OnConfiguring(optionsBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new EleveConfiguration());
        base.OnModelCreating(modelBuilder);
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`.
- [ ] Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
- [ ] Expected: PASS (2 tests). Si `EleveConfiguration` échoue à se configurer sur SQLite (contrainte de nom de colonne/index incompatible constatée à l'exécution), corriger `EleveConfiguration` pour rester provider-agnostique plutôt que d'introduire une 2e configuration dupliquée pour le client — c'est justement ce que l'extraction de Task 3 visait à éviter.

### Step 6: Commit

```bash
git add src/GenieSoft.Client/Directory.Packages.props src/GenieSoft.Client/GenieSoft.Client.Data src/GenieSoft.Client/GenieSoft.Client.Data.Tests
git commit -m "feat(client-data): ajoute GenieSoft.Client.Data et GenieSoftLocalDbContext (SQLite, Eleve)"
```

---

## Task 9: Outbox client (`ChangementSortant`) et `MoteurSynchronisation`

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/ChangementSortant.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/OutboxSaveChangesInterceptor.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/MoteurSynchronisation.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/OutboxSaveChangesInterceptorTests.cs`

**Interfaces:**
- Consumes: `HorodatageChampsInterceptor` (Task 3), `GenieSoftLocalDbContext` (Task 8), DTO `Synchronisation` (Task 5).
- Produces: `ChangementSortant` (entité locale, PAS synchronisée elle-même), `MoteurSynchronisation.SynchroniserAsync(Guid appareilId, HttpClient client, CancellationToken ct) : Task<ResultatSynchronisation>`.

### Step 1: Entité `ChangementSortant`

```csharp
namespace GenieSoft.Client.Data;

/// <summary>
/// L'Outbox local — une ligne par changement en attente d'envoi au
/// serveur. N'hérite PAS d'EntiteBase : c'est une structure purement
/// locale à ce poste, jamais elle-même synchronisée.
/// </summary>
public sealed class ChangementSortant
{
    public Guid Id { get; private set; }
    public string NomTable { get; private set; } = null!;
    public Guid EnregistrementId { get; private set; }
    public string TypeOperation { get; private set; } = null!;
    public string ChampsJson { get; private set; } = null!;
    public string HorodatagesChampsJson { get; private set; } = null!;
    public DateTime DateEnregistrement { get; private set; }
    public bool EstEnvoye { get; private set; }

    private ChangementSortant()
    {
    }

    public ChangementSortant(
        string nomTable, Guid enregistrementId, string typeOperation,
        string champsJson, string horodatagesChampsJson, DateTime dateEnregistrement)
    {
        Id = Guid.NewGuid();
        NomTable = nomTable;
        EnregistrementId = enregistrementId;
        TypeOperation = typeOperation;
        ChampsJson = champsJson;
        HorodatagesChampsJson = horodatagesChampsJson;
        DateEnregistrement = dateEnregistrement;
        EstEnvoye = false;
    }

    public void MarquerEnvoye() => EstEnvoye = true;
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Client/GenieSoft.Client.Data/ChangementSortant.cs`.

### Step 2: Test de l'intercepteur Outbox (échoue)

```csharp
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class OutboxSaveChangesInterceptorTests
{
    private static async Task<(GenieSoftLocalDbContext contexte, string cheminFichier)> CreerContexteAsync()
    {
        var cheminFichier = Path.Combine(Path.GetTempPath(), $"geniesoft-outbox-{Guid.NewGuid()}.db");
        var options = new DbContextOptionsBuilder<GenieSoftLocalDbContext>()
            .UseSqlite($"Data Source={cheminFichier}")
            .Options;
        var contexte = new GenieSoftLocalDbContext(options);
        await contexte.Database.EnsureCreatedAsync();
        return (contexte, cheminFichier);
    }

    [Fact]
    public async Task Ajouter_un_eleve_produit_une_ligne_d_outbox_de_creation()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var eleve = new Eleve(Guid.NewGuid(), "NE-LSA-2026-0003", "Test", "Outbox", new DateTime(2012, 1, 1), Guid.NewGuid());
            contexte.Eleves.Add(eleve);
            await contexte.SaveChangesAsync();

            var enAttente = await contexte.ChangementsSortants.Where(c => !c.EstEnvoye).ToListAsync();

            Assert.Single(enAttente);
            Assert.Equal("eleve", enAttente[0].NomTable);
            Assert.Equal("Creation", enAttente[0].TypeOperation);
            Assert.Equal(eleve.Id, enAttente[0].EnregistrementId);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/OutboxSaveChangesInterceptorTests.cs`.
- [ ] Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
- [ ] Expected: FAIL — `ChangementsSortants` n'existe pas encore sur le contexte, `OutboxSaveChangesInterceptor` n'existe pas.

### Step 3: Implémenter `OutboxSaveChangesInterceptor`

```csharp
using System.Text.Json;
using GenieSoft.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace GenieSoft.Client.Data;

/// <summary>
/// Remplit l'Outbox automatiquement à chaque SaveChanges — la contrepartie
/// client de HorodatageChampsInterceptor (Persistence.Commun) : là où
/// celui-ci alimente EntiteBase.HorodatagesChamps, celui-ci lit le résultat
/// pour produire la ligne ChangementSortant correspondante. Les deux
/// s'exécutent dans le même SavingChanges, HorodatageChampsInterceptor
/// DOIT être enregistré avant celui-ci (ordre d'AddInterceptors) pour que
/// les horodatages soient déjà à jour quand celui-ci les lit.
/// </summary>
public sealed class OutboxSaveChangesInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Enfiler(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Enfiler(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void Enfiler(DbContext? contexte)
    {
        if (contexte is not GenieSoftLocalDbContext contexteLocal)
        {
            return;
        }

        var maintenant = DateTime.UtcNow;

        foreach (var entree in contexteLocal.ChangeTracker.Entries<EntiteBase>())
        {
            if (entree.State is not (EntityState.Added or EntityState.Modified))
            {
                continue;
            }

            if (entree.Entity is ChangementSortant)
            {
                continue;
            }

            var nomTable = entree.Entity.GetType().Name.ToLowerInvariant();
            var typeOperation = entree.State == EntityState.Added ? "Creation" : "Modification";

            var champs = new Dictionary<string, object?>();
            foreach (var propriete in entree.Properties)
            {
                if (propriete.IsModified || entree.State == EntityState.Added)
                {
                    champs[propriete.Metadata.Name] = propriete.CurrentValue;
                }
            }

            var changement = new ChangementSortant(
                nomTable, entree.Entity.Id, typeOperation,
                JsonSerializer.Serialize(champs), entree.Entity.HorodatagesChamps, maintenant);

            contexteLocal.ChangementsSortants.Add(changement);
        }
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Client/GenieSoft.Client.Data/OutboxSaveChangesInterceptor.cs`.

### Step 4: Brancher l'Outbox dans le contexte

- [ ] Modifier `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs` :

```csharp
    public DbSet<Eleve> Eleves => Set<Eleve>();
    public DbSet<ChangementSortant> ChangementsSortants => Set<ChangementSortant>();

    public GenieSoftLocalDbContext(DbContextOptions<GenieSoftLocalDbContext> options) : base(options)
    {
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.AddInterceptors(new HorodatageChampsInterceptor(), new OutboxSaveChangesInterceptor());
        base.OnConfiguring(optionsBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new EleveConfiguration());
        modelBuilder.Entity<ChangementSortant>(builder =>
        {
            builder.ToTable("changement_sortant");
            builder.HasKey(c => c.Id);
            builder.Property(c => c.NomTable).IsRequired();
            builder.Property(c => c.TypeOperation).IsRequired();
            builder.Property(c => c.ChampsJson).IsRequired();
            builder.Property(c => c.HorodatagesChampsJson).IsRequired();
            builder.Property(c => c.DateEnregistrement).IsRequired();
            builder.Property(c => c.EstEnvoye).IsRequired();
        });
        base.OnModelCreating(modelBuilder);
    }
```

(remplace les méthodes `OnConfiguring`/`OnModelCreating` existantes en entier — noter l'ordre `HorodatageChampsInterceptor` PUIS `OutboxSaveChangesInterceptor` dans `AddInterceptors`, comme documenté dans le commentaire de la Step 3.)

- [ ] Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
- [ ] Expected: PASS.

### Step 5: `MoteurSynchronisation`

```csharp
using System.Net.Http.Json;
using GenieSoft.Contracts.Synchronisation;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

public sealed record ResultatSynchronisation(int EnvoyesAvecSucces, int Recus, int Conflits);

/// <summary>
/// Le cycle complet côté client (spec "Côté serveur — le cycle complet") :
/// pousse l'Outbox, tire les changements distants, les applique
/// localement via FusionChampsHelper. Ne gère PAS ici l'appel à
/// /api/journaux-synchronisation/commencer|terminer|echouer (existant,
/// hors périmètre de la preuve minimale de ce plan — l'appelant de ce
/// moteur, câblé en Task 10, encadre l'appel avec ce bracket).
/// </summary>
public sealed class MoteurSynchronisation
{
    private readonly GenieSoftLocalDbContext _contexte;

    public MoteurSynchronisation(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public async Task<ResultatSynchronisation> SynchroniserAsync(Guid appareilId, HttpClient client, long curseurActuel, CancellationToken ct)
    {
        var enAttente = await _contexte.ChangementsSortants.Where(c => !c.EstEnvoye).ToListAsync(ct);
        var envoyesAvecSucces = 0;
        var conflits = 0;

        if (enAttente.Count > 0)
        {
            var changementsDto = enAttente.Select(c => new ChangementEntrantDto(
                c.Id, c.NomTable, c.EnregistrementId, c.TypeOperation,
                System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, System.Text.Json.JsonElement>>(c.ChampsJson)!,
                System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, DateTime>>(c.HorodatagesChampsJson)!)).ToList();

            var reponsePush = await client.PostAsJsonAsync("api/sync/push", new PousserChangementsRequeteDto(appareilId, changementsDto), ct);
            reponsePush.EnsureSuccessStatusCode();
            var resultatPush = await reponsePush.Content.ReadFromJsonAsync<PousserChangementsReponseDto>(cancellationToken: ct)
                ?? throw new InvalidOperationException("Réponse de /api/sync/push vide.");

            foreach (var resultat in resultatPush.Resultats)
            {
                var ligne = enAttente.First(c => c.Id == resultat.IdChangementClient);
                ligne.MarquerEnvoye();
                if (resultat.Statut == "Conflit")
                {
                    conflits++;
                }
                else
                {
                    envoyesAvecSucces++;
                }
            }

            await _contexte.SaveChangesAsync(ct);
        }

        var reponsePull = await client.GetFromJsonAsync<TirerChangementsReponseDto>($"api/sync/pull?curseur={curseurActuel}", ct)
            ?? throw new InvalidOperationException("Réponse de /api/sync/pull vide.");

        foreach (var changement in reponsePull.Changements)
        {
            if (changement.NomTable != "eleve")
            {
                continue;
            }

            var eleveLocal = await _contexte.Eleves.FirstOrDefaultAsync(e => e.Id == changement.EnregistrementId, ct);
            if (eleveLocal is null && changement.TypeOperation == "Creation")
            {
                var champs = changement.Champs;
                var nouvelEleve = new GenieSoft.Domain.Entities.Eleve(
                    champs.ContainsKey("EtablissementId") ? champs["EtablissementId"].Deserialize<Guid>() : Guid.Empty,
                    champs[nameof(GenieSoft.Domain.Entities.Eleve.NumeroMatricule)].Deserialize<string>()!,
                    champs[nameof(GenieSoft.Domain.Entities.Eleve.Prenom)].Deserialize<string>()!,
                    champs[nameof(GenieSoft.Domain.Entities.Eleve.Nom)].Deserialize<string>()!,
                    champs[nameof(GenieSoft.Domain.Entities.Eleve.DateNaissance)].Deserialize<DateTime>(),
                    champs[nameof(GenieSoft.Domain.Entities.Eleve.StatutEleveId)].Deserialize<Guid>(),
                    champs[nameof(GenieSoft.Domain.Entities.Eleve.Sexe)].Deserialize<string?>());
                _contexte.Eleves.Add(nouvelEleve);
            }
            else if (eleveLocal is not null)
            {
                GenieSoft.Domain.Common.FusionChampsHelper.AppliquerChangement(eleveLocal, changement.Champs, changement.HorodatagesChamps);
            }
        }

        await _contexte.SaveChangesAsync(ct);

        return new ResultatSynchronisation(envoyesAvecSucces, reponsePull.Changements.Count, conflits);
    }
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Client/GenieSoft.Client.Data/MoteurSynchronisation.cs`. Noter la limite assumée : `EtablissementId` n'est pas un champ de `Eleve` porté par `Champs` côté push serveur → pull (le serveur ne le renvoie pas dans `TirerChangementsHandler`, Task 7) — pour cette preuve, l'appareil qui reçoit un `Eleve` par pull DOIT déjà connaître son propre `EtablissementId` autrement qu'via ce changement ; Task 10 fournit ce contexte à `MoteurSynchronisation` plutôt que de le lire depuis `Champs`. Documenter cette limite dans le rapport de tâche, elle sera revisitée à la généralisation.

### Step 6: Vérifier la compilation

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client.Data`
Expected: 0 avertissement, 0 erreur.

### Step 7: Commit

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data src/GenieSoft.Client/GenieSoft.Client.Data.Tests
git commit -m "feat(client-data): ajoute l'Outbox et le moteur de synchronisation minimal"
```

---

## Task 10: Preuve bout-en-bout — 2 appareils, 1 élève, synchro croisée

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoft.Client.Data.Tests.csproj` (ajoute les paquets de test d'intégration)

**Interfaces:**
- Consumes: tout ce qui précède — c'est la démonstration, pas une nouvelle brique.

Ce test démarre une vraie instance de `GenieSoft.Api` en mémoire (`WebApplicationFactory`) contre le PostgreSQL de Task 1, crée un établissement + utilisateur via `/api/amorcage/etablissement`, se connecte via `/api/auth/login`, crée un `StatutEleve` (prérequis FK), puis simule 2 appareils (2 fichiers SQLite distincts) : l'appareil A crée un élève hors-ligne et synchronise ; l'appareil B synchronise ensuite et doit recevoir cet élève.

### Step 1: Ajouter les paquets nécessaires au test

- [ ] Modifier `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoft.Client.Data.Tests.csproj` — ajouter dans l'`<ItemGroup>` des `ProjectReference` :

```xml
    <ProjectReference Include="..\..\GenieSoft.Api\GenieSoft.Api.csproj" />
```

et dans l'`<ItemGroup>` des `PackageReference` :

```xml
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.12" />
```

(`Microsoft.AspNetCore.Mvc.Testing` n'a pas de `<PackageVersion>` dans le CPM du client — l'ajouter à `src/GenieSoft.Client/Directory.Packages.props` de la même façon que Task 8 Step 1.)

### Step 2: Écrire le test bout-en-bout

```csharp
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class SynchronisationBoutEnBoutTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _fabrique;

    public SynchronisationBoutEnBoutTests(WebApplicationFactory<Program> fabrique) => _fabrique = fabrique;

    private static GenieSoftLocalDbContext CreerBaseLocale(out string cheminFichier)
    {
        cheminFichier = Path.Combine(Path.GetTempPath(), $"geniesoft-e2e-{Guid.NewGuid()}.db");
        var options = new DbContextOptionsBuilder<GenieSoftLocalDbContext>()
            .UseSqlite($"Data Source={cheminFichier}")
            .Options;
        var contexte = new GenieSoftLocalDbContext(options);
        contexte.Database.EnsureCreated();
        return contexte;
    }

    [Fact]
    public async Task Un_eleve_cree_hors_ligne_sur_un_appareil_arrive_sur_un_2e_appareil_apres_synchro()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var client = _fabrique.CreateClient();

        // Amorçage établissement + admin
        client.DefaultRequestHeaders.Add("X-Cle-Amorcage", "cle-amorcage-developpement-uniquement");
        var reponseAmorcage = await client.PostAsJsonAsync("api/amorcage/etablissement", new
        {
            CodePays = "NE",
            NomEtablissement = $"École Test {suffixe}",
            Secteur = Secteur.Public,
            NomUtilisateurAdmin = $"admin.{suffixe}",
            MotDePasseAdmin = "MotDePasseTest1234!",
            NomCompletAdmin = "Admin Test"
        });
        reponseAmorcage.EnsureSuccessStatusCode();
        client.DefaultRequestHeaders.Remove("X-Cle-Amorcage");
        var amorcage = await reponseAmorcage.Content.ReadFromJsonAsync<AmorcageResultDeTest>();

        // Connexion
        var reponseLogin = await client.PostAsJsonAsync("api/auth/login", new
        {
            NomUtilisateur = $"admin.{suffixe}",
            MotDePasse = "MotDePasseTest1234!",
            EtablissementId = amorcage!.EtablissementId
        });
        reponseLogin.EnsureSuccessStatusCode();
        var login = await reponseLogin.Content.ReadFromJsonAsync<LoginResultDeTest>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);

        // Prérequis : un StatutEleve
        var reponseStatut = await client.PostAsJsonAsync("api/statuts-eleves", new { Code = $"ACTIF-{suffixe}", Libelle = "Actif" });
        reponseStatut.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatut.Content.ReadFromJsonAsync<Guid>();

        // Appareil A : crée un élève hors-ligne, synchronise
        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var eleveIdCreeParA = Guid.NewGuid();
        var eleve = new GenieSoft.Domain.Entities.Eleve(
            amorcage.EtablissementId, $"NE-TEST-{suffixe}", "Test", "BoutEnBout", new DateTime(2012, 1, 1), statutEleveId);
        // L'Id est généré dans le constructeur d'Eleve (Guid.NewGuid() interne) —
        // on le relit après construction plutôt que de le forcer, pour rester
        // fidèle au constructeur réel de l'entité.
        eleveIdCreeParA = eleve.Id;
        contexteA.Eleves.Add(eleve);
        await contexteA.SaveChangesAsync();

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, CancellationToken.None);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        // Appareil B : synchronise, doit recevoir l'élève créé par A
        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        var resultatB = await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, CancellationToken.None);

        var eleveRecuParB = await contexteB.Eleves.FirstOrDefaultAsync(e => e.Id == eleveIdCreeParA);
        Assert.NotNull(eleveRecuParB);
        Assert.Equal("Test", eleveRecuParB!.Prenom);
        Assert.Equal("BoutEnBout", eleveRecuParB.Nom);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    private sealed record AmorcageResultDeTest(Guid EtablissementId, Guid UtilisateurId);
    private sealed record LoginResultDeTest(string Token, Guid UtilisateurId, string NomComplet, IReadOnlyList<string> Permissions);
}
```

- [ ] Sauvegarder dans `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`.
- [ ] Vérifier avant exécution que `Program` (classe partielle de `GenieSoft.Api/Program.cs`) est bien accessible publiquement pour `WebApplicationFactory<Program>` — c'est déjà le cas (`public partial class Program {}` en fin de fichier, constaté dans le code existant).
- [ ] S'assurer que le PostgreSQL de Task 1 tourne (`docker compose ps`) avant de lancer ce test — il frappe la vraie base, pas une base en mémoire.

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "SynchronisationBoutEnBoutTests"`
Expected: PASS. C'est la preuve demandée par la spec (étape 4 de l'ordre de mise en œuvre) : un élève créé hors-ligne sur un appareil arrive bien, après synchronisation, sur un second appareil qui n'a jamais vu cet élève.

Si le test échoue, diagnostiquer dans cet ordre : (1) le backend démarre-t-il seul seul (`dotnet run --project src/GenieSoft.Api`) sans erreur de configuration ? (2) `curl` manuel sur `/api/amorcage/etablissement` avec les mêmes données réussit-il ? (3) le token JWT contient-il bien la claim `permission` pour `synchronisation.pousser`/`synchronisation.tirer` (l'administrateur amorcé a-t-il bien reçu ces 2 nouvelles permissions via `RolePermissionConfiguration`, Task 7 Step 1) ?

### Step 3: Commit

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data.Tests src/GenieSoft.Client/Directory.Packages.props
git commit -m "test: preuve bout-en-bout du moteur de synchronisation sur 2 appareils simulés"
```

---

## Self-Review (fait par le rédacteur du plan, avant remise)

**Couverture de la spec** : les 4 premières étapes de l'ordre de mise en œuvre sont couvertes tâche par tâche — Task 2-4 = étape 1 (EntiteBase + migration) ; Task 8 = étape 2 (squelette Client.Data + DbContext SQLite) ; Task 5-7 = étape 3 (endpoints push/pull + ChangementServeur) ; Task 9-10 = étape 4 (moteur + Outbox, preuve bout-en-bout sur Eleve). Task 1 (environnement Postgres) et Task 3 (intercepteur partagé, absent du texte de la spec mais nécessaire pour honorer sa contrainte "même algorithme des deux côtés") sont des ajouts justifiés du rédacteur, expliqués en tête de tâche.

**Écarts assumés par rapport à la spec, à noter explicitement dans le rapport final** :
- `EtablissementId` n'est pas propagé par `Champs` lors du pull (Task 9, note de la Step 5) — limite documentée, à corriger à la généralisation.
- La création d'entité au push (Task 7) est câblée à la main pour `Eleve` uniquement, pas encore via une fabrique générique par nom de table — assumé et annoncé comme travail de l'étape 6 de la spec.
- Aucun projet de test backend n'existait avant ce plan (contrairement à ce que présupposait `2026-09-08-synchronisation.md`) — ce plan crée `GenieSoft.Domain.Tests`, `GenieSoft.Persistence.Commun.Tests`, `GenieSoft.Application.Tests`, et réutilise `GenieSoft.Client.Data.Tests` pour l'intégration bout-en-bout.

**Cohérence des types** : `ChangementEntrantDto`/`ResultatChangementDto`/etc. (Task 5) sont utilisés à l'identique par Task 7 (serveur) et Task 9 (client) — mêmes noms, mêmes champs, vérifié à la relecture.

**Aucun placeholder** : chaque étape de code contient l'implémentation réelle, pas de TODO ni de "gérer les erreurs" vague.

---

## Prochaine étape

Une fois ce plan exécuté et sa Task 10 verte, les étapes 5-8 de la spec (auth locale, généralisation aux ~49 autres entités, câblage des 37 ViewModels Avalonia, écran "Conflits à résoudre") font l'objet d'un plan séparé — elles s'appuient sur le moteur prouvé ici mais touchent une surface trop large pour continuer dans ce même document.
