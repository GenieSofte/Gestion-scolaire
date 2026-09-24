# Portails Élève/Parent Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Câbler `PortailEleveViewModel`/`PortailParentViewModel` (aujourd'hui 100 % démonstratifs) sur des données réelles, atteints depuis la Fiche Élève en accès ADMIN uniquement.

**Architecture:** Un nouveau holder statique `ContextePortailEleve` (patron `Contexte*` déjà utilisé 8x, dont `ContexteFicheEleve`/`ContexteTableauDeBordEnseignant`) transmet l'`EleveLigne` consulté depuis `ElevesFicheViewModel` vers les deux nouveaux ViewModels, qui chargent en parallèle les repositories réels déjà livrés (Inscriptions/Classes pour la classe courante, Notes+Évaluations+Matières pour le relevé, Présences pour l'alerte, et pour le Portail Parent seulement Échéanciers+Paiements pour les versements et Tuteurs+ÉlèvesTuteurs pour l'identité du tuteur). La logique de résolution/jointure commune aux deux écrans est factorisée dans un nouveau module pur `CalculsPortail` (DRY : évite de dupliquer deux fois la même jointure Notes/Évaluations/Matières et le même calcul d'alerte présences). Le retour vers la Fiche Élève repose sur le même mécanisme `IDemandeNavigation` que le reste du client, avec un correctif nécessaire dans `MainViewModel` : contrairement aux écrans enveloppés d'`AppShell`, les portails n'ont pas de `AppShell.Content` — la résolution de `IDemandeNavigation` doit donc aussi retomber sur le `DataContext` direct de l'écran courant.

**Tech Stack:** Avalonia UI (.NET 10), CommunityToolkit.Mvvm, xUnit.

**Spec:** docs/superpowers/specs/2026-09-24-portails-eleve-parent-design.md

## Global Constraints

- Nommage français partout (classes, méthodes, propriétés, variables) — cohérent avec l'existant.
- Aucun conteneur DI : chaque service est instancié directement (`new ServiceX()`), patron double constructeur partout (un constructeur parameterless qui compose les implémentations réelles, un constructeur avec paramètres pour les tests).
- **Accès ADMIN uniquement**, via `Contexte*`, atteint depuis la Fiche Élève — PAS le self-service élève/parent (rôle/FK Utilisateur↔Eleve/Tuteur/JWT/routage inexistants), qui reste un chantier séparé, territoire de Sidikou.
- **Repli sans contexte** : élève de démonstration **« Aminata Souleymane »** (matricule `NE-LSA-2026-0107`) — un `EleveLigne` construit en dur, jamais un tuple.
- **Retour vers la Fiche Élève** : transmettre l'objet `EleveLigne` REÇU tel quel (`ContexteFicheEleve.Prochain = _eleve;`) — **jamais un nouvel `EleveLigne(...)` reconstruit** avec des champs par défaut. Leçon retenue du défaut C2 de la revue finale du Tableau de bord Enseignant (commit `20179cc`).
- **Colonne Appréciation retirée** du tableau Notes des deux portails (`NoteApiDto` n'a aucun champ appréciation — décision actée, pas de texte inventé). Le paramètre `Appreciation` du record `NoteLigne` existant reste (pas de nouveau type dupliqué) mais est toujours construit à `""` et n'est plus lu par le XAML.
- **Services `*Local` par défaut** pour tout sauf Tuteur/ÉlèveTuteur : `ServiceInscriptionsLocal`, `ServiceClassesLocal`, `ServiceNotesLocal`, `ServiceEvaluationsLocal`, `ServiceMatieresLocal`, `ServicePresencesLocal`, `ServiceEcheanciersLocal`, `ServicePaiementsLocal` existent tous et sont hors-ligne-first. `ITuteurRepository`/`IEleveTuteurRepository` restent servis par `ServiceTuteurs`/`ServiceElevesTuteurs` (HTTP) — vérifié dans le code, aucune version `*Local` n'existe pour ceux-ci.
- **Premier tuteur lié affiché seulement** (Portail Parent) — un élève avec plusieurs tuteurs n'affiche que le premier en V1, limite connue documentée.
- TDD sur toute logique de résolution/filtrage/agrégation (classe courante, jointure notes/évaluations/matières, versements dérivés échéancier+paiement, compteur d'alerte présences, résolution du premier tuteur) — pas de test dédié sur la simple transcription XAML (littéraux → bindings).
- **Hors périmètre explicite (ne pas câbler)** : emploi du temps du jour, eyebrow établissement/année, stat-grid détaillé au-delà de l'identité/classe/alerte présences, boutons "Accès rapides"/"Bulletin imprimable" (aucune capacité PDF dans ce client), déconnexion, bascule de thème — tous restent des littéraux/inertes.

---

### Task 1: Navigation d'entrée — `ContextePortailEleve` + commandes sur la Fiche Élève + clés de navigation

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ContextePortailEleve.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesFicheViewModel.cs` (juste après `OnClasseAfficheeChanged`, avant `AjouterTuteurAsync`)
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs` (2 nouvelles clés `_ecranParCleNav` + correctif `_contenuAbonne`)
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesFicheViewModelPortailsTests.cs` (nouveau fichier — aucun test n'existe encore pour `ElevesFicheViewModel`)

**Interfaces:**
- Consomme : `ElevesFicheViewModel._eleve` (champ privé existant, type `EleveLigne?`).
- Produit : `ContextePortailEleve.Prochain` (type `EleveLigne?`, lu par les Tasks 4/6) ; clés de navigation `"eleves-portail-eleve"`/`"eleves-portail-parent"` (consommées par `MainViewModel._ecranParCleNav`, pointant vers les entrées `Ecrans` existantes "Portail élève"/"Portail parent", déjà construites avec le constructeur parameterless).

- [ ] **Step 1: Créer `ContextePortailEleve.cs`**

```csharp
using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.Services;

/// <summary>Transmet l'élève à afficher à la prochaine construction de
/// PortailEleveViewModel/PortailParentViewModel, quand la navigation vient
/// d'ElevesFicheViewModel (menu "…", VoirPortailEleveCommand/
/// VoirPortailParentCommand — accès ADMIN uniquement, PAS un self-service
/// élève/parent). Lu UNE SEULE FOIS puis remis à null — même patron que
/// ContexteFicheEleve/ContexteTableauDeBordEnseignant.</summary>
public static class ContextePortailEleve
{
    public static EleveLigne? Prochain { get; set; }
}
```

- [ ] **Step 2: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesFicheViewModelPortailsTests.cs` :

```csharp
using System;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre VoirPortailEleve/VoirPortailParent, ajoutées le
/// 2026-09-24 — même patron que VoirCarteScolaire/VoirCertificat
/// (ElevesFicheViewModel). Utilise le constructeur parameterless
/// (ElevesFicheViewModel()) : SessionUtilisateur n'est pas ouverte dans ce
/// fichier, donc ChargerAsync court-circuite avant tout appel HTTP réel
/// (même convention que ContexteFicheEleveTests.cs).</summary>
public class ElevesFicheViewModelPortailsTests
{
    [Fact]
    public void VoirPortailElevePoseLeContextePortailEtDemandeLaNavigation()
    {
        ContexteFicheEleve.Prochain = null;
        ContextePortailEleve.Prochain = null;
        try
        {
            var ligneOrigine = new EleveLigne(Guid.NewGuid(), "Awa", "Kader", "M-0042", actif: true);
            ContexteFicheEleve.Prochain = ligneOrigine;
            var fiche = new ElevesFicheViewModel();
            string? ecranDemande = null;
            fiche.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            fiche.VoirPortailEleveCommand.Execute(null);

            // Même référence transmise, jamais reconstruite (leçon C2 de la
            // revue finale du Tableau de bord Enseignant).
            Assert.Same(ligneOrigine, ContextePortailEleve.Prochain);
            Assert.Equal("eleves-portail-eleve", ecranDemande);
        }
        finally
        {
            ContexteFicheEleve.Prochain = null;
            ContextePortailEleve.Prochain = null;
        }
    }

    [Fact]
    public void VoirPortailParentPoseLeContextePortailEtDemandeLaNavigation()
    {
        ContexteFicheEleve.Prochain = null;
        ContextePortailEleve.Prochain = null;
        try
        {
            var ligneOrigine = new EleveLigne(Guid.NewGuid(), "Awa", "Kader", "M-0042", actif: true);
            ContexteFicheEleve.Prochain = ligneOrigine;
            var fiche = new ElevesFicheViewModel();
            string? ecranDemande = null;
            fiche.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            fiche.VoirPortailParentCommand.Execute(null);

            Assert.Same(ligneOrigine, ContextePortailEleve.Prochain);
            Assert.Equal("eleves-portail-parent", ecranDemande);
        }
        finally
        {
            ContexteFicheEleve.Prochain = null;
            ContextePortailEleve.Prochain = null;
        }
    }
}
```

- [ ] **Step 3: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ElevesFicheViewModelPortailsTests"`
Expected: FAIL (compilation) — `ContextePortailEleve`/`VoirPortailEleveCommand`/`VoirPortailParentCommand` n'existent pas encore.

- [ ] **Step 4: Ajouter les commandes à `ElevesFicheViewModel`**

Dans `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesFicheViewModel.cs`, insérer juste après :

```csharp
    partial void OnClasseAfficheeChanged(string value) => VoirEmploiDuTempsCommand.NotifyCanExecuteChanged();
```

le nouveau code :

```csharp

    /// <summary>"Voir le portail élève" (menu "…") : aperçu ADMIN réel du
    /// portail élève de cet élève — pas un self-service élève (hors
    /// périmètre, voir le commentaire de tête de PortailEleveViewModel).</summary>
    [RelayCommand]
    private void VoirPortailEleve()
    {
        if (_eleve is null) return;
        ContextePortailEleve.Prochain = _eleve;
        NavigationDemandee?.Invoke(this, "eleves-portail-eleve");
    }

    /// <summary>"Voir le portail parent" (menu "…") : aperçu ADMIN réel du
    /// portail parent de cet élève.</summary>
    [RelayCommand]
    private void VoirPortailParent()
    {
        if (_eleve is null) return;
        ContextePortailEleve.Prochain = _eleve;
        NavigationDemandee?.Invoke(this, "eleves-portail-parent");
    }
```

(`ContextePortailEleve` vit dans `GenieSoft.Client.Services`, déjà `using` dans ce fichier — aucun nouvel `using` nécessaire.)

- [ ] **Step 5: Ajouter les 2 clés de navigation dans `MainViewModel`**

Dans `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs`, dans l'initialiseur de `_ecranParCleNav`, remplacer :

```csharp
            ["enseignants-tableau-de-bord"] = TrouverEcran("Tableau de bord enseignant"),
            ["classes-nouveau"] = TrouverEcran("Nouvelle classe"),
```

par :

```csharp
            ["enseignants-tableau-de-bord"] = TrouverEcran("Tableau de bord enseignant"),
            // Portails Élève/Parent (câblage sur données réelles,
            // 2026-09-24) : accès ADMIN uniquement depuis la Fiche Élève
            // (menu "…", VoirPortailEleveCommand/VoirPortailParentCommand) —
            // PAS un self-service élève/parent, toujours hors périmètre.
            // Réutilisent les entrées Ecrans "Portail élève"/"Portail
            // parent" déjà existantes (sélecteur de démonstration).
            ["eleves-portail-eleve"] = TrouverEcran("Portail élève"),
            ["eleves-portail-parent"] = TrouverEcran("Portail parent"),
            ["classes-nouveau"] = TrouverEcran("Nouvelle classe"),
```

- [ ] **Step 6: Corriger la résolution de `_contenuAbonne` pour les écrans sans `AppShell`**

`PortailEleveView`/`PortailParentView` ne sont PAS enveloppés d'`AppShell` (contrairement à `TableauDeBordEnseignantView`) — `Controls/PortalShell.cs` documente explicitement "pas d'événement de navigation" propre. Le bouton "Retour à la fiche" des Tasks 4/6 s'appuie sur `IDemandeNavigation`, exactement comme `ConnexionViewModel`/`ElevesFicheViewModel`, mais `OnEcranActuelChanged` ne cherche aujourd'hui `IDemandeNavigation` que dans `(value as AppShell)?.Content` — jamais sur `value` lui-même. Sans ce correctif, `RetourFicheCommand` (Tasks 4/6) resterait silencieusement sans effet dans l'application réelle (le `NavigationDemandee` du ViewModel ne serait jamais écouté).

Dans `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs`, remplacer :

```csharp
        _contenuAbonne = ((value as AppShell)?.Content as Control)?.DataContext as IDemandeNavigation;
```

par :

```csharp
        // Repli sur value lui-même (pas seulement AppShell.Content) : les
        // Portails Élève/Parent (Controls/PortalShell, PAS un AppShell) sont
        // posés directement comme EcranActuel (voir Ecrans, "Portail élève"/
        // "Portail parent") — leur DataContext (PortailEleveViewModel/
        // PortailParentViewModel) implémente IDemandeNavigation pour
        // RetourFicheCommand sans jamais passer par un AppShell.Content.
        _contenuAbonne = (((value as AppShell)?.Content as Control) ?? value as Control)?.DataContext as IDemandeNavigation;
```

- [ ] **Step 7: Lancer le test pour vérifier qu'il passe**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ElevesFicheViewModelPortailsTests"`
Expected: PASS (2 tests)

- [ ] **Step 8: Compiler pour vérifier l'absence de régression**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`
Expected: 0 erreur.

- [ ] **Step 9: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Services/ContextePortailEleve.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesFicheViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesFicheViewModelPortailsTests.cs
git commit -m "feat(client): commandes de navigation vers les Portails Élève/Parent depuis la Fiche Élève"
```

---

### Task 2: XAML — items de menu "Voir le portail élève"/"Voir le portail parent" sur la Fiche Élève

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Views/Eleves/ElevesFicheView.axaml`

**Interfaces:**
- Consomme : `VoirPortailEleveCommand`/`VoirPortailParentCommand` (Task 1).

- [ ] **Step 1: Mettre à jour le commentaire de tête du dropdown "…"**

Remplacer :

```xml
            <!-- "…" (:96-106, dropdown "fiche-menu") : Button.Flyout, même
                 patron que le menu utilisateur d'AppShell.axaml. Retravaillé
                 le 2026-09-21 (refonte Élèves validée) : "Générer la carte
                 scolaire"/"le certificat" naviguent réellement vers les
                 documents réels de cet élève ; "Voir l'emploi du temps"
                 ajouté (absent du prototype) et réutilise l'emploi du temps
                 réel de la classe de l'élève ; "Imprimer le relevé" et les 2
                 "Aperçu — portail" sont retirés (aucune capacité PDF/
                 impression ni portail self-service parent/élève n'existe
                 dans ce projet, voir le commentaire de tête du ViewModel) ;
                 "Désinscrire l'élève" rebaptisé "Désactiver l'élève" et
                 câblé sur le vrai changement de statut. -->
```

par :

```xml
            <!-- "…" (:96-106, dropdown "fiche-menu") : Button.Flyout, même
                 patron que le menu utilisateur d'AppShell.axaml. Retravaillé
                 le 2026-09-21 (refonte Élèves validée) : "Générer la carte
                 scolaire"/"le certificat" naviguent réellement vers les
                 documents réels de cet élève ; "Voir l'emploi du temps"
                 ajouté (absent du prototype) et réutilise l'emploi du temps
                 réel de la classe de l'élève ; "Imprimer le relevé" retiré
                 (aucune capacité PDF/impression réelle n'existe dans ce
                 projet, voir le commentaire de tête du ViewModel) ;
                 "Désinscrire l'élève" rebaptisé "Désactiver l'élève" et
                 câblé sur le vrai changement de statut. "Voir le portail
                 élève"/"Voir le portail parent" ajoutés le 2026-09-24
                 (câblage sur données réelles des Portails Élève/Parent,
                 accès ADMIN uniquement — pas le self-service élève/parent,
                 toujours hors périmètre, voir la spec 2026-09-24) : ouvrent
                 un aperçu réel de ces deux portails pour l'élève de cette
                 fiche, même patron ContexteX que "Générer la carte
                 scolaire"/"le certificat" ci-dessus. -->
```

- [ ] **Step 2: Ajouter les 2 items de menu**

Remplacer :

```xml
                    <Button Classes="dropdown-item" Command="{Binding VoirEmploiDuTempsCommand}">
                      <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
                        <controls:Icon Data="{DynamicResource IconLayers}" />
                        <TextBlock Text="Voir l'emploi du temps" />
                      </StackPanel>
                    </Button>
                    <Border Classes="dropdown-sep" />
```

par :

```xml
                    <Button Classes="dropdown-item" Command="{Binding VoirEmploiDuTempsCommand}">
                      <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
                        <controls:Icon Data="{DynamicResource IconLayers}" />
                        <TextBlock Text="Voir l'emploi du temps" />
                      </StackPanel>
                    </Button>
                    <Button Classes="dropdown-item" Command="{Binding VoirPortailEleveCommand}">
                      <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
                        <controls:Icon Data="{DynamicResource IconUserCircle}" />
                        <TextBlock Text="Voir le portail élève" />
                      </StackPanel>
                    </Button>
                    <Button Classes="dropdown-item" Command="{Binding VoirPortailParentCommand}">
                      <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
                        <controls:Icon Data="{DynamicResource IconUsers}" />
                        <TextBlock Text="Voir le portail parent" />
                      </StackPanel>
                    </Button>
                    <Border Classes="dropdown-sep" />
```

(`IconUserCircle`/`IconUsers` existent déjà dans `Resources/Icons.axaml`.)

- [ ] **Step 3: Compiler**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`
Expected: 0 erreur. Les bindings Avalonia ne sont pas compilés dans ce projet (`AvaloniaUseCompiledBindingsByDefault` absent) — une erreur de nom de commande ne ferait donc PAS échouer ce build, seulement le rendu à l'exécution ; la vraie vérification est le lancement réel (Task 8).

- [ ] **Step 4: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Views/Eleves/ElevesFicheView.axaml
git commit -m "feat(client): ajoute les items de menu Portails Élève/Parent sur la Fiche Élève"
```

---

### Task 3: `CalculsPortail` — logique de résolution partagée par les deux portails

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Portails/CalculsPortail.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/CalculsPortailTests.cs` (nouveau fichier)

**Interfaces:**
- Consomme : `InscriptionApiDto`, `ClasseApiDto`, `NoteApiDto`, `EvaluationApiDto`, `MatiereApiDto`, `PresenceApiDto`, `EcheancierApiDto`, `PaiementApiDto`, `EleveTuteurApiDto`, `TuteurApiDto` (tous existants dans `GenieSoft.Client.Services`), `NoteLigne`/`VersementLigne`/`EleveLigne` (existants dans `GenieSoft.Client.ViewModels.Eleves`).
- Produit : `CalculsPortail.ResoudreClasseAffichee(...)`, `CalculsPortail.ConstruireNotes(...)`, `CalculsPortail.CompterAbsencesEnAttente(...)`, `CalculsPortail.ConstruireVersements(...)`, `CalculsPortail.ResoudrePremierTuteurAffiche(...)`, `CalculsPortail.CreerEleveDemonstration()` — consommés par les Tasks 4 et 6. Classe **publique** (pas `internal`) : aucun `InternalsVisibleTo` n'existe entre `GenieSoft.Client` et `GenieSoft.Client.Tests` (vérifié, voir `ModalViewModelBase.Rattacher`) et ce module doit être testable directement, sans façade.

- [ ] **Step 1: Écrire les tests qui échouent**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/CalculsPortailTests.cs` :

```csharp
using System;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Portails;
using Xunit;

namespace GenieSoft.Client.Tests;

public class CalculsPortailTests
{
    private static readonly Guid EleveId = Guid.NewGuid();
    private static readonly Guid AutreEleveId = Guid.NewGuid();
    private static readonly Guid AnneeScolaireId = Guid.NewGuid();
    private static readonly Guid ClasseId = Guid.NewGuid();
    private static readonly Guid EvaluationId = Guid.NewGuid();
    private static readonly Guid MatiereId = Guid.NewGuid();
    private static readonly Guid EcheancierId = Guid.NewGuid();

    [Fact]
    public void ResoudreClasseAfficheeRenvoieLeNomDeLaClasseDeLaDerniereInscription()
    {
        var inscriptions = new[]
        {
            new InscriptionApiDto(Guid.NewGuid(), EleveId, AnneeScolaireId, ClasseId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
        };
        var classes = new[]
        {
            new ClasseApiDto(ClasseId, "3ème A", Guid.NewGuid(), null, AnneeScolaireId, 40, CycleApi.College, TypeEnseignementApi.General, "Salle 7"),
        };

        Assert.Equal("3ème A", CalculsPortail.ResoudreClasseAffichee(inscriptions, classes, EleveId));
    }

    [Fact]
    public void ResoudreClasseAfficheeRenvoieTiretSiAucuneInscription()
    {
        Assert.Equal("—", CalculsPortail.ResoudreClasseAffichee([], [], EleveId));
    }

    [Fact]
    public void ConstruireNotesJointNotesEvaluationEtMatiere()
    {
        var evaluations = new[]
        {
            new EvaluationApiDto(EvaluationId, Guid.NewGuid(), ClasseId, MatiereId, Guid.NewGuid(), Guid.NewGuid(), "Devoir 1", DateTime.Today, 20, 4, StatutEvaluationApi.Validee),
        };
        var matieres = new[] { new MatiereApiDto(MatiereId, "Mathématiques", null) };
        var notes = new[]
        {
            new NoteApiDto(Guid.NewGuid(), EvaluationId, EleveId, 14, false),
            // Note d'un autre élève — doit être filtrée.
            new NoteApiDto(Guid.NewGuid(), EvaluationId, AutreEleveId, 8, false),
        };

        var lignes = CalculsPortail.ConstruireNotes(notes, evaluations, matieres, EleveId);

        var ligne = Assert.Single(lignes);
        Assert.Equal("Mathématiques", ligne.Matiere);
        Assert.Equal("4", ligne.Coefficient);
        Assert.Equal("14", ligne.Note);
        Assert.Equal("", ligne.Appreciation);
    }

    [Fact]
    public void ConstruireNotesAfficheAbsentPourUneNoteMarqueeAbsente()
    {
        var evaluations = new[]
        {
            new EvaluationApiDto(EvaluationId, Guid.NewGuid(), ClasseId, MatiereId, Guid.NewGuid(), Guid.NewGuid(), "Devoir 1", DateTime.Today, 20, 4, StatutEvaluationApi.Validee),
        };
        var matieres = new[] { new MatiereApiDto(MatiereId, "Mathématiques", null) };
        var notes = new[] { new NoteApiDto(Guid.NewGuid(), EvaluationId, EleveId, null, true) };

        var lignes = CalculsPortail.ConstruireNotes(notes, evaluations, matieres, EleveId);

        Assert.Equal("Absent", Assert.Single(lignes).Note);
    }

    [Fact]
    public void ConstruireNotesIgnoreUneNoteDontLEvaluationEstIntrouvable()
    {
        var notes = new[] { new NoteApiDto(Guid.NewGuid(), Guid.NewGuid(), EleveId, 14, false) };

        Assert.Empty(CalculsPortail.ConstruireNotes(notes, [], [], EleveId));
    }

    [Fact]
    public void CompterAbsencesEnAttenteNeCompteQueCellesDeCetEleveEnAttente()
    {
        var presences = new[]
        {
            new PresenceApiDto(Guid.NewGuid(), EleveId, ClasseId, DateTime.Today, StatutPresenceApi.Absent, null, StatutJustificationApi.EnAttente, null),
            new PresenceApiDto(Guid.NewGuid(), EleveId, ClasseId, DateTime.Today, StatutPresenceApi.Absent, null, StatutJustificationApi.Justifiee, null),
            new PresenceApiDto(Guid.NewGuid(), AutreEleveId, ClasseId, DateTime.Today, StatutPresenceApi.Absent, null, StatutJustificationApi.EnAttente, null),
        };

        Assert.Equal(1, CalculsPortail.CompterAbsencesEnAttente(presences, EleveId));
    }

    [Fact]
    public void ConstruireVersementsMarqueRegleQuandLeSoldeEstNul()
    {
        var echeanciers = new[]
        {
            new EcheancierApiDto(EcheancierId, EleveId, Guid.NewGuid(), Guid.NewGuid(), 60_000m, new DateTime(2026, 8, 20), 60_000m, 0m, StatutEcheancierApi.Solde),
        };
        var paiements = new[]
        {
            new PaiementApiDto(Guid.NewGuid(), EleveId, EcheancierId, 60_000m, new DateTime(2026, 8, 20), Guid.NewGuid(), null, Guid.NewGuid(), null),
        };

        var ligne = Assert.Single(CalculsPortail.ConstruireVersements(echeanciers, paiements, EleveId));

        Assert.Equal("Versement 1 sur 1", ligne.Versement);
        Assert.Equal("60 000 FCFA", ligne.Montant);
        Assert.Equal("Réglé le 20 août 2026", ligne.StatutTexte);
        Assert.True(ligne.AvecRecu);
        Assert.False(ligne.AVenir);
        Assert.Null(ligne.Echeance);
    }

    [Fact]
    public void ConstruireVersementsMarqueAVenirQuandLeSoldeEstPositif()
    {
        var echeanciers = new[]
        {
            new EcheancierApiDto(EcheancierId, EleveId, Guid.NewGuid(), Guid.NewGuid(), 60_000m, new DateTime(2026, 12, 15), 0m, 60_000m, StatutEcheancierApi.Actif),
        };

        var ligne = Assert.Single(CalculsPortail.ConstruireVersements(echeanciers, [], EleveId));

        Assert.Equal("", ligne.StatutTexte);
        Assert.False(ligne.AvecRecu);
        Assert.True(ligne.AVenir);
        Assert.Equal("échéance 15 déc. 2026", ligne.Echeance);
    }

    [Fact]
    public void ConstruireVersementsNumeroteParOrdreDEcheanceCroissante()
    {
        var echeancier2Id = Guid.NewGuid();
        var echeanciers = new[]
        {
            new EcheancierApiDto(echeancier2Id, EleveId, Guid.NewGuid(), Guid.NewGuid(), 60_000m, new DateTime(2026, 12, 15), 0m, 60_000m, StatutEcheancierApi.Actif),
            new EcheancierApiDto(EcheancierId, EleveId, Guid.NewGuid(), Guid.NewGuid(), 60_000m, new DateTime(2026, 8, 20), 60_000m, 0m, StatutEcheancierApi.Solde),
        };

        var lignes = CalculsPortail.ConstruireVersements(echeanciers, [], EleveId);

        Assert.Equal(2, lignes.Count);
        Assert.Equal("Versement 1 sur 2", lignes[0].Versement);
        Assert.Equal("Versement 2 sur 2", lignes[1].Versement);
    }

    [Fact]
    public void ResoudrePremierTuteurAfficheRenvoieLePremierTuteurLie()
    {
        var tuteurId = Guid.NewGuid();
        var liens = new[] { new EleveTuteurApiDto(Guid.NewGuid(), EleveId, tuteurId, true, 1) };
        var tuteurs = new[] { new TuteurApiDto(tuteurId, "Ibrahim", "Souleymane", "Père", "90000000", null, true) };

        Assert.Equal("Tuteur : Ibrahim Souleymane", CalculsPortail.ResoudrePremierTuteurAffiche(liens, tuteurs, EleveId));
    }

    [Fact]
    public void ResoudrePremierTuteurAfficheRenvoieTiretSansLienTuteur()
    {
        Assert.Equal("—", CalculsPortail.ResoudrePremierTuteurAffiche([], [], EleveId));
    }

    [Fact]
    public void CreerEleveDemonstrationRenvoieAminataSouleymane()
    {
        var eleve = CalculsPortail.CreerEleveDemonstration();

        Assert.Equal("Aminata Souleymane", eleve.Nom);
        Assert.Equal("NE-LSA-2026-0107", eleve.Matricule);
        Assert.True(eleve.Actif);
    }
}
```

- [ ] **Step 2: Lancer les tests pour vérifier qu'ils échouent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~CalculsPortailTests"`
Expected: FAIL (compilation) — `CalculsPortail` n'existe pas encore.

- [ ] **Step 3: Créer `CalculsPortail.cs`**

```csharp
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.ViewModels.Portails;

/// <summary>Calculs partagés entre PortailEleveViewModel et
/// PortailParentViewModel (câblage sur données réelles, 2026-09-24) : les
/// deux écrans montrent le même élève (identité/classe/notes/alerte
/// présences), le Portail Parent ajoutant seulement Versements et
/// l'identité du tuteur — factorisé ici pour éviter de dupliquer deux fois
/// la même jointure Notes/Évaluations/Matières et le même calcul d'alerte
/// présences. Public : aucun <c>InternalsVisibleTo</c> n'existe entre ce
/// projet et GenieSoft.Client.Tests (vérifié, voir
/// ModalViewModelBase.Rattacher), et ce module doit être testable
/// directement.</summary>
public static class CalculsPortail
{
    /// <summary>Nom de la classe de l'inscription la plus récente de
    /// l'élève — même logique qu'ElevesFicheViewModel.ChargerAsync. "—" si
    /// l'élève n'a aucune inscription trouvée.</summary>
    public static string ResoudreClasseAffichee(
        IReadOnlyList<InscriptionApiDto> inscriptions, IReadOnlyList<ClasseApiDto> classes, Guid eleveId)
    {
        var inscription = inscriptions.LastOrDefault(i => i.EleveId == eleveId);
        if (inscription is null) return "—";
        return classes.FirstOrDefault(c => c.Id == inscription.ClasseId)?.Nom ?? "—";
    }

    /// <summary>Les notes de l'élève, jointes à leur évaluation (matière via
    /// IMatiereRepository, coefficient depuis l'évaluation). Appreciation
    /// toujours vide : NoteApiDto ne porte aucun champ appréciation
    /// (décision actée, pas de texte inventé) — la colonne est retirée des
    /// deux gabarits XAML (Tasks 5/7), le paramètre du record reste pour ne
    /// pas dupliquer NoteLigne. Une note dont l'évaluation est introuvable
    /// (orpheline) est filtrée plutôt qu'affichée avec des trous.</summary>
    public static List<NoteLigne> ConstruireNotes(
        IReadOnlyList<NoteApiDto> notes, IReadOnlyList<EvaluationApiDto> evaluations,
        IReadOnlyList<MatiereApiDto> matieres, Guid eleveId)
    {
        var evaluationsParId = evaluations.ToDictionary(e => e.Id);
        var nomsMatieres = matieres.ToDictionary(m => m.Id, m => m.Nom);
        var resultat = new List<NoteLigne>();

        foreach (var note in notes.Where(n => n.EleveId == eleveId))
        {
            if (!evaluationsParId.TryGetValue(note.EvaluationId, out var evaluation)) continue;

            var matiere = nomsMatieres.GetValueOrDefault(evaluation.MatiereId, "—");
            var coefficient = evaluation.Coefficient?.ToString("0.##", CultureInfo.InvariantCulture) ?? "—";
            var noteAffichee = note.Absent ? "Absent" : note.Valeur?.ToString("0.##", CultureInfo.InvariantCulture) ?? "—";
            resultat.Add(new NoteLigne(matiere, coefficient, noteAffichee, ""));
        }

        return resultat;
    }

    /// <summary>Nombre d'absences/retards de l'élève en attente de
    /// justification — alimente le panneau "Alertes" des deux portails
    /// (bonus réel de la spec, remplace le texte figé "Aucune alerte
    /// active.").</summary>
    public static int CompterAbsencesEnAttente(IReadOnlyList<PresenceApiDto> presences, Guid eleveId) =>
        presences.Count(p => p.EleveId == eleveId && p.JustificationStatut == StatutJustificationApi.EnAttente);

    /// <summary>Un VersementLigne par échéancier de l'élève (Portail Parent
    /// seulement) — réglé (Solde &lt;= 0, avec la date et le reçu du DERNIER
    /// paiement rattaché à cet échéancier) ou à venir (Solde &gt; 0,
    /// échéance affichée si connue). Ordonnés par échéance croissante (nulls
    /// en dernier) pour un numérotage "Versement N sur M" stable.</summary>
    public static List<VersementLigne> ConstruireVersements(
        IReadOnlyList<EcheancierApiDto> echeanciers, IReadOnlyList<PaiementApiDto> paiements, Guid eleveId)
    {
        var echeanciersEleve = echeanciers
            .Where(e => e.EleveId == eleveId)
            .OrderBy(e => e.Echeance ?? DateTime.MaxValue)
            .ToList();

        var resultat = new List<VersementLigne>();
        for (var i = 0; i < echeanciersEleve.Count; i++)
        {
            var echeancier = echeanciersEleve[i];
            var libelle = $"Versement {i + 1} sur {echeanciersEleve.Count}";
            var montant = $"{FormaterFcfa(echeancier.MontantTotal)} FCFA";

            if (echeancier.Solde <= 0)
            {
                var dernierPaiement = paiements
                    .Where(p => p.EcheancierId == echeancier.Id)
                    .OrderByDescending(p => p.DatePaiement)
                    .FirstOrDefault();
                var statutTexte = dernierPaiement is not null
                    ? $"Réglé le {dernierPaiement.DatePaiement.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("fr-FR"))}"
                    : "Réglé";
                resultat.Add(new VersementLigne(libelle, montant, statutTexte, AvecRecu: dernierPaiement?.RecuId is not null, AVenir: false, Echeance: null));
            }
            else
            {
                var echeance = echeancier.Echeance is { } date
                    ? $"échéance {date.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("fr-FR"))}"
                    : null;
                resultat.Add(new VersementLigne(libelle, montant, "", AvecRecu: false, AVenir: true, Echeance: echeance));
            }
        }

        return resultat;
    }

    /// <summary>Le premier tuteur lié à l'élève (par ordre de la liste
    /// renvoyée par le repository) — décision de portée actée : un élève
    /// avec plusieurs tuteurs n'affiche que le premier en V1 (voir la spec
    /// 2026-09-24, section "Hors périmètre"). "—" si aucun lien/tuteur
    /// résolu.</summary>
    public static string ResoudrePremierTuteurAffiche(
        IReadOnlyList<EleveTuteurApiDto> liens, IReadOnlyList<TuteurApiDto> tuteurs, Guid eleveId)
    {
        var lien = liens.FirstOrDefault(l => l.EleveId == eleveId);
        if (lien is null) return "—";
        var tuteur = tuteurs.FirstOrDefault(t => t.Id == lien.TuteurId);
        return tuteur is null ? "—" : $"Tuteur : {tuteur.Prenom} {tuteur.Nom}";
    }

    /// <summary>Élève de démonstration utilisé en repli quand
    /// ContextePortailEleve.Prochain est absent — "Aminata Souleymane", même
    /// élève que le repli d'ElevesFicheViewModel/TableauDeBordEnseignantViewModel.
    /// Un vrai EleveLigne (pas un tuple) : la Fiche Élève reçue en retour
    /// (RetourFicheCommand, Tasks 4/6) doit rester un objet cohérent, même
    /// sans contexte réel au départ.</summary>
    public static EleveLigne CreerEleveDemonstration() =>
        new(Guid.NewGuid(), "Aminata", "Souleymane", "NE-LSA-2026-0107", true);

    /// <summary>Espace normal (U+0020) comme séparateur de milliers, pas
    /// l'espace insécable de la culture fr-FR de .NET — même convention que
    /// PaiementLigne/FinancesViewModel/RecuViewModel.</summary>
    private static string FormaterFcfa(decimal montant) => montant.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");
}
```

- [ ] **Step 4: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~CalculsPortailTests"`
Expected: PASS (12 tests)

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Portails/CalculsPortail.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/CalculsPortailTests.cs
git commit -m "feat(client): CalculsPortail — logique partagée des Portails Élève/Parent"
```

---

### Task 4: `PortailEleveViewModel` — identité, classe, notes et alerte présences réels

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Portails/PortailEleveViewModel.cs` (réécriture complète — 100 % démonstratif aujourd'hui)
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/PortailEleveViewModelTests.cs` (nouveau fichier)

**Interfaces:**
- Consomme : `ContextePortailEleve.Prochain` (Task 1), `CalculsPortail.*` (Task 3), `IInscriptionRepository.ObtenirInscriptionsAsync`, `IClasseRepository.ObtenirClassesAsync`, `INoteRepository.ObtenirNotesAsync`, `IEvaluationRepository.ObtenirEvaluationsAsync`, `IMatiereRepository.ObtenirMatieresAsync`, `IPresenceRepository.ObtenirPresencesAsync`.
- Produit : `NomAffiche`/`InitialesAffichees` (`string`), `EstChargement`/`ClasseAffichee`/`AbsencesEnAttenteCount` (`[ObservableProperty]`), `AlertePresencesTexte`/`AAlertePresences` (calculées), `Notes` (`ObservableCollection<NoteLigne>`), `RetourFicheCommand` (`IRelayCommand`), événement `NavigationDemandee` (`IDemandeNavigation`) — tous consommés par la Task 5 (XAML) et réutilisés à l'identique par la Task 6 (Portail Parent).

- [ ] **Step 1: Écrire les tests qui échouent**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/PortailEleveViewModelTests.cs` :

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.ViewModels.Portails;
using Xunit;

namespace GenieSoft.Client.Tests;

public class PortailEleveViewModelTests
{
    private static readonly Guid EleveId = Guid.NewGuid();
    private static readonly Guid AnneeScolaireId = Guid.NewGuid();
    private static readonly Guid ClasseId = Guid.NewGuid();
    private static readonly Guid EvaluationId = Guid.NewGuid();
    private static readonly Guid MatiereId = Guid.NewGuid();

    private sealed class FaussesInscriptions(IReadOnlyList<InscriptionApiDto> valeurs) : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesClasses(IReadOnlyList<ClasseApiDto> valeurs) : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesNotes(IReadOnlyList<NoteApiDto> valeurs) : INoteRepository
    {
        public Task<IReadOnlyList<NoteApiDto>> ObtenirNotesAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerNoteAsync(CreerNoteApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierNoteAsync(Guid id, ModifierNoteApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task EnregistrerNotesLotAsync(IReadOnlyList<NoteLotItemApiRequest> notes, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesEvaluations(IReadOnlyList<EvaluationApiDto> valeurs) : IEvaluationRepository
    {
        public Task<IReadOnlyList<EvaluationApiDto>> ObtenirEvaluationsAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerEvaluationAsync(CreerEvaluationApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierEvaluationAsync(Guid evaluationId, ModifierEvaluationApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task SoumettreEvaluationAsync(Guid evaluationId, CancellationToken ct) => throw new NotImplementedException();
        public Task ValiderEvaluationAsync(Guid evaluationId, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesMatieres(IReadOnlyList<MatiereApiDto> valeurs) : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesPresences(IReadOnlyList<PresenceApiDto> valeurs) : IPresenceRepository
    {
        public Task<IReadOnlyList<PresenceApiDto>> ObtenirPresencesAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerPresenceAsync(CreerPresenceApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierPresenceAsync(Guid id, ModifierPresenceApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task JustifierAsync(Guid id, JustifierPresenceApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private static PortailEleveViewModel CreerViewModel(
        EleveLigne eleve,
        IReadOnlyList<InscriptionApiDto>? inscriptions = null, IReadOnlyList<ClasseApiDto>? classes = null,
        IReadOnlyList<NoteApiDto>? notes = null, IReadOnlyList<EvaluationApiDto>? evaluations = null,
        IReadOnlyList<MatiereApiDto>? matieres = null, IReadOnlyList<PresenceApiDto>? presences = null)
    {
        ContextePortailEleve.Prochain = eleve;
        return new PortailEleveViewModel(
            new FaussesInscriptions(inscriptions ?? []), new FaussesClasses(classes ?? []),
            new FaussesNotes(notes ?? []), new FaussesEvaluations(evaluations ?? []),
            new FaussesMatieres(matieres ?? []), new FaussesPresences(presences ?? []));
    }

    private static async Task AttendreChargementAsync(PortailEleveViewModel vm)
    {
        for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);
    }

    [Fact]
    public async Task ConsommeLeContexteEtChargeClasseNotesEtAlertePresences()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var eleveOrigine = new EleveLigne(EleveId, "Aminata", "Souleymane", "NE-LSA-2026-0107", true);
            var inscriptions = new[] { new InscriptionApiDto(Guid.NewGuid(), EleveId, AnneeScolaireId, ClasseId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive) };
            var classes = new[] { new ClasseApiDto(ClasseId, "3ème A", Guid.NewGuid(), null, AnneeScolaireId, 40, CycleApi.College, TypeEnseignementApi.General, "Salle 7") };
            var evaluations = new[] { new EvaluationApiDto(EvaluationId, Guid.NewGuid(), ClasseId, MatiereId, Guid.NewGuid(), Guid.NewGuid(), "Devoir 1", DateTime.Today, 20, 4, StatutEvaluationApi.Validee) };
            var matieres = new[] { new MatiereApiDto(MatiereId, "Mathématiques", null) };
            var notes = new[] { new NoteApiDto(Guid.NewGuid(), EvaluationId, EleveId, 14, false) };
            var presences = new[]
            {
                new PresenceApiDto(Guid.NewGuid(), EleveId, ClasseId, DateTime.Today, StatutPresenceApi.Absent, null, StatutJustificationApi.EnAttente, null),
            };

            var vm = CreerViewModel(eleveOrigine, inscriptions, classes, notes, evaluations, matieres, presences);
            await AttendreChargementAsync(vm);

            Assert.Null(ContextePortailEleve.Prochain);
            Assert.Equal("Aminata Souleymane", vm.NomAffiche);
            Assert.Equal("3ème A", vm.ClasseAffichee);
            var ligne = Assert.Single(vm.Notes);
            Assert.Equal("Mathématiques", ligne.Matiere);
            Assert.Equal(1, vm.AbsencesEnAttenteCount);
            Assert.Equal("1 absence en attente de justification", vm.AlertePresencesTexte);
            Assert.True(vm.AAlertePresences);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContextePortailEleve.Prochain = null;
        }
    }

    [Fact]
    public async Task RetombeSurLEleveDeDemonstrationSiAucunContexte()
    {
        ContextePortailEleve.Prochain = null;

        var vm = new PortailEleveViewModel(
            new FaussesInscriptions([]), new FaussesClasses([]), new FaussesNotes([]),
            new FaussesEvaluations([]), new FaussesMatieres([]), new FaussesPresences([]));
        await AttendreChargementAsync(vm);

        Assert.Equal("Aminata Souleymane", vm.NomAffiche);
        Assert.Equal("—", vm.ClasseAffichee);
        Assert.Empty(vm.Notes);
        Assert.Equal(0, vm.AbsencesEnAttenteCount);
        Assert.False(vm.AAlertePresences);
    }

    [Fact]
    public async Task RetourFichePoseLObjetEleveLigneOrigineSansLeReconstruireEtDemandeLaNavigation()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var eleveOrigine = new EleveLigne(EleveId, "Aminata", "Souleymane", "NE-LSA-2026-0107", true);
            var vm = CreerViewModel(eleveOrigine);
            await AttendreChargementAsync(vm);
            string? ecranDemande = null;
            vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            vm.RetourFicheCommand.Execute(null);

            // Même référence transmise, jamais reconstruite (leçon C2) :
            // preuve que Prenom/DateNaissance/Sexe/Actif ne sont pas perdus.
            Assert.Same(eleveOrigine, ContexteFicheEleve.Prochain);
            Assert.Equal("eleves-fiche", ecranDemande);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteFicheEleve.Prochain = null;
            ContextePortailEleve.Prochain = null;
        }
    }
}
```

- [ ] **Step 2: Lancer les tests pour vérifier qu'ils échouent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~PortailEleveViewModelTests"`
Expected: FAIL (compilation) — le constructeur à 6 paramètres/`RetourFicheCommand`/`AbsencesEnAttenteCount` n'existent pas encore (le fichier actuel n'a ni constructeur ni propriétés dynamiques).

- [ ] **Step 3: Réécrire `PortailEleveViewModel.cs`**

Remplacer tout le contenu de `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Portails/PortailEleveViewModel.cs` par :

```csharp
using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.ViewModels.Portails;

/// <summary>
/// Alimente PortailEleveView : aperçu ADMIN réel (pas un self-service élève,
/// hors périmètre — voir docs/superpowers/specs/2026-09-24-portails-eleve-
/// parent-design.md) du portail élève, atteint depuis
/// ElevesFicheViewModel.VoirPortailEleveCommand.
///
/// Câblée le 2026-09-24 (câblage sur données réelles) : identité/classe,
/// relevé de notes et alerte présences viennent désormais de
/// ContextePortailEleve.Prochain et des repositories réels *Local
/// (hors-ligne-first, comme le reste des repositories Élèves/Classes/Notes/
/// Présences déjà livrés) ; à défaut de contexte, repli sur l'élève de
/// démonstration Aminata Souleymane (même élève que ElevesFicheViewModel,
/// voir CalculsPortail.CreerEleveDemonstration). Emploi du temps du jour,
/// stat-grid (Moyenne/Assiduité/Cours aujourd'hui), raccourcis et eyebrow
/// établissement restent des littéraux XAML (décision de portée actée, voir
/// la spec).
/// </summary>
public sealed partial class PortailEleveViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IClasseRepository _serviceClasses;
    private readonly INoteRepository _serviceNotes;
    private readonly IEvaluationRepository _serviceEvaluations;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IPresenceRepository _servicePresences;
    private readonly EleveLigne _eleve;
    private readonly bool _aContexteReel;

    public string NomAffiche => _eleve.Nom;
    public string InitialesAffichees => _eleve.Initiales;

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    public partial string ClasseAffichee { get; set; } = "—";

    [ObservableProperty]
    public partial int AbsencesEnAttenteCount { get; set; }

    /// <summary>Texte du panneau "Alertes" quand AAlertePresences est vrai
    /// (bonus réel de la spec, remplace le texte figé "Aucune alerte
    /// active.").</summary>
    public string AlertePresencesTexte => AbsencesEnAttenteCount == 1
        ? "1 absence en attente de justification"
        : $"{AbsencesEnAttenteCount} absences en attente de justification";

    public bool AAlertePresences => AbsencesEnAttenteCount > 0;

    partial void OnAbsencesEnAttenteCountChanged(int value)
    {
        OnPropertyChanged(nameof(AlertePresencesTexte));
        OnPropertyChanged(nameof(AAlertePresences));
    }

    public ObservableCollection<NoteLigne> Notes { get; } = [];

    public PortailEleveViewModel()
        : this(new ServiceInscriptionsLocal(), new ServiceClassesLocal(), new ServiceNotesLocal(),
               new ServiceEvaluationsLocal(), new ServiceMatieresLocal(), new ServicePresencesLocal())
    {
    }

    public PortailEleveViewModel(
        IInscriptionRepository serviceInscriptions,
        IClasseRepository serviceClasses,
        INoteRepository serviceNotes,
        IEvaluationRepository serviceEvaluations,
        IMatiereRepository serviceMatieres,
        IPresenceRepository servicePresences)
    {
        _serviceInscriptions = serviceInscriptions;
        _serviceClasses = serviceClasses;
        _serviceNotes = serviceNotes;
        _serviceEvaluations = serviceEvaluations;
        _serviceMatieres = serviceMatieres;
        _servicePresences = servicePresences;

        var contexte = ContextePortailEleve.Prochain;
        ContextePortailEleve.Prochain = null;
        _aContexteReel = contexte is not null;
        _eleve = contexte ?? CalculsPortail.CreerEleveDemonstration();

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;

        if (!_aContexteReel || !SessionUtilisateur.EstConnecte)
        {
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheNotes = _serviceNotes.ObtenirNotesAsync(ct);
            var tacheEvaluations = _serviceEvaluations.ObtenirEvaluationsAsync(ct);
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            var tachePresences = _servicePresences.ObtenirPresencesAsync(ct);
            await Task.WhenAll(tacheInscriptions, tacheClasses, tacheNotes, tacheEvaluations, tacheMatieres, tachePresences);

            ClasseAffichee = CalculsPortail.ResoudreClasseAffichee(tacheInscriptions.Result, tacheClasses.Result, _eleve.Id);

            Notes.Clear();
            foreach (var ligne in CalculsPortail.ConstruireNotes(tacheNotes.Result, tacheEvaluations.Result, tacheMatieres.Result, _eleve.Id))
                Notes.Add(ligne);

            AbsencesEnAttenteCount = CalculsPortail.CompterAbsencesEnAttente(tachePresences.Result, _eleve.Id);
        }
        catch (AppelApiEchoueException)
        {
            // Les listes détaillées restent vides plutôt que de bloquer
            // l'affichage du reste du portail — même tolérance qu'ElevesFicheViewModel.
        }
        finally
        {
            EstChargement = false;
        }
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>"Retour à la fiche" : transmet l'objet EleveLigne reçu TEL
    /// QUEL (jamais reconstruit — leçon retenue du défaut C2 de la revue
    /// finale du Tableau de bord Enseignant, voir la spec).</summary>
    [RelayCommand]
    private void RetourFiche()
    {
        ContexteFicheEleve.Prochain = _eleve;
        NavigationDemandee?.Invoke(this, "eleves-fiche");
    }
}
```

- [ ] **Step 4: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~PortailEleveViewModelTests"`
Expected: PASS (3 tests)

- [ ] **Step 5: Compiler pour vérifier l'absence de régression**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`
Expected: 0 erreur. `PortailEleveView.axaml` instancie `<vm:PortailEleveViewModel />` (constructeur parameterless) — reste compilable même avant la Task 5.

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Portails/PortailEleveViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/PortailEleveViewModelTests.cs
git commit -m "feat(client): PortailEleveViewModel charge identité, classe, notes et alerte présences réels"
```

---

### Task 5: XAML — câble `PortailEleveView` sur les données réelles

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Views/Portails/PortailEleveView.axaml`

**Interfaces:**
- Consomme : `NomAffiche`, `InitialesAffichees`, `ClasseAffichee`, `AAlertePresences`, `AlertePresencesTexte`, `Notes`, `RetourFicheCommand` (Task 4).

- [ ] **Step 1: Ajouter le bouton "Retour à la fiche" et câbler l'identité**

Remplacer :

```xml
        <!-- .portal-identity (:25-31) : identique à PortailParentView. -->
        <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space3}">
          <Border Classes="avatar avatar-lg">
            <TextBlock Text="AS" />
          </Border>
          <StackPanel Spacing="0" VerticalAlignment="Center">
            <TextBlock Classes="page-title" Text="Aminata Souleymane" />
            <TextBlock Classes="small" Text="3ème A · Complexe Scolaire Le Sahel" />
          </StackPanel>
        </StackPanel>
```

par :

```xml
        <!-- "Retour à la fiche" (nouveau, câblage sur données réelles
             2026-09-24) : seul point de sortie de ce portail vers la Fiche
             Élève admin — transmet l'objet EleveLigne REÇU tel quel via
             ContexteFicheEleve.Prochain (RetourFicheCommand), jamais
             reconstruit (leçon C2 de la revue finale du Tableau de bord
             Enseignant). -->
        <Button Classes="ghost sm" Command="{Binding RetourFicheCommand}" HorizontalAlignment="Left">
          <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
            <controls:Icon Data="{DynamicResource IconArrowLeft}" Size="{DynamicResource IconSm}" />
            <TextBlock Text="Retour à la fiche" />
          </StackPanel>
        </Button>

        <!-- .portal-identity (:25-31) : Nom/Initiales viennent désormais de
             ContextePortailEleve.Prochain (câblage sur données réelles
             2026-09-24) ; établissement reste un littéral (hors périmètre,
             voir la spec), Classe résolue via IInscriptionRepository/
             IClasseRepository (ClasseAffichee). -->
        <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space3}">
          <Border Classes="avatar avatar-lg">
            <TextBlock Text="{Binding InitialesAffichees}" />
          </Border>
          <StackPanel Spacing="0" VerticalAlignment="Center">
            <TextBlock Classes="page-title" Text="{Binding NomAffiche}" />
            <TextBlock Classes="small">
              <Run Text="{Binding ClasseAffichee}" />
              <Run Text=" · Complexe Scolaire Le Sahel" />
            </TextBlock>
          </StackPanel>
        </StackPanel>
```

- [ ] **Step 2: Câbler le panneau "Alertes" sur le vrai compteur de présences**

Remplacer :

```xml
              <!-- "Alertes" (:70-76) : texte légèrement différent du portail
                   parent ("Aucune alerte active." — sans "pour Aminata",
                   :74). -->
              <Border Classes="card card-pad">
                <StackPanel>
                  <TextBlock Classes="card-title" Text="Alertes" />
                  <controls:EmptyState Icon="{DynamicResource IconCheck}"
                                        Text="Aucune alerte active.">
                    <controls:EmptyState.Padding>
                      <Binding RelativeSource="{RelativeSource Self}"
                               Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}"
                               ConverterParameter="Space4,Space6" />
                    </controls:EmptyState.Padding>
                  </controls:EmptyState>
                </StackPanel>
              </Border>
```

par :

```xml
              <!-- "Alertes" (:70-76) : câblée sur le vrai compteur de
                   présences en attente de justification (câblage sur
                   données réelles 2026-09-24, bonus réel de la spec) —
                   EmptyState "Aucune alerte active." quand AAlertePresences
                   est faux, sinon un attention-item is-danger (même idiome
                   que TableauDeBordView.axaml). -->
              <Border Classes="card card-pad">
                <StackPanel>
                  <TextBlock Classes="card-title" Text="Alertes" />
                  <controls:EmptyState IsVisible="{Binding !AAlertePresences}"
                                        Icon="{DynamicResource IconCheck}"
                                        Text="Aucune alerte active.">
                    <controls:EmptyState.Padding>
                      <Binding RelativeSource="{RelativeSource Self}"
                               Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}"
                               ConverterParameter="Space4,Space6" />
                    </controls:EmptyState.Padding>
                  </controls:EmptyState>
                  <Grid IsVisible="{Binding AAlertePresences}" ColumnDefinitions="Auto,*" ColumnSpacing="{DynamicResource Space3}">
                    <Border Grid.Column="0" VerticalAlignment="Top"
                            Width="{DynamicResource AvatarSm}" Height="{DynamicResource AvatarSm}"
                            CornerRadius="{DynamicResource RadiusPill}"
                            Background="{DynamicResource DangerTintBrush}">
                      <controls:Icon Data="{DynamicResource IconAlertTriangle}" Size="{DynamicResource IconSm}"
                                      Foreground="{DynamicResource DangerBrush}" />
                    </Border>
                    <TextBlock Grid.Column="1" Classes="body" Text="{Binding AlertePresencesTexte}" VerticalAlignment="Center" />
                  </Grid>
                </StackPanel>
              </Border>
```

- [ ] **Step 3: Retirer la colonne "Appréciation" du tableau Notes (en-tête)**

Remplacer :

```xml
                      <Grid ColumnDefinitions="3*,1*,1*,3*">
                        <TextBlock Grid.Column="0" Text="Matière" FontSize="{DynamicResource TextSm}" FontWeight="{DynamicResource WeightMedium}" Foreground="{DynamicResource InkMutedBrush}">
                          <TextBlock.Padding>
                            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                          </TextBlock.Padding>
                        </TextBlock>
                        <TextBlock Grid.Column="1" Text="Coef." HorizontalAlignment="Right" FontSize="{DynamicResource TextSm}" FontWeight="{DynamicResource WeightMedium}" Foreground="{DynamicResource InkMutedBrush}">
                          <TextBlock.Padding>
                            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                          </TextBlock.Padding>
                        </TextBlock>
                        <TextBlock Grid.Column="2" Text="Note /20" HorizontalAlignment="Right" FontSize="{DynamicResource TextSm}" FontWeight="{DynamicResource WeightMedium}" Foreground="{DynamicResource InkMutedBrush}">
                          <TextBlock.Padding>
                            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                          </TextBlock.Padding>
                        </TextBlock>
                        <TextBlock Grid.Column="3" Text="Appréciation" FontSize="{DynamicResource TextSm}" FontWeight="{DynamicResource WeightMedium}" Foreground="{DynamicResource InkMutedBrush}">
                          <TextBlock.Padding>
                            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                          </TextBlock.Padding>
                        </TextBlock>
                      </Grid>
```

par :

```xml
                      <Grid ColumnDefinitions="3*,1*,1*">
                        <TextBlock Grid.Column="0" Text="Matière" FontSize="{DynamicResource TextSm}" FontWeight="{DynamicResource WeightMedium}" Foreground="{DynamicResource InkMutedBrush}">
                          <TextBlock.Padding>
                            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                          </TextBlock.Padding>
                        </TextBlock>
                        <TextBlock Grid.Column="1" Text="Coef." HorizontalAlignment="Right" FontSize="{DynamicResource TextSm}" FontWeight="{DynamicResource WeightMedium}" Foreground="{DynamicResource InkMutedBrush}">
                          <TextBlock.Padding>
                            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                          </TextBlock.Padding>
                        </TextBlock>
                        <TextBlock Grid.Column="2" Text="Note /20" HorizontalAlignment="Right" FontSize="{DynamicResource TextSm}" FontWeight="{DynamicResource WeightMedium}" Foreground="{DynamicResource InkMutedBrush}">
                          <TextBlock.Padding>
                            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                          </TextBlock.Padding>
                        </TextBlock>
                      </Grid>
```

- [ ] **Step 4: Retirer la colonne "Appréciation" du tableau Notes (DataTemplate)**

Remplacer :

```xml
                        <DataTemplate DataType="ve:NoteLigne">
                          <Border BorderBrush="{DynamicResource LineBrush}" BorderThickness="0,0,0,1">
                            <Grid ColumnDefinitions="3*,1*,1*,3*">
                              <TextBlock Grid.Column="0" Text="{Binding Matiere}" VerticalAlignment="Center">
                                <TextBlock.Padding>
                                  <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                                </TextBlock.Padding>
                              </TextBlock>
                              <TextBlock Grid.Column="1" Text="{Binding Coefficient}" HorizontalAlignment="Right" VerticalAlignment="Center">
                                <TextBlock.Padding>
                                  <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                                </TextBlock.Padding>
                              </TextBlock>
                              <TextBlock Grid.Column="2" Text="{Binding Note}" HorizontalAlignment="Right" VerticalAlignment="Center">
                                <TextBlock.Padding>
                                  <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                                </TextBlock.Padding>
                              </TextBlock>
                              <TextBlock Grid.Column="3" Text="{Binding Appreciation}" VerticalAlignment="Center">
                                <TextBlock.Padding>
                                  <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                                </TextBlock.Padding>
                              </TextBlock>
                            </Grid>
                          </Border>
                        </DataTemplate>
```

par :

```xml
                        <DataTemplate DataType="ve:NoteLigne">
                          <Border BorderBrush="{DynamicResource LineBrush}" BorderThickness="0,0,0,1">
                            <Grid ColumnDefinitions="3*,1*,1*">
                              <TextBlock Grid.Column="0" Text="{Binding Matiere}" VerticalAlignment="Center">
                                <TextBlock.Padding>
                                  <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                                </TextBlock.Padding>
                              </TextBlock>
                              <TextBlock Grid.Column="1" Text="{Binding Coefficient}" HorizontalAlignment="Right" VerticalAlignment="Center">
                                <TextBlock.Padding>
                                  <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                                </TextBlock.Padding>
                              </TextBlock>
                              <TextBlock Grid.Column="2" Text="{Binding Note}" HorizontalAlignment="Right" VerticalAlignment="Center">
                                <TextBlock.Padding>
                                  <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                                </TextBlock.Padding>
                              </TextBlock>
                            </Grid>
                          </Border>
                        </DataTemplate>
```

(`ItemsControl ItemsSource="{Binding Notes}"` reste inchangé — `ObservableCollection<NoteLigne>` se lie exactement comme l'ancien `IReadOnlyList<NoteLigne>`.)

- [ ] **Step 5: Compiler**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`
Expected: 0 erreur.

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Views/Portails/PortailEleveView.axaml
git commit -m "feat(client): câble PortailEleveView sur les données réelles"
```

---

### Task 6: `PortailParentViewModel` — notes, versements et tuteur réels

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Portails/PortailParentViewModel.cs` (réécriture complète)
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/PortailParentViewModelTests.cs` (nouveau fichier)

**Interfaces:**
- Consomme : `ContextePortailEleve.Prochain` (Task 1), `CalculsPortail.*` (Task 3, même contrat que la Task 4) + `IEcheancierRepository.ObtenirEcheanciersAsync`, `IPaiementRepository.ObtenirPaiementsAsync`, `ITuteurRepository.ObtenirTuteursAsync`, `IEleveTuteurRepository.ObtenirElevesTuteursAsync`.
- Produit : mêmes membres que `PortailEleveViewModel` (Task 4) + `Versements` (`ObservableCollection<VersementLigne>`), `TuteurAffiche` (`[ObservableProperty]`) — consommés par la Task 7 (XAML).

- [ ] **Step 1: Écrire les tests qui échouent**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/PortailParentViewModelTests.cs` :

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.ViewModels.Portails;
using Xunit;

namespace GenieSoft.Client.Tests;

public class PortailParentViewModelTests
{
    private static readonly Guid EleveId = Guid.NewGuid();
    private static readonly Guid AnneeScolaireId = Guid.NewGuid();
    private static readonly Guid ClasseId = Guid.NewGuid();
    private static readonly Guid EvaluationId = Guid.NewGuid();
    private static readonly Guid MatiereId = Guid.NewGuid();
    private static readonly Guid EcheancierId = Guid.NewGuid();
    private static readonly Guid TuteurId = Guid.NewGuid();

    private sealed class FaussesInscriptions(IReadOnlyList<InscriptionApiDto> valeurs) : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesClasses(IReadOnlyList<ClasseApiDto> valeurs) : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesNotes(IReadOnlyList<NoteApiDto> valeurs) : INoteRepository
    {
        public Task<IReadOnlyList<NoteApiDto>> ObtenirNotesAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerNoteAsync(CreerNoteApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierNoteAsync(Guid id, ModifierNoteApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task EnregistrerNotesLotAsync(IReadOnlyList<NoteLotItemApiRequest> notes, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesEvaluations(IReadOnlyList<EvaluationApiDto> valeurs) : IEvaluationRepository
    {
        public Task<IReadOnlyList<EvaluationApiDto>> ObtenirEvaluationsAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerEvaluationAsync(CreerEvaluationApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierEvaluationAsync(Guid evaluationId, ModifierEvaluationApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task SoumettreEvaluationAsync(Guid evaluationId, CancellationToken ct) => throw new NotImplementedException();
        public Task ValiderEvaluationAsync(Guid evaluationId, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesMatieres(IReadOnlyList<MatiereApiDto> valeurs) : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesPresences(IReadOnlyList<PresenceApiDto> valeurs) : IPresenceRepository
    {
        public Task<IReadOnlyList<PresenceApiDto>> ObtenirPresencesAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerPresenceAsync(CreerPresenceApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierPresenceAsync(Guid id, ModifierPresenceApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task JustifierAsync(Guid id, JustifierPresenceApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FauxEcheanciers(IReadOnlyList<EcheancierApiDto> valeurs) : IEcheancierRepository
    {
        public Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerEcheancierAsync(CreerEcheancierApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FauxPaiements(IReadOnlyList<PaiementApiDto> valeurs) : IPaiementRepository
    {
        public Task<IReadOnlyList<PaiementApiDto>> ObtenirPaiementsAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerPaiementAsync(CreerPaiementApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FauxTuteurs(IReadOnlyList<TuteurApiDto> valeurs) : ITuteurRepository
    {
        public Task<IReadOnlyList<TuteurApiDto>> ObtenirTuteursAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerTuteurAsync(CreerTuteurApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FauxElevesTuteurs(IReadOnlyList<EleveTuteurApiDto> valeurs) : IEleveTuteurRepository
    {
        public Task<IReadOnlyList<EleveTuteurApiDto>> ObtenirElevesTuteursAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerEleveTuteurAsync(CreerEleveTuteurApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private static PortailParentViewModel CreerViewModel(
        EleveLigne eleve,
        IReadOnlyList<InscriptionApiDto>? inscriptions = null, IReadOnlyList<ClasseApiDto>? classes = null,
        IReadOnlyList<NoteApiDto>? notes = null, IReadOnlyList<EvaluationApiDto>? evaluations = null,
        IReadOnlyList<MatiereApiDto>? matieres = null, IReadOnlyList<PresenceApiDto>? presences = null,
        IReadOnlyList<EcheancierApiDto>? echeanciers = null, IReadOnlyList<PaiementApiDto>? paiements = null,
        IReadOnlyList<TuteurApiDto>? tuteurs = null, IReadOnlyList<EleveTuteurApiDto>? elevesTuteurs = null)
    {
        ContextePortailEleve.Prochain = eleve;
        return new PortailParentViewModel(
            new FaussesInscriptions(inscriptions ?? []), new FaussesClasses(classes ?? []),
            new FaussesNotes(notes ?? []), new FaussesEvaluations(evaluations ?? []),
            new FaussesMatieres(matieres ?? []), new FaussesPresences(presences ?? []),
            new FauxEcheanciers(echeanciers ?? []), new FauxPaiements(paiements ?? []),
            new FauxTuteurs(tuteurs ?? []), new FauxElevesTuteurs(elevesTuteurs ?? []));
    }

    private static async Task AttendreChargementAsync(PortailParentViewModel vm)
    {
        for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);
    }

    [Fact]
    public async Task ChargeVersementsEtTuteurEnPlusDeLaClasseEtDesNotes()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var eleveOrigine = new EleveLigne(EleveId, "Aminata", "Souleymane", "NE-LSA-2026-0107", true);
            var inscriptions = new[] { new InscriptionApiDto(Guid.NewGuid(), EleveId, AnneeScolaireId, ClasseId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive) };
            var classes = new[] { new ClasseApiDto(ClasseId, "3ème A", Guid.NewGuid(), null, AnneeScolaireId, 40, CycleApi.College, TypeEnseignementApi.General, "Salle 7") };
            var echeanciers = new[] { new EcheancierApiDto(EcheancierId, EleveId, Guid.NewGuid(), Guid.NewGuid(), 60_000m, new DateTime(2026, 12, 15), 0m, 60_000m, StatutEcheancierApi.Actif) };
            var liens = new[] { new EleveTuteurApiDto(Guid.NewGuid(), EleveId, TuteurId, true, 1) };
            var tuteurs = new[] { new TuteurApiDto(TuteurId, "Ibrahim", "Souleymane", "Père", "90000000", null, true) };

            var vm = CreerViewModel(eleveOrigine, inscriptions, classes, echeanciers: echeanciers, tuteurs: tuteurs, elevesTuteurs: liens);
            await AttendreChargementAsync(vm);

            Assert.Equal("3ème A", vm.ClasseAffichee);
            var versement = Assert.Single(vm.Versements);
            Assert.True(versement.AVenir);
            Assert.Equal("Tuteur : Ibrahim Souleymane", vm.TuteurAffiche);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContextePortailEleve.Prochain = null;
        }
    }

    [Fact]
    public async Task RetombeSurLEleveDeDemonstrationSiAucunContexte()
    {
        ContextePortailEleve.Prochain = null;

        var vm = new PortailParentViewModel(
            new FaussesInscriptions([]), new FaussesClasses([]), new FaussesNotes([]),
            new FaussesEvaluations([]), new FaussesMatieres([]), new FaussesPresences([]),
            new FauxEcheanciers([]), new FauxPaiements([]), new FauxTuteurs([]), new FauxElevesTuteurs([]));
        await AttendreChargementAsync(vm);

        Assert.Equal("Aminata Souleymane", vm.NomAffiche);
        Assert.Empty(vm.Versements);
        Assert.Equal("—", vm.TuteurAffiche);
    }

    [Fact]
    public async Task RetourFichePoseLObjetEleveLigneOrigineSansLeReconstruireEtDemandeLaNavigation()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var eleveOrigine = new EleveLigne(EleveId, "Aminata", "Souleymane", "NE-LSA-2026-0107", true);
            var vm = CreerViewModel(eleveOrigine);
            await AttendreChargementAsync(vm);
            string? ecranDemande = null;
            vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            vm.RetourFicheCommand.Execute(null);

            Assert.Same(eleveOrigine, ContexteFicheEleve.Prochain);
            Assert.Equal("eleves-fiche", ecranDemande);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteFicheEleve.Prochain = null;
            ContextePortailEleve.Prochain = null;
        }
    }
}
```

- [ ] **Step 2: Lancer les tests pour vérifier qu'ils échouent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~PortailParentViewModelTests"`
Expected: FAIL (compilation) — le constructeur à 10 paramètres/`Versements`/`TuteurAffiche`/`RetourFicheCommand` n'existent pas encore.

- [ ] **Step 3: Réécrire `PortailParentViewModel.cs`**

Remplacer tout le contenu de `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Portails/PortailParentViewModel.cs` par :

```csharp
using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.ViewModels.Portails;

/// <summary>
/// Alimente PortailParentView : aperçu ADMIN réel (pas un self-service
/// parent, hors périmètre — voir docs/superpowers/specs/2026-09-24-portails-
/// eleve-parent-design.md) du portail parent, atteint depuis
/// ElevesFicheViewModel.VoirPortailParentCommand.
///
/// Câblée le 2026-09-24 (câblage sur données réelles) : identité/classe,
/// relevé de notes et alerte présences suivent EXACTEMENT le même câblage
/// que PortailEleveViewModel (via CalculsPortail, factorisé pour éviter la
/// duplication) ; ce portail ajoute les Versements (IEcheancierRepository +
/// IPaiementRepository) et l'identité du premier tuteur lié
/// (IEleveTuteurRepository + ITuteurRepository, tous deux HTTP — aucune
/// version *Local n'existe pour ceux-ci, contrairement à toutes les autres
/// sources de ce ViewModel). À défaut de contexte, repli sur l'élève de
/// démonstration Aminata Souleymane. Emploi du temps, eyebrow établissement
/// et boutons imprimer/télécharger restent des littéraux XAML (décision de
/// portée actée, voir la spec).
/// </summary>
public sealed partial class PortailParentViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IClasseRepository _serviceClasses;
    private readonly INoteRepository _serviceNotes;
    private readonly IEvaluationRepository _serviceEvaluations;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IPresenceRepository _servicePresences;
    private readonly IEcheancierRepository _serviceEcheanciers;
    private readonly IPaiementRepository _servicePaiements;
    private readonly ITuteurRepository _serviceTuteurs;
    private readonly IEleveTuteurRepository _serviceElevesTuteurs;
    private readonly EleveLigne _eleve;
    private readonly bool _aContexteReel;

    public string NomAffiche => _eleve.Nom;
    public string InitialesAffichees => _eleve.Initiales;

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    public partial string ClasseAffichee { get; set; } = "—";

    [ObservableProperty]
    public partial int AbsencesEnAttenteCount { get; set; }

    /// <summary>Premier tuteur lié à l'élève ("Tuteur : Prénom Nom"), ou "—"
    /// si aucun résolu — décision de portée actée (V1 : seul le premier
    /// tuteur lié est affiché, voir la spec).</summary>
    [ObservableProperty]
    public partial string TuteurAffiche { get; set; } = "—";

    public string AlertePresencesTexte => AbsencesEnAttenteCount == 1
        ? "1 absence en attente de justification"
        : $"{AbsencesEnAttenteCount} absences en attente de justification";

    public bool AAlertePresences => AbsencesEnAttenteCount > 0;

    /// <summary>Texte de l'EmptyState "Alertes" quand AAlertePresences est
    /// faux — dérivé du prénom réel de l'élève (câblage sur données réelles
    /// 2026-09-24), plutôt que le "Aminata" figé du gabarit d'origine.</summary>
    public string AucuneAlerteTexte => $"Aucune alerte active pour {_eleve.Prenom}.";

    partial void OnAbsencesEnAttenteCountChanged(int value)
    {
        OnPropertyChanged(nameof(AlertePresencesTexte));
        OnPropertyChanged(nameof(AAlertePresences));
    }

    public ObservableCollection<NoteLigne> Notes { get; } = [];
    public ObservableCollection<VersementLigne> Versements { get; } = [];

    public PortailParentViewModel()
        : this(new ServiceInscriptionsLocal(), new ServiceClassesLocal(), new ServiceNotesLocal(),
               new ServiceEvaluationsLocal(), new ServiceMatieresLocal(), new ServicePresencesLocal(),
               new ServiceEcheanciersLocal(), new ServicePaiementsLocal(), new ServiceTuteurs(), new ServiceElevesTuteurs())
    {
    }

    public PortailParentViewModel(
        IInscriptionRepository serviceInscriptions,
        IClasseRepository serviceClasses,
        INoteRepository serviceNotes,
        IEvaluationRepository serviceEvaluations,
        IMatiereRepository serviceMatieres,
        IPresenceRepository servicePresences,
        IEcheancierRepository serviceEcheanciers,
        IPaiementRepository servicePaiements,
        ITuteurRepository serviceTuteurs,
        IEleveTuteurRepository serviceElevesTuteurs)
    {
        _serviceInscriptions = serviceInscriptions;
        _serviceClasses = serviceClasses;
        _serviceNotes = serviceNotes;
        _serviceEvaluations = serviceEvaluations;
        _serviceMatieres = serviceMatieres;
        _servicePresences = servicePresences;
        _serviceEcheanciers = serviceEcheanciers;
        _servicePaiements = servicePaiements;
        _serviceTuteurs = serviceTuteurs;
        _serviceElevesTuteurs = serviceElevesTuteurs;

        var contexte = ContextePortailEleve.Prochain;
        ContextePortailEleve.Prochain = null;
        _aContexteReel = contexte is not null;
        _eleve = contexte ?? CalculsPortail.CreerEleveDemonstration();

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;

        if (!_aContexteReel || !SessionUtilisateur.EstConnecte)
        {
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheNotes = _serviceNotes.ObtenirNotesAsync(ct);
            var tacheEvaluations = _serviceEvaluations.ObtenirEvaluationsAsync(ct);
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            var tachePresences = _servicePresences.ObtenirPresencesAsync(ct);
            var tacheEcheanciers = _serviceEcheanciers.ObtenirEcheanciersAsync(ct);
            var tachePaiements = _servicePaiements.ObtenirPaiementsAsync(ct);
            var tacheTuteursLiens = _serviceElevesTuteurs.ObtenirElevesTuteursAsync(ct);
            var tacheTuteurs = _serviceTuteurs.ObtenirTuteursAsync(ct);
            await Task.WhenAll(
                tacheInscriptions, tacheClasses, tacheNotes, tacheEvaluations, tacheMatieres, tachePresences,
                tacheEcheanciers, tachePaiements, tacheTuteursLiens, tacheTuteurs);

            ClasseAffichee = CalculsPortail.ResoudreClasseAffichee(tacheInscriptions.Result, tacheClasses.Result, _eleve.Id);

            Notes.Clear();
            foreach (var ligne in CalculsPortail.ConstruireNotes(tacheNotes.Result, tacheEvaluations.Result, tacheMatieres.Result, _eleve.Id))
                Notes.Add(ligne);

            AbsencesEnAttenteCount = CalculsPortail.CompterAbsencesEnAttente(tachePresences.Result, _eleve.Id);

            Versements.Clear();
            foreach (var ligne in CalculsPortail.ConstruireVersements(tacheEcheanciers.Result, tachePaiements.Result, _eleve.Id))
                Versements.Add(ligne);

            TuteurAffiche = CalculsPortail.ResoudrePremierTuteurAffiche(tacheTuteursLiens.Result, tacheTuteurs.Result, _eleve.Id);
        }
        catch (AppelApiEchoueException)
        {
            // Les listes détaillées restent vides plutôt que de bloquer
            // l'affichage du reste du portail — même tolérance que
            // PortailEleveViewModel/ElevesFicheViewModel.
        }
        finally
        {
            EstChargement = false;
        }
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>"Retour à la fiche" : transmet l'objet EleveLigne reçu TEL
    /// QUEL (jamais reconstruit — leçon retenue du défaut C2 de la revue
    /// finale du Tableau de bord Enseignant, voir la spec).</summary>
    [RelayCommand]
    private void RetourFiche()
    {
        ContexteFicheEleve.Prochain = _eleve;
        NavigationDemandee?.Invoke(this, "eleves-fiche");
    }
}
```

- [ ] **Step 4: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~PortailParentViewModelTests"`
Expected: PASS (3 tests)

- [ ] **Step 5: Compiler pour vérifier l'absence de régression**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`
Expected: 0 erreur.

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Portails/PortailParentViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client.Tests/PortailParentViewModelTests.cs
git commit -m "feat(client): PortailParentViewModel charge notes, versements et tuteur réels"
```

---

### Task 7: XAML — câble `PortailParentView` sur les données réelles

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Views/Portails/PortailParentView.axaml`

**Interfaces:**
- Consomme : `NomAffiche`, `InitialesAffichees`, `ClasseAffichee`, `TuteurAffiche`, `AAlertePresences`, `AlertePresencesTexte`, `AucuneAlerteTexte`, `Notes`, `Versements`, `RetourFicheCommand` (Task 6). `Versements` était déjà bindé dans le gabarit existant (`ItemsSource="{Binding Versements}"`, onglet Finances) — aucun changement nécessaire à ce binding, seule sa source change de type (`IReadOnlyList<VersementLigne>` littéral → `ObservableCollection<VersementLigne>` réel).

- [ ] **Step 1: Câbler le `PortalShell` (switcher enfant) sur l'identité réelle**

Remplacer :

```xml
    <controls:PortalShell Grid.Row="0" NomEnfant="Aminata Souleymane" InitialesEnfant="AS">
```

par :

```xml
    <controls:PortalShell Grid.Row="0" NomEnfant="{Binding NomAffiche}" InitialesEnfant="{Binding InitialesAffichees}">
```

- [ ] **Step 2: Ajouter le bouton "Retour à la fiche", câbler l'identité et ajouter l'identité du tuteur**

Remplacer :

```xml
        <!-- .portal-identity (:35-41, flex, gap:space-3). -->
        <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space3}">
          <Border Classes="avatar avatar-lg">
            <TextBlock Text="AS" />
          </Border>
          <StackPanel Spacing="0" VerticalAlignment="Center">
            <TextBlock Classes="page-title" Text="Aminata Souleymane" />
            <TextBlock Classes="small" Text="3ème A · Complexe Scolaire Le Sahel" />
          </StackPanel>
        </StackPanel>
```

par :

```xml
        <!-- "Retour à la fiche" (nouveau, câblage sur données réelles
             2026-09-24) : voir le commentaire équivalent de PortailEleveView.axaml
             (RetourFicheCommand, jamais de reconstruction — leçon C2). -->
        <Button Classes="ghost sm" Command="{Binding RetourFicheCommand}" HorizontalAlignment="Left">
          <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
            <controls:Icon Data="{DynamicResource IconArrowLeft}" Size="{DynamicResource IconSm}" />
            <TextBlock Text="Retour à la fiche" />
          </StackPanel>
        </Button>

        <!-- .portal-identity (:35-41, flex, gap:space-3) : Nom/Initiales/
             Classe câblés (câblage sur données réelles 2026-09-24, voir
             PortailEleveView.axaml) ; TuteurAffiche (résolution du premier
             tuteur lié, IEleveTuteurRepository/ITuteurRepository, décision
             de portée V1) ajouté en 3e ligne — seul emplacement disponible
             pour l'afficher sans introduire de nouveau composant visuel
             (StatCard/Card), voir la spec 2026-09-24. -->
        <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space3}">
          <Border Classes="avatar avatar-lg">
            <TextBlock Text="{Binding InitialesAffichees}" />
          </Border>
          <StackPanel Spacing="0" VerticalAlignment="Center">
            <TextBlock Classes="page-title" Text="{Binding NomAffiche}" />
            <TextBlock Classes="small">
              <Run Text="{Binding ClasseAffichee}" />
              <Run Text=" · Complexe Scolaire Le Sahel" />
            </TextBlock>
            <TextBlock Classes="xs" Foreground="{DynamicResource InkMutedBrush}" Text="{Binding TuteurAffiche}" />
          </StackPanel>
        </StackPanel>
```

- [ ] **Step 3: Câbler le panneau "Alertes"**

Remplacer :

```xml
              <!-- "Alertes" (:80-86) : EmptyState, aucune alerte. -->
              <Border Classes="card card-pad">
                <StackPanel>
                  <TextBlock Classes="card-title" Text="Alertes" />
                  <controls:EmptyState Icon="{DynamicResource IconCheck}"
                                        Text="Aucune alerte active pour Aminata.">
                    <controls:EmptyState.Padding>
                      <Binding RelativeSource="{RelativeSource Self}"
                               Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}"
                               ConverterParameter="Space4,Space6" />
                    </controls:EmptyState.Padding>
                  </controls:EmptyState>
                </StackPanel>
              </Border>
```

par :

```xml
              <!-- "Alertes" (:80-86) : câblée sur le vrai compteur de
                   présences en attente de justification (câblage sur
                   données réelles 2026-09-24, bonus réel de la spec) — même
                   idiome que PortailEleveView.axaml. -->
              <Border Classes="card card-pad">
                <StackPanel>
                  <TextBlock Classes="card-title" Text="Alertes" />
                  <controls:EmptyState IsVisible="{Binding !AAlertePresences}"
                                        Icon="{DynamicResource IconCheck}"
                                        Text="{Binding AucuneAlerteTexte}">
                    <controls:EmptyState.Padding>
                      <Binding RelativeSource="{RelativeSource Self}"
                               Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}"
                               ConverterParameter="Space4,Space6" />
                    </controls:EmptyState.Padding>
                  </controls:EmptyState>
                  <Grid IsVisible="{Binding AAlertePresences}" ColumnDefinitions="Auto,*" ColumnSpacing="{DynamicResource Space3}">
                    <Border Grid.Column="0" VerticalAlignment="Top"
                            Width="{DynamicResource AvatarSm}" Height="{DynamicResource AvatarSm}"
                            CornerRadius="{DynamicResource RadiusPill}"
                            Background="{DynamicResource DangerTintBrush}">
                      <controls:Icon Data="{DynamicResource IconAlertTriangle}" Size="{DynamicResource IconSm}"
                                      Foreground="{DynamicResource DangerBrush}" />
                    </Border>
                    <TextBlock Grid.Column="1" Classes="body" Text="{Binding AlertePresencesTexte}" VerticalAlignment="Center" />
                  </Grid>
                </StackPanel>
              </Border>
```

- [ ] **Step 4: Retirer la colonne "Appréciation" du tableau Notes (en-tête)**

Remplacer (identique à la Task 5, Step 3, dans ce fichier-ci) :

```xml
                      <Grid ColumnDefinitions="3*,1*,1*,3*">
                        <TextBlock Grid.Column="0" Text="Matière" FontSize="{DynamicResource TextSm}" FontWeight="{DynamicResource WeightMedium}" Foreground="{DynamicResource InkMutedBrush}">
                          <TextBlock.Padding>
                            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                          </TextBlock.Padding>
                        </TextBlock>
                        <TextBlock Grid.Column="1" Text="Coef." HorizontalAlignment="Right" FontSize="{DynamicResource TextSm}" FontWeight="{DynamicResource WeightMedium}" Foreground="{DynamicResource InkMutedBrush}">
                          <TextBlock.Padding>
                            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                          </TextBlock.Padding>
                        </TextBlock>
                        <TextBlock Grid.Column="2" Text="Note /20" HorizontalAlignment="Right" FontSize="{DynamicResource TextSm}" FontWeight="{DynamicResource WeightMedium}" Foreground="{DynamicResource InkMutedBrush}">
                          <TextBlock.Padding>
                            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                          </TextBlock.Padding>
                        </TextBlock>
                        <TextBlock Grid.Column="3" Text="Appréciation" FontSize="{DynamicResource TextSm}" FontWeight="{DynamicResource WeightMedium}" Foreground="{DynamicResource InkMutedBrush}">
                          <TextBlock.Padding>
                            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                          </TextBlock.Padding>
                        </TextBlock>
                      </Grid>
```

par :

```xml
                      <Grid ColumnDefinitions="3*,1*,1*">
                        <TextBlock Grid.Column="0" Text="Matière" FontSize="{DynamicResource TextSm}" FontWeight="{DynamicResource WeightMedium}" Foreground="{DynamicResource InkMutedBrush}">
                          <TextBlock.Padding>
                            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                          </TextBlock.Padding>
                        </TextBlock>
                        <TextBlock Grid.Column="1" Text="Coef." HorizontalAlignment="Right" FontSize="{DynamicResource TextSm}" FontWeight="{DynamicResource WeightMedium}" Foreground="{DynamicResource InkMutedBrush}">
                          <TextBlock.Padding>
                            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                          </TextBlock.Padding>
                        </TextBlock>
                        <TextBlock Grid.Column="2" Text="Note /20" HorizontalAlignment="Right" FontSize="{DynamicResource TextSm}" FontWeight="{DynamicResource WeightMedium}" Foreground="{DynamicResource InkMutedBrush}">
                          <TextBlock.Padding>
                            <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                          </TextBlock.Padding>
                        </TextBlock>
                      </Grid>
```

- [ ] **Step 5: Retirer la colonne "Appréciation" du tableau Notes (DataTemplate)**

Remplacer (identique à la Task 5, Step 4, dans ce fichier-ci) :

```xml
                        <DataTemplate DataType="ve:NoteLigne">
                          <Border BorderBrush="{DynamicResource LineBrush}" BorderThickness="0,0,0,1">
                            <Grid ColumnDefinitions="3*,1*,1*,3*">
                              <TextBlock Grid.Column="0" Text="{Binding Matiere}" VerticalAlignment="Center">
                                <TextBlock.Padding>
                                  <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                                </TextBlock.Padding>
                              </TextBlock>
                              <TextBlock Grid.Column="1" Text="{Binding Coefficient}" HorizontalAlignment="Right" VerticalAlignment="Center">
                                <TextBlock.Padding>
                                  <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                                </TextBlock.Padding>
                              </TextBlock>
                              <TextBlock Grid.Column="2" Text="{Binding Note}" HorizontalAlignment="Right" VerticalAlignment="Center">
                                <TextBlock.Padding>
                                  <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                                </TextBlock.Padding>
                              </TextBlock>
                              <TextBlock Grid.Column="3" Text="{Binding Appreciation}" VerticalAlignment="Center">
                                <TextBlock.Padding>
                                  <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                                </TextBlock.Padding>
                              </TextBlock>
                            </Grid>
                          </Border>
                        </DataTemplate>
```

par :

```xml
                        <DataTemplate DataType="ve:NoteLigne">
                          <Border BorderBrush="{DynamicResource LineBrush}" BorderThickness="0,0,0,1">
                            <Grid ColumnDefinitions="3*,1*,1*">
                              <TextBlock Grid.Column="0" Text="{Binding Matiere}" VerticalAlignment="Center">
                                <TextBlock.Padding>
                                  <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                                </TextBlock.Padding>
                              </TextBlock>
                              <TextBlock Grid.Column="1" Text="{Binding Coefficient}" HorizontalAlignment="Right" VerticalAlignment="Center">
                                <TextBlock.Padding>
                                  <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                                </TextBlock.Padding>
                              </TextBlock>
                              <TextBlock Grid.Column="2" Text="{Binding Note}" HorizontalAlignment="Right" VerticalAlignment="Center">
                                <TextBlock.Padding>
                                  <Binding RelativeSource="{RelativeSource Self}" Converter="{StaticResource RessourcesEnEpaisseurHorizontaleVerticale}" ConverterParameter="Space4,Space3" />
                                </TextBlock.Padding>
                              </TextBlock>
                            </Grid>
                          </Border>
                        </DataTemplate>
```

- [ ] **Step 6: Compiler**

Run: `dotnet build src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj`
Expected: 0 erreur.

- [ ] **Step 7: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Views/Portails/PortailParentView.axaml
git commit -m "feat(client): câble PortailParentView sur les données réelles"
```

---

### Task 8: Documentation RAPPORT.md + vérification finale

**Files:**
- Modify: `RAPPORT.md`

- [ ] **Step 1: Lancer toute la suite complète une dernière fois**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`
Expected: noter le compte exact réussi/échoué/ignoré (comparer aux échecs intermittents déjà connus documentés dans RAPPORT.md — confirmer qu'aucun nouvel échec n'est apparu, hors motif de contention déjà documenté).

- [ ] **Step 2: Tenter un lancement réel de l'application**

Utiliser la skill `run` de ce projet, ou `dotnet run --project src/GenieSoft.Client/GenieSoft.Client.Desktop` ; se connecter, naviguer Élèves → une fiche → menu "…" → "Voir le portail élève"/"Voir le portail parent" ; observer l'identité/classe réelles, le relevé de notes (sans colonne Appréciation), le panneau Alertes (présences en attente s'il y en a), les versements et l'identité du tuteur (Portail Parent) ; cliquer "Retour à la fiche" et vérifier le retour sur la MÊME fiche élève (identité conservée). Si cette vérification interactive n'est pas possible dans l'environnement d'exécution (pas d'outil GUI), le documenter explicitement dans RAPPORT.md comme non faite — même convention que les sections précédentes de RAPPORT.md sur ce point.

- [ ] **Step 3: Ajouter une nouvelle section à `RAPPORT.md`**

Après la fin de la dernière section existante, ajouter une nouvelle section numérotée en continuant la séquence de CETTE branche (vérifier le dernier numéro `## N.` existant au moment de l'exécution — ne pas supposer un numéro fixe ici), suivant le même gabarit que les sections précédentes (contexte → décisions → fichiers concernés → bugs rencontrés → état final), en reprenant :
- Le contexte : les deux portails étaient 100 % démonstratifs, accès désormais câblé en ADMIN uniquement depuis la Fiche Élève (self-service élève/parent hors périmètre, territoire de Sidikou).
- Les décisions actées en spec : `Contexte*`/Fiche Élève ; colonne Appréciation retirée (aucun champ dans `NoteApiDto`) ; repositories `*Local` par défaut sauf Tuteur/ÉlèveTuteur (HTTP) ; repli sur Aminata Souleymane ; premier tuteur lié affiché seulement ; retour transmettant l'objet `EleveLigne` sans reconstruction (leçon C2).
- Les fichiers créés/modifiés des Tasks 1 à 7 (dont le correctif `MainViewModel._contenuAbonne` nécessaire pour que `RetourFicheCommand` fonctionne sur des écrans sans `AppShell`).
- Le résultat exact de la suite de tests (Step 1) et l'état de la vérification interactive (Step 2), avec le même degré d'honnêteté que les sections précédentes.
- Prochaine étape suggérée : la vraie connexion élève/parent en self-service reste un chantier séparé, à discuter avec Sidikou ; sinon, se reporter à la feuille de route pour la prochaine priorité disponible.

- [ ] **Step 4: Commit**

```bash
git add RAPPORT.md
git commit -m "docs: documente le câblage des Portails Élève/Parent"
```

---

## Self-Review (fait à l'écriture de ce plan)

- **Couverture de la spec** : "Vérifié dans le code avant conception" (accès admin, repositories réels, `EleveLigne`) → repris tel quel dans les Global Constraints et la Task 3 (`CalculsPortail`, types exacts) ; §Architecture 1 (Navigation : entrée/retour/repli) → Tasks 1-2 (entrée) + Tasks 4/5/6/7 (retour, `RetourFicheCommand`) ; §Architecture 2 (identité/classe, notes, versements, alerte présences, tuteur, éléments explicitement laissés littéraux) → Task 3 (`CalculsPortail`) + Tasks 4/6 (ViewModels) ; §Architecture 3 (Vues : transcription mécanique, colonne Appréciation retirée) → Tasks 5/7 ; §Tests (TDD sur toute logique de résolution/filtrage/agrégation, pas de test XAML, vérification manuelle honnête) → Tasks 3/4/6 (tests) + Task 8 (vérification manuelle) ; §Hors périmètre → repris intégralement dans les Global Constraints, aucune tâche n'y touche.
- **Placeholders** : aucun "TBD"/"à compléter"/"similaire à la Task N sans le code" — chaque avant/après XAML et chaque fichier C# est donné intégralement, y compris les 4 fichiers de test avec leurs fakes complets.
- **Cohérence des types** : `EleveLigne` (jamais un tuple) circule identique entre `ContextePortailEleve.Prochain` (Task 1), `PortailEleveViewModel._eleve`/`PortailParentViewModel._eleve` (Tasks 4/6) et `ContexteFicheEleve.Prochain` au retour (mêmes Tasks) — jamais reconstruit, testé explicitement par `Assert.Same` dans les 3 fichiers de test qui touchent une navigation. `NoteLigne`/`VersementLigne` (types déjà existants, `ViewModels/Eleves`) ne sont ni renommés ni dupliqués : `CalculsPortail` (Task 3) les produit, les deux ViewModels (Tasks 4/6) les stockent dans des `ObservableCollection<T>`, les deux vues (Tasks 5/7) les consomment via le même `DataTemplate DataType="ve:NoteLigne"`/`ve:VersementLigne` qu'aujourd'hui. Le constructeur à 6 paramètres de `PortailEleveViewModel` (Task 4) et à 10 paramètres de `PortailParentViewModel` (Task 6) sont fixés dès leur écriture et ne sont plus modifiés par aucune tâche ultérieure. `AbsencesEnAttenteCount`/`AlertePresencesTexte`/`AAlertePresences` ont exactement les mêmes noms et la même logique dans les deux ViewModels (Tasks 4/6), reflétés à l'identique dans les deux vues (Tasks 5/7).
- **Repli sans contexte** : "Aminata Souleymane"/`NE-LSA-2026-0107` vérifié cohérent entre la spec, les Global Constraints, `CalculsPortail.CreerEleveDemonstration()` (Task 3, seule source de vérité — pas dupliqué dans les deux ViewModels) et les tests de repli des Tasks 4/6.
- **Point de vigilance signalé à l'exécuteur** : le correctif `MainViewModel._contenuAbonne` (Task 1, Step 6) n'a pas de test automatisé dédié (`MainViewModel` n'a aucun test dans ce projet, vérifié) — sa correction est nécessaire pour que `RetourFicheCommand` fonctionne réellement dans l'application (les Portails ne sont pas enveloppés d'`AppShell`, contrairement au Tableau de bord Enseignant), et n'est validée que par la vérification manuelle de la Task 8.
