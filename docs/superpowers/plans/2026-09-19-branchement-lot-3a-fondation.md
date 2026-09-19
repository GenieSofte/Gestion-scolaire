# Sous-projet 3, lot 3a (Fondation) — Plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Poser la fondation du sous-projet 3 (cache du JWT, repli d'authentification locale, identifiant d'appareil, synchronisation en tâche de fond) et câbler le domaine Élèves (Liste + Nouveau) sur de vrais repositories locaux, comme preuve que le mécanisme complet fonctionne de bout en bout.

**Architecture:** Voir la spec. Résumé : `GenieSoftLocalDbContext` gagne une table locale non synchronisée (`SessionAuthentificationLocale`) pour mettre en cache le JWT après une connexion en ligne réussie ; `ConnexionViewModel` tente d'abord `ServiceAuthentification` (en ligne), puis se replie sur `ServiceAuthLocale` seulement en cas d'indisponibilité réseau (nouvelle exception `ConnexionReseauIndisponibleException`, distincte d'un rejet applicatif) ; un `AppareilId` est généré une fois et persisté dans un fichier local ; un nouveau service démarre une synchronisation au lancement puis à intervalle régulier, avec son **propre** `GenieSoftLocalDbContext` (jamais celui de l'UI) ; enfin, `ElevesListeViewModel`/`ElevesNouveauViewModel` reçoivent un `ServiceElevesLocal`/`ServiceStatutsElevesLocal` en remplacement de leurs équivalents HTTP par défaut, ces nouvelles classes implémentant les mêmes interfaces `GenieSoft.Client.Services.I*Repository` en composant des repositories locaux sur `GenieSoftLocalDbContext` — patron déjà validé par `ServiceAuthLocale`.

**Tech Stack:** .NET 8 pour `GenieSoft.Client.Data`/`GenieSoft.Client.Data.Tests` (`dotnet` nu suffit) ; .NET 10 pour `GenieSoft.Client`/`GenieSoft.Client.Tests` (nécessite le SDK 10, généralement `~/.dotnet/dotnet` sur cette machine — vérifier avec `dotnet --version` avant de lancer un test qui échoue bizarrement). EF Core 8.0.8, SQLite (client), xUnit v3 (`GenieSoft.Client.Tests`, `GenieSoft.Client.Data.Tests`), Testcontainers.PostgreSql (`GenieSoft.Client.Data.Tests` uniquement).

**Spec:** `docs/superpowers/specs/2026-09-19-branchement-viewmodels-repositories-locaux-design.md`

## Global Constraints

- Nommage français partout dans le code (classes, méthodes, variables, messages).
- TDD sur toute cette fondation — c'est de la logique métier nouvelle, pas de la pure transcription visuelle.
- Un commit par tâche, message clair, en français.
- **Aucune régression** sur les suites existantes : `dotnet test tests/GenieSoft.Domain.Tests`, `dotnet test tests/GenieSoft.Application.Tests`, `dotnet test tests/GenieSoft.Infrastructure.Tests`, `dotnet test tests/GenieSoft.Api.Tests`, `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests` (tous `dotnet` nu, net8.0), et `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests` (net10.0, SDK 10). `dotnet test` ne prend qu'un seul chemin de projet à la fois — toujours invoquer chaque suite séparément.
- **Pas de conteneur d'injection de dépendances** — rester sur le patron existant (constructeur par défaut qui instancie directement une implémentation concrète).
- **`Service*Local` vit dans `src/GenieSoft.Client/GenieSoft.Client/Services/`**, pas dans `GenieSoft.Client.Data` — patron déjà établi par `ServiceAuthLocale.cs`, qui vit au même endroit et compose des repositories de `GenieSoft.Client.Data` en interne.
- **`Local*Repository` (implémentant `GenieSoft.Domain.Interfaces.*`) vit dans `src/GenieSoft.Client/GenieSoft.Client.Data/`** — patron déjà établi par `LocalUtilisateurRepository.cs` et les autres classes `Local*` de ce dossier.
- **Les écrans "Fiche" (dont `ElevesFicheViewModel`) sont explicitement hors périmètre** de ce lot et de tout le sous-projet 3 — voir la spec, section correspondante. Ne pas y toucher.
- `GenieSoft.Client.Data.Tests` ne référence PAS `GenieSoft.Client` (le projet UI net10.0) — impossible d'y écrire un test qui construise `ServiceAuthentification`/`ConnexionViewModel`. Inversement, `GenieSoft.Client.Tests` (net10.0) ne référence ni `GenieSoft.Api` ni Testcontainers — impossible d'y écrire un test qui fasse un vrai appel HTTP contre une Api réelle. Aucune des classes `Service*` HTTP existantes (`ServiceAuthentification`, `ServiceEleves`, etc.) n'a de test unitaire aujourd'hui (`ServiceApiBase.Http` n'est pas substituable) — **ne pas introduire de nouvelle infrastructure de test pour combler ce vide dans ce lot**, ce serait un changement d'architecture plus large que ce lot ne le demande. La mise en cache du JWT après une connexion en ligne réussie (Tâche 4) reste donc vérifiée manuellement/fonctionnellement, comme le reste du chemin HTTP existant — mais la méthode qui écrit réellement le cache (`GestionnaireSessionLocale.EnregistrerAsync`, Tâche 1) est, elle, entièrement testée en isolation.

---

### Task 1: Cache local de la session authentifiée

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/SessionAuthentificationLocale.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/JwtHelper.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/GestionnaireSessionLocale.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GestionnaireSessionLocaleTests.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/JwtHelperTests.cs`

**Interfaces:**
- Produces: `GestionnaireSessionLocale(GenieSoftLocalDbContext contexte)` avec `Task EnregistrerAsync(string jeton, Guid etablissementId, Guid utilisateurId, CancellationToken ct)` et `Task<SessionAuthentificationLocale?> ObtenirAsync(CancellationToken ct)`. `JwtHelper.ExtraireExpiration(string jeton) : DateTime` (statique, pure, sans dépendance). `GenieSoftLocalDbContext.SessionsAuthentificationLocale : DbSet<SessionAuthentificationLocale>`. Consommé par la Tâche 4 (mise en cache après connexion) et la Tâche 5 (lecture pour le moteur de synchro en tâche de fond).

- [ ] **Step 1: Write the failing tests for `JwtHelper`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/JwtHelperTests.cs`:
```csharp
using GenieSoft.Client.Data;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class JwtHelperTests
{
    /// <summary>Jeton JWT minimal, valide en forme, dont le payload est
    /// {"exp": 1999999999} (base64url sans padding : "eyJleHAiOjE5OTk5OTk5OTl9").
    /// L'en-tête et la signature sont des valeurs quelconques : ExtraireExpiration
    /// ne les lit jamais et ne vérifie pas la signature (ce n'est pas son rôle —
    /// la signature est déjà vérifiée côté serveur avant émission ; côté client,
    /// ce jeton ne fait jamais qu'un aller-retour vers le même serveur qui l'a émis).</summary>
    private const string JetonAvecExpirationConnue =
        "en-tete.eyJleHAiOjE5OTk5OTk5OTl9.signature";

    [Fact]
    public void ExtraireExpiration_lit_la_claim_exp_en_UTC()
    {
        var expiration = JwtHelper.ExtraireExpiration(JetonAvecExpirationConnue);

        Assert.Equal(new DateTime(2033, 5, 18, 3, 33, 19, DateTimeKind.Utc), expiration);
    }

    [Fact]
    public void ExtraireExpiration_leve_une_exception_pour_un_jeton_mal_forme()
    {
        Assert.Throws<ArgumentException>(() => JwtHelper.ExtraireExpiration("pasunjwt"));
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter JwtHelperTests`
Expected: FAIL to compile — `JwtHelper` n'existe pas encore.

- [ ] **Step 3: Implement `JwtHelper`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/JwtHelper.cs`:
```csharp
using System.Text;
using System.Text.Json;

namespace GenieSoft.Client.Data;

/// <summary>Décode la partie payload (non signée, non chiffrée) d'un jeton
/// JWT pour en extraire la date d'expiration — ne vérifie AUCUNE signature :
/// ce n'est pas son rôle, le serveur a déjà signé et validé ce jeton avant de
/// le renvoyer au client, qui ne fait que le mettre en cache pour le
/// réutiliser tel quel.</summary>
public static class JwtHelper
{
    public static DateTime ExtraireExpiration(string jeton)
    {
        var segments = jeton.Split('.');
        if (segments.Length < 2)
            throw new ArgumentException("Jeton JWT invalide : format inattendu.", nameof(jeton));

        var payloadBase64 = segments[1].Replace('-', '+').Replace('_', '/');
        payloadBase64 = payloadBase64.PadRight(payloadBase64.Length + (4 - payloadBase64.Length % 4) % 4, '=');

        var payloadJson = Encoding.UTF8.GetString(Convert.FromBase64String(payloadBase64));
        using var document = JsonDocument.Parse(payloadJson);
        var exp = document.RootElement.GetProperty("exp").GetInt64();
        return DateTimeOffset.FromUnixTimeSeconds(exp).UtcDateTime;
    }
}
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter JwtHelperTests`
Expected: PASS, 2/2.

- [ ] **Step 5: Write the failing tests for `GestionnaireSessionLocale`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GestionnaireSessionLocaleTests.cs`:
```csharp
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class GestionnaireSessionLocaleTests
{
    /// <summary>Même jeton de test que JwtHelperTests — payload {"exp": 1999999999}.</summary>
    private const string JetonDeTest = "en-tete.eyJleHAiOjE5OTk5OTk5OTl9.signature";

    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-sessionlocale-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task EnregistrerAsync_puis_ObtenirAsync_retourne_la_session_mise_en_cache()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var utilisateurId = Guid.NewGuid();
            var gestionnaire = new GestionnaireSessionLocale(contexte);

            await gestionnaire.EnregistrerAsync(JetonDeTest, etablissementId, utilisateurId, TestContext.Current.CancellationToken);

            var session = await gestionnaire.ObtenirAsync(TestContext.Current.CancellationToken);
            Assert.NotNull(session);
            Assert.Equal(JetonDeTest, session!.Jeton);
            Assert.Equal(etablissementId, session.EtablissementId);
            Assert.Equal(utilisateurId, session.UtilisateurId);
            Assert.Equal(new DateTime(2033, 5, 18, 3, 33, 19, DateTimeKind.Utc), session.DateExpiration);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task EnregistrerAsync_remplace_toute_session_precedente()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var gestionnaire = new GestionnaireSessionLocale(contexte);
            await gestionnaire.EnregistrerAsync(JetonDeTest, Guid.NewGuid(), Guid.NewGuid(), TestContext.Current.CancellationToken);

            var nouvelEtablissementId = Guid.NewGuid();
            var nouvelUtilisateurId = Guid.NewGuid();
            await gestionnaire.EnregistrerAsync(JetonDeTest, nouvelEtablissementId, nouvelUtilisateurId, TestContext.Current.CancellationToken);

            Assert.Equal(1, await contexte.SessionsAuthentificationLocale.CountAsync(TestContext.Current.CancellationToken));
            var session = await gestionnaire.ObtenirAsync(TestContext.Current.CancellationToken);
            Assert.Equal(nouvelEtablissementId, session!.EtablissementId);
            Assert.Equal(nouvelUtilisateurId, session.UtilisateurId);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirAsync_retourne_null_si_aucune_session_en_cache()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var session = await new GestionnaireSessionLocale(contexte).ObtenirAsync(TestContext.Current.CancellationToken);
            Assert.Null(session);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
```

- [ ] **Step 6: Run tests to verify they fail**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter GestionnaireSessionLocaleTests`
Expected: FAIL to compile — `SessionAuthentificationLocale`/`GestionnaireSessionLocale` n'existent pas, `GenieSoftLocalDbContext.SessionsAuthentificationLocale` non plus.

- [ ] **Step 7: Implement `SessionAuthentificationLocale`, la mise à jour de `GenieSoftLocalDbContext`, et `GestionnaireSessionLocale`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/SessionAuthentificationLocale.cs`:
```csharp
namespace GenieSoft.Client.Data;

/// <summary>
/// Cache local du dernier JWT obtenu par une connexion en ligne réussie —
/// une seule ligne par poste, remplacée à chaque nouvelle connexion en
/// ligne. N'hérite PAS d'EntiteBase : structure purement locale à ce poste,
/// jamais elle-même synchronisée (même raison d'être que ChangementSortant).
/// Permet à ServiceSynchronisationArrierePlan de continuer à synchroniser
/// après une perte de réseau, et sert de repère de validité pour un repli
/// vers ServiceAuthLocale (voir ConnexionViewModel).
/// </summary>
public sealed class SessionAuthentificationLocale
{
    public Guid Id { get; private set; }
    public string Jeton { get; private set; } = null!;
    public DateTime DateExpiration { get; private set; }
    public Guid EtablissementId { get; private set; }
    public Guid UtilisateurId { get; private set; }

    private SessionAuthentificationLocale()
    {
    }

    public SessionAuthentificationLocale(string jeton, DateTime dateExpiration, Guid etablissementId, Guid utilisateurId)
    {
        Id = Guid.NewGuid();
        Jeton = jeton;
        DateExpiration = dateExpiration;
        EtablissementId = etablissementId;
        UtilisateurId = utilisateurId;
    }
}
```

Create `src/GenieSoft.Client/GenieSoft.Client.Data/GestionnaireSessionLocale.cs`:
```csharp
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Lit/écrit l'unique ligne de cache de session dans SessionAuthentificationLocale.</summary>
public sealed class GestionnaireSessionLocale
{
    private readonly GenieSoftLocalDbContext _contexte;

    public GestionnaireSessionLocale(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public async Task EnregistrerAsync(string jeton, Guid etablissementId, Guid utilisateurId, CancellationToken ct)
    {
        var expiration = JwtHelper.ExtraireExpiration(jeton);
        var existantes = await _contexte.SessionsAuthentificationLocale.ToListAsync(ct);
        _contexte.SessionsAuthentificationLocale.RemoveRange(existantes);
        _contexte.SessionsAuthentificationLocale.Add(new SessionAuthentificationLocale(jeton, expiration, etablissementId, utilisateurId));
        await _contexte.SaveChangesAsync(ct);
    }

    public Task<SessionAuthentificationLocale?> ObtenirAsync(CancellationToken ct) =>
        _contexte.SessionsAuthentificationLocale.SingleOrDefaultAsync(ct);
}
```

In `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`, add a new `DbSet` property immediately after `ChangementsSortants` (line with `public DbSet<ChangementSortant> ChangementsSortants => Set<ChangementSortant>();`):
```csharp
    public DbSet<SessionAuthentificationLocale> SessionsAuthentificationLocale => Set<SessionAuthentificationLocale>();
```

And in `OnModelCreating`, add a new inline entity mapping immediately after the existing `modelBuilder.Entity<ChangementSortant>(builder => { ... });` block (same method, same pattern), before `base.OnModelCreating(modelBuilder);`:
```csharp
        modelBuilder.Entity<SessionAuthentificationLocale>(builder =>
        {
            builder.ToTable("session_authentification_locale");
            builder.HasKey(s => s.Id);
            builder.Property(s => s.Jeton).IsRequired();
            builder.Property(s => s.DateExpiration).IsRequired();
            builder.Property(s => s.EtablissementId).IsRequired();
            builder.Property(s => s.UtilisateurId).IsRequired();
        });
```

- [ ] **Step 8: Run tests to verify they pass**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter GestionnaireSessionLocaleTests`
Expected: PASS, 3/3.

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: all pass (no regression — `SessionAuthentificationLocale` doesn't inherit `EntiteBase`, so it's invisible to `OutboxSaveChangesInterceptor` and `EntitesSynchronisables`, exactly like `ChangementSortant`).

- [ ] **Step 9: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/SessionAuthentificationLocale.cs src/GenieSoft.Client/GenieSoft.Client.Data/JwtHelper.cs src/GenieSoft.Client/GenieSoft.Client.Data/GestionnaireSessionLocale.cs src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GestionnaireSessionLocaleTests.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/JwtHelperTests.cs
git commit -m "feat(client): cache local du JWT après une connexion en ligne réussie

Nouvelle table locale non synchronisée SessionAuthentificationLocale (une
seule ligne par poste, remplacée à chaque connexion en ligne), lue/écrite
via GestionnaireSessionLocale. JwtHelper décode uniquement le payload non
signé du jeton pour en extraire l'expiration — aucune vérification de
signature côté client, ce n'est pas son rôle."
```

---

### Task 2: Identifiant d'appareil persistant

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/GestionnaireAppareil.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GestionnaireAppareilTests.cs`

**Interfaces:**
- Produces: `GestionnaireAppareil.ObtenirOuGenererId(string dossier) : Guid` (statique). Consommé par la Tâche 5 (le service de synchronisation en tâche de fond).

**Contexte** : vérifié avant ce plan — ni `PousserChangementsHandler` ni `TirerChangementsHandler` ne valident cet identifiant contre une ligne `Appareil` existante côté serveur (voir la spec) : un GUID purement local, opaque pour le serveur, suffit pour ce lot. Aucun appel Api n'est nécessaire ici.

- [ ] **Step 1: Write the failing tests**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GestionnaireAppareilTests.cs`:
```csharp
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class GestionnaireAppareilTests
{
    private static string CreerDossierTemporaire()
    {
        var dossier = Path.Combine(Path.GetTempPath(), $"geniesoft-appareil-{Guid.NewGuid()}");
        Directory.CreateDirectory(dossier);
        return dossier;
    }

    [Fact]
    public void ObtenirOuGenererId_genere_un_nouvel_identifiant_si_aucun_fichier_n_existe()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            var id = GestionnaireAppareil.ObtenirOuGenererId(dossier);
            Assert.NotEqual(Guid.Empty, id);
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public void ObtenirOuGenererId_retourne_le_meme_identifiant_a_chaque_appel()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            var premierAppel = GestionnaireAppareil.ObtenirOuGenererId(dossier);
            var deuxiemeAppel = GestionnaireAppareil.ObtenirOuGenererId(dossier);

            Assert.Equal(premierAppel, deuxiemeAppel);
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public void ObtenirOuGenererId_regenere_un_identifiant_si_le_fichier_est_corrompu()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            File.WriteAllText(Path.Combine(dossier, "appareil-id.txt"), "pas-un-guid");

            var id = GestionnaireAppareil.ObtenirOuGenererId(dossier);

            Assert.NotEqual(Guid.Empty, id);
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter GestionnaireAppareilTests`
Expected: FAIL to compile — `GestionnaireAppareil` n'existe pas encore.

- [ ] **Step 3: Implement**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/GestionnaireAppareil.cs`:
```csharp
namespace GenieSoft.Client.Data;

/// <summary>
/// Génère un identifiant d'appareil (GUID) une seule fois par poste et le
/// persiste dans un fichier texte simple à côté de la base locale — aucune
/// création de ligne Appareil côté serveur n'est nécessaire ici : ni
/// PousserChangementsHandler ni TirerChangementsHandler ne valident cet
/// identifiant contre une ligne existante (vérifié avant ce lot).
/// </summary>
public static class GestionnaireAppareil
{
    private const string NomFichier = "appareil-id.txt";

    public static Guid ObtenirOuGenererId(string dossier)
    {
        var chemin = Path.Combine(dossier, NomFichier);

        if (File.Exists(chemin) && Guid.TryParse(File.ReadAllText(chemin).Trim(), out var idExistant))
        {
            return idExistant;
        }

        var nouvelId = Guid.NewGuid();
        File.WriteAllText(chemin, nouvelId.ToString());
        return nouvelId;
    }
}
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter GestionnaireAppareilTests`
Expected: PASS, 3/3.

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/GestionnaireAppareil.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GestionnaireAppareilTests.cs
git commit -m "feat(client): génère et persiste un identifiant d'appareil local

Un GUID généré une seule fois par poste, stocké dans un fichier texte —
purement local, aucune ligne Appareil correspondante n'est requise côté
serveur pour que le push/pull fonctionne (vérifié : ni
PousserChangementsHandler ni TirerChangementsHandler ne valident cet
identifiant)."
```

---

### Task 3: Exposer le nouveau curseur retourné par une synchronisation

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/MoteurSynchronisation.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Consumes: `TirerChangementsReponseDto.NouveauCurseur : long` (existant, `GenieSoft.Contracts.Synchronisation` — déjà renvoyé par l'Api, mais jusqu'ici jeté par `MoteurSynchronisation`).
- Produces: `ResultatSynchronisation` gagne un 4e champ `NouveauCurseur : long`. Consommé par la Tâche 5 (le service de synchronisation en tâche de fond doit savoir quel curseur passer au cycle suivant, pour ne pas re-tirer les mêmes changements à chaque appel).

**Contexte** : `MoteurSynchronisation.SynchroniserAsync` reçoit déjà `TirerChangementsReponseDto.NouveauCurseur` (voir la ligne `var reponsePull = await client.GetFromJsonAsync<TirerChangementsReponseDto>(...)`) mais ne le renvoie jamais à l'appelant — `ResultatSynchronisation` n'a que `EnvoyesAvecSucces`, `Recus`, `Conflits`. Sans ce curseur, un appelant qui synchronise plusieurs fois de suite (le cas d'usage de ce lot) ne peut pas savoir à partir d'où continuer, et re-tirerait tout depuis 0 à chaque cycle.

- [ ] **Step 1: Write the failing test**

In `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`, find the existing fact `Un_eleve_cree_hors_ligne_sur_un_appareil_arrive_sur_un_2e_appareil_apres_synchro` and add an assertion right after the existing `Assert.Equal(0, resultatA.Conflits);` line for `resultatA` (the FIRST such assertion pair in that test — the one following `var resultatA = await moteurA.SynchroniserAsync(...)`):
```csharp
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);
        Assert.True(resultatA.NouveauCurseur >= 0);
```
(la seule assertion ajoutée est `Assert.True(resultatA.NouveauCurseur >= 0);` — les deux lignes `Assert.Equal` existantes ne changent pas, seulement le contexte pour repérer où insérer.)

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Un_eleve_cree_hors_ligne_sur_un_appareil_arrive_sur_un_2e_appareil_apres_synchro`
Expected: FAIL to compile — `ResultatSynchronisation` n'a pas de propriété `NouveauCurseur`.

- [ ] **Step 3: Implement**

In `src/GenieSoft.Client/GenieSoft.Client.Data/MoteurSynchronisation.cs`, change:
```csharp
public sealed record ResultatSynchronisation(int EnvoyesAvecSucces, int Recus, int Conflits);
```
to:
```csharp
public sealed record ResultatSynchronisation(int EnvoyesAvecSucces, int Recus, int Conflits, long NouveauCurseur);
```

And change the final `return` statement:
```csharp
        return new ResultatSynchronisation(envoyesAvecSucces, reponsePull.Changements.Count, conflits);
```
to:
```csharp
        return new ResultatSynchronisation(envoyesAvecSucces, reponsePull.Changements.Count, conflits, reponsePull.NouveauCurseur);
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: all pass (this touches a shared record used by every existing bout-en-bout fact — a full run of this project, not just the filtered test, is the right check here).

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/MoteurSynchronisation.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "feat(client): expose le nouveau curseur renvoyé par une synchronisation

ResultatSynchronisation.NouveauCurseur (déjà reçu de l'Api via
TirerChangementsReponseDto, jusqu'ici jeté) permet à un appelant qui
synchronise plusieurs fois de suite de ne pas re-tirer les mêmes
changements à chaque cycle — nécessaire pour le service de synchronisation
en tâche de fond de la tâche suivante."
```

---

### Task 4: Repli de connexion locale et mise en cache du jeton

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceAuthentification.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceAuthLocale.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Auth/ConnexionViewModel.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Tests/ViewModels/Auth/ConnexionViewModelTests.cs`

**Interfaces:**
- Consumes: `GestionnaireSessionLocale` (Tâche 1), `IServiceAuthentification` (existant, deux implémentations : `ServiceAuthentification` en ligne, `ServiceAuthLocale` en repli).
- Produces: `ConnexionReseauIndisponibleException` (nouvelle, hérite de `ConnexionEchoueeException`) — distingue une indisponibilité réseau d'un rejet applicatif explicite. `GenieSoftLocalDbContext.OuvrirBaseParDefaut() : GenieSoftLocalDbContext` (nouvelle méthode statique, centralise l'ouverture de la base locale au chemin standard).

**Contexte** : `ConnexionEchoueeException` est aujourd'hui `sealed` — il faut retirer ce mot-clé pour permettre l'héritage. `ServiceAuthLocale` a déjà une méthode privée `CreerContexteLocal()` qui ouvre la base locale au chemin standard (`AppContext.BaseDirectory/geniesoft-local.db`) ; `ServiceAuthentification` a besoin exactement de la même chose pour mettre le jeton en cache après une connexion en ligne réussie. Plutôt que dupliquer cette logique, elle est centralisée sur `GenieSoftLocalDbContext` lui-même (`OuvrirBaseParDefaut()`), et `ServiceAuthLocale.CreerContexteLocal()` est mise à jour pour l'appeler.

- [ ] **Step 1: Write the failing tests for `ConnexionViewModel`**

Create `src/GenieSoft.Client/GenieSoft.Client.Tests/ViewModels/Auth/ConnexionViewModelTests.cs`:
```csharp
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Auth;
using Xunit;

namespace GenieSoft.Client.Tests.ViewModels.Auth;

public class ConnexionViewModelTests
{
    /// <summary>Double de test minimal d'IServiceAuthentification — succès ou
    /// échec configurable, sans jamais faire de vrai appel réseau.</summary>
    private sealed class ServiceAuthentificationDeTest : IServiceAuthentification
    {
        private readonly Exception? _exceptionALever;
        public int NombreAppels { get; private set; }

        public ServiceAuthentificationDeTest(Exception? exceptionALever = null) => _exceptionALever = exceptionALever;

        public Task SeConnecterAsync(string nomUtilisateur, string motDePasse, CancellationToken ct)
        {
            NombreAppels++;
            return _exceptionALever is not null ? Task.FromException(_exceptionALever) : Task.CompletedTask;
        }
    }

    private static ConnexionViewModel CreerViewModel(IServiceAuthentification enLigne, IServiceAuthentification repliLocal)
    {
        var vm = new ConnexionViewModel(enLigne, repliLocal);
        vm.Identifiant = "test.local";
        vm.MotDePasse = "MotDePasseSolide123!";
        return vm;
    }

    [Fact]
    public async Task SeConnecter_reussit_en_ligne_sans_tenter_le_repli_local()
    {
        var enLigne = new ServiceAuthentificationDeTest();
        var repliLocal = new ServiceAuthentificationDeTest();
        var vm = CreerViewModel(enLigne, repliLocal);
        var connexionReussieLevee = false;
        vm.ConnexionReussie += (_, _) => connexionReussieLevee = true;

        await vm.SeConnecterCommand.ExecuteAsync(null);

        Assert.True(connexionReussieLevee);
        Assert.Equal(1, enLigne.NombreAppels);
        Assert.Equal(0, repliLocal.NombreAppels);
        Assert.False(vm.ErreurVisible);
    }

    [Fact]
    public async Task SeConnecter_rejet_explicite_n_essaie_pas_le_repli_local()
    {
        var enLigne = new ServiceAuthentificationDeTest(new ConnexionEchoueeException("Identifiants invalides."));
        var repliLocal = new ServiceAuthentificationDeTest();
        var vm = CreerViewModel(enLigne, repliLocal);

        await vm.SeConnecterCommand.ExecuteAsync(null);

        Assert.Equal(0, repliLocal.NombreAppels);
        Assert.True(vm.ErreurVisible);
        Assert.Equal("Identifiants invalides.", vm.ErreurMessage);
    }

    [Fact]
    public async Task SeConnecter_indisponibilite_reseau_tente_le_repli_local_et_reussit()
    {
        var enLigne = new ServiceAuthentificationDeTest(new ConnexionReseauIndisponibleException("Impossible de joindre le serveur."));
        var repliLocal = new ServiceAuthentificationDeTest();
        var vm = CreerViewModel(enLigne, repliLocal);
        var connexionReussieLevee = false;
        vm.ConnexionReussie += (_, _) => connexionReussieLevee = true;

        await vm.SeConnecterCommand.ExecuteAsync(null);

        Assert.Equal(1, repliLocal.NombreAppels);
        Assert.True(connexionReussieLevee);
        Assert.False(vm.ErreurVisible);
    }

    [Fact]
    public async Task SeConnecter_indisponibilite_reseau_puis_echec_du_repli_local_affiche_une_erreur()
    {
        var enLigne = new ServiceAuthentificationDeTest(new ConnexionReseauIndisponibleException("Impossible de joindre le serveur."));
        var repliLocal = new ServiceAuthentificationDeTest(new ConnexionEchoueeException("Identifiants invalides."));
        var vm = CreerViewModel(enLigne, repliLocal);

        await vm.SeConnecterCommand.ExecuteAsync(null);

        Assert.Equal(1, repliLocal.NombreAppels);
        Assert.True(vm.ErreurVisible);
        Assert.Equal("Identifiants invalides.", vm.ErreurMessage);
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter ConnexionViewModelTests`
Expected: FAIL to compile — `ConnexionReseauIndisponibleException` n'existe pas, et `ConnexionViewModel(IServiceAuthentification, IServiceAuthentification)` non plus.

- [ ] **Step 3: Implement**

In `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceAuthentification.cs`, change:
```csharp
public sealed class ConnexionEchoueeException(string message) : Exception(message);
```
to:
```csharp
public class ConnexionEchoueeException(string message) : Exception(message);

/// <summary>Levée spécifiquement quand le serveur est injoignable (pas un
/// rejet applicatif) — permet à ConnexionViewModel de ne tenter le repli
/// local (ServiceAuthLocale) que dans ce cas précis, jamais sur un rejet
/// explicite d'identifiants.</summary>
public sealed class ConnexionReseauIndisponibleException(string message) : ConnexionEchoueeException(message);
```

In the same file, change the `catch (HttpRequestException)` block:
```csharp
        catch (HttpRequestException)
        {
            throw new ConnexionEchoueeException("Impossible de joindre le serveur. Vérifiez votre connexion.");
        }
```
to:
```csharp
        catch (HttpRequestException)
        {
            throw new ConnexionReseauIndisponibleException("Impossible de joindre le serveur. Vérifiez votre connexion.");
        }
```

And change the success path — from:
```csharp
        SessionUtilisateur.Ouvrir(resultat.Token, resultat.UtilisateurId, resultat.NomComplet, resultat.Permissions);
    }
}
```
to:
```csharp
        SessionUtilisateur.Ouvrir(resultat.Token, resultat.UtilisateurId, resultat.NomComplet, resultat.Permissions);

        // Best-effort : la connexion en ligne a déjà réussi (SessionUtilisateur
        // est déjà ouvert juste au-dessus) — un échec d'écriture du cache local
        // (disque plein, dossier en lecture seule…) ne doit jamais transformer
        // une connexion réussie en échec signalé à l'utilisateur. Sans ce
        // cache, la synchronisation en tâche de fond restera simplement
        // inactive jusqu'à la prochaine connexion en ligne réussie — dégradé,
        // pas bloquant.
        try
        {
            await using var contexteLocal = GenieSoft.Client.Data.GenieSoftLocalDbContext.OuvrirBaseParDefaut();
            await new GenieSoft.Client.Data.GestionnaireSessionLocale(contexteLocal)
                .EnregistrerAsync(resultat.Token, ConfigurationClient.Actuelle.EtablissementId, resultat.UtilisateurId, ct);
        }
        catch (Exception) when (ct.IsCancellationRequested is false)
        {
        }
    }
}
```
(noms pleinement qualifiés plutôt qu'un nouveau `using GenieSoft.Client.Data;` : ce fichier n'en a pas besoin ailleurs, et cela rend la dépendance visible localement à l'endroit précis où elle est utilisée — choix de style mineur, un simple `using` en tête de fichier est tout aussi correct si vous préférez.)

In `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`, add a new static method right after `CreerOptions`:
```csharp
    /// <summary>Ouvre (ou crée) la base locale au chemin standard de ce
    /// poste — utilisé par tout code qui a besoin d'un accès ponctuel à la
    /// base locale sans configuration particulière (ServiceAuthLocale,
    /// ServiceAuthentification pour la mise en cache du jeton).</summary>
    public static GenieSoftLocalDbContext OuvrirBaseParDefaut()
    {
        var chemin = Path.Combine(AppContext.BaseDirectory, "geniesoft-local.db");
        var contexte = new GenieSoftLocalDbContext(CreerOptions(chemin));
        contexte.Database.EnsureCreated();
        return contexte;
    }
```

In `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceAuthLocale.cs`, replace the existing private method:
```csharp
    private static GenieSoftLocalDbContext CreerContexteLocal()
    {
        var chemin = Path.Combine(AppContext.BaseDirectory, "geniesoft-local.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        contexte.Database.EnsureCreated();
        return contexte;
    }
```
with:
```csharp
    private static GenieSoftLocalDbContext CreerContexteLocal() => GenieSoftLocalDbContext.OuvrirBaseParDefaut();
```
(le `using System.IO;` de ce fichier devient inutilisé si rien d'autre ne s'en sert — vérifier et le retirer si c'est le cas, pour ne pas laisser un avertissement de compilation.)

In `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Auth/ConnexionViewModel.cs`, change:
```csharp
    private readonly IServiceAuthentification _serviceAuthentification;

    /// ... (doc comment existant, à conserver) ...
    public ConnexionViewModel() : this(new ServiceAuthentification())
    {
    }

    public ConnexionViewModel(IServiceAuthentification serviceAuthentification)
    {
        _serviceAuthentification = serviceAuthentification;
    }
```
to:
```csharp
    private readonly IServiceAuthentification _serviceAuthentification;
    private readonly IServiceAuthentification _serviceAuthLocaleDeRepli;

    /// <summary>
    /// Chemin par défaut : tente <see cref="ServiceAuthentification"/> (en
    /// ligne) en premier ; si le serveur est injoignable (pas un rejet
    /// explicite d'identifiants), se replie automatiquement sur
    /// <see cref="ServiceAuthLocale"/> — voir <see cref="SeConnecter"/>.
    /// </summary>
    public ConnexionViewModel() : this(new ServiceAuthentification(), new ServiceAuthLocale())
    {
    }

    public ConnexionViewModel(IServiceAuthentification serviceAuthentification, IServiceAuthentification serviceAuthLocaleDeRepli)
    {
        _serviceAuthentification = serviceAuthentification;
        _serviceAuthLocaleDeRepli = serviceAuthLocaleDeRepli;
    }
```
(remplacer aussi l'ancien commentaire XML au-dessus du constructeur par défaut — celui qui explique pourquoi `ServiceAuthLocale` n'était pas encore branché — par le nouveau commentaire ci-dessus, qui décrit le comportement réel maintenant qu'il l'est.)

And change the `SeConnecter` method body — from:
```csharp
        ConnexionEnCours = true;
        try
        {
            await _serviceAuthentification.SeConnecterAsync(Identifiant, MotDePasse, CancellationToken.None);
            ConnexionReussie?.Invoke(this, EventArgs.Empty);
        }
        catch (ConnexionEchoueeException ex)
        {
            ErreurTitre = TitreErreurParDefaut;
            ErreurMessage = ex.Message;
            ErreurVisible = true;
        }
        finally
        {
            ConnexionEnCours = false;
        }
```
to:
```csharp
        ConnexionEnCours = true;
        try
        {
            try
            {
                await _serviceAuthentification.SeConnecterAsync(Identifiant, MotDePasse, CancellationToken.None);
            }
            catch (ConnexionReseauIndisponibleException)
            {
                await _serviceAuthLocaleDeRepli.SeConnecterAsync(Identifiant, MotDePasse, CancellationToken.None);
            }

            ConnexionReussie?.Invoke(this, EventArgs.Empty);
        }
        catch (ConnexionEchoueeException ex)
        {
            ErreurTitre = TitreErreurParDefaut;
            ErreurMessage = ex.Message;
            ErreurVisible = true;
        }
        finally
        {
            ConnexionEnCours = false;
        }
```
(`ConnexionReseauIndisponibleException` hérite de `ConnexionEchoueeException` : si le repli local échoue à son tour, l'exception qu'il lève — un `ConnexionEchoueeException` ordinaire — remonte et est capturée par le `catch` extérieur, exactement comme un rejet direct.)

- [ ] **Step 4: Run tests to verify they pass**

Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter ConnexionViewModelTests`
Expected: PASS, 4/4.

- [ ] **Step 5: Run full regression on both affected projects**

Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: all pass.

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: all pass (touched `GenieSoftLocalDbContext.cs` — a new method only, no existing member changed, but a full run confirms nothing else broke).

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/ServiceAuthentification.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServiceAuthLocale.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/Auth/ConnexionViewModel.cs src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs src/GenieSoft.Client/GenieSoft.Client.Tests/ViewModels/Auth/ConnexionViewModelTests.cs
git commit -m "feat(client): repli sur l'authentification locale en cas d'indisponibilité réseau

ConnexionViewModel tente ServiceAuthentification (en ligne) en premier ;
seule une ConnexionReseauIndisponibleException (nouvelle, distincte d'un
rejet applicatif explicite) déclenche un repli sur ServiceAuthLocale. Une
connexion en ligne réussie met désormais son jeton en cache localement
(GestionnaireSessionLocale), pour que la synchronisation en tâche de fond
puisse continuer à fonctionner après une perte de réseau."
```

---

### Task 5: Service de synchronisation en tâche de fond

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceSynchronisationArrierePlan.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceSynchronisationArrierePlanTests.cs`

**Interfaces:**
- Consumes: `MoteurSynchronisation` (existant, `GenieSoft.Client.Data`), `GenieSoftLocalDbContext.OuvrirBaseParDefaut()` (Tâche 4), `GestionnaireSessionLocale.ObtenirAsync` (Tâche 1), `GestionnaireAppareil.ObtenirOuGenererId` (Tâche 2), `ConfigurationClient.Actuelle.ApiBaseUrl` (existant).
- Produces: `ServiceSynchronisationArrierePlan` avec `void Demarrer()` et `void Arreter()`. Consommé par `MainViewModel` (câblage sur `ConnexionReussie`).

**Contexte** : ce service possède son **propre** `GenieSoftLocalDbContext` à chaque cycle (jamais celui de l'UI) — c'est la décision de conception retenue dans la spec pour éviter toute collision sur `ApplicationDistanteEnCours` (un bool par `DbContext`, pas par entité) entre une écriture de l'UI et l'application d'un pull. SQLite gère nativement la concurrence entre connexions pointant vers le même fichier.

- [ ] **Step 1: Write the failing tests**

Create `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceSynchronisationArrierePlanTests.cs`:
```csharp
using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

public class ServiceSynchronisationArrierePlanTests
{
    /// <summary>Vérifie que Demarrer()/Arreter() ne lèvent aucune exception
    /// et peuvent s'enchaîner sans laisser de tâche en cours — le service
    /// doit pouvoir démarrer et s'arrêter proprement même si aucune session
    /// n'est en cache (pas de jeton, donc rien à synchroniser), ce qui est
    /// le cas par défaut dans un environnement de test qui n'a pas
    /// configuré ConfigurationClient.</summary>
    [Fact]
    public void Demarrer_puis_Arreter_ne_leve_aucune_exception()
    {
        var service = new ServiceSynchronisationArrierePlan(intervalle: TimeSpan.FromMilliseconds(50));

        service.Demarrer();
        service.Arreter();
    }

    [Fact]
    public void Arreter_est_sans_effet_si_Demarrer_n_a_jamais_ete_appele()
    {
        var service = new ServiceSynchronisationArrierePlan(intervalle: TimeSpan.FromMilliseconds(50));

        service.Arreter();
    }

    [Fact]
    public void Demarrer_est_reentrant_sans_dupliquer_le_cycle()
    {
        var service = new ServiceSynchronisationArrierePlan(intervalle: TimeSpan.FromMilliseconds(50));

        service.Demarrer();
        service.Demarrer();
        service.Arreter();
    }
}
```
(ces tests vérifient uniquement le cycle de vie — démarrage/arrêt propre, réentrance — pas le contenu d'un cycle de synchro réel : `GenieSoft.Client.Tests` ne référence pas `GenieSoft.Api`/Testcontainers, donc aucun vrai appel réseau n'est possible ici. Sans session en cache, un cycle de synchro échoue silencieusement — comportement attendu, voir l'implémentation.)

- [ ] **Step 2: Run tests to verify they fail**

Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter ServiceSynchronisationArrierePlanTests`
Expected: FAIL to compile — `ServiceSynchronisationArrierePlan` n'existe pas encore.

- [ ] **Step 3: Implement**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceSynchronisationArrierePlan.cs`:
```csharp
using System.Net.Http.Headers;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>
/// Lance un cycle de synchronisation immédiatement, puis un cycle par
/// intervalle tant que le service tourne. Chaque cycle ouvre son PROPRE
/// GenieSoftLocalDbContext (jamais celui de l'UI) pour ne jamais entrer en
/// collision avec ApplicationDistanteEnCours pendant qu'un ViewModel écrit
/// dans son propre contexte — les deux contextes pointent vers le même
/// fichier SQLite, dont le fournisseur gère nativement la concurrence
/// multi-connexions. Un cycle qui échoue (réseau indisponible, absence de
/// jeton en cache) ne fait jamais planter l'application : il est
/// simplement ignoré, le cycle suivant réessaiera.
/// </summary>
public sealed class ServiceSynchronisationArrierePlan
{
    private readonly TimeSpan _intervalle;
    private readonly Guid _appareilId;
    private CancellationTokenSource? _cts;
    private Task? _boucle;
    private long _curseurActuel;

    public ServiceSynchronisationArrierePlan(TimeSpan intervalle)
    {
        _intervalle = intervalle;
        _appareilId = GestionnaireAppareil.ObtenirOuGenererId(AppContext.BaseDirectory);
    }

    public void Demarrer()
    {
        if (_cts is not null)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        _boucle = ExecuterBoucleAsync(_cts.Token);
    }

    public void Arreter()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
        _boucle = null;
    }

    private async Task ExecuterBoucleAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            await ExecuterUnCycleAsync(ct);

            try
            {
                await Task.Delay(_intervalle, ct);
            }
            catch (TaskCanceledException)
            {
                return;
            }
        }
    }

    private async Task ExecuterUnCycleAsync(CancellationToken ct)
    {
        try
        {
            await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
            var session = await new GestionnaireSessionLocale(contexte).ObtenirAsync(ct);

            if (session is null || session.DateExpiration <= DateTime.UtcNow)
            {
                return;
            }

            using var client = new HttpClient { BaseAddress = new Uri(ConfigurationClient.Actuelle.ApiBaseUrl) };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Jeton);

            var moteur = new MoteurSynchronisation(contexte);
            var resultat = await moteur.SynchroniserAsync(_appareilId, client, _curseurActuel, ct);
            _curseurActuel = resultat.NouveauCurseur;
        }
        catch (Exception) when (ct.IsCancellationRequested is false)
        {
            // Un cycle qui échoue (réseau, serveur indisponible, jeton
            // expiré entre l'instant de la lecture et l'appel) ne doit
            // jamais faire planter l'application — le prochain cycle
            // réessaiera. Voir la doc de classe.
        }
    }
}
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter ServiceSynchronisationArrierePlanTests`
Expected: PASS, 3/3.

- [ ] **Step 5: Wire it into `MainViewModel`**

Read `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs` in full first to confirm the exact current surroundings, then add a field and update `SurConnexionReussie`. Change:
```csharp
    private void SurConnexionReussie(object? sender, EventArgs e)
    {
        EcranSelectionne = _ecranParCleNav["tableau-de-bord"];
    }
```
to:
```csharp
    private readonly ServiceSynchronisationArrierePlan _synchronisationArrierePlan = new(intervalle: TimeSpan.FromMinutes(5));

    private void SurConnexionReussie(object? sender, EventArgs e)
    {
        _synchronisationArrierePlan.Demarrer();
        EcranSelectionne = _ecranParCleNav["tableau-de-bord"];
    }
```
Verified: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs` does NOT currently have `using GenieSoft.Client.Services;` in its using list (it references `ConnexionViewModel` via `GenieSoft.Client.ViewModels.Auth`, a different namespace). Add this line to the file's existing `using` block, in alphabetical order among the other `using GenieSoft.Client...` lines (immediately before `using GenieSoft.Client.ViewModels.Auth;`):
```csharp
using GenieSoft.Client.Services;
```

Le champ est déclaré directement dans la classe (pas dans le constructeur) : un seul `ServiceSynchronisationArrierePlan` par instance de `MainViewModel`, démarré à la première connexion réussie, jamais recréé. Aucun point d'arrêt explicite n'est nécessaire dans ce lot (la fermeture du processus de l'application arrête naturellement toute tâche en cours) — un arrêt propre à la fermeture de fenêtre est une amélioration future, pas un prérequis de correction pour ce lot.

- [ ] **Step 6: Run full regression on the affected project**

Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: all pass.

- [ ] **Step 7: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/ServiceSynchronisationArrierePlan.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceSynchronisationArrierePlanTests.cs
git commit -m "feat(client): synchronisation en tâche de fond au démarrage puis périodique

ServiceSynchronisationArrierePlan lance un cycle immédiatement après une
connexion réussie (démarré depuis MainViewModel.SurConnexionReussie), puis
un cycle toutes les 5 minutes tant que l'app tourne. Chaque cycle ouvre son
propre GenieSoftLocalDbContext, jamais celui de l'UI, pour éviter toute
collision sur ApplicationDistanteEnCours. Un cycle qui échoue (réseau,
absence de jeton en cache valide) est silencieusement ignoré — le suivant
réessaiera."
```

---

### Task 6: Câbler le domaine Élèves (Liste + Nouveau) sur le local

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalEleveRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalStatutEleveRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceElevesLocal.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceStatutsElevesLocal.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesListeViewModel.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesNouveauViewModel.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalEleveRepositoryTests.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalStatutEleveRepositoryTests.cs`

**Interfaces:**
- Consumes: `GenieSoft.Domain.Interfaces.IEleveRepository`/`IStatutEleveRepository` (existants), `GenieSoft.Domain.Entities.Eleve`/`StatutEleve` (existants), `GenieSoft.Client.Services.IEleveRepository`/`IStatutEleveRepository`/`EleveApiDto`/`CreerEleveApiRequest`/`StatutEleveApiDto` (existants, contrat DTO).
- Produces: `ServiceElevesLocal : GenieSoft.Client.Services.IEleveRepository`, `ServiceStatutsElevesLocal : GenieSoft.Client.Services.IStatutEleveRepository`. Consommé par la Tâche 7 (preuve bout-en-bout) et par le câblage des ViewModels ci-dessous.

**Contexte sur `StatutEleve`** : entité hybride (`IEntiteHybrideEtablissement`, voir lot 1 du sous-projet 2) — `IStatutEleveRepository.ObtenirTousAsync` prend un `Guid? etablissementId` **nullable**. Vérifié dans `EfStatutEleveRepository.cs` (`src/GenieSoft.Infrastructure/Persistence/Repositories/`) : appeler `ObtenirTousAsync(etablissementId, ct)` avec l'établissement courant retourne déjà à la fois les lignes système (`EtablissementId == null`) et celles de cet établissement en un seul filtre (`s.EtablissementId == null || s.EtablissementId == etablissementId`) — `LocalStatutEleveRepository` doit reproduire exactement ce même filtre (donné intégralement au Step 7 ci-dessous).

- [ ] **Step 1: Write the failing tests for `LocalEleveRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalEleveRepositoryTests.cs`:
```csharp
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalEleveRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localeleve-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirTousAsync_retourne_l_eleve_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalEleveRepository(contexte);
            var eleve = new Eleve(etablissementId, "NE-TEST-0001", "Aminata", "Souleymane", new DateTime(2012, 3, 12), Guid.NewGuid());

            repository.Ajouter(eleve);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var eleves = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(eleves);
            Assert.Equal("Aminata", eleves[0].Prenom);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirTousAsync_ne_retourne_pas_les_eleves_d_un_autre_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalEleveRepository(contexte);
            repository.Ajouter(new Eleve(Guid.NewGuid(), "NE-TEST-0002", "Autre", "Élève", new DateTime(2011, 1, 1), Guid.NewGuid()));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var eleves = await repository.ObtenirTousAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);
            Assert.Empty(eleves);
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
            var repository = new LocalEleveRepository(contexte);
            var eleve = await repository.ObtenirParIdAsync(Guid.NewGuid(), Guid.NewGuid(), TestContext.Current.CancellationToken);
            Assert.Null(eleve);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalEleveRepositoryTests`
Expected: FAIL to compile — `LocalEleveRepository` n'existe pas encore.

- [ ] **Step 3: Implement `LocalEleveRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalEleveRepository.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfEleveRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalEleveRepository : IEleveRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalEleveRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Eleve?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Eleves.SingleOrDefaultAsync(e => e.Id == id && e.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Eleve>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Eleves.Where(e => e.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Eleve eleve) => _contexte.Eleves.Add(eleve);
}
```

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalEleveRepositoryTests`
Expected: PASS, 3/3.

- [ ] **Step 5: Write the failing tests for `LocalStatutEleveRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalStatutEleveRepositoryTests.cs`:
```csharp
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalStatutEleveRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localstatuteleve-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_les_statuts_systeme_et_ceux_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalStatutEleveRepository(contexte);
            repository.Ajouter(new StatutEleve("ACTIF-TEST", "Actif", systeme: true, etablissementId: null));
            repository.Ajouter(new StatutEleve("PERSO-TEST", "Personnalisé", systeme: false, etablissementId));
            repository.Ajouter(new StatutEleve("AUTRE-TEST", "D'un autre établissement", systeme: false, Guid.NewGuid()));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var statuts = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            Assert.Equal(2, statuts.Count(s => s.Code is "ACTIF-TEST" or "PERSO-TEST"));
            Assert.DoesNotContain(statuts, s => s.Code == "AUTRE-TEST");
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
```

- [ ] **Step 6: Run test to verify it fails**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalStatutEleveRepositoryTests`
Expected: FAIL to compile — `LocalStatutEleveRepository` n'existe pas encore.

- [ ] **Step 7: Implement `LocalStatutEleveRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalStatutEleveRepository.cs` — mirror of `src/GenieSoft.Infrastructure/Persistence/Repositories/EfStatutEleveRepository.cs`, verified line by line, exact same filter (`s.EtablissementId == null || s.EtablissementId == etablissementId` — a null `EtablissementId` is a système row, visible from every establishment):
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfStatutEleveRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalStatutEleveRepository : IStatutEleveRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalStatutEleveRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<StatutEleve?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.StatutsEleves.SingleOrDefaultAsync(s => s.Id == id, ct);

    public async Task<IReadOnlyList<StatutEleve>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.StatutsEleves.Where(s => s.EtablissementId == null || s.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(StatutEleve statutEleve) => _contexte.StatutsEleves.Add(statutEleve);
}
```

- [ ] **Step 8: Run test to verify it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalStatutEleveRepositoryTests`
Expected: PASS, 1/1.

- [ ] **Step 9: Implement `ServiceElevesLocal` and `ServiceStatutsElevesLocal`**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceElevesLocal.cs`:
```csharp
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Client.Services;

/// <summary>
/// Implémentation locale (SQLite) d'IEleveRepository, en remplacement de
/// ServiceEleves (HTTP) — même patron que ServiceAuthLocale : compose un
/// repository local sur GenieSoftLocalDbContext et adapte les entités du
/// domaine vers les DTO attendus par ce contrat.
/// </summary>
public sealed class ServiceElevesLocal : IEleveRepository
{
    public async Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEleveRepository(contexte);
        var eleves = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return eleves
            .Select(e => new EleveApiDto(e.Id, e.NumeroMatricule, e.Prenom, e.Nom, e.StatutEleveId, e.Actif))
            .ToList();
    }

    public async Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEleveRepository(contexte);
        var eleve = new Eleve(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.NumeroMatricule, requete.Prenom, requete.Nom,
            requete.DateNaissance, requete.StatutEleveId, requete.Sexe);

        repository.Ajouter(eleve);
        await contexte.SaveChangesAsync(ct);

        return eleve.Id;
    }
}
```

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceStatutsElevesLocal.cs`:
```csharp
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IStatutEleveRepository, en remplacement de ServiceStatutsEleves (HTTP).</summary>
public sealed class ServiceStatutsElevesLocal : IStatutEleveRepository
{
    public async Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalStatutEleveRepository(contexte);
        var statuts = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return statuts
            .Select(s => new StatutEleveApiDto(s.Id, s.Code, s.Libelle, s.Systeme))
            .ToList();
    }
}
```

- [ ] **Step 10: Wire the default constructors**

In `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesListeViewModel.cs`, change:
```csharp
    public ElevesListeViewModel() : this(new ServiceEleves())
    {
    }
```
to:
```csharp
    public ElevesListeViewModel() : this(new ServiceElevesLocal())
    {
    }
```

In `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesNouveauViewModel.cs`, change:
```csharp
    public ElevesNouveauViewModel() : this(new ServiceEleves(), new ServiceStatutsEleves())
    {
    }
```
to:
```csharp
    public ElevesNouveauViewModel() : this(new ServiceElevesLocal(), new ServiceStatutsElevesLocal())
    {
    }
```

- [ ] **Step 11: Run full regression on both affected projects**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: all pass.

Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: all pass.

- [ ] **Step 12: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/LocalEleveRepository.cs src/GenieSoft.Client/GenieSoft.Client.Data/LocalStatutEleveRepository.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServiceElevesLocal.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServiceStatutsElevesLocal.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesListeViewModel.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesNouveauViewModel.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalEleveRepositoryTests.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalStatutEleveRepositoryTests.cs
git commit -m "feat(client): câble ElevesListeViewModel/ElevesNouveauViewModel sur le local

ServiceElevesLocal/ServiceStatutsElevesLocal implémentent les mêmes
interfaces Client.Services que leurs équivalents HTTP (ServiceEleves,
ServiceStatutsEleves), en composant LocalEleveRepository/
LocalStatutEleveRepository sur GenieSoftLocalDbContext — patron déjà
validé par ServiceAuthLocale. Les constructeurs par défaut des deux
ViewModels basculent sur ces implémentations locales ; le chemin HTTP
devient du code mort pour ce domaine, pas supprimé. ElevesFicheViewModel
reste hors périmètre (voir la spec)."
```

---

### Task 7: Preuve bout-en-bout — le domaine Élèves fonctionne offline-first

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Consumes: `LocalEleveRepository` (Tâche 6), `MoteurSynchronisation.SynchroniserAsync` (existant), `ObtenirClientAuthentifieAsync`/`CreerBaseLocale` (existants, helpers du fichier).

- [ ] **Step 1: Write the failing test**

Add to `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`, inside the `SynchronisationBoutEnBoutTests` class, after the last existing fact (`Un_appareil_cree_hors_ligne_arrive_sur_un_2e_appareil_apres_synchro`), before the closing brace of the class:
```csharp

    [Fact]
    public async Task Un_eleve_cree_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatut = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"ACTIF-{suffixe}", "Actif"), TestContext.Current.CancellationToken);
        reponseStatut.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatut.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryA = new LocalEleveRepository(contexteA);
        var eleve = new GenieSoft.Domain.Entities.Eleve(etablissementId, $"NE-{suffixe}", "Test", "OfflineFirst", new DateTime(2012, 1, 1), statutEleveId);
        var eleveIdCreeParA = eleve.Id;
        repositoryA.Ajouter(eleve);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalEleveRepository(contexteB);
        var elevesRecusParB = await repositoryB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var eleveRecu = Assert.Single(elevesRecusParB);
        Assert.Equal(eleveIdCreeParA, eleveRecu.Id);
        Assert.Equal("Test", eleveRecu.Prenom);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }
```
(cette preuve diffère de `Un_eleve_cree_hors_ligne_sur_un_appareil_arrive_sur_un_2e_appareil_apres_synchro`, déjà existante, en ce qu'elle passe explicitement par `LocalEleveRepository` — la classe que `ServiceElevesLocal` compose en interne — plutôt que par `contexteA.Eleves.Add(...)` directement, pour prouver que c'est bien CE chemin, celui réellement emprunté par l'écran, qui fonctionne de bout en bout.)

- [ ] **Step 2: Run test to verify it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Un_eleve_cree_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository`
Expected: PASS immédiatement — cette tâche n'ajoute aucun nouveau code de production, elle prouve la capacité déjà construite par les tâches précédentes. Si elle échoue, c'est un vrai écart à diagnostiquer, pas quelque chose à forcer au vert.

- [ ] **Step 3: Full regression run — every test project touched by this whole plan**

Run separately (jamais plusieurs chemins dans la même invocation) :
`dotnet test tests/GenieSoft.Domain.Tests`
`dotnet test tests/GenieSoft.Application.Tests`
`dotnet test tests/GenieSoft.Infrastructure.Tests`
`dotnet test tests/GenieSoft.Api.Tests`
`dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
`~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: all pass — ceci clôture le lot 3a, un balayage complet de toutes les suites touchées est donc justifié.

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "test(client): prouve que le domaine Élèves fonctionne offline-first de bout en bout

Un élève créé via LocalEleveRepository (le chemin réellement emprunté par
ElevesNouveauViewModel une fois câblé sur ServiceElevesLocal) se
synchronise et reste lisible par ce même repository sur un second
appareil — clôture le lot 3a (fondation) du sous-projet 3."
```

---

## Après ce plan

Mettre à jour `docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md` pour marquer le lot 3a terminé, **avant** de dispatcher la revue finale de branche (patron des lots 4-6 du sous-projet 2, à reconduire). Mettre aussi à jour `COLLABORATEUR-DEMARRAGE.md` : la zone de travail active passe du sous-projet 2 (généralisation du registre, terminé) au sous-projet 3, et la section 4 (écrans que le collaborateur peut prendre en charge) doit être révisée — ce lot rend obsolète l'ancienne recommandation "câble n'importe quel écran non câblé en HTTP direct", puisque HTTP direct est maintenant un chemin voué à être remplacé lot après lot par ce sous-projet.

Le lot 3b (recâbler les 6 autres domaines déjà en HTTP : Classes, Enseignants, Matières, Présences, Tableau de bord, Utilisateurs, Inscriptions) réutilise tout le mécanisme posé ici sans nouvelle conception — chaque domaine n'aura besoin que de son propre repository local, son propre `Service*Local`, et sa propre preuve bout-en-bout, suivant exactement le patron de la Tâche 6 et de la Tâche 7 de ce plan.
