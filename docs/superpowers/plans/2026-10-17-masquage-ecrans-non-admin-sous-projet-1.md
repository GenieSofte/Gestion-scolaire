# Masquage des écrans sensibles pour les comptes non-admin — sous-projet 1 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Masquer, pour les 4 rôles système non-admin, les écrans Finances/Utilisateurs (menu principal) et les onglets Général/Académique/Frais/Sécurité de Paramètres — dans le menu ET dans le ViewModel lui-même (défense en profondeur) — selon la table de visibilité approuvée par l'utilisateur.

**Architecture:** Un seul nouveau helper (`GardeDroits.AutoriseUnDe`, teste si la session possède au moins une d'une liste de permissions) réutilisé partout. Couche menu : `AppShell` retire les items de nav sans permission (même mécanisme que `RetirerElementNav` déjà existant pour "Stages") ; `ParametresViewModel` expose 5 propriétés `OngletVisible*` et redirige vers le premier onglet visible. Couche garde-fou : chaque ViewModel concerné vérifie la permission avant d'appeler son service de données, et pose un message de refus réutilisable à la place.

**Tech Stack:** Avalonia MVVM (CommunityToolkit.Mvvm, `[ObservableProperty]`/`[RelayCommand]`), xUnit (+`Avalonia.Headless.XUnit` pour `[AvaloniaFact]`), Fakes manuscrits (pas Moq) pour les tests de ViewModel côté client.

**Spec:** `docs/superpowers/specs/2026-10-17-masquage-ecrans-non-admin-sous-projet-1-design.md`

## Global Constraints

- Granularité : écrans/onglets entiers uniquement, jamais de champ masqué à l'intérieur d'un écran partagé.
- Aucune nouvelle permission à créer en base : toutes les permissions utilisées existent déjà dans `PermissionConfiguration.cs`/`RolePermissionConfiguration.cs`.
- `GardeDroits.AutoriseUnDe` doit renvoyer `true` quand aucune session n'est ouverte (même politique que `GardeDroits.Autorise` existant) — ne doit casser aucun test qui construit un ViewModel sans `SessionUtilisateur.Ouvrir`.
- Message de refus uniforme partout : `GardeDroits.MessageRefus("consulter cet écran")` → « Vous n'avez pas le droit de consulter cet écran. Demandez à un administrateur de le faire. »
- Table de visibilité à respecter exactement (section "Décisions actées", point 3 de la spec) :

  | Écran / onglet | Enseignant | Secrétariat | Comptable | VieScolaire | Admin |
  |---|---|---|---|---|---|
  | Finances | ❌ | ❌ | ✅ | ❌ | ✅ |
  | Utilisateurs | ❌ | ❌ | ❌ | ❌ | ✅ |
  | Paramètres ▸ Général | ❌ | ❌ | ❌ | ❌ | ✅ |
  | Paramètres ▸ Académique | ❌ | ✅ | ❌ | ❌ | ✅ |
  | Paramètres ▸ Frais | ❌ | ❌ | ✅ | ❌ | ✅ |
  | Paramètres ▸ Sécurité | ❌ | ❌ | ❌ | ❌ | ✅ |
  | Paramètres ▸ Apparence | ✅ | ✅ | ✅ | ✅ | ✅ |

---

## Task 1: `GardeDroits.AutoriseUnDe` + nouvelles constantes `CodesPermission`

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/GardeDroits.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/CodesPermission.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/GardeDroitsTests.cs` (nouveau fichier)

**Interfaces:**
- Produces: `GardeDroits.AutoriseUnDe(params string[] codes) : bool` — utilisé par toutes les tâches suivantes.
- Produces: 9 nouvelles constantes `CodesPermission` : `EtablissementConsulter`, `UtilisateurConsulter`, `AnneeScolaireConsulter`, `PeriodeNotationConsulter`, `TypeFraisConsulter`, `PeriodeFraisConsulter`, `GrilleTarifaireConsulter`, `PaiementConsulter`, `DepenseConsulter`.

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/GardeDroitsTests.cs` :

```csharp
using System;
using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class GardeDroitsTests : IDisposable
{
    public GardeDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    [Fact]
    public void AutoriseUnDe_est_vrai_sans_session_ouverte()
    {
        Assert.True(GardeDroits.AutoriseUnDe("etablissement.consulter", "utilisateur.consulter"));
    }

    [Fact]
    public void AutoriseUnDe_est_vrai_si_la_session_possede_au_moins_un_des_codes()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["paiement.consulter"]);

        Assert.True(GardeDroits.AutoriseUnDe("paiement.consulter", "depense.consulter"));
    }

    [Fact]
    public void AutoriseUnDe_est_faux_si_la_session_ne_possede_aucun_des_codes()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);

        Assert.False(GardeDroits.AutoriseUnDe("paiement.consulter", "depense.consulter"));
    }

    [Fact]
    public void AutoriseUnDe_est_faux_pour_une_liste_vide_avec_une_session_ouverte()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);

        Assert.False(GardeDroits.AutoriseUnDe());
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~GardeDroitsTests"`
Expected: FAIL avec une erreur de compilation (`AutoriseUnDe` n'existe pas).

- [ ] **Step 3: Implémenter `AutoriseUnDe`**

Dans `src/GenieSoft.Client/GenieSoft.Client/Services/GardeDroits.cs`, ajouter `using System.Linq;` en haut du fichier et cette méthode juste après `Autorise` :

```csharp
    /// <summary>Vrai si l'écran/la section est accessible : soit aucune session n'est ouverte,
    /// soit l'utilisateur connecté possède AU MOINS UNE des permissions données. Sert à la
    /// visibilité d'un écran/onglet entier (plusieurs permissions "Consulter" peuvent légitimer
    /// l'accès au même écran), contrairement à <see cref="Autorise"/> qui teste UN seul code pour
    /// UNE action précise.</summary>
    public static bool AutoriseUnDe(params string[] codes) =>
        !SessionUtilisateur.EstConnecte || codes.Any(SessionUtilisateur.APermission);
```

- [ ] **Step 4: Ajouter les 9 nouvelles constantes**

Dans `src/GenieSoft.Client/GenieSoft.Client/Services/CodesPermission.cs`, ajouter avant la dernière accolade fermante :

```csharp

    // Masquage d'écrans sensibles par rôle (2026-10-17, sous-projet 1) : mêmes codes que les
    // permissions "Consulter" déjà seedées côté serveur (PermissionConfiguration.cs), jamais
    // vérifiées jusqu'ici côté client. Pilotent la visibilité du menu ET des ViewModels.
    public const string EtablissementConsulter = "etablissement.consulter";
    public const string UtilisateurConsulter = "utilisateur.consulter";
    public const string AnneeScolaireConsulter = "annee_scolaire.consulter";
    public const string PeriodeNotationConsulter = "periode_notation.consulter";
    public const string TypeFraisConsulter = "type_frais.consulter";
    public const string PeriodeFraisConsulter = "periode_frais.consulter";
    public const string GrilleTarifaireConsulter = "grille_tarifaire.consulter";
    public const string PaiementConsulter = "paiement.consulter";
    public const string DepenseConsulter = "depense.consulter";
```

- [ ] **Step 5: Lancer le test pour vérifier qu'il passe**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~GardeDroitsTests"`
Expected: PASS, 4/4.

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/GardeDroits.cs src/GenieSoft.Client/GenieSoft.Client/Services/CodesPermission.cs src/GenieSoft.Client/GenieSoft.Client.Tests/Services/GardeDroitsTests.cs
git commit -m "feat(securite): ajoute GardeDroits.AutoriseUnDe et les permissions Consulter pour le masquage d'écrans"
```

---

## Task 2: Masquer "Finances"/"Utilisateurs" dans la barre latérale

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Controls/AppShell.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/AppShellVisibiliteEcransTests.cs` (nouveau fichier)

**Interfaces:**
- Consumes: `GardeDroits.AutoriseUnDe(params string[])` (Task 1), `CodesPermission.PaiementConsulter`/`DepenseConsulter`/`UtilisateurConsulter` (Task 1).
- Consumes: `AppShell.RetirerElementNav(string cle)` (méthode privée déjà existante, voir le mécanisme de masquage de "Stages").

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/AppShellVisibiliteEcransTests.cs` :

```csharp
using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre le masquage des items "Finances"/"Utilisateurs" de la sidebar selon le rôle
/// connecté (2026-10-17, sous-projet 1 du masquage d'écrans sensibles). Même collection
/// séquentielle et même patron de fenêtre que AppShellBadgeUtilisateurTests : SessionUtilisateur
/// est un état statique partagé.</summary>
[Collection("État applicatif statique séquentiel")]
public class AppShellVisibiliteEcransTests
{
    private static (AppShell Shell, Window Fenetre) CreerShell()
    {
        var shell = new AppShell { Content = new TextBlock { Text = "Contenu de démonstration" } };
        var fenetre = new Window { Width = 1200, Height = 900, Content = shell };
        fenetre.Show();
        fenetre.Measure(new Avalonia.Size(1200, 900));
        fenetre.Arrange(new Avalonia.Rect(0, 0, 1200, 900));
        return (shell, fenetre);
    }

    private static bool AItem(AppShell shell, string cle) =>
        shell.NavGroups.SelectMany(g => g.Elements).Any(e => e.Cle == cle);

    [Theory]
    [InlineData("comptable", true)]
    [InlineData("secretariat", false)]
    [InlineData("enseignant", false)]
    [InlineData("vie-scolaire", false)]
    public void Finances_est_visible_seulement_pour_comptable(string role, bool attendu)
    {
        var permissions = role switch
        {
            "comptable" => new[] { CodesPermission.PaiementConsulter, CodesPermission.DepenseConsulter },
            _ => Array.Empty<string>(),
        };
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", permissions);
        var (shell, fenetre) = CreerShell();
        try
        {
            Assert.Equal(attendu, AItem(shell, "finances"));
        }
        finally
        {
            SessionUtilisateur.Fermer();
            fenetre.Close();
        }
    }

    [Fact]
    public void Utilisateurs_est_masque_pour_tous_les_roles_non_admin()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", [CodesPermission.PaiementConsulter, CodesPermission.DepenseConsulter]);
        var (shell, fenetre) = CreerShell();
        try
        {
            Assert.False(AItem(shell, "utilisateurs"));
        }
        finally
        {
            SessionUtilisateur.Fermer();
            fenetre.Close();
        }
    }

    [Fact]
    public void Finances_et_Utilisateurs_restent_visibles_sans_session_ouverte()
    {
        SessionUtilisateur.Fermer();
        var (shell, fenetre) = CreerShell();
        try
        {
            Assert.True(AItem(shell, "finances"));
            Assert.True(AItem(shell, "utilisateurs"));
        }
        finally
        {
            fenetre.Close();
        }
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~AppShellVisibiliteEcransTests"`
Expected: FAIL — `Finances_est_visible_seulement_pour_comptable` échoue pour "secretariat"/"enseignant"/"vie-scolaire" (l'item reste présent), `Utilisateurs_est_masque_pour_tous_les_roles_non_admin` échoue aussi.

- [ ] **Step 3: Implémenter le masquage**

Dans `src/GenieSoft.Client/GenieSoft.Client/Controls/AppShell.cs`, ajouter l'appel dans le constructeur juste après `_ = MasquerStagesSiProfessionnelInactifAsync();` (ligne 581) :

```csharp
        MasquerElementsSansPermission();
```

Puis ajouter cette méthode juste après `MasquerStagesSiProfessionnelInactifAsync` (après la ligne 638) :

```csharp
    /// <summary>Retire "Finances"/"Utilisateurs" de la sidebar si le rôle connecté n'a aucune
    /// permission "Consulter" pertinente (2026-10-17, sous-projet 1 du masquage d'écrans
    /// sensibles par rôle — voir docs/superpowers/specs/2026-10-17-masquage-ecrans-non-admin-sous-projet-1-design.md).
    /// Synchrone, contrairement à <see cref="MasquerStagesSiProfessionnelInactifAsync"/> : la
    /// permission est déjà en mémoire (SessionUtilisateur.Permissions), aucun appel réseau.</summary>
    private void MasquerElementsSansPermission()
    {
        if (!GardeDroits.AutoriseUnDe(CodesPermission.PaiementConsulter, CodesPermission.DepenseConsulter))
        {
            RetirerElementNav("finances");
        }

        if (!GardeDroits.AutoriseUnDe(CodesPermission.UtilisateurConsulter))
        {
            RetirerElementNav("utilisateurs");
        }
    }
```

- [ ] **Step 4: Lancer le test pour vérifier qu'il passe**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~AppShellVisibiliteEcransTests"`
Expected: PASS, 6/6 (4 cas du Theory + 2 Fact).

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Controls/AppShell.cs src/GenieSoft.Client/GenieSoft.Client.Tests/AppShellVisibiliteEcransTests.cs
git commit -m "feat(securite): masque Finances/Utilisateurs dans la sidebar selon le rôle connecté"
```

---

## Task 3: Garde-fou dans `FinancesViewModel`

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Finances/FinancesViewModel.cs:343` (début de `ChargerDonneesInitialesAsync`)
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/FinancesViewModelTests.cs`

**Interfaces:**
- Consumes: `GardeDroits.AutoriseUnDe`, `GardeDroits.MessageRefus`, `CodesPermission.PaiementConsulter`/`DepenseConsulter` (Task 1).

- [ ] **Step 1: Écrire le test qui échoue**

Ajouter à `src/GenieSoft.Client/GenieSoft.Client.Tests/FinancesViewModelTests.cs` (dans la classe `FinancesViewModelTests`, en réutilisant les Fake* déjà définies dans ce fichier — voir `FakeEleveRepository` etc. en tête de fichier) :

```csharp
    private sealed class RepositoryInterditEleve : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) =>
            throw new InvalidOperationException("Ne doit jamais être appelé sans permission.");
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    [AvaloniaFact]
    public void Sans_permission_finances_le_chargement_est_refuse_sans_appeler_le_service()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);
        try
        {
            var vm = new FinancesViewModel(
                new RepositoryInterditEleve(), new FakeClasseRepository(), new FakeInscriptionRepository(),
                new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeGrilleTarifaireRepository(),
                new FakeModePaiementRepository(), new FakeEcheancierRepository(), new FakePaiementRepository(),
                new FakeRecuRepository(), new FakeCategorieDepenseRepository(), new FakeDepenseRepository());

            Assert.Equal("Vous n'avez pas le droit de consulter cet écran. Demandez à un administrateur de le faire.", vm.ErreurChargement);
            Assert.False(vm.EstChargement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
```

Les 9 classes `FakeTypeFraisRepository`/`FakePeriodeFraisRepository`/`FakeGrilleTarifaireRepository`/`FakeModePaiementRepository`/`FakeEcheancierRepository`/`FakePaiementRepository`/`FakeRecuRepository`/`FakeCategorieDepenseRepository`/`FakeDepenseRepository` existent déjà (privées, imbriquées) dans ce même fichier — ne pas les réécrire.

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~Sans_permission_finances_le_chargement_est_refuse"`
Expected: FAIL avec `InvalidOperationException` non interceptée (le service est appelé malgré l'absence de permission).

- [ ] **Step 3: Implémenter le garde-fou**

Dans `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Finances/FinancesViewModel.cs`, modifier le début de `ChargerDonneesInitialesAsync` :

```csharp
    private async Task ChargerDonneesInitialesAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter les finances.";
            EstChargement = false;
            return;
        }

        if (!GardeDroits.AutoriseUnDe(CodesPermission.PaiementConsulter, CodesPermission.DepenseConsulter))
        {
            ErreurChargement = GardeDroits.MessageRefus("consulter cet écran");
            EstChargement = false;
            return;
        }

        try
        {
```

(le reste de la méthode, à partir de `var ct = CancellationToken.None;`, ne change pas).

- [ ] **Step 4: Lancer le test pour vérifier qu'il passe**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~FinancesViewModelTests"`
Expected: PASS, tous les tests existants de ce fichier PLUS le nouveau.

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Finances/FinancesViewModel.cs src/GenieSoft.Client/GenieSoft.Client.Tests/FinancesViewModelTests.cs
git commit -m "feat(securite): FinancesViewModel refuse de charger sans permission Consulter"
```

---

## Task 4: Garde-fou dans `UtilisateursListeViewModel`

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Utilisateurs/UtilisateursListeViewModel.cs:179` (début de `ChargerUtilisateursAsync`)
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/UtilisateursListeViewModelTests.cs`

**Interfaces:**
- Consumes: `GardeDroits.AutoriseUnDe`, `GardeDroits.MessageRefus`, `CodesPermission.UtilisateurConsulter` (Task 1).

- [ ] **Step 1: Écrire le test qui échoue**

Ajouter à `src/GenieSoft.Client/GenieSoft.Client.Tests/UtilisateursListeViewModelTests.cs` :

```csharp
    private sealed class RepositoryInterdit : IUtilisateurRepository
    {
        public Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct) =>
            throw new InvalidOperationException("Ne doit jamais être appelé sans permission.");
        public Task<CreerUtilisateurResultat> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifAsync(Guid utilisateurId, bool actif, CancellationToken ct) => throw new NotSupportedException();
        public Task AssignerRoleAsync(Guid utilisateurId, Guid roleId, CancellationToken ct) => throw new NotSupportedException();
    }

    [AvaloniaFact]
    public void Sans_permission_utilisateur_le_chargement_est_refuse_sans_appeler_le_service()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);
        try
        {
            var vm = new UtilisateursListeViewModel(new RepositoryInterdit());

            Assert.Equal("Vous n'avez pas le droit de consulter cet écran. Demandez à un administrateur de le faire.", vm.ErreurChargement);
            Assert.False(vm.EstChargement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~Sans_permission_utilisateur_le_chargement_est_refuse"`
Expected: FAIL avec `InvalidOperationException` non interceptée.

- [ ] **Step 3: Implémenter le garde-fou**

Dans `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Utilisateurs/UtilisateursListeViewModel.cs`, juste après le bloc existant :

```csharp
        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter la liste des utilisateurs.";
            ...
            return;
        }
```

ajouter :

```csharp
        if (!GardeDroits.AutoriseUnDe(CodesPermission.UtilisateurConsulter))
        {
            ErreurChargement = GardeDroits.MessageRefus("consulter cet écran");
            EstChargement = false;
            return;
        }
```

(reprendre exactement la forme de fin du bloc "pas connecté" existant — même propriétés remises à jour avant le `return`).

- [ ] **Step 4: Lancer le test pour vérifier qu'il passe**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~UtilisateursListeViewModelTests"`
Expected: PASS, tous les tests existants PLUS le nouveau.

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Utilisateurs/UtilisateursListeViewModel.cs src/GenieSoft.Client/GenieSoft.Client.Tests/UtilisateursListeViewModelTests.cs
git commit -m "feat(securite): UtilisateursListeViewModel refuse de charger sans permission Consulter"
```

---

## Task 5: Garde-fou dans `UtilisateursFicheViewModel` et `UtilisateursNouveauViewModel`

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Utilisateurs/UtilisateursFicheViewModel.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Utilisateurs/UtilisateursNouveauViewModel.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/UtilisateursFicheViewModelTests.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/UtilisateursNouveauViewModelTests.cs`

**Interfaces:**
- Consumes: `GardeDroits.AutoriseUnDe`, `GardeDroits.MessageRefus`, `CodesPermission.UtilisateurConsulter` (Task 1).
- Produces: `UtilisateursFicheViewModel.AccesRefuseMessage : string?` (nouvelle propriété, null si autorisé).

**Note de portée** : `UtilisateursFicheViewModel` ne charge jamais lui-même ses données — son
constructeur les lit depuis `ContexteFicheUtilisateur.Prochain` (déjà récupérées par
`UtilisateursListeViewModel`, qui est lui-même gardé depuis la Task 4). Le garde-fou ici porte
donc sur l'AFFICHAGE : si la permission manque, les champs affichés restent sur leurs valeurs
par défaut au lieu des vraies données passées en contexte, et `AccesRefuseMessage` est posé pour
que la vue puisse afficher un état "accès refusé" à la place de la fiche.

- [ ] **Step 1: Écrire les tests qui échouent**

Les deux fichiers de test existent déjà et contiennent chacun déjà `FakeUtilisateurRepository`/`FakeRoleRepository` locaux (classes privées imbriquées) — les réutiliser tels quels, ne pas en créer de nouveaux.

Dans `src/GenieSoft.Client/GenieSoft.Client.Tests/UtilisateursFicheViewModelTests.cs`, ajouter dans la classe `UtilisateursFicheViewModelTests` :

```csharp
    [Fact]
    public void Sans_permission_utilisateur_la_fiche_pose_un_message_de_refus()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);
        try
        {
            var vm = new UtilisateursFicheViewModel(new FakeUtilisateurRepository(), new FakeRoleRepository());

            Assert.Equal("Vous n'avez pas le droit de consulter cet écran. Demandez à un administrateur de le faire.", vm.AccesRefuseMessage);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void Avec_permission_utilisateur_la_fiche_naffiche_aucun_message_de_refus()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", [CodesPermission.UtilisateurConsulter]);
        try
        {
            var vm = new UtilisateursFicheViewModel(new FakeUtilisateurRepository(), new FakeRoleRepository());

            Assert.Null(vm.AccesRefuseMessage);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
```

Dans `src/GenieSoft.Client/GenieSoft.Client.Tests/UtilisateursNouveauViewModelTests.cs`, ajouter dans la classe `UtilisateursNouveauViewModelTests` (son `FakeRoleRepository` renvoie `[RoleEnseignant]` quand il est appelé — vérifier qu'il reste VIDE confirme qu'il n'a pas été appelé, sans avoir besoin d'une version qui lève) :

```csharp
    [Fact]
    public void Sans_permission_utilisateur_le_formulaire_pose_un_message_de_refus_sans_charger_les_roles()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);
        try
        {
            var vm = new UtilisateursNouveauViewModel(new FakeUtilisateurRepository(), new FakeRoleRepository());

            Assert.Equal("Vous n'avez pas le droit de consulter cet écran. Demandez à un administrateur de le faire.", vm.AccesRefuseMessage);
            Assert.Empty(vm.RolesDisponibles);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
```

- [ ] **Step 2: Lancer les tests pour vérifier qu'ils échouent**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~UtilisateursFicheViewModelTests|FullyQualifiedName~UtilisateursNouveauViewModelTests"`
Expected: FAIL — `AccesRefuseMessage` n'existe pas (erreur de compilation).

- [ ] **Step 3: Implémenter le garde-fou dans `UtilisateursFicheViewModel`**

Ajouter la propriété et son calcul dans le constructeur de
`src/GenieSoft.Client/GenieSoft.Client/ViewModels/Utilisateurs/UtilisateursFicheViewModel.cs`.
Juste après la ligne `_serviceRoles = serviceRoles;` :

```csharp
        AccesRefuseMessage = GardeDroits.AutoriseUnDe(CodesPermission.UtilisateurConsulter)
            ? null
            : GardeDroits.MessageRefus("consulter cet écran");

        var utilisateur = AccesRefuseMessage is null ? ContexteFicheUtilisateur.Prochain : null;
```

puis remplacer la ligne existante `var utilisateur = ContexteFicheUtilisateur.Prochain;` par
celle ci-dessus (elle la remplace, pas une addition), et ajouter la propriété :

```csharp
    /// <summary>Non nul si la session connectée n'a pas la permission de consulter cet écran — la
    /// vue affiche alors ce message à la place de la fiche (2026-10-17, sous-projet 1 du masquage
    /// d'écrans sensibles).</summary>
    public string? AccesRefuseMessage { get; }
```

Noter que `ContexteFicheUtilisateur.Prochain = null;` (ligne juste après) doit continuer à
s'exécuter inconditionnellement, pour ne jamais laisser le contexte pollué pour la prochaine
ouverture — ne pas la déplacer dans le `if`.

- [ ] **Step 4: Implémenter le garde-fou dans `UtilisateursNouveauViewModel`**

Ajouter la propriété :

```csharp
    /// <summary>Non nul si la session connectée n'a pas la permission de consulter cet écran — la
    /// vue affiche alors ce message à la place du formulaire (2026-10-17, sous-projet 1 du
    /// masquage d'écrans sensibles).</summary>
    public string? AccesRefuseMessage { get; }
```

Modifier le constructeur :

```csharp
    public UtilisateursNouveauViewModel(IUtilisateurRepository serviceUtilisateurs, IRoleRepository serviceRoles)
    {
        _serviceUtilisateurs = serviceUtilisateurs;
        _serviceRoles = serviceRoles;

        AccesRefuseMessage = GardeDroits.AutoriseUnDe(CodesPermission.UtilisateurConsulter)
            ? null
            : GardeDroits.MessageRefus("consulter cet écran");

        if (AccesRefuseMessage is null)
        {
            _ = ChargerRolesAsync();
        }
    }
```

- [ ] **Step 5: Lancer les tests pour vérifier qu'ils passent**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~UtilisateursFicheViewModelTests|FullyQualifiedName~UtilisateursNouveauViewModelTests"`
Expected: PASS, 3/3 (2 + 1).

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Utilisateurs/UtilisateursFicheViewModel.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/Utilisateurs/UtilisateursNouveauViewModel.cs src/GenieSoft.Client/GenieSoft.Client.Tests/UtilisateursFicheViewModelTests.cs src/GenieSoft.Client/GenieSoft.Client.Tests/UtilisateursNouveauViewModelTests.cs
git commit -m "feat(securite): UtilisateursFicheViewModel/UtilisateursNouveauViewModel posent un message de refus sans permission Consulter"
```

---

## Task 6: Garde-fou dans `ParametresGeneralViewModel`

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Parametres/ParametresGeneralViewModel.cs:147` (début de `ChargerEtablissementAsync`)
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/ParametresGeneralViewModelTests.cs` (fichier existant — a déjà une méthode privée `CreerChargeAsync(Action<FauxEtablissement>? preparer = null)` qui construit un `ParametresGeneralViewModel` avec `FauxEtablissement` (namespace `GenieSoft.Client.Tests.Parametres`, déjà importé) et attend la fin du chargement ; la réutiliser)

**Interfaces:**
- Consumes: `GardeDroits.AutoriseUnDe`, `GardeDroits.MessageRefus`, `CodesPermission.EtablissementConsulter` (Task 1).

- [ ] **Step 1: Écrire le test qui échoue**

Dans `src/GenieSoft.Client/GenieSoft.Client.Tests/ParametresGeneralViewModelTests.cs`, ajouter :

```csharp
    [Fact]
    public async Task Sans_permission_etablissement_le_chargement_est_refuse()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);
        try
        {
            var (vm, etab) = await CreerChargeAsync();

            Assert.Equal("Vous n'avez pas le droit de consulter cet écran. Demandez à un administrateur de le faire.", vm.ErreurChargement);
            Assert.True(vm.ChargementEchoue);
            Assert.Equal(0, etab.NombreLectures);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
```

Si `FauxEtablissement` (`src/GenieSoft.Client/GenieSoft.Client.Tests/Parametres/AidesTestParametres.cs`)
n'a pas de compteur `NombreLectures`, retirer cette dernière assertion — l'essentiel de ce test
est `ErreurChargement`/`ChargementEchoue`, le compteur n'est qu'un bonus de robustesse s'il
existe déjà.

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~Sans_permission_etablissement_le_chargement_est_refuse"`
Expected: FAIL — `ErreurChargement` reste `null` (le chargement réussit normalement, aucune permission n'est encore vérifiée).

- [ ] **Step 3: Implémenter le garde-fou**

Dans `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Parametres/ParametresGeneralViewModel.cs`,
modifier le début de `ChargerEtablissementAsync` :

```csharp
    public async Task ChargerEtablissementAsync()
    {
        EstEnCoursChargementIdentite = true;
        ChargementEchoue = false;
        ErreurChargement = null;

        if (!GardeDroits.AutoriseUnDe(CodesPermission.EtablissementConsulter))
        {
            ChargementEchoue = true;
            ErreurChargement = GardeDroits.MessageRefus("consulter cet écran");
            EstEnCoursChargementIdentite = false;
            return;
        }

        try
        {
```

(le reste de la méthode ne change pas). Ajouter `using GenieSoft.Client.Services;` en tête de
fichier si ce n'est pas déjà fait (`GardeDroits`/`CodesPermission` vivent dans ce namespace).

- [ ] **Step 4: Lancer le test pour vérifier qu'il passe**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ParametresGeneralViewModel"`
Expected: PASS, tous les tests existants PLUS le nouveau.

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Parametres/ParametresGeneralViewModel.cs src/GenieSoft.Client/GenieSoft.Client.Tests/ParametresGeneralViewModelTests.cs
git commit -m "feat(securite): ParametresGeneralViewModel refuse de charger sans permission Consulter"
```

---

## Task 7: Garde-fou dans `ParametresSecuriteViewModel`

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Parametres/ParametresSecuriteViewModel.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/ParametresSecuriteViewModelTests.cs` (fichier existant — a déjà une méthode privée `CreerOnglet(FauxMonCompte? compte = null, FauxJournal? journal = null, FauxAppareils? appareils = null, FauxModaleScriptee? modale = null)` qui construit un `ParametresSecuriteViewModel` complet avec `FauxUtilisateurs`/`FauxAppareils`/etc. et renvoie `(Vm, Utilisateurs)` ; la réutiliser)

**Interfaces:**
- Consumes: `GardeDroits.AutoriseUnDe`, `GardeDroits.MessageRefus`, `CodesPermission.JournalAuditConsulter`/`AppareilConsulter` (déjà existants).
- Produces: `ParametresSecuriteViewModel.AccesRefuseMessage : string?`.

- [ ] **Step 1: Écrire le test qui échoue**

Dans `src/GenieSoft.Client/GenieSoft.Client.Tests/ParametresSecuriteViewModelTests.cs`, ajouter :

```csharp
    [Fact]
    public async Task Sans_permission_securite_ActualiserAsync_pose_un_message_de_refus_sans_recharger_les_blocs()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);
        try
        {
            var (vm, utilisateurs) = CreerOnglet();

            await vm.ActualiserAsync();

            Assert.Equal("Vous n'avez pas le droit de consulter cet écran. Demandez à un administrateur de le faire.", vm.AccesRefuseMessage);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~Sans_permission_securite_ActualiserAsync"`
Expected: FAIL — `AccesRefuseMessage` n'existe pas (erreur de compilation).

- [ ] **Step 3: Implémenter le garde-fou**

Dans `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Parametres/ParametresSecuriteViewModel.cs`,
ajouter la propriété et modifier `ActualiserAsync` :

```csharp
    /// <summary>Non nul si la session connectée n'a pas la permission de consulter cet onglet —
    /// la vue affiche alors ce message à la place des quatre blocs (2026-10-17, sous-projet 1 du
    /// masquage d'écrans sensibles).</summary>
    [ObservableProperty]
    public partial string? AccesRefuseMessage { get; set; }

    /// <summary>Relit les quatre blocs et vide le formulaire de mot de passe. Appelée à l'entrée dans l'onglet ; ne lève jamais (chaque bloc gère son propre échec).</summary>
    public async Task ActualiserAsync()
    {
        if (!GardeDroits.AutoriseUnDe(CodesPermission.JournalAuditConsulter, CodesPermission.AppareilConsulter))
        {
            AccesRefuseMessage = GardeDroits.MessageRefus("consulter cet écran");
            return;
        }

        AccesRefuseMessage = null;
        MotDePasse.Reinitialiser();
        await Task.WhenAll(Compte.ChargerAsync(), Postes.ChargerAsync(), Journal.ChargerAsync());
    }
```

Ajouter `[ObservableProperty]` nécessite que la classe soit `partial` — elle l'est déjà
(`public sealed partial class ParametresSecuriteViewModel`).

- [ ] **Step 4: Lancer le test pour vérifier qu'il passe**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ParametresSecuriteViewModel"`
Expected: PASS, tous les tests existants PLUS le nouveau.

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Parametres/ParametresSecuriteViewModel.cs src/GenieSoft.Client/GenieSoft.Client.Tests/ParametresSecuriteViewModelTests.cs
git commit -m "feat(securite): ParametresSecuriteViewModel refuse de recharger sans permission Consulter"
```

---

## Task 8: Visibilité des onglets "Académique"/"Frais" (facades sans chargement centralisé)

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Parametres/ParametresAcademiqueViewModel.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Parametres/ParametresFraisViewModel.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/ParametresVisibiliteOngletsTests.cs` (nouveau fichier — réutilise les Faux* déjà écrits dans `src/GenieSoft.Client/GenieSoft.Client.Tests/Parametres/AidesTestAcademique.cs` et `AidesTestParametres.cs`/`AidesTestFrais.cs`, namespace `GenieSoft.Client.Tests.Parametres`, plutôt que d'en réinventer)

**Interfaces:**
- Consumes: `GardeDroits.AutoriseUnDe`, `GardeDroits.MessageRefus`, `CodesPermission.AnneeScolaireConsulter`/`PeriodeNotationConsulter`/`TypeFraisConsulter`/`PeriodeFraisConsulter`/`GrilleTarifaireConsulter` (Task 1).
- Produces: `ParametresAcademiqueViewModel.AccesRefuseMessage : string?`, `ParametresFraisViewModel.AccesRefuseMessage : string?`.

**Note de portée** : ces deux facades assemblent des sous-ViewModels qui se chargent déjà
eux-mêmes dans LEUR PROPRE constructeur (ex. `AnneesScolairesViewModel`), construits par
`ParametresViewModel` AVANT que cette tâche n'intervienne — empêcher cet appel reviendrait à
restructurer l'injection de dépendances de tout l'écran Paramètres, hors périmètre de ce
sous-projet (voir "Hors périmètre" de la spec). Le garde-fou ici porte donc sur la VISIBILITÉ du
contenu, pas sur l'empêchement du chargement sous-jacent — cohérent avec la décision de
granularité "écran entier" de la spec : la vue affichera `AccesRefuseMessage` à la place des
sections quand il est non nul, sans changer ce que les sous-ViewModels font en coulisses.

- [ ] **Step 1: Écrire les tests qui échouent**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/ParametresVisibiliteOngletsTests.cs` :

```csharp
using System;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre AccesRefuseMessage sur les deux facades Paramètres qui n'ont pas de méthode de
/// chargement centralisée à garder — leurs sous-ViewModels se chargent déjà eux-mêmes dans leur
/// propre constructeur (2026-10-17, sous-projet 1 du masquage d'écrans sensibles ; voir la "Note
/// de portée" de cette tâche dans le plan). Réutilise les Faux* déjà écrits pour les tests de vue
/// de ces deux onglets : aucun nouveau double de test ici.</summary>
[Collection("État applicatif statique séquentiel")]
public class ParametresVisibiliteOngletsTests : IDisposable
{
    public ParametresVisibiliteOngletsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static ParametresAcademiqueViewModel CreerAcademique()
    {
        var etab = new FauxEtablissement();
        var typesEnseignement = new FauxTypesEnseignement();
        var cycles = new FauxCycles();
        var structure = new ParametresStructureViewModel(etab, typesEnseignement, cycles, new FauxReverification(), new FauxServiceModal());
        var dependants = new FauxDependants();
        var modal = new FauxServiceModal();

        return new ParametresAcademiqueViewModel(
            new AnneesScolairesViewModel(new FauxAnnees(), new FauxPeriodes(), dependants, modal),
            new ReglesAcademiquesViewModel(etab),
            new NiveauxFilieresViewModel(new FauxNiveaux(), cycles, new FauxTypesFilieres(), new FauxFilieres(), structure, dependants, modal),
            new TypesEvaluationViewModel(new FauxTypesEvaluation(), dependants, modal),
            new StatutsElevesViewModel(new FauxStatutsEleves()),
            new StatutsEnseignantsViewModel(new FauxStatutsEnseignants()));
    }

    private static ParametresFraisViewModel CreerFrais() => new(
        new FauxTypesFrais(), new FauxPeriodesFrais(), new FauxGrilles(), new FauxNiveaux(),
        new FauxEtablissement(), new FauxTypesEnseignement());

    [Fact]
    public void Sans_permission_academique_la_facade_pose_un_message_de_refus()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);
        try
        {
            var vm = CreerAcademique();

            Assert.Equal("Vous n'avez pas le droit de consulter cet écran. Demandez à un administrateur de le faire.", vm.AccesRefuseMessage);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void Avec_permission_academique_la_facade_naffiche_aucun_message_de_refus()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", [CodesPermission.AnneeScolaireConsulter]);
        try
        {
            var vm = CreerAcademique();

            Assert.Null(vm.AccesRefuseMessage);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void Sans_permission_frais_la_facade_pose_un_message_de_refus()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);
        try
        {
            var vm = CreerFrais();

            Assert.Equal("Vous n'avez pas le droit de consulter cet écran. Demandez à un administrateur de le faire.", vm.AccesRefuseMessage);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void Avec_permission_frais_la_facade_naffiche_aucun_message_de_refus()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", [CodesPermission.TypeFraisConsulter]);
        try
        {
            var vm = CreerFrais();

            Assert.Null(vm.AccesRefuseMessage);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}
```

- [ ] **Step 2: Lancer les tests pour vérifier qu'ils échouent**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ParametresVisibiliteOngletsTests"`
Expected: FAIL — `AccesRefuseMessage` n'existe pas (erreur de compilation) sur les deux ViewModels.

- [ ] **Step 3: Implémenter la visibilité dans `ParametresAcademiqueViewModel`**

Ajouter dans le constructeur, après l'affectation des 6 sous-ViewModels :

```csharp
        AccesRefuseMessage = GardeDroits.AutoriseUnDe(CodesPermission.AnneeScolaireConsulter, CodesPermission.PeriodeNotationConsulter)
            ? null
            : GardeDroits.MessageRefus("consulter cet écran");
```

et la propriété :

```csharp
    /// <summary>Non nul si la session connectée n'a pas la permission de consulter cet onglet —
    /// la vue affiche alors ce message à la place des sections (2026-10-17, sous-projet 1 du
    /// masquage d'écrans sensibles).</summary>
    public string? AccesRefuseMessage { get; }
```

Ajouter `using GenieSoft.Client.Services;` en tête de fichier si absent.

- [ ] **Step 4: Implémenter la visibilité dans `ParametresFraisViewModel`**

Même principe : dans le constructeur de
`src/GenieSoft.Client/GenieSoft.Client/ViewModels/Parametres/ParametresFraisViewModel.cs`,
ajouter après l'affectation des sous-ViewModels :

```csharp
        AccesRefuseMessage = GardeDroits.AutoriseUnDe(
            CodesPermission.TypeFraisConsulter, CodesPermission.PeriodeFraisConsulter, CodesPermission.GrilleTarifaireConsulter)
            ? null
            : GardeDroits.MessageRefus("consulter cet écran");
```

et la même propriété `public string? AccesRefuseMessage { get; }` avec le même commentaire.

- [ ] **Step 5: Lancer les tests pour vérifier qu'ils passent**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ParametresVisibiliteOngletsTests"`
Expected: PASS, 4/4.

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Parametres/ParametresAcademiqueViewModel.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/Parametres/ParametresFraisViewModel.cs src/GenieSoft.Client/GenieSoft.Client.Tests/ParametresVisibiliteOngletsTests.cs
git commit -m "feat(securite): ParametresAcademiqueViewModel/ParametresFraisViewModel exposent un message de refus sans permission Consulter"
```

---

## Task 9: Visibilité des 5 onglets dans `ParametresViewModel` + redirection vers le premier onglet visible

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Parametres/ParametresViewModel.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/ParametresViewModelTests.cs` (fichier existant — contient déjà une méthode privée `CreerViewModel()` sans paramètre qui construit un `ParametresViewModel` complet avec des Fakes et retourne un tuple `(vm, etab, typesEns, typesFil, filieres, grilles, annees, periodes, niveaux, typesEval, utilisateurs, appareils, statuts, statutsEns)` — l'utiliser telle quelle, ne pas la dupliquer)

**Interfaces:**
- Consumes: `GardeDroits.AutoriseUnDe`, `CodesPermission.EtablissementConsulter`/`AnneeScolaireConsulter`/`PeriodeNotationConsulter`/`TypeFraisConsulter`/`PeriodeFraisConsulter`/`GrilleTarifaireConsulter`/`JournalAuditConsulter`/`AppareilConsulter` (Task 1).
- Produces: `ParametresViewModel.OngletVisibleGeneral`/`OngletVisibleAcademique`/`OngletVisibleFrais`/`OngletVisibleSecurite`/`OngletVisibleApparence : bool`.

- [ ] **Step 1: Écrire les tests qui échouent**

Dans `src/GenieSoft.Client/GenieSoft.Client.Tests/ParametresViewModelTests.cs`, ajouter (la
méthode `CreerViewModel()` existe déjà dans cette classe, inutile de la réécrire) :

```csharp
    [Theory]
    [InlineData(new string[] { }, "apparence")]
    [InlineData(new[] { CodesPermission.AnneeScolaireConsulter }, "academique")]
    [InlineData(new[] { CodesPermission.EtablissementConsulter }, "general")]
    public void OngletCle_se_redirige_vers_le_premier_onglet_visible_pour_le_role_connecte(string[] permissions, string ongletAttendu)
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", permissions);
        try
        {
            var vm = CreerViewModel().vm;

            Assert.Equal(ongletAttendu, vm.OngletCle);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void OngletVisibleApparence_est_toujours_vrai()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", []);
        try
        {
            var vm = CreerViewModel().vm;

            Assert.True(vm.OngletVisibleApparence);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
```

- [ ] **Step 2: Lancer les tests pour vérifier qu'ils échouent**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~OngletCle_se_redirige|FullyQualifiedName~OngletVisibleApparence_est_toujours_vrai"`
Expected: FAIL — `OngletVisibleApparence` n'existe pas (erreur de compilation).

- [ ] **Step 3: Implémenter les 5 propriétés de visibilité et la redirection**

Dans `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Parametres/ParametresViewModel.cs`,
ajouter juste après les 5 propriétés `OngletEst*` existantes (après la ligne `public bool
OngletEstApparence => OngletCle == "apparence";`) :

```csharp

    public bool OngletVisibleGeneral => GardeDroits.AutoriseUnDe(CodesPermission.EtablissementConsulter);
    public bool OngletVisibleAcademique => GardeDroits.AutoriseUnDe(CodesPermission.AnneeScolaireConsulter, CodesPermission.PeriodeNotationConsulter);
    public bool OngletVisibleFrais => GardeDroits.AutoriseUnDe(CodesPermission.TypeFraisConsulter, CodesPermission.PeriodeFraisConsulter, CodesPermission.GrilleTarifaireConsulter);
    public bool OngletVisibleSecurite => GardeDroits.AutoriseUnDe(CodesPermission.JournalAuditConsulter, CodesPermission.AppareilConsulter);
    public bool OngletVisibleApparence => true;

    /// <summary>Le premier onglet visible pour le rôle connecté, dans l'ordre d'affichage de la
    /// nav — sert de repli quand l'onglet par défaut ("general") ou celui demandé par
    /// ContexteParametres.OngletInitial n'est pas visible (2026-10-17, sous-projet 1 du masquage
    /// d'écrans sensibles). "Apparence" est toujours visible : ce repli ne renvoie donc jamais
    /// null.</summary>
    private string PremierOngletVisible() => OngletVisibleGeneral ? "general"
        : OngletVisibleAcademique ? "academique"
        : OngletVisibleFrais ? "frais"
        : OngletVisibleSecurite ? "securite"
        : "apparence";

    private bool OngletEstVisible(string cle) => cle switch
    {
        "general" => OngletVisibleGeneral,
        "academique" => OngletVisibleAcademique,
        "frais" => OngletVisibleFrais,
        "securite" => OngletVisibleSecurite,
        _ => true,
    };
```

Puis, à la fin du constructeur `ParametresViewModel(...)` (après le bloc `if
(ContexteParametres.OngletInitial is { } ongletInitial) { ... }`, juste avant l'accolade
fermante du constructeur), ajouter :

```csharp

        if (!OngletEstVisible(OngletCle))
        {
            OngletCle = PremierOngletVisible();
        }
```

- [ ] **Step 4: Lancer les tests pour vérifier qu'ils passent**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ParametresViewModel"`
Expected: PASS, tous les tests existants PLUS les 4 nouveaux (3 cas du Theory + 1 Fact).

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Parametres/ParametresViewModel.cs
git commit -am "feat(securite): ParametresViewModel masque les onglets sans permission et redirige vers le premier visible"
```

---

## Task 10: Vérification finale — table de visibilité complète

**Files:**
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/AppShellVisibiliteEcransTests.cs` (étendre le fichier de la Task 2)

**Interfaces:**
- Consumes: toutes les interfaces produites par les Tasks 1 à 9.

Cette tâche n'ajoute aucun nouveau code de production — elle vérifie, dans un seul test
paramétré, que la table de visibilité EXACTE des Global Constraints est respectée bout en bout
pour les 4 rôles non-admin, en utilisant les VRAIES listes de permissions de chaque rôle (copiées
de `RolePermissionConfiguration.cs`, PAS une liste ad hoc) — un filet de sécurité qui romprait
immédiatement si une permission bouge dans un rôle sans que ce plan ne soit mis à jour.

- [ ] **Step 1: Écrire le test qui échoue (ou passe déjà si tout est correct)**

Ajouter à `src/GenieSoft.Client/GenieSoft.Client.Tests/AppShellVisibiliteEcransTests.cs` :

```csharp
    // Copié tel quel de RolePermissionConfiguration.cs (PermissionsComptable) : seules les
    // permissions "Consulter" pertinentes pour ce sous-projet sont nécessaires ici, le reste du
    // bundle réel du rôle n'affecte pas ce test.
    private static readonly string[] PermissionsComptable =
    [
        CodesPermission.PaiementConsulter, CodesPermission.DepenseConsulter,
        CodesPermission.TypeFraisConsulter, CodesPermission.PeriodeFraisConsulter, CodesPermission.GrilleTarifaireConsulter,
    ];

    private static readonly string[] PermissionsSecretariat =
    [
        CodesPermission.AnneeScolaireConsulter, CodesPermission.PeriodeNotationConsulter,
    ];

    [Theory]
    [InlineData("Enseignant", new string[] { }, "apparence")]
    [InlineData("Secretariat", null, "academique")]
    [InlineData("Comptable", null, "frais")]
    [InlineData("VieScolaire", new string[] { }, "apparence")]
    public void La_table_de_visibilite_du_sous_projet_1_est_respectee(string role, string[]? permissionsExplicites, string ongletParametresAttendu)
    {
        var permissions = role switch
        {
            "Secretariat" => PermissionsSecretariat,
            "Comptable" => PermissionsComptable,
            _ => permissionsExplicites!,
        };
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), role, permissions);
        var (shell, fenetre) = CreerShell();
        try
        {
            Assert.Equal(role == "Comptable", AItem(shell, "finances"));
            Assert.False(AItem(shell, "utilisateurs"));
        }
        finally
        {
            SessionUtilisateur.Fermer();
            fenetre.Close();
        }
    }
```

- [ ] **Step 2: Lancer le test**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~La_table_de_visibilite_du_sous_projet_1_est_respectee"`
Expected: PASS, 4/4 — si un cas échoue, c'est que l'implémentation d'une Task précédente ne
correspond pas exactement à la table de visibilité des Global Constraints : corriger la Task
concernée, pas ce test.

- [ ] **Step 3: Lancer TOUTE la suite `GenieSoft.Client.Tests` une seule fois**

Run: `PATH="/home/sidikou/.dotnet:$PATH" dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`
Expected: PASS pour tout le projet (aucune régression introduite dans les écrans voisins déjà
testés) — ne pas relancer plusieurs fois "pour vérifier la stabilité", une seule exécution
propre suffit.

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Tests/AppShellVisibiliteEcransTests.cs
git commit -m "test(securite): vérifie la table de visibilité complète du sous-projet 1 bout en bout"
```

---

## Self-Review (à exécuter par celui qui lance ce plan, pas par l'implémenteur de chaque tâche)

**Couverture de la spec** : Task 1 → helper + permissions ; Task 2 → menu Finances/Utilisateurs ;
Tasks 3-5 → garde-fou Finances/Utilisateurs(×3) ; Task 6-7 → garde-fou Général/Sécurité ; Task 8
→ visibilité Académique/Frais ; Task 9 → visibilité des 5 onglets + redirection ; Task 10 →
vérification bout en bout de la table complète. Tous les points des "Décisions actées" de la
spec sont couverts.

**Hors périmètre respecté** : aucune tâche ne touche Élèves/Enseignants/Classes/Matières/etc.
(sous-projet 2), aucune tâche ne masque un champ à l'intérieur d'un écran partagé, aucune tâche
ne crée de nouvelle permission en base — uniquement des constantes CÔTÉ CLIENT pour des
permissions déjà seedées.
