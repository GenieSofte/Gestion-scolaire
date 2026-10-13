# Dashboard de contrôle (monitoring + onboarding) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Donner à l'opérateur de GenieSoft un dashboard séparé pour surveiller les établissements clients (appareils, historique de synchronisation, nombre d'élèves actifs pour la facturation) et créer de nouveaux établissements, sans jamais donner à ce dashboard un accès général à l'API de production même en cas de piratage complet.

**Architecture:** Un nouveau projet web ASP.NET Core Razor Pages, totalement séparé du reste du dépôt (hébergement différent prévu), qui lit la base Postgres de production directement via un rôle SQL dédié et restreint en lecture (jamais l'API), et qui relaie, serveur à serveur, la SEULE écriture nécessaire (création d'établissement) vers l'endpoint `POST /api/amorcage/etablissement` déjà existant et déjà testé côté API.

**Tech Stack:** .NET 10, ASP.NET Core Razor Pages (cookie auth), Npgsql direct (pas d'EF côté dashboard), xUnit 2.5.3 + Testcontainers.PostgreSql pour les tests nécessitant un vrai Postgres.

**Spec:** `docs/superpowers/specs/2026-10-11-dashboard-controle-design.md`

## Global Constraints

- Nommage français partout (identifiants, messages, tables/colonnes SQL), y compris dans le nouveau projet `dashboard-controle/`.
- TDD : test en échec avant le code, un commit par tâche.
- Ne jamais toucher `src/GenieSoft.Client/GenieSoft.Client/ViewModels/`, `Views/`, `Controls/` — zone du collègue. Aucune tâche de ce plan n'a besoin d'y toucher (projet séparé).
- Lancer uniquement les tests filtrés pertinents à chaque tâche (`dotnet test <projet> --filter "FullyQualifiedName~<Nom>"`), jamais une suite complète.
- Jamais pousser vers un dépôt distant — donner les commandes exactes à l'utilisateur quand c'est pertinent, ne jamais les exécuter soi-même.
- Toujours utiliser `/home/sidikou/.dotnet/dotnet` pour les builds/tests si cette commande existe dans l'environnement d'exécution (SDK .NET 10) ; sinon vérifier que `dotnet --version` rapporte bien 10.x avant de lancer quoi que ce soit.
- **Hors périmètre de ce plan (ne pas implémenter)** : total des paiements/revenus par établissement, accès des administrateurs d'établissement au dashboard, actions de suspension/réactivation d'un établissement, réplique Postgres dédiée, export unidirectionnel périodique (ETL), 2FA (recommandée dans la spec mais explicitement non bloquante pour cette V1).
- Le mot de passe du rôle `dashboard_lecture` posé par la migration (`a-changer-immediatement-en-production`) est un **placeholder de développement/test, jamais utilisable en production tel quel** — chaque tâche qui le mentionne le rappelle, et la Tâche 6 documente la rotation obligatoire.

---

### Task 1: Rôle Postgres `dashboard_lecture` + vue `dashboard_nombre_eleves`

**Files:**
- Create (via `dotnet ef migrations add`, puis édition manuelle) : `src/GenieSoft.Infrastructure/Persistence/Migrations/<timestamp>_AjoutRoleEtVueDashboardLecture.cs` (+ `.Designer.cs` auto-généré)
- Modify: `tests/GenieSoft.Infrastructure.Tests/GenieSoft.Infrastructure.Tests.csproj` (ajoute une référence explicite à `Npgsql`)
- Create: `tests/GenieSoft.Infrastructure.Tests/DashboardLectureFixture.cs`
- Create: `tests/GenieSoft.Infrastructure.Tests/DashboardLectureRoleTests.cs`

**Interfaces:**
- Produces: le rôle Postgres `dashboard_lecture` (login, mot de passe `a-changer-immediatement-en-production`), la vue `dashboard_nombre_eleves(etablissement_id, nombre_actifs, nombre_total)`. Les Tâches 4 (service de lecture du dashboard) et 6 (documentation de rotation) en dépendent directement.
- Consumes : tables existantes `etablissement`, `appareil`, `journal_synchronisation`, `eleve` (colonnes confirmées dans `src/GenieSoft.Persistence.Commun/Configurations/{EtablissementConfiguration,AppareilConfiguration,JournalSynchronisationConfiguration,EleveConfiguration}.cs`) : `eleve.etablissement_id`, `eleve.actif` (boolean).

**Contexte pour l'exécutant (lire avant de commencer) :** les migrations EF de ce dépôt vivent dans `src/GenieSoft.Infrastructure/Persistence/Migrations/`. La commande standard pour en créer une nouvelle (documentée dans `COLLABORATEUR-DEMARRAGE.md`) est :

```bash
dotnet ef migrations add AjoutRoleEtVueDashboardLecture --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api
```

Comme cette migration n'ajoute AUCUNE entité/propriété au modèle EF (seulement du SQL brut : un rôle et une vue, invisibles pour le modèle), la commande ci-dessus génère un fichier avec des méthodes `Up`/`Down` **vides** — normal, c'est voulu. Il faut ensuite éditer ce fichier généré pour y ajouter le SQL ci-dessous. Le nom de classe/fichier exact dépendra de l'horodatage réel généré par la commande ; tout le reste ci-dessous est à copier tel quel dans ce fichier.

- [ ] **Step 1 : Générer la migration vide**

```bash
cd /home/sidikou/Documents/Documents/Projet_C_sharp/Projet_cloner_git/Gestion-scolaire
dotnet ef migrations add AjoutRoleEtVueDashboardLecture --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api
```

Vérifier que le fichier généré a des méthodes `Up`/`Down` vides (pas de `migrationBuilder.CreateTable` etc.) — sinon, un changement de modèle non lié a été détecté par erreur, à investiguer avant de continuer.

- [ ] **Step 2 : Remplir `Up` et `Down` dans le fichier généré**

```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    // RAPPORT.md / docs/superpowers/specs/2026-10-11-dashboard-controle-design.md :
    // rôle dédié, lecture seule, pour le dashboard de contrôle séparé — jamais de
    // droit sur une table métier (eleve, paiement, utilisateur...) directement,
    // seulement les 3 tables de métadonnées de synchro + une vue agrégée pour le
    // comptage d'élèves (jamais la table eleve elle-même).
    //
    // ATTENTION : mot de passe PLACEHOLDER ci-dessous — DOIT être changé
    // immédiatement après déploiement en production via :
    //   ALTER ROLE dashboard_lecture WITH PASSWORD '<secret réel, jamais commité>';
    migrationBuilder.Sql(
        """
        DO $$
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'dashboard_lecture') THEN
                CREATE ROLE dashboard_lecture WITH LOGIN PASSWORD 'a-changer-immediatement-en-production';
            END IF;
        END $$;
        """);

    migrationBuilder.Sql(
        """
        DO $$
        BEGIN
            EXECUTE format('GRANT CONNECT ON DATABASE %I TO dashboard_lecture', current_database());
        END $$;
        """);

    migrationBuilder.Sql("GRANT USAGE ON SCHEMA public TO dashboard_lecture;");
    migrationBuilder.Sql("GRANT SELECT ON etablissement, appareil, journal_synchronisation TO dashboard_lecture;");

    migrationBuilder.Sql(
        """
        CREATE VIEW dashboard_nombre_eleves AS
        SELECT etablissement_id,
               COUNT(*) FILTER (WHERE actif) AS nombre_actifs,
               COUNT(*)                       AS nombre_total
        FROM eleve
        GROUP BY etablissement_id;
        """);

    migrationBuilder.Sql("GRANT SELECT ON dashboard_nombre_eleves TO dashboard_lecture;");
}

protected override void Down(MigrationBuilder migrationBuilder)
{
    migrationBuilder.Sql("DROP VIEW IF EXISTS dashboard_nombre_eleves;");
    migrationBuilder.Sql("REVOKE ALL ON etablissement, appareil, journal_synchronisation FROM dashboard_lecture;");
    migrationBuilder.Sql("DROP ROLE IF EXISTS dashboard_lecture;");
}
```

- [ ] **Step 3 : Ajouter la référence `Npgsql` au projet de tests**

Dans `tests/GenieSoft.Infrastructure.Tests/GenieSoft.Infrastructure.Tests.csproj`, dans le `<ItemGroup>` des `PackageReference` existants, ajouter :

```xml
<PackageReference Include="Npgsql" Version="10.0.3" />
```

- [ ] **Step 4 : Écrire la fixture dédiée (migrations réellement appliquées)**

`PostgreSqlFixture` existante (`tests/GenieSoft.Infrastructure.Tests/PostgreSqlFixture.cs`) utilise `Database.EnsureCreatedAsync()`, qui génère le schéma depuis le MODÈLE EF et ignore tout le SQL brut des migrations (donc jamais notre rôle/vue). Ne pas la modifier (utilisée par d'autres tests, et ralentirait tout le monde si on la faisait passer à `MigrateAsync`). Créer à la place une fixture séparée, qui applique réellement les migrations :

Create `tests/GenieSoft.Infrastructure.Tests/DashboardLectureFixture.cs` :

```csharp
using GenieSoft.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

/// <summary>Dédiée aux tests qui ont besoin des migrations RÉELLEMENT appliquées (pas
/// seulement du modèle EF généré par EnsureCreatedAsync, qui ignore tout SQL brut comme
/// CREATE ROLE/CREATE VIEW — voir PostgreSqlFixture pour le contraste). Fixture séparée,
/// jamais partagée avec la collection "PostgreSql" existante, pour ne pas ralentir ni
/// modifier le comportement des tests qui n'ont besoin que du modèle.</summary>
public sealed class DashboardLectureFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _conteneur = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("geniesoft_dashboard_test")
        .WithUsername("geniesoft")
        .WithPassword("motdepasse_test")
        .Build();

    public const string MotDePasseRoleDashboardLecture = "a-changer-immediatement-en-production";

    public string ChaineConnexionSuperutilisateur => _conteneur.GetConnectionString();

    public string ChaineConnexionDashboardLecture
    {
        get
        {
            var constructeur = new NpgsqlConnectionStringBuilder(_conteneur.GetConnectionString())
            {
                Username = "dashboard_lecture",
                Password = MotDePasseRoleDashboardLecture,
            };
            return constructeur.ConnectionString;
        }
    }

    public async Task InitializeAsync()
    {
        await _conteneur.StartAsync();
        await using var contexte = CreerContexteSuperutilisateur();
        await contexte.Database.MigrateAsync();
    }

    public GenieSoftDbContext CreerContexteSuperutilisateur()
    {
        var options = new DbContextOptionsBuilder<GenieSoftDbContext>()
            .UseNpgsql(ChaineConnexionSuperutilisateur)
            .Options;
        return new GenieSoftDbContext(options);
    }

    public Task DisposeAsync() => _conteneur.DisposeAsync().AsTask();
}

[CollectionDefinition("PostgreSqlAvecMigrations")]
public sealed class DashboardLectureCollection : ICollectionFixture<DashboardLectureFixture>
{
}
```

- [ ] **Step 5 : Écrire les tests (échouent avant le Step 2 s'ils sont lancés sur une migration vide — mais à ce stade le Step 2 est déjà fait ; lancer quand même pour confirmer qu'ils passent)**

Create `tests/GenieSoft.Infrastructure.Tests/DashboardLectureRoleTests.cs` :

```csharp
using GenieSoft.Infrastructure.Persistence.Configurations;
using Npgsql;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSqlAvecMigrations")]
public class DashboardLectureRoleTests
{
    private readonly DashboardLectureFixture _fixture;

    public DashboardLectureRoleTests(DashboardLectureFixture fixture) => _fixture = fixture;

    /// <summary>Un élève actif et un élève explicitement rendu inactif via ChangerStatut —
    /// le constructeur d'Eleve pose TOUJOURS Actif=true au départ (vérifié dans
    /// src/GenieSoft.Domain/Entities/Eleve.cs), donc l'élève "inactif" doit passer par
    /// ChangerStatut(..., compteCommeActif: false, ...) après construction.</summary>
    private static async Task<Guid> SemerUnEtablissementAvecUnEleveActifEtUnInactifAsync(DashboardLectureFixture fixture)
    {
        await using var contexte = fixture.CreerContexteSuperutilisateur();
        var etablissement = new GenieSoft.Domain.Entities.Etablissement(
            PaysConfiguration.IdNiger, "École dashboard test", GenieSoft.Domain.Enums.Secteur.Public);
        contexte.Etablissements.Add(etablissement);

        var statutActif = new GenieSoft.Domain.Entities.StatutEleve("ACTIF-DASH", "Actif", systeme: false, etablissement.Id, compteCommeActif: true);
        var statutArchive = new GenieSoft.Domain.Entities.StatutEleve("ARCHIVE-DASH", "Archivé", systeme: false, etablissement.Id, compteCommeActif: false);
        contexte.StatutsEleves.Add(statutActif);
        contexte.StatutsEleves.Add(statutArchive);

        var eleveActif = new GenieSoft.Domain.Entities.Eleve(etablissement.Id, "NE-DASH-001", "Actif", "Test", new DateTime(2012, 1, 1), statutActif.Id);
        var eleveInactif = new GenieSoft.Domain.Entities.Eleve(etablissement.Id, "NE-DASH-002", "Archive", "Test", new DateTime(2012, 1, 1), statutArchive.Id);
        eleveInactif.ChangerStatut(statutArchive.Id, compteCommeActif: false, DateTime.UtcNow);
        contexte.Eleves.Add(eleveActif);
        contexte.Eleves.Add(eleveInactif);

        await contexte.SaveChangesAsync();
        return etablissement.Id;
    }

    [Fact]
    public async Task La_vue_dashboard_nombre_eleves_compte_separement_les_actifs_et_le_total()
    {
        var etablissementId = await SemerUnEtablissementAvecUnEleveActifEtUnInactifAsync(_fixture);

        await using var connexion = new NpgsqlConnection(_fixture.ChaineConnexionDashboardLecture);
        await connexion.OpenAsync();
        await using var commande = new NpgsqlCommand(
            "SELECT nombre_actifs, nombre_total FROM dashboard_nombre_eleves WHERE etablissement_id = @id", connexion);
        commande.Parameters.AddWithValue("id", etablissementId);
        await using var lecteur = await commande.ExecuteReaderAsync();

        Assert.True(await lecteur.ReadAsync());
        Assert.Equal(1L, lecteur.GetInt64(0));
        Assert.Equal(2L, lecteur.GetInt64(1));
    }

    [Fact]
    public async Task Le_role_dashboard_lecture_ne_peut_pas_lire_la_table_eleve_directement()
    {
        await using var connexion = new NpgsqlConnection(_fixture.ChaineConnexionDashboardLecture);
        await connexion.OpenAsync();
        await using var commande = new NpgsqlCommand("SELECT * FROM eleve LIMIT 1", connexion);

        var exception = await Assert.ThrowsAsync<PostgresException>(() => commande.ExecuteReaderAsync());
        Assert.Equal("42501", exception.SqlState); // insufficient_privilege
    }

    [Fact]
    public async Task Le_role_dashboard_lecture_ne_peut_pas_ecrire_sur_etablissement()
    {
        var etablissementId = await SemerUnEtablissementAvecUnEleveActifEtUnInactifAsync(_fixture);

        await using var connexion = new NpgsqlConnection(_fixture.ChaineConnexionDashboardLecture);
        await connexion.OpenAsync();
        await using var commande = new NpgsqlCommand(
            "UPDATE etablissement SET nom = 'Pirate' WHERE etablissement_id = @id", connexion);
        commande.Parameters.AddWithValue("id", etablissementId);

        var exception = await Assert.ThrowsAsync<PostgresException>(() => commande.ExecuteNonQueryAsync());
        Assert.Equal("42501", exception.SqlState);
    }
}
```

- [ ] **Step 6 : Lancer les tests**

```bash
dotnet test tests/GenieSoft.Infrastructure.Tests --filter "FullyQualifiedName~DashboardLectureRoleTests"
```

Attendu : 3/3 réussis. (Premier lancement : plus lent, Docker télécharge l'image `postgres:16-alpine` si pas déjà en cache local — déjà utilisée par les autres tests de ce projet, donc probablement déjà en cache.)

- [ ] **Step 7 : Commit**

```bash
git add src/GenieSoft.Infrastructure/Persistence/Migrations/ tests/GenieSoft.Infrastructure.Tests/GenieSoft.Infrastructure.Tests.csproj tests/GenieSoft.Infrastructure.Tests/DashboardLectureFixture.cs tests/GenieSoft.Infrastructure.Tests/DashboardLectureRoleTests.cs
git commit -m "feat(infra): rôle Postgres dashboard_lecture + vue dashboard_nombre_eleves"
```

---

### Task 2: Durcissement de `POST /api/amorcage/etablissement` (limitation de débit + log d'alerte)

**Files:**
- Modify: `src/GenieSoft.Api/Program.cs`
- Modify: `src/GenieSoft.Api/Controllers/AmorcageController.cs`
- Modify: `src/GenieSoft.Api/appsettings.json`
- Modify: `tests/GenieSoft.Api.Tests/GenieSoftApiFactory.cs`
- Create: `tests/GenieSoft.Api.Tests/AmorcageLimitationDebitTests.cs`

**Interfaces:**
- Consumes : `AmorcageController` existant (`src/GenieSoft.Api/Controllers/AmorcageController.cs`), déjà protégé par `X-Cle-Amorcage` (comparaison à temps constant, ne pas y toucher).
- Produces : une politique de limitation de débit nommée `"amorcage"`, configurable via `LimitationDebit:Amorcage:PermitLimit`/`LimitationDebit:Amorcage:FenetreMinutes` (défauts 5/10 min). Tâche 5 (relais du dashboard) appelle cet endpoint durci sans changement de contrat.

**Contexte important — ne pas casser les tests existants :** 23 fichiers de `tests/GenieSoft.Api.Tests/` appellent déjà `/api/amorcage/etablissement` comme étape de préparation (25 appels au total, tous via la même instance partagée `GenieSoftApiFactory`/collection `"Api"`). Une limite basse appliquée à cette même instance casserait ces tests sans rapport. La limite basse n'est testée que dans une fabrique ET une collection complètement séparées (`AmorcageLimitationDebitTests.cs` ci-dessous), jamais dans `GenieSoftApiFactory`.

- [ ] **Step 1 : Ajouter la configuration par défaut (production)**

Dans `src/GenieSoft.Api/appsettings.json`, ajouter une section au même niveau que `"Amorcage"` :

```json
  "LimitationDebit": {
    "Amorcage": {
      "PermitLimit": 5,
      "FenetreMinutes": 10
    }
  }
```

(Fichier complet attendu après modification :)

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "PostgreSql": ""
  },
  "Jwt": {
    "CleSecrete": "",
    "Emetteur": "GenieSoft.Api",
    "Audience": "GenieSoft.Clients",
    "DureeValiditeHeures": 8
  },
  "Amorcage": {
    "CleSecrete": ""
  },
  "LimitationDebit": {
    "Amorcage": {
      "PermitLimit": 5,
      "FenetreMinutes": 10
    }
  }
}
```

- [ ] **Step 2 : Câbler le limiteur dans `Program.cs`**

Ajouter `using Microsoft.AspNetCore.RateLimiting;` en haut du fichier (avec les autres `using`).

Juste après le bloc existant :
```csharp
builder.Services.Configure<GenieSoft.Api.Controllers.AmorcageOptions>(
    builder.Configuration.GetSection(GenieSoft.Api.Controllers.AmorcageOptions.Section));
```

ajouter :

```csharp
var limitationAmorcagePermitLimit = builder.Configuration.GetValue("LimitationDebit:Amorcage:PermitLimit", 5);
var limitationAmorcageFenetreMinutes = builder.Configuration.GetValue("LimitationDebit:Amorcage:FenetreMinutes", 10);

builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("amorcage", opt =>
    {
        opt.PermitLimit = limitationAmorcagePermitLimit;
        opt.Window = TimeSpan.FromMinutes(limitationAmorcageFenetreMinutes);
        opt.QueueLimit = 0;
    });
});
```

Puis, dans la section middleware (après `app.UseAuthorization();`, avant `app.MapControllers();`), ajouter :

```csharp
app.UseRateLimiter();
```

- [ ] **Step 3 : Appliquer la politique + journaliser sur `AmorcageController.cs`**

Remplacer le contenu complet du fichier par :

```csharp
using System.Security.Cryptography;
using System.Text;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GenieSoft.Api.Controllers;

/// <summary>Options de configuration pour l'amorçage initial (clé secrète protégeant l'endpoint public de création d'établissement).</summary>
public sealed class AmorcageOptions
{
    /// <summary>Nom de la section de configuration correspondante ("Amorcage").</summary>
    public const string Section = "Amorcage";

    /// <summary>Clé secrète à fournir via l'en-tête X-Cle-Amorcage pour autoriser l'amorçage d'un établissement.</summary>
    public string CleSecrete { get; set; } = string.Empty;
}

/// <summary>Gère l'amorçage initial des établissements scolaires.</summary>
[ApiController]
[Route("api/amorcage")]
public sealed class AmorcageController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly AmorcageOptions _options;
    private readonly ILogger<AmorcageController> _logger;

    /// <summary>Initialise une nouvelle instance de <see cref="AmorcageController"/>.</summary>
    public AmorcageController(ISender mediateur, IOptions<AmorcageOptions> options, ILogger<AmorcageController> logger)
    {
        _mediateur = mediateur;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>Amorce un nouvel établissement scolaire avec une clé secrète. Retourne 401 si la clé d'amorçage est invalide ou manquante, 429 si la limite de débit est atteinte.</summary>
    /// <param name="cleAmorcage">Clé d'amorçage fournie via le header X-Cle-Amorcage.</param>
    /// <param name="commande">Les données de l'établissement à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Le résultat de l'amorçage contenant les informations d'initialisation.</returns>
    [HttpPost("etablissement")]
    [AllowAnonymous]
    [EnableRateLimiting("amorcage")]
    public async Task<ActionResult<AmorcerEtablissementResult>> AmorcerEtablissement(
        [FromHeader(Name = "X-Cle-Amorcage")] string? cleAmorcage,
        AmorcerEtablissementCommand commande,
        CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_options.CleSecrete) || cleAmorcage is null ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(cleAmorcage),
                Encoding.UTF8.GetBytes(_options.CleSecrete)))
        {
            return Unauthorized();
        }

        var resultat = await _mediateur.Send(commande, ct);

        // RAPPORT.md / spec dashboard-controle : cet endpoint est la SEULE écriture
        // autorisée depuis le dashboard de contrôle séparé — toute création doit être
        // visible immédiatement dans les journaux, puisqu'une activité inhabituelle ici
        // (clé compromise) doit être détectée vite, pas découverte après coup.
        _logger.LogWarning(
            "Nouvel établissement amorcé : {EtablissementId} ({NomEtablissement}), utilisateur admin {UtilisateurId}",
            resultat.EtablissementId, commande.NomEtablissement, resultat.UtilisateurId);

        return Ok(resultat);
    }
}
```

- [ ] **Step 4 : Empêcher que la nouvelle limite casse les 25 appels existants de `GenieSoftApiFactory`**

Dans `tests/GenieSoft.Api.Tests/GenieSoftApiFactory.cs`, dans `ConfigureWebHost`, juste après la ligne `builder.UseSetting("Amorcage:CleSecrete", CleAmorcageDeTest);`, ajouter :

```csharp
builder.UseSetting("LimitationDebit:Amorcage:PermitLimit", "1000");
builder.UseSetting("LimitationDebit:Amorcage:FenetreMinutes", "10");
```

- [ ] **Step 5 : Lancer la suite existante pour confirmer qu'elle n'est pas cassée**

```bash
dotnet test tests/GenieSoft.Api.Tests --filter "FullyQualifiedName~AuthControllerTests"
```

Attendu : tous les tests de ce fichier passent toujours (preuve que la limite haute de test n'interfère pas).

- [ ] **Step 6 : Écrire le test dédié à la limitation de débit (fabrique séparée, limite basse)**

Create `tests/GenieSoft.Api.Tests/AmorcageLimitationDebitTests.cs` :

```csharp
using System.Net;
using System.Net.Http.Json;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>Fabrique DÉDIÉE avec une limite de débit volontairement basse — jamais
/// partagée avec GenieSoftApiFactory/la collection "Api" (25 appels existants à
/// l'amorçage dans cette collection, qui ont besoin d'une limite haute pour ne jamais
/// être bloqués — voir GenieSoftApiFactory.ConfigureWebHost).</summary>
public sealed class AmorcageLimitationDebitFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _conteneur = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("geniesoft_limitation_test")
        .WithUsername("geniesoft")
        .WithPassword("motdepasse_test")
        .Build();

    public const string CleAmorcageDeTest = "cle-amorcage-tests-limitation-debit";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:PostgreSql", _conteneur.GetConnectionString());
        builder.UseSetting("Jwt:CleSecrete", "cle-de-test-suffisamment-longue-pour-hmac-sha256-0123456789");
        builder.UseSetting("Jwt:Emetteur", "GenieSoft.Api.Tests");
        builder.UseSetting("Jwt:Audience", "GenieSoft.Tests");
        builder.UseSetting("Amorcage:CleSecrete", CleAmorcageDeTest);
        builder.UseSetting("LimitationDebit:Amorcage:PermitLimit", "3");
        builder.UseSetting("LimitationDebit:Amorcage:FenetreMinutes", "10");

        builder.ConfigureServices(services =>
        {
            var descripteur = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<GenieSoftDbContext>));
            if (descripteur is not null)
                services.Remove(descripteur);

            services.AddDbContext<GenieSoftDbContext>(options => options.UseNpgsql(_conteneur.GetConnectionString()));
        });
    }

    public async Task InitializeAsync()
    {
        await _conteneur.StartAsync();

        using var portee = Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        await contexte.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync() => await _conteneur.DisposeAsync();
}

[CollectionDefinition("AmorcageLimitationDebit")]
public sealed class AmorcageLimitationDebitCollection : ICollectionFixture<AmorcageLimitationDebitFactory>
{
}

[Collection("AmorcageLimitationDebit")]
public class AmorcageLimitationDebitTests
{
    private readonly AmorcageLimitationDebitFactory _fabrique;

    public AmorcageLimitationDebitTests(AmorcageLimitationDebitFactory fabrique) => _fabrique = fabrique;

    private static HttpRequestMessage ConstruireRequete(int suffixe)
    {
        var requete = new HttpRequestMessage(HttpMethod.Post, "/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(new AmorcerEtablissementCommand(
                "NE", $"École limitation {suffixe}", GenieSoft.Domain.Enums.Secteur.Public,
                $"admin.limitation{suffixe}", "MotDePasseSolide123!", "Administrateur de Test")),
        };
        requete.Headers.Add("X-Cle-Amorcage", AmorcageLimitationDebitFactory.CleAmorcageDeTest);
        return requete;
    }

    [Fact]
    public async Task La_quatrieme_tentative_dans_la_meme_fenetre_est_rejetee_429()
    {
        var client = _fabrique.CreateClient();

        for (var i = 0; i < 3; i++)
        {
            var reponse = await client.SendAsync(ConstruireRequete(i));
            Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        }

        var quatrieme = await client.SendAsync(ConstruireRequete(3));
        Assert.Equal(HttpStatusCode.TooManyRequests, quatrieme.StatusCode);
    }
}
```

- [ ] **Step 7 : Lancer le nouveau test**

```bash
dotnet test tests/GenieSoft.Api.Tests --filter "FullyQualifiedName~AmorcageLimitationDebitTests"
```

Attendu : 1/1 réussi.

- [ ] **Step 8 : Commit**

```bash
git add src/GenieSoft.Api/Program.cs src/GenieSoft.Api/Controllers/AmorcageController.cs src/GenieSoft.Api/appsettings.json tests/GenieSoft.Api.Tests/GenieSoftApiFactory.cs tests/GenieSoft.Api.Tests/AmorcageLimitationDebitTests.cs
git commit -m "feat(api): limite de débit + log d'alerte sur POST /api/amorcage/etablissement"
```

---

### Task 3: Fondation du projet `dashboard-controle` (scaffold + authentification)

**Files:**
- Create: `dashboard-controle/DashboardControle.slnx`
- Create: `dashboard-controle/DashboardControle.Web/DashboardControle.Web.csproj`
- Create: `dashboard-controle/DashboardControle.Web/Program.cs`
- Create: `dashboard-controle/DashboardControle.Web/appsettings.json`
- Create: `dashboard-controle/DashboardControle.Web/appsettings.Development.json`
- Create: `dashboard-controle/DashboardControle.Web/Services/OptionsCompteAdmin.cs`
- Create: `dashboard-controle/DashboardControle.Web/Pages/_ViewImports.cshtml`
- Create: `dashboard-controle/DashboardControle.Web/Pages/_ViewStart.cshtml`
- Create: `dashboard-controle/DashboardControle.Web/Pages/Shared/_Layout.cshtml`
- Create: `dashboard-controle/DashboardControle.Web/Pages/Connexion.cshtml`
- Create: `dashboard-controle/DashboardControle.Web/Pages/Connexion.cshtml.cs`
- Create: `dashboard-controle/DashboardControle.Web/Pages/Index.cshtml`
- Create: `dashboard-controle/DashboardControle.Web/Pages/Index.cshtml.cs`
- Create: `dashboard-controle/DashboardControle.Web.Tests/DashboardControle.Web.Tests.csproj`
- Create: `dashboard-controle/DashboardControle.Web.Tests/ConnexionTests.cs`

**Interfaces:**
- Produces : le projet `DashboardControle.Web` démarrable (`dotnet run`), avec authentification par cookie et une seule page protégée (`/Index`) pour l'instant. Les Tâches 4 et 5 ajoutent du contenu à `/Index` et une nouvelle page, sans changer ce mécanisme d'authentification.
- Consumes : rien du reste du dépôt — ce projet n'a **aucune** référence vers `src/GenieSoft.*` (décision de la spec : sous-projet séparé, totalement décorrélé au runtime).

**Contexte important** : ce dossier est à la RACINE du dépôt (`dashboard-controle/`), au même niveau que `src/`, `tests/`, `tools/` — **jamais** à l'intérieur de `src/` ou `tests/`. Il n'est **pas** ajouté à `GenieSoft.slnx` (qui reste celui de l'application principale) : il a sa propre solution, `DashboardControle.slnx`. `.gitignore` à la racine du dépôt couvre déjà `bin/`/`obj/` à n'importe quelle profondeur, aucune modification nécessaire.

- [ ] **Step 1 : Créer la solution**

Create `dashboard-controle/DashboardControle.slnx` :

```xml
<Solution>
  <Project Path="DashboardControle.Web/DashboardControle.Web.csproj" />
  <Project Path="DashboardControle.Web.Tests/DashboardControle.Web.Tests.csproj" />
</Solution>
```

- [ ] **Step 2 : Créer le projet web**

Create `dashboard-controle/DashboardControle.Web/DashboardControle.Web.csproj` :

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

</Project>
```

Create `dashboard-controle/DashboardControle.Web/Services/OptionsCompteAdmin.cs` :

```csharp
namespace DashboardControle.Web.Services;

public sealed class OptionsCompteAdmin
{
    public const string Section = "CompteAdmin";

    public string NomUtilisateur { get; set; } = string.Empty;
    public string MotDePasseHache { get; set; } = string.Empty;
}
```

Create `dashboard-controle/DashboardControle.Web/Program.cs` :

```csharp
using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

// Petit outil intégré pour générer le hachage à coller dans CompteAdmin:MotDePasseHache
// (jamais stocker le mot de passe en clair) : `dotnet run -- hacher-mot-de-passe <motdepasse>`.
if (args.Length == 2 && args[0] == "hacher-mot-de-passe")
{
    var hacheur = new PasswordHasher<object>();
    Console.WriteLine(hacheur.HashPassword(null!, args[1]));
    return;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<OptionsCompteAdmin>(
    builder.Configuration.GetSection(OptionsCompteAdmin.Section));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Connexion";
        options.AccessDeniedPath = "/Connexion";
    });

builder.Services.AddAuthorization(options =>
{
    // Tout est protégé par défaut ; seule la page Connexion porte [AllowAnonymous].
    options.FallbackPolicy = options.DefaultPolicy;
});

builder.Services.AddRazorPages();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();

app.Run();

/// <summary>Point d'entrée exposé en classe partielle pour WebApplicationFactory dans les tests.</summary>
public partial class Program
{
}
```

Create `dashboard-controle/DashboardControle.Web/appsettings.json` :

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "CompteAdmin": {
    "NomUtilisateur": "",
    "MotDePasseHache": ""
  }
}
```

- [ ] **Step 3 : Générer un mot de passe de développement et compléter `appsettings.Development.json`**

```bash
cd dashboard-controle/DashboardControle.Web
dotnet run -- hacher-mot-de-passe DevPassword123!
```

Copier la chaîne affichée (commence par `AQAAAA...`) et créer `dashboard-controle/DashboardControle.Web/appsettings.Development.json` avec cette valeur exacte à la place de `<hash généré ci-dessus>` :

```json
{
  "CompteAdmin": {
    "NomUtilisateur": "operateur",
    "MotDePasseHache": "<hash généré ci-dessus>"
  }
}
```

- [ ] **Step 4 : Pages Razor**

Create `dashboard-controle/DashboardControle.Web/Pages/_ViewImports.cshtml` :

```cshtml
@namespace DashboardControle.Web.Pages
@using Microsoft.AspNetCore.Mvc.RazorPages
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
```

Create `dashboard-controle/DashboardControle.Web/Pages/_ViewStart.cshtml` :

```cshtml
@{
    Layout = "_Layout";
}
```

Create `dashboard-controle/DashboardControle.Web/Pages/Shared/_Layout.cshtml` :

```cshtml
<!DOCTYPE html>
<html lang="fr">
<head>
    <meta charset="utf-8" />
    <title>Dashboard de contrôle</title>
</head>
<body>
    @RenderBody()
</body>
</html>
```

Create `dashboard-controle/DashboardControle.Web/Pages/Connexion.cshtml.cs` :

```csharp
using System.Security.Claims;
using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace DashboardControle.Web.Pages;

[AllowAnonymous]
public sealed class ConnexionModel : PageModel
{
    private readonly OptionsCompteAdmin _options;

    public ConnexionModel(IOptions<OptionsCompteAdmin> options) => _options = options.Value;

    [BindProperty]
    public string NomUtilisateur { get; set; } = string.Empty;

    [BindProperty]
    public string MotDePasse { get; set; } = string.Empty;

    public string? MessageErreur { get; set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var hacheur = new PasswordHasher<object>();
        var motDePasseValide = !string.IsNullOrEmpty(_options.MotDePasseHache)
            && hacheur.VerifyHashedPassword(null!, _options.MotDePasseHache, MotDePasse) != PasswordVerificationResult.Failed;

        if (NomUtilisateur != _options.NomUtilisateur || !motDePasseValide)
        {
            MessageErreur = "Identifiants invalides.";
            return Page();
        }

        var identite = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, NomUtilisateur)],
            CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identite));

        return RedirectToPage("/Index");
    }
}
```

Create `dashboard-controle/DashboardControle.Web/Pages/Connexion.cshtml` :

```cshtml
@page
@model DashboardControle.Web.Pages.ConnexionModel
<h1>Connexion</h1>
@if (Model.MessageErreur is not null)
{
    <p class="erreur">@Model.MessageErreur</p>
}
<form method="post">
    <label>Nom d'utilisateur <input asp-for="NomUtilisateur" /></label>
    <label>Mot de passe <input asp-for="MotDePasse" type="password" /></label>
    <button type="submit">Se connecter</button>
</form>
```

Create `dashboard-controle/DashboardControle.Web/Pages/Index.cshtml.cs` :

```csharp
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DashboardControle.Web.Pages;

public sealed class IndexModel : PageModel
{
    public void OnGet()
    {
    }
}
```

Create `dashboard-controle/DashboardControle.Web/Pages/Index.cshtml` :

```cshtml
@page
@model DashboardControle.Web.Pages.IndexModel
<h1>Dashboard de contrôle</h1>
<p>Connecté.</p>
```

- [ ] **Step 5 : Projet de tests**

Create `dashboard-controle/DashboardControle.Web.Tests/DashboardControle.Web.Tests.csproj` :

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="coverlet.collector" Version="6.0.0" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.12" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.8.0" />
    <PackageReference Include="xunit" Version="2.5.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.5.3" />
  </ItemGroup>

  <ItemGroup>
    <Using Include="Xunit" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\DashboardControle.Web\DashboardControle.Web.csproj" />
  </ItemGroup>

</Project>
```

Create `dashboard-controle/DashboardControle.Web.Tests/ConnexionTests.cs` :

```csharp
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace DashboardControle.Web.Tests;

public sealed class DashboardFactory : WebApplicationFactory<Program>
{
    public const string NomUtilisateur = "operateur";
    public const string MotDePasseClair = "MotDePasseSolideOperateur123!";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var hacheur = new PasswordHasher<object>();
        builder.UseSetting("CompteAdmin:NomUtilisateur", NomUtilisateur);
        builder.UseSetting("CompteAdmin:MotDePasseHache", hacheur.HashPassword(null!, MotDePasseClair));
    }
}

public class ConnexionTests : IClassFixture<DashboardFactory>
{
    private readonly DashboardFactory _fabrique;

    public ConnexionTests(DashboardFactory fabrique) => _fabrique = fabrique;

    private static string ExtraireJetonAntiCsrf(string html)
    {
        const string marqueur = "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"";
        var debut = html.IndexOf(marqueur, StringComparison.Ordinal) + marqueur.Length;
        var fin = html.IndexOf('"', debut);
        return html[debut..fin];
    }

    [Fact]
    public async Task Acceder_a_une_page_protegee_sans_session_redirige_vers_connexion()
    {
        var client = _fabrique.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var reponse = await client.GetAsync("/Index");
        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
        Assert.Contains("/Connexion", reponse.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Connexion_avec_de_mauvais_identifiants_est_rejetee()
    {
        var client = _fabrique.CreateClient();
        var pageConnexion = await client.GetAsync("/Connexion");
        var jeton = ExtraireJetonAntiCsrf(await pageConnexion.Content.ReadAsStringAsync());

        var formulaire = new Dictionary<string, string>
        {
            ["NomUtilisateur"] = DashboardFactory.NomUtilisateur,
            ["MotDePasse"] = "mauvais-mot-de-passe",
            ["__RequestVerificationToken"] = jeton,
        };
        var reponse = await client.PostAsync("/Connexion", new FormUrlEncodedContent(formulaire));
        reponse.EnsureSuccessStatusCode();
        var contenu = await reponse.Content.ReadAsStringAsync();
        Assert.Contains("Identifiants invalides", contenu);
    }

    [Fact]
    public async Task Connexion_avec_de_bons_identifiants_cree_une_session_et_redirige()
    {
        var client = _fabrique.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pageConnexion = await client.GetAsync("/Connexion");
        var jeton = ExtraireJetonAntiCsrf(await pageConnexion.Content.ReadAsStringAsync());

        var formulaire = new Dictionary<string, string>
        {
            ["NomUtilisateur"] = DashboardFactory.NomUtilisateur,
            ["MotDePasse"] = DashboardFactory.MotDePasseClair,
            ["__RequestVerificationToken"] = jeton,
        };
        var reponse = await client.PostAsync("/Connexion", new FormUrlEncodedContent(formulaire));

        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
    }
}
```

- [ ] **Step 6 : Lancer les tests (doivent échouer d'abord si une erreur de câblage existe, puis passer)**

```bash
cd dashboard-controle
dotnet test DashboardControle.Web.Tests --filter "FullyQualifiedName~ConnexionTests"
```

Attendu : 3/3 réussis.

- [ ] **Step 7 : Démarrer l'application manuellement pour vérifier visuellement**

```bash
cd dashboard-controle/DashboardControle.Web
dotnet run
```

Ouvrir l'URL affichée, confirmer que `/Index` redirige vers `/Connexion`, que de mauvais identifiants affichent "Identifiants invalides", et qu'avec `operateur`/`DevPassword123!` on arrive sur "Dashboard de contrôle — Connecté.". Arrêter le serveur (Ctrl+C) une fois vérifié.

- [ ] **Step 8 : Commit**

```bash
cd /home/sidikou/Documents/Documents/Projet_C_sharp/Projet_cloner_git/Gestion-scolaire
git add dashboard-controle/
git commit -m "feat(dashboard-controle): fondation du projet séparé + authentification par cookie"
```

---

### Task 4: Lecture (monitoring établissements/appareils/synchro/élèves)

**Files:**
- Modify: `dashboard-controle/DashboardControle.Web/DashboardControle.Web.csproj` (ajoute `Npgsql`)
- Modify: `dashboard-controle/DashboardControle.Web/appsettings.json`
- Modify: `dashboard-controle/DashboardControle.Web/appsettings.Development.json`
- Modify: `dashboard-controle/DashboardControle.Web/Program.cs`
- Create: `dashboard-controle/DashboardControle.Web/Services/ServiceLectureDashboard.cs`
- Modify: `dashboard-controle/DashboardControle.Web/Pages/Index.cshtml.cs`
- Modify: `dashboard-controle/DashboardControle.Web/Pages/Index.cshtml`
- Create: `dashboard-controle/DashboardControle.Web/Pages/Etablissement.cshtml.cs`
- Create: `dashboard-controle/DashboardControle.Web/Pages/Etablissement.cshtml`
- Modify: `dashboard-controle/DashboardControle.Web.Tests/DashboardControle.Web.Tests.csproj` (ajoute `Testcontainers.PostgreSql` + référence à `GenieSoft.Infrastructure`, **test-only**)
- Create: `dashboard-controle/DashboardControle.Web.Tests/BaseAvecSchemaGenieSoftFixture.cs`
- Create: `dashboard-controle/DashboardControle.Web.Tests/ServiceLectureDashboardTests.cs`

**Interfaces:**
- Consumes : la vue `dashboard_nombre_eleves` et les tables `etablissement`/`appareil`/`journal_synchronisation` créées à la Tâche 1 ; le rôle `dashboard_lecture` (mot de passe `DashboardLectureFixture.MotDePasseRoleDashboardLecture` en test, valeur réelle rotée en production — Tâche 6).
- Produces : `ServiceLectureDashboard` (records `EtablissementLecture`, `AppareilLecture`, `SynchronisationLecture`), consommé par `IndexModel`/`EtablissementModel`.

**Important — pourquoi `DashboardControle.Web.Tests` référence `GenieSoft.Infrastructure` alors que `DashboardControle.Web` n'y touche jamais** : pour tester `ServiceLectureDashboard` contre un vrai schéma (pas une table vide), le test a besoin d'appliquer les VRAIES migrations GenieSoft (dont celles de la Tâche 1) dans un conteneur Postgres jetable. C'est une dépendance de TEST uniquement — l'application `DashboardControle.Web` elle-même ne référence jamais `GenieSoft.*`, donc le déploiement reste aussi décorrélé qu'avant.

- [ ] **Step 1 : Ajouter `Npgsql` au projet web**

Dans `dashboard-controle/DashboardControle.Web/DashboardControle.Web.csproj`, ajouter un `<ItemGroup>` :

```xml
  <ItemGroup>
    <PackageReference Include="Npgsql" Version="10.0.3" />
  </ItemGroup>
```

- [ ] **Step 2 : Étendre la configuration**

`dashboard-controle/DashboardControle.Web/appsettings.json`, ajouter au même niveau que `"CompteAdmin"` :

```json
  "ConnexionLectureBaseDeDonnees": ""
```

`dashboard-controle/DashboardControle.Web/appsettings.Development.json`, ajouter (en gardant la section `CompteAdmin` déjà présente) :

```json
  "ConnexionLectureBaseDeDonnees": "Host=localhost;Port=5433;Database=geniesoft_dev;Username=dashboard_lecture;Password=a-changer-immediatement-en-production"
```

(Port 5433 et nom de base `geniesoft_dev` correspondent au `docker-compose.yml` de l'API GenieSoft, déjà utilisé en développement local — voir `COLLABORATEUR-DEMARRAGE.md` étape 1.)

- [ ] **Step 3 : Écrire le test qui échoue (service inexistant)**

Modifier `dashboard-controle/DashboardControle.Web.Tests/DashboardControle.Web.Tests.csproj` : ajouter dans l'`<ItemGroup>` des `PackageReference` existant :

```xml
    <PackageReference Include="Testcontainers.PostgreSql" Version="3.10.0" />
```

et ajouter un nouvel `<ItemGroup>` pour la référence de test :

```xml
  <ItemGroup>
    <!-- Test-only : applique les vraies migrations GenieSoft dans un conteneur jetable.
         DashboardControle.Web lui-même ne référence jamais ce projet. -->
    <ProjectReference Include="..\..\src\GenieSoft.Infrastructure\GenieSoft.Infrastructure.csproj" />
  </ItemGroup>
```

Create `dashboard-controle/DashboardControle.Web.Tests/BaseAvecSchemaGenieSoftFixture.cs` :

```csharp
using GenieSoft.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace DashboardControle.Web.Tests;

/// <summary>Fixture avec le schéma GenieSoft complet ET le rôle/vue dashboard_lecture (même
/// migration que src/GenieSoft.Infrastructure — voir tests/GenieSoft.Infrastructure.Tests/
/// DashboardLectureRoleTests.cs pour la preuve d'isolation elle-même, pas répétée ici).
/// Référence de test UNIQUEMENT vers GenieSoft.Infrastructure (voir le .csproj) : jamais
/// depuis l'application DashboardControle.Web elle-même.</summary>
public sealed class BaseAvecSchemaGenieSoftFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _conteneur = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("geniesoft_dashboard_lecture_test")
        .WithUsername("geniesoft")
        .WithPassword("motdepasse_test")
        .Build();

    public const string MotDePasseRoleDashboardLecture = "a-changer-immediatement-en-production";

    public string ChaineConnexionSuperutilisateur => _conteneur.GetConnectionString();

    public string ChaineConnexionDashboardLecture
    {
        get
        {
            var constructeur = new NpgsqlConnectionStringBuilder(_conteneur.GetConnectionString())
            {
                Username = "dashboard_lecture",
                Password = MotDePasseRoleDashboardLecture,
            };
            return constructeur.ConnectionString;
        }
    }

    public async Task InitializeAsync()
    {
        await _conteneur.StartAsync();
        await using var contexte = CreerContexteSuperutilisateur();
        await contexte.Database.MigrateAsync();
    }

    public GenieSoftDbContext CreerContexteSuperutilisateur()
    {
        var options = new DbContextOptionsBuilder<GenieSoftDbContext>()
            .UseNpgsql(ChaineConnexionSuperutilisateur)
            .Options;
        return new GenieSoftDbContext(options);
    }

    public Task DisposeAsync() => _conteneur.DisposeAsync().AsTask();
}

[CollectionDefinition("BaseAvecSchemaGenieSoft")]
public sealed class BaseAvecSchemaGenieSoftCollection : ICollectionFixture<BaseAvecSchemaGenieSoftFixture>
{
}
```

Create `dashboard-controle/DashboardControle.Web.Tests/ServiceLectureDashboardTests.cs` :

```csharp
using DashboardControle.Web.Services;
using GenieSoft.Infrastructure.Persistence.Configurations;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace DashboardControle.Web.Tests;

[Collection("BaseAvecSchemaGenieSoft")]
public class ServiceLectureDashboardTests
{
    private readonly BaseAvecSchemaGenieSoftFixture _fixture;

    public ServiceLectureDashboardTests(BaseAvecSchemaGenieSoftFixture fixture) => _fixture = fixture;

    private ServiceLectureDashboard CreerService()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnexionLectureBaseDeDonnees"] = _fixture.ChaineConnexionDashboardLecture,
            })
            .Build();
        return new ServiceLectureDashboard(configuration);
    }

    [Fact]
    public async Task ObtenirEtablissementsAsync_renvoie_le_nombre_deleves_actifs_et_total()
    {
        Guid etablissementId;
        await using (var contexte = _fixture.CreerContexteSuperutilisateur())
        {
            var etablissement = new GenieSoft.Domain.Entities.Etablissement(
                PaysConfiguration.IdNiger, "École service lecture", GenieSoft.Domain.Enums.Secteur.Public);
            contexte.Etablissements.Add(etablissement);
            var statutActif = new GenieSoft.Domain.Entities.StatutEleve("ACTIF-SVC", "Actif", systeme: false, etablissement.Id, compteCommeActif: true);
            contexte.StatutsEleves.Add(statutActif);
            var eleve = new GenieSoft.Domain.Entities.Eleve(etablissement.Id, "NE-SVC-001", "Test", "Service", new DateTime(2012, 1, 1), statutActif.Id);
            contexte.Eleves.Add(eleve);
            await contexte.SaveChangesAsync();
            etablissementId = etablissement.Id;
        }

        var service = CreerService();
        var resultats = await service.ObtenirEtablissementsAsync(CancellationToken.None);

        var resultat = Assert.Single(resultats, e => e.EtablissementId == etablissementId);
        Assert.Equal("École service lecture", resultat.Nom);
        Assert.Equal(1, resultat.NombreActifs);
        Assert.Equal(1, resultat.NombreTotal);
    }

    [Fact]
    public async Task ObtenirAppareilsAsync_renvoie_les_appareils_dun_etablissement()
    {
        Guid etablissementId;
        await using (var contexte = _fixture.CreerContexteSuperutilisateur())
        {
            var etablissement = new GenieSoft.Domain.Entities.Etablissement(
                PaysConfiguration.IdNiger, "École appareils", GenieSoft.Domain.Enums.Secteur.Public);
            contexte.Etablissements.Add(etablissement);
            var appareil = new GenieSoft.Domain.Entities.Appareil(etablissement.Id, "Poste principal", "Desktop");
            contexte.Appareils.Add(appareil);
            await contexte.SaveChangesAsync();
            etablissementId = etablissement.Id;
        }

        var service = CreerService();
        var resultats = await service.ObtenirAppareilsAsync(etablissementId, CancellationToken.None);

        var resultat = Assert.Single(resultats);
        Assert.Equal("Poste principal", resultat.NomAppareil);
        Assert.Null(resultat.DerniereSync);
    }
}
```

- [ ] **Step 4 : Lancer les tests (doivent échouer — `ServiceLectureDashboard` n'existe pas encore)**

```bash
cd dashboard-controle
dotnet test DashboardControle.Web.Tests --filter "FullyQualifiedName~ServiceLectureDashboardTests"
```

Attendu : échec de compilation (type `ServiceLectureDashboard` introuvable).

- [ ] **Step 5 : Implémenter `ServiceLectureDashboard`**

Create `dashboard-controle/DashboardControle.Web/Services/ServiceLectureDashboard.cs` :

```csharp
using Npgsql;

namespace DashboardControle.Web.Services;

public sealed record EtablissementLecture(
    Guid EtablissementId,
    string Nom,
    bool Actif,
    int NombreActifs,
    int NombreTotal);

public sealed record AppareilLecture(
    Guid AppareilId,
    string NomAppareil,
    string TypeAppareil,
    DateTime? DerniereSync);

public sealed record SynchronisationLecture(
    Guid AppareilId,
    DateTime DebutSync,
    DateTime? FinSync,
    string Statut,
    int? EnregistrementsPousses,
    int? EnregistrementsTires);

/// <summary>Lit directement la base Postgres de production via le rôle restreint
/// dashboard_lecture (jamais l'API) — voir docs/superpowers/specs/
/// 2026-10-11-dashboard-controle-design.md. Connexion ouverte/fermée à chaque appel plutôt
/// que partagée : usage interne peu fréquent, pas de pool dédié nécessaire pour la V1.</summary>
public sealed class ServiceLectureDashboard
{
    private readonly string _chaineConnexion;

    public ServiceLectureDashboard(IConfiguration configuration) =>
        _chaineConnexion = configuration["ConnexionLectureBaseDeDonnees"]
            ?? throw new InvalidOperationException("ConnexionLectureBaseDeDonnees manquant dans la configuration.");

    public async Task<IReadOnlyList<EtablissementLecture>> ObtenirEtablissementsAsync(CancellationToken ct)
    {
        await using var connexion = new NpgsqlConnection(_chaineConnexion);
        await connexion.OpenAsync(ct);
        await using var commande = new NpgsqlCommand(
            """
            SELECT e.etablissement_id, e.nom, e.actif,
                   COALESCE(n.nombre_actifs, 0), COALESCE(n.nombre_total, 0)
            FROM etablissement e
            LEFT JOIN dashboard_nombre_eleves n ON n.etablissement_id = e.etablissement_id
            ORDER BY e.nom
            """, connexion);
        await using var lecteur = await commande.ExecuteReaderAsync(ct);

        var resultats = new List<EtablissementLecture>();
        while (await lecteur.ReadAsync(ct))
        {
            resultats.Add(new EtablissementLecture(
                lecteur.GetGuid(0), lecteur.GetString(1), lecteur.GetBoolean(2),
                lecteur.GetInt32(3), lecteur.GetInt32(4)));
        }
        return resultats;
    }

    public async Task<IReadOnlyList<AppareilLecture>> ObtenirAppareilsAsync(Guid etablissementId, CancellationToken ct)
    {
        await using var connexion = new NpgsqlConnection(_chaineConnexion);
        await connexion.OpenAsync(ct);
        await using var commande = new NpgsqlCommand(
            "SELECT appareil_id, nom_appareil, type_appareil, derniere_sync FROM appareil WHERE etablissement_id = @id ORDER BY nom_appareil",
            connexion);
        commande.Parameters.AddWithValue("id", etablissementId);
        await using var lecteur = await commande.ExecuteReaderAsync(ct);

        var resultats = new List<AppareilLecture>();
        while (await lecteur.ReadAsync(ct))
        {
            resultats.Add(new AppareilLecture(
                lecteur.GetGuid(0), lecteur.GetString(1), lecteur.GetString(2),
                lecteur.IsDBNull(3) ? null : lecteur.GetDateTime(3)));
        }
        return resultats;
    }

    public async Task<IReadOnlyList<SynchronisationLecture>> ObtenirHistoriqueSyncAsync(Guid etablissementId, CancellationToken ct)
    {
        await using var connexion = new NpgsqlConnection(_chaineConnexion);
        await connexion.OpenAsync(ct);
        await using var commande = new NpgsqlCommand(
            """
            SELECT appareil_id, debut_sync, fin_sync, statut, enregistrements_pousses, enregistrements_tires
            FROM journal_synchronisation
            WHERE etablissement_id = @id
            ORDER BY debut_sync DESC
            LIMIT 50
            """, connexion);
        commande.Parameters.AddWithValue("id", etablissementId);
        await using var lecteur = await commande.ExecuteReaderAsync(ct);

        var resultats = new List<SynchronisationLecture>();
        while (await lecteur.ReadAsync(ct))
        {
            resultats.Add(new SynchronisationLecture(
                lecteur.GetGuid(0), lecteur.GetDateTime(1),
                lecteur.IsDBNull(2) ? null : lecteur.GetDateTime(2),
                lecteur.GetString(3),
                lecteur.IsDBNull(4) ? null : lecteur.GetInt32(4),
                lecteur.IsDBNull(5) ? null : lecteur.GetInt32(5)));
        }
        return resultats;
    }
}
```

Dans `dashboard-controle/DashboardControle.Web/Program.cs`, ajouter juste après `builder.Services.Configure<OptionsCompteAdmin>(...)` :

```csharp
builder.Services.AddScoped<ServiceLectureDashboard>();
```

(ajouter `using DashboardControle.Web.Services;` s'il n'est pas déjà présent — il l'est depuis la Tâche 3).

- [ ] **Step 6 : Lancer les tests — doivent passer**

```bash
cd dashboard-controle
dotnet test DashboardControle.Web.Tests --filter "FullyQualifiedName~ServiceLectureDashboardTests"
```

Attendu : 2/2 réussis.

- [ ] **Step 7 : Brancher les pages**

Replace `dashboard-controle/DashboardControle.Web/Pages/Index.cshtml.cs` :

```csharp
using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DashboardControle.Web.Pages;

public sealed class IndexModel : PageModel
{
    private readonly ServiceLectureDashboard _service;

    public IndexModel(ServiceLectureDashboard service) => _service = service;

    public IReadOnlyList<EtablissementLecture> Etablissements { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken ct)
    {
        Etablissements = await _service.ObtenirEtablissementsAsync(ct);
    }
}
```

Replace `dashboard-controle/DashboardControle.Web/Pages/Index.cshtml` :

```cshtml
@page
@model DashboardControle.Web.Pages.IndexModel
<h1>Établissements</h1>
<table>
    <thead>
        <tr><th>Nom</th><th>Actif</th><th>Élèves actifs</th><th>Élèves total</th><th></th></tr>
    </thead>
    <tbody>
    @foreach (var etablissement in Model.Etablissements)
    {
        <tr>
            <td>@etablissement.Nom</td>
            <td>@(etablissement.Actif ? "Oui" : "Non")</td>
            <td>@etablissement.NombreActifs</td>
            <td>@etablissement.NombreTotal</td>
            <td><a asp-page="Etablissement" asp-route-id="@etablissement.EtablissementId">Détails</a></td>
        </tr>
    }
    </tbody>
</table>
```

Create `dashboard-controle/DashboardControle.Web/Pages/Etablissement.cshtml.cs` :

```csharp
using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DashboardControle.Web.Pages;

public sealed class EtablissementModel : PageModel
{
    private readonly ServiceLectureDashboard _service;

    public EtablissementModel(ServiceLectureDashboard service) => _service = service;

    public IReadOnlyList<AppareilLecture> Appareils { get; private set; } = [];
    public IReadOnlyList<SynchronisationLecture> HistoriqueSync { get; private set; } = [];

    public async Task OnGetAsync(Guid id, CancellationToken ct)
    {
        Appareils = await _service.ObtenirAppareilsAsync(id, ct);
        HistoriqueSync = await _service.ObtenirHistoriqueSyncAsync(id, ct);
    }
}
```

Create `dashboard-controle/DashboardControle.Web/Pages/Etablissement.cshtml` :

```cshtml
@page "{id:guid}"
@model DashboardControle.Web.Pages.EtablissementModel
<h1>Appareils</h1>
<table>
    <thead><tr><th>Nom</th><th>Type</th><th>Dernière synchro</th></tr></thead>
    <tbody>
    @foreach (var appareil in Model.Appareils)
    {
        <tr>
            <td>@appareil.NomAppareil</td>
            <td>@appareil.TypeAppareil</td>
            <td>@(appareil.DerniereSync?.ToString("g") ?? "Jamais")</td>
        </tr>
    }
    </tbody>
</table>

<h1>Historique de synchronisation</h1>
<table>
    <thead><tr><th>Début</th><th>Fin</th><th>Statut</th><th>Poussés</th><th>Tirés</th></tr></thead>
    <tbody>
    @foreach (var sync in Model.HistoriqueSync)
    {
        <tr>
            <td>@sync.DebutSync.ToString("g")</td>
            <td>@(sync.FinSync?.ToString("g") ?? "-")</td>
            <td>@sync.Statut</td>
            <td>@sync.EnregistrementsPousses</td>
            <td>@sync.EnregistrementsTires</td>
        </tr>
    }
    </tbody>
</table>
```

- [ ] **Step 8 : Vérifier que les tests de connexion de la Tâche 3 passent toujours (le DI a changé)**

```bash
cd dashboard-controle
dotnet test DashboardControle.Web.Tests --filter "FullyQualifiedName~ConnexionTests"
```

Attendu : toujours 3/3. Si `/Index` échoue à résoudre `ServiceLectureDashboard` (erreur `ConnexionLectureBaseDeDonnees manquant`), ajouter dans `DashboardFactory.ConfigureWebHost` (fichier `ConnexionTests.cs`, Tâche 3) :

```csharp
builder.UseSetting("ConnexionLectureBaseDeDonnees", "Host=localhost;Port=1;Database=inexistant;Username=x;Password=x");
```

(valeur bidon : ces tests n'atteignent jamais `/Index` avec une session valide donc le service n'est jamais réellement appelé, mais `AddScoped` résout le constructeur dès la première requête vers une page protégée — la Step `Acceder_a_une_page_protegee_sans_session_redirige_vers_connexion` s'arrête à la redirection avant que la page ne s'exécute, donc aucune vraie connexion n'est tentée).

- [ ] **Step 9 : Commit**

```bash
cd /home/sidikou/Documents/Documents/Projet_C_sharp/Projet_cloner_git/Gestion-scolaire
git add dashboard-controle/
git commit -m "feat(dashboard-controle): lecture établissements/appareils/synchro/élèves via dashboard_lecture"
```

---

### Task 5: Relais de création d'établissement

**Files:**
- Modify: `dashboard-controle/DashboardControle.Web/appsettings.json`
- Modify: `dashboard-controle/DashboardControle.Web/appsettings.Development.json`
- Modify: `dashboard-controle/DashboardControle.Web/Program.cs`
- Create: `dashboard-controle/DashboardControle.Web/Services/OptionsApiAmorcage.cs`
- Create: `dashboard-controle/DashboardControle.Web/Services/ServiceRelaisAmorcage.cs`
- Create: `dashboard-controle/DashboardControle.Web/Pages/NouvelEtablissement.cshtml.cs`
- Create: `dashboard-controle/DashboardControle.Web/Pages/NouvelEtablissement.cshtml`
- Modify: `dashboard-controle/DashboardControle.Web/Pages/Index.cshtml` (lien vers la nouvelle page)
- Modify: `dashboard-controle/DashboardControle.Web.Tests/DashboardControle.Web.Tests.csproj` (ajoute `Moq`)
- Create: `dashboard-controle/DashboardControle.Web.Tests/ServiceRelaisAmorcageTests.cs`

**Interfaces:**
- Consumes : `POST /api/amorcage/etablissement` durci à la Tâche 2 (même contrat JSON, `Secteur` sérialisé en entier : `0` = Public, `1` = Privé — confirmé via `GenieSoft.Domain.Enums.Secteur` et `appsettings.Development.json` de l'API).
- Produces : `ServiceRelaisAmorcage.CreerAsync(CommandeNouvelEtablissement, CancellationToken) → ResultatNouvelEtablissement`, consommé par `NouvelEtablissementModel`.

**Important — pourquoi `Secteur` est un `int` ici et pas l'enum `GenieSoft.Domain.Enums.Secteur`** : `DashboardControle.Web` n'a et ne doit avoir AUCUNE référence vers `GenieSoft.Domain`/`GenieSoft.*` (décorrélation voulue, voir Tâche 3). L'API sérialise déjà cet enum comme un entier par défaut (`System.Text.Json`, aucun `JsonStringEnumConverter` enregistré — confirmé dans `src/GenieSoft.Api/Program.cs` et le exemple curl de `COLLABORATEUR-DEMARRAGE.md` : `"secteur":0`), donc envoyer directement un `int` produit exactement le même JSON, sans dépendre du type de l'enum.

- [ ] **Step 1 : Étendre la configuration**

`dashboard-controle/DashboardControle.Web/appsettings.json`, ajouter au même niveau que les sections existantes :

```json
  "ApiAmorcage": {
    "UrlBase": "",
    "CleSecrete": ""
  }
```

`dashboard-controle/DashboardControle.Web/appsettings.Development.json`, ajouter :

```json
  "ApiAmorcage": {
    "UrlBase": "http://localhost:5139",
    "CleSecrete": "cle-amorcage-developpement-uniquement"
  }
```

(Ces valeurs correspondent exactement à l'API GenieSoft lancée en local, port et clé de dev, voir `COLLABORATEUR-DEMARRAGE.md` étapes 3-4.)

- [ ] **Step 2 : Écrire le test qui échoue**

Modifier `dashboard-controle/DashboardControle.Web.Tests/DashboardControle.Web.Tests.csproj`, ajouter dans l'`<ItemGroup>` des `PackageReference` :

```xml
    <PackageReference Include="Moq" Version="4.20.72" />
```

Create `dashboard-controle/DashboardControle.Web.Tests/ServiceRelaisAmorcageTests.cs` :

```csharp
using System.Net;
using System.Net.Http.Json;
using DashboardControle.Web.Services;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using Xunit;

namespace DashboardControle.Web.Tests;

public class ServiceRelaisAmorcageTests
{
    [Fact]
    public async Task CreerAsync_envoie_la_cle_secrete_dans_len_tete_et_renvoie_le_resultat()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurId = Guid.NewGuid();
        HttpRequestMessage? requeteCapturee = null;

        var gestionnaire = new Mock<HttpMessageHandler>();
        gestionnaire.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((requete, _) => requeteCapturee = requete)
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ResultatNouvelEtablissement(etablissementId, utilisateurId)),
            });

        var client = new HttpClient(gestionnaire.Object);
        var options = Options.Create(new OptionsApiAmorcage { UrlBase = "https://api.exemple.test", CleSecrete = "secret-de-test" });
        var service = new ServiceRelaisAmorcage(client, options);

        var resultat = await service.CreerAsync(
            new CommandeNouvelEtablissement("NE", "École test", 0, "admin.test", "MotDePasseSolide123!", "Administrateur"),
            CancellationToken.None);

        Assert.Equal(etablissementId, resultat.EtablissementId);
        Assert.Equal("secret-de-test", requeteCapturee!.Headers.GetValues("X-Cle-Amorcage").Single());
        Assert.Equal("https://api.exemple.test/api/amorcage/etablissement", requeteCapturee.RequestUri!.ToString());
    }
}
```

- [ ] **Step 3 : Lancer le test (échoue — types inexistants)**

```bash
cd dashboard-controle
dotnet test DashboardControle.Web.Tests --filter "FullyQualifiedName~ServiceRelaisAmorcageTests"
```

Attendu : échec de compilation.

- [ ] **Step 4 : Implémenter**

Create `dashboard-controle/DashboardControle.Web/Services/OptionsApiAmorcage.cs` :

```csharp
namespace DashboardControle.Web.Services;

public sealed class OptionsApiAmorcage
{
    public const string Section = "ApiAmorcage";

    public string UrlBase { get; set; } = string.Empty;
    public string CleSecrete { get; set; } = string.Empty;
}
```

Create `dashboard-controle/DashboardControle.Web/Services/ServiceRelaisAmorcage.cs` :

```csharp
using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace DashboardControle.Web.Services;

/// <summary>Secteur en entier (0 = Public, 1 = Privé), jamais l'enum GenieSoft.Domain.Enums.Secteur
/// — ce projet n'a aucune référence vers GenieSoft.Domain (voir Tâche 3/5, décorrélation voulue).
/// L'API sérialise déjà cet enum comme un entier par défaut, donc le contrat JSON est identique.</summary>
public sealed record CommandeNouvelEtablissement(
    string CodePays,
    string NomEtablissement,
    int Secteur,
    string NomUtilisateurAdmin,
    string MotDePasseAdmin,
    string NomCompletAdmin);

public sealed record ResultatNouvelEtablissement(Guid EtablissementId, Guid UtilisateurId);

/// <summary>Seule écriture autorisée depuis ce dashboard — relais serveur à serveur vers
/// POST /api/amorcage/etablissement, jamais appelé depuis le navigateur (voir Program.cs :
/// cette classe est injectée côté serveur dans NouvelEtablissementModel).</summary>
public sealed class ServiceRelaisAmorcage
{
    private readonly HttpClient _client;
    private readonly OptionsApiAmorcage _options;

    public ServiceRelaisAmorcage(HttpClient client, IOptions<OptionsApiAmorcage> options)
    {
        _client = client;
        _options = options.Value;
    }

    public async Task<ResultatNouvelEtablissement> CreerAsync(CommandeNouvelEtablissement commande, CancellationToken ct)
    {
        var requete = new HttpRequestMessage(HttpMethod.Post, $"{_options.UrlBase.TrimEnd('/')}/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(commande),
        };
        requete.Headers.Add("X-Cle-Amorcage", _options.CleSecrete);

        var reponse = await _client.SendAsync(requete, ct);
        reponse.EnsureSuccessStatusCode();

        return await reponse.Content.ReadFromJsonAsync<ResultatNouvelEtablissement>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Réponse vide de l'API d'amorçage.");
    }
}
```

Dans `dashboard-controle/DashboardControle.Web/Program.cs`, ajouter juste après `builder.Services.AddScoped<ServiceLectureDashboard>();` :

```csharp
builder.Services.Configure<OptionsApiAmorcage>(builder.Configuration.GetSection(OptionsApiAmorcage.Section));
builder.Services.AddHttpClient<ServiceRelaisAmorcage>();
```

- [ ] **Step 5 : Lancer le test — doit passer**

```bash
cd dashboard-controle
dotnet test DashboardControle.Web.Tests --filter "FullyQualifiedName~ServiceRelaisAmorcageTests"
```

Attendu : 1/1 réussi.

- [ ] **Step 6 : Page formulaire**

Create `dashboard-controle/DashboardControle.Web/Pages/NouvelEtablissement.cshtml.cs` :

```csharp
using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DashboardControle.Web.Pages;

public sealed class NouvelEtablissementModel : PageModel
{
    private readonly ServiceRelaisAmorcage _service;

    public NouvelEtablissementModel(ServiceRelaisAmorcage service) => _service = service;

    [BindProperty]
    public string CodePays { get; set; } = "NE";

    [BindProperty]
    public string NomEtablissement { get; set; } = string.Empty;

    [BindProperty]
    public int Secteur { get; set; }

    [BindProperty]
    public string NomUtilisateurAdmin { get; set; } = string.Empty;

    [BindProperty]
    public string MotDePasseAdmin { get; set; } = string.Empty;

    [BindProperty]
    public string NomCompletAdmin { get; set; } = string.Empty;

    public string? MessageErreur { get; set; }
    public Guid? EtablissementIdCree { get; set; }

    public void OnGet()
    {
    }

    // Mêmes règles que AmorcerEtablissementValidator (src/GenieSoft.Application/Amorcage/
    // Commands/AmorcerEtablissement/AmorcerEtablissementValidator.cs) — dupliquées ici
    // volontairement (ce projet n'a aucune référence vers GenieSoft.Application).
    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(CodePays)
            || string.IsNullOrWhiteSpace(NomEtablissement) || NomEtablissement.Length > 200
            || string.IsNullOrWhiteSpace(NomUtilisateurAdmin) || NomUtilisateurAdmin.Length > 100
            || string.IsNullOrWhiteSpace(MotDePasseAdmin) || MotDePasseAdmin.Length < 12
            || string.IsNullOrWhiteSpace(NomCompletAdmin) || NomCompletAdmin.Length > 200)
        {
            MessageErreur = "Champs obligatoires manquants ou invalides (mot de passe : 12 caractères minimum).";
            return Page();
        }

        try
        {
            var resultat = await _service.CreerAsync(
                new CommandeNouvelEtablissement(CodePays, NomEtablissement, Secteur, NomUtilisateurAdmin, MotDePasseAdmin, NomCompletAdmin),
                ct);
            EtablissementIdCree = resultat.EtablissementId;
        }
        catch (HttpRequestException ex)
        {
            MessageErreur = $"Échec de la création : {ex.Message}";
        }

        return Page();
    }
}
```

Create `dashboard-controle/DashboardControle.Web/Pages/NouvelEtablissement.cshtml` :

```cshtml
@page
@model DashboardControle.Web.Pages.NouvelEtablissementModel
<h1>Nouvel établissement</h1>
@if (Model.MessageErreur is not null)
{
    <p class="erreur">@Model.MessageErreur</p>
}
@if (Model.EtablissementIdCree is not null)
{
    <p class="succes">Établissement créé : @Model.EtablissementIdCree</p>
}
<form method="post">
    <label>Code pays <input asp-for="CodePays" /></label>
    <label>Nom de l'établissement <input asp-for="NomEtablissement" /></label>
    <label>Secteur
        <select asp-for="Secteur">
            <option value="0">Public</option>
            <option value="1">Privé</option>
        </select>
    </label>
    <label>Nom d'utilisateur admin <input asp-for="NomUtilisateurAdmin" /></label>
    <label>Mot de passe admin <input asp-for="MotDePasseAdmin" type="password" /></label>
    <label>Nom complet admin <input asp-for="NomCompletAdmin" /></label>
    <button type="submit">Créer</button>
</form>
```

Modify `dashboard-controle/DashboardControle.Web/Pages/Index.cshtml` : ajouter après le `<h1>Établissements</h1>`, avant le `<table>` :

```cshtml
<p><a asp-page="NouvelEtablissement">Créer un nouvel établissement</a></p>
```

- [ ] **Step 7 : Vérifier que tout compile et que les tests de connexion passent toujours**

```bash
cd dashboard-controle
dotnet test DashboardControle.Web.Tests --filter "FullyQualifiedName~ConnexionTests"
```

Si l'enregistrement DI de `ServiceRelaisAmorcage`/`HttpClient` fait échouer la résolution dans `DashboardFactory` des tests de connexion (improbable, cette page n'est jamais atteinte par ces tests, mais `AddHttpClient` enregistre un `IHttpClientFactory` global sans configuration requise au démarrage), confirmer que `dotnet run` démarre toujours sans exception (Step 8).

- [ ] **Step 8 : Vérification manuelle**

Démarrer l'API GenieSoft en local (si pas déjà fait, voir `COLLABORATEUR-DEMARRAGE.md` étapes 1-3), puis :

```bash
cd dashboard-controle/DashboardControle.Web
dotnet run
```

Se connecter, aller sur "Créer un nouvel établissement", remplir le formulaire, confirmer qu'un GUID d'établissement s'affiche et qu'il apparaît ensuite dans la liste de `/Index` avec 0 élève actif/total.

- [ ] **Step 9 : Commit**

```bash
cd /home/sidikou/Documents/Documents/Projet_C_sharp/Projet_cloner_git/Gestion-scolaire
git add dashboard-controle/
git commit -m "feat(dashboard-controle): relais de création d'établissement vers l'API d'amorçage"
```

---

### Task 6: Documentation + checklist de déploiement (rotation des secrets)

**Files:**
- Modify: `COLLABORATEUR-DEMARRAGE.md`
- Modify: `RAPPORT.md`

**Interfaces:**
- Consumes : l'ensemble des Tâches 1 à 5 (rien de nouveau n'est produit par cette tâche, c'est une consolidation documentaire).

Pas de TDD pour cette tâche (documentation pure), mais toujours un commit dédié.

- [ ] **Step 1 : Ajouter une entrée dans `COLLABORATEUR-DEMARRAGE.md` (section journal, même format que les entrées existantes — voir les entrées datées en haut du fichier)**

Ajouter une nouvelle entrée datée du jour de la fusion réelle (à déterminer par l'exécutant), avec ce contenu (adapter les références de commit aux SHA réels une fois tous les commits des Tâches 1-5 faits) :

```markdown
- **<date réelle>** (commits des Tâches 1-6, branche dédiée) — Nouveau sous-projet
  séparé `dashboard-controle/` (hors de `GenieSoft.slnx`, hébergement prévu sur un
  compte/réseau différent de l'API) : dashboard de monitoring (établissements,
  appareils, historique de synchro, nombre d'élèves actifs pour la facturation) +
  formulaire de création d'établissement qui relaie vers `POST /api/amorcage/
  etablissement`. Spec complète : `docs/superpowers/specs/
  2026-10-11-dashboard-controle-design.md`.

  Isolation de sécurité centrale : un rôle Postgres dédié `dashboard_lecture`
  (migration `AjoutRoleEtVueDashboardLecture`, `src/GenieSoft.Infrastructure/
  Persistence/Migrations/`) n'a JAMAIS de droit sur une table métier (eleve,
  paiement, utilisateur...) — seulement `SELECT` sur `etablissement`/`appareil`/
  `journal_synchronisation` et sur une vue agrégée `dashboard_nombre_eleves`
  (jamais la table `eleve` elle-même). Le dashboard n'a donc, par défaut, aucun
  accès à l'API applicative — sauf la SEULE écriture nécessaire (création
  d'établissement), un relais serveur à serveur délibéré et assumé vers
  l'endpoint d'amorçage existant, durci pour l'occasion (limite de débit 5/10 min
  par défaut, log d'alerte à chaque création réussie — `AmorcageController.cs`).

  **Étapes manuelles obligatoires avant mise en production (jamais automatisées,
  jamais commitées)** :
  1. `ALTER ROLE dashboard_lecture WITH PASSWORD '<secret réel>';` directement sur
     la base de production — le mot de passe posé par la migration
     (`a-changer-immediatement-en-production`) n'est qu'un placeholder de
     développement/test.
  2. Générer une clé `X-Cle-Amorcage` DÉDIÉE au dashboard (jamais réutiliser la
     clé de développement/tests) et la configurer uniquement dans les variables
     d'environnement de l'hébergement du dashboard (`ApiAmorcage:CleSecrete`),
     jamais commitée.
  3. Configurer `ConnexionLectureBaseDeDonnees` (dashboard) avec les identifiants
     `dashboard_lecture` réels, et `CompteAdmin:NomUtilisateur`/
     `CompteAdmin:MotDePasseHache` (généré via
     `dotnet run --project dashboard-controle/DashboardControle.Web --
     hacher-mot-de-passe <motdepasse>`) — toujours via variables d'environnement
     de l'hébergement du dashboard, jamais dans un fichier commité.

  Tests : `Infrastructure.Tests` (`DashboardLectureRoleTests`, vrai Postgres) 3/3
  — dont la preuve concrète que `dashboard_lecture` ne peut ni lire `eleve`
  directement ni écrire sur `etablissement` ; `Api.Tests`
  (`AmorcageLimitationDebitTests`, fabrique dédiée à limite basse, sans affecter
  les 25 appels d'amorçage déjà existants dans la collection `"Api"`) 1/1 ;
  `DashboardControle.Web.Tests` (`ConnexionTests`, `ServiceLectureDashboardTests`,
  `ServiceRelaisAmorcageTests`) — authentification par cookie, lecture via le
  rôle restreint contre un vrai schéma GenieSoft migré, relais HTTP mocké.

  **Hors périmètre de cette V1, sur demande explicite seulement** : total des
  paiements/revenus, accès des admins d'établissement au dashboard,
  suspension/réactivation d'un établissement, réplique Postgres dédiée, 2FA sur
  le compte opérateur (recommandée, pas bloquante).
```

- [ ] **Step 2 : Ajouter une section dans `RAPPORT.md`**

Trouver le dernier numéro de section (`grep -n "^## " RAPPORT.md | tail -1`) et ajouter la section suivante juste après, avec le numéro suivant et la date réelle :

```markdown
## <N+1>. Dashboard de contrôle séparé — monitoring + onboarding (<date réelle>)

**Demande** : centraliser l'onboarding des nouveaux établissements clients (pas
de création libre par les clients eux-mêmes) et pouvoir surveiller leur état de
synchronisation + compter leurs élèves actifs pour la facturation, depuis un
outil que seul l'opérateur du SaaS contrôle.

**Exigence de sécurité non négociable posée par l'utilisateur** : « même si le
dashboard est piraté, on ne doit pas pouvoir accéder à l'API ». Détail complet
du raisonnement et des approches comparées : `docs/superpowers/specs/
2026-10-11-dashboard-controle-design.md` (issu d'une session de brainstorming,
chemin architectural).

**Construit** :
- `src/GenieSoft.Infrastructure/Persistence/Migrations/..._AjoutRoleEtVueDashboardLecture.cs` :
  rôle Postgres `dashboard_lecture` (SELECT uniquement sur `etablissement`,
  `appareil`, `journal_synchronisation`) + vue `dashboard_nombre_eleves`
  (agrégats par établissement, jamais la table `eleve` elle-même).
- `AmorcageController.cs` durci : limite de débit (`[EnableRateLimiting("amorcage")]`,
  5 créations/10 min par défaut, configurable) + log d'alerte à chaque création
  réussie — seule écriture que le dashboard est autorisé à atteindre.
- Nouveau projet séparé `dashboard-controle/` (hors de `GenieSoft.slnx`,
  hébergement différent prévu) : Razor Pages + authentification par cookie
  (compte opérateur unique, séparé du système Utilisateur/JWT de GenieSoft),
  lecture directe de Postgres via `dashboard_lecture` (jamais l'API), relais
  serveur à serveur vers `/api/amorcage/etablissement` pour la seule création
  d'établissement.

**Tests** : `Infrastructure.Tests` (`DashboardLectureRoleTests`, vrai Postgres)
3/3 — preuve concrète (pas supposée) que le rôle ne peut ni lire `eleve`
directement (`PostgresException`, SQLSTATE 42501) ni écrire sur `etablissement`.
`Api.Tests` (`AmorcageLimitationDebitTests`, fabrique/collection dédiées, sans
impact sur les 25 appels d'amorçage déjà existants ailleurs dans la suite) 1/1.
`DashboardControle.Web.Tests` (`ConnexionTests`, `ServiceLectureDashboardTests`
contre un vrai schéma GenieSoft migré via le rôle restreint,
`ServiceRelaisAmorcageTests` avec un `HttpMessageHandler` mocké) — aucune
régression sur les suites existantes.

**Ce qui reste à faire, hors périmètre de ce chantier** : total des
paiements/revenus, accès des admins d'établissement au dashboard,
suspension/réactivation d'un établissement, réplique Postgres dédiée, 2FA sur le
compte opérateur (recommandée dans la spec, pas bloquante pour cette V1).
```

- [ ] **Step 3 : Commit**

```bash
git add COLLABORATEUR-DEMARRAGE.md RAPPORT.md
git commit -m "docs: consigne le dashboard de contrôle (monitoring + onboarding)"
```

---

## Self-Review (effectué par l'auteur du plan)

- **Couverture de la spec** : lecture établissements/appareils/sync → Tâche 4 ; nombre d'élèves actifs → Tâches 1+4 ; création d'établissement → Tâches 2+5 ; authentification séparée du dashboard → Tâche 3 ; durcissement de la clé d'amorçage (limite de débit + log) → Tâche 2 ; gestion des secrets (jamais commités) → rappelé dans chaque tâche concernée + consolidé Tâche 6 ; tests prioritaires listés dans la spec → couverts un à un (rôle ne peut pas écrire : Tâche 1 ; vue agrégée uniquement : Tâche 1 ; relais + limite de débit : Tâches 2 et 5 ; connexion dashboard : Tâche 3).
- **Hors périmètre respecté** : aucune tâche ne touche paiements/revenus, accès établissement, suspension, réplique, ETL, ou 2FA — tous explicitement exclus dans les Global Constraints.
- **Cohérence des types** : `EtablissementLecture`/`AppareilLecture`/`SynchronisationLecture` définis une seule fois (Tâche 4, `ServiceLectureDashboard.cs`) et réutilisés tels quels dans `IndexModel`/`EtablissementModel`. `CommandeNouvelEtablissement`/`ResultatNouvelEtablissement` définis une seule fois (Tâche 5, `ServiceRelaisAmorcage.cs`) et réutilisés dans `NouvelEtablissementModel` et son test. Le mot de passe placeholder du rôle (`a-changer-immediatement-en-production`) est la MÊME chaîne littérale dans la migration (Tâche 1), `DashboardLectureFixture` (Tâche 1) et `BaseAvecSchemaGenieSoftFixture` (Tâche 4) — vérifié caractère pour caractère.
- **Aucun répertoire du collègue touché** : confirmé, zéro référence à `src/GenieSoft.Client/GenieSoft.Client/{ViewModels,Views,Controls}` dans tout le plan.
