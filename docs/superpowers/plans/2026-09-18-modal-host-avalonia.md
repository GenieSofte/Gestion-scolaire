# ModalHost Avalonia — Plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Construire un mécanisme de modal réutilisable pour `GenieSoft.Client` (aucun n'existe aujourd'hui), prouvé sur un cas réel de bout en bout : la confirmation "Archiver un élève", avec vrai appel Api.

**Architecture:** Un service singleton (`ServiceModal`, même patron que `SessionUtilisateur`) pilote une propriété `ModalActif` exposée par `MainViewModel` et affichée dans une couche overlay ajoutée à `Views/MainView.axaml`, réutilisant le `ViewLocator` existant (résolution `ViewModel`→`View` par convention de nom, exactement comme `EcranActuel` aujourd'hui). Une classe de base générique `ModalViewModelBase<TResult>` porte le contrat de fermeture ; `ConfirmationViewModel`/`ConfirmationView` en est la première implémentation concrète, réutilisée pour toute confirmation destructive future. La preuve de bout en bout câble un vrai bouton "Archiver" sur `ElevesListeViewModel` (pas `ElevesFicheViewModel` — voir corrections ci-dessous), appelant une nouvelle méthode `ChangerStatutAsync` sur `IEleveRepository`/`ServiceEleves`.

**Tech Stack:** Avalonia 12.1.2, .NET 10, CommunityToolkit.Mvvm (ObservableObject, `[ObservableProperty]`, `[RelayCommand]`), xUnit v3 (`GenieSoft.Client.Tests`).

**Spec:** `docs/superpowers/specs/2026-09-18-modal-host-avalonia-design.md`

## Global Constraints

- Nommage français partout (classes, méthodes, propriétés, commentaires) — cohérent avec l'existant.
- Toutes les tâches restent strictement dans `src/GenieSoft.Client/GenieSoft.Client/` et `src/GenieSoft.Client/GenieSoft.Client.Tests/` — ne jamais toucher `Domain/Common`, `Persistence.Commun`, `Infrastructure/Persistence`, `Application/Synchronisation`, `Client.Data`, `ServiceAuthLocale.cs` (zones actives de Sidikou, voir `COORDINATION-EQUIPE.md` à la racine du dépôt).
- Aucune couleur, ombre ou valeur d'espacement en dur : réutiliser exactement les ressources existantes (`OverlayScrimBrush`, `ShadowModal`, `SurfaceBrush`, `InkBrush`/`InkMutedBrush`, `DangerInkBrush`, tokens `SpaceN`, classes de `Button.axaml`).
- TDD strict sur `ModalViewModelBase`, `ServiceModal`, `ConfirmationViewModel` (vraie logique) — pas de nouveau test pour `ChangerStatutAsync` sur `ServiceEleves` ni pour le câblage XAML/ViewModel de la liste élèves (cohérent avec l'absence de test existant sur `CreerEleveAsync`/`ObtenirElevesAsync` et sur les autres écrans câblés).
- Un commit par tâche, message clair, en français.
- Build/test : `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests` (net10.0).

## Corrections apportées pendant la planification (par rapport à la spec)

1. **La preuve "Archiver" se câble sur `ElevesListeViewModel`/`EleveLigne`, pas `ElevesFicheViewModel`** comme la spec le laissait entendre. Vérifié dans le code : `ElevesFicheViewModel` est 100% démonstratif (élève "Aminata Souleymane" en dur, aucun `Guid` réel) — archiver "cet élève" n'aurait rien de réel à appeler. `ElevesListeViewModel`/`EleveLigne`, en revanche, sont déjà câblés sur `GET /api/eleves` et chaque `EleveLigne` porte un vrai `Guid Id`. C'est là que la preuve de bout en bout a un sens.
2. **`ConfirmerAsync` prend l'action à exécuter en paramètre** (`Func<CancellationToken, Task> actionSiConfirme`), plutôt que de retourner un simple `bool` que l'appelant traite après coup. Raison : un expert UX ferait garder la modal ouverte pendant l'appel Api (spinner sur le bouton, message d'erreur inline si ça échoue, sans fermer) plutôt que de fermer instantanément et de faire le travail invisible en arrière-plan — comportement standard des boîtes de confirmation destructive dans les logiciels professionnels. Ça change la forme de l'API par rapport à l'esquisse de la spec, mais pas son esprit (le résultat reste un `bool`, exactement ce qui était acté).
3. **`ModalViewModelBase.Rattacher` est `public`, pas `internal`** comme un premier réflexe l'aurait suggéré : aucun `InternalsVisibleTo` n'existe entre `GenieSoft.Client` et `GenieSoft.Client.Tests` (vérifié), et en ajouter un pour cette seule méthode serait plus de cérémonie que l'exposer publiquement — cohérent avec le style léger déjà en place ailleurs dans ce projet (pas de conteneur DI, pas d'`InternalsVisibleTo` existant).
4. **Cible du statut "archivé" résolue par `Code == "INACTIF"`**, récupéré via `IStatutEleveRepository.ObtenirStatutsElevesAsync` (déjà utilisé par `ElevesNouveauViewModel`) — ces statuts sont des données de référence propres à chaque établissement (pas une énumération figée côté serveur), donc rien ne garantit qu'un statut de ce code existe. Si absent : message d'erreur inline explicite plutôt qu'une supposition silencieuse. Étape 6 de la feuille de route de synchro (juste dans le pipeline offline-first) ni cette tâche ne standardisent ces codes — hors périmètre ici.
5. **`Services/IServiceModal.cs` référence `GenieSoft.Client.ViewModels.Modals.ModalViewModelBase<TResult>`** — un sens de dépendance qui n'existait pas encore (`Services` → `ViewModels`, l'inverse de la direction habituelle `ViewModels` → `Services`). Justifié : un service de modal doit structurellement connaître le contrat des ViewModels qu'il gère, exactement comme `MainViewModel.Ecrans` connaît déjà des types de `Views`. Pas de cycle : `ModalViewModelBase` ne référence jamais `Services`.

---

### Task 1: ModalViewModelBase — le contrat de fermeture

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Modals/ModalViewModelBase.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/ModalViewModelBaseTests.cs`

**Interfaces:**
- Produces: `public abstract class ModalViewModelBase<TResult> : ViewModelBase` avec `public void Rattacher(Action<TResult?> fermer)` et `protected void Fermer(TResult? resultat)`. Utilisé par toutes les tâches suivantes.

- [ ] **Step 1: Write the failing test**

```csharp
// src/GenieSoft.Client/GenieSoft.Client.Tests/ModalViewModelBaseTests.cs
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

public class ModalViewModelBaseTests
{
    private sealed class ModalDeTest : ModalViewModelBase<bool>
    {
        public void DeclencherFermeture(bool resultat) => Fermer(resultat);
    }

    [Fact]
    public void Fermer_Invoque_Le_Callback_Rattache_Avec_Le_Resultat()
    {
        bool? resultatRecu = null;
        var modal = new ModalDeTest();
        modal.Rattacher(r => resultatRecu = r);

        modal.DeclencherFermeture(true);

        Assert.True(resultatRecu);
    }

    [Fact]
    public void Fermer_Sans_Callback_Rattache_Ne_Leve_Aucune_Exception()
    {
        var modal = new ModalDeTest();

        var exception = Record.Exception(() => modal.DeclencherFermeture(true));

        Assert.Null(exception);
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter ModalViewModelBaseTests`
Expected: FAIL to compile — `GenieSoft.Client.ViewModels.Modals.ModalViewModelBase<>` n'existe pas encore.

- [ ] **Step 3: Write minimal implementation**

```csharp
// src/GenieSoft.Client/GenieSoft.Client/ViewModels/Modals/ModalViewModelBase.cs
using System;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Contrat commun à tout ViewModel affiché dans le ModalHost
/// (Views/MainView.axaml) — voir docs/superpowers/specs/2026-09-18-modal-host-avalonia-design.md.
/// Le service qui ouvre la modal (<see cref="Services.IServiceModal"/>)
/// appelle <see cref="Rattacher"/> pour se brancher sur la fermeture ; le
/// ViewModel concret appelle <see cref="Fermer"/> depuis ses propres
/// commandes (Confirmer/Annuler, etc.) sans jamais connaître le service.</summary>
public abstract class ModalViewModelBase<TResult> : ViewModelBase
{
    private Action<TResult?>? _fermer;

    /// <summary>Appelé par <see cref="Services.ServiceModal"/> au moment de
    /// l'ouverture. Public : aucun <c>InternalsVisibleTo</c> n'existe entre
    /// ce projet et GenieSoft.Client.Tests (vérifié), et il n'y a rien
    /// d'autre à protéger ici.</summary>
    public void Rattacher(Action<TResult?> fermer) => _fermer = fermer;

    /// <summary>À appeler depuis une commande du ViewModel concret pour
    /// signaler la fermeture et transmettre le résultat à l'appelant.</summary>
    protected void Fermer(TResult? resultat) => _fermer?.Invoke(resultat);
}
```

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter ModalViewModelBaseTests`
Expected: PASS (2/2)

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Modals/ModalViewModelBase.cs src/GenieSoft.Client/GenieSoft.Client.Tests/ModalViewModelBaseTests.cs
git commit -m "feat(client): ajoute ModalViewModelBase, le contrat de fermeture des modals"
```

---

### Task 2: ServiceModal — le mécanisme générique d'ouverture

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/IServiceModal.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceModal.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/ServiceModalTests.cs`

**Interfaces:**
- Consumes: `ModalViewModelBase<TResult>` (Task 1) : `Rattacher`.
- Produces: `IServiceModal` avec `object? ModalActif { get; }` et `Task<TResult?> OuvrirAsync<TResult>(ModalViewModelBase<TResult> viewModel)`. `ServiceModal` : classe publique instanciable (`new ServiceModal()` pour les tests) + `public static ServiceModal Instance { get; }` pour l'usage réel. Utilisé par Task 3 (`ConfirmerAsync`) et Task 5 (`MainViewModel.ModalActif`).

- [ ] **Step 1: Write the failing test**

```csharp
// src/GenieSoft.Client/GenieSoft.Client.Tests/ServiceModalTests.cs
using System;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

public class ServiceModalTests
{
    private sealed class ModalDeTest : ModalViewModelBase<string>
    {
        public void Terminer(string? resultat) => Fermer(resultat);
    }

    [Fact]
    public async Task OuvrirAsync_Assigne_ModalActif_Puis_Le_Remet_A_Null_Apres_Fermeture()
    {
        var service = new ServiceModal();
        var modal = new ModalDeTest();

        var tache = service.OuvrirAsync(modal);
        Assert.Same(modal, service.ModalActif);

        modal.Terminer("ok");
        var resultat = await tache;

        Assert.Equal("ok", resultat);
        Assert.Null(service.ModalActif);
    }

    [Fact]
    public void OuvrirAsync_Leve_Si_Une_Modal_Est_Deja_Active()
    {
        var service = new ServiceModal();
        _ = service.OuvrirAsync(new ModalDeTest());

        Assert.Throws<InvalidOperationException>(() => service.OuvrirAsync(new ModalDeTest()));
    }

    [Fact]
    public void Instance_Retourne_Toujours_La_Meme_Instance()
    {
        Assert.Same(ServiceModal.Instance, ServiceModal.Instance);
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter ServiceModalTests`
Expected: FAIL to compile — `GenieSoft.Client.Services.ServiceModal` n'existe pas encore.

- [ ] **Step 3: Write minimal implementation**

```csharp
// src/GenieSoft.Client/GenieSoft.Client/Services/IServiceModal.cs
using System.Threading.Tasks;
using GenieSoft.Client.ViewModels.Modals;

namespace GenieSoft.Client.Services;

/// <summary>Ouvre et pilote la modal active de l'application (au plus une à
/// la fois — voir docs/superpowers/specs/2026-09-18-modal-host-avalonia-design.md).
/// Référencer <see cref="ModalViewModelBase{TResult}"/> depuis Services est
/// délibéré : ce service doit connaître le contrat des ViewModels qu'il
/// gère, exactement comme MainViewModel.Ecrans connaît des types de Views.</summary>
public interface IServiceModal
{
    /// <summary>Le ViewModel de la modal actuellement affichée, ou null si aucune.</summary>
    object? ModalActif { get; }

    /// <summary>Affiche <paramref name="viewModel"/> comme modal active et
    /// attend sa fermeture. Lève <see cref="System.InvalidOperationException"/>
    /// si une modal est déjà active.</summary>
    Task<TResult?> OuvrirAsync<TResult>(ModalViewModelBase<TResult> viewModel);
}
```

```csharp
// src/GenieSoft.Client/GenieSoft.Client/Services/ServiceModal.cs
using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.ViewModels.Modals;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation par défaut d'<see cref="IServiceModal"/>. Classe
/// instanciable (pas seulement statique) pour que les tests construisent
/// leurs propres instances isolées ; l'application réelle utilise
/// <see cref="Instance"/> — même esprit de singleton statique que
/// <see cref="SessionUtilisateur"/>, en plus testable.</summary>
public sealed partial class ServiceModal : ObservableObject, IServiceModal
{
    /// <summary>L'unique instance utilisée par l'application réelle.</summary>
    public static ServiceModal Instance { get; } = new();

    [ObservableProperty]
    public partial object? ModalActif { get; set; }

    public Task<TResult?> OuvrirAsync<TResult>(ModalViewModelBase<TResult> viewModel)
    {
        if (ModalActif is not null)
            throw new InvalidOperationException("Une modal est déjà active — impossible d'en ouvrir une deuxième.");

        var tcs = new TaskCompletionSource<TResult?>();
        viewModel.Rattacher(resultat =>
        {
            ModalActif = null;
            tcs.SetResult(resultat);
        });

        ModalActif = viewModel;
        return tcs.Task;
    }
}
```

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter ServiceModalTests`
Expected: PASS (3/3)

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/IServiceModal.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServiceModal.cs src/GenieSoft.Client/GenieSoft.Client.Tests/ServiceModalTests.cs
git commit -m "feat(client): ajoute ServiceModal, le mécanisme générique d'ouverture de modal"
```

---

### Task 3: ConfirmationViewModel + IServiceModal.ConfirmerAsync

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Modals/ConfirmationViewModel.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/IServiceModal.cs` (+ méthode `ConfirmerAsync`)
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceModal.cs` (+ implémentation)
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/ConfirmationViewModelTests.cs`

**Interfaces:**
- Consumes: `ModalViewModelBase<bool>` (Task 1), `ServiceModal.OuvrirAsync<TResult>` (Task 2), `AppelApiEchoueException` (`Services/ServiceApiBase.cs`, déjà existant).
- Produces: `ConfirmationViewModel(string titre, string message, Func<CancellationToken, Task> actionSiConfirme, string texteConfirmer, string texteAnnuler, bool destructif)` avec propriétés `Titre`, `Message`, `TexteConfirmer`, `TexteAnnuler`, `EstDestructif`, `EstEnCours`, `MessageErreur`, commandes `ConfirmerCommand`/`AnnulerCommand`. `IServiceModal.ConfirmerAsync(titre, message, actionSiConfirme, texteConfirmer = "Confirmer", texteAnnuler = "Annuler", destructif = false) : Task<bool>` — utilisé par Task 7.

- [ ] **Step 1: Write the failing test**

```csharp
// src/GenieSoft.Client/GenieSoft.Client.Tests/ConfirmationViewModelTests.cs
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

public class ConfirmationViewModelTests
{
    [Fact]
    public async Task ConfirmerCommand_Execute_Invoque_Action_Puis_Ferme_Avec_Vrai()
    {
        var actionInvoquee = false;
        bool? resultatFermeture = null;
        var modal = new ConfirmationViewModel(
            "Archiver ?", "Confirmez-vous ?",
            _ => { actionInvoquee = true; return Task.CompletedTask; },
            "Confirmer", "Annuler", destructif: true);
        modal.Rattacher(r => resultatFermeture = r);

        await modal.ConfirmerCommand.ExecuteAsync(null);

        Assert.True(actionInvoquee);
        Assert.True(resultatFermeture);
        Assert.False(modal.EstEnCours);
        Assert.Null(modal.MessageErreur);
    }

    [Fact]
    public async Task ConfirmerCommand_Sur_Echec_Affiche_MessageErreur_Sans_Fermer()
    {
        var fermetureAppelee = false;
        var modal = new ConfirmationViewModel(
            "Archiver ?", "Confirmez-vous ?",
            _ => throw new AppelApiEchoueException("Le serveur a refusé la requête."),
            "Confirmer", "Annuler", destructif: true);
        modal.Rattacher(_ => fermetureAppelee = true);

        await modal.ConfirmerCommand.ExecuteAsync(null);

        Assert.False(fermetureAppelee);
        Assert.Equal("Le serveur a refusé la requête.", modal.MessageErreur);
        Assert.False(modal.EstEnCours);
    }

    [Fact]
    public void AnnulerCommand_Execute_Ferme_Avec_Faux()
    {
        bool? resultatFermeture = null;
        var modal = new ConfirmationViewModel(
            "Titre", "Message", _ => Task.CompletedTask, "Confirmer", "Annuler", destructif: false);
        modal.Rattacher(r => resultatFermeture = r);

        modal.AnnulerCommand.Execute(null);

        Assert.False(resultatFermeture);
    }

    [Fact]
    public async Task ConfirmerAsync_Du_Service_Retourne_Vrai_Quand_Confirme()
    {
        var service = new ServiceModal();

        var tache = service.ConfirmerAsync("Titre", "Message", _ => Task.CompletedTask, destructif: true);
        var modal = Assert.IsType<ConfirmationViewModel>(service.ModalActif);
        await modal.ConfirmerCommand.ExecuteAsync(null);

        Assert.True(await tache);
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter ConfirmationViewModelTests`
Expected: FAIL to compile — `ConfirmationViewModel` et `IServiceModal.ConfirmerAsync` n'existent pas encore.

- [ ] **Step 3: Write minimal implementation**

```csharp
// src/GenieSoft.Client/GenieSoft.Client/ViewModels/Modals/ConfirmationViewModel.cs
using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modal générique de confirmation, réutilisée pour toute
/// confirmation destructive de l'application (Archiver/Désactiver/Supprimer
/// — voir docs/superpowers/specs/2026-09-18-modal-host-avalonia-design.md).
/// Reste ouverte pendant l'exécution de <see cref="_actionSiConfirme"/> :
/// affiche un indicateur de chargement puis, en cas d'échec, un message
/// d'erreur inline SANS se fermer, pour que l'utilisateur puisse réessayer —
/// jamais un travail silencieux après fermeture immédiate.</summary>
public sealed partial class ConfirmationViewModel : ModalViewModelBase<bool>
{
    private readonly Func<CancellationToken, Task> _actionSiConfirme;

    public string Titre { get; }
    public string Message { get; }
    public string TexteConfirmer { get; }
    public string TexteAnnuler { get; }
    public bool EstDestructif { get; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ConfirmationViewModel(
        string titre, string message, Func<CancellationToken, Task> actionSiConfirme,
        string texteConfirmer, string texteAnnuler, bool destructif)
    {
        Titre = titre;
        Message = message;
        _actionSiConfirme = actionSiConfirme;
        TexteConfirmer = texteConfirmer;
        TexteAnnuler = texteAnnuler;
        EstDestructif = destructif;
    }

    [RelayCommand]
    private async Task ConfirmerAsync()
    {
        MessageErreur = null;
        EstEnCours = true;
        try
        {
            await _actionSiConfirme(CancellationToken.None);
            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler() => Fermer(false);
}
```

Modifier `IServiceModal.cs` — ajouter à l'interface :

```csharp
    /// <summary>Ouvre une confirmation générique. La modal reste ouverte
    /// pendant l'exécution de <paramref name="actionSiConfirme"/> (indicateur
    /// de chargement), et affiche une erreur inline sans se fermer si elle
    /// lève <see cref="AppelApiEchoueException"/>. Retourne <c>true</c> si
    /// l'action a réussi, <c>false</c> si l'utilisateur a annulé.</summary>
    Task<bool> ConfirmerAsync(
        string titre, string message, Func<CancellationToken, Task> actionSiConfirme,
        string texteConfirmer = "Confirmer", string texteAnnuler = "Annuler", bool destructif = false);
```

(ajouter `using System;` et `using System.Threading;` en tête du fichier)

Modifier `ServiceModal.cs` — ajouter l'implémentation :

```csharp
    public async Task<bool> ConfirmerAsync(
        string titre, string message, Func<CancellationToken, Task> actionSiConfirme,
        string texteConfirmer = "Confirmer", string texteAnnuler = "Annuler", bool destructif = false)
    {
        var modal = new ConfirmationViewModel(titre, message, actionSiConfirme, texteConfirmer, texteAnnuler, destructif);
        var resultat = await OuvrirAsync(modal);
        return resultat ?? false;
    }
```

(ajouter `using GenieSoft.Client.Services;`... déjà dans le même namespace `Services`, aucun using supplémentaire nécessaire — juste `using System.Threading;` en tête du fichier)

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "ConfirmationViewModelTests|ServiceModalTests"`
Expected: PASS (7/7 au total entre les deux classes)

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Modals/ConfirmationViewModel.cs src/GenieSoft.Client/GenieSoft.Client/Services/IServiceModal.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServiceModal.cs src/GenieSoft.Client/GenieSoft.Client.Tests/ConfirmationViewModelTests.cs
git commit -m "feat(client): ajoute ConfirmationViewModel et IServiceModal.ConfirmerAsync"
```

---

### Task 4: ConfirmationView.axaml — la vue

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Views/Modals/ConfirmationView.axaml`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Views/Modals/ConfirmationView.axaml.cs`

**Interfaces:**
- Consumes: `ConfirmationViewModel` (Task 3) — `Titre`, `Message`, `TexteConfirmer`, `TexteAnnuler`, `EstDestructif`, `EstEnCours`, `MessageErreur`, `ConfirmerCommand`, `AnnulerCommand`.
- Produces: résolu automatiquement par `ViewLocator` (namespace/nom exact requis : `GenieSoft.Client.Views.Modals.ConfirmationView`, miroir de `GenieSoft.Client.ViewModels.Modals.ConfirmationViewModel`).

Pas de test (transcription visuelle pure, cohérent avec l'absence de test sur les autres vues concrètes du projet — `ElevesFicheView`, `ElevesNouveauView`, etc. n'en ont pas non plus).

- [ ] **Step 1: Créer la vue**

```xml
<!-- src/GenieSoft.Client/GenieSoft.Client/Views/Modals/ConfirmationView.axaml -->
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:vm="using:GenieSoft.Client.ViewModels.Modals"
             xmlns:sys="using:System"
             x:Class="GenieSoft.Client.Views.Modals.ConfirmationView"
             x:DataType="vm:ConfirmationViewModel">
  <!-- Uniquement la carte : le fond semi-transparent plein écran est posé
       par l'overlay de MainView.axaml (Task 5), jamais ici — cette vue doit
       rester réutilisable si un jour une modal s'affiche autrement. -->
  <Border Background="{DynamicResource SurfaceBrush}"
          CornerRadius="12"
          BoxShadow="{DynamicResource ShadowModal}"
          Width="420"
          HorizontalAlignment="Center"
          VerticalAlignment="Center">
    <Border.Padding>
      <Binding RelativeSource="{RelativeSource Self}"
               Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}"
               ConverterParameter="Space6,Space6" />
    </Border.Padding>
    <StackPanel>
      <TextBlock Text="{Binding Titre}" Classes="h4" Foreground="{DynamicResource InkBrush}">
        <TextBlock.Margin>
          <Binding RelativeSource="{RelativeSource Self}"
                   Converter="{StaticResource RessourceEnMargeBasse}"
                   ConverterParameter="Space2" />
        </TextBlock.Margin>
      </TextBlock>

      <TextBlock Text="{Binding Message}" TextWrapping="Wrap" Foreground="{DynamicResource InkMutedBrush}">
        <TextBlock.Margin>
          <Binding RelativeSource="{RelativeSource Self}"
                   Converter="{StaticResource RessourceEnMargeBasse}"
                   ConverterParameter="Space6" />
        </TextBlock.Margin>
      </TextBlock>

      <!-- Erreur inline : la modal reste ouverte, l'utilisateur peut
           réessayer (voir ConfirmationViewModel.ConfirmerAsync). -->
      <TextBlock Text="{Binding MessageErreur}"
                 IsVisible="{Binding MessageErreur, Converter={x:Static ObjectConverters.IsNotNull}}"
                 Foreground="{DynamicResource DangerInkBrush}"
                 TextWrapping="Wrap">
        <TextBlock.Margin>
          <Binding RelativeSource="{RelativeSource Self}"
                   Converter="{StaticResource RessourceEnMargeBasse}"
                   ConverterParameter="Space4" />
        </TextBlock.Margin>
      </TextBlock>

      <StackPanel Orientation="Horizontal" HorizontalAlignment="Right" Spacing="{DynamicResource Space3}">
        <Button Content="{Binding TexteAnnuler}"
                Classes="secondary"
                Command="{Binding AnnulerCommand}"
                IsEnabled="{Binding !EstEnCours}" />
        <Button Content="{Binding TexteConfirmer}"
                Classes.primary="{Binding !EstDestructif}"
                Classes.destructive="{Binding EstDestructif}"
                Classes.loading="{Binding EstEnCours}"
                Command="{Binding ConfirmerCommand}" />
      </StackPanel>
    </StackPanel>
  </Border>
</UserControl>
```

- [ ] **Step 2: Créer le code-behind**

```csharp
// src/GenieSoft.Client/GenieSoft.Client/Views/Modals/ConfirmationView.axaml.cs
using Avalonia.Controls;

namespace GenieSoft.Client.Views.Modals;

public partial class ConfirmationView : UserControl
{
    public ConfirmationView()
    {
        InitializeComponent();
    }
}
```

- [ ] **Step 3: Vérifier que le projet compile**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client`
Expected: Build réussi, 0 erreur. (Vérifier en particulier que `ObjectConverters` résout — namespace `Avalonia.Data.Converters`, à ajouter en `xmlns` si le compilateur XAML le réclame : `xmlns:conv="using:Avalonia.Data.Converters"` puis `{x:Static conv:ObjectConverters.IsNotNull}`.)

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Views/Modals/
git commit -m "feat(client): ajoute ConfirmationView, la vue générique de confirmation"
```

---

### Task 5: Overlay dans MainView + MainViewModel.ModalActif

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Views/MainView.axaml`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs`

**Interfaces:**
- Consumes: `ServiceModal.Instance.ModalActif` (Task 2).
- Produces: `MainViewModel.ModalActif` (propriété en lecture, relai de `ServiceModal.Instance.ModalActif`) — visible dans `MainView.axaml`.

Pas de test (câblage XAML/ViewModel, cohérent avec l'absence de test sur le reste du routage de `MainViewModel`).

- [ ] **Step 1: Modifier MainView.axaml**

Remplacer le contenu actuel :

```xml
  <Grid RowDefinitions="Auto,*" Background="{DynamicResource PaperBrush}">
    <ComboBox Grid.Row="0"
              ItemsSource="{Binding Ecrans}"
              SelectedItem="{Binding EcranSelectionne}"
              DisplayMemberBinding="{Binding Nom}">
      <ComboBox.Margin>
        <Binding RelativeSource="{RelativeSource Self}"
                 Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}"
                 ConverterParameter="Space3,Space3" />
      </ComboBox.Margin>
    </ComboBox>
    <ContentControl Grid.Row="1" Content="{Binding EcranActuel}" />
  </Grid>
```

par :

```xml
  <Grid Background="{DynamicResource PaperBrush}">
    <!-- Contenu principal (harnais de démonstration actuel — voir le
         commentaire de tête de MainViewModel). L'overlay ci-dessous est
         indépendant de ce qui tourne dans cette grille, pour rester valable
         quand ce harnais sera remplacé par la vraie navigation. -->
    <Grid RowDefinitions="Auto,*">
      <ComboBox Grid.Row="0"
                ItemsSource="{Binding Ecrans}"
                SelectedItem="{Binding EcranSelectionne}"
                DisplayMemberBinding="{Binding Nom}">
        <ComboBox.Margin>
          <Binding RelativeSource="{RelativeSource Self}"
                   Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}"
                   ConverterParameter="Space3,Space3" />
        </ComboBox.Margin>
      </ComboBox>
      <ContentControl Grid.Row="1" Content="{Binding EcranActuel}" />
    </Grid>

    <!-- ModalHost (docs/superpowers/specs/2026-09-18-modal-host-avalonia-design.md) :
         overlay plein écran, y compris par-dessus la sidebar d'AppShell.
         ContentControl résolu par le même ViewLocator par convention que
         EcranActuel ci-dessus — aucun nouveau mécanisme de résolution. -->
    <Border Background="{DynamicResource OverlayScrimBrush}"
            IsVisible="{Binding ModalActif, Converter={x:Static ObjectConverters.IsNotNull}}">
      <ContentControl Content="{Binding ModalActif}" />
    </Border>
  </Grid>
```

Ajouter en tête du fichier, dans la balise `<UserControl ...>` : `xmlns:conv="using:Avalonia.Data.Converters"` puis utiliser `{x:Static conv:ObjectConverters.IsNotNull}` si le compilateur XAML réclame le préfixe (voir note Task 4, Step 3).

- [ ] **Step 2: Ajouter ModalActif à MainViewModel**

Dans `ViewModels/MainViewModel.cs`, ajouter le using et la propriété, puis abonner le relai dans le constructeur :

```csharp
using GenieSoft.Client.Services; // en tête du fichier, avec les autres using
```

```csharp
    /// <summary>Relai en lecture de ServiceModal.Instance.ModalActif — voir
    /// docs/superpowers/specs/2026-09-18-modal-host-avalonia-design.md. Pas
    /// un [ObservableProperty] : la valeur vit dans ServiceModal, ce
    /// relai se contente de notifier MainView quand elle change.</summary>
    public object? ModalActif => ServiceModal.Instance.ModalActif;
```

Dans le constructeur `MainViewModel()`, avant `EcranSelectionne = Ecrans[0];`, ajouter :

```csharp
        ServiceModal.Instance.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ServiceModal.ModalActif))
                OnPropertyChanged(nameof(ModalActif));
        };
```

- [ ] **Step 3: Vérifier que le projet compile et se lance**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client`
Expected: Build réussi, 0 erreur.

Run (vérification manuelle) : `dotnet run --project src/GenieSoft.Client/GenieSoft.Client.Desktop` — l'application doit se lancer normalement, sans overlay visible (aucune modal n'est encore déclenchable à ce stade).

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Views/MainView.axaml src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs
git commit -m "feat(client): ajoute l'overlay du ModalHost dans MainView"
```

---

### Task 6: IEleveRepository.ChangerStatutAsync

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/IEleveRepository.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEleves.cs`

**Interfaces:**
- Produces: `Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)` sur `IEleveRepository`/`ServiceEleves` — utilisé par Task 7. Appelle `POST /api/eleves/{id}/changer-statut`, corps `{"nouveauStatutId": guid}`, réponse 204 attendue.

Pas de test (cohérent avec l'absence de test existant sur `CreerEleveAsync`/`ObtenirElevesAsync`).

- [ ] **Step 1: Ajouter la méthode à l'interface**

Dans `IEleveRepository.cs` :

```csharp
    /// <summary>Change le statut d'un élève (POST /api/eleves/{id}/changer-statut).</summary>
    Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct);
```

- [ ] **Step 2: Implémenter dans ServiceEleves**

Dans `ServiceEleves.cs`, ajouter le record de requête et la méthode (même style exact que `CreerEleveAsync`) :

```csharp
/// <summary>Corps de la requête POST /api/eleves/{id}/changer-statut.</summary>
public sealed record ChangerStatutEleveApiRequest(Guid NouveauStatutId);
```

```csharp
    /// <summary>Change le statut d'un élève de l'établissement du poste courant.</summary>
    /// <param name="eleveId">Identifiant de l'élève.</param>
    /// <param name="nouveauStatutId">Identifiant du nouveau statut.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/eleves/{eleveId}/changer-statut");
        httpRequete.Content = JsonContent.Create(new ChangerStatutEleveApiRequest(nouveauStatutId));
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
```

- [ ] **Step 3: Vérifier que le projet compile**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client`
Expected: Build réussi, 0 erreur.

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/IEleveRepository.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEleves.cs
git commit -m "feat(client): ajoute ChangerStatutAsync à IEleveRepository/ServiceEleves"
```

---

### Task 7: Câbler "Archiver" de bout en bout sur la liste des élèves

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesListeViewModel.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Views/Eleves/ElevesListeView.axaml:372-400` (bloc `.row-actions`)

**Interfaces:**
- Consumes: `IServiceModal.ConfirmerAsync` (Task 3), `IEleveRepository.ChangerStatutAsync` (Task 6), `IStatutEleveRepository.ObtenirStatutsElevesAsync` (déjà existant, `Services/IStatutEleveRepository.cs`).

Pas de test (câblage ViewModel/API, cohérent avec l'absence de test sur le reste des actions de `ElevesListeViewModel`/`ElevesNouveauViewModel`).

- [ ] **Step 1: Ajouter IStatutEleveRepository et les propriétés d'erreur/action**

Dans `ElevesListeViewModel.cs`, modifier les champs et constructeurs :

```csharp
    private readonly IEleveRepository _serviceEleves;
    private readonly IStatutEleveRepository _serviceStatutsEleves;
```

```csharp
    public ElevesListeViewModel() : this(new ServiceEleves(), new ServiceStatutsEleves())
    {
    }

    public ElevesListeViewModel(IEleveRepository serviceEleves, IStatutEleveRepository serviceStatutsEleves)
    {
        _serviceEleves = serviceEleves;
        _serviceStatutsEleves = serviceStatutsEleves;
        _ = ChargerElevesAsync();
    }
```

Ajouter la propriété d'erreur d'action (même patron que `StatutFormulaire` dans `ElevesNouveauViewModel`), à côté des autres `[ObservableProperty]` :

```csharp
    /// <summary>Message d'erreur d'une action de ligne (ex. archivage) — distinct
    /// de <see cref="ErreurChargement"/>, qui concerne le chargement initial.</summary>
    [ObservableProperty]
    public partial string? ErreurAction { get; set; }
```

- [ ] **Step 2: Ajouter la commande ArchiverAsync**

Ajouter à `ElevesListeViewModel.cs` :

```csharp
    /// <summary>Archive un élève : demande confirmation (docs/superpowers/specs/
    /// 2026-09-18-modal-host-avalonia-design.md), puis appelle réellement
    /// POST /api/eleves/{id}/changer-statut vers le statut de code "INACTIF".
    /// Ces statuts sont des données de référence propres à chaque
    /// établissement — si aucun n'a ce code, l'action échoue avec un message
    /// explicite plutôt qu'une supposition silencieuse.</summary>
    [RelayCommand]
    private async Task ArchiverAsync(EleveLigne ligne)
    {
        ErreurAction = null;

        await ServiceModal.Instance.ConfirmerAsync(
            "Archiver cet élève ?",
            $"{ligne.Nom} ({ligne.Matricule}) sera marqué comme inactif. Cette action peut être annulée plus tard depuis sa fiche.",
            async ct =>
            {
                var statuts = await _serviceStatutsEleves.ObtenirStatutsElevesAsync(ct);
                var statutInactif = statuts.FirstOrDefault(s => s.Code == "INACTIF");
                if (statutInactif is null)
                {
                    throw new AppelApiEchoueException(
                        "Aucun statut « Inactif » n'est configuré pour cet établissement — impossible d'archiver.");
                }

                await _serviceEleves.ChangerStatutAsync(ligne.Id, statutInactif.Id, ct);
                await ChargerElevesAsync();
            },
            texteConfirmer: "Archiver",
            destructif: true);
    }
```

Ajouter les `using` nécessaires en tête du fichier s'ils manquent : `using GenieSoft.Client.ViewModels.Modals;` n'est PAS nécessaire ici (on utilise seulement `ServiceModal.Instance.ConfirmerAsync`, déjà dans `GenieSoft.Client.Services`, déjà `using`é). Vérifier que `using System.Linq;` est présent (pour `FirstOrDefault`) — déjà le cas (visible en tête du fichier).

Si `ErreurAction` doit capturer un échec qui ÉCHAPPE au mécanisme de la modal (cas qui ne devrait pas arriver ici puisque `ConfirmerAsync` absorbe déjà `AppelApiEchoueException` en interne), aucune action supplémentaire n'est nécessaire : l'erreur s'affiche déjà DANS la modal (`ConfirmationViewModel.MessageErreur`, Task 3) — `ErreurAction` sur la liste reste disponible pour un futur cas où l'erreur doit remonter jusqu'à l'écran hôte, mais n'est pas utilisée par cette tâche. **Correction : retirer `ErreurAction` de cette tâche** — inutile tant que l'erreur s'affiche déjà dans la modal elle-même (Task 3). Ne pas l'ajouter à l'implémentation finale.

- [ ] **Step 3: Ajouter le bouton dans ElevesListeView.axaml**

Dans `Views/Eleves/ElevesListeView.axaml`, à l'intérieur du `Flyout` du bloc `.row-actions` (juste après le bouton "Carte scolaire", avant `</StackPanel>`, vers la ligne 395), ajouter :

```xml
                                <Button Classes="dropdown-item"
                                        Command="{Binding $parent[UserControl].DataContext.ArchiverCommand}"
                                        CommandParameter="{Binding}">
                                  <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
                                    <controls:Icon Data="{DynamicResource IconTrash}" />
                                    <TextBlock Text="Archiver" />
                                  </StackPanel>
                                </Button>
```

Note sur le binding de commande : à l'intérieur du `DataTemplate DataType="vm:EleveLigne"`, le `DataContext` ambiant est l'`EleveLigne` de la ligne (pour `CommandParameter="{Binding}"`), pas le `ElevesListeViewModel` — d'où `$parent[UserControl].DataContext.ArchiverCommand` pour remonter explicitement au ViewModel de la vue hôte. Vérifier ce chemin de binding en lançant l'application (Step 4) : si `ElevesListeView.axaml` n'est pas directement dans un `UserControl` mais dans un conteneur intermédiaire, ajuster le sélecteur `$parent[...]` en conséquence (ex. `$parent[ListBox].((vm:ElevesListeViewModel)DataContext).ArchiverCommand` si nécessaire).

- [ ] **Step 4: Vérifier manuellement**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client` — 0 erreur.

Run : `dotnet run --project src/GenieSoft.Client/GenieSoft.Client.Desktop`, se connecter, aller sur Élèves, ouvrir le menu "…" d'une ligne, cliquer "Archiver" :
1. La modal de confirmation doit apparaître, avec le bon nom/matricule dans le message.
2. Cliquer "Annuler" doit fermer la modal sans rien changer.
3. Cliquer "Archiver" (destructif, rouge) doit afficher un spinner sur le bouton pendant l'appel, puis fermer la modal et rafraîchir la liste (le statut de la ligne doit passer à "Inactif").
4. Si aucun statut "INACTIF" n'existe pour cet établissement (à vérifier avec `./scripts/seed-demo-data.sh`, qui ne crée que ACTIF/TRANSFERE/DIPLOME), le message d'erreur explicite doit apparaître DANS la modal, qui reste ouverte.

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesListeViewModel.cs src/GenieSoft.Client/GenieSoft.Client/Views/Eleves/ElevesListeView.axaml
git commit -m "feat(client): câble Archiver un élève de bout en bout (preuve du ModalHost)"
```

---

## Note pour l'exécutant(e) — qualité visuelle (Task 4)

Cette tâche construit la PREMIÈRE modal jamais affichée dans cette application — elle devient le gabarit visuel de toutes les confirmations futures (Désactiver un enseignant, Supprimer une classe, etc.). Chaque token utilisé ci-dessus (`OverlayScrimBrush`, `ShadowModal`, `SurfaceBrush`, classes `.secondary`/`.destructive`/`.loading`) existe déjà dans le design system et porte ses propres garanties de contraste (voir les commentaires WCAG dans `Resources/Theme.Light.axaml`) — ne pas les contourner ni en introduire de nouveaux. Si un détail semble manquant une fois la vue rendue (ex. l'ombre du `.loading` sur un bouton `.destructive` ne ressort pas assez), ajuster dans `Resources/Controls/Button.axaml` en suivant exactement le patron des sélecteurs `.loading.primary`/`.loading.secondary` déjà présents — jamais de couleur en dur dans `ConfirmationView.axaml` elle-même.

## Self-Review

**Couverture de la spec** : les 7 décisions validées (section "Décisions validées avec l'utilisateur" de la spec) sont couvertes — classification (n/a, propre au processus), ancrage MainView (Task 5), API awaitable (Task 2/3), approche service+overlay (Tasks 2-5), un seul modal actif (Task 2, testé), périmètre avec exemple réel (Task 6-7), ajout `IEleveRepository` (Task 6). La section "Hors périmètre" de la spec (empilement, autres modals, FluentAvalonia, vraie navigation) n'a délibérément aucune tâche.

**Repasse anti-placeholder** : aucun "TBD"/"TODO" trouvé. Un point mérite d'être signalé explicitement : Task 7 contient une auto-correction en ligne (retrait de `ErreurAction`, jugée inutile une fois la logique d'erreur de Task 3 relue) — laissée visible plutôt que réécrite silencieusement, pour que l'exécutant(e) comprenne pourquoi cette propriété n'apparaît PAS dans l'implémentation finale malgré sa mention initiale.

**Cohérence des types** : `ModalViewModelBase<TResult>` (Task 1) → `IServiceModal.OuvrirAsync<TResult>` (Task 2) → `ConfirmationViewModel : ModalViewModelBase<bool>` + `IServiceModal.ConfirmerAsync : Task<bool>` (Task 3) → consommé identiquement dans `ConfirmationView.axaml` (Task 4) et `ElevesListeViewModel.ArchiverAsync` (Task 7). Noms vérifiés cohérents d'une tâche à l'autre : `Rattacher`, `Fermer`, `ModalActif`, `ConfirmerCommand`, `AnnulerCommand`, `EstEnCours`, `MessageErreur`.

**Risque de collision avec Sidikou** : vérifié tâche par tâche — aucun fichier de ce plan ne recoupe les zones listées dans `COORDINATION-EQUIPE.md` (`Domain/Common`, `Persistence.Commun`, `Infrastructure/Persistence`, `Application/Synchronisation`, `Client.Data`, `ServiceAuthLocale.cs`). Seul point d'attention pour plus tard (déjà noté dans `COORDINATION-EQUIPE.md`) : la future implémentation locale (SQLite) d'`IEleveRepository` que Sidikou construira devra aussi porter `ChangerStatutAsync` (Task 6).

---

**Plan complet et sauvegardé dans `docs/superpowers/plans/2026-09-18-modal-host-avalonia.md`.**

Exécution recommandée : **subagent-driven-development** — un sous-agent par tâche (7 tâches, dépendances strictement séquentielles 1→7), revue après chaque tâche, revue finale de branche à la fin.
