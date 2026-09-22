# Éleves — Expérience de consultation avancée Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Remplacer les affordances mortes d'`ElevesListeView` (menu "…" à moitié inerte, filtres décoratifs, en-tête surchargé) par 5 interactions réellement câblées — volet de consultation avec navigation clavier, filtre de statut réel, en-tête réduit, réactivation en un clic, avatars teintés — sans aucun changement d'Api.

**Architecture:** Chaque pilier est une extension ciblée d'`ElevesListeViewModel`/`ElevesListeView` existants, plus un petit fichier neuf par mécanisme transversal (`ContexteFicheEleve`, un converter `EnumEgal`). Aucun conteneur DI, aucune nouvelle interface de navigation : `ContexteFicheEleve` suit le précédent `SessionUtilisateur`/`ServiceModal.Instance` (singleton statique minimal), et `ElevesListeViewModel` continue d'implémenter `IDemandeNavigation` tel quel.

**Tech Stack:** Avalonia, CommunityToolkit.Mvvm (`ObservableObject`, `[ObservableProperty]`, `[RelayCommand]`), xUnit + Avalonia.Headless.XUnit.

**Spec:** docs/superpowers/specs/2026-09-19-eleves-liste-experience-avancee-design.md — chaque tâche ci-dessous renvoie à sa section ("Pilier N") pour le XAML complet et le raisonnement ; ce plan donne le code C# exact et les tests, dans l'ordre d'exécution.

## Global Constraints

- Convention de nommage française stricte (classes, méthodes, propriétés, commentaires).
- Zone strictement limitée à `src/GenieSoft.Client/GenieSoft.Client/` et `src/GenieSoft.Client/GenieSoft.Client.Tests/` — jamais Domain/Common, Persistence.Commun, Infrastructure/Persistence, Application/Synchronisation, Client.Data, ServiceAuthLocale.cs (zones actives de Sidikou).
- Jamais de couleur/espacement en dur : `DynamicResource` uniquement. Le Pilier 5 (avatars) est limité aux 4 paires ink/tint déjà définies dans `Theme.Light.axaml`/`Theme.Dark.axaml` (`Sage700Brush`/`SageTintBrush`, `HoneyInkBrush`/`HoneyTintBrush`, `InfoBrush`/`InfoTintBrush`, `InkMutedBrush`/`SurfaceSunkenBrush`) — jamais `DangerBrush`/`WarnBrush` (sens sémantique réservé aux erreurs/alertes).
- Aucune donnée inventée : chaque pilier n'affiche que ce que `GET /api/eleves` fournit réellement (`EleveApiDto` : Id, NumeroMatricule, Prenom, Nom, StatutEleveId, Actif).
- Une confirmation modale (`ServiceModal.ConfirmerAsync`) n'est jamais utilisée pour une action non destructive (Réactiver n'en a pas besoin ; Archiver, déjà existant, en garde une).
- Jamais `string.GetHashCode()` pour une répartition déterministe (non stable entre exécutions .NET) — voir Tâche 2.
- Tests headless Avalonia : toujours encadrer `SessionUtilisateur.Ouvrir(...)` par un `try/finally` avec `SessionUtilisateur.Fermer()`, et appeler `ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid())` avant de construire une `ElevesListeView()` avec son DataContext par défaut (voir `ElevesListeViewFlyoutTests.cs` existant).

---

### Task 1: `ContexteFicheEleve`, route `eleves-fiche`, identité réelle dans `ElevesFicheViewModel`

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ContexteFicheEleve.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Tests/ContexteFicheEleveTests.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesFicheViewModel.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Views/Eleves/ElevesFicheView.axaml` (en-tête d'identité)
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs:266` (ajout de la clé `eleves-fiche`)

**Interfaces:**
- Produces: `GenieSoft.Client.Services.ContexteFicheEleve.Prochain` (`EleveLigne?`, statique, lu une fois puis remis à `null`) ; `ElevesFicheViewModel.NomAffiche`/`MatriculeAffiche`/`ActifAffiche` (`string`/`string`/`bool`, propriétés en lecture seule).
- Consumes (préparation pour Task 6) : rien depuis les tâches précédentes — cette tâche est la fondation.

- [ ] **Step 1: Écrire le test (échec attendu) de `ContexteFicheEleve`**

```csharp
// src/GenieSoft.Client/GenieSoft.Client.Tests/ContexteFicheEleveTests.cs
using System;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// ContexteFicheEleve.Prochain doit être lu UNE SEULE FOIS par
/// ElevesFicheViewModel puis effacé, pour qu'une construction ultérieure
/// sans nouveau contexte (ex. depuis le sélecteur de démonstration
/// MainViewModel.Ecrans) ne réutilise jamais par accident le contexte d'une
/// navigation précédente.
/// </summary>
public class ContexteFicheEleveTests
{
    [Fact]
    public void UneFicheConstruiteAvecContexteAfficheLIdentiteReelleEtEffaceLeContexte()
    {
        ContexteFicheEleve.Prochain = null;
        try
        {
            var ligne = new EleveLigne(Guid.NewGuid(), "Awa", "Kader", "M-0042", actif: false);
            ContexteFicheEleve.Prochain = ligne;

            var fiche = new ElevesFicheViewModel();

            Assert.Equal("Awa Kader", fiche.NomAffiche);
            Assert.Equal("M-0042", fiche.MatriculeAffiche);
            Assert.False(fiche.ActifAffiche);
            Assert.Null(ContexteFicheEleve.Prochain);
        }
        finally
        {
            ContexteFicheEleve.Prochain = null;
        }
    }

    [Fact]
    public void UneFicheConstruiteSansContexteGardeLaDemonstrationParDefaut()
    {
        ContexteFicheEleve.Prochain = null;

        var fiche = new ElevesFicheViewModel();

        Assert.Equal("Aminata Souleymane", fiche.NomAffiche);
        Assert.Equal("NE-LSA-2026-0107", fiche.MatriculeAffiche);
        Assert.True(fiche.ActifAffiche);
    }
}
```

- [ ] **Step 2: Vérifier l'échec**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter ContexteFicheEleveTests`
Expected: FAIL (compilation — `ContexteFicheEleve`, `NomAffiche`, `MatriculeAffiche`, `ActifAffiche` n'existent pas encore).

- [ ] **Step 3: Créer `ContexteFicheEleve`**

```csharp
// src/GenieSoft.Client/GenieSoft.Client/Services/ContexteFicheEleve.cs
using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.Services;

/// <summary>Transmet l'élève à afficher à la prochaine construction
/// d'ElevesFicheViewModel, quand la navigation vient d'ElevesListeViewModel
/// (bouton "Ouvrir la fiche complète" du volet de consultation, Task 6). Lu
/// UNE SEULE FOIS par le constructeur d'ElevesFicheViewModel puis remis à
/// null immédiatement, pour qu'une sélection de "Fiche élève" depuis le
/// sélecteur de démonstration (MainViewModel.Ecrans) ne réutilise jamais par
/// accident le contexte d'une navigation précédente. Même précédent que
/// SessionUtilisateur/ServiceModal.Instance : aucun conteneur DI n'existe
/// dans ce projet.</summary>
public static class ContexteFicheEleve
{
    public static EleveLigne? Prochain { get; set; }
}
```

- [ ] **Step 4: Modifier `ElevesFicheViewModel` pour lire le contexte**

Remplacer le début du fichier (`public sealed class ElevesFicheViewModel : ViewModelBase` jusqu'à la fermeture de `FilAriane`) par :

```csharp
using System.Collections.Generic;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Eleves;

public sealed class ElevesFicheViewModel : ViewModelBase
{
    public string NomAffiche { get; }
    public string MatriculeAffiche { get; }
    public bool ActifAffiche { get; }

    public IReadOnlyList<BreadcrumbItem> FilAriane { get; }

    public ElevesFicheViewModel()
    {
        var contexte = ContexteFicheEleve.Prochain;
        ContexteFicheEleve.Prochain = null;

        NomAffiche = contexte?.Nom ?? "Aminata Souleymane";
        MatriculeAffiche = contexte?.Matricule ?? "NE-LSA-2026-0107";
        ActifAffiche = contexte?.Actif ?? true;

        FilAriane =
        [
            new("Élèves", false),
            new(NomAffiche, true),
        ];
    }

    // ... Notes et Versements existants, inchangés ...
}
```

(Le reste du fichier — `Notes`, `Versements` — reste identique, hors périmètre de cette tâche.)

- [ ] **Step 5: Vérifier que les tests passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter ContexteFicheEleveTests`
Expected: PASS (2 tests).

- [ ] **Step 6: Lier l'en-tête d'`ElevesFicheView.axaml` à l'identité réelle**

Ouvrir `src/GenieSoft.Client/GenieSoft.Client/Views/Eleves/ElevesFicheView.axaml`, repérer les endroits où le nom "Aminata Souleymane" / le matricule "NE-LSA-2026-0107" / le badge de statut sont écrits en dur dans le bloc d'identité de fiche (haut de page, avant les onglets) et les remplacer par `{Binding NomAffiche}` / `{Binding MatriculeAffiche}` / `Classes.success="{Binding ActifAffiche}"` `Classes.danger="{Binding !ActifAffiche}"` sur le `controls:Badge` correspondant. Le `FilAriane` (déjà bindé en `ItemsSource` à un `Breadcrumb` quelque part dans ce fichier) continue de fonctionner sans changement de binding, puisque sa forme (`IReadOnlyList<BreadcrumbItem>`) est inchangée.

- [ ] **Step 7: Ajouter la route `eleves-fiche`**

Dans `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs`, dans le bloc des clés hors-sidebar (juste après `["eleves-inscription"] = TrouverEcran("Nouvelle inscription"),` ligne 262) :

```csharp
            ["eleves-fiche"] = TrouverEcran("Fiche élève"),
```

- [ ] **Step 8: Build + suite complète**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client && dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: build 0 erreur, tous les tests passent (aucune régression sur les tests existants d'`ElevesFicheViewModel`/`MainViewModel` s'ils existent).

- [ ] **Step 9: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/ContexteFicheEleve.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/ContexteFicheEleveTests.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesFicheViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/Views/Eleves/ElevesFicheView.axaml \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs
git commit -m "feat(client): ElevesFicheViewModel affiche l'identité réelle transmise par ContexteFicheEleve"
```

---

### Task 2: Avatars teintés par élève (`TeinteAvatar`)

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Utilitaires/TeinteAvatar.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Tests/TeinteAvatarTests.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/EleveLigne.cs` (+`TeinteIndex`)
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Avatar.axaml` (ou fichier équivalent portant déjà les styles `.avatar`/`avatar-sm`/`avatar-lg` — à localiser par recherche de `Classes="avatar` dans `Resources/` avant d'ajouter les 4 styles `teinte-N`)
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Views/Eleves/ElevesListeView.axaml` (pose `Classes.teinte-0`..`teinte-3` sur le `Border.avatar avatar-sm` de la ligne)

**Interfaces:**
- Produces: `GenieSoft.Client.Utilitaires.TeinteAvatar.IndexPourNom(string) -> int` (0 à 3, pur, déterministe) ; `EleveLigne.TeinteIndex { get; }` (`int`).

- [ ] **Step 1: Écrire le test (échec attendu)**

```csharp
// src/GenieSoft.Client/GenieSoft.Client.Tests/TeinteAvatarTests.cs
using GenieSoft.Client.Utilitaires;
using Xunit;

namespace GenieSoft.Client.Tests;

public class TeinteAvatarTests
{
    [Theory]
    [InlineData("Hadiza Rabo")]
    [InlineData("Oumarou Sani")]
    [InlineData("")]
    public void MemeNomDonneToujoursLeMemeIndex(string nom)
    {
        var premier = TeinteAvatar.IndexPourNom(nom);
        var second = TeinteAvatar.IndexPourNom(nom);

        Assert.Equal(premier, second);
        Assert.InRange(premier, 0, 3);
    }

    [Fact]
    public void UnJeuDeNomsConnusCouvreLes4Teintes()
    {
        string[] noms =
        [
            "Hadiza Rabo", "Oumarou Sani", "Aïchatou Ali", "Boubacar Tondi",
            "Rakia Halidou", "Aminata Souleymane", "Yacouba Hamidou", "Rahinatou Boubacar",
        ];

        var indexDistincts = noms.Select(TeinteAvatar.IndexPourNom).Distinct().Count();

        Assert.True(indexDistincts >= 3, "La répartition sur 8 noms connus devrait couvrir au moins 3 des 4 teintes.");
    }
}
```

(Ajouter `using System.Linq;` en tête du fichier.)

- [ ] **Step 2: Vérifier l'échec**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter TeinteAvatarTests`
Expected: FAIL (compilation — `TeinteAvatar` n'existe pas).

- [ ] **Step 3: Implémenter `TeinteAvatar`**

```csharp
// src/GenieSoft.Client/GenieSoft.Client/Utilitaires/TeinteAvatar.cs
namespace GenieSoft.Client.Utilitaires;

/// <summary>Répartit un nom sur 4 teintes d'avatar de façon déterministe.
/// N'utilise JAMAIS string.GetHashCode() : cette fonction est randomisée par
/// processus depuis .NET Core et ne serait pas stable d'un lancement de
/// l'application à l'autre — une simple somme ordinale des caractères
/// suffit et reste stable partout.</summary>
public static class TeinteAvatar
{
    public static int IndexPourNom(string nom)
    {
        var somme = 0;
        foreach (var c in nom) somme += c;
        return somme % 4;
    }
}
```

- [ ] **Step 4: Vérifier que les tests passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter TeinteAvatarTests`
Expected: PASS (2 tests, dont le `Theory` à 3 cas).

- [ ] **Step 5: Exposer `TeinteIndex` sur `EleveLigne`**

Dans `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/EleveLigne.cs`, ajouter (après `Initiales`) :

```csharp
    /// <summary>0 à 3 — pilote la teinte d'avatar (voir TeinteAvatar), jamais
    /// une donnée métier, purement décoratif.</summary>
    public int TeinteIndex { get; }
```

et dans le constructeur, après `Initiales = CalculerInitiales(prenom, nom);` :

```csharp
        TeinteIndex = GenieSoft.Client.Utilitaires.TeinteAvatar.IndexPourNom(Nom);
```

(ou ajouter `using GenieSoft.Client.Utilitaires;` en tête du fichier et appeler simplement `TeinteAvatar.IndexPourNom(Nom)`).

- [ ] **Step 6: Ajouter les 4 styles de teinte**

Localiser le fichier de `Resources/Controls/` qui définit déjà `.avatar`/`Classes="avatar avatar-sm"` (rechercher `Selector="Border.avatar"` dans `Resources/`). Y ajouter, à côté des styles existants :

```xml
<Style Selector="Border.avatar.teinte-0">
  <Setter Property="Background" Value="{DynamicResource SageTintBrush}" />
  <Setter Property="TextElement.Foreground" Value="{DynamicResource Sage700Brush}" />
</Style>
<Style Selector="Border.avatar.teinte-1">
  <Setter Property="Background" Value="{DynamicResource HoneyTintBrush}" />
  <Setter Property="TextElement.Foreground" Value="{DynamicResource HoneyInkBrush}" />
</Style>
<Style Selector="Border.avatar.teinte-2">
  <Setter Property="Background" Value="{DynamicResource InfoTintBrush}" />
  <Setter Property="TextElement.Foreground" Value="{DynamicResource InfoBrush}" />
</Style>
<Style Selector="Border.avatar.teinte-3">
  <Setter Property="Background" Value="{DynamicResource SurfaceSunkenBrush}" />
  <Setter Property="TextElement.Foreground" Value="{DynamicResource InkMutedBrush}" />
</Style>
```

Si `Border.avatar` porte déjà un `Background` par défaut dans un `ControlTheme`/`Style` de base, vérifier que ces 4 règles (plus spécifiques, avec classe additionnelle) l'emportent bien à l'affichage — sinon les réordonner après la règle de base, même raisonnement que `ListBoxItem:pointerover Border.data-row` déjà présent dans `ElevesListeView.axaml`.

- [ ] **Step 7: Poser les classes sur la ligne du tableau**

Avalonia n'autorise qu'un seul attribut `Classes="..."` par élément et les classes ne se bindent pas directement à un entier — la solution retenue expose donc 4 propriétés booléennes dédiées sur `EleveLigne`, posées via `Classes.teinte-0`/`Classes.teinte-1`/`Classes.teinte-2`/`Classes.teinte-3` (même patron que `Classes.success`/`Classes.danger` déjà utilisé sur `controls:Badge` dans ce fichier pour `EstActif`/`EstInactif`).

Dans `EleveLigne.cs`, à côté de `TeinteIndex` :

```csharp
    public bool EstTeinte0 => TeinteIndex == 0;
    public bool EstTeinte1 => TeinteIndex == 1;
    public bool EstTeinte2 => TeinteIndex == 2;
    public bool EstTeinte3 => TeinteIndex == 3;
```

Dans `ElevesListeView.axaml`, sur le `Border Classes="avatar avatar-sm"` de l'item template (actuellement ligne ~351) :

```xml
<Border Classes="avatar avatar-sm"
        Classes.teinte-0="{Binding EstTeinte0}"
        Classes.teinte-1="{Binding EstTeinte1}"
        Classes.teinte-2="{Binding EstTeinte2}"
        Classes.teinte-3="{Binding EstTeinte3}">
  <TextBlock Text="{Binding Initiales}" />
</Border>
```

- [ ] **Step 8: Build + suite complète**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client && dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: build 0 erreur, tous les tests passent.

- [ ] **Step 9: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Utilitaires/TeinteAvatar.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/TeinteAvatarTests.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/EleveLigne.cs \
        src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/*.axaml \
        src/GenieSoft.Client/GenieSoft.Client/Views/Eleves/ElevesListeView.axaml
git commit -m "feat(client): teinte chaque avatar élève selon 4 tons dérivés du nom"
```

---

### Task 3: Filtre de statut réel (`FiltreStatutEleve`, `LignesAffichees`)

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Converters/EnumEgalConverter.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesListeViewModelFiltreTests.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesListeViewModel.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Views/Eleves/ElevesListeView.axaml`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/` (nouveau `ControlTheme`/`Style` pour la classe `segment`, fichier à trancher selon la convention un-fichier-par-contrôle déjà en place — créer `Segmented.axaml` s'il n'existe pas déjà de fichier plus approprié)

**Interfaces:**
- Produces: `ElevesListeViewModel.FiltreStatut` (`FiltreStatutEleve`, observable) ; `ElevesListeViewModel.LignesAffichees` (`ObservableCollection<EleveLigne>`, remplace `Lignes` comme `ItemsSource` de la `ListBox`) ; `FiltreStatutEleve` enum (`Tous`, `Actifs`, `Inactifs`).
- Consumes : `ElevesListeViewModel.Lignes` (existant, reste la source de vérité complète).

- [ ] **Step 1: Écrire le test (échec attendu)**

```csharp
// src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesListeViewModelFiltreTests.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

public class ElevesListeViewModelFiltreTests
{
    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>(
            [
                new EleveApiDto(Guid.NewGuid(), "M-0001", "Hadiza", "Rabo", Guid.NewGuid(), true),
                new EleveApiDto(Guid.NewGuid(), "M-0002", "Oumarou", "Sani", Guid.NewGuid(), false),
            ]);

        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
            => Task.CompletedTask;
    }

    private sealed class FakeStatutEleveRepository : IStatutEleveRepository
    {
        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>([]);
    }

    private static ElevesListeViewModel CreerViewModelConnecte()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        return new ElevesListeViewModel(new FakeEleveRepository(), new FakeStatutEleveRepository());
    }

    [Fact]
    public void FiltreTousMontreLesDeuxLignes()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            Assert.Equal(2, vm.LignesAffichees.Count);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void FiltreActifsNeMontreQueLElevActif()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            vm.FiltreStatut = FiltreStatutEleve.Actifs;

            Assert.Single(vm.LignesAffichees);
            Assert.True(vm.LignesAffichees[0].Actif);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void FiltreInactifsNeMontreQueLElevInactif()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            vm.FiltreStatut = FiltreStatutEleve.Inactifs;

            Assert.Single(vm.LignesAffichees);
            Assert.False(vm.LignesAffichees[0].Actif);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void LeBlocAttentionMontreLesInactifsQuelQueSoitLeFiltreActif()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            vm.FiltreStatut = FiltreStatutEleve.Actifs;

            Assert.Single(vm.ElevesArchivesRecemment);
            Assert.False(vm.ElevesArchivesRecemment[0].Actif);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
```

- [ ] **Step 2: Vérifier l'échec**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter ElevesListeViewModelFiltreTests`
Expected: FAIL (compilation — `LignesAffichees`, `FiltreStatut`, `FiltreStatutEleve`, `ElevesArchivesRecemment` n'existent pas encore ; `ElevesArchivesRecemment` sera implémenté à la Task 5 — pour cette tâche, retirer temporairement le test `LeBlocAttentionMontreLesInactifsQuelQueSoitLeFiltreActif` du fichier ou le marquer `[Fact(Skip = "Implémenté en Task 5")]`, et le ré-activer/dé-skipper à la Step 6 de la Task 5).

- [ ] **Step 3: Ajouter `FiltreStatutEleve` et le filtrage**

Dans `ElevesListeViewModel.cs`, ajouter en tête de fichier (avant la classe, dans le même namespace) :

```csharp
public enum FiltreStatutEleve { Tous, Actifs, Inactifs }
```

Dans la classe, ajouter (après `public ObservableCollection<EleveLigne> Lignes { get; } = [];`) :

```csharp
    public ObservableCollection<EleveLigne> LignesAffichees { get; } = [];

    [ObservableProperty]
    public partial FiltreStatutEleve FiltreStatut { get; set; } = FiltreStatutEleve.Tous;

    partial void OnFiltreStatutChanged(FiltreStatutEleve value) => AppliquerFiltre();

    private void AppliquerFiltre()
    {
        var visibles = FiltreStatut switch
        {
            FiltreStatutEleve.Actifs => Lignes.Where(l => l.Actif),
            FiltreStatutEleve.Inactifs => Lignes.Where(l => !l.Actif),
            _ => Lignes.AsEnumerable(),
        };

        LignesAffichees.Clear();
        foreach (var ligne in visibles) LignesAffichees.Add(ligne);
    }
```

Dans `ChargerElevesAsync`, dans le bloc `finally` existant, après `OnPropertyChanged(nameof(ToutSelectionne));`, ajouter :

```csharp
            AppliquerFiltre();
```

(`using System.Linq;` est déjà présent en tête du fichier.)

- [ ] **Step 4: Vérifier que les tests passent (sauf celui skippé)**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter ElevesListeViewModelFiltreTests`
Expected: PASS pour les 3 tests non skippés.

- [ ] **Step 5: Remplacer l'`ItemsSource` de la `ListBox`**

Dans `ElevesListeView.axaml`, sur `<ListBox x:Name="ListeEleves" ItemsSource="{Binding Lignes}" ...>`, remplacer par `ItemsSource="{Binding LignesAffichees}"`.

- [ ] **Step 6: Remplacer les 2 chips + boutons Filtrer/densité par le segmented control**

Supprimer entièrement le `StackPanel` des 2 `controls:Chip` (`FiltreCycleVisible`/`FiltreStatutVisible`) et, dans le `Grid` de la toolbar, le `Button` "Filtrer" (`Grid.Column="1"`) et le `Button` de densité (`Grid.Column="4"`). Les remplacer par (voir spec, Pilier 2, pour le `ControlTheme` `segment` complet) :

```xml
<StackPanel Grid.Column="1" Orientation="Horizontal" Spacing="1">
  <RadioButton GroupName="FiltreStatut" Classes="segment" Content="Tous"
               IsChecked="{Binding FiltreStatut, Converter={x:Static local:EnumEgalConverter.Instance}, ConverterParameter={x:Static vm:FiltreStatutEleve.Tous}}" />
  <RadioButton GroupName="FiltreStatut" Classes="segment" Content="Actifs"
               IsChecked="{Binding FiltreStatut, Converter={x:Static local:EnumEgalConverter.Instance}, ConverterParameter={x:Static vm:FiltreStatutEleve.Actifs}}" />
  <RadioButton GroupName="FiltreStatut" Classes="segment" Content="Inactifs"
               IsChecked="{Binding FiltreStatut, Converter={x:Static local:EnumEgalConverter.Instance}, ConverterParameter={x:Static vm:FiltreStatutEleve.Inactifs}}" />
</StackPanel>
```

(`xmlns:local="using:GenieSoft.Client.Converters"` à ajouter aux attributs de `UserControl` si absent.) Retirer aussi les propriétés désormais inutilisées `FiltreCycleVisible`/`FiltreStatutVisible` et les commandes `RetirerFiltreCycle`/`RetirerFiltreStatut` d'`ElevesListeViewModel.cs`.

- [ ] **Step 7: Implémenter `EnumEgalConverter`**

```csharp
// src/GenieSoft.Client/GenieSoft.Client/Converters/EnumEgalConverter.cs
using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace GenieSoft.Client.Converters;

/// <summary>Pilote un groupe de RadioButton par une seule propriété d'enum :
/// Convert retourne vrai si la valeur liée égale ConverterParameter,
/// ConvertBack retourne ConverterParameter quand IsChecked devient vrai (ne
/// fait rien quand il devient faux — le passage à l'option cochée suivante
/// du même GroupName déclenchera son propre ConvertBack).</summary>
public sealed class EnumEgalConverter : IValueConverter
{
    public static readonly EnumEgalConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is not null && value.Equals(parameter);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? parameter : BindingOperations.DoNothing;
}
```

- [ ] **Step 8: Ajouter le style `segment`**

Créer (ou compléter un fichier existant adapté) `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Segmented.axaml` :

```xml
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                     xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Style Selector="RadioButton.segment">
    <Setter Property="Padding">
      <Setter.Value>
        <Thickness>0</Thickness>
      </Setter.Value>
    </Setter>
    <Setter Property="Template">
      <ControlTemplate>
        <Border Background="{DynamicResource SurfaceSunkenBrush}"
                BorderBrush="{DynamicResource LineBrush}"
                BorderThickness="1"
                CornerRadius="{DynamicResource RadiusControl}"
                Padding="10,6">
          <ContentPresenter Content="{TemplateBinding Content}"
                             HorizontalAlignment="Center" VerticalAlignment="Center" />
        </Border>
      </ControlTemplate>
    </Setter>
  </Style>
  <Style Selector="RadioButton.segment:checked /template/ Border">
    <Setter Property="Background" Value="{DynamicResource SageTintBrush}" />
    <Setter Property="TextElement.Foreground" Value="{DynamicResource Sage700Brush}" />
  </Style>
</ResourceDictionary>
```

Ajouter ce fichier à la fusion des `ResourceDictionary` de l'application (`App.axaml`, `<ResourceDictionary.MergedDictionaries>`, même liste que les autres fichiers de `Resources/Controls/`).

- [ ] **Step 9: Build + suite complète, y compris visuel manuel**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client && dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: build 0 erreur, tests passent. Lancer ensuite `dotnet run --project src/GenieSoft.Client/GenieSoft.Client.Desktop`, ouvrir "Élèves", cliquer les 3 options du segmented control et vérifier visuellement le filtrage et l'état "coché".

- [ ] **Step 10: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Converters/EnumEgalConverter.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesListeViewModelFiltreTests.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesListeViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/Views/Eleves/ElevesListeView.axaml \
        src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Segmented.axaml \
        src/GenieSoft.Client/GenieSoft.Client/App.axaml
git commit -m "feat(client): filtre de statut réel (Tous/Actifs/Inactifs) remplace les chips et boutons inertes"
```

---

### Task 4: En-tête réduit à une action

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Views/Eleves/ElevesListeView.axaml`

**Interfaces:**
- Consumes : `NaviguerVersNouvelEleveCommand`, `NaviguerVersNouvelleInscriptionCommand` (existants, inchangés).

Cette tâche est purement visuelle (aucune nouvelle logique de ViewModel), donc pas de cycle TDD rouge/vert — vérification par build + contrôle manuel.

- [ ] **Step 1: Remplacer `controls:PageHeader.Actions`**

Remplacer le contenu actuel (bouton "Importer" + "Inscrire un élève" + "Nouvel élève", tous visibles) par :

```xml
<controls:PageHeader.Actions>
  <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space3}">
    <Button Classes="ghost icon" ToolTip.Tip="Plus d'actions">
      <controls:Icon Data="{DynamicResource IconMore}" Size="{DynamicResource IconSm}" />
      <Button.Flyout>
        <Flyout Placement="BottomEdgeAlignedRight">
          <StackPanel>
            <Button Classes="dropdown-item">
              <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
                <controls:Icon Data="{DynamicResource IconUpload}" />
                <TextBlock Text="Importer" />
              </StackPanel>
            </Button>
            <Button Classes="dropdown-item" Command="{Binding NaviguerVersNouvelleInscriptionCommand}">
              <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
                <controls:Icon Data="{DynamicResource IconLayers}" />
                <TextBlock Text="Inscrire un élève" />
              </StackPanel>
            </Button>
          </StackPanel>
        </Flyout>
      </Button.Flyout>
    </Button>
    <Button Classes="primary" Command="{Binding NaviguerVersNouvelEleveCommand}">
      <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
        <controls:Icon Data="{DynamicResource IconPlus}" Size="{DynamicResource IconSm}" />
        <TextBlock Text="Nouvel élève" />
      </StackPanel>
    </Button>
  </StackPanel>
</controls:PageHeader.Actions>
```

- [ ] **Step 2: Build + suite complète**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client && dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: build 0 erreur, tests passent (aucun test ne verrouille la structure exacte de `PageHeader.Actions` a priori — vérifier qu'aucun test existant, ex. un test de comptage de boutons dans l'en-tête, ne casse ; sinon l'ajuster).

- [ ] **Step 3: Contrôle manuel**

Lancer l'application, écran "Élèves" : vérifier que seul "Nouvel élève" est visible en permanence, que "…" ouvre un menu avec "Importer"/"Inscrire un élève", et que "Inscrire un élève" navigue toujours vers l'écran d'inscription.

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Views/Eleves/ElevesListeView.axaml
git commit -m "feat(client): réduit l'en-tête Éleves à une seule action primaire visible"
```

---

### Task 5: Bloc "Élèves archivés récemment" + réactivation réelle

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesListeViewModelReactivationTests.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/EleveLigne.cs` (+`EstEnCoursDeReactivation`)
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesListeViewModel.cs` (+`ElevesArchivesRecemment`, `BlocAttentionDeplie`, `ReactiverAsync`)
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Views/Eleves/ElevesListeView.axaml` (bloc attention)
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesListeViewModelFiltreTests.cs` (dé-skipper le test laissé en attente à la Task 3)

**Interfaces:**
- Produces: `ElevesListeViewModel.ElevesArchivesRecemment` (`ObservableCollection<EleveLigne>`), `ReactiverCommand` (`IAsyncRelayCommand<EleveLigne>`), `BasculerBlocAttentionCommand`.
- Consumes: `IStatutEleveRepository.ObtenirStatutsElevesAsync`, `IEleveRepository.ChangerStatutAsync` (existants, mêmes signatures qu'`ArchiverAsync`).

- [ ] **Step 1: Écrire le test (échec attendu)**

```csharp
// src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesListeViewModelReactivationTests.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

public class ElevesListeViewModelReactivationTests
{
    private sealed class FakeEleveRepository : IEleveRepository
    {
        public bool ChangerStatutAppele { get; private set; }
        public Guid? DernierStatutDemande { get; private set; }

        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>(
            [
                new EleveApiDto(Guid.NewGuid(), "M-0002", "Oumarou", "Sani", Guid.NewGuid(), false),
            ]);

        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
        {
            ChangerStatutAppele = true;
            DernierStatutDemande = nouveauStatutId;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeStatutEleveRepository : IStatutEleveRepository
    {
        public static readonly Guid IdActif = Guid.NewGuid();

        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(
            [
                new StatutEleveApiDto(IdActif, "ACTIF", "Actif", true),
                new StatutEleveApiDto(Guid.NewGuid(), "INACTIF", "Inactif", true),
            ]);
    }

    private sealed class FakeStatutEleveRepositorySansActif : IStatutEleveRepository
    {
        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(
            [
                new StatutEleveApiDto(Guid.NewGuid(), "INACTIF", "Inactif", true),
            ]);
    }

    [Fact]
    public async Task ReactiverAsyncAppelleChangerStatutAvecLeStatutActifPuisRecharge()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var repoEleves = new FakeEleveRepository();
            var vm = new ElevesListeViewModel(repoEleves, new FakeStatutEleveRepository());
            var ligne = vm.Lignes.Single();

            await vm.ReactiverCommand.ExecuteAsync(ligne);

            Assert.True(repoEleves.ChangerStatutAppele);
            Assert.Equal(FakeStatutEleveRepository.IdActif, repoEleves.DernierStatutDemande);
            Assert.False(ligne.EstEnCoursDeReactivation);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task ReactiverAsyncSansStatutActifConfigureSignaleUneErreurSansAppelerLApi()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var repoEleves = new FakeEleveRepository();
            var vm = new ElevesListeViewModel(repoEleves, new FakeStatutEleveRepositorySansActif());
            var ligne = vm.Lignes.Single();

            await vm.ReactiverCommand.ExecuteAsync(ligne);

            Assert.False(repoEleves.ChangerStatutAppele);
            Assert.NotNull(vm.ErreurChargement);
            Assert.False(ligne.EstEnCoursDeReactivation);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
```

- [ ] **Step 2: Vérifier l'échec**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter ElevesListeViewModelReactivationTests`
Expected: FAIL (compilation — `ReactiverCommand`, `EstEnCoursDeReactivation` n'existent pas).

- [ ] **Step 3: Ajouter `EstEnCoursDeReactivation` sur `EleveLigne`**

Dans `EleveLigne.cs`, ajouter (à côté d'`EstSelectionne`) :

```csharp
    [ObservableProperty]
    public partial bool EstEnCoursDeReactivation { get; set; }
```

- [ ] **Step 4: Implémenter `ReactiverAsync`, `ElevesArchivesRecemment`, `BlocAttentionDeplie`**

Dans `ElevesListeViewModel.cs`, ajouter :

```csharp
    public ObservableCollection<EleveLigne> ElevesArchivesRecemment { get; } = [];

    [ObservableProperty]
    public partial bool BlocAttentionDeplie { get; set; }

    [RelayCommand]
    private void BasculerBlocAttention() => BlocAttentionDeplie = !BlocAttentionDeplie;

    [RelayCommand]
    private async Task ReactiverAsync(EleveLigne ligne)
    {
        ligne.EstEnCoursDeReactivation = true;
        try
        {
            var statuts = await _serviceStatutsEleves.ObtenirStatutsElevesAsync(CancellationToken.None);
            var statutActif = statuts.FirstOrDefault(s => s.Code == "ACTIF");
            if (statutActif is null)
            {
                ErreurChargement = "Aucun statut « Actif » n'est configuré pour cet établissement — impossible de réactiver.";
                return;
            }

            await _serviceEleves.ChangerStatutAsync(ligne.Id, statutActif.Id, CancellationToken.None);
            await ChargerElevesAsync();
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
        }
        finally
        {
            ligne.EstEnCoursDeReactivation = false;
        }
    }
```

Dans `AppliquerFiltre` (Task 3), ajouter le recalcul du bloc attention (indépendant de `FiltreStatut`) :

```csharp
        ElevesArchivesRecemment.Clear();
        foreach (var ligne in Lignes.Where(l => !l.Actif).Take(5)) ElevesArchivesRecemment.Add(ligne);
```

- [ ] **Step 5: Vérifier que les tests passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "ElevesListeViewModelReactivationTests|ElevesListeViewModelFiltreTests"`
Expected: PASS pour tous, y compris `LeBlocAttentionMontreLesInactifsQuelQueSoitLeFiltreActif` (retirer son `Skip` maintenant que `ElevesArchivesRecemment` existe).

- [ ] **Step 6: Ajouter le bloc XAML**

Dans `ElevesListeView.axaml`, juste avant le `Border` `IsVisible="{Binding EstPret}"` du tableau (`.table-scroll`), insérer :

```xml
<Border IsVisible="{Binding ElevesArchivesRecemment.Count}"
        Classes="card"
        Background="{DynamicResource WarnTintBrush}"
        BorderBrush="{DynamicResource LineBrush}"
        BorderThickness="1"
        CornerRadius="{DynamicResource RadiusCard}">
  <Border.Margin>
    <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourceEnMargeBasse}" ConverterParameter="Space4" />
  </Border.Margin>
  <Border.Padding>
    <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
  </Border.Padding>
  <StackPanel Spacing="{DynamicResource Space2}">
    <Button Classes="ghost" Command="{Binding BasculerBlocAttentionCommand}">
      <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
        <controls:Icon Data="{DynamicResource IconAlertCircle}" Foreground="{DynamicResource WarnBrush}" />
        <TextBlock Text="{Binding ElevesArchivesRecemment.Count, StringFormat='{}{0} élève(s) archivé(s) récemment'}" FontWeight="{DynamicResource WeightSemibold}" />
        <controls:Icon Data="{DynamicResource IconChevronDown}" />
      </StackPanel>
    </Button>
    <ItemsControl x:Name="ListeAttention" IsVisible="{Binding BlocAttentionDeplie}"
                  ItemsSource="{Binding ElevesArchivesRecemment}">
      <ItemsControl.ItemTemplate>
        <DataTemplate DataType="vm:EleveLigne">
          <Grid ColumnDefinitions="Auto,*,Auto" Margin="0,4,0,4">
            <Border Grid.Column="0" Classes="avatar avatar-sm"
                    Classes.teinte-0="{Binding EstTeinte0}" Classes.teinte-1="{Binding EstTeinte1}"
                    Classes.teinte-2="{Binding EstTeinte2}" Classes.teinte-3="{Binding EstTeinte3}">
              <TextBlock Text="{Binding Initiales}" />
            </Border>
            <TextBlock Grid.Column="1" Text="{Binding Nom}" VerticalAlignment="Center" Margin="8,0,0,0" />
            <controls:Spinner Grid.Column="2" IsVisible="{Binding EstEnCoursDeReactivation}" />
            <Button Grid.Column="2" Classes="ghost sm"
                    IsVisible="{Binding !EstEnCoursDeReactivation}"
                    Command="{Binding ((vm:ElevesListeViewModel)DataContext).ReactiverCommand, ElementName=ListeAttention}"
                    CommandParameter="{Binding}"
                    Content="Réactiver" />
          </Grid>
        </DataTemplate>
      </ItemsControl.ItemTemplate>
    </ItemsControl>
  </StackPanel>
</Border>
```

- [ ] **Step 7: Build + suite complète**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client && dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: build 0 erreur, tous les tests passent.

- [ ] **Step 8: Test headless du bouton Réactiver dans le bloc attention**

Ajouter à `ElevesListeViewModelReactivationTests.cs` (ou un fichier `AvaloniaFact` dédié, même patron qu'`ElevesListeViewFlyoutTests.cs`) un test qui construit `ElevesListeView`, déplie le bloc attention, et vérifie que le bouton "Réactiver" résolu via `ElementName=ListeAttention` expose bien `vm.ReactiverCommand` (même structure de test que le Fix 7 du ModalHost pour `ArchiverCommand`, adaptée à ce nouvel `ItemsControl` nommé).

- [ ] **Step 9: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesListeViewModelReactivationTests.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesListeViewModelFiltreTests.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/EleveLigne.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesListeViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/Views/Eleves/ElevesListeView.axaml
git commit -m "feat(client): bloc 'Élèves archivés récemment' avec réactivation en un clic"
```

---

### Task 6: Volet de consultation + navigation clavier + "Ouvrir la fiche complète"

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesListeViewVoletTests.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesListeViewModel.cs` (+`LigneConsultee`, `FermerConsultationCommand`, `OuvrirFicheCompleteCommand`)
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Views/Eleves/ElevesListeView.axaml` (mise en page 2 colonnes + volet)
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Light.axaml`, `Theme.Dark.axaml`, `Utilitaires.axaml` (+clé `FicheVoletW`, à côté de `ModalW`/`ModalWLg`)

**Interfaces:**
- Produces: `ElevesListeViewModel.LigneConsultee` (`EleveLigne?`, observable, `TwoWay` avec `ListBox.SelectedItem`).
- Consumes: `ContexteFicheEleve.Prochain` (Task 1), route `"eleves-fiche"` (Task 1), `ArchiverCommand` (existant), `ReactiverCommand` (Task 5).

- [ ] **Step 1: Écrire le test (échec attendu) — sélectionner une ligne ouvre le volet**

```csharp
// src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesListeViewVoletTests.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.Views.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

public class ElevesListeViewVoletTests
{
    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>(
            [
                new EleveApiDto(Guid.NewGuid(), "M-0001", "Awa", "Kader", Guid.NewGuid(), true),
                new EleveApiDto(Guid.NewGuid(), "M-0002", "Boubacar", "Diallo", Guid.NewGuid(), true),
            ]);

        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
            => Task.CompletedTask;
    }

    private sealed class FakeStatutEleveRepository : IStatutEleveRepository
    {
        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>([]);
    }

    [AvaloniaFact]
    public void SelectionnerUneLigneDeLaListBoxOuvreLeVolet()
    {
        SessionUtilisateur.Fermer();
        try
        {
            ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
            var vue = new ElevesListeView();

            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = new ElevesListeViewModel(new FakeEleveRepository(), new FakeStatutEleveRepository());
            vue.DataContext = vm;

            var fenetre = new Window { Width = 1200, Height = 700, Content = vue };
            fenetre.Show();
            fenetre.Measure(new Size(1200, 700));
            fenetre.Arrange(new Rect(0, 0, 1200, 700));

            var listeEleves = vue.FindControl<ListBox>("ListeEleves");
            Assert.NotNull(listeEleves);

            listeEleves!.SelectedItem = vm.LignesAffichees[1];

            Assert.Same(vm.LignesAffichees[1], vm.LigneConsultee);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void OuvrirFicheCompleteDefinitLeContexteEtDemandeLaNavigation()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = new ElevesListeViewModel(new FakeEleveRepository(), new FakeStatutEleveRepository());
            vm.LigneConsultee = vm.Lignes[0];

            string? cleDemandee = null;
            vm.NavigationDemandee += (_, cle) => cleDemandee = cle;

            vm.OuvrirFicheCompleteCommand.Execute(null);

            Assert.Equal("eleves-fiche", cleDemandee);
            Assert.Same(vm.Lignes[0], ContexteFicheEleve.Prochain);
        }
        finally
        {
            ContexteFicheEleve.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void FermerConsultationRemetLigneConsulteeANull()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = new ElevesListeViewModel(new FakeEleveRepository(), new FakeStatutEleveRepository());
            vm.LigneConsultee = vm.Lignes[0];

            vm.FermerConsultationCommand.Execute(null);

            Assert.Null(vm.LigneConsultee);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
```

- [ ] **Step 2: Vérifier l'échec**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter ElevesListeViewVoletTests`
Expected: FAIL (compilation — `LigneConsultee`, `OuvrirFicheCompleteCommand`, `FermerConsultationCommand` n'existent pas ; `SelectedItem` non lié sur la `ListBox`).

- [ ] **Step 3: Implémenter les propriétés et commandes**

Dans `ElevesListeViewModel.cs`, ajouter :

```csharp
    [ObservableProperty]
    public partial EleveLigne? LigneConsultee { get; set; }

    [RelayCommand]
    private void FermerConsultation() => LigneConsultee = null;

    [RelayCommand(CanExecute = nameof(PeutOuvrirFicheComplete))]
    private void OuvrirFicheComplete()
    {
        if (LigneConsultee is null) return;
        ContexteFicheEleve.Prochain = LigneConsultee;
        NavigationDemandee?.Invoke(this, "eleves-fiche");
    }

    private bool PeutOuvrirFicheComplete() => LigneConsultee is not null;
```

Ajouter `using GenieSoft.Client.Services;` si absent (déjà présent, `ServiceModal`/`ServiceEleves` y sont référencés).

- [ ] **Step 4: Lier `SelectedItem` sur la `ListBox`**

Dans `ElevesListeView.axaml`, sur `<ListBox x:Name="ListeEleves" ItemsSource="{Binding LignesAffichees}" ...>`, ajouter :

```xml
         SelectedItem="{Binding LigneConsultee, Mode=TwoWay}"
```

- [ ] **Step 5: Vérifier que les tests passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter ElevesListeViewVoletTests`
Expected: PASS (3 tests). Si `SelectionnerUneLigneDeLaListBoxOuvreLeVolet` échoue parce que `SelectedItem` en `SelectionMode="Multiple"` ne se met pas à jour comme prévu, c'est l'hypothèse comportementale documentée dans la spec (Pilier 1) qui est fausse — dans ce cas, passer `SelectionMode="Single"` sur la `ListBox` (les cases à cocher de sélection groupée restent indépendantes, elles ne lisent jamais `ListBox.SelectedItems`) et re-tester avant de continuer.

- [ ] **Step 6: Mise en page 2 colonnes + contenu du volet**

Restructurer `ElevesListeView.axaml` : le `Border MaxWidth="{DynamicResource ContentMax}"` racine (actuellement un unique `StackPanel` à l'intérieur) devient un `Grid ColumnDefinitions="*,Auto"` où la colonne 0 contient l'actuel `StackPanel` (page-header, toolbar, bloc attention, tableau, pagination, bulk-bar) et la colonne 1 le nouveau volet :

```xml
<Border Grid.Column="1"
        Width="{DynamicResource FicheVoletW}"
        IsVisible="{Binding LigneConsultee, Converter={x:Static ObjectConverters.IsNotNull}}"
        Background="{DynamicResource SurfaceBrush}"
        BorderBrush="{DynamicResource LineBrush}"
        BorderThickness="1,0,0,0">
  <Border.Transitions>
    <Transitions>
      <DoubleTransition Property="Opacity" Duration="{DynamicResource DurationBase}" Easing="{DynamicResource EaseStandard}" />
    </Transitions>
  </Border.Transitions>
  <Border.Padding>
    <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space5,Space4" />
  </Border.Padding>
  <StackPanel Spacing="{DynamicResource Space4}" DataContext="{Binding LigneConsultee}">
    <Button Classes="ghost icon sm" HorizontalAlignment="Right"
            Command="{Binding $parent[UserControl].((vm:ElevesListeViewModel)DataContext).FermerConsultationCommand}">
      <controls:Icon Data="{DynamicResource IconX}" />
    </Button>
    <Border Classes="avatar avatar-lg" HorizontalAlignment="Center"
            Classes.teinte-0="{Binding EstTeinte0}" Classes.teinte-1="{Binding EstTeinte1}"
            Classes.teinte-2="{Binding EstTeinte2}" Classes.teinte-3="{Binding EstTeinte3}">
      <TextBlock Text="{Binding Initiales}" />
    </Border>
    <TextBlock Text="{Binding Nom}" Classes="text-card-title" HorizontalAlignment="Center" />
    <TextBlock Text="{Binding Matricule}" Classes="small muted" HorizontalAlignment="Center" />
    <controls:Badge HorizontalAlignment="Center" Classes.success="{Binding EstActif}" Classes.danger="{Binding EstInactif}" Content="{Binding StatutLibelle}" />
    <Button Classes="primary" HorizontalAlignment="Stretch" Content="Ouvrir la fiche complète"
            Command="{Binding $parent[UserControl].((vm:ElevesListeViewModel)DataContext).OuvrirFicheCompleteCommand}" />
    <Button Classes="ghost destructive" HorizontalAlignment="Stretch" IsVisible="{Binding EstActif}" Content="Archiver"
            Command="{Binding $parent[UserControl].((vm:ElevesListeViewModel)DataContext).ArchiverCommand}"
            CommandParameter="{Binding}" />
    <Button Classes="ghost" HorizontalAlignment="Stretch" IsVisible="{Binding EstInactif}" Content="Réactiver"
            Command="{Binding $parent[UserControl].((vm:ElevesListeViewModel)DataContext).ReactiverCommand}"
            CommandParameter="{Binding}" />
  </StackPanel>
</Border>
```

Le `DataContext="{Binding LigneConsultee}"` sur le `StackPanel` interne fait que tous les bindings simples (`Nom`, `Matricule`, `Initiales`, `EstActif`...) visent directement l'`EleveLigne` consultée, tandis que les `Command` remontent explicitement au `DataContext` du `UserControl` (`ElevesListeViewModel`) via `$parent[UserControl]` — patron nécessaire ici (contrairement à `ElementName=ListeEleves` utilisé pour le Flyout des lignes) car ce volet n'est pas dans un `Popup`/`NameScope` séparé, un simple `$parent` suffit et est plus direct.

- [ ] **Step 7: Ajouter la clé `FicheVoletW`**

Dans `Theme.Light.axaml`, `Theme.Dark.axaml` et/ou `Utilitaires.axaml` (là où vivent déjà `ModalW`/`ModalWLg`), ajouter :

```xml
<x:Double x:Key="FicheVoletW">360</x:Double>
```

- [ ] **Step 8: Build + suite complète**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client && dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests`
Expected: build 0 erreur, tous les tests passent (suite complète du projet, pas seulement les nouveaux fichiers).

- [ ] **Step 9: Contrôle manuel complet**

Lancer `dotnet run --project src/GenieSoft.Client/GenieSoft.Client.Desktop`, écran "Élèves" : cliquer une ligne → le volet s'ouvre avec la bonne identité ; flèches ↑/↓ (focus sur la liste) → le volet suit ; "Ouvrir la fiche complète" → l'écran "Fiche élève" s'affiche avec le VRAI nom/matricule/statut en en-tête (Notes/Versements restent la démonstration statique, attendu) ; "Fermer" (icône X) → le volet se referme ; "Archiver"/"Réactiver" depuis le volet fonctionnent identiquement à ceux du menu "…"/du bloc attention.

- [ ] **Step 10: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesListeViewVoletTests.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesListeViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/Views/Eleves/ElevesListeView.axaml \
        src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Light.axaml \
        src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Dark.axaml \
        src/GenieSoft.Client/GenieSoft.Client/Resources/Utilitaires.axaml
git commit -m "feat(client): volet de consultation Éleves avec navigation clavier et fiche complète réelle"
```

---

## Exécution

Cinq piliers, six tâches TDD, chacune indépendamment testable et déployable. Ce plan est proposé pour exécution en **subagent-driven-development** (un sous-agent frais par tâche, revue après chacune, revue finale de branche à la fin) — cohérent avec la façon dont le plan ModalHost a été exécuté.
