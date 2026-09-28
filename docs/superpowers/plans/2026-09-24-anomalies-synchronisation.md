# Anomalies de synchronisation (V1 : Conflits) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Construire de A à Z le nouvel écran « Anomalies de synchronisation » (coquille jamais créée) : visibilité des conflits de synchronisation (`JournalConflit`, déjà 100 % fonctionnel côté serveur, jamais câblé côté client), avec filtre par statut et actions Résoudre/Ignorer par ligne.

**Architecture:** Un nouveau service HTTP `ServiceJournauxConflit` (patron `ServiceApiBase`, ~15e réplique) appelle `GET/POST api/journaux-conflit` déjà existants ; un nouveau `AnomaliesSynchronisationViewModel` (double constructeur, chargement asynchrone au constructeur, même patron que `TableauDeBordEnseignantViewModel`) projette les résultats en `AnomalieConflitLigne` via une table de correspondance nom-de-table → libellé français ; un nouvel item de sidebar (« Système », icône `IconAlertTriangle`) et une entrée `MainViewModel.Ecrans`/`_ecranParCleNav` rendent l'écran atteignable. Aucune donnée locale : `JournalConflit` est synchronisé côté SQLite local mais aucun `LocalJournalConflitRepository` n'existe encore côté `Client.Data` (territoire de Sidikou) — ce lot reste HTTP pour cette V1, comme documenté dans la spec.

**Tech Stack:** Avalonia UI (.NET), CommunityToolkit.Mvvm, xUnit.

**Spec:** docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md

## Global Constraints

- Nommage français partout (classes, méthodes, propriétés, variables) — cohérent avec l'existant.
- Aucun conteneur DI : chaque service est instancié directement (`new ServiceX()`), patron double constructeur partout (constructeur sans paramètre qui délègue au constructeur avec interfaces).
- TDD sur toute logique de mise en forme/filtrage (table de correspondance nom de table, filtrage par statut, commande de changement de statut) — pas de test sur la simple transcription XAML, même convention que `ProjeterGroupes`/`AppShell` et `JournalAuditView`.
- V1 = **Conflits seulement**. La Quarantaine (`ChangementSortant`) est hors périmètre explicite : elle attend un `LocalChangementSortantRepository` côté Sidikou, demande ponctuelle déjà signalée, pas un blocage de ce lot.
- `DonneesConflit`/`AppareilSource1Id`/`AppareilSource2Id` ne sont **jamais affichés** en V1 — champ technique brut (JSON), hors périmètre explicite (pas d'écran de comparaison).
- Aucune action « voir le détail »/« comparer les deux versions » en V1 — uniquement la visibilité et le changement de statut (Résoudre/Ignorer).
- Signatures exactes côté serveur, déjà en production, à ne jamais modifier : `JournalConflitDto(Guid Id, string NomTable, Guid EnregistrementId, Guid? AppareilSource1Id, Guid? AppareilSource2Id, string? DonneesConflit, StatutConflit Statut, DateTime DetecteLe, DateTime? ResoluLe, Guid? ResoluParId)` ; `StatutConflit` : `Detecte`, `EnAnalyse`, `Resolu`, `Ignore` ; routes `GET api/journaux-conflit?statut=` et `POST api/journaux-conflit/{id}/changer-statut` (permissions `journal_conflit.consulter`/`journal_conflit.changer_statut`, déjà appliquées côté serveur — rien à faire côté client).
- Table de correspondance `nom_table` → libellé français : toute table absente de la table de correspondance affiche `NomTable` tel quel (collapse honnête, pas d'exception).
- `AnomaliesSynchronisationViewModel`/`AnomaliesSynchronisationView` vivent en namespace **plat** (`GenieSoft.Client.ViewModels`/`GenieSoft.Client.Views`, pas de sous-dossier), comme `TableauDeBordEnseignantViewModel`/`TableauDeBordEnseignantView` — décision actée en spec.
- Pas de navigation paramétrée entrante : écran sidebar direct (comme Journal d'audit/Statistiques), jamais atteint depuis une fiche.
- Icône sidebar : `IconAlertTriangle` (vérifiée présente dans `Resources/Icons.axaml:47`).

---

### Task 1: Service HTTP — `IJournalConflitRepository` + `ServiceJournauxConflit`

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/IJournalConflitRepository.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceJournauxConflit.cs`

**Interfaces:**
- Consomme : `ServiceApiBase` (`Http`, `CreerRequeteAuthentifiee`, `LireMessageErreurAsync`), `AppelApiEchoueException` — tous déjà existants dans `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceApiBase.cs`, aucune modification.
- Produit (consommé par la Task 3) : `StatutConflitApi` (enum, ordre `Detecte, EnAnalyse, Resolu, Ignore` — identique à `GenieSoft.Domain.Enums.StatutConflit`), `JournalConflitApiDto(Guid Id, string NomTable, Guid EnregistrementId, StatutConflitApi Statut, DateTime DetecteLe, DateTime? ResoluLe)`, `IJournalConflitRepository.ObtenirConflitsAsync(StatutConflitApi? filtre, CancellationToken ct)` → `Task<IReadOnlyList<JournalConflitApiDto>>`, `IJournalConflitRepository.ChangerStatutAsync(Guid id, StatutConflitApi nouveauStatut, CancellationToken ct)` → `Task`.

**Pas de test dédié à ce service HTTP** — même convention que `ServiceJournalAudit`/`ServicePresences`/`ServiceBulletins` (aucun des trois n'a de fichier de test propre dans ce client) : ce service est un mince wrapper `HttpClient` sans logique propre à tester ; il est exercé indirectement via `IJournalConflitRepository` + un faux dépôt dans les tests du ViewModel (Task 3). Vérification par compilation uniquement.

- [ ] **Step 1: Créer `IJournalConflitRepository.cs`**

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction de gestion des conflits de synchronisation, portée
/// aujourd'hui par <see cref="ServiceJournauxConflit"/> (appel HTTP réel) —
/// voir docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md.
/// V1 « Conflits » seulement : la Quarantaine (ChangementSortant) est hors
/// périmètre explicite (attend un LocalChangementSortantRepository côté
/// Client.Data, territoire de Sidikou).</summary>
public interface IJournalConflitRepository
{
    /// <summary>Liste les conflits de synchronisation de l'établissement du
    /// poste courant, filtrés par statut si précisé (null = tous).</summary>
    Task<IReadOnlyList<JournalConflitApiDto>> ObtenirConflitsAsync(StatutConflitApi? filtre, CancellationToken ct);

    /// <summary>Change le statut d'un conflit de synchronisation (boutons
    /// "Résoudre"/"Ignorer").</summary>
    Task ChangerStatutAsync(Guid id, StatutConflitApi nouveauStatut, CancellationToken ct);
}
```

- [ ] **Step 2: Créer `ServiceJournauxConflit.cs`**

```csharp
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Reproduit GenieSoft.Domain.Enums.StatutConflit (même ordre : la
/// sérialisation Json par défaut de l'Api est numérique, même convention que
/// StatutBulletinApi/StatutPresenceApi).</summary>
public enum StatutConflitApi
{
    Detecte,
    EnAnalyse,
    Resolu,
    Ignore,
}

/// <summary>Un conflit de synchronisation tel que renvoyé par GET
/// /api/journaux-conflit (voir GenieSoft.Application.JournauxConflit.Queries.
/// ObtenirJournauxConflit.JournalConflitDto). DonneesConflit/AppareilSource1Id/
/// AppareilSource2Id/ResoluParId ne sont volontairement PAS repris ici : cette
/// V1 ne les affiche jamais (voir la spec) — les champs JSON en trop du corps
/// de réponse réel sont simplement ignorés par la désérialisation.</summary>
public sealed record JournalConflitApiDto(
    Guid Id, string NomTable, Guid EnregistrementId, StatutConflitApi Statut, DateTime DetecteLe, DateTime? ResoluLe);

/// <summary>Corps de la requête POST /api/journaux-conflit/{id}/changer-statut.</summary>
public sealed record ChangerStatutConflitApiRequest(StatutConflitApi NouveauStatut);

/// <summary>Appelle les endpoints de gestion des conflits de synchronisation
/// de l'Api GénieSoft. Reste HTTP pour cette V1 : JournalConflit est déjà
/// synchronisé vers la base locale (EntitesSynchronisables) mais aucun
/// LocalJournalConflitRepository n'existe encore côté Client.Data (territoire
/// de Sidikou, voir la spec).</summary>
public sealed class ServiceJournauxConflit : ServiceApiBase, IJournalConflitRepository
{
    /// <summary>Liste les conflits de l'établissement du poste courant, filtrés par statut si précisé.</summary>
    /// <param name="filtre">Statut pour filtrer les résultats (optionnel — null renvoie tous les conflits).</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<JournalConflitApiDto>> ObtenirConflitsAsync(StatutConflitApi? filtre, CancellationToken ct)
    {
        var chemin = filtre is { } statut ? $"api/journaux-conflit?statut={statut}" : "api/journaux-conflit";
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, chemin);
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<JournalConflitApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Change le statut d'un conflit de synchronisation (Résoudre/Ignorer).</summary>
    /// <param name="id">Identifiant du conflit à modifier.</param>
    /// <param name="nouveauStatut">Le nouveau statut du conflit.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ChangerStatutAsync(Guid id, StatutConflitApi nouveauStatut, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/journaux-conflit/{id}/changer-statut");
        httpRequete.Content = JsonContent.Create(new ChangerStatutConflitApiRequest(nouveauStatut));
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
```

- [ ] **Step 3: Compiler**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`
Expected: 0 erreur.

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/IJournalConflitRepository.cs \
        src/GenieSoft.Client/GenieSoft.Client/Services/ServiceJournauxConflit.cs
git commit -m "feat(client): service HTTP des conflits de synchronisation (GET/POST api/journaux-conflit)"
```

---

### Task 2: Présentation d'une ligne — `FiltreStatutConflit`, `LibellesTablesConflit`, `AnomalieConflitLigne`

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/AnomalieConflitLigne.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/AnomalieConflitLigneTests.cs`

**Interfaces:**
- Consomme (Task 1) : `StatutConflitApi` (`GenieSoft.Client.Services`).
- Produit (consommé par la Task 3) : `FiltreStatutConflit` (enum : `Tous, Detecte, EnAnalyse, Resolu, Ignore`), `LibellesTablesConflit.ObtenirLibelle(string nomTable)` → `string`, `AnomalieConflitLigne` (classe observable, propriétés `Id` (Guid, get-only), `TableAffichee`/`EnregistrementIdAffiche`/`DetecteLeAffiche` (string, get-only), `Statut` (`StatutConflitApi`, mutable observable), `ResoluLeAffiche` (`string?`, mutable observable), `StatutAffiche`/`ActionsVisibles`/`EstDetecte`/`EstEnAnalyse`/`EstResolu`/`EstIgnore` (calculées), constructeur `(Guid id, string tableAffichee, string enregistrementIdAffiche, StatutConflitApi statut, string detecteLeAffiche, string? resoluLeAffiche)`).

- [ ] **Step 1: Écrire les tests qui échouent**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/AnomalieConflitLigneTests.cs` :

```csharp
using System;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre la table de correspondance nom_table -> libellé français
/// (LibellesTablesConflit) et les propriétés calculées d'AnomalieConflitLigne
/// — nouvel écran "Anomalies de synchronisation", voir
/// docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md.</summary>
public class LibellesTablesConflitTests
{
    [Theory]
    [InlineData("eleve", "Élève")]
    [InlineData("note", "Note")]
    [InlineData("presence", "Présence")]
    [InlineData("inscription", "Inscription")]
    [InlineData("classe", "Classe")]
    public void ObtenirLibelle_traduit_les_tables_connues(string nomTable, string libelleAttendu)
    {
        Assert.Equal(libelleAttendu, LibellesTablesConflit.ObtenirLibelle(nomTable));
    }

    /// <summary>"appareil" est une vraie table synchronisable (voir
    /// GenieSoft.Domain.Common.EntitesSynchronisables) mais volontairement
    /// absente de la table de correspondance : collapse honnête, elle doit
    /// s'afficher telle quelle plutôt que de lever une exception ou
    /// d'afficher un texte générique inventé.</summary>
    [Fact]
    public void ObtenirLibelle_retourne_le_nom_tel_quel_pour_une_table_absente_de_la_table_de_correspondance()
    {
        Assert.Equal("appareil", LibellesTablesConflit.ObtenirLibelle("appareil"));
    }
}

public class AnomalieConflitLigneTests
{
    private static AnomalieConflitLigne CreerLigne(StatutConflitApi statut) => new(
        Guid.NewGuid(), "Élève", Guid.NewGuid().ToString(), statut, "Aujourd'hui, 10:00", null);

    [Theory]
    [InlineData(StatutConflitApi.Detecte, true)]
    [InlineData(StatutConflitApi.EnAnalyse, true)]
    [InlineData(StatutConflitApi.Resolu, false)]
    [InlineData(StatutConflitApi.Ignore, false)]
    public void ActionsVisibles_seulement_pour_detecte_ou_en_analyse(StatutConflitApi statut, bool attenduVisible)
    {
        Assert.Equal(attenduVisible, CreerLigne(statut).ActionsVisibles);
    }

    [Fact]
    public void StatutAffiche_traduit_chaque_valeur_en_francais()
    {
        Assert.Equal("Détecté", CreerLigne(StatutConflitApi.Detecte).StatutAffiche);
        Assert.Equal("En analyse", CreerLigne(StatutConflitApi.EnAnalyse).StatutAffiche);
        Assert.Equal("Résolu", CreerLigne(StatutConflitApi.Resolu).StatutAffiche);
        Assert.Equal("Ignoré", CreerLigne(StatutConflitApi.Ignore).StatutAffiche);
    }

    [Fact]
    public void Changer_Statut_met_a_jour_StatutAffiche_et_ActionsVisibles()
    {
        var ligne = CreerLigne(StatutConflitApi.Detecte);
        Assert.True(ligne.ActionsVisibles);

        ligne.Statut = StatutConflitApi.Resolu;

        Assert.Equal("Résolu", ligne.StatutAffiche);
        Assert.False(ligne.ActionsVisibles);
        Assert.True(ligne.EstResolu);
        Assert.False(ligne.EstDetecte);
    }
}
```

- [ ] **Step 2: Lancer les tests pour vérifier qu'ils échouent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~LibellesTablesConflitTests|FullyQualifiedName~AnomalieConflitLigneTests"`
Expected: FAIL (compilation) — `LibellesTablesConflit`/`AnomalieConflitLigne`/`FiltreStatutConflit` n'existent pas encore.

- [ ] **Step 3: Créer `AnomalieConflitLigne.cs`**

```csharp
using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels;

/// <summary>Position du filtre par statut (chips "Tous"/"Détectés"/"En
/// analyse"/"Résolus"/"Ignorés" — voir
/// docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md).
/// "Tous" n'a pas d'équivalent dans StatutConflitApi (aucun filtre serveur
/// envoyé dans ce cas) — même patron que FiltreStatutEleve
/// (ElevesListeViewModel).</summary>
public enum FiltreStatutConflit { Tous, Detecte, EnAnalyse, Resolu, Ignore }

/// <summary>Traduit JournalConflitApiDto.NomTable (dérivé de
/// Type.Name.ToLowerInvariant() côté serveur, voir
/// GenieSoft.Domain.Common.EntitesSynchronisables — PAS un nom snake_case
/// avec underscores) en libellé français affichable. Sous-ensemble volontaire
/// des tables synchronisables les plus susceptibles de produire un conflit
/// réel (élèves, notes, présences, finances...) : toute table absente de
/// cette table de correspondance affiche NomTable tel quel (collapse
/// honnête, décision actée en spec — jamais d'exception, jamais de texte
/// générique inventé).</summary>
public static class LibellesTablesConflit
{
    private static readonly Dictionary<string, string> Libelles = new()
    {
        ["eleve"] = "Élève",
        ["note"] = "Note",
        ["presence"] = "Présence",
        ["inscription"] = "Inscription",
        ["paiement"] = "Paiement",
        ["classe"] = "Classe",
        ["enseignant"] = "Enseignant",
        ["utilisateur"] = "Utilisateur",
        ["evaluation"] = "Évaluation",
        ["bulletin"] = "Bulletin",
        ["tuteur"] = "Tuteur",
        ["echeancier"] = "Échéancier",
        ["recu"] = "Reçu",
        ["sanction"] = "Sanction",
        ["incidentdisciplinaire"] = "Incident disciplinaire",
        ["autorisationsortie"] = "Autorisation de sortie",
        ["documenteleve"] = "Document élève",
        ["affectationenseignant"] = "Affectation enseignant",
        ["matiere"] = "Matière",
        ["creneauedt"] = "Créneau d'emploi du temps",
    };

    public static string ObtenirLibelle(string nomTable) => Libelles.GetValueOrDefault(nomTable, nomTable);
}

/// <summary>Une ligne de conflit de synchronisation prête à l'affichage
/// (AnomaliesSynchronisationView) — projection de JournalConflitApiDto.
/// DonneesConflit/AppareilSourceXId ne sont jamais projetés ici : hors
/// périmètre explicite de cette V1 (pas d'écran de comparaison, voir la
/// spec). Mutable (Statut/ResoluLeAffiche) : ResoudreCommand/IgnorerCommand
/// (AnomaliesSynchronisationViewModel) mettent à jour la ligne concernée
/// après succès sans recharger toute la liste.</summary>
public sealed partial class AnomalieConflitLigne : ObservableObject
{
    public Guid Id { get; }
    public string TableAffichee { get; }
    public string EnregistrementIdAffiche { get; }
    public string DetecteLeAffiche { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatutAffiche))]
    [NotifyPropertyChangedFor(nameof(ActionsVisibles))]
    [NotifyPropertyChangedFor(nameof(EstDetecte))]
    [NotifyPropertyChangedFor(nameof(EstEnAnalyse))]
    [NotifyPropertyChangedFor(nameof(EstResolu))]
    [NotifyPropertyChangedFor(nameof(EstIgnore))]
    public partial StatutConflitApi Statut { get; set; }

    [ObservableProperty]
    public partial string? ResoluLeAffiche { get; set; }

    public string StatutAffiche => Statut switch
    {
        StatutConflitApi.Detecte => "Détecté",
        StatutConflitApi.EnAnalyse => "En analyse",
        StatutConflitApi.Resolu => "Résolu",
        StatutConflitApi.Ignore => "Ignoré",
        _ => Statut.ToString(),
    };

    /// <summary>Boutons "Résoudre"/"Ignorer" visibles seulement pour un
    /// conflit encore actionnable (Détecté/En analyse) — décision actée en
    /// spec.</summary>
    public bool ActionsVisibles => Statut is StatutConflitApi.Detecte or StatutConflitApi.EnAnalyse;

    public bool EstDetecte => Statut == StatutConflitApi.Detecte;
    public bool EstEnAnalyse => Statut == StatutConflitApi.EnAnalyse;
    public bool EstResolu => Statut == StatutConflitApi.Resolu;
    public bool EstIgnore => Statut == StatutConflitApi.Ignore;

    public AnomalieConflitLigne(
        Guid id, string tableAffichee, string enregistrementIdAffiche, StatutConflitApi statut,
        string detecteLeAffiche, string? resoluLeAffiche)
    {
        Id = id;
        TableAffichee = tableAffichee;
        EnregistrementIdAffiche = enregistrementIdAffiche;
        Statut = statut;
        DetecteLeAffiche = detecteLeAffiche;
        ResoluLeAffiche = resoluLeAffiche;
    }
}
```

- [ ] **Step 4: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~LibellesTablesConflitTests|FullyQualifiedName~AnomalieConflitLigneTests"`
Expected: PASS (10 tests : 5 `LibellesTablesConflitTests` + 5 `AnomalieConflitLigneTests`)

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/AnomalieConflitLigne.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/AnomalieConflitLigneTests.cs
git commit -m "feat(client): table de correspondance des tables + ligne d'affichage des conflits"
```

---

### Task 3: `AnomaliesSynchronisationViewModel` — chargement, filtre, actions Résoudre/Ignorer

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/AnomaliesSynchronisationViewModel.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/AnomaliesSynchronisationViewModelTests.cs`

**Interfaces:**
- Consomme (Task 1) : `IJournalConflitRepository`, `StatutConflitApi`, `JournalConflitApiDto`, `AppelApiEchoueException`, `ServiceJournauxConflit`. Consomme (Task 2) : `FiltreStatutConflit`, `LibellesTablesConflit.ObtenirLibelle`, `AnomalieConflitLigne`. Consomme `GenieSoft.Client.Controls.BreadcrumbItem`, `SessionUtilisateur.EstConnecte`.
- Produit (consommé par la Task 4) : `AnomaliesSynchronisationViewModel` avec `FilAriane` (`IReadOnlyList<BreadcrumbItem>`), `Lignes` (`ObservableCollection<AnomalieConflitLigne>`), `EstChargement`/`EstPret`/`EstVide` (bool), `ErreurChargement`/`ErreurAction` (`string?`), `FiltreStatut` (`FiltreStatutConflit`, observable), `ResoudreCommand`/`IgnorerCommand` (générées par `[RelayCommand]` à partir de `Resoudre(AnomalieConflitLigne)`/`Ignorer(AnomalieConflitLigne)`), constructeurs `()` et `(IJournalConflitRepository)`.

- [ ] **Step 1: Écrire les tests qui échouent**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/AnomaliesSynchronisationViewModelTests.cs` :

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre AnomaliesSynchronisationViewModel — nouvel écran, jamais
/// construit avant ce lot (voir
/// docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md).</summary>
public class AnomaliesSynchronisationViewModelTests
{
    private sealed class FakeJournalConflitRepository : IJournalConflitRepository
    {
        public IReadOnlyList<JournalConflitApiDto> Conflits { get; set; } = [];
        public Exception? EchecChargement { get; set; }
        public Exception? EchecChangementStatut { get; set; }
        public List<StatutConflitApi?> FiltresDemandes { get; } = [];
        public List<(Guid Id, StatutConflitApi Statut)> ChangementsDemandes { get; } = [];

        public Task<IReadOnlyList<JournalConflitApiDto>> ObtenirConflitsAsync(StatutConflitApi? filtre, CancellationToken ct)
        {
            FiltresDemandes.Add(filtre);
            if (EchecChargement is not null) throw EchecChargement;
            IReadOnlyList<JournalConflitApiDto> resultat = filtre is null
                ? Conflits
                : Conflits.Where(c => c.Statut == filtre).ToList();
            return Task.FromResult(resultat);
        }

        public Task ChangerStatutAsync(Guid id, StatutConflitApi nouveauStatut, CancellationToken ct)
        {
            ChangementsDemandes.Add((id, nouveauStatut));
            if (EchecChangementStatut is not null) throw EchecChangementStatut;
            return Task.CompletedTask;
        }
    }

    private static async Task AttendreChargementAsync(AnomaliesSynchronisationViewModel vm)
    {
        for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);
    }

    [Fact]
    public async Task Constructeur_charge_les_conflits_reels()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var idConflit = Guid.NewGuid();
            var idEnregistrement = Guid.NewGuid();
            var service = new FakeJournalConflitRepository
            {
                Conflits = [new JournalConflitApiDto(idConflit, "eleve", idEnregistrement, StatutConflitApi.Detecte, DateTime.UtcNow, null)],
            };
            var vm = new AnomaliesSynchronisationViewModel(service);
            await AttendreChargementAsync(vm);

            Assert.Null(vm.ErreurChargement);
            Assert.Single(vm.Lignes);
            Assert.Equal("Élève", vm.Lignes[0].TableAffichee);
            Assert.Equal(idEnregistrement.ToString(), vm.Lignes[0].EnregistrementIdAffiche);
            Assert.True(vm.Lignes[0].ActionsVisibles);
            Assert.Null(service.FiltresDemandes[0]);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Changer_de_filtre_recharge_avec_le_statut_choisi()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var service = new FakeJournalConflitRepository();
            var vm = new AnomaliesSynchronisationViewModel(service);
            await AttendreChargementAsync(vm);

            vm.FiltreStatut = FiltreStatutConflit.Resolu;
            await AttendreChargementAsync(vm);

            Assert.Equal(StatutConflitApi.Resolu, service.FiltresDemandes[^1]);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ResoudreCommand_change_le_statut_de_la_ligne_et_efface_lerreur()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var id = Guid.NewGuid();
            var service = new FakeJournalConflitRepository
            {
                Conflits = [new JournalConflitApiDto(id, "note", Guid.NewGuid(), StatutConflitApi.Detecte, DateTime.UtcNow, null)],
            };
            var vm = new AnomaliesSynchronisationViewModel(service);
            await AttendreChargementAsync(vm);
            var ligne = vm.Lignes[0];

            await vm.ResoudreCommand.ExecuteAsync(ligne);

            Assert.Equal((id, StatutConflitApi.Resolu), service.ChangementsDemandes[0]);
            Assert.Equal(StatutConflitApi.Resolu, ligne.Statut);
            Assert.False(ligne.ActionsVisibles);
            Assert.NotNull(ligne.ResoluLeAffiche);
            Assert.Null(vm.ErreurAction);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task IgnorerCommand_affiche_lerreur_du_serveur_en_cas_dechec()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var id = Guid.NewGuid();
            var service = new FakeJournalConflitRepository
            {
                Conflits = [new JournalConflitApiDto(id, "note", Guid.NewGuid(), StatutConflitApi.EnAnalyse, DateTime.UtcNow, null)],
                EchecChangementStatut = new AppelApiEchoueException("Vous n'avez pas la permission nécessaire pour cette action."),
            };
            var vm = new AnomaliesSynchronisationViewModel(service);
            await AttendreChargementAsync(vm);
            var ligne = vm.Lignes[0];

            await vm.IgnorerCommand.ExecuteAsync(ligne);

            Assert.Equal("Vous n'avez pas la permission nécessaire pour cette action.", vm.ErreurAction);
            Assert.Equal(StatutConflitApi.EnAnalyse, ligne.Statut);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Constructeur_affiche_lerreur_du_serveur()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var service = new FakeJournalConflitRepository { EchecChargement = new AppelApiEchoueException("Session expirée.") };
            var vm = new AnomaliesSynchronisationViewModel(service);
            await AttendreChargementAsync(vm);

            Assert.Equal("Session expirée.", vm.ErreurChargement);
            Assert.Empty(vm.Lignes);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Constructeur_refuse_sans_session_ouverte()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = new AnomaliesSynchronisationViewModel(new FakeJournalConflitRepository());
            await AttendreChargementAsync(vm);

            Assert.Equal("Vous devez être connecté pour consulter les anomalies de synchronisation.", vm.ErreurChargement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}
```

- [ ] **Step 2: Lancer les tests pour vérifier qu'ils échouent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~AnomaliesSynchronisationViewModelTests"`
Expected: FAIL (compilation) — `AnomaliesSynchronisationViewModel` n'existe pas encore.

- [ ] **Step 3: Créer `AnomaliesSynchronisationViewModel.cs`**

```csharp
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels;

/// <summary>
/// Alimente AnomaliesSynchronisationView : la visibilité des conflits de
/// synchronisation (JournalConflit, GET/POST api/journaux-conflit) — nouvel
/// écran, coquille jamais construite avant ce lot (voir
/// docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md).
/// V1 "Conflits" seulement : la Quarantaine (ChangementSortant) attend un
/// LocalChangementSortantRepository côté Sidikou, hors périmètre explicite.
/// Écran sidebar direct (groupe "Système"), sans navigation paramétrée
/// entrante — même patron double constructeur/chargement asynchrone au
/// constructeur que TableauDeBordEnseignantViewModel. Le changement de filtre
/// redemande à l'Api (le paramètre ?statut= existe précisément pour ça)
/// plutôt que de filtrer localement une liste déjà chargée.
/// </summary>
public partial class AnomaliesSynchronisationViewModel : ViewModelBase
{
    private readonly IJournalConflitRepository _serviceJournauxConflit;

    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Système", false),
        new("Anomalies de synchronisation", true),
    ];

    public ObservableCollection<AnomalieConflitLigne> Lignes { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(EstVide))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(EstVide))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool EstVide => EstPret && Lignes.Count == 0;

    /// <summary>Message d'échec de la dernière action Résoudre/Ignorer —
    /// distinct d'<see cref="ErreurChargement"/> pour qu'un échec d'action ne
    /// masque jamais la liste déjà affichée.</summary>
    [ObservableProperty]
    public partial string? ErreurAction { get; set; }

    [ObservableProperty]
    public partial FiltreStatutConflit FiltreStatut { get; set; } = FiltreStatutConflit.Tous;

    public AnomaliesSynchronisationViewModel() : this(new ServiceJournauxConflit())
    {
    }

    public AnomaliesSynchronisationViewModel(IJournalConflitRepository serviceJournauxConflit)
    {
        _serviceJournauxConflit = serviceJournauxConflit;

        _ = ChargerConflitsAsync();
    }

    partial void OnFiltreStatutChanged(FiltreStatutConflit value) => _ = ChargerConflitsAsync();

    private async Task ChargerConflitsAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter les anomalies de synchronisation.";
            EstChargement = false;
            return;
        }

        try
        {
            var filtreApi = VersFiltreApi(FiltreStatut);
            var conflits = await _serviceJournauxConflit.ObtenirConflitsAsync(filtreApi, CancellationToken.None);
            Lignes.Clear();
            foreach (var conflit in conflits) Lignes.Add(Projeter(conflit));
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
        }
        finally
        {
            EstChargement = false;
        }
    }

    private static StatutConflitApi? VersFiltreApi(FiltreStatutConflit filtre) => filtre switch
    {
        FiltreStatutConflit.Detecte => StatutConflitApi.Detecte,
        FiltreStatutConflit.EnAnalyse => StatutConflitApi.EnAnalyse,
        FiltreStatutConflit.Resolu => StatutConflitApi.Resolu,
        FiltreStatutConflit.Ignore => StatutConflitApi.Ignore,
        _ => null,
    };

    private static AnomalieConflitLigne Projeter(JournalConflitApiDto dto) => new(
        dto.Id, LibellesTablesConflit.ObtenirLibelle(dto.NomTable), dto.EnregistrementId.ToString(),
        dto.Statut, FormaterDate(dto.DetecteLe), dto.ResoluLe is { } resoluLe ? FormaterDate(resoluLe) : null);

    private static string FormaterDate(DateTime date)
    {
        var local = date.ToLocalTime();
        var aujourdHui = DateTime.Today;
        if (local.Date == aujourdHui) return $"Aujourd'hui, {local:HH:mm}";
        if (local.Date == aujourdHui.AddDays(-1)) return $"Hier, {local:HH:mm}";
        return local.ToString("dd/MM/yyyy HH:mm");
    }

    /// <summary>"Résoudre" d'une ligne encore actionnable (Détecté/En
    /// analyse) — voir AnomalieConflitLigne.ActionsVisibles.</summary>
    [RelayCommand]
    private Task Resoudre(AnomalieConflitLigne ligne) => ChangerStatutAsync(ligne, StatutConflitApi.Resolu);

    /// <summary>"Ignorer" d'une ligne encore actionnable.</summary>
    [RelayCommand]
    private Task Ignorer(AnomalieConflitLigne ligne) => ChangerStatutAsync(ligne, StatutConflitApi.Ignore);

    private async Task ChangerStatutAsync(AnomalieConflitLigne ligne, StatutConflitApi nouveauStatut)
    {
        try
        {
            await _serviceJournauxConflit.ChangerStatutAsync(ligne.Id, nouveauStatut, CancellationToken.None);
            ligne.Statut = nouveauStatut;
            ligne.ResoluLeAffiche = FormaterDate(DateTime.UtcNow);
            ErreurAction = null;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurAction = ex.Message;
        }
    }
}
```

- [ ] **Step 4: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~AnomaliesSynchronisationViewModelTests"`
Expected: PASS (6 tests)

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/AnomaliesSynchronisationViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/AnomaliesSynchronisationViewModelTests.cs
git commit -m "feat(client): AnomaliesSynchronisationViewModel (chargement, filtre par statut, Résoudre/Ignorer)"
```

---

### Task 4: `AnomaliesSynchronisationView.axaml` — transcription XAML

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Views/AnomaliesSynchronisationView.axaml`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Views/AnomaliesSynchronisationView.axaml.cs`

**Interfaces:**
- Consomme (Tasks 2-3, noms exacts) : `FilAriane` (`IReadOnlyList<BreadcrumbItem>`), `Lignes` (`ObservableCollection<AnomalieConflitLigne>`, champs `TableAffichee`/`EnregistrementIdAffiche`/`StatutAffiche`/`DetecteLeAffiche`/`ResoluLeAffiche`/`ActionsVisibles`/`EstDetecte`/`EstEnAnalyse`/`EstResolu`/`EstIgnore`), `EstChargement`/`EstPret`/`EstVide` (bool), `ErreurChargement`/`ErreurAction` (`string?`), `FiltreStatut` (`FiltreStatutConflit`), `ResoudreCommand`/`IgnorerCommand`.

**Pas de test dédié** (transcription XAML pure, même convention que `JournalAuditView`/`TableauDeBordEnseignantView`) — vérification par compilation.

- [ ] **Step 1: Créer `AnomaliesSynchronisationView.axaml.cs`**

```csharp
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views;

public partial class AnomaliesSynchronisationView : UserControl
{
    public AnomaliesSynchronisationView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
```

- [ ] **Step 2: Créer `AnomaliesSynchronisationView.axaml`**

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:controls="using:GenieSoft.Client.Controls"
             xmlns:vm="using:GenieSoft.Client.ViewModels"
             xmlns:local="using:GenieSoft.Client.Converters"
             xmlns:convBase="clr-namespace:Avalonia.Data.Converters;assembly=Avalonia.Base"
             x:Class="GenieSoft.Client.Views.AnomaliesSynchronisationView"
             x:DataType="vm:AnomaliesSynchronisationViewModel">
  <!-- Nouvel écran (2026-09-24, voir
       docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md) :
       visibilité des conflits de synchronisation (JournalConflit), V1
       "Conflits" seulement — la Quarantaine (ChangementSortant) attend un
       repository local côté Sidikou, hors périmètre. DonneesConflit/
       AppareilSourceXId ne sont jamais affichés (pas d'écran de comparaison
       en V1). Faite pour être enveloppée dans un AppShell
       NavActif="anomalies-synchronisation" (voir MainViewModel.Ecrans),
       jamais affichée seule. -->
  <UserControl.DataContext>
    <vm:AnomaliesSynchronisationViewModel />
  </UserControl.DataContext>

  <UserControl.Resources>
    <!-- Ligne du tableau, un seul DataTemplate consommé par l'ItemsControl
         plus bas — même patron que GabaritLigneJournal (JournalAuditView). -->
    <DataTemplate x:Key="GabaritLigneConflit" DataType="vm:AnomalieConflitLigne">
      <Border Height="{DynamicResource RowHeightComfortable}"
              BorderBrush="{DynamicResource LineBrush}"
              BorderThickness="0,0,0,1">
        <Grid ColumnDefinitions="1.6*,2*,1.3*,1.4*,1.4*,1.6*">

          <Border Grid.Column="0" VerticalAlignment="Center">
            <Border.Padding>
              <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnPaddingHorizontal}" ConverterParameter="Space4" />
            </Border.Padding>
            <TextBlock Classes="truncate" Text="{Binding TableAffichee}" FontWeight="{DynamicResource WeightMedium}" />
          </Border>

          <Border Grid.Column="1" VerticalAlignment="Center">
            <Border.Padding>
              <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnPaddingHorizontal}" ConverterParameter="Space4" />
            </Border.Padding>
            <TextBlock Classes="truncate" Text="{Binding EnregistrementIdAffiche}" Foreground="{DynamicResource InkMutedBrush}" />
          </Border>

          <Border Grid.Column="2" VerticalAlignment="Center" HorizontalAlignment="Left">
            <Border.Padding>
              <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnPaddingHorizontal}" ConverterParameter="Space4" />
            </Border.Padding>
            <controls:Badge Classes.warn="{Binding EstDetecte}"
                            Classes.info="{Binding EstEnAnalyse}"
                            Classes.success="{Binding EstResolu}"
                            Classes.neutral="{Binding EstIgnore}"
                            Content="{Binding StatutAffiche}" />
          </Border>

          <Border Grid.Column="3" VerticalAlignment="Center">
            <Border.Padding>
              <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnPaddingHorizontal}" ConverterParameter="Space4" />
            </Border.Padding>
            <TextBlock Classes="truncate" Text="{Binding DetecteLeAffiche}" Foreground="{DynamicResource InkMutedBrush}" />
          </Border>

          <Border Grid.Column="4" VerticalAlignment="Center">
            <Border.Padding>
              <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnPaddingHorizontal}" ConverterParameter="Space4" />
            </Border.Padding>
            <TextBlock Classes="truncate" Text="{Binding ResoluLeAffiche}" Foreground="{DynamicResource InkMutedBrush}" />
          </Border>

          <Border Grid.Column="5" VerticalAlignment="Center" HorizontalAlignment="Right">
            <Border.Padding>
              <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnPaddingHorizontal}" ConverterParameter="Space4" />
            </Border.Padding>
            <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}" IsVisible="{Binding ActionsVisibles}">
              <Button Classes="secondary sm"
                      Command="{Binding ((vm:AnomaliesSynchronisationViewModel)DataContext).ResoudreCommand, ElementName=ListeConflits}"
                      CommandParameter="{Binding}">
                <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space1}">
                  <controls:Icon Data="{DynamicResource IconCheck}" Size="{DynamicResource IconSm}" />
                  <TextBlock Text="Résoudre" />
                </StackPanel>
              </Button>
              <Button Classes="ghost sm"
                      Command="{Binding ((vm:AnomaliesSynchronisationViewModel)DataContext).IgnorerCommand, ElementName=ListeConflits}"
                      CommandParameter="{Binding}">
                <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space1}">
                  <controls:Icon Data="{DynamicResource IconEyeOff}" Size="{DynamicResource IconSm}" />
                  <TextBlock Text="Ignorer" />
                </StackPanel>
              </Button>
            </StackPanel>
          </Border>
        </Grid>
      </Border>
    </DataTemplate>
  </UserControl.Resources>

  <ScrollViewer>
    <Border MaxWidth="{DynamicResource ContentMax}" HorizontalAlignment="Center">
      <Border.Padding>
        <Binding RelativeSource="{RelativeSource Self}"
                 Converter="{StaticResource RessourcesEnPaddingHorizontalHautBas}"
                 ConverterParameter="Space8,Space6,Space24" />
      </Border.Padding>
      <StackPanel>

        <controls:Breadcrumb Items="{Binding FilAriane}">
          <controls:Breadcrumb.Margin>
            <Binding RelativeSource="{RelativeSource Self}"
                     Converter="{StaticResource RessourceEnMargeBasse}"
                     ConverterParameter="Space2" />
          </controls:Breadcrumb.Margin>
        </controls:Breadcrumb>

        <controls:PageHeader Title="Anomalies de synchronisation">
          <controls:PageHeader.Eyebrow>
            <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
              <controls:Icon Data="{DynamicResource IconAlertTriangle}" Size="{DynamicResource IconSm}" />
              <TextBlock VerticalAlignment="Center">
                <TextBlock.Text>
                  <MultiBinding StringFormat="{}{0} conflit(s)">
                    <Binding Path="Lignes.Count" />
                  </MultiBinding>
                </TextBlock.Text>
              </TextBlock>
            </StackPanel>
          </controls:PageHeader.Eyebrow>
        </controls:PageHeader>

        <controls:Banner Classes="danger"
                          IsVisible="{Binding ErreurChargement, Converter={x:Static convBase:ObjectConverters.IsNotNull}}"
                          Icon="{DynamicResource IconAlertCircle}"
                          Text="{Binding ErreurChargement}">
          <controls:Banner.Margin>
            <Binding RelativeSource="{RelativeSource Self}"
                     Converter="{StaticResource RessourceEnMargeBasse}"
                     ConverterParameter="Space4" />
          </controls:Banner.Margin>
        </controls:Banner>

        <controls:Banner Classes="danger"
                          IsVisible="{Binding ErreurAction, Converter={x:Static convBase:ObjectConverters.IsNotNull}}"
                          Icon="{DynamicResource IconAlertCircle}"
                          Text="{Binding ErreurAction}">
          <controls:Banner.Margin>
            <Binding RelativeSource="{RelativeSource Self}"
                     Converter="{StaticResource RessourceEnMargeBasse}"
                     ConverterParameter="Space4" />
          </controls:Banner.Margin>
        </controls:Banner>

        <!-- Chips de filtre par statut — RadioButton.segment, même patron que
             ElevesListeView.axaml (FiltreStatutEleve/EnumEgalConverter). -->
        <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
          <StackPanel.Margin>
            <Binding RelativeSource="{RelativeSource Self}"
                     Converter="{StaticResource RessourceEnMargeBasse}"
                     ConverterParameter="Space4" />
          </StackPanel.Margin>
          <RadioButton GroupName="FiltreStatutConflit" Classes="segment" Content="Tous"
                       IsChecked="{Binding FiltreStatut, Converter={x:Static local:EnumEgalConverter.Instance}, ConverterParameter={x:Static vm:FiltreStatutConflit.Tous}}" />
          <RadioButton GroupName="FiltreStatutConflit" Classes="segment" Content="Détectés"
                       IsChecked="{Binding FiltreStatut, Converter={x:Static local:EnumEgalConverter.Instance}, ConverterParameter={x:Static vm:FiltreStatutConflit.Detecte}}" />
          <RadioButton GroupName="FiltreStatutConflit" Classes="segment" Content="En analyse"
                       IsChecked="{Binding FiltreStatut, Converter={x:Static local:EnumEgalConverter.Instance}, ConverterParameter={x:Static vm:FiltreStatutConflit.EnAnalyse}}" />
          <RadioButton GroupName="FiltreStatutConflit" Classes="segment" Content="Résolus"
                       IsChecked="{Binding FiltreStatut, Converter={x:Static local:EnumEgalConverter.Instance}, ConverterParameter={x:Static vm:FiltreStatutConflit.Resolu}}" />
          <RadioButton GroupName="FiltreStatutConflit" Classes="segment" Content="Ignorés"
                       IsChecked="{Binding FiltreStatut, Converter={x:Static local:EnumEgalConverter.Instance}, ConverterParameter={x:Static vm:FiltreStatutConflit.Ignore}}" />
        </StackPanel>

        <TextBlock Classes="small" Text="Aucune anomalie de synchronisation." IsVisible="{Binding EstVide}">
          <TextBlock.Margin>
            <Binding RelativeSource="{RelativeSource Self}"
                     Converter="{StaticResource RessourceEnMargeBasse}"
                     ConverterParameter="Space4" />
          </TextBlock.Margin>
        </TextBlock>

        <Border MinWidth="{DynamicResource TableMinW}"
                Background="{DynamicResource SurfaceBrush}"
                BorderBrush="{DynamicResource LineBrush}"
                BorderThickness="1"
                CornerRadius="{DynamicResource RadiusCard}"
                ClipToBounds="True"
                IsVisible="{Binding EstPret}">
          <StackPanel>

            <Border Background="{DynamicResource SurfaceSunkenBrush}"
                    BorderBrush="{DynamicResource LineBrush}"
                    BorderThickness="0,0,0,1"
                    Height="{DynamicResource RowHeightHeader}">
              <Grid ColumnDefinitions="1.6*,2*,1.3*,1.4*,1.4*,1.6*">
                <Border Grid.Column="0" VerticalAlignment="Center">
                  <Border.Padding>
                    <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnPaddingHorizontal}" ConverterParameter="Space4" />
                  </Border.Padding>
                  <TextBlock Text="Table" FontSize="{DynamicResource TextXs}" FontWeight="{DynamicResource WeightSemibold}" Foreground="{DynamicResource InkMutedBrush}" />
                </Border>
                <Border Grid.Column="1" VerticalAlignment="Center">
                  <Border.Padding>
                    <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnPaddingHorizontal}" ConverterParameter="Space4" />
                  </Border.Padding>
                  <TextBlock Text="Enregistrement" FontSize="{DynamicResource TextXs}" FontWeight="{DynamicResource WeightSemibold}" Foreground="{DynamicResource InkMutedBrush}" />
                </Border>
                <Border Grid.Column="2" VerticalAlignment="Center">
                  <Border.Padding>
                    <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnPaddingHorizontal}" ConverterParameter="Space4" />
                  </Border.Padding>
                  <TextBlock Text="Statut" FontSize="{DynamicResource TextXs}" FontWeight="{DynamicResource WeightSemibold}" Foreground="{DynamicResource InkMutedBrush}" />
                </Border>
                <Border Grid.Column="3" VerticalAlignment="Center">
                  <Border.Padding>
                    <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnPaddingHorizontal}" ConverterParameter="Space4" />
                  </Border.Padding>
                  <TextBlock Text="Détecté le" FontSize="{DynamicResource TextXs}" FontWeight="{DynamicResource WeightSemibold}" Foreground="{DynamicResource InkMutedBrush}" />
                </Border>
                <Border Grid.Column="4" VerticalAlignment="Center">
                  <Border.Padding>
                    <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnPaddingHorizontal}" ConverterParameter="Space4" />
                  </Border.Padding>
                  <TextBlock Text="Résolu le" FontSize="{DynamicResource TextXs}" FontWeight="{DynamicResource WeightSemibold}" Foreground="{DynamicResource InkMutedBrush}" />
                </Border>
                <Border Grid.Column="5" VerticalAlignment="Center" HorizontalAlignment="Right">
                  <Border.Padding>
                    <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnPaddingHorizontal}" ConverterParameter="Space4" />
                  </Border.Padding>
                  <TextBlock Text="Actions" FontSize="{DynamicResource TextXs}" FontWeight="{DynamicResource WeightSemibold}" Foreground="{DynamicResource InkMutedBrush}" />
                </Border>
              </Grid>
            </Border>

            <ItemsControl x:Name="ListeConflits" ItemsSource="{Binding Lignes}" ItemTemplate="{StaticResource GabaritLigneConflit}" />
          </StackPanel>
        </Border>

      </StackPanel>
    </Border>
  </ScrollViewer>
</UserControl>
```

- [ ] **Step 3: Compiler**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`
Expected: 0 erreur. Comme pour les écrans précédents, les bindings Avalonia ne sont pas compilés dans ce projet — une erreur de nom de propriété ne ferait donc PAS échouer ce build, seulement le rendu à l'exécution (vérification manuelle recommandée à la Task 5, une fois l'écran atteignable depuis le sélecteur de démonstration).

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Views/AnomaliesSynchronisationView.axaml \
        src/GenieSoft.Client/GenieSoft.Client/Views/AnomaliesSynchronisationView.axaml.cs
git commit -m "feat(client): AnomaliesSynchronisationView (transcription XAML)"
```

---

### Task 5: Entrée sidebar — `AppShell.cs` (groupe « Système ») + `MainViewModel.cs`

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Controls/AppShell.cs:128-132` (groupe `"Système"` de `GroupesParDefaut`)
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs:200` (fin de l'initialiseur de `Ecrans`, juste après l'entrée `"Paramètres"`)
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs:275` (dans l'initialiseur de `_ecranParCleNav`, juste après `["parametres"] = TrouverEcran("Paramètres"),`)

**Interfaces:**
- Consomme (Task 4) : `AnomaliesSynchronisationView` (`GenieSoft.Client.Views`, déjà dans le `using GenieSoft.Client.Views;` existant de `MainViewModel.cs:9` — aucun nouveau `using` requis).

**Pas de test dédié** (câblage pur, même convention que les autres entrées de `GroupesParDefaut`/`Ecrans`/`_ecranParCleNav` — aucune n'a de test dédié dans ce client). Vérification par compilation.

- [ ] **Step 1: Ajouter l'item de sidebar dans `AppShell.cs`**

Dans `AppShell.cs`, remplacer le groupe `"Système"` :

```csharp
        new("Système",
        [
            new("utilisateurs", "Utilisateurs", "IconKey"),
            new("parametres", "Paramètres", "IconSliders"),
        ]),
```

par :

```csharp
        new("Système",
        [
            new("utilisateurs", "Utilisateurs", "IconKey"),
            new("parametres", "Paramètres", "IconSliders"),
            // Nouvel écran (2026-09-24, voir
            // docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md) :
            // visibilité des conflits de synchronisation (JournalConflit).
            // V1 "Conflits" seulement — la Quarantaine (ChangementSortant)
            // attend un repository local côté Sidikou.
            new("anomalies-synchronisation", "Anomalies de synchronisation", "IconAlertTriangle"),
        ]),
```

- [ ] **Step 2: Ajouter l'entrée dans `MainViewModel.Ecrans`**

Dans `MainViewModel.cs`, remplacer :

```csharp
        new("Paramètres", () => new AppShell { NavActif = "parametres", Content = new ParametresView() }),
    ];
```

par :

```csharp
        new("Paramètres", () => new AppShell { NavActif = "parametres", Content = new ParametresView() }),
        // Nouvel écran (2026-09-24, voir
        // docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md) :
        // "anomalies-synchronisation" est un vrai item de nav dédié
        // (AppShell.GroupesParDefaut, groupe "Système"), même convention que
        // "Présences"/"Notes & bulletins"/"Examens nationaux"/"Finances"/
        // "Statistiques"/"Documents"/"Paramètres" ci-dessus. V1 "Conflits"
        // seulement — la Quarantaine (ChangementSortant) attend un
        // repository local côté Sidikou.
        new("Anomalies de synchronisation", () => new AppShell { NavActif = "anomalies-synchronisation", Content = new AnomaliesSynchronisationView() }),
    ];
```

- [ ] **Step 3: Ajouter la clé de navigation dans `_ecranParCleNav`**

Dans `MainViewModel.cs`, remplacer :

```csharp
            ["parametres"] = TrouverEcran("Paramètres"),
            // Rebranchement du 2026-09-21 (refonte Paramètres) : le bouton
```

par :

```csharp
            ["parametres"] = TrouverEcran("Paramètres"),
            ["anomalies-synchronisation"] = TrouverEcran("Anomalies de synchronisation"),
            // Rebranchement du 2026-09-21 (refonte Paramètres) : le bouton
```

- [ ] **Step 4: Compiler**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`
Expected: 0 erreur.

- [ ] **Step 5: Lancer toute la suite de tests du client pour vérifier l'absence de régression**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`
Expected: tous les tests déjà existants + les 16 nouveaux (Tasks 2-3) passent (aucune régression sur `MainViewModel`/`AppShell`, non couverts par des tests dédiés mais dont la compilation garantit la cohérence des clés).

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Controls/AppShell.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs
git commit -m "feat(client): item de sidebar « Anomalies de synchronisation » (groupe Système)"
```

---

### Task 6: Documentation RAPPORT.md + vérification finale

**Files:**
- Modify: `RAPPORT.md`

- [ ] **Step 1: Lancer toute la suite de tests une dernière fois**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`
Expected: noter le compte exact réussi/échoué/ignoré (comparer aux échecs intermittents déjà connus, §14.4/§15.3 de RAPPORT.md — confirmer qu'aucun nouvel échec n'est apparu).

- [ ] **Step 2: Vérifier manuellement l'écran dans le sélecteur de démonstration, si l'environnement le permet**

Lancer le client (`dotnet run --project src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`, ou toute autre méthode déjà établie dans ce projet), sélectionner « Anomalies de synchronisation » dans le sélecteur de démonstration (`MainViewModel.Ecrans`), confirmer que l'écran s'affiche dans l'AppShell avec l'item de sidebar « Anomalies de synchronisation » surligné dans le groupe « Système », que les chips de filtre changent la liste, et que les boutons Résoudre/Ignorer apparaissent seulement sur les lignes Détecté/En analyse. Si l'environnement ne permet pas de lancer l'application graphique, noter cette limite plutôt que de l'affirmer sans preuve.

- [ ] **Step 3: Ajouter une nouvelle section à `RAPPORT.md`**

Ajouter, à la toute fin de `RAPPORT.md` (après la section 18 existante), une nouvelle section numérotée suivant l'ordre chronologique déjà en place :

```markdown
## 19. Anomalies de synchronisation — nouvel écran, V1 Conflits (2026-09-24)

### 19.1 Contexte

Recommandation actée en §8.3/§10.4 : fusionner en un seul écran « Anomalies de
synchronisation » la visibilité des conflits (`JournalConflit`) et de la
quarantaine (`ChangementSortant`). Coquille jamais conçue ni construite avant
ce lot — voir la spec validée
`docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md` et le
plan `docs/superpowers/plans/2026-09-24-anomalies-synchronisation.md`.

### 19.2 Décisions de conception (actées en spec)

- V1 = **Conflits seulement**. Les conflits (`JournalConflit`) étaient déjà
  100 % fonctionnels côté serveur (`GET/POST api/journaux-conflit`, permissions
  `journal_conflit.consulter`/`journal_conflit.changer_statut`) mais jamais
  câblés côté client.
- La **Quarantaine** (`ChangementSortant`) reste hors périmètre : aucun
  repository ne l'expose encore (ni HTTP par design, ni local — pas de
  `LocalChangementSortantRepository` côté `Client.Data`, territoire de
  Sidikou). Signalée comme demande ponctuelle, pas un blocage.
- `DonneesConflit`/`AppareilSource1Id`/`AppareilSource2Id` ne sont jamais
  affichés en V1 (champ technique JSON brut, pas de valeur ajoutée sans écran
  de comparaison dédié, hors périmètre).
- Table de correspondance `nom_table` → libellé français (sous-ensemble
  curaté des tables synchronisables les plus susceptibles de produire un
  conflit réel) : toute table absente affiche `NomTable` tel quel (collapse
  honnête).
- Reste HTTP pour cette V1 : `JournalConflit` est déjà synchronisé vers la
  base locale (`EntitesSynchronisables`) mais aucun
  `LocalJournalConflitRepository` n'existe encore côté `Client.Data`.

### 19.3 Fichiers concernés (Tasks 1 à 6, commits <premier commit>..<dernier commit>)

- `src/GenieSoft.Client/GenieSoft.Client/Services/IJournalConflitRepository.cs` (créé)
- `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceJournauxConflit.cs` (créé)
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/AnomalieConflitLigne.cs` (créé)
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/AnomaliesSynchronisationViewModel.cs` (créé)
- `src/GenieSoft.Client/GenieSoft.Client/Views/AnomaliesSynchronisationView.axaml` (+ `.axaml.cs`, créés)
- `src/GenieSoft.Client/GenieSoft.Client/Controls/AppShell.cs` (modifié — groupe « Système »)
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs` (modifié — `Ecrans`/`_ecranParCleNav`)
- `src/GenieSoft.Client/GenieSoft.Client.Tests/AnomalieConflitLigneTests.cs` (créé)
- `src/GenieSoft.Client/GenieSoft.Client.Tests/AnomaliesSynchronisationViewModelTests.cs` (créé)

### 19.4 Résultat des tests

<compléter avec le compte exact obtenu à l'étape 1 ci-dessus>

### 19.5 État final

Écran atteignable depuis la sidebar (groupe « Système ») et le sélecteur de
démonstration. Quarantaine explicitement hors périmètre — prochaine étape :
demander à Sidikou `LocalChangementSortantRepository`, puis étendre cet écran
en V2.
```

- [ ] **Step 4: Commit**

```bash
git add RAPPORT.md
git commit -m "docs: documente le nouvel écran Anomalies de synchronisation (V1 Conflits) en RAPPORT.md"
```
