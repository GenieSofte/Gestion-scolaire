# Lot 3b (recâbler les domaines HTTP restants) — Plan d'implémentation

> **Pour les exécutants agentiques :** SOUS-SKILL REQUIS : utiliser superpowers:subagent-driven-development (recommandé) ou superpowers:executing-plans pour exécuter ce plan tâche par tâche. Les étapes utilisent la syntaxe case à cocher (`- [ ]`) pour le suivi.

**Objectif :** Recâbler sur des repositories locaux (SQLite) les 7 domaines du client encore en HTTP direct — Matières, Utilisateurs, Enseignants, Classes, Inscriptions, Présences, Tableau de bord — plus 4 entités de référence hors de ces 7 domaines dont ils dépendent (StatutEnseignant, NiveauClasse, AnneeScolaire, SyntheseFinanciereEleve), en réutilisant intégralement le patron déjà posé et prouvé au lot 3a (Élèves).

**Architecture :** Pour chaque entité, un `Local<Entité>Repository` (`GenieSoft.Client.Data`) implémentant `GenieSoft.Domain.Interfaces.I<Entité>Repository` (mirroir exact de l'`Ef<Entité>Repository` serveur), composé par un `Service<Entité>Local` (`GenieSoft.Client/Services/`) implémentant la même interface `GenieSoft.Client.Services.I<Entité>Repository` que la version HTTP déjà utilisée par les ViewModels — remplacement direct du constructeur par défaut, aucune nouvelle abstraction, aucun conteneur de DI. Ordre des tâches dicté par les dépendances réelles entre écrans (ex. `ClassesNouveauViewModel` dépend d'`IEnseignantRepository`, donc Enseignants doit être fait avant Classes).

**Tech Stack :** .NET 8 (`GenieSoft.Client.Data`, `.Data.Tests`, bare `dotnet`) / .NET 10 (`GenieSoft.Client`, `.Tests`, `~/.dotnet/dotnet`), EF Core + SQLite côté client, xUnit.

**Spec :** `docs/superpowers/specs/2026-09-19-branchement-viewmodels-repositories-locaux-design.md` (section 4, "Découpage en lots" — lot 3b).

## Global Constraints

- **Nommage français partout** (classes, méthodes, tests) — cohérent avec l'existant.
- **TDD** : test en échec d'abord, puis implémentation minimale.
- **Un commit par tâche.**
- **Aucun conteneur d'injection de dépendances** — chaque constructeur par défaut de ViewModel compose directement ses dépendances concrètes (`new ServiceXxxLocal()`).
- **Écrans "Fiche" hors périmètre** (Élèves, Classes, Enseignants, Matières, Utilisateurs) — ne jamais y toucher, dans aucune tâche.
- **Contrat d'exceptions** : chaque ViewModel touché doit, en plus de son `catch (AppelApiEchoueException ex)` existant (laissé intact, le chemin HTTP devient du code mort mais doit continuer à compiler), ajouter un `catch (GenieSoft.Domain.Exceptions.DomainException ex)` sur chaque site qui appelle désormais un service local, avec la même affectation de message que le catch existant. C'est une leçon du lot 3a (revue finale) : le chemin local lève des exceptions différentes du chemin HTTP, et un catch qui ne les attrape pas laisse une exception non gérée remonter jusqu'à l'UI. Pour `UtilisateursNouveauViewModel` uniquement, ajouter en plus un `catch (Microsoft.EntityFrameworkCore.DbUpdateException)` (nom d'utilisateur dupliqué, contrainte unique SQLite) — voir Tâche 2 pour le message exact. Aucune autre entité de ce lot ne porte de contrainte unique déclenchable depuis l'UI.
- **`GenieSoftLocalDbContext` a déjà tous les `DbSet<T>` nécessaires** (`Classes`, `Enseignants`, `Matieres`, `NiveauxClasses`, `AnneesScolaires`, `StatutsEnseignants`, `Inscriptions`, `Presences`, `SynthesesFinancieresEleve`, `Utilisateurs`) et toutes les entités concernées sont déjà dans `EntitesSynchronisables` — aucune modification EF Core ni migration nécessaire dans ce lot, uniquement de nouvelles classes repository/service.
- **Bootstrap de test** (`ObtenirClientAuthentifieAsync` dans `SynchronisationBoutEnBoutTests.cs`) attribue le rôle système `ADMINISTRATEUR`, qui porte déjà toutes les permissions nécessaires (`niveau_classe.creer`, `annee_scolaire.creer`, `statut_enseignant.creer`, `classe.creer`, `enseignant.creer`, `matiere.creer`, `inscription.creer`, `presence.creer`, `utilisateur.creer`, `eleve.creer`, `statut_eleve.creer`) — déjà vérifié par les tests existants qui appellent plusieurs de ces endpoints avec succès. Aucune configuration de permission supplémentaire n'est nécessaire dans ce lot.
- **Requêtes API de seed, noms exacts vérifiés dans les contrôleurs** (namespace `GenieSoft.Api.Controllers`, à utiliser tel quel dans les tests) :
  - `POST api/niveaux-classes` → `CreerNiveauClasseRequeteApi(string Nom, Cycle Cycle)`
  - `POST api/annees-scolaires` → `CreerAnneeScolaireRequeteApi(string Libelle, DateTime DateDebut, DateTime DateFin)`
  - `POST api/statuts-enseignants` → `CreerStatutEnseignantRequeteApi(string Code, string Libelle)`
  - `POST api/classes` → `CreerClasseRequeteApi(string Nom, Guid NiveauClasseId, Guid AnneeScolaireId, Cycle Cycle, TypeEnseignement TypeEnseignement, Guid? FiliereId, int? Capacite)`
  - `POST api/eleves` → `CreerEleveRequeteApi(string NumeroMatricule, string Prenom, string Nom, DateTime DateNaissance, Guid StatutEleveId, string? Sexe)`
  - `POST api/statuts-eleves` → `CreerStatutEleveRequeteApi(string Code, string Libelle)` (déjà utilisée par le test existant du lot 3a)
  - `Cycle` et `TypeEnseignement` sont `GenieSoft.Domain.Enums.Cycle`/`TypeEnseignement`.
- **Conversion d'énumérations (Classes, Inscriptions, Présences, Tableau de bord)** : les DTO `Client.Services` (`CycleApi`, `TypeEnseignementApi`, `TypeInscriptionApi`, `StatutInscriptionApi`, `StatutPresenceApi`, `StatutJustificationApi`, `StatutPaiementEleveApi`) sont **délibérément déclarées dans le même ordre** que leurs équivalents `GenieSoft.Domain.Enums` — documenté explicitement en commentaire XML sur `CycleApi`/`TypeEnseignementApi`/`StatutPresenceApi`/`StatutJustificationApi`/`StatutPaiementEleveApi` ("L'ordre DOIT rester identique à..."), et vérifié par simple lecture des valeurs pour `TypeInscriptionApi`/`StatutInscriptionApi` (mêmes noms, même ordre, bien que sans commentaire explicite). **Un simple cast C# (`(CycleApi)entite.Cycle`, `(Cycle)dto.Cycle`, etc.) est donc correct et suffisant** dans chaque `Service*Local` — jamais de `switch`/mapping explicite nécessaire. Ce point était une inconnue au moment d'écrire ce plan, vérifiée directement dans le code avant de le finaliser.
- **Défaut d'environnement préexistant, sans rapport avec ce lot** : `PerformanceListeTests.LaPremiereMiseEnPageDeCinqCentsLignesEstRapide` (`GenieSoft.Client.Tests`) échoue de façon intermittente (seuil de rendu 500 ms) — à ignorer explicitement dans chaque tâche, ne jamais le confondre avec une régression.
- **Frontière de test entre projets** (héritée du lot 3a) : aucune nouvelle infrastructure de test transverse `GenieSoft.Client.Data.Tests`/`GenieSoft.Client.Tests` — les nouveaux `Service*Local` de `GenieSoft.Client/Services/` restent sans test unitaire dédié (convention déjà établie, cohérente avec `ServiceElevesLocal`), seuls les `Local*Repository` (`GenieSoft.Client.Data`) et les preuves bout-en-bout sont testés.

---

### Tâche 1 : Câbler Matières (Liste + Nouveau) sur le local

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalMatiereRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceMatieresLocal.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Matieres/MatieresListeViewModel.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Matieres/MatieresNouveauViewModel.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalMatiereRepositoryTests.cs`
- Modify (ajout d'une preuve bout-en-bout) : `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Consomme : `GenieSoft.Domain.Interfaces.IMatiereRepository` (existant), `GenieSoft.Domain.Entities.Matiere` (existant), `GenieSoft.Client.Services.IMatiereRepository`/`MatiereApiDto`/`CreerMatiereApiRequest` (existants).
- Produit : `ServiceMatieresLocal : IMatiereRepository` (Client.Services). Consommé par les Tâches 4 (`EnseignantsNouveauViewModel` dépend d'`IMatiereRepository`).

**Contexte** : Matières est le domaine le plus simple des 7 — une seule dépendance, aucune donnée de référence externe, aucun filtre hybride.

- [ ] **Step 1: Write the failing test for `LocalMatiereRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalMatiereRepositoryTests.cs`:
```csharp
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalMatiereRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localmatiere-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirToutesAsync_retourne_la_matiere_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalMatiereRepository(contexte);
            var matiere = new Matiere(etablissementId, "Mathématiques", "MATH");

            repository.Ajouter(matiere);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var matieres = await repository.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(matieres);
            Assert.Equal("Mathématiques", matieres[0].Nom);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirToutesAsync_ne_retourne_pas_les_matieres_d_un_autre_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalMatiereRepository(contexte);
            repository.Ajouter(new Matiere(Guid.NewGuid(), "Physique", "PHYS"));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var matieres = await repository.ObtenirToutesAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);
            Assert.Empty(matieres);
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
            var repository = new LocalMatiereRepository(contexte);
            var matiere = await repository.ObtenirParIdAsync(Guid.NewGuid(), Guid.NewGuid(), TestContext.Current.CancellationToken);
            Assert.Null(matiere);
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

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalMatiereRepositoryTests`
Expected: FAIL to compile — `LocalMatiereRepository` n'existe pas encore.

- [ ] **Step 3: Implement `LocalMatiereRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalMatiereRepository.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfMatiereRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalMatiereRepository : IMatiereRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalMatiereRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Matiere?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Matieres.SingleOrDefaultAsync(m => m.Id == id && m.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Matiere>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Matieres.Where(m => m.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Matiere matiere) => _contexte.Matieres.Add(matiere);
}
```

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalMatiereRepositoryTests`
Expected: PASS, 3/3.

- [ ] **Step 5: Implement `ServiceMatieresLocal`**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceMatieresLocal.cs`:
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

/// <summary>Implémentation locale (SQLite) d'IMatiereRepository, en remplacement de ServiceMatieres (HTTP).</summary>
public sealed class ServiceMatieresLocal : IMatiereRepository
{
    public async Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalMatiereRepository(contexte);
        var matieres = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return matieres.Select(m => new MatiereApiDto(m.Id, m.Nom, m.Code)).ToList();
    }

    public async Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalMatiereRepository(contexte);
        var matiere = new Matiere(ConfigurationClient.Actuelle.EtablissementId, requete.Nom, requete.Code);

        repository.Ajouter(matiere);
        await contexte.SaveChangesAsync(ct);

        return matiere.Id;
    }
}
```
(`GenieSoft.Client.csproj` n'a pas `ImplicitUsings` — les `using System*` explicites ci-dessus sont nécessaires, patron déjà rencontré et corrigé deux fois au lot 3a.)

- [ ] **Step 6: Wire the default constructors**

In `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Matieres/MatieresListeViewModel.cs`, change:
```csharp
    public MatieresListeViewModel() : this(new ServiceMatieres())
```
to:
```csharp
    public MatieresListeViewModel() : this(new ServiceMatieresLocal())
```
Add `catch (DomainException ex)` (message: `ex.Message`, même variable locale d'erreur que le catch `AppelApiEchoueException` déjà présent) juste après le catch existant dans la méthode de chargement. Ajouter `using GenieSoft.Domain.Exceptions;` dans le fichier si absent.

In `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Matieres/MatieresNouveauViewModel.cs`, change:
```csharp
    public MatieresNouveauViewModel() : this(new ServiceMatieres())
```
to:
```csharp
    public MatieresNouveauViewModel() : this(new ServiceMatieresLocal())
```
Même ajout de `catch (DomainException ex)` après le catch `AppelApiEchoueException` de la méthode de création, même `using` si absent.

- [ ] **Step 7: Run full regression on both affected projects**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: all pass (à l'exception du défaut connu `PerformanceListeTests`).

- [ ] **Step 8: Add the end-to-end proof**

Append to `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`, à l'intérieur de la classe, après le dernier test existant :
```csharp

    [Fact]
    public async Task Une_matiere_creee_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryA = new LocalMatiereRepository(contexteA);
        var matiere = new GenieSoft.Domain.Entities.Matiere(etablissementId, $"Histoire-{suffixe}", $"HIST-{suffixe}");
        var matiereIdCreeParA = matiere.Id;
        repositoryA.Ajouter(matiere);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalMatiereRepository(contexteB);
        var matieresRecuesParB = await repositoryB.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
        var matiereRecue = Assert.Single(matieresRecuesParB);
        Assert.Equal(matiereIdCreeParA, matiereRecue.Id);
        Assert.Equal($"Histoire-{suffixe}", matiereRecue.Nom);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }
```
Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Une_matiere_creee_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository`
Expected: PASS.

- [ ] **Step 9: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/LocalMatiereRepository.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServiceMatieresLocal.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/Matieres/MatieresListeViewModel.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/Matieres/MatieresNouveauViewModel.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalMatiereRepositoryTests.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "feat(client): câble Matières (Liste + Nouveau) sur le local"
```

---

### Tâche 2 : Câbler Utilisateurs (Liste + Nouveau) sur le local

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceUtilisateursLocal.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Utilisateurs/UtilisateursListeViewModel.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Utilisateurs/UtilisateursNouveauViewModel.cs`
- Modify (ajout d'une preuve bout-en-bout) : `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Consomme : `GenieSoft.Client.Data.LocalUtilisateurRepository` (**déjà existant**, construit à l'étape 5 pour l'authentification locale — implémente déjà `GenieSoft.Domain.Interfaces.IUtilisateurRepository` en entier, ne pas le recréer), `GenieSoft.Client.Data.LocalPasswordHasher` (déjà existant), `GenieSoft.Client.Services.IUtilisateurRepository`/`UtilisateurApiDto`/`CreerUtilisateurApiRequest` (existants).
- Produit : `ServiceUtilisateursLocal : IUtilisateurRepository` (Client.Services).

**Contexte** : `LocalUtilisateurRepository.cs` existe déjà et est un miroir complet d'`EfUtilisateurRepository`, y compris `ObtenirParNomUtilisateurAsync` (nécessaire pour le contrôle d'unicité, exactement comme `CreerUtilisateurHandler` côté serveur). Seul `ServiceUtilisateursLocal` est nouveau. Le bloc "Rôles et accès" d'`UtilisateursNouveauViewModel` (10 cases à cocher) est purement visuel et n'est **jamais** envoyé à l'Api aujourd'hui (`Creer()` ne construit que `CreerUtilisateurApiRequest(Identifiant, MotDePasse, NomComplet)`) — ce lot ne le câble pas non plus, aucun changement à ce comportement.

- [ ] **Step 1: Implement `ServiceUtilisateursLocal` (pas de nouveau repository à tester — `LocalUtilisateurRepository` a déjà sa propre suite de tests)**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceUtilisateursLocal.cs`:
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

/// <summary>
/// Implémentation locale (SQLite) d'IUtilisateurRepository, en
/// remplacement de ServiceUtilisateurs (HTTP) — compose
/// LocalUtilisateurRepository, déjà construit à l'étape 5 pour
/// l'authentification locale. Miroir de CreerUtilisateurHandler
/// (Application) : vérifie l'unicité du nom d'utilisateur avant
/// construction, hache le mot de passe via LocalPasswordHasher.
/// </summary>
public sealed class ServiceUtilisateursLocal : IUtilisateurRepository
{
    public async Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalUtilisateurRepository(contexte);
        var utilisateurs = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return utilisateurs.Select(u => new UtilisateurApiDto(u.Id, u.NomUtilisateur, u.NomComplet, u.Actif)).ToList();
    }

    public async Task<Guid> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalUtilisateurRepository(contexte);

        var existant = await repository.ObtenirParNomUtilisateurAsync(requete.NomUtilisateur, ConfigurationClient.Actuelle.EtablissementId, ct);
        if (existant is not null)
            throw new DomainException($"Le nom d'utilisateur « {requete.NomUtilisateur} » est déjà pris.");

        var hasher = new LocalPasswordHasher();
        var utilisateur = new Utilisateur(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.NomUtilisateur,
            hasher.Hacher(requete.MotDePasse),
            requete.NomComplet);

        repository.Ajouter(utilisateur);
        await contexte.SaveChangesAsync(ct);

        return utilisateur.Id;
    }
}
```
Vérifié directement dans les fichiers réels (aucun changement nécessaire) : `LocalUtilisateurRepository.ObtenirParNomUtilisateurAsync(string nomUtilisateur, Guid etablissementId, CancellationToken ct)` et `LocalPasswordHasher.Hacher(string motDePasseClair)` correspondent exactement au code ci-dessus.

- [ ] **Step 2: Run a quick compile check**

Run: `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client`
Expected: SUCCESS.

- [ ] **Step 3: Wire the default constructors**

In `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Utilisateurs/UtilisateursListeViewModel.cs`, change:
```csharp
    public UtilisateursListeViewModel() : this(new ServiceUtilisateurs())
```
to:
```csharp
    public UtilisateursListeViewModel() : this(new ServiceUtilisateursLocal())
```
Ajouter `catch (DomainException ex)` après le `catch (AppelApiEchoueException ex)` existant dans la méthode de chargement (même message), et `using GenieSoft.Domain.Exceptions;` si absent.

In `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Utilisateurs/UtilisateursNouveauViewModel.cs`, change:
```csharp
    public UtilisateursNouveauViewModel() : this(new ServiceUtilisateurs())
```
to:
```csharp
    public UtilisateursNouveauViewModel() : this(new ServiceUtilisateursLocal())
```
Dans la méthode de création, après le `catch (AppelApiEchoueException ex)` existant, ajouter DEUX catchs :
```csharp
        catch (DomainException ex)
        {
            <MêmeChampErreur> = ex.Message;
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            <MêmeChampErreur> = "Ce nom d'utilisateur est déjà utilisé.";
        }
```
(le `DbUpdateException` est une protection de dernier recours en cas de course entre deux créations quasi simultanées du même nom d'utilisateur sur le même poste — le contrôle explicite dans `ServiceUtilisateursLocal` couvre déjà le cas normal via `DomainException`, patron identique à la protection déjà posée sur `Eleve.NumeroMatricule` au lot 3a). Remplacer `<MêmeChampErreur>` par le nom réel de la propriété d'erreur du fichier (probablement `StatutFormulaire`, à vérifier dans le fichier réel avant d'écrire ce bloc — même patron que `ElevesNouveauViewModel`).

- [ ] **Step 4: Run full regression on both affected projects**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: all pass (à l'exception du défaut connu `PerformanceListeTests`).

- [ ] **Step 5: Add the end-to-end proof**

Append to `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs` (ce test est une variante de l'existant `Un_utilisateur_cree_hors_ligne_...` déjà présent dans ce fichier — mais qui passe explicitement par `LocalUtilisateurRepository`, pas par `contexteA.Utilisateurs.Add` directement) :
```csharp

    [Fact]
    public async Task Un_utilisateur_cree_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryA = new LocalUtilisateurRepository(contexteA);
        var hasher = new LocalPasswordHasher();
        var utilisateur = new GenieSoft.Domain.Entities.Utilisateur(
            etablissementId, $"utilisateur-{suffixe}", hasher.Hacher("MotDePasseSolide123!"), "Test Utilisateur");
        var utilisateurIdCreeParA = utilisateur.Id;
        repositoryA.Ajouter(utilisateur);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalUtilisateurRepository(contexteB);
        var utilisateursRecusParB = await repositoryB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var utilisateurRecu = Assert.Single(utilisateursRecusParB, u => u.Id == utilisateurIdCreeParA);
        Assert.Equal($"utilisateur-{suffixe}", utilisateurRecu.NomUtilisateur);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }
```
(`Assert.Single(collection, predicate)` est utilisé plutôt que `Assert.Single(collection)` seul, car l'utilisateur admin déjà créé par `ObtenirClientAuthentifieAsync` sera aussi présent dans `utilisateursRecusParB` — vérifier ce détail contre le test existant `Un_utilisateur_cree_hors_ligne_...` avant d'écrire, et ajuster l'assertion si ce fichier a déjà un patron différent pour ce même problème.)

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Un_utilisateur_cree_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository`
Expected: PASS.

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/ServiceUtilisateursLocal.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/Utilisateurs/UtilisateursListeViewModel.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/Utilisateurs/UtilisateursNouveauViewModel.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "feat(client): câble Utilisateurs (Liste + Nouveau) sur le local"
```

---

### Tâche 3 : Repositories locaux des entités de référence (StatutEnseignant, NiveauClasse, AnneeScolaire)

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalStatutEnseignantRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalNiveauClasseRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalAnneeScolaireRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceStatutsEnseignantsLocal.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceNiveauxClassesLocal.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceAnneesScolairesLocal.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalStatutEnseignantRepositoryTests.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalNiveauClasseRepositoryTests.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalAnneeScolaireRepositoryTests.cs`

**Interfaces:**
- Consomme : `GenieSoft.Domain.Interfaces.IStatutEnseignantRepository`/`INiveauClasseRepository`/`IAnneeScolaireRepository` (existants), `GenieSoft.Domain.Entities.StatutEnseignant`/`NiveauClasse`/`AnneeScolaire` (existants), `GenieSoft.Client.Services.IStatutEnseignantRepository`/`INiveauClasseRepository`/`IAnneeScolaireRepository` (existants, contrats **lecture seule** — aucune méthode `Creer` côté client, ces trois entités ne sont créées par aucun écran de ce lot).
- Produit : `ServiceStatutsEnseignantsLocal`, `ServiceNiveauxClassesLocal`, `ServiceAnneesScolairesLocal`. Consommés par la Tâche 4 (Enseignants a besoin de `ServiceStatutsEnseignantsLocal`) et la Tâche 5 (Classes a besoin de `ServiceNiveauxClassesLocal` + `ServiceAnneesScolairesLocal`) ; `ServiceAnneesScolairesLocal` aussi consommé par la Tâche 6 (Inscriptions).

**Contexte sur `StatutEnseignant`** : entité hybride (`IEntiteHybrideEtablissement`, même patron que `StatutEleve` du lot 3a) — `IStatutEnseignantRepository.ObtenirTousAsync` prend un `Guid? etablissementId` nullable, filtre `s.EtablissementId == null || s.EtablissementId == etablissementId` (vérifié dans `EfStatutEnseignantRepository.cs`, identique à `EfStatutEleveRepository.cs`). `NiveauClasse` et `AnneeScolaire` ne sont **pas** hybrides — filtre établissement simple.

Ces trois entités n'ont **aucun écran propre** dans ce lot (aucune ViewModel Liste/Nouveau à câbler) — elles n'existent que comme dépendances des écrans d'autres domaines, donc pas de vague de câblage de ViewModel ni de preuve bout-en-bout dédiée dans cette tâche (elles seront exercées indirectement via seed HTTP dans les preuves bout-en-bout des Tâches 4/5/6, comme `StatutEleve` l'a été au lot 3a).

- [ ] **Step 1: Write the failing tests for the three repositories**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalStatutEnseignantRepositoryTests.cs`:
```csharp
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalStatutEnseignantRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localstatutenseignant-{Guid.NewGuid()}.db");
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
            var repository = new LocalStatutEnseignantRepository(contexte);
            repository.Ajouter(new StatutEnseignant("TITULAIRE-TEST", "Titulaire", systeme: true, etablissementId: null));
            repository.Ajouter(new StatutEnseignant("VACATAIRE-TEST", "Vacataire", systeme: false, etablissementId));
            repository.Ajouter(new StatutEnseignant("AUTRE-TEST", "D'un autre établissement", systeme: false, Guid.NewGuid()));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var statuts = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            Assert.Equal(2, statuts.Count(s => s.Code is "TITULAIRE-TEST" or "VACATAIRE-TEST"));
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

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalNiveauClasseRepositoryTests.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalNiveauClasseRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localniveauclasse-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirTousAsync_retourne_le_niveau_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalNiveauClasseRepository(contexte);
            var niveau = new NiveauClasse(etablissementId, "6ème-Test", Cycle.College);

            repository.Ajouter(niveau);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var niveaux = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(niveaux);
            Assert.Equal("6ème-Test", niveaux[0].Nom);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
```

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalAnneeScolaireRepositoryTests.cs`:
```csharp
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalAnneeScolaireRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localanneescolaire-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirToutesAsync_retourne_l_annee_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalAnneeScolaireRepository(contexte);
            var annee = new AnneeScolaire(etablissementId, "2025-2026-Test", new DateTime(2025, 9, 1), new DateTime(2026, 6, 30));

            repository.Ajouter(annee);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var annees = await repository.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(annees);
            Assert.Equal("2025-2026-Test", annees[0].Libelle);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
```

Vérifié directement dans les fichiers réels : `NiveauClasse(Guid etablissementId, string nom, Cycle cycle)` et `AnneeScolaire(Guid etablissementId, string libelle, DateTime dateDebut, DateTime dateFin)` correspondent exactement au code des tests ci-dessus.

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "LocalStatutEnseignantRepositoryTests|LocalNiveauClasseRepositoryTests|LocalAnneeScolaireRepositoryTests"`
Expected: FAIL to compile — aucune des trois classes n'existe encore.

- [ ] **Step 3: Implement the three repositories**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalStatutEnseignantRepository.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfStatutEnseignantRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalStatutEnseignantRepository : IStatutEnseignantRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalStatutEnseignantRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<StatutEnseignant?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.StatutsEnseignants.SingleOrDefaultAsync(s => s.Id == id, ct);

    public async Task<IReadOnlyList<StatutEnseignant>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.StatutsEnseignants.Where(s => s.EtablissementId == null || s.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(StatutEnseignant statutEnseignant) => _contexte.StatutsEnseignants.Add(statutEnseignant);
}
```

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalNiveauClasseRepository.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfNiveauClasseRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalNiveauClasseRepository : INiveauClasseRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalNiveauClasseRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<NiveauClasse?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.NiveauxClasses.SingleOrDefaultAsync(n => n.Id == id && n.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<NiveauClasse>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.NiveauxClasses.Where(n => n.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(NiveauClasse niveauClasse) => _contexte.NiveauxClasses.Add(niveauClasse);
}
```

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalAnneeScolaireRepository.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfAnneeScolaireRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalAnneeScolaireRepository : IAnneeScolaireRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalAnneeScolaireRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<AnneeScolaire?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.AnneesScolaires.SingleOrDefaultAsync(a => a.Id == id && a.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<AnneeScolaire>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.AnneesScolaires.Where(a => a.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(AnneeScolaire anneeScolaire) => _contexte.AnneesScolaires.Add(anneeScolaire);
}
```

**Avant d'écrire ces trois fichiers**, vérifier les méthodes exactes des interfaces `src/GenieSoft.Domain/Interfaces/IStatutEnseignantRepository.cs`, `INiveauClasseRepository.cs`, `IAnneeScolaireRepository.cs` (noms `ObtenirTousAsync` vs `ObtenirToutesAsync` — accord de genre français, à confirmer exactement, ne pas deviner) et ajuster si un nom diffère de ce qui précède.

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "LocalStatutEnseignantRepositoryTests|LocalNiveauClasseRepositoryTests|LocalAnneeScolaireRepositoryTests"`
Expected: PASS, 3/3.

- [ ] **Step 5: Implement the three `Service*Local` (read-only)**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceStatutsEnseignantsLocal.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IStatutEnseignantRepository, en remplacement de ServiceStatutsEnseignants (HTTP).</summary>
public sealed class ServiceStatutsEnseignantsLocal : IStatutEnseignantRepository
{
    public async Task<IReadOnlyList<StatutEnseignantApiDto>> ObtenirStatutsEnseignantsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalStatutEnseignantRepository(contexte);
        var statuts = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return statuts.Select(s => new StatutEnseignantApiDto(s.Id, s.Code, s.Libelle, s.Systeme)).ToList();
    }
}
```

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceNiveauxClassesLocal.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'INiveauClasseRepository, en remplacement de ServiceNiveauxClasses (HTTP).</summary>
public sealed class ServiceNiveauxClassesLocal : INiveauClasseRepository
{
    public async Task<IReadOnlyList<NiveauClasseApiDto>> ObtenirNiveauxClassesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalNiveauClasseRepository(contexte);
        var niveaux = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return niveaux.Select(n => new NiveauClasseApiDto(n.Id, n.Nom, (CycleApi)n.Cycle)).ToList();
    }
}
```
Cast direct sûr (`CycleApi`), même remarque que Classes — ajouter `using GenieSoft.Domain.Enums;` en tête de fichier pour résoudre `n.Cycle`. Vérifié : `NiveauClasseApiDto(Guid Id, string Nom, CycleApi Cycle)` exact (lu dans `ServiceNiveauxClasses.cs`).

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceAnneesScolairesLocal.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IAnneeScolaireRepository, en remplacement de ServiceAnneesScolaires (HTTP).</summary>
public sealed class ServiceAnneesScolairesLocal : IAnneeScolaireRepository
{
    public async Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalAnneeScolaireRepository(contexte);
        var annees = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return annees.Select(a => new AnneeScolaireApiDto(a.Id, a.Libelle, a.DateDebut, a.DateFin)).ToList();
    }
}
```

**Avant d'écrire ces trois fichiers**, lire les fichiers HTTP existants `ServiceStatutsEnseignants.cs`, `ServiceNiveauxClasses.cs`, `ServiceAnneesScolaires.cs` (dossier `GenieSoft.Client/Services/`) pour confirmer le nom exact et l'ordre des champs de `StatutEnseignantApiDto`, `NiveauClasseApiDto`, `AnneeScolaireApiDto` — les mappings ci-dessus sont une hypothèse raisonnable (mêmes champs que l'entité) mais DOIVENT être vérifiés contre le DTO réel avant d'écrire le `.Select(...)`.

- [ ] **Step 6: Run a compile check**

Run: `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client`
Expected: SUCCESS.

- [ ] **Step 7: Run full regression on the Data project**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Expected: all pass.

- [ ] **Step 8: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/LocalStatutEnseignantRepository.cs src/GenieSoft.Client/GenieSoft.Client.Data/LocalNiveauClasseRepository.cs src/GenieSoft.Client/GenieSoft.Client.Data/LocalAnneeScolaireRepository.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServiceStatutsEnseignantsLocal.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServiceNiveauxClassesLocal.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServiceAnneesScolairesLocal.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalStatutEnseignantRepositoryTests.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalNiveauClasseRepositoryTests.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalAnneeScolaireRepositoryTests.cs
git commit -m "feat(client): repositories locaux des données de référence (StatutEnseignant, NiveauClasse, AnneeScolaire)"
```

---

### Tâche 4 : Câbler Enseignants (Liste + Nouveau) sur le local

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalEnseignantRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEnseignantsLocal.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Enseignants/EnseignantsListeViewModel.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Enseignants/EnseignantsNouveauViewModel.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalEnseignantRepositoryTests.cs`
- Modify (preuve bout-en-bout) : `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Consomme : `GenieSoft.Domain.Interfaces.IEnseignantRepository` (existant), `GenieSoft.Domain.Entities.Enseignant` (existant), `GenieSoft.Client.Services.IEnseignantRepository`/`EnseignantApiDto`/`CreerEnseignantApiRequest` (existants), `ServiceStatutsEnseignantsLocal` (Tâche 3), `ServiceMatieresLocal` (Tâche 1).
- Produit : `ServiceEnseignantsLocal : IEnseignantRepository` (Client.Services). Consommé par la Tâche 5 (`ClassesNouveauViewModel` dépend d'`IEnseignantRepository`).

**Contexte** : `EnseignantsNouveauViewModel`'s default ctor dépend de trois interfaces : `IEnseignantRepository`, `IStatutEnseignantRepository`, `IMatiereRepository` — les deux dernières sont déjà couvertes par les Tâches 1 et 3. Vérifié : le champ "Matière principale" du formulaire n'est **jamais envoyé** à l'Api (`CreerEnseignantApiRequest` ne porte aucun champ matière) — `IMatiereRepository` n'est là que pour peupler un menu déroulant en lecture seule.

- [ ] **Step 1: Write the failing test for `LocalEnseignantRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalEnseignantRepositoryTests.cs`:
```csharp
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalEnseignantRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localenseignant-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirTousAsync_retourne_l_enseignant_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalEnseignantRepository(contexte);
            var enseignant = new Enseignant(etablissementId, "Fatouma", "Alassane", Guid.NewGuid());

            repository.Ajouter(enseignant);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var enseignants = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(enseignants);
            Assert.Equal("Fatouma", enseignants[0].Prenom);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirTousAsync_ne_retourne_pas_les_enseignants_d_un_autre_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalEnseignantRepository(contexte);
            repository.Ajouter(new Enseignant(Guid.NewGuid(), "Autre", "Enseignant", Guid.NewGuid()));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var enseignants = await repository.ObtenirTousAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);
            Assert.Empty(enseignants);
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

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalEnseignantRepositoryTests`
Expected: FAIL to compile.

- [ ] **Step 3: Implement `LocalEnseignantRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalEnseignantRepository.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfEnseignantRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalEnseignantRepository : IEnseignantRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalEnseignantRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Enseignant?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Enseignants.SingleOrDefaultAsync(e => e.Id == id && e.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Enseignant>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Enseignants.Where(e => e.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Enseignant enseignant) => _contexte.Enseignants.Add(enseignant);
}
```

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalEnseignantRepositoryTests`
Expected: PASS, 2/2.

- [ ] **Step 5: Implement `ServiceEnseignantsLocal`**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEnseignantsLocal.cs`:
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

/// <summary>Implémentation locale (SQLite) d'IEnseignantRepository, en remplacement de ServiceEnseignants (HTTP).</summary>
public sealed class ServiceEnseignantsLocal : IEnseignantRepository
{
    public async Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEnseignantRepository(contexte);
        var enseignants = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return enseignants.Select(e => new EnseignantApiDto(e.Id, e.Prenom, e.Nom, e.StatutEnseignantId, e.Actif)).ToList();
    }

    public async Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEnseignantRepository(contexte);
        var enseignant = new Enseignant(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.Prenom, requete.Nom, requete.StatutEnseignantId,
            requete.CodeEnseignant, requete.Sexe, requete.Telephone, requete.Qualification, requete.Specialite);

        repository.Ajouter(enseignant);
        await contexte.SaveChangesAsync(ct);

        return enseignant.Id;
    }
}
```

- [ ] **Step 6: Wire the default constructors**

In `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Enseignants/EnseignantsListeViewModel.cs`, change:
```csharp
    public EnseignantsListeViewModel() : this(new ServiceEnseignants())
```
to:
```csharp
    public EnseignantsListeViewModel() : this(new ServiceEnseignantsLocal())
```
Ajouter `catch (DomainException ex)` (+ `using GenieSoft.Domain.Exceptions;` si absent) après le catch existant dans la méthode de chargement.

In `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Enseignants/EnseignantsNouveauViewModel.cs`, change (vérifié exact, lignes 145-146) :
```csharp
    public EnseignantsNouveauViewModel()
        : this(new ServiceEnseignants(), new ServiceStatutsEnseignants(), new ServiceMatieres())
```
to:
```csharp
    public EnseignantsNouveauViewModel()
        : this(new ServiceEnseignantsLocal(), new ServiceStatutsEnseignantsLocal(), new ServiceMatieresLocal())
```
Même ajout de `catch (DomainException ex)` après le catch existant dans la méthode de création.

- [ ] **Step 7: Run full regression on both affected projects**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: all pass (à l'exception du défaut connu `PerformanceListeTests`).

- [ ] **Step 8: Add the end-to-end proof**

Append to `SynchronisationBoutEnBoutTests.cs` :
```csharp

    [Fact]
    public async Task Un_enseignant_cree_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatut = await client.PostAsJsonAsync("/api/statuts-enseignants", new CreerStatutEnseignantRequeteApi($"TITULAIRE-{suffixe}", "Titulaire"), TestContext.Current.CancellationToken);
        reponseStatut.EnsureSuccessStatusCode();
        var statutEnseignantId = await reponseStatut.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryA = new LocalEnseignantRepository(contexteA);
        var enseignant = new GenieSoft.Domain.Entities.Enseignant(etablissementId, "Test", $"Enseignant-{suffixe}", statutEnseignantId);
        var enseignantIdCreeParA = enseignant.Id;
        repositoryA.Ajouter(enseignant);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalEnseignantRepository(contexteB);
        var enseignantsRecusParB = await repositoryB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var enseignantRecu = Assert.Single(enseignantsRecusParB);
        Assert.Equal(enseignantIdCreeParA, enseignantRecu.Id);
        Assert.Equal($"Enseignant-{suffixe}", enseignantRecu.Nom);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }
```
Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Un_enseignant_cree_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository`
Expected: PASS.

- [ ] **Step 9: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/LocalEnseignantRepository.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEnseignantsLocal.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/Enseignants/EnseignantsListeViewModel.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/Enseignants/EnseignantsNouveauViewModel.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalEnseignantRepositoryTests.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "feat(client): câble Enseignants (Liste + Nouveau) sur le local"
```

---

### Tâche 5 : Câbler Classes (Liste + Nouveau) sur le local

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalClasseRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceClassesLocal.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Classes/ClassesListeViewModel.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Classes/ClassesNouveauViewModel.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalClasseRepositoryTests.cs`
- Modify (preuve bout-en-bout) : `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Consomme : `GenieSoft.Domain.Interfaces.IClasseRepository` (existant), `GenieSoft.Domain.Entities.Classe` (existant), `GenieSoft.Client.Services.IClasseRepository`/`ClasseApiDto`/`CreerClasseApiRequest` (existants), `ServiceNiveauxClassesLocal`/`ServiceAnneesScolairesLocal` (Tâche 3), `ServiceEnseignantsLocal` (Tâche 4).
- Produit : `ServiceClassesLocal : IClasseRepository` (Client.Services). Consommé par les Tâches 6 (Inscriptions) et 7 (Présences).

**Contexte** : `ClassesNouveauViewModel`'s default ctor dépend de QUATRE interfaces : `IClasseRepository`, `INiveauClasseRepository`, `IAnneeScolaireRepository`, `IEnseignantRepository` — les trois dernières sont déjà couvertes par les Tâches 3 et 4. C'est pourquoi cette tâche vient après la 4, pas avant.

- [ ] **Step 1: Write the failing test for `LocalClasseRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalClasseRepositoryTests.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalClasseRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localclasse-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirToutesAsync_retourne_la_classe_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalClasseRepository(contexte);
            var classe = new Classe(etablissementId, "6A-Test", Guid.NewGuid(), Guid.NewGuid(), Cycle.College, TypeEnseignement.General);

            repository.Ajouter(classe);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var classes = await repository.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(classes);
            Assert.Equal("6A-Test", classes[0].Nom);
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

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalClasseRepositoryTests`
Expected: FAIL to compile.

- [ ] **Step 3: Implement `LocalClasseRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalClasseRepository.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfClasseRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalClasseRepository : IClasseRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalClasseRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Classe?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Classes.SingleOrDefaultAsync(c => c.Id == id && c.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Classe>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Classes.Where(c => c.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Classe classe) => _contexte.Classes.Add(classe);
}
```

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalClasseRepositoryTests`
Expected: PASS.

- [ ] **Step 5: Implement `ServiceClassesLocal`**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceClassesLocal.cs`:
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

/// <summary>Implémentation locale (SQLite) d'IClasseRepository, en remplacement de ServiceClasses (HTTP).</summary>
public sealed class ServiceClassesLocal : IClasseRepository
{
    public async Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalClasseRepository(contexte);
        var classes = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return classes.Select(c => new ClasseApiDto(
            c.Id, c.Nom, c.NiveauClasseId, c.FiliereId, c.AnneeScolaireId, c.Capacite,
            (CycleApi)c.Cycle, (TypeEnseignementApi)c.TypeEnseignement)).ToList();
    }

    public async Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalClasseRepository(contexte);
        var classe = new Classe(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.Nom, requete.NiveauClasseId, requete.AnneeScolaireId,
            (Cycle)requete.Cycle, (TypeEnseignement)requete.TypeEnseignement, requete.FiliereId, requete.Capacite);

        repository.Ajouter(classe);
        await contexte.SaveChangesAsync(ct);

        return classe.Id;
    }
}
```
`(CycleApi)c.Cycle`/`(Cycle)requete.Cycle` : cast direct, sûr et intentionnel — voir la note sur les énumérations dans les Contraintes globales. Ajouter `using GenieSoft.Domain.Enums;` en tête de fichier pour résoudre `Cycle`/`TypeEnseignement`.

- [ ] **Step 6: Wire the default constructors**

In `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Classes/ClassesListeViewModel.cs`, change:
```csharp
    public ClassesListeViewModel() : this(new ServiceClasses())
```
to:
```csharp
    public ClassesListeViewModel() : this(new ServiceClassesLocal())
```
Ajouter `catch (DomainException ex)` (+ `using` si absent) après le catch existant.

In `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Classes/ClassesNouveauViewModel.cs`, change (vérifié exact, lignes 141-142) :
```csharp
    public ClassesNouveauViewModel()
        : this(new ServiceClasses(), new ServiceNiveauxClasses(), new ServiceAnneesScolaires(), new ServiceEnseignants())
```
to:
```csharp
    public ClassesNouveauViewModel()
        : this(new ServiceClassesLocal(), new ServiceNiveauxClassesLocal(), new ServiceAnneesScolairesLocal(), new ServiceEnseignantsLocal())
```
(le constructeur paramétré, lignes 146-155, ne change pas — seuls les types concrets instanciés par le défaut changent, jamais les types d'interface du constructeur paramétré.)
Même ajout de `catch (DomainException ex)` après le catch existant dans la méthode de création.

- [ ] **Step 7: Run full regression on both affected projects**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: all pass (à l'exception du défaut connu `PerformanceListeTests`).

- [ ] **Step 8: Add the end-to-end proof**

Append to `SynchronisationBoutEnBoutTests.cs` :
```csharp

    [Fact]
    public async Task Une_classe_creee_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseNiveau = await client.PostAsJsonAsync("/api/niveaux-classes", new CreerNiveauClasseRequeteApi($"Niveau-{suffixe}", Cycle.College), TestContext.Current.CancellationToken);
        reponseNiveau.EnsureSuccessStatusCode();
        var niveauClasseId = await reponseNiveau.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseAnnee = await client.PostAsJsonAsync("/api/annees-scolaires", new CreerAnneeScolaireRequeteApi($"Annee-{suffixe}", new DateTime(2025, 9, 1), new DateTime(2026, 6, 30)), TestContext.Current.CancellationToken);
        reponseAnnee.EnsureSuccessStatusCode();
        var anneeScolaireId = await reponseAnnee.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryA = new LocalClasseRepository(contexteA);
        var classe = new GenieSoft.Domain.Entities.Classe(etablissementId, $"6A-{suffixe}", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General);
        var classeIdCreeParA = classe.Id;
        repositoryA.Ajouter(classe);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalClasseRepository(contexteB);
        var classesRecuesParB = await repositoryB.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
        var classeRecue = Assert.Single(classesRecuesParB);
        Assert.Equal(classeIdCreeParA, classeRecue.Id);
        Assert.Equal($"6A-{suffixe}", classeRecue.Nom);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }
```
(Ajouter `using GenieSoft.Domain.Enums;` en tête de fichier si `Cycle`/`TypeEnseignement` ne sont pas déjà résolus — vérifier les `using` existants du fichier avant d'écrire.)

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Une_classe_creee_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository`
Expected: PASS.

- [ ] **Step 9: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/LocalClasseRepository.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServiceClassesLocal.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/Classes/ClassesListeViewModel.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/Classes/ClassesNouveauViewModel.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalClasseRepositoryTests.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "feat(client): câble Classes (Liste + Nouveau) sur le local"
```

---

### Tâche 6 : Câbler Inscriptions (Nouveau) sur le local

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalInscriptionRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceInscriptionsLocal.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Inscriptions/InscriptionsNouveauViewModel.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalInscriptionRepositoryTests.cs`
- Modify (preuve bout-en-bout) : `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Consomme : `GenieSoft.Domain.Interfaces.IInscriptionRepository` (existant), `GenieSoft.Domain.Entities.Inscription` (existant), `GenieSoft.Client.Services.IInscriptionRepository`/`InscriptionApiDto`/`CreerInscriptionApiRequest` (existants), `ServiceElevesLocal` (lot 3a, déjà fait), `ServiceClassesLocal` (Tâche 5), `ServiceAnneesScolairesLocal` (Tâche 3).
- Produit : `ServiceInscriptionsLocal : IInscriptionRepository` (Client.Services). Consommé par la Tâche 7 (Présences).

**Contexte** : `InscriptionsNouveauViewModel` n'a pas de variante "Liste" (confirmé — seul ce fichier existe pour ce domaine). Ses 4 dépendances par défaut sont `IInscriptionRepository`, `IEleveRepository` (déjà local depuis le lot 3a), `IClasseRepository` (Tâche 5), `IAnneeScolaireRepository` (Tâche 3) — toutes déjà disponibles à ce stade.

- [ ] **Step 1: Write the failing test for `LocalInscriptionRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalInscriptionRepositoryTests.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalInscriptionRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localinscription-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirToutesAsync_retourne_l_inscription_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalInscriptionRepository(contexte);
            var inscription = new Inscription(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), TypeInscription.Nouvelle);

            repository.Ajouter(inscription);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var inscriptions = await repository.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(inscriptions);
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

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalInscriptionRepositoryTests`
Expected: FAIL to compile.

- [ ] **Step 3: Implement `LocalInscriptionRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalInscriptionRepository.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfInscriptionRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalInscriptionRepository : IInscriptionRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalInscriptionRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Inscription?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Inscriptions.SingleOrDefaultAsync(i => i.Id == id && i.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Inscription>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Inscriptions.Where(i => i.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Inscription inscription) => _contexte.Inscriptions.Add(inscription);
}
```

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalInscriptionRepositoryTests`
Expected: PASS.

- [ ] **Step 5: Implement `ServiceInscriptionsLocal`**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceInscriptionsLocal.cs`:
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

/// <summary>Implémentation locale (SQLite) d'IInscriptionRepository, en remplacement de ServiceInscriptions (HTTP).</summary>
public sealed class ServiceInscriptionsLocal : IInscriptionRepository
{
    public async Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalInscriptionRepository(contexte);
        var inscriptions = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return inscriptions.Select(i => new InscriptionApiDto(
            i.Id, i.EleveId, i.AnneeScolaireId, i.ClasseId, (TypeInscriptionApi)i.TypeInscription, (StatutInscriptionApi)i.StatutInscription)).ToList();
    }

    public async Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalInscriptionRepository(contexte);
        var inscription = new Inscription(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.EleveId, requete.AnneeScolaireId, requete.ClasseId, (TypeInscription)requete.TypeInscription);

        repository.Ajouter(inscription);
        await contexte.SaveChangesAsync(ct);

        return inscription.Id;
    }
}
```
Cast direct sûr, comme pour Classes — voir la note sur les énumérations dans les Contraintes globales. Ajouter `using GenieSoft.Domain.Enums;` en tête de fichier.

- [ ] **Step 6: Wire the default constructor**

In `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Inscriptions/InscriptionsNouveauViewModel.cs`, change (vérifié exact, lignes 82-83) :
```csharp
    public InscriptionsNouveauViewModel()
        : this(new ServiceInscriptions(), new ServiceEleves(), new ServiceClasses(), new ServiceAnneesScolaires())
```
to:
```csharp
    public InscriptionsNouveauViewModel()
        : this(new ServiceInscriptionsLocal(), new ServiceElevesLocal(), new ServiceClassesLocal(), new ServiceAnneesScolairesLocal())
```
Ajouter `catch (DomainException ex)` (+ `using` si absent) après le catch `AppelApiEchoueException` existant dans la méthode de création.

- [ ] **Step 7: Run full regression on both affected projects**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: all pass (à l'exception du défaut connu `PerformanceListeTests`).

- [ ] **Step 8: Add the end-to-end proof**

Append to `SynchronisationBoutEnBoutTests.cs` (seed HTTP : `StatutEleve` + `Eleve` + `NiveauClasse` + `AnneeScolaire` + `Classe`, exactement comme les tâches précédentes, puis construire l'`Inscription` localement) :
```csharp

    [Fact]
    public async Task Une_inscription_creee_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatutEleve = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"ACTIF-{suffixe}", "Actif"), TestContext.Current.CancellationToken);
        reponseStatutEleve.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatutEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi($"NE-{suffixe}", "Test", "Inscription", new DateTime(2012, 1, 1), statutEleveId, null), TestContext.Current.CancellationToken);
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

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryA = new LocalInscriptionRepository(contexteA);
        var inscription = new GenieSoft.Domain.Entities.Inscription(etablissementId, eleveId, anneeScolaireId, classeId, TypeInscription.Nouvelle);
        var inscriptionIdCreeParA = inscription.Id;
        repositoryA.Ajouter(inscription);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalInscriptionRepository(contexteB);
        var inscriptionsRecuesParB = await repositoryB.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
        var inscriptionRecue = Assert.Single(inscriptionsRecuesParB);
        Assert.Equal(inscriptionIdCreeParA, inscriptionRecue.Id);
        Assert.Equal(eleveId, inscriptionRecue.EleveId);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }
```

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Une_inscription_creee_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository`
Expected: PASS.

- [ ] **Step 9: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/LocalInscriptionRepository.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServiceInscriptionsLocal.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/Inscriptions/InscriptionsNouveauViewModel.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalInscriptionRepositoryTests.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "feat(client): câble Inscriptions (Nouveau) sur le local"
```

---

### Tâche 7 : Câbler Présences sur le local

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalPresenceRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServicePresencesLocal.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Presences/PresencesViewModel.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalPresenceRepositoryTests.cs`
- Modify (preuve bout-en-bout) : `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs`

**Interfaces:**
- Consomme : `GenieSoft.Domain.Interfaces.IPresenceRepository` (existant), `GenieSoft.Domain.Entities.Presence` (existant, porte déjà une méthode `Justifier(StatutJustification, DateTime)`), `GenieSoft.Client.Services.IPresenceRepository`/`PresenceApiDto`/`CreerPresenceApiRequest`/`JustifierPresenceApiRequest` (existants), `ServiceClassesLocal` (Tâche 5), `ServiceElevesLocal` (lot 3a), `ServiceInscriptionsLocal` (Tâche 6).
- Produit : `ServicePresencesLocal : IPresenceRepository` (Client.Services).

**Contexte** : `PresencesViewModel` est le seul écran de ce lot avec TROIS méthodes d'interface à implémenter (`ObtenirPresencesAsync`, `CreerPresenceAsync`, `JustifierAsync`) — `JustifierAsync` n'a pas d'équivalent `ObtenirParIdAsync`-puis-mutation dans les autres domaines de ce lot, mais suit exactement le même DDD que `ChangerStatutAsync` d'`Eleve` au lot 3a (charger l'agrégat, appeler sa méthode de mutation, sauvegarder). C'est pourquoi cette tâche vient en dernier parmi les écrans : elle dépend de Classes (Tâche 5), Élèves (déjà fait) et Inscriptions (Tâche 6) simultanément.

- [ ] **Step 1: Write the failing tests for `LocalPresenceRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalPresenceRepositoryTests.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalPresenceRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localpresence-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirTousAsync_retourne_la_presence_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalPresenceRepository(contexte);
            var presence = new Presence(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow.Date, StatutPresence.Present);

            repository.Ajouter(presence);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var presences = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(presences);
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
            var repository = new LocalPresenceRepository(contexte);
            var presence = await repository.ObtenirParIdAsync(Guid.NewGuid(), Guid.NewGuid(), TestContext.Current.CancellationToken);
            Assert.Null(presence);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalPresenceRepositoryTests`
Expected: FAIL to compile.

- [ ] **Step 3: Implement `LocalPresenceRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalPresenceRepository.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfPresenceRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalPresenceRepository : IPresenceRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalPresenceRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Presence?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Presences.SingleOrDefaultAsync(p => p.Id == id && p.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Presence>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Presences.Where(p => p.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Presence presence) => _contexte.Presences.Add(presence);
}
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalPresenceRepositoryTests`
Expected: PASS, 2/2.

- [ ] **Step 5: Implement `ServicePresencesLocal`**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServicePresencesLocal.cs`:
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

/// <summary>Implémentation locale (SQLite) d'IPresenceRepository, en remplacement de ServicePresences (HTTP).</summary>
public sealed class ServicePresencesLocal : IPresenceRepository
{
    public async Task<IReadOnlyList<PresenceApiDto>> ObtenirPresencesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPresenceRepository(contexte);
        var presences = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return presences.Select(p => new PresenceApiDto(
            p.Id, p.EleveId, p.ClasseId, p.Date, (StatutPresenceApi)p.Statut, p.MotifAbsenceId,
            p.JustificationStatut is null ? null : (StatutJustificationApi)p.JustificationStatut, p.EnregistrePar)).ToList();
    }

    public async Task<Guid> CreerPresenceAsync(CreerPresenceApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPresenceRepository(contexte);
        var presence = new Presence(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.EleveId, requete.ClasseId, requete.Date, (StatutPresence)requete.Statut, requete.MotifAbsenceId);

        repository.Ajouter(presence);
        await contexte.SaveChangesAsync(ct);

        return presence.Id;
    }

    public async Task JustifierAsync(Guid id, JustifierPresenceApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPresenceRepository(contexte);
        var presence = await repository.ObtenirParIdAsync(id, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Présence introuvable.");

        presence.Justifier((StatutJustification)requete.NouveauStatut, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
```
Casts directs sûrs (`StatutPresence`/`StatutJustification`), comme pour Classes/Inscriptions — voir la note sur les énumérations dans les Contraintes globales. `JustificationStatut` étant nullable (`StatutJustification?`), le cast est gardé par une vérification de nullité. Ajouter `using GenieSoft.Domain.Enums;` en tête de fichier.

- [ ] **Step 6: Wire the default constructor**

In `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Presences/PresencesViewModel.cs`, change:
```csharp
    public PresencesViewModel() : this(new ServiceClasses(), new ServiceEleves(), new ServiceInscriptions(), new ServicePresences())
```
to:
```csharp
    public PresencesViewModel() : this(new ServiceClassesLocal(), new ServiceElevesLocal(), new ServiceInscriptionsLocal(), new ServicePresencesLocal())
```
Lire le fichier en entier pour localiser TOUS les sites `catch (AppelApiEchoueException ex)` (`ChargerDonneesInitialesAsync`, l'enregistrement de l'appel, et la justification, si elle a son propre bloc try/catch) et ajouter `catch (DomainException ex)` (+ `using GenieSoft.Domain.Exceptions;` si absent) après chacun, même patron que les tâches précédentes.

- [ ] **Step 7: Run full regression on both affected projects**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: all pass (à l'exception du défaut connu `PerformanceListeTests`).

- [ ] **Step 8: Add the end-to-end proof**

Append to `SynchronisationBoutEnBoutTests.cs` (seed HTTP complet : `StatutEleve` + `Eleve` + `NiveauClasse` + `AnneeScolaire` + `Classe`, puis construire la `Presence` localement — pas besoin d'`Inscription` pour ce test, `Presence` ne référence que `EleveId`/`ClasseId` directement) :
```csharp

    [Fact]
    public async Task Une_presence_creee_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatutEleve = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"ACTIF-{suffixe}", "Actif"), TestContext.Current.CancellationToken);
        reponseStatutEleve.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatutEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi($"NE-{suffixe}", "Test", "Presence", new DateTime(2012, 1, 1), statutEleveId, null), TestContext.Current.CancellationToken);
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

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryA = new LocalPresenceRepository(contexteA);
        var presence = new GenieSoft.Domain.Entities.Presence(etablissementId, eleveId, classeId, DateTime.UtcNow.Date, StatutPresence.Absent);
        var presenceIdCreeParA = presence.Id;
        repositoryA.Ajouter(presence);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalPresenceRepository(contexteB);
        var presencesRecuesParB = await repositoryB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var presenceRecue = Assert.Single(presencesRecuesParB);
        Assert.Equal(presenceIdCreeParA, presenceRecue.Id);
        Assert.Equal(StatutPresence.Absent, presenceRecue.Statut);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }
```

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter Une_presence_creee_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository`
Expected: PASS.

- [ ] **Step 9: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/LocalPresenceRepository.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServicePresencesLocal.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/Presences/PresencesViewModel.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalPresenceRepositoryTests.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "feat(client): câble Présences sur le local"
```

---

### Tâche 8 : Câbler le Tableau de bord sur le local (compteur élèves + synthèses financières)

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/LocalSyntheseFinanciereEleveRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceSynthesesFinancieresLocal.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/TableauDeBordViewModel.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalSyntheseFinanciereEleveRepositoryTests.cs`

**Interfaces:**
- Consomme : `GenieSoft.Domain.Interfaces.ISyntheseFinanciereEleveRepository` (existant, **lecture seule** : `ObtenirTousAsync`/`Ajouter`, pas d'`ObtenirParIdAsync`), `GenieSoft.Domain.Entities.SyntheseFinanciereEleve` (existant), `GenieSoft.Client.Services.ISyntheseFinanciereRepository`/`SyntheseFinanciereApiDto` (existants, lecture seule côté client aussi — aucune méthode de création, cette entité est calculée/matérialisée côté serveur au fil des paiements, pas créée directement par un écran).
- Produit : `ServiceSynthesesFinancieresLocal : ISyntheseFinanciereRepository` (Client.Services).

**Contexte** : `TableauDeBordViewModel` a deux sources de données réelles (le reste de l'écran est du texte figé, non concerné) : le compteur "élèves inscrits" (`IEleveRepository`, déjà local depuis le lot 3a) et le widget de statut de paiement (`ISyntheseFinanciereRepository`, entièrement lecture seule — `SyntheseFinanciereEleve` est calculée côté serveur par `SyntheseFinanciereCalculateur` au moment d'un paiement, jamais créée par un écran client). Cette tâche ne construit donc **aucun chemin de création** pour `SyntheseFinanciereEleve` — la lecture locale suffit, alimentée par la synchronisation normale (l'entité arrive par pull comme n'importe quelle autre). **Aucune preuve de synchronisation bout-en-bout dédiée** n'est nécessaire ici (il n'y a rien à "créer puis synchroniser" depuis ce chemin — contrairement aux autres tâches, cette entité n'est jamais l'objet d'une création locale) ; un test de repository (lecture + filtre établissement) suffit, cohérent avec le traitement de `StatutEleve`/`StatutEnseignant`/`NiveauClasse`/`AnneeScolaire` dans ce lot.

- [ ] **Step 1: Write the failing test for `LocalSyntheseFinanciereEleveRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalSyntheseFinanciereEleveRepositoryTests.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalSyntheseFinanciereEleveRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localsynthesefinanciere-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirTousAsync_retourne_la_synthese_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalSyntheseFinanciereEleveRepository(contexte);
            var synthese = new SyntheseFinanciereEleve(etablissementId, Guid.NewGuid(), totalDu: 100m, totalPaye: 50m, soldeRestant: 50m, statutPaiement: StatutPaiementEleve.Partiel);

            repository.Ajouter(synthese);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var syntheses = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(syntheses);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
```
Vérifié directement dans le fichier réel : `SyntheseFinanciereEleve(Guid etablissementId, Guid eleveId, decimal totalDu, decimal totalPaye, decimal soldeRestant, StatutPaiementEleve statutPaiement)` correspond exactement au code ci-dessus.

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalSyntheseFinanciereEleveRepositoryTests`
Expected: FAIL to compile.

- [ ] **Step 3: Implement `LocalSyntheseFinanciereEleveRepository`**

Create `src/GenieSoft.Client/GenieSoft.Client.Data/LocalSyntheseFinanciereEleveRepository.cs`:
```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) du repository serveur de SyntheseFinanciereEleve — même contrat, lecture seule côté client (l'entité est calculée serveur, jamais créée par un écran).</summary>
public sealed class LocalSyntheseFinanciereEleveRepository : ISyntheseFinanciereEleveRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalSyntheseFinanciereEleveRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<SyntheseFinanciereEleve>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.SynthesesFinancieresEleve.Where(s => s.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(SyntheseFinanciereEleve syntheseFinanciereEleve) => _contexte.SynthesesFinancieresEleve.Add(syntheseFinanciereEleve);
}
```
Vérifié : `ISyntheseFinanciereEleveRepository` (`src/GenieSoft.Domain/Interfaces/ISyntheseFinanciereEleveRepository.cs`) est bien le nom exact du fichier/interface, avec exactement `ObtenirTousAsync(Guid etablissementId, CancellationToken ct)` et `Ajouter(SyntheseFinanciereEleve)` — aucune autre méthode.

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter LocalSyntheseFinanciereEleveRepositoryTests`
Expected: PASS.

- [ ] **Step 5: Implement `ServiceSynthesesFinancieresLocal`**

Create `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceSynthesesFinancieresLocal.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'ISyntheseFinanciereRepository, en remplacement de ServiceSynthesesFinancieres (HTTP) — lecture seule.</summary>
public sealed class ServiceSynthesesFinancieresLocal : ISyntheseFinanciereRepository
{
    public async Task<IReadOnlyList<SyntheseFinanciereApiDto>> ObtenirSynthesesFinancieresAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalSyntheseFinanciereEleveRepository(contexte);
        var syntheses = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return syntheses.Select(s => new SyntheseFinanciereApiDto(
            s.Id, s.EleveId, s.TotalDu, s.TotalPaye, s.SoldeRestant, (StatutPaiementEleveApi)s.StatutPaiement)).ToList();
    }
}
```
Cast direct sûr, comme les tâches précédentes — voir la note sur les énumérations dans les Contraintes globales. Ajouter `using GenieSoft.Domain.Enums;` en tête de fichier.

- [ ] **Step 6: Wire the default constructor**

In `src/GenieSoft.Client/GenieSoft.Client/ViewModels/TableauDeBordViewModel.cs`, change:
```csharp
    public TableauDeBordViewModel() : this(new ServiceEleves(), new ServiceSynthesesFinancieres())
```
to:
```csharp
    public TableauDeBordViewModel() : this(new ServiceElevesLocal(), new ServiceSynthesesFinancieresLocal())
```
Lire la méthode `ChargerAsync()` en entier pour localiser les deux blocs try/catch (compteur élèves, synthèses financières) et ajouter `catch (DomainException ex)` (+ `using` si absent) après chacun des `catch (AppelApiEchoueException ex)` existants — les deux blocs sont indépendants (l'échec de l'un ne doit pas empêcher l'autre de s'afficher), ne pas les fusionner.

- [ ] **Step 7: Run full regression on both affected projects**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests`
Run: `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: all pass (à l'exception du défaut connu `PerformanceListeTests`).

- [ ] **Step 8: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/LocalSyntheseFinanciereEleveRepository.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServiceSynthesesFinancieresLocal.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/TableauDeBordViewModel.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalSyntheseFinanciereEleveRepositoryTests.cs
git commit -m "feat(client): câble le Tableau de bord sur le local (élèves + synthèses financières)"
```

---

## Après ce plan

Mettre à jour `docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md` (nouvelle section, lot 3b terminé) et `COLLABORATEUR-DEMARRAGE.md` (zone de travail active, fichiers concernés) **avant** de dispatcher la revue finale de branche — patron déjà établi et reconduit à chaque lot précédent.

Lots suivants (3c+) : les ~27 écrans jamais câblés (Finances, Notes, Documents, Emploi du temps, Portails, Divers/Admin), groupés par domaine fonctionnel à l'écriture de chaque plan — voir section 4 de la spec pour les regroupements candidats.
