# Indicateur hors-ligne + catalogue d'erreurs (Phase 3) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Câbler un indicateur d'état de synchro réel (pied de sidebar déjà présent visuellement mais jamais branché) et poser un catalogue d'erreurs central pour les futurs écrans, sans retoucher l'existant.

**Architecture:** Deux classes statiques indépendantes dans `GenieSoft.Client.Services` — `EtatSynchronisation` (état + événement, même patron que `SessionUtilisateur` déjà dans le code) mis à jour par `ServiceSynchronisationArrierePlan` et projeté par `AppShell` (2 `DirectProperty`, câblées dans son template déjà existant) ; `TraducteurErreurs` (fonction pure de mapping) prête à l'emploi pour les prochains écrans.

**Tech Stack:** C# / .NET 10 (Avalonia UI, `GenieSoft.Client`), CommunityToolkit.Mvvm, xUnit.

**Spec:** `docs/superpowers/specs/2026-09-23-indicateur-hors-ligne-catalogue-erreurs-design.md`

## Global Constraints

- Nommage français partout (classes, méthodes, variables) — cohérent avec l'existant.
- Aucun conteneur d'injection de dépendances côté client : chaque service/ViewModel compose ses propres dépendances (`new EtatSynchronisation` n'existe pas, c'est une classe **statique**, pas instanciée).
- TDD sur la logique métier réelle (`EtatSynchronisation`, `TraducteurErreurs`) — **pas** sur la projection visuelle d'`AppShell` (même convention que `ProjeterGroupes`, jamais testé directement).
- Le catalogue d'erreurs (`TraducteurErreurs`) ne retouche **aucun** écran/ViewModel existant dans ce plan — seulement le mécanisme, prêt pour de futurs appels.
- L'indicateur a exactement 3 états (Synchronisé / Hors ligne / Jamais synchronisé) — pas de vérification réseau séparée, pas d'état "en cours", pas de compteur de changements en attente.
- `EtatSynchronisation.DerniereSynchroReussieLe` est stocké en **UTC** ; la conversion `.ToLocalTime()` n'a lieu qu'à la projection dans `AppShell`, jamais ailleurs.
- `AppShell` est recréé à **chaque navigation** (`new AppShell { ... }` dans `MainViewModel.Ecrans`) : toute donnée qu'il affiche doit venir d'un état partagé lu à la (re)construction, et tout abonnement à un événement statique doit être désabonné dans `OnDetachedFromVisualTree` — sinon fuite mémoire sur une session longue.

---

### Task 1: `EtatSynchronisation` — état statique de synchro

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/EtatSynchronisation.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/EtatSynchronisationTests.cs`

**Interfaces:**
- Produces (utilisé par les Tasks 3 et 4) :
  - `static bool? EtatSynchronisation.DernierCycleReussi { get; }`
  - `static DateTime? EtatSynchronisation.DerniereSynchroReussieLe { get; }` (UTC)
  - `static event EventHandler? EtatSynchronisation.Changed;`
  - `static void EtatSynchronisation.EnregistrerReussite(DateTime maintenant)`
  - `static void EtatSynchronisation.EnregistrerEchec()`
  - `static void EtatSynchronisation.Reinitialiser()` (tests uniquement)

- [ ] **Step 1: Écrire les tests, en échec**

```csharp
using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

public class EtatSynchronisationTests
{
    [Fact]
    public void Etat_initial_est_jamais_synchronise()
    {
        EtatSynchronisation.Reinitialiser();

        Assert.Null(EtatSynchronisation.DernierCycleReussi);
        Assert.Null(EtatSynchronisation.DerniereSynchroReussieLe);
    }

    [Fact]
    public void EnregistrerReussite_pose_le_succes_et_lhorodatage()
    {
        EtatSynchronisation.Reinitialiser();
        var maintenant = new DateTime(2026, 9, 23, 10, 32, 0, DateTimeKind.Utc);

        EtatSynchronisation.EnregistrerReussite(maintenant);

        try
        {
            Assert.True(EtatSynchronisation.DernierCycleReussi);
            Assert.Equal(maintenant, EtatSynchronisation.DerniereSynchroReussieLe);
        }
        finally
        {
            EtatSynchronisation.Reinitialiser();
        }
    }

    [Fact]
    public void EnregistrerEchec_pose_lechec_sans_toucher_au_dernier_horodatage_reussi()
    {
        EtatSynchronisation.Reinitialiser();
        var dernierSucces = new DateTime(2026, 9, 23, 9, 0, 0, DateTimeKind.Utc);
        EtatSynchronisation.EnregistrerReussite(dernierSucces);

        EtatSynchronisation.EnregistrerEchec();

        try
        {
            Assert.False(EtatSynchronisation.DernierCycleReussi);
            Assert.Equal(dernierSucces, EtatSynchronisation.DerniereSynchroReussieLe);
        }
        finally
        {
            EtatSynchronisation.Reinitialiser();
        }
    }

    [Fact]
    public void EnregistrerReussite_leve_Changed()
    {
        EtatSynchronisation.Reinitialiser();
        var leve = false;
        EtatSynchronisation.Changed += (_, _) => leve = true;

        try
        {
            EtatSynchronisation.EnregistrerReussite(DateTime.UtcNow);
            Assert.True(leve);
        }
        finally
        {
            EtatSynchronisation.Reinitialiser();
        }
    }

    [Fact]
    public void EnregistrerEchec_leve_Changed()
    {
        EtatSynchronisation.Reinitialiser();
        var leve = false;
        EtatSynchronisation.Changed += (_, _) => leve = true;

        try
        {
            EtatSynchronisation.EnregistrerEchec();
            Assert.True(leve);
        }
        finally
        {
            EtatSynchronisation.Reinitialiser();
        }
    }
}
```

- [ ] **Step 2: Lancer les tests, vérifier l'échec**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~EtatSynchronisationTests"`
Expected: FAIL (erreur de compilation, `EtatSynchronisation` n'existe pas encore)

- [ ] **Step 3: Implémenter `EtatSynchronisation`**

```csharp
using System;

namespace GenieSoft.Client.Services;

/// <summary>
/// État du dernier cycle de <see cref="ServiceSynchronisationArrierePlan"/> —
/// même patron statique que <see cref="SessionUtilisateur"/> : un seul état
/// partagé pour tout le processus client, lu par AppShell (recréé à chaque
/// navigation, voir son commentaire de tête) pour afficher un indicateur
/// honnête au pied de la sidebar. Ne stocke jamais le détail d'une exception
/// de cycle — seulement le binaire réussi/échoué, cohérent avec le choix déjà
/// fait de ne jamais remonter le détail technique d'un cycle de synchro.
/// </summary>
public static class EtatSynchronisation
{
    /// <summary>Null tant qu'aucun cycle n'a encore réussi ni échoué depuis le
    /// démarrage du processus (ex. tout premier lancement, avant le premier
    /// cycle immédiat de ServiceSynchronisationArrierePlan.Demarrer()).</summary>
    public static bool? DernierCycleReussi { get; private set; }

    /// <summary>Horodatage UTC du dernier cycle réussi — reste celui du
    /// dernier succès même après un échec ultérieur (pour afficher "Hors
    /// ligne" tout en sachant depuis quand des données ont pu partir).</summary>
    public static DateTime? DerniereSynchroReussieLe { get; private set; }

    /// <summary>Levé après chaque EnregistrerReussite/EnregistrerEchec —
    /// AppShell s'y abonne pour rafraîchir son indicateur sans attendre la
    /// prochaine navigation.</summary>
    public static event EventHandler? Changed;

    public static void EnregistrerReussite(DateTime maintenant)
    {
        DernierCycleReussi = true;
        DerniereSynchroReussieLe = maintenant;
        Changed?.Invoke(null, EventArgs.Empty);
    }

    public static void EnregistrerEchec()
    {
        DernierCycleReussi = false;
        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Remet l'état à zéro — usage réservé aux tests (chaque test
    /// doit repartir de "jamais synchronisé", même rôle que
    /// SessionUtilisateur.Fermer()).</summary>
    public static void Reinitialiser()
    {
        DernierCycleReussi = null;
        DerniereSynchroReussieLe = null;
    }
}
```

- [ ] **Step 4: Lancer les tests, vérifier le succès**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~EtatSynchronisationTests"`
Expected: PASS (5/5)

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/EtatSynchronisation.cs src/GenieSoft.Client/GenieSoft.Client.Tests/Services/EtatSynchronisationTests.cs
git commit -m "feat(client): ajoute EtatSynchronisation (état partagé du dernier cycle de synchro)"
```

---

### Task 2: `TraducteurErreurs` — catalogue d'erreurs

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/TraducteurErreurs.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/TraducteurErreursTests.cs`
- Modify: `COLLABORATEUR-DEMARRAGE.md` (section 5, conventions non négociables)

**Interfaces:**
- Consumes: `GenieSoft.Client.Services.AppelApiEchoueException` (déjà défini dans `ServiceApiBase.cs`), `GenieSoft.Domain.Exceptions.DomainException`
- Produces (disponible pour les futurs écrans, aucun appelant dans ce plan) :
  - `static string TraducteurErreurs.VersMessageHumain(Exception exception)`

- [ ] **Step 1: Écrire les tests, en échec**

```csharp
using System;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

public class TraducteurErreursTests
{
    [Fact]
    public void AppelApiEchoueException_garde_son_message_tel_quel()
    {
        var exception = new AppelApiEchoueException("Le serveur a refusé la requête : quota dépassé.");

        var message = TraducteurErreurs.VersMessageHumain(exception);

        Assert.Equal("Le serveur a refusé la requête : quota dépassé.", message);
    }

    [Fact]
    public void DomainException_garde_son_message_tel_quel()
    {
        var exception = new DomainException("Le matricule est déjà utilisé.");

        var message = TraducteurErreurs.VersMessageHumain(exception);

        Assert.Equal("Le matricule est déjà utilisé.", message);
    }

    [Fact]
    public void Exception_quelconque_devient_un_message_generique_rassurant()
    {
        var exception = new InvalidOperationException("NullReferenceException at line 42 in DbContext.cs");

        var message = TraducteurErreurs.VersMessageHumain(exception);

        Assert.Equal(
            "Une erreur inattendue est survenue. Vos données locales restent en sécurité — réessayez dans quelques instants.",
            message);
    }
}
```

- [ ] **Step 2: Lancer les tests, vérifier l'échec**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~TraducteurErreursTests"`
Expected: FAIL (erreur de compilation, `TraducteurErreurs` n'existe pas encore)

- [ ] **Step 3: Implémenter `TraducteurErreurs`**

```csharp
using System;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>
/// Traduit une exception en message humain, orienté action, jamais une trace
/// technique brute — catalogue central posé pour les futurs écrans/retouches
/// (aucun écran existant n'est retouché par ce mécanisme, décision actée en
/// spec). AppelApiEchoueException/DomainException portent déjà un message
/// humain (serveur/domaine) : inchangé. Toute autre exception (ex.
/// DbUpdateException, erreur SQLite non prévue) tombe sur un message
/// générique plutôt que de laisser fuiter un détail technique jusqu'à l'UI.
/// </summary>
public static class TraducteurErreurs
{
    private const string MessageGenerique =
        "Une erreur inattendue est survenue. Vos données locales restent en sécurité — réessayez dans quelques instants.";

    public static string VersMessageHumain(Exception exception) => exception switch
    {
        AppelApiEchoueException => exception.Message,
        DomainException => exception.Message,
        _ => MessageGenerique,
    };
}
```

- [ ] **Step 4: Lancer les tests, vérifier le succès**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~TraducteurErreursTests"`
Expected: PASS (3/3)

- [ ] **Step 5: Documenter la convention dans `COLLABORATEUR-DEMARRAGE.md`**

Dans la section 5 (« Conventions du projet — non négociables »), ajouter une puce après celle sur le SDK .NET :

```markdown
- **Messages d'erreur** : tout nouveau `catch` générique (pas
  `AppelApiEchoueException`/`DomainException`, déjà humains) doit passer par
  `TraducteurErreurs.VersMessageHumain(exception)`
  (`GenieSoft.Client.Services`) avant d'atteindre l'UI — jamais une exception
  technique brute affichée telle quelle.
```

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/TraducteurErreurs.cs src/GenieSoft.Client/GenieSoft.Client.Tests/Services/TraducteurErreursTests.cs COLLABORATEUR-DEMARRAGE.md
git commit -m "feat(client): ajoute TraducteurErreurs (catalogue d'erreurs humaines)"
```

---

### Task 3: Câbler `ServiceSynchronisationArrierePlan` sur `EtatSynchronisation`

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceSynchronisationArrierePlan.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceSynchronisationArrierePlanTests.cs` (fichier existant, un test ajouté)

**Interfaces:**
- Consumes: `EtatSynchronisation.EnregistrerReussite(DateTime)`, `EtatSynchronisation.EnregistrerEchec()`, `EtatSynchronisation.Reinitialiser()`, `EtatSynchronisation.DernierCycleReussi` (Task 1)

- [ ] **Step 1: Écrire le test, en échec**

Ce test exploite un fait déjà vrai du fichier existant : dans l'environnement de test, aucune
session n'est jamais mise en cache (`ConfigurationClient` non configurée), donc
`ExecuterUnCycleAsync` prend systématiquement la branche `if (session is null ...) return;` —
avant tout appel HTTP réel. Ce test verrouille que cette branche ne modifie PAS
`EtatSynchronisation` (ni succès ni échec) — comportement attendu, pas encore garanti tant que le
câblage n'existe pas.

Ajouter à la fin de la classe `ServiceSynchronisationArrierePlanTests` (avant l'accolade fermante) :

```csharp
    [Fact]
    public async Task Cycle_sans_session_en_cache_ne_modifie_pas_EtatSynchronisation()
    {
        EtatSynchronisation.Reinitialiser();
        var service = new ServiceSynchronisationArrierePlan(intervalle: TimeSpan.FromMilliseconds(20));

        try
        {
            service.Demarrer();
            await Task.Delay(100);
            service.Arreter();

            Assert.Null(EtatSynchronisation.DernierCycleReussi);
        }
        finally
        {
            EtatSynchronisation.Reinitialiser();
        }
    }
```

- [ ] **Step 2: Lancer le test, vérifier qu'il passe déjà (comportement actuel correct par accident)**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~Cycle_sans_session_en_cache_ne_modifie_pas_EtatSynchronisation"`
Expected: PASS (le code actuel ne touche déjà à rien dans cette branche — ce test sert de
garde-fou de non-régression pour l'étape suivante, pas d'un vrai RED/GREEN sur ce point précis)

- [ ] **Step 3: Câbler `EnregistrerReussite`/`EnregistrerEchec` dans `ExecuterUnCycleAsync`**

Dans `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceSynchronisationArrierePlan.cs`, remplacer :

```csharp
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
```

par :

```csharp
            var moteur = new MoteurSynchronisation(contexte);
            var resultat = await moteur.SynchroniserAsync(_appareilId, client, _curseurActuel, ct);
            _curseurActuel = resultat.NouveauCurseur;
            EtatSynchronisation.EnregistrerReussite(DateTime.UtcNow);
        }
        catch (Exception) when (ct.IsCancellationRequested is false)
        {
            // Un cycle qui échoue (réseau, serveur indisponible, jeton
            // expiré entre l'instant de la lecture et l'appel) ne doit
            // jamais faire planter l'application — le prochain cycle
            // réessaiera. Voir la doc de classe. EtatSynchronisation ne
            // stocke jamais le détail de l'exception, seulement le binaire.
            EtatSynchronisation.EnregistrerEchec();
        }
```

Aucun nouveau `using` : `EtatSynchronisation` vit dans le même namespace
(`GenieSoft.Client.Services`) que ce fichier.

- [ ] **Step 4: Lancer toute la classe de tests, vérifier l'absence de régression**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ServiceSynchronisationArrierePlanTests"`
Expected: PASS (4/4 — les 3 tests déjà existants + le nouveau)

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/ServiceSynchronisationArrierePlan.cs src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceSynchronisationArrierePlanTests.cs
git commit -m "feat(client): câble ServiceSynchronisationArrierePlan sur EtatSynchronisation"
```

---

### Task 4: `AppShell` — projection de l'état de synchro

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Controls/AppShell.cs`

**Interfaces:**
- Consumes: `EtatSynchronisation.DernierCycleReussi`, `EtatSynchronisation.DerniereSynchroReussieLe`, `EtatSynchronisation.Changed` (Task 1)
- Produces (utilisé par la Task 5) :
  - `public string AppShell.EtatSynchroIcone { get; }` (clé de ressource : `"IconCloudCheck"` ou `"IconCloudOff"`)
  - `public string AppShell.EtatSynchroTexte { get; }`

**Pas de test dédié sur cette task** (décision actée en spec, section Tests) : `ProjeterGroupes`,
la projection déjà présente dans ce même fichier, n'a elle non plus jamais eu de test direct —
transcription déterministe simple, vérifiée par la compilation puis par le lancement réel de
l'application (Task 5).

- [ ] **Step 1: Ajouter l'import et les champs/propriétés**

Dans `src/GenieSoft.Client/GenieSoft.Client/Controls/AppShell.cs`, ajouter après la ligne 8
(`using CommunityToolkit.Mvvm.Input;`) :

```csharp
using GenieSoft.Client.Services;
```

Puis, juste après le champ `private IReadOnlyList<NavGroupeAffiche> _navGroupsAffiches = ProjeterGroupes(GroupesParDefaut, null);`
(ligne 147), ajouter :

```csharp

    private string _etatSynchroIcone = DeterminerIcone(EtatSynchronisation.DernierCycleReussi);
    private string _etatSynchroTexte = DeterminerTexte(EtatSynchronisation.DernierCycleReussi, EtatSynchronisation.DerniereSynchroReussieLe);
```

Puis, juste après la déclaration de `NavGroupsAffichesProperty` (lignes 143-145), ajouter les deux
nouvelles `DirectProperty` :

```csharp

    public static readonly DirectProperty<AppShell, string> EtatSynchroIconeProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string>(nameof(EtatSynchroIcone), o => o.EtatSynchroIcone);

    public static readonly DirectProperty<AppShell, string> EtatSynchroTexteProperty =
        AvaloniaProperty.RegisterDirect<AppShell, string>(nameof(EtatSynchroTexte), o => o.EtatSynchroTexte);
```

- [ ] **Step 2: Ajouter les propriétés publiques**

Juste après la propriété publique `NavGroupsAffiches` (lignes 182-186), ajouter :

```csharp

    /// <summary>Clé de ressource de l'icône du pied de sidebar
    /// (Resources/Controls/AppShell.axaml, ".sync-status") — recalculée à
    /// chaque (re)construction d'AppShell (une nouvelle instance par
    /// navigation, voir le commentaire de tête de la classe) et à chaque
    /// EtatSynchronisation.Changed tant que cette instance est affichée.</summary>
    public string EtatSynchroIcone
    {
        get => _etatSynchroIcone;
        private set => SetAndRaise(EtatSynchroIconeProperty, ref _etatSynchroIcone, value);
    }

    /// <summary>Texte du pied de sidebar — voir <see cref="EtatSynchroIcone"/>.</summary>
    public string EtatSynchroTexte
    {
        get => _etatSynchroTexte;
        private set => SetAndRaise(EtatSynchroTexteProperty, ref _etatSynchroTexte, value);
    }
```

- [ ] **Step 3: Abonner/désabonner dans le cycle de vie, ajouter les helpers statiques**

Remplacer le constructeur actuel :

```csharp
    public AppShell()
    {
        NaviguerCommand = new RelayCommand<string>(cle =>
        {
            if (!string.IsNullOrEmpty(cle)) NavigationDemandee?.Invoke(this, cle);
        });
    }
```

par :

```csharp
    public AppShell()
    {
        NaviguerCommand = new RelayCommand<string>(cle =>
        {
            if (!string.IsNullOrEmpty(cle)) NavigationDemandee?.Invoke(this, cle);
        });

        EtatSynchronisation.Changed += SurEtatSynchronisationChange;
    }

    /// <summary>Désabonnement obligatoire : une nouvelle instance d'AppShell
    /// est créée à chaque navigation (voir le commentaire de tête de la
    /// classe) — sans ce désabonnement, EtatSynchronisation.Changed
    /// référencerait indéfiniment toutes les instances jamais affichées
    /// depuis le démarrage de l'application, une fuite mémoire réelle sur une
    /// session longue.</summary>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        EtatSynchronisation.Changed -= SurEtatSynchronisationChange;
    }

    private void SurEtatSynchronisationChange(object? sender, EventArgs e)
    {
        EtatSynchroIcone = DeterminerIcone(EtatSynchronisation.DernierCycleReussi);
        EtatSynchroTexte = DeterminerTexte(EtatSynchronisation.DernierCycleReussi, EtatSynchronisation.DerniereSynchroReussieLe);
    }

    private static string DeterminerIcone(bool? dernierCycleReussi) =>
        dernierCycleReussi == true ? "IconCloudCheck" : "IconCloudOff";

    private static string DeterminerTexte(bool? dernierCycleReussi, DateTime? derniereSynchroReussieLe) => dernierCycleReussi switch
    {
        true => $"Synchronisé à {derniereSynchroReussieLe!.Value.ToLocalTime():HH:mm}",
        false => "Hors ligne · vos données sont en sécurité",
        null => "Jamais synchronisé",
    };
```

- [ ] **Step 4: Compiler**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`
Expected: 0 erreur (les avertissements NU1903 déjà présents avant ce plan sont sans rapport)

- [ ] **Step 5: Lancer toute la suite `GenieSoft.Client.Tests`, vérifier l'absence de régression**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`
Expected: aucun nouvel échec par rapport à la dernière suite connue (des échecs intermittents
pré-existants sans rapport avec ce plan sont documentés dans RAPPORT.md §11.4/§12.5 — vérifier
qu'aucun échec **nouveau** n'apparaît, pas viser 0 échec absolu)

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Controls/AppShell.cs
git commit -m "feat(client): AppShell projette l'état de synchro (EtatSynchroIcone/EtatSynchroTexte)"
```

---

### Task 5: Câbler le template `AppShell.axaml` sur les nouvelles propriétés

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/AppShell.axaml`

**Interfaces:**
- Consumes: `AppShell.EtatSynchroIcone`, `AppShell.EtatSynchroTexte` (Task 4), convertisseur
  `RessourceEnGeometrie` déjà déclaré en tête de ce même fichier (`x:Key="RessourceEnGeometrie"`,
  déjà utilisé par ce même fichier ligne 161 pour un usage similaire).

**Pas de test automatisé possible** (transcription XAML pure, pas de logique) — vérification par
compilation puis par lancement réel de l'application (dernier step de cette task).

- [ ] **Step 1: Remplacer les littéraux figés du bloc `sync-status`**

Remplacer :

```xml
                <Border Classes="sync-status">
                  <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}" VerticalAlignment="Center">
                    <controls:Icon Data="{DynamicResource IconCloudCheck}"
                                    Size="{DynamicResource IconSm}"
                                    Foreground="{DynamicResource Sage600Brush}" />
                    <TextBlock Text="Synchronisé à l'instant"
                               FontSize="{DynamicResource TextSm}"
                               Foreground="{DynamicResource InkMutedBrush}"
                               VerticalAlignment="Center" />
                  </StackPanel>
                </Border>
```

par :

```xml
                <!-- Câblé le 2026-09-23 (Phase 3) : icône et texte reflètent
                     désormais AppShell.EtatSynchroIcone/EtatSynchroTexte
                     (voir Controls/AppShell.cs), plus jamais figés. Foreground
                     de l'icône volontairement inchangé (Sage600Brush) dans
                     tous les états — la forme de l'icône (cloud+check vs
                     cloud+barré) suffit à distinguer les états, signal
                     "discret" (RAPPORT.md §10.4), pas d'alerte rouge. -->
                <Border Classes="sync-status">
                  <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}" VerticalAlignment="Center">
                    <controls:Icon Data="{TemplateBinding EtatSynchroIcone, Converter={StaticResource RessourceEnGeometrie}}"
                                    Size="{DynamicResource IconSm}"
                                    Foreground="{DynamicResource Sage600Brush}" />
                    <TextBlock Text="{TemplateBinding EtatSynchroTexte}"
                               FontSize="{DynamicResource TextSm}"
                               Foreground="{DynamicResource InkMutedBrush}"
                               VerticalAlignment="Center" />
                  </StackPanel>
                </Border>
```

- [ ] **Step 2: Compiler**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`
Expected: 0 erreur. Les bindings Avalonia ne sont pas compilés dans ce projet (vérifié :
`AvaloniaUseCompiledBindingsByDefault` absent du `.csproj`) — une erreur de nom de propriété ne
ferait donc PAS échouer ce build, seulement le rendu à l'exécution. C'est pourquoi le step suivant
(lancement réel) est la vraie vérification, pas ce build.

- [ ] **Step 3: Lancer l'application et vérifier visuellement**

Utiliser la skill `run` de ce projet (ou lancer manuellement
`dotnet run --project src/GenieSoft.Client/GenieSoft.Client.Desktop`), se connecter, observer le
pied de la sidebar sur n'importe quel écran :
- Au premier lancement (avant tout cycle réussi) : "Jamais synchronisé".
- Après le premier cycle de synchro (quelques secondes si un jeton est en cache, voir
  `ServiceSynchronisationArrierePlan`) : "Synchronisé à HH:mm" avec l'icône `IconCloudCheck`.
- Couper le réseau (ou arrêter l'Api) puis attendre le cycle suivant (jusqu'à 5 min, ou relancer
  l'app avec un intervalle réduit pour tester plus vite) : "Hors ligne · vos données sont en
  sécurité" avec l'icône `IconCloudOff`.

Si cette vérification interactive n'est pas possible dans l'environnement d'exécution (pas d'outil
GUI), le documenter explicitement dans RAPPORT.md (Task 6) comme non faite — même convention que
les autres lots UI de ce projet (ex. RAPPORT.md §11.5).

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/AppShell.axaml
git commit -m "feat(client): câble le pied de sidebar sur l'état de synchro réel"
```

---

### Task 6: Documenter la Phase 3 dans RAPPORT.md

**Files:**
- Modify: `RAPPORT.md`

- [ ] **Step 1: Lancer toute la suite complète une dernière fois**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`
Expected: noter le compte exact réussi/échoué/ignoré pour la section à écrire (comparer aux
échecs intermittents déjà connus, §11.4/§12.5 — confirmer qu'aucun nouvel échec n'est apparu)

- [ ] **Step 2: Ajouter la section 13 à `RAPPORT.md`**

Après la fin de la section 12 (juste avant la fin de fichier), ajouter une nouvelle section
numérotée suivant exactement le même gabarit que les sections 11/12 (contexte → décisions →
fichiers concernés → bugs rencontrés → état final), en reprenant :
- Le contexte : Phase 3 de la feuille de route, indépendante de Sidikou (Stages/Emploi du temps
  toujours bloqués, revérifié).
- La découverte du bloc `sync-status` déjà présent mais jamais câblé.
- Les décisions actées en spec (3 états, pas de ping séparé, pas de compteur Outbox, catalogue
  d'erreurs sans retouche des écrans existants).
- Les fichiers créés/modifiés de ce plan (Tasks 1 à 5).
- Le résultat exact de la suite de tests (Step 1 ci-dessus) et tout bug réellement rencontré
  pendant l'implémentation.
- L'état de la vérification interactive (Task 5, Step 3) : faite ou non, avec le même
  degré d'honnêteté que les sections précédentes.

- [ ] **Step 3: Commit**

```bash
git add RAPPORT.md
git commit -m "docs: documente la Phase 3 (indicateur hors-ligne + catalogue d'erreurs)"
```

---

## Self-Review (fait à l'écriture de ce plan)

- **Couverture de la spec** : §1 (état partagé) → Task 1 ; §2 (câblage AppShell) → Tasks 4-5 ; §3
  (catalogue d'erreurs) → Task 2 ; câblage `ServiceSynchronisationArrierePlan` → Task 3 ;
  documentation → Task 6. Rien de la spec n'est sans tâche.
- **Cohérence des types** : `EtatSynchronisation.DernierCycleReussi` (`bool?`),
  `DerniereSynchroReussieLe` (`DateTime?`) utilisés identiquement dans les Tasks 1, 3 et 4.
  `EtatSynchroIcone`/`EtatSynchroTexte` (tous deux `string`) identiques entre leur définition
  (Task 4) et leur usage XAML (Task 5).
- **Hors périmètre respecté** : aucune task ne touche à un écran existant pour y appeler
  `TraducteurErreurs`, aucune task n'ajoute de ping réseau, d'état "en cours" ou de compteur
  Outbox.
