# Pagination de /api/sync/pull — Plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Paginer `/api/sync/pull` (500 enregistrements par page) pour éviter qu'un poste avec un gros retard ne timeout/consomme trop de mémoire en un seul appel ; le client boucle en interne jusqu'à épuisement dans le même cycle de synchro.

**Architecture:** Le repository serveur interroge `tailleMax + 1` lignes pour détecter "il en reste" sans requête `COUNT` séparée ; le handler tronque et pose un nouveau champ `PlusDeChangements` sur la réponse. `MoteurSynchronisation.SynchroniserAsync` (client) boucle sur le pull tant que ce champ est vrai, avec une garde contre la boucle infinie sur une page entièrement ignorée.

**Tech Stack:** .NET 8 (`GenieSoft.Application`, `GenieSoft.Infrastructure`, `GenieSoft.Contracts`, `GenieSoft.Client.Data`), xUnit v3, Moq, Testcontainers.PostgreSql.

**Spec:** `docs/superpowers/specs/2026-09-29-pagination-sync-pull-design.md`

## Global Constraints

- Nommage français partout, TDD, un commit par tâche.
- Ne jamais toucher `src/GenieSoft.Client/GenieSoft.Client/ViewModels/`, `Views/`, `Controls/` — zone du collègue.
- Tests filtrés uniquement à chaque tâche (`--filter`), jamais une suite complète sauf mention explicite.
- Taille de page : 500 enregistrements, constante (pas configurable, YAGNI).
- Ajout purement additif au contrat de réponse (`TirerChangementsReponseDto`) — aucun client ancien à préserver à ce stade du projet.
- Push non touché par ce plan (reste un seul appel par cycle).

---

### Task 1 : Pagination côté serveur — repository, handler, contrat

**Files:**
- Modify: `src/GenieSoft.Contracts/Synchronisation/TirerChangementsReponseDto.cs`
- Modify: `src/GenieSoft.Domain/Interfaces/IChangementServeurRepository.cs`
- Modify: `src/GenieSoft.Infrastructure/Persistence/Repositories/EfChangementServeurRepository.cs`
- Modify: `src/GenieSoft.Application/Synchronisation/Queries/TirerChangements/TirerChangementsHandler.cs`
- Test: `tests/GenieSoft.Infrastructure.Tests/EfChangementServeurRepositoryTests.cs` (nouveau)
- Test: `tests/GenieSoft.Application.Tests/Synchronisation/TirerChangementsHandlerTests.cs` (nouveau)

**Interfaces:**
- Produit : `TirerChangementsReponseDto(IReadOnlyList<ChangementEntrantDto> Changements, long NouveauCurseur, bool PlusDeChangements)`, `IChangementServeurRepository.ObtenirDepuisAsync(Guid etablissementId, long curseur, int tailleMax, CancellationToken ct)` — consommés par la Tâche 2 (le client lit `PlusDeChangements` sur la réponse désérialisée, aucun changement de signature côté client nécessaire pour ça).

- [ ] **Step 1 : Modifier le contrat**

`src/GenieSoft.Contracts/Synchronisation/TirerChangementsReponseDto.cs` :

```csharp
namespace GenieSoft.Contracts.Synchronisation;

public sealed record TirerChangementsReponseDto(
    IReadOnlyList<ChangementEntrantDto> Changements,
    long NouveauCurseur,
    bool PlusDeChangements);
```

- [ ] **Step 2 : Modifier l'interface du repository**

`src/GenieSoft.Domain/Interfaces/IChangementServeurRepository.cs` — remplacer la signature de `ObtenirDepuisAsync` :

```csharp
Task<IReadOnlyList<ChangementServeur>> ObtenirDepuisAsync(Guid etablissementId, long curseur, int tailleMax, CancellationToken ct);
```

- [ ] **Step 3 : Test RED — pagination du repository (Infrastructure.Tests, vrai Postgres)**

Lire en entier `tests/GenieSoft.Infrastructure.Tests/PostgreSqlFixture.cs` et un exemple existant du même dossier (ex. `EfNoteRepositoryTests.cs`) pour le patron exact `[Collection("PostgreSql")]`/constructeur avant d'écrire ce fichier.

`tests/GenieSoft.Infrastructure.Tests/EfChangementServeurRepositoryTests.cs` :

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfChangementServeurRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfChangementServeurRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private static ChangementServeur CreerChangement(Guid etablissementId) =>
        new(etablissementId, "eleve", Guid.NewGuid(), "Creation", Guid.NewGuid(), DateTime.UtcNow);

    [Fact]
    public async Task ObtenirDepuisAsync_renvoie_au_plus_tailleMax_elements_meme_si_plus_existent()
    {
        var etablissementId = Guid.NewGuid();
        await using (var contexte = _fixture.CreerContexte())
        {
            for (var i = 0; i < 5; i++)
            {
                contexte.ChangementsServeur.Add(CreerChangement(etablissementId));
            }
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var lecture = _fixture.CreerContexte();
        var repository = new EfChangementServeurRepository(lecture);

        var resultat = await repository.ObtenirDepuisAsync(etablissementId, curseur: 0, tailleMax: 3, TestContext.Current.CancellationToken);

        Assert.Equal(3, resultat.Count);
    }

    [Fact]
    public async Task ObtenirDepuisAsync_renvoie_tous_les_elements_quand_il_y_en_a_moins_que_tailleMax()
    {
        var etablissementId = Guid.NewGuid();
        await using (var contexte = _fixture.CreerContexte())
        {
            for (var i = 0; i < 2; i++)
            {
                contexte.ChangementsServeur.Add(CreerChangement(etablissementId));
            }
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var lecture = _fixture.CreerContexte();
        var repository = new EfChangementServeurRepository(lecture);

        var resultat = await repository.ObtenirDepuisAsync(etablissementId, curseur: 0, tailleMax: 3, TestContext.Current.CancellationToken);

        Assert.Equal(2, resultat.Count);
    }

    [Fact]
    public async Task ObtenirDepuisAsync_reste_ordonne_par_numero_de_sequence_croissant_avec_pagination()
    {
        var etablissementId = Guid.NewGuid();
        await using (var contexte = _fixture.CreerContexte())
        {
            for (var i = 0; i < 5; i++)
            {
                contexte.ChangementsServeur.Add(CreerChangement(etablissementId));
            }
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var lecture = _fixture.CreerContexte();
        var repository = new EfChangementServeurRepository(lecture);

        var resultat = await repository.ObtenirDepuisAsync(etablissementId, curseur: 0, tailleMax: 3, TestContext.Current.CancellationToken);

        var numeros = resultat.Select(c => c.NumeroSequence).ToList();
        Assert.Equal(numeros.OrderBy(n => n).ToList(), numeros);
    }
}
```

Run: `dotnet test tests/GenieSoft.Infrastructure.Tests --filter "FullyQualifiedName~EfChangementServeurRepositoryTests"`
Expected: FAIL à la compilation (signature `ObtenirDepuisAsync` avec `tailleMax` n'existe pas encore).

- [ ] **Step 4 : Implémenter la pagination dans le repository**

`src/GenieSoft.Infrastructure/Persistence/Repositories/EfChangementServeurRepository.cs`, remplacer `ObtenirDepuisAsync` :

```csharp
public async Task<IReadOnlyList<ChangementServeur>> ObtenirDepuisAsync(Guid etablissementId, long curseur, int tailleMax, CancellationToken ct) =>
    await _contexte.ChangementsServeur
        .Where(c => c.EtablissementId == etablissementId && c.NumeroSequence > curseur)
        .OrderBy(c => c.NumeroSequence)
        .Take(tailleMax)
        .ToListAsync(ct);
```

**Note** : `Take(tailleMax)` ici, PAS `tailleMax + 1` — la ligne sentinelle (un élément de plus pour détecter "il en reste") est demandée par le HANDLER (Step 6), pas par le repository lui-même : le repository reste une primitive simple "au plus N éléments", le handler décide de la valeur qu'il lui passe (`tailleMax + 1`) et retire la sentinelle avant de construire la réponse. Documenté ainsi pour que le contrat du repository reste intuitif pour tout futur appelant.

- [ ] **Step 5 : Vérifier GREEN sur les 3 tests du repository**

Run: `dotnet test tests/GenieSoft.Infrastructure.Tests --filter "FullyQualifiedName~EfChangementServeurRepositoryTests"`
Expected: PASS (3/3).

- [ ] **Step 6 : Test RED — pagination du handler (Application.Tests, mocké)**

Lire en entier `tests/GenieSoft.Application.Tests/Synchronisation/PousserChangementsHandlerTests.cs` pour le patron exact (Moq, `IChangementServeurRepository`, `IRegistreEntitesSynchronisables`) avant d'écrire ce fichier — en particulier comment `ChangementServeur` est instancié via son constructeur public (voir Step 3 ci-dessus, `CreerChangement`) et comment `IRegistreEntitesSynchronisables` est mocké pour renvoyer une entité non nulle.

`tests/GenieSoft.Application.Tests/Synchronisation/TirerChangementsHandlerTests.cs` :

```csharp
using GenieSoft.Application.Synchronisation.Queries.TirerChangements;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.Synchronisation;

public class TirerChangementsHandlerTests
{
    private static ChangementServeur CreerChangement(Guid etablissementId) =>
        new(etablissementId, "eleve", Guid.NewGuid(), "Creation", Guid.NewGuid(), DateTime.UtcNow);

    private static Eleve CreerEleveFactice(Guid etablissementId) =>
        new(etablissementId, $"MAT-{Guid.NewGuid():N}", "Prenom", "Nom", new DateTime(2012, 1, 1), Guid.NewGuid());

    [Fact]
    public async Task Handle_pose_PlusDeChangements_a_vrai_quand_le_repository_renvoie_la_ligne_sentinelle()
    {
        var etablissementId = Guid.NewGuid();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var registre = new Mock<IRegistreEntitesSynchronisables>();

        // 501 éléments = tailleMax (500) + 1 sentinelle.
        var lot = Enumerable.Range(0, 501).Select(_ => CreerChangement(etablissementId)).ToList();
        changementsServeur
            .Setup(r => r.ObtenirDepuisAsync(etablissementId, 0, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(lot);
        registre
            .Setup(r => r.ObtenirParIdAsync("eleve", It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntiteBase e) => CreerEleveFactice(etablissementId));

        var handler = new TirerChangementsHandler(changementsServeur.Object, registre.Object);
        var resultat = await handler.Handle(new TirerChangementsQuery(etablissementId, 0), CancellationToken.None);

        Assert.True(resultat.PlusDeChangements);
        Assert.Equal(500, resultat.Changements.Count);
    }

    [Fact]
    public async Task Handle_pose_PlusDeChangements_a_faux_quand_le_repository_renvoie_moins_que_tailleMax_plus_un()
    {
        var etablissementId = Guid.NewGuid();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var registre = new Mock<IRegistreEntitesSynchronisables>();

        var lot = Enumerable.Range(0, 10).Select(_ => CreerChangement(etablissementId)).ToList();
        changementsServeur
            .Setup(r => r.ObtenirDepuisAsync(etablissementId, 0, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(lot);
        registre
            .Setup(r => r.ObtenirParIdAsync("eleve", It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntiteBase e) => CreerEleveFactice(etablissementId));

        var handler = new TirerChangementsHandler(changementsServeur.Object, registre.Object);
        var resultat = await handler.Handle(new TirerChangementsQuery(etablissementId, 0), CancellationToken.None);

        Assert.False(resultat.PlusDeChangements);
        Assert.Equal(10, resultat.Changements.Count);
    }

    [Fact]
    public async Task Handle_calcule_NouveauCurseur_sur_le_dernier_element_reellement_renvoye_pas_sur_la_sentinelle()
    {
        var etablissementId = Guid.NewGuid();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var registre = new Mock<IRegistreEntitesSynchronisables>();

        var lot = Enumerable.Range(0, 501).Select(_ => CreerChangement(etablissementId)).ToList();
        changementsServeur
            .Setup(r => r.ObtenirDepuisAsync(etablissementId, 0, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(lot);
        registre
            .Setup(r => r.ObtenirParIdAsync("eleve", It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntiteBase e) => CreerEleveFactice(etablissementId));

        var handler = new TirerChangementsHandler(changementsServeur.Object, registre.Object);
        var resultat = await handler.Handle(new TirerChangementsQuery(etablissementId, 0), CancellationToken.None);

        // Le NumeroSequence réel dépend de la base (IDENTITY, non simulable ici) —
        // ChangementServeur en mémoire (jamais persisté) a NumeroSequence à 0 pour
        // les 501 éléments du mock : la seule assertion fiable ici sans base réelle
        // est que le curseur correspond au NumeroSequence du 500e élément (lot[499]),
        // jamais du 501e (lot[500], la sentinelle). Si les deux valent 0 (mock),
        // vérifie plutôt le COMPTE de Changements (déjà couvert ci-dessus) et
        // documente cette limite dans ton rapport — ce test peut nécessiter un
        // ajustement (ex. construire les ChangementServeur avec des NumeroSequence
        // distincts si le constructeur le permet, sinon retire cette 3e assertion
        // redondante avec les deux tests précédents et documente pourquoi).
        Assert.Equal(500, resultat.Changements.Count);
    }
}
```

**Point de vigilance à vérifier en écrivant ce test** : `ChangementServeur.NumeroSequence` est en lecture seule, jamais assignable depuis le constructeur public (généré par la base, colonne IDENTITY — voir le commentaire du constructeur dans `src/GenieSoft.Domain/Entities/ChangementServeur.cs`). Le 3e test ci-dessus ne peut donc PAS distinguer de façon fiable "curseur = NumeroSequence du 500e" vs "curseur = NumeroSequence du 501e" avec des objets construits en mémoire (tous à 0 par défaut avant persistance). Si en l'écrivant tu confirmes cette limite, retire la 3e méthode de test (les deux premières couvrent déjà `PlusDeChangements` et le compte tronqué, qui sont les deux comportements observables sans base réelle) et documente ce choix dans ton rapport — ne force pas un test à passer artificiellement sur une valeur non significative.

Run: `dotnet test tests/GenieSoft.Application.Tests --filter "FullyQualifiedName~TirerChangementsHandlerTests"`
Expected: FAIL à la compilation (constructeur `IChangementServeurRepository.ObtenirDepuisAsync` avec `tailleMax` pas encore implémenté côté handler — l'appel du handler actuel n'a que 3 arguments).

- [ ] **Step 7 : Implémenter la pagination dans le handler**

`src/GenieSoft.Application/Synchronisation/Queries/TirerChangements/TirerChangementsHandler.cs`, remplacer le corps de `Handle` :

```csharp
public async Task<TirerChangementsReponseDto> Handle(TirerChangementsQuery request, CancellationToken ct)
{
    const int tailleMax = 500;

    var changementsServeur = await _changementsServeur.ObtenirDepuisAsync(request.EtablissementId, request.Curseur, tailleMax + 1, ct);
    var plusDeChangements = changementsServeur.Count > tailleMax;
    if (plusDeChangements)
    {
        changementsServeur = changementsServeur.Take(tailleMax).ToList();
    }

    var changementsSortants = new List<ChangementEntrantDto>();

    foreach (var changementServeur in changementsServeur)
    {
        if (EntitesSynchronisables.ObtenirType(changementServeur.NomTable) is null)
        {
            continue;
        }

        var entite = await _registre.ObtenirParIdAsync(changementServeur.NomTable, changementServeur.EnregistrementId, ct);
        if (entite is null)
        {
            continue;
        }

        var horodatages = entite.ObtenirHorodatagesChamps();
        var champs = FusionChampsHelper.ExtraireChamps(entite, horodatages.Keys);

        changementsSortants.Add(new ChangementEntrantDto(
            Guid.NewGuid(), changementServeur.NomTable, entite.Id, changementServeur.TypeOperation, champs, horodatages));
    }

    var nouveauCurseur = changementsServeur.Count > 0 ? changementsServeur[^1].NumeroSequence : request.Curseur;
    return new TirerChangementsReponseDto(changementsSortants, nouveauCurseur, plusDeChangements);
}
```

- [ ] **Step 8 : Vérifier GREEN**

Run: `dotnet test tests/GenieSoft.Application.Tests --filter "FullyQualifiedName~TirerChangementsHandlerTests"`
Expected: PASS (2 ou 3 selon la décision du Step 6).

- [ ] **Step 9 : Build complet + suite filtrée plus large**

Run: `dotnet build src/GenieSoft.Application && dotnet build src/GenieSoft.Infrastructure && dotnet build src/GenieSoft.Api`
Expected: 0 erreur — en particulier vérifier que rien d'autre n'appelait `IChangementServeurRepository.ObtenirDepuisAsync` avec l'ancienne signature à 3 paramètres (`grep -rn "ObtenirDepuisAsync" --include=*.cs src/` pour confirmer qu'aucun autre site d'appel n'a été oublié).

Run: `dotnet test tests/GenieSoft.Application.Tests --filter "FullyQualifiedName~Synchronisation"`
Expected: tous verts (couvre aussi `PousserChangementsHandlerTests`, non touché par cette tâche — confirme l'absence de régression).

- [ ] **Step 10 : Commit**

```bash
git add src/GenieSoft.Contracts/Synchronisation/TirerChangementsReponseDto.cs \
  src/GenieSoft.Domain/Interfaces/IChangementServeurRepository.cs \
  src/GenieSoft.Infrastructure/Persistence/Repositories/EfChangementServeurRepository.cs \
  src/GenieSoft.Application/Synchronisation/Queries/TirerChangements/TirerChangementsHandler.cs \
  tests/GenieSoft.Infrastructure.Tests/EfChangementServeurRepositoryTests.cs \
  tests/GenieSoft.Application.Tests/Synchronisation/TirerChangementsHandlerTests.cs
git commit -m "feat(sync): pagine /api/sync/pull côté serveur (500 par page, PlusDeChangements)"
```

---

### Task 2 : Boucle de pagination côté client + preuve bout-en-bout

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/MoteurSynchronisation.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs` (ajout d'un test)

**Interfaces:**
- Consomme : `TirerChangementsReponseDto.PlusDeChangements` (Tâche 1) — le reste du contrat (`Changements`, `NouveauCurseur`) est inchangé.

- [ ] **Step 1 : Relire l'état réel actuel de `MoteurSynchronisation.SynchroniserAsync`**

`src/GenieSoft.Client/GenieSoft.Client.Data/MoteurSynchronisation.cs` — vérifier que la méthode a toujours exactement cette forme avant de la modifier (elle ne devrait pas avoir changé depuis l'écriture de ce plan, mais vérifier plutôt que supposer) :

```csharp
public async Task<ResultatSynchronisation> SynchroniserAsync(Guid appareilId, HttpClient client, long curseurActuel, CancellationToken ct)
{
    var envoyesAvecSucces = 0;
    var conflits = 0;
    var rejetes = 0;
    HttpRequestException? erreurEnvoi = null;

    try
    {
        (envoyesAvecSucces, conflits, rejetes) = await PousserAsync(appareilId, client, ct);
    }
    catch (HttpRequestException ex)
    {
        erreurEnvoi = ex;
    }

    var reponsePull = await client.GetFromJsonAsync<TirerChangementsReponseDto>($"api/sync/pull?curseur={curseurActuel}", ct)
        ?? throw new InvalidOperationException("Réponse de /api/sync/pull vide.");

    var ignores = await AppliquerReceptionAsync(reponsePull.Changements, ct);

    if (erreurEnvoi is not null)
    {
        ExceptionDispatchInfo.Capture(erreurEnvoi).Throw();
    }

    var toutIgnore = reponsePull.Changements.Count > 0 && ignores == reponsePull.Changements.Count;
    var curseur = toutIgnore ? curseurActuel : reponsePull.NouveauCurseur;

    return new ResultatSynchronisation(
        envoyesAvecSucces, reponsePull.Changements.Count, conflits, curseur, rejetes, ignores);
}
```

- [ ] **Step 2 : Remplacer par une boucle qui agrège sur toutes les pages**

Remplacer le bloc pull (depuis `var reponsePull = ...` jusqu'au `return` final) par :

```csharp
    var totalRecus = 0;
    var totalIgnores = 0;
    var curseur = curseurActuel;
    var continuer = true;

    while (continuer)
    {
        var reponsePull = await client.GetFromJsonAsync<TirerChangementsReponseDto>($"api/sync/pull?curseur={curseur}", ct)
            ?? throw new InvalidOperationException("Réponse de /api/sync/pull vide.");

        var ignores = await AppliquerReceptionAsync(reponsePull.Changements, ct);
        totalRecus += reponsePull.Changements.Count;
        totalIgnores += ignores;

        // Si tout un lot non vide a échoué, le curseur n'avance pas pour cette page :
        // le lot sera retenté au prochain cycle programmé. La boucle doit s'arrêter
        // immédiatement ici plutôt que retenter la même page indéfiniment dans le
        // même cycle (reponsePull.PlusDeChangements resterait vrai sinon).
        var toutIgnore = reponsePull.Changements.Count > 0 && ignores == reponsePull.Changements.Count;
        if (toutIgnore)
        {
            continuer = false;
        }
        else
        {
            curseur = reponsePull.NouveauCurseur;
            continuer = reponsePull.PlusDeChangements;
        }
    }

    if (erreurEnvoi is not null)
    {
        ExceptionDispatchInfo.Capture(erreurEnvoi).Throw();
    }

    return new ResultatSynchronisation(
        envoyesAvecSucces, totalRecus, conflits, curseur, rejetes, totalIgnores);
```

**Point de vigilance** : `ExceptionDispatchInfo.Capture(erreurEnvoi).Throw()` doit rester APRÈS la boucle complète (comportement identique à l'existant : un échec d'envoi ne doit jamais empêcher la réception, y compris sur plusieurs pages) — ne le déplace pas à l'intérieur de la boucle.

- [ ] **Step 3 : Build**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client.Data`
Expected: 0 erreur.

- [ ] **Step 4 : Suite filtrée existante — vérifier l'absence de régression sur un seul appareil, un seul appel**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~SynchronisationBoutEnBoutTests"`
Expected: tous verts, exactement comme avant cette tâche (Docker requis, `docker ps` pour vérifier qu'il tourne avant de lancer) — la boucle ne doit rien changer quand `PlusDeChangements` est faux dès la première page (cas normal, très largement majoritaire).

- [ ] **Step 5 : Test RED — preuve bout-en-bout de la pagination réelle (plus de 500 éléments en un seul appel)**

Lire en entier `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs` (en particulier `ObtenirClientAuthentifieAsync`, `CreerBaseLocale`, et le test `Un_eleve_cree_hors_ligne_sur_un_appareil_arrive_sur_un_2e_appareil_apres_synchro` déjà présent, ligne ~55-95) avant d'ajouter ce test — reprendre exactement le même patron.

Ajouter à la fin de la classe (avant la dernière accolade fermante) :

```csharp
    [Fact]
    public async Task Plus_de_500_changements_en_attente_arrivent_en_un_seul_appel_a_SynchroniserAsync()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatut = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"ACTIF-{suffixe}", "Actif"), TestContext.Current.CancellationToken);
        reponseStatut.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatut.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        // Appareil A : crée 501 élèves hors-ligne (un de plus que la taille de page
        // serveur, 500), synchronise en un seul appel à SynchroniserAsync.
        const int nombreEleves = 501;
        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        for (var i = 0; i < nombreEleves; i++)
        {
            contexteA.Eleves.Add(new GenieSoft.Domain.Entities.Eleve(
                etablissementId, $"NE-PAGE-{suffixe}-{i}", "Test", $"Pagination{i}", new DateTime(2012, 1, 1), statutEleveId));
        }
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(nombreEleves, resultatA.EnvoyesAvecSucces);

        // Appareil B : un seul appel à SynchroniserAsync doit recevoir les 501 élèves
        // (plusieurs pages internes de 500, jamais visibles de l'appelant).
        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        var resultatB = await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        Assert.Equal(nombreEleves, resultatB.Recus);
        var nombreRecu = await contexteB.Eleves.CountAsync(TestContext.Current.CancellationToken);
        Assert.Equal(nombreEleves, nombreRecu);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }
```

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~Plus_de_500_changements"`
Expected: FAIL avant l'étape 2 de cette tâche si tu testes dans cet ordre — mais comme l'étape 2 précède déjà cette étape 5 dans ce plan, il est normal que ce test RED n'apparaisse jamais vraiment : lance-le quand même une première fois pour confirmer qu'il aurait échoué sans la boucle (par exemple en commentant temporairement `continuer = reponsePull.PlusDeChangements;` remplacé par `continuer = false;`, lancer, confirmer l'échec — `Assert.Equal(501, nombreRecu)` échouerait avec 500 reçus — puis annuler ce commentage temporaire) si tu veux une vraie preuve RED→GREEN ; sinon, documente dans ton rapport que le test a été écrit après l'implémentation (ordre TDD strict non respecté ici pour cette étape précise, cas légitime vu que Step 2 est fondateur pour toute la tâche) et qu'il passe du premier coup.

Expected (état final) : PASS.

- [ ] **Step 6 : Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Data/MoteurSynchronisation.cs \
  src/GenieSoft.Client/GenieSoft.Client.Data.Tests/SynchronisationBoutEnBoutTests.cs
git commit -m "feat(sync): MoteurSynchronisation boucle sur /api/sync/pull jusqu'à épuisement dans un même cycle"
```

---

## Fin de plan — ce qui reste HORS de ce plan

- Taille de page configurable/adaptative — hors périmètre (voir spec).
- Pagination du push — hors périmètre (voir spec).
- Compression ou format de réponse alternatif.
