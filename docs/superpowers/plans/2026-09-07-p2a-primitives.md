# P2a — Primitives : plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Porter en Avalonia les composants primitifs de `design-system.css` — styles de texte, boutons, champs de saisie, sélection, badges, onglets, en-tête de page et états système — et les rassembler dans un catalogue exporté en image.

**Architecture:** Chaque composant de la maquette devient soit un `ControlTheme` posé sur un contrôle Avalonia existant (`Button`, `TextBox`, `CheckBox`…), soit un petit `TemplatedControl` quand aucun contrôle natif ne correspond (`Badge`, `Chip`, `Banner`). Les variantes CSS (`.btn--primary`) deviennent des classes de style Avalonia (`Classes="primary"`), pour que la correspondance avec la maquette reste lisible dans les deux sens. Aucune valeur n'est écrite en dur : tout passe par les ressources du socle P1.

**Tech Stack:** Avalonia UI 12.1.2 · .NET 10 · xunit.v3 3.2.2 · Avalonia.Headless.XUnit · CommunityToolkit.Mvvm 8.4.2

**Spec:** `docs/superpowers/specs/2026-09-06-portage-avalonia-design.md`

**Socle dont ce plan dépend :** plan P1 `docs/superpowers/plans/2026-09-06-p1-socle-de-ressources.md`, branche `p1-socle-de-ressources`, HEAD `86cb2f7`, 209 tests.

---

## Global Constraints

Ces contraintes lient **toutes** les tâches de ce plan.

- **Aucune valeur inventée.** Toute couleur, taille, durée, épaisseur, rayon provient des ressources produites par P1, elles-mêmes traduites de `PLAN/prototype/tokens.css`. Une valeur littérale dans un `.axaml` de composant est un défaut, sauf pour les quelques constantes que `design-system.css` écrit lui-même en dur — et celles-là se recopient avec un commentaire donnant leur ligne d'origine.
- **La source de vérité est `PLAN/prototype/design-system.css`**, jamais le texte d'une tâche. Les blocs de code des tâches font autorité sur la *structure* ; en cas de divergence sur une *valeur*, le CSS gagne et la tâche est le défaut — à signaler, pas à contourner.
- **Les noms de composants reprennent le nom de la classe CSS portée**, en PascalCase : `.badge` → `Badge`, `.chip` → `Chip`, `.banner` → `Banner`. C'est une exception assumée à la règle du français, et elle a une raison : un lecteur doit pouvoir aller de `.badge--success` à `Badge Classes="success"` sans traduction. **Tout le reste — méthodes, tests, propriétés inventées, variables — est en français.**
- **Les variantes CSS deviennent des classes de style**, pas des propriétés : `.btn--primary` → `Classes="primary"`, `.badge--danger` → `Classes="danger"`, `.is-loading` → `Classes="loading"`. Pas de `enum Variante`.
- **Les ressources de thème se résolvent avec `TryGetResource(clé, variante, out _)`.** `TryFindResource` échoue **silencieusement** sur une ressource portée par un `ThemeDictionary` : pas d'exception, pas d'avertissement, une valeur nulle. Ce piège a coûté un tour complet à P1.
- **Un commentaire XML ne peut pas contenir `--`.** Donc jamais `--space-6` ni `.btn--primary` dans un commentaire XAML. Ce piège a coûté trois allers-retours à P1.
- **`Bitmap.Save(string)` est obsolète** en Avalonia 12.1.2 et déclenche `CS0618`. Utiliser la surcharge à options d'encodeur. Aucun `#pragma` pour faire taire un avertissement.
- **Aucune dépendance NuGet nouvelle.** Toutes les versions restent centralisées dans `src/GenieSoft.Client/Directory.Packages.props`.
- **Le focus clavier est visible partout, jamais supprimé** (`design-system.css:37-42`) : anneau de 2 px en `FocusRingBrush`, décalé de 2 px.
- **Build à 0 avertissement.**

## Note sur la forme des tâches : valeurs exhaustives, XAML indicatif

Les tâches 1 à 4 donnent le code en entier. Les tâches 5 à 9 donnent **toutes
les valeurs** — chaque token, chaque dimension, chaque couple de couleurs, avec
la ligne de `design-system.css` d'où il vient — mais décrivent la structure du
gabarit en prose plutôt qu'en XAML complet. C'est un choix, pas un oubli, et il
vient d'une mesure faite sur P1.

Sur P1, **les valeurs que j'ai relevées dans les sources n'ont jamais été prises
en défaut** : aucune couleur, aucune taille, aucune durée fausse en onze tâches.
En revanche **mon code a été pris en défaut quinze fois** — assertions qui ne
pouvaient pas échouer, `using` manquants, API `internal`, surcharges obsolètes,
propriétés qui n'existaient pas dans la version d'Avalonia employée. Chaque fois,
l'implémenteur qui vérifiait contre les assemblages réels produisait une version
correcte que je n'aurais pas su écrire.

La conséquence pratique : là où mon XAML apporterait une structure que
l'implémenteur devra de toute façon vérifier et souvent corriger, la prose vaut
mieux — elle dit ce qu'il faut obtenir sans imposer une forme non vérifiée. Là
où le code porte des valeurs ou des assertions, il est écrit en entier, parce
que c'est là que la précision compte.

**Ce que cela n'autorise pas :** une tâche en prose reste une spécification
complète. Si une valeur manque, c'est un défaut du plan — le signaler, ne pas
en choisir une.

## Ce que P1 met à disposition

Un implémenteur de ce plan consomme ces ressources sans les redéfinir :

| Famille | Exemples de clés | Fichier |
|---|---|---|
| Couleurs (par thème) | `PaperBrush`, `SurfaceBrush`, `InkBrush`, `InkMutedBrush`, `InkFaintBrush`, `LineBrush`, `LineStrongBrush`, `Sage600Brush`, `Sage700Brush`, `SageTintBrush`, `HoneyTintBrush`, `HoneyInkBrush`, `DangerBrush`, `DangerTintBrush`, `WarnBrush`, `WarnTintBrush`, `InfoBrush`, `InfoTintBrush`, `SuccessBrush`, `SuccessTintBrush`, `FocusRingBrush`, `DisabledBgBrush`, `DisabledInkBrush`, `SurfaceSunkenBrush` | `Theme.Light.axaml` / `Theme.Dark.axaml` |
| Ombres (par thème) | `ShadowFloat`, `ShadowModal` (type `BoxShadows`) | idem |
| Typographie | `FontUi`, `TextXs`…`Text3Xl`, `LeadingXs`…`Leading3Xl`, `WeightRegular`, `WeightMedium`, `WeightSemibold`, `WeightBold` | `Typography.axaml` |
| Espacement | `Space1`=4 … `Space24`=96 (l'indice suit le nom CSS, pas les pixels) | `Dimensions.axaml` |
| Rayons | `RadiusXs`, `RadiusControl`, `RadiusCard`, `RadiusFloat`, `RadiusPill` | idem |
| Dimensions | `ControlH`=38, `ControlHSm`=32, `IconXs`=14, `IconSm`=16, `IconMd`=20, `IconLg`=24, `Icon2Xl`=48, `AvatarSm`=24, `Avatar2Xl`=96, `CheckboxSize`=18, `SwitchW`=40, `SwitchH`=24, `SwitchThumb`=18, `TapTarget`=44, `EmptyMax`=360, `ContentMax`=1280 | idem |
| Mouvement | `DurationFast`=120 ms, `DurationBase`=180 ms, `DurationSlow`=220 ms, `EaseStandard` | `Motion.axaml` |
| Icônes | 57 `StreamGeometry` (`IconCheck`, `IconX`, `IconSearch`, `IconChevronDown`, `IconAlertTriangle`, `IconInfo`…) + 6 suffixées `Solid` | `Icons.axaml` |
| Contrôle | `GenieSoft.Client.Controls.Icon` — propriétés `Data`, `SolidData`, `Size` (défaut 20). Hérite `Foreground`. | `Controls/Icon.cs` |

L'encre par défaut est posée une fois pour toutes dans `App.axaml` par un `Style` sur `:is(TopLevel)`. Un composant n'a donc **pas** à poser sa propre couleur de texte s'il veut l'encre courante — il en hérite, exactement comme `currentColor` dans la maquette.

## Découpage : pourquoi ce plan s'arrête aux primitives

Le spec assigne à P2 la phase 0 restante **et** les 16 sections de composants. C'est trop pour un plan : environ 260 classes CSS, contre 119 tokens pour tout P1. Surtout, un plan doit se terminer par quelque chose qu'un humain regarde — un plan de seize tâches ne montre rien avant la fin.

Ce plan couvre donc les **primitives** : §1 (reset et base), §2 (typographie), §4 (en-tête de page), §5 (boutons), §6 (champs de saisie), §7 (badges et pastilles), §10 (onglets), §12 (états système). Les **composés** — §8 cartes et graphiques, §9 tableau, §11 superpositions, §13 fiche détail, §14 documents imprimables — font l'objet du plan **P2b**.

## Les verrous techniques : sonder ou fondre

P1 a levé D1 (icônes), D5 (police) et la bascule de thème, en les prouvant par le livrable réel plutôt que par une maquette jetable. Restent D2, D4, D6. Ce plan ne les traite pas de la même façon, et la règle est explicite :

**On sonde quand l'échec invalide la conception en aval ; on fond quand l'échec est local et rattrapable.**

- **D2 (500 lignes qui défilent sans à-coup) est sondé à part, en tâche 1.** C'est le risque technique numéro un du projet (`ARCHITECTURE_TECHNIQUE.md` §1). La décision D2 écarte `DataGrid` au profit d'un `DataTable` maison sur `ItemsRepeater`, parce que `DataGrid` ne sait pas basculer en cartes sur mobile. Si `ItemsRepeater` ne tient pas la charge, c'est toute la conception du tableau qui tombe — et le tableau est le composant central de P2b. Le savoir maintenant coûte une tâche ; le savoir après avoir écrit le tableau coûte le tableau.
- **D4 (overlay maison) et D6 (donut en `Path`) sont fondus dans P2b**, chacun prouvé par le composant réel qui en dépend. Leur échec serait local : un overlay ou un graphique se refait sans remettre en cause le reste.

---

## File Structure

| Fichier | Responsabilité |
|---|---|
| `src/GenieSoft.Client/GenieSoft.Client/Resources/Text.axaml` | Les 9 classes de texte de la §2, en `ControlTheme` sur `TextBlock` |
| `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Button.axaml` | `Button` : base, 4 variantes, taille `sm`, variante icône, état chargement |
| `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Champs.axaml` | `TextBox` (ligne et multiligne), `ComboBox`, et l'habillage `Field` |
| `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Selection.axaml` | `CheckBox`, `RadioButton`, `ToggleSwitch` |
| `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Badge.axaml` | `Badge` et `Chip` |
| `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Onglets.axaml` | `TabControl` et `TabItem` |
| `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/EtatsSysteme.axaml` | `Banner`, `EmptyState`, `LimitState`, `Skeleton`, `Spinner` |
| `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/EnTetePage.axaml` | `PageHeader`, `Breadcrumb` |
| `src/GenieSoft.Client/GenieSoft.Client/Controls/Badge.cs` | Contrôle `Badge` — contenu + variante par classe |
| `src/GenieSoft.Client/GenieSoft.Client/Controls/Chip.cs` | Contrôle `Chip` — contenu + bouton de retrait optionnel |
| `src/GenieSoft.Client/GenieSoft.Client/Controls/Banner.cs` | Contrôle `Banner` — icône, titre, texte |
| `src/GenieSoft.Client/GenieSoft.Client/Controls/EmptyState.cs` | Contrôle `EmptyState` — icône, titre, texte, actions |
| `src/GenieSoft.Client/GenieSoft.Client/Controls/LimitState.cs` | Contrôle `LimitState` — interruption pleine page |
| `src/GenieSoft.Client/GenieSoft.Client/Controls/Skeleton.cs` | Contrôle `Skeleton` — bloc qui pulse en opacité |
| `src/GenieSoft.Client/GenieSoft.Client/Views/CatalogueComposantsView.axaml` | Le catalogue — chaque composant dans chacun de ses états |
| `src/GenieSoft.Client/GenieSoft.Client/ViewModels/CatalogueComposantsViewModel.cs` | Données de démonstration du catalogue |
| `src/GenieSoft.Client/GenieSoft.Client.Tests/PerformanceListeTests.cs` | Sonde D2 — **pas du code jetable** : elle reste comme garde anti-régression du tableau de P2b |

---

## Note sur la porte du catalogue : une contradiction du spec, tranchée ici

Le spec (§9, phase 2) demande que le catalogue montre chaque composant « × 2 thèmes, × 3 classes de taille ». Mais les classes de taille sont **D3**, prouvé en phase 3, dans le plan P3 — le mécanisme n'existe pas encore quand le catalogue est construit. La porte telle qu'écrite est infaisable au moment où elle s'applique.

**Tranché :** le catalogue de ce plan montre chaque composant dans **chacun de ses états × 2 thèmes**, à largeur fixe. La dimension « 3 classes de taille » est reportée au plan P3, où elle rejoint le mécanisme qui la rend possible : le catalogue y sera rejoué aux trois largeurs, sans être réécrit. Le coût si ce report est mauvais : une passe de vérification supplémentaire en P3 sur des composants déjà écrits — pas de réécriture.

---

### Task 1: Sonder D2 — la virtualisation d'`ItemsRepeater`

Le risque numéro un du projet, levé avant qu'un composant ne s'appuie dessus.

**Ce qu'on mesure, et pourquoi celui-là.** « Défiler sans à-coup » n'est pas mesurable de façon déterministe en rendu headless : la fluidité dépend de la machine, du pilote graphique, de la charge. Mais la propriété qui la **conditionne** l'est : la *virtualisation*. Un `ItemsRepeater` qui matérialise ses 500 lignes ne sera fluide sur aucune machine ; un `ItemsRepeater` qui n'en matérialise qu'une vingtaine le sera sur toutes celles qui nous intéressent. On mesure donc le nombre de conteneurs réellement réalisés, plus le temps de mise en page — deux grandeurs stables d'une exécution à l'autre.

Si la virtualisation ne fonctionne pas, **s'arrêter et le signaler** : c'est D2 qui tombe, et la conception du tableau de P2b avec lui. Ne pas ajuster le seuil pour faire passer le test.

**Files:**
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/PerformanceListeTests.cs`

**Interfaces:**
- Consumes: `TestAppBuilder.BuildAvaloniaApp()` (P1, tâche 1) ; les ressources `RowHeightComfortable`=48 et `Space3`=12 de `Dimensions.axaml`
- Produces: rien pour les tâches suivantes de ce plan — le verdict de cette tâche est une **information**, consignée au registre, qui conditionne le plan P2b

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/PerformanceListeTests.cs` :

```csharp
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Sonde du verrou D2. La décision D2 écarte DataGrid au profit d'un tableau
/// maison sur ItemsRepeater, parce que DataGrid ne sait pas basculer en cartes
/// sur mobile. Cette sonde vérifie que le pari tient : qu'ItemsRepeater
/// virtualise réellement, seule propriété qui rende 500 lignes tenables.
/// Elle reste dans la suite après P2a, comme garde anti-régression.
/// </summary>
public class PerformanceListeTests
{
    private const int NombreDeLignes = 500;
    private const double HauteurDeLigne = 48;   // RowHeightComfortable
    private const double HauteurDeVue = 600;    // ~12,5 lignes visibles

    private sealed record Ligne(int Numero, string Nom);

    private static IReadOnlyList<Ligne> Donnees() =>
        Enumerable.Range(1, NombreDeLignes)
            .Select(i => new Ligne(i, $"Élève numéro {i}"))
            .ToList();

    private static (ItemsRepeater repeteur, Window fenetre) ConstruireListe()
    {
        var repeteur = new ItemsRepeater
        {
            ItemsSource = Donnees(),
            ItemTemplate = new FuncDataTemplate<Ligne>((_, _) =>
                new Border
                {
                    Height = HauteurDeLigne,
                    Child = new TextBlock { VerticalAlignment = VerticalAlignment.Center }
                }, supportsRecycling: true),
        };

        var defileur = new ScrollViewer { Content = repeteur, Height = HauteurDeVue };
        var fenetre = new Window { Width = 800, Height = HauteurDeVue, Content = defileur };
        fenetre.Show();
        return (repeteur, fenetre);
    }

    [AvaloniaFact]
    public void LeRepeteurNeMaterialisePasLesCinqCentsLignes()
    {
        var (repeteur, _) = ConstruireListe();

        var realises = repeteur.GetVisualChildren().Count();

        // Une vue de 600 px sur des lignes de 48 px en montre ~13. Avalonia
        // garde une marge de réalisation autour ; 60 laisse largement la place
        // à cette marge tout en restant très loin des 500. Un chiffre proche
        // de 500 signifierait que rien n'est virtualisé.
        Assert.True(realises < 60,
            $"ItemsRepeater a matérialisé {realises} conteneurs sur {NombreDeLignes}. " +
            "La virtualisation ne fonctionne pas : le verrou D2 ne tient pas, et la " +
            "conception du tableau de P2b doit être revue. Ne pas relever ce seuil.");
        Assert.True(realises > 0, "Aucun conteneur réalisé : la liste ne s'est pas construite.");
    }

    [AvaloniaFact]
    public void LaPremiereMiseEnPageDeCinqCentsLignesEstRapide()
    {
        var chrono = Stopwatch.StartNew();
        var (_, fenetre) = ConstruireListe();
        fenetre.Measure(new Size(800, HauteurDeVue));
        fenetre.Arrange(new Rect(0, 0, 800, HauteurDeVue));
        chrono.Stop();

        // Seuil large et volontairement grossier : on cherche l'ordre de
        // grandeur, pas la milliseconde. Une matérialisation complète des 500
        // lignes se compterait en secondes.
        Assert.True(chrono.ElapsedMilliseconds < 500,
            $"La première mise en page a pris {chrono.ElapsedMilliseconds} ms pour " +
            $"{NombreDeLignes} lignes. Attendu : moins de 500 ms.");
    }

    [AvaloniaFact]
    public void DefilerJusquAuMilieuNeMaterialisePasDavantage()
    {
        var (repeteur, fenetre) = ConstruireListe();
        var defileur = (ScrollViewer)fenetre.Content!;

        defileur.Offset = new Vector(0, NombreDeLignes * HauteurDeLigne / 2);
        fenetre.Measure(new Size(800, HauteurDeVue));
        fenetre.Arrange(new Rect(0, 0, 800, HauteurDeVue));

        var realises = repeteur.GetVisualChildren().Count();

        // Le recyclage est le cœur du sujet : après défilement, le nombre de
        // conteneurs doit rester constant. S'il croît avec la distance
        // parcourue, rien n'est recyclé et la mémoire enfle en défilant.
        Assert.True(realises < 60,
            $"Après défilement au milieu, {realises} conteneurs sont réalisés. " +
            "Les conteneurs ne sont pas recyclés : le verrou D2 ne tient pas.");
    }
}
```

- [ ] **Step 2: Lancer les tests**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~PerformanceListeTests"`

Expected: **3 réussis.** C'est la seule tâche de ce plan dont l'étape rouge n'existe pas : elle ne construit rien, elle mesure un comportement d'Avalonia qui existe déjà.

Trois issues possibles, et ce qu'elles veulent dire :
- **Les 3 passent** → D2 tient. Consigner les chiffres réels (conteneurs réalisés, millisecondes) dans le rapport, pas seulement « ça passe ».
- **`LeRepeteurNeMaterialisePasLesCinqCentsLignes` échoue** → la virtualisation est inactive. Vérifier d'abord si elle demande une configuration explicite (disposition, `ItemsRepeater` imbriqué dans autre chose qu'un `ScrollViewer`, recyclage du gabarit) — c'est peut-être le test qui est mal construit, pas Avalonia. Si après vérification la virtualisation ne fonctionne vraiment pas : **statut BLOCKED**, rapporter les chiffres, ne rien contourner.
- **L'API diffère** (`GetVisualChildren`, `Offset`, `FuncDataTemplate` avec `supportsRecycling`) → adapter pour mesurer la même grandeur, et rapporter précisément ce qui a changé. L'exigence porte sur la mesure, pas sur mon code.

- [ ] **Step 3: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client.Tests/PerformanceListeTests.cs
git commit -m "Sonde le verrou D2 : ItemsRepeater virtualise-t-il 500 lignes"
```

---

### Task 2: Les neuf styles de texte

La §2 de `design-system.css` : neuf classes qui ne font que combiner taille, interligne, graisse et couleur. Aucune n'invente de valeur — chacune assemble des ressources de P1.

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Resources/Text.axaml`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/App.axaml`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/StylesDeTexteTests.cs`

**Interfaces:**
- Consumes: `FontUi`, `TextXs`…`Text2Xl`, `LeadingXs`…`Leading2Xl`, `WeightMedium`, `WeightSemibold`, `InkMutedBrush`, `InkFaintBrush`
- Produces: neuf classes de style applicables à un `TextBlock` — `page-title`, `section-title`, `card-title`, `body`, `small`, `xs`, `stat`, `muted`, `faint`

**Correspondance avec le CSS**, relevée dans `design-system.css:62-71` :

| Classe CSS | Classe Avalonia | Taille / interligne | Graisse | Couleur | Interlettrage |
|---|---|---|---|---|---|
| `.text-page-title` | `page-title` | `TextXl` / `LeadingXl` | `WeightSemibold` | héritée | `-0.01em` |
| `.text-section-title` | `section-title` | `TextLg` / `LeadingLg` | `WeightSemibold` | héritée | — |
| `.text-card-title` | `card-title` | `TextMd` / `LeadingMd` | `WeightSemibold` | héritée | — |
| `.text-body` | `body` | `TextBase` / `LeadingBase` | héritée | héritée | — |
| `.text-small` | `small` | `TextSm` / `LeadingSm` | héritée | `InkMutedBrush` | — |
| `.text-xs` | `xs` | `TextXs` / `LeadingXs` | héritée | `InkMutedBrush` | — |
| `.text-stat` | `stat` | `Text2Xl` / `Leading2Xl` | `WeightSemibold` | héritée | `-0.01em` |
| `.text-muted` | `muted` | — | — | `InkMutedBrush` | — |
| `.text-faint` | `faint` | — | — | `InkFaintBrush` | — |

**L'interlettrage se convertit.** CSS écrit `-0.01em`, une fraction de la taille de police ; Avalonia veut `LetterSpacing` en unités de dessin. À `TextXl` = 21 px, `-0.01em` vaut `-0.21`. À `Text2Xl` = 26 px, `-0.26`. Ces deux valeurs se calculent, elles ne s'inventent pas — les écrire avec le calcul en commentaire.

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/StylesDeTexteTests.cs` :

```csharp
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Xunit;

namespace GenieSoft.Client.Tests;

public class StylesDeTexteTests
{
    private static TextBlock TexteAvecClasse(string classe)
    {
        var bloc = new TextBlock { Text = "Aminata Souleymane", Classes = { classe } };
        var fenetre = new Window { Width = 400, Height = 100, Content = bloc };
        fenetre.Show();
        fenetre.Measure(new Size(400, 100));
        fenetre.Arrange(new Rect(0, 0, 400, 100));
        return bloc;
    }

    // Valeurs relevées dans PLAN/prototype/design-system.css, section 2.
    [AvaloniaTheory]
    [InlineData("page-title", 21d, 28d)]
    [InlineData("section-title", 18d, 26d)]
    [InlineData("card-title", 16d, 24d)]
    [InlineData("body", 14d, 21d)]
    [InlineData("small", 13d, 20d)]
    [InlineData("xs", 12d, 16d)]
    [InlineData("stat", 26d, 32d)]
    public void ChaqueStyleDeTexteAppliqueSaTailleEtSonInterligne(
        string classe, double tailleAttendue, double interligneAttendu)
    {
        var bloc = TexteAvecClasse(classe);
        Assert.Equal(tailleAttendue, bloc.FontSize);
        Assert.Equal(interligneAttendu, bloc.LineHeight);
    }

    [AvaloniaTheory]
    [InlineData("page-title")]
    [InlineData("section-title")]
    [InlineData("card-title")]
    [InlineData("stat")]
    public void LesTitresSontEnSemiBold(string classe)
    {
        Assert.Equal(FontWeight.SemiBold, TexteAvecClasse(classe).FontWeight);
    }

    // .text-small, .text-xs et .text-muted posent tous --ink-muted ;
    // .text-faint pose --ink-faint. Ce sont les seules classes de la section 2
    // qui touchent à la couleur.
    [AvaloniaTheory]
    [InlineData("small", "InkMutedBrush")]
    [InlineData("xs", "InkMutedBrush")]
    [InlineData("muted", "InkMutedBrush")]
    [InlineData("faint", "InkFaintBrush")]
    public void LesClassesDeCouleurPosentLeBonPinceau(string classe, string cleAttendue)
    {
        var bloc = TexteAvecClasse(classe);

        Assert.True(
            Application.Current!.TryGetResource(
                cleAttendue, Application.Current.ActualThemeVariant, out var valeur),
            $"Ressource introuvable : {cleAttendue}");
        var attendu = Assert.IsType<ISolidColorBrush>(valeur, exactMatch: false);
        var obtenu = Assert.IsType<ISolidColorBrush>(bloc.Foreground, exactMatch: false);

        Assert.Equal(attendu.Color, obtenu.Color);
    }

    // .text-body et les classes de couleur ne touchent pas à la graisse : un
    // TextBlock qui les porte garde celle de son contexte. Sans ce test, un
    // Setter de graisse posé par erreur passerait inaperçu.
    [AvaloniaTheory]
    [InlineData("body")]
    [InlineData("muted")]
    [InlineData("faint")]
    public void LesClassesSansGraisseNeLaTouchentPas(string classe)
    {
        Assert.Equal(FontWeight.Normal, TexteAvecClasse(classe).FontWeight);
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~StylesDeTexteTests"`

Expected: ÉCHEC. Les classes n'existent pas, donc aucun `Setter` ne s'applique : les tailles valent celle par défaut du thème, pas 21 ou 26.

- [ ] **Step 3: Écrire les styles**

Créer `src/GenieSoft.Client/GenieSoft.Client/Resources/Text.axaml` :

```xml
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

  <!-- Les 9 classes de la section 2 de design-system.css. Chacune assemble
       des ressources du socle ; aucune n'introduit de valeur nouvelle.
       La couleur n'est posée que par les 4 classes qui le font en CSS : les
       autres laissent le texte hériter de son contexte. -->

  <Style Selector="TextBlock.page-title">
    <Setter Property="FontSize" Value="{DynamicResource TextXl}" />
    <Setter Property="LineHeight" Value="{DynamicResource LeadingXl}" />
    <Setter Property="FontWeight" Value="{DynamicResource WeightSemibold}" />
    <!-- CSS pose -0.01em ; a 21px de fonte cela vaut -0.21 unite de dessin -->
    <Setter Property="LetterSpacing" Value="-0.21" />
  </Style>

  <Style Selector="TextBlock.section-title">
    <Setter Property="FontSize" Value="{DynamicResource TextLg}" />
    <Setter Property="LineHeight" Value="{DynamicResource LeadingLg}" />
    <Setter Property="FontWeight" Value="{DynamicResource WeightSemibold}" />
  </Style>

  <Style Selector="TextBlock.card-title">
    <Setter Property="FontSize" Value="{DynamicResource TextMd}" />
    <Setter Property="LineHeight" Value="{DynamicResource LeadingMd}" />
    <Setter Property="FontWeight" Value="{DynamicResource WeightSemibold}" />
  </Style>

  <Style Selector="TextBlock.body">
    <Setter Property="FontSize" Value="{DynamicResource TextBase}" />
    <Setter Property="LineHeight" Value="{DynamicResource LeadingBase}" />
  </Style>

  <Style Selector="TextBlock.small">
    <Setter Property="FontSize" Value="{DynamicResource TextSm}" />
    <Setter Property="LineHeight" Value="{DynamicResource LeadingSm}" />
    <Setter Property="Foreground" Value="{DynamicResource InkMutedBrush}" />
  </Style>

  <Style Selector="TextBlock.xs">
    <Setter Property="FontSize" Value="{DynamicResource TextXs}" />
    <Setter Property="LineHeight" Value="{DynamicResource LeadingXs}" />
    <Setter Property="Foreground" Value="{DynamicResource InkMutedBrush}" />
  </Style>

  <Style Selector="TextBlock.stat">
    <Setter Property="FontSize" Value="{DynamicResource Text2Xl}" />
    <Setter Property="LineHeight" Value="{DynamicResource Leading2Xl}" />
    <Setter Property="FontWeight" Value="{DynamicResource WeightSemibold}" />
    <!-- CSS pose -0.01em ; a 26px de fonte cela vaut -0.26 unite de dessin -->
    <Setter Property="LetterSpacing" Value="-0.26" />
  </Style>

  <Style Selector="TextBlock.muted">
    <Setter Property="Foreground" Value="{DynamicResource InkMutedBrush}" />
  </Style>

  <Style Selector="TextBlock.faint">
    <Setter Property="Foreground" Value="{DynamicResource InkFaintBrush}" />
  </Style>
</Styles>
```

**Attention à la forme du fichier.** Ce fichier est un `<Styles>`, pas un `<ResourceDictionary>` : il porte des sélecteurs, pas des clés. Il se déclare donc dans `Application.Styles`, à côté du `FluentTheme` et du style d'encre, et **non** dans `MergedDictionaries`. Si cette distinction ne se comporte pas comme décrit sous Avalonia 12.1.2, adapter et rapporter.

- [ ] **Step 4: Déclarer les styles dans l'application**

Dans `src/GenieSoft.Client/GenieSoft.Client/App.axaml`, à l'intérieur de `<Application.Styles>`, **après** le `FluentTheme` et le style d'encre `:is(TopLevel)` :

```xml
        <StyleInclude Source="avares://GenieSoft.Client/Resources/Text.axaml" />
```

Ne pas toucher au bloc `ResourceDictionary.ThemeDictionaries`, ni aux `MergedDictionaries`.

- [ ] **Step 5: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`

Expected: 209 + 18 = 227 réussis, 0 échec. Puis `dotnet build GenieSoft.slnx` avec 0 avertissement.

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Resources/Text.axaml \
        src/GenieSoft.Client/GenieSoft.Client/App.axaml \
        src/GenieSoft.Client/GenieSoft.Client.Tests/StylesDeTexteTests.cs
git commit -m "Porte les neuf styles de texte de la maquette"
```

---

### Task 2b: Les utilitaires et les grilles de formulaire

Trouvée par l'auto-revue du plan, pas par sa rédaction : les tâches 2 à 10 couvrent les composants, mais laissent de côté deux familles que la maquette emploie partout et que personne ne remarquerait manquantes avant de construire un écran.

**Ce qui manque, et où c'est écrit :**

| CSS | Ligne | Rôle |
|---|---|---|
| `:focus-visible` | `:38-42` | L'anneau de focus **global**, sur tout ce qui prend le focus |
| `.u-truncate` | `:52` | Texte coupé par des points de suspension sur une ligne |
| `.u-hidden-visually` | `:47-50` | Visible des seuls lecteurs d'écran |
| `.skip-link` | `:43-46` | Lien d'évitement vers le contenu, révélé au focus |
| `prefers-reduced-motion` | `:55-57` | Annule les animations si le système le demande |
| `.form-grid` | `:255-256` | Deux colonnes, une seule sous 640 px |
| `.field--full` | `:257` | Un champ qui occupe les deux colonnes |
| `.role-grid` | `:302-304` | Rangée enroulante de cases à cocher |
| `.input-wrap`, `.select-wrap` | `:283-296` | Champ avec icône devant ou chevron derrière |
| `.avatar-upload` | `:322-325` | Vignette d'avatar suivie de ses boutons |

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Resources/Utilitaires.axaml`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/App.axaml`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/UtilitairesTests.cs`

**Interfaces:**
- Consumes: `FocusRingBrush`, `RadiusControl`, `Space1`, `Space2`, `Space3`, `Space4`, `Space5`, `Space8`, `Space12`, `Sage600Brush`, `PaperBrush`, `DurationBase`, `EaseStandard`
- Produces: les classes de style `truncate`, `hidden-visually`, `skip-link`, `form-grid`, `field-full`, `role-grid` ; et l'anneau de focus global

**L'anneau de focus est la pièce importante de cette tâche.** La contrainte globale du projet — et le spec — exigent qu'il soit **visible partout et jamais supprimé**. Le CSS l'obtient en deux temps (`:37-42`) : `:focus { outline: none }` retire l'anneau du navigateur, puis `:focus-visible` en repose un propre, de 2 px en `FocusRingBrush`, décalé de 2 px, au rayon `RadiusControl`. Le décalage vaut 1 px pour les champs de saisie seulement (tâche 4) — c'est la seule exception.

Avalonia n'a pas d'`outline` : l'équivalent se dessine soit par un `FocusAdorner`, soit par une bordure supplémentaire dans chaque gabarit. **Choisir après vérification, et rapporter le choix** — c'est une décision qui engage tous les composants du projet, pas seulement ceux de ce plan. Le critère : un contrôle qui reçoit le focus au clavier montre un anneau visible sur les deux thèmes ; le même contrôle cliqué à la souris ne le montre pas (c'est la distinction `:focus` / `:focus-visible`).

**`prefers-reduced-motion` n'est pas décoratif.** Le CSS ramène toutes les durées à 0,001 ms quand le système le demande. Vérifier ce qu'Avalonia expose pour cette préférence système ; si rien n'existe en 12.1.2, **le signaler comme un report explicite vers le plan P5** (phase de finition, passe mouvement) plutôt que de l'ignorer en silence.

- [ ] **Step 1: Écrire le test qui échoue**

Le test doit couvrir, au minimum :

1. **`truncate` coupe et ne renvoie pas à la ligne** : un `TextBlock` de classe `truncate` contenant un texte long dans une largeur de 100 px doit avoir `TextTrimming` à `CharacterEllipsis`, `TextWrapping` à `NoWrap`, et une hauteur rendue d'une seule ligne.
2. **`hidden-visually` reste dans l'arbre mais ne se voit pas** : le contrôle doit être présent parmi les descendants — un lecteur d'écran doit pouvoir l'atteindre — tout en n'occupant aucune surface visible. Vérifier les deux : un simple `IsVisible = false` échouerait au premier critère et serait un contresens d'accessibilité.
3. **L'anneau de focus apparaît au focus clavier** : donner le focus à un `Button` par navigation clavier, capturer, et trouver des pixels à la couleur `FocusRingBrush` autour de sa boîte. Puis vérifier qu'un focus obtenu au pointeur ne les produit pas.
4. **`form-grid` passe à une colonne sous 640 px** : mesurer les positions de deux champs à 900 px de large — ils doivent être côte à côte — puis à 500 px — ils doivent être l'un sous l'autre.
5. **`field-full` occupe les deux colonnes** : à 900 px, un champ portant cette classe doit être aussi large que la grille entière.

Écrire ces cinq cas avec des assertions qui échouent réellement si la propriété manque — pas des vérifications de présence.

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~UtilitairesTests"`

Expected: ÉCHEC — aucune de ces classes n'existe.

- [ ] **Step 3: Écrire les utilitaires**

Créer `Resources/Utilitaires.axaml`, un fichier `<Styles>` (sélecteurs, pas clés), déclaré dans `Application.Styles` à côté de `Text.axaml`.

- **`truncate`** : `TextTrimming` à `CharacterEllipsis`, `TextWrapping` à `NoWrap`.
- **`hidden-visually`** : hauteur et largeur de 1 px, `Opacity` nulle, `IsHitTestVisible` faux — le contrôle reste dans l'arbre d'automatisation. **Ne pas** employer `IsVisible = false`, qui le retirerait aussi des lecteurs d'écran.
- **`skip-link`** : bouton posé hors écran vers le haut, ramené à `Space2` du bord quand il prend le focus, fond `Sage600Brush`, texte `PaperBrush`, padding `Space2`/`Space4`, rayon `RadiusControl`, transition de position sur `DurationBase` avec `EaseStandard`.
- **`form-grid`** : deux colonnes égales d'écart `Space4`, repliées en une seule sous 640 px. Le seuil de 640 px est propre à cette grille et **n'est pas** l'un des points de rupture du projet (1024 et 767, §15) — le CSS l'écrit en dur ligne 256 ; le recopier avec sa ligne en commentaire.
- **`field-full`** : occupe toutes les colonnes de la grille.
- **`role-grid`** : rangée enroulante d'écart `Space1` vertical et `Space5` horizontal, marge haute `Space2`.

**Le repli à 640 px pose une question de mécanisme.** Les classes de taille du projet (D3) n'existent qu'au plan P3. Deux voies : implémenter ce repli localement ici, ou le reporter avec la grille. **Décider et rapporter** ; si le repli est reporté, la classe `form-grid` doit quand même exister et disposer ses deux colonnes, et le report doit être nommé dans le registre.

- [ ] **Step 4: Déclarer, lancer, committer**

Dans `App.axaml`, dans `Application.Styles`, après `Text.axaml` :

```xml
        <StyleInclude Source="avares://GenieSoft.Client/Resources/Utilitaires.axaml" />
```

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Resources/Utilitaires.axaml \
        src/GenieSoft.Client/GenieSoft.Client/App.axaml \
        src/GenieSoft.Client/GenieSoft.Client.Tests/UtilitairesTests.cs
git commit -m "Porte l'anneau de focus global et les utilitaires de mise en page"
```

---

### Task 3: Le rouet et les boutons

Le bouton en chargement et le `.spinner` de la §12 sont le **même dessin** : un anneau ouvert qui tourne. Cette tâche construit le rouet une fois, puis les boutons qui s'en servent ; la tâche 8 le réutilise sans le redéfinir.

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Controls/Spinner.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Spinner.axaml`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Button.axaml`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/App.axaml`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/BoutonTests.cs`

**Interfaces:**
- Consumes: `ControlH`=38, `ControlHSm`=32, `Space3`=12, `Space4`=16, `Space2`=8, `RadiusControl`, `TextBase`, `TextSm`, `WeightMedium`, `DurationFast`, `EaseStandard`, `Sage600Brush`, `Sage700Brush`, `PaperBrush`, `SurfaceBrush`, `SurfaceSunkenBrush`, `InkBrush`, `InkMutedBrush`, `LineStrongBrush`, `DangerBrush`, `DangerTintBrush`, `DisabledBgBrush`, `DisabledInkBrush`, `FocusRingBrush`, `CheckboxSize`=18
- Produces: le contrôle `GenieSoft.Client.Controls.Spinner` (propriété `Size`, double, défaut 18) réutilisé par la tâche 8 ; et le `ControlTheme` de `Button` avec ses classes `primary`, `secondary`, `ghost`, `destructive`, `sm`, `icon`, `loading`

**Correspondance avec le CSS**, relevée dans `design-system.css:210-253` :

| Classe CSS | Classe Avalonia | Fond | Texte | Bordure | Survol |
|---|---|---|---|---|---|
| `.btn` (base) | — | transparent | héritée | 1 px transparente | — |
| `.btn--primary` | `primary` | `Sage600Brush` | `PaperBrush` | transparente | fond `Sage700Brush` |
| `.btn--secondary` | `secondary` | `SurfaceBrush` | `InkBrush` | `LineStrongBrush` | fond `SurfaceSunkenBrush` |
| `.btn--ghost` | `ghost` | transparent | `InkMutedBrush` | transparente | fond `SurfaceSunkenBrush`, texte `InkBrush` |
| `.btn--destructive` | `destructive` | `SurfaceBrush` | `DangerBrush` | `LineStrongBrush` | fond `DangerTintBrush`, bordure `DangerBrush` |
| `:disabled` | — | `DisabledBgBrush` | `DisabledInkBrush` | `DisabledBgBrush` | — |

Base : hauteur `ControlH`, padding horizontal `Space4`, rayon `RadiusControl`, taille `TextBase`, graisse `WeightMedium`, écart interne `Space2`, transition `DurationFast` avec `EaseStandard`, texte jamais coupé sur plusieurs lignes.
`sm` : hauteur `ControlHSm`, padding horizontal `Space3`, taille `TextSm`.
`icon` : largeur = hauteur, padding nul. Combiné à `sm`, largeur `ControlHSm`.

**Deux détails que le CSS écrit en dur et qu'il faut recopier tels quels** (`design-system.css:222-227`) : le rouet du bouton mesure **16 px** et son trait **2 px** — ce ne sont pas des tokens. Le rouet autonome de la §12, lui, mesure `CheckboxSize` (18) avec un trait de 2 px (`design-system.css:604`). Deux tailles différentes pour le même dessin : c'est voulu dans la maquette, ne pas les unifier.

**L'animation du rouet.** CSS : `animation: spin 0.7s linear infinite` — une rotation continue, linéaire, sans ralenti. Ce n'est **pas** `EaseStandard` : la courbe du projet sert aux transitions, pas à une rotation perpétuelle, qui serait saccadée si elle accélérait et ralentissait à chaque tour. La durée 0,7 s est écrite en dur dans le CSS et n'a pas de token ; la recopier avec un commentaire donnant sa ligne.

**L'anneau ouvert.** CSS obtient le trou par `border-top-color: transparent` — un quart d'anneau invisible. Avalonia ne sait pas colorer une bordure par côté. Deux voies : une `Ellipse` avec `StrokeDashArray` réglé pour laisser un quart de circonférence vide, ou un `Path` en arc de 270°. **Vérifier laquelle se comporte correctement** avant d'écrire, et rapporter le choix. Le critère d'acceptation n'est pas la technique mais le résultat : un anneau visiblement ouvert, qui tourne, dont le trou fait environ un quart du tour.

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/BoutonTests.cs` :

```csharp
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using GenieSoft.Client.Controls;
using Xunit;

namespace GenieSoft.Client.Tests;

public class BoutonTests
{
    private static (Button bouton, Window fenetre) Bouton(params string[] classes)
    {
        var bouton = new Button { Content = "Enregistrer" };
        foreach (var c in classes) bouton.Classes.Add(c);

        var fenetre = new Window { Width = 300, Height = 120, Content = bouton };
        fenetre.Show();
        fenetre.Measure(new Size(300, 120));
        fenetre.Arrange(new Rect(0, 0, 300, 120));
        return (bouton, fenetre);
    }

    private static Color CouleurDeRessource(string cle)
    {
        Assert.True(
            Application.Current!.TryGetResource(
                cle, Application.Current.ActualThemeVariant, out var valeur),
            $"Ressource introuvable : {cle}");
        return Assert.IsType<ISolidColorBrush>(valeur, exactMatch: false).Color;
    }

    // Hauteurs relevées dans design-system.css:212 et :243.
    [AvaloniaTheory]
    [InlineData(new string[0], 38d)]
    [InlineData(new[] { "sm" }, 32d)]
    public void LeBoutonPorteLaHauteurDeSaTaille(string[] classes, double hauteurAttendue)
    {
        var (bouton, _) = Bouton(classes);
        Assert.Equal(hauteurAttendue, bouton.Bounds.Height, 1);
    }

    // .btn--icon rend le bouton carré : largeur = hauteur (design-system.css:244).
    [AvaloniaTheory]
    [InlineData(new[] { "icon" }, 38d)]
    [InlineData(new[] { "icon", "sm" }, 32d)]
    public void LeBoutonIconeEstCarre(string[] classes, double coteAttendu)
    {
        var (bouton, _) = Bouton(classes);
        Assert.Equal(coteAttendu, bouton.Bounds.Width, 1);
        Assert.Equal(coteAttendu, bouton.Bounds.Height, 1);
    }

    // Chaque variante peint son fond au repos. Sans cette vérification au
    // pixel, un Setter qui ne s'applique pas passerait inaperçu : le bouton
    // s'afficherait quand même, avec le fond du thème Fluent par défaut.
    [AvaloniaTheory]
    [InlineData("primary", "Sage600Brush")]
    [InlineData("secondary", "SurfaceBrush")]
    [InlineData("destructive", "SurfaceBrush")]
    public void ChaqueVarianteePeintSonFond(string classe, string cleAttendue)
    {
        var (_, fenetre) = Bouton(classe);
        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        // Le bouton est centré dans une fenêtre de 300x120 ; son centre est
        // donc au centre de la fenêtre. On y lit le fond, pas le texte : le
        // texte est centré lui aussi, donc on décale de 30 px vers la gauche
        // pour tomber dans la zone de padding, à l'intérieur du bouton.
        var pixel = CaptureHeadless.Pixel(image!, 150 - 30, 60);
        Assert.Equal(CouleurDeRessource(cleAttendue), pixel);
    }

    // .btn--ghost n'a pas de fond au repos : il laisse voir la page derrière.
    [AvaloniaFact]
    public void LeBoutonFantomeNaPasDeFondAuRepos()
    {
        var (_, fenetre) = Bouton("ghost");
        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        var pixel = CaptureHeadless.Pixel(image!, 150 - 30, 60);
        Assert.Equal(CouleurDeRessource("PaperBrush"), pixel);
    }

    // design-system.css:219 — un bouton désactivé prend --disabled-bg et
    // --disabled-ink, quelle que soit sa variante. Testé sur primary, celle
    // dont le fond au repos est le plus éloigné du fond désactivé.
    [AvaloniaFact]
    public void LeBoutonDesactivePrendLesCouleursDesactivees()
    {
        var (bouton, fenetre) = Bouton("primary");
        bouton.IsEnabled = false;
        fenetre.Measure(new Size(300, 120));
        fenetre.Arrange(new Rect(0, 0, 300, 120));

        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        var pixel = CaptureHeadless.Pixel(image!, 150 - 30, 60);
        Assert.Equal(CouleurDeRessource("DisabledBgBrush"), pixel);
    }

    // Le rouet autonome de la section 12 mesure CheckboxSize (18), pas 16 :
    // les deux tailles coexistent dans la maquette et ne doivent pas être
    // unifiées. Ce test fige la taille par défaut du contrôle.
    [AvaloniaFact]
    public void LeRouetAutonomeMesureDixHuit()
    {
        var rouet = new Spinner();
        var fenetre = new Window { Width = 100, Height = 100, Content = rouet };
        fenetre.Show();
        fenetre.Measure(new Size(100, 100));
        fenetre.Arrange(new Rect(0, 0, 100, 100));

        Assert.Equal(18d, rouet.Bounds.Width, 1);
        Assert.Equal(18d, rouet.Bounds.Height, 1);
    }

    // L'anneau est OUVERT : un quart environ manque. Un anneau fermé
    // dessinerait la même chose à l'arrêt et personne ne verrait la
    // différence sur une capture ; on compte donc les pixels d'encre le long
    // du cercle plutôt que de vérifier qu'il y a « quelque chose ».
    [AvaloniaFact]
    public void LAnneauDuRouetEstOuvert()
    {
        var rouet = new Spinner { Size = 48 };
        var fenetre = new Window { Width = 100, Height = 100, Content = rouet };
        fenetre.Show();
        fenetre.Measure(new Size(100, 100));
        fenetre.Arrange(new Rect(0, 0, 100, 100));

        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        var fond = CaptureHeadless.Pixel(image!, 5, 5);
        var centre = new Point(50, 50);
        const double rayon = 23;   // 48/2 moins l'épaisseur du trait

        var surLAnneau = 0;
        var vides = 0;
        for (var deg = 0; deg < 360; deg += 2)
        {
            var rad = deg * Math.PI / 180.0;
            var x = (int)Math.Round(centre.X + rayon * Math.Cos(rad));
            var y = (int)Math.Round(centre.Y + rayon * Math.Sin(rad));
            if (CaptureHeadless.Pixel(image!, x, y) == fond) vides++;
            else surLAnneau++;
        }

        Assert.True(surLAnneau > 0, "Aucun trait détecté : le rouet ne se dessine pas.");
        Assert.True(vides > 20,
            $"Seulement {vides} points vides sur 180 le long du cercle : l'anneau " +
            "semble fermé. Le CSS le veut ouvert d'environ un quart de tour.");
        Assert.True(vides < 90,
            $"{vides} points vides sur 180 : le trou dépasse la moitié du tour, " +
            "ce n'est plus l'anneau de la maquette.");
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~BoutonTests"`

Expected: ÉCHEC de compilation — `Spinner` n'existe pas. Une fois `Spinner.cs` écrit mais avant les `ControlTheme`, les tests de couleur et de hauteur échouent sur les valeurs par défaut du thème Fluent.

- [ ] **Step 3: Écrire le contrôle Spinner**

Créer `src/GenieSoft.Client/GenieSoft.Client/Controls/Spinner.cs` :

```csharp
using Avalonia;
using Avalonia.Controls.Primitives;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Anneau ouvert qui tourne, indiquant une attente. Deux tailles coexistent
/// dans la maquette et ne sont pas unifiées : 18 pour le rouet autonome
/// (design-system.css section 12), 16 pour celui logé dans un bouton en
/// chargement (section 5). La couleur du trait suit Foreground.
/// </summary>
public class Spinner : TemplatedControl
{
    /// <summary>Diamètre en pixels. Défaut 18, la valeur de la section 12.</summary>
    public static readonly StyledProperty<double> SizeProperty =
        AvaloniaProperty.Register<Spinner, double>(nameof(Size), defaultValue: 18d);

    public double Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }
}
```

- [ ] **Step 4: Écrire le gabarit du rouet**

Créer `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Spinner.axaml`.

La forme ci-dessous est un point de départ à **vérifier avant d'écrire** : contrôler dans `Avalonia.Base.dll` / `Avalonia.Controls.dll` que `StrokeDashArray` s'exprime bien en multiples de `StrokeThickness`, et que l'animation de `RotateTransform.Angle` se déclare ainsi. Si l'anneau ne s'ouvre pas ou ne tourne pas, adapter — un `Path` en arc de 270° est l'autre voie — puis rapporter précisément le choix et pourquoi.

```xml
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:controls="using:GenieSoft.Client.Controls">

  <ControlTheme x:Key="{x:Type controls:Spinner}" TargetType="controls:Spinner">
    <Setter Property="Width" Value="{Binding $self.Size}" />
    <Setter Property="Height" Value="{Binding $self.Size}" />
    <Setter Property="Template">
      <ControlTemplate>
        <!-- Ellipse inscrite, trait de 2px comme le CSS. Le tiret laisse
             environ un quart du tour vide : c'est l'equivalent Avalonia du
             border-top-color transparent de la maquette. -->
        <Ellipse Stroke="{TemplateBinding Foreground}"
                 StrokeThickness="2"
                 StrokeDashArray="16.5,5.5"
                 RenderTransformOrigin="50%,50%">
          <Ellipse.RenderTransform>
            <RotateTransform Angle="0" />
          </Ellipse.RenderTransform>
          <Ellipse.Styles>
            <Style Selector="Ellipse">
              <Style.Animations>
                <!-- 0.7s lineaire et perpetuel : design-system.css ligne 226.
                     Volontairement PAS EaseStandard, qui ferait saccader la
                     rotation a chaque tour. -->
                <Animation Duration="0:0:0.7" IterationCount="Infinite" Easing="LinearEasing">
                  <KeyFrame Cue="0%">
                    <Setter Property="RotateTransform.Angle" Value="0" />
                  </KeyFrame>
                  <KeyFrame Cue="100%">
                    <Setter Property="RotateTransform.Angle" Value="360" />
                  </KeyFrame>
                </Animation>
              </Style.Animations>
            </Style>
          </Ellipse.Styles>
        </Ellipse>
      </ControlTemplate>
    </Setter>
  </ControlTheme>
</ResourceDictionary>
```

- [ ] **Step 5: Écrire le gabarit des boutons**

Créer `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Button.axaml` :

```xml
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:controls="using:GenieSoft.Client.Controls">

  <ControlTheme x:Key="{x:Type Button}" TargetType="Button">
    <Setter Property="Height" Value="{DynamicResource ControlH}" />
    <Setter Property="Padding" Value="16,0" />
    <Setter Property="CornerRadius" Value="{DynamicResource RadiusControl}" />
    <Setter Property="BorderThickness" Value="1" />
    <Setter Property="BorderBrush" Value="Transparent" />
    <Setter Property="Background" Value="Transparent" />
    <Setter Property="FontSize" Value="{DynamicResource TextBase}" />
    <Setter Property="FontWeight" Value="{DynamicResource WeightMedium}" />
    <Setter Property="HorizontalContentAlignment" Value="Center" />
    <Setter Property="VerticalContentAlignment" Value="Center" />
    <Setter Property="Cursor" Value="Hand" />
    <Setter Property="Transitions">
      <Transitions>
        <BrushTransition Property="Background" Duration="0:0:0.12" />
        <BrushTransition Property="BorderBrush" Duration="0:0:0.12" />
        <BrushTransition Property="Foreground" Duration="0:0:0.12" />
      </Transitions>
    </Setter>
    <Setter Property="Template">
      <ControlTemplate>
        <Border Background="{TemplateBinding Background}"
                BorderBrush="{TemplateBinding BorderBrush}"
                BorderThickness="{TemplateBinding BorderThickness}"
                CornerRadius="{TemplateBinding CornerRadius}">
          <Panel>
            <ContentPresenter Name="PART_ContentPresenter"
                              Content="{TemplateBinding Content}"
                              ContentTemplate="{TemplateBinding ContentTemplate}"
                              Padding="{TemplateBinding Padding}"
                              HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}"
                              VerticalAlignment="{TemplateBinding VerticalContentAlignment}" />
            <!-- Rouet de 16px, taille propre au bouton (section 5 du CSS),
                 masque tant que la classe de chargement n'est pas posee. -->
            <controls:Spinner Name="PART_Rouet" Size="16"
                              IsVisible="False"
                              HorizontalAlignment="Center" VerticalAlignment="Center" />
          </Panel>
        </Border>
      </ControlTemplate>
    </Setter>

    <Style Selector="^.sm">
      <Setter Property="Height" Value="{DynamicResource ControlHSm}" />
      <Setter Property="Padding" Value="12,0" />
      <Setter Property="FontSize" Value="{DynamicResource TextSm}" />
    </Style>

    <Style Selector="^.icon">
      <Setter Property="Width" Value="{DynamicResource ControlH}" />
      <Setter Property="Padding" Value="0" />
    </Style>
    <Style Selector="^.icon.sm">
      <Setter Property="Width" Value="{DynamicResource ControlHSm}" />
    </Style>

    <Style Selector="^.primary">
      <Setter Property="Background" Value="{DynamicResource Sage600Brush}" />
      <Setter Property="Foreground" Value="{DynamicResource PaperBrush}" />
    </Style>
    <Style Selector="^.primary:pointerover">
      <Setter Property="Background" Value="{DynamicResource Sage700Brush}" />
    </Style>
    <Style Selector="^.primary:pressed">
      <Setter Property="Background" Value="{DynamicResource Sage700Brush}" />
    </Style>

    <Style Selector="^.secondary">
      <Setter Property="Background" Value="{DynamicResource SurfaceBrush}" />
      <Setter Property="Foreground" Value="{DynamicResource InkBrush}" />
      <Setter Property="BorderBrush" Value="{DynamicResource LineStrongBrush}" />
    </Style>
    <Style Selector="^.secondary:pointerover">
      <Setter Property="Background" Value="{DynamicResource SurfaceSunkenBrush}" />
    </Style>

    <Style Selector="^.ghost">
      <Setter Property="Foreground" Value="{DynamicResource InkMutedBrush}" />
    </Style>
    <Style Selector="^.ghost:pointerover">
      <Setter Property="Background" Value="{DynamicResource SurfaceSunkenBrush}" />
      <Setter Property="Foreground" Value="{DynamicResource InkBrush}" />
    </Style>

    <Style Selector="^.destructive">
      <Setter Property="Background" Value="{DynamicResource SurfaceBrush}" />
      <Setter Property="Foreground" Value="{DynamicResource DangerBrush}" />
      <Setter Property="BorderBrush" Value="{DynamicResource LineStrongBrush}" />
    </Style>
    <Style Selector="^.destructive:pointerover">
      <Setter Property="Background" Value="{DynamicResource DangerTintBrush}" />
      <Setter Property="BorderBrush" Value="{DynamicResource DangerBrush}" />
    </Style>

    <!-- Desactive : meme rendu quelle que soit la variante. Ce Style vient
         apres les variantes pour l'emporter sur elles. -->
    <Style Selector="^:disabled">
      <Setter Property="Background" Value="{DynamicResource DisabledBgBrush}" />
      <Setter Property="Foreground" Value="{DynamicResource DisabledInkBrush}" />
      <Setter Property="BorderBrush" Value="{DynamicResource DisabledBgBrush}" />
      <Setter Property="Cursor" Value="No" />
    </Style>

    <!-- En chargement : le libelle s'efface, le rouet apparait, le bouton
         ne repond plus. Le trait du rouet suit Foreground, sauf pour les
         variantes claires ou le CSS le force en encre attenuee. -->
    <Style Selector="^.loading">
      <Setter Property="IsHitTestVisible" Value="False" />
    </Style>
    <Style Selector="^.loading /template/ ContentPresenter#PART_ContentPresenter">
      <Setter Property="Opacity" Value="0" />
    </Style>
    <Style Selector="^.loading /template/ controls|Spinner#PART_Rouet">
      <Setter Property="IsVisible" Value="True" />
    </Style>
    <Style Selector="^.loading.primary /template/ controls|Spinner#PART_Rouet">
      <Setter Property="Foreground" Value="{DynamicResource PaperBrush}" />
    </Style>
    <Style Selector="^.loading.secondary /template/ controls|Spinner#PART_Rouet,
                     ^.loading.ghost /template/ controls|Spinner#PART_Rouet,
                     ^.loading.destructive /template/ controls|Spinner#PART_Rouet">
      <Setter Property="Foreground" Value="{DynamicResource InkMutedBrush}" />
    </Style>
  </ControlTheme>
</ResourceDictionary>
```

**Trois points à vérifier plutôt qu'à supposer**, chacun ayant déjà piégé ce projet :
1. `<Setter Property="Padding" Value="16,0" />` écrit une valeur en dur là où la contrainte globale exige un token. `Thickness` ne se compose pas directement depuis un `x:Double` en XAML. Si une forme permet de dériver `16` de `Space4`, l'employer ; sinon garder le littéral **avec un commentaire donnant le token dont il vient**, et le signaler dans le rapport.
2. Les durées de `Transitions` sont écrites `0:0:0.12` faute de pouvoir y injecter `DurationFast`. Même règle : chercher, sinon commenter et signaler.
3. La syntaxe `/template/ controls|Spinner#PART_Rouet` doit atteindre l'élément nommé du gabarit. Si elle ne fonctionne pas, adapter et rapporter.

- [ ] **Step 6: Déclarer les deux dictionnaires**

Dans `App.axaml`, dans `ResourceDictionary.MergedDictionaries`, après `Icons.axaml` :

```xml
                <ResourceInclude Source="avares://GenieSoft.Client/Resources/Controls/Spinner.axaml" />
                <ResourceInclude Source="avares://GenieSoft.Client/Resources/Controls/Button.axaml" />
```

- [ ] **Step 7: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`

Expected: 227 + 11 = 238 réussis, 0 échec, puis `dotnet build GenieSoft.slnx` à 0 avertissement.

- [ ] **Step 8: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Controls/Spinner.cs \
        src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Spinner.axaml \
        src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Button.axaml \
        src/GenieSoft.Client/GenieSoft.Client/App.axaml \
        src/GenieSoft.Client/GenieSoft.Client.Tests/BoutonTests.cs
git commit -m "Porte le rouet et les quatre variantes de bouton"
```

---

### Task 4: Les champs de saisie et leur habillage

La §6 de `design-system.css`, première moitié : la zone de saisie elle-même (`TextBox` sur une ligne et multiligne, `ComboBox`) et le `Field` qui l'entoure — libellé, astérisque d'obligation, texte d'aide, message d'erreur.

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Controls/Field.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Champs.axaml`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/App.axaml`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/ChampsTests.cs`

**Interfaces:**
- Consumes: `ControlH`, `Space1`=4, `Space2`=8, `Space3`=12, `Space24`=96, `RadiusControl`, `TextBase`, `TextSm`, `TextXs`, `WeightMedium`, `SurfaceBrush`, `InkBrush`, `InkMutedBrush`, `InkFaintBrush`, `LineStrongBrush`, `Sage600Brush`, `DangerBrush`, `DisabledBgBrush`, `DisabledInkBrush`, `FocusRingBrush`, `IconAlertCircle`, `Icon` (P1)
- Produces: le contrôle `GenieSoft.Client.Controls.Field` — propriétés `Label` (string), `Help` (string?), `Error` (string?), `IsRequired` (bool), `Content` (object?) ; et les `ControlTheme` de `TextBox` et `ComboBox`

**Correspondance avec le CSS** (`design-system.css:259-296`) :

| Élément CSS | Cible Avalonia | Valeurs |
|---|---|---|
| `.input`, `.select` | `TextBox`, `ComboBox` | hauteur `ControlH`, padding horizontal `Space3`, fond `SurfaceBrush`, bordure 1 px `LineStrongBrush`, rayon `RadiusControl`, taille `TextBase`, texte `InkBrush` |
| `.textarea` | `TextBox` classe `multiline` | hauteur libre, minimum `Space24`, padding `Space2` vertical et `Space3` horizontal |
| `::placeholder` | `Watermark` | `InkFaintBrush` |
| `:hover` | `:pointerover` | bordure `InkFaintBrush` |
| `:focus-visible` | `:focus-within` | anneau 2 px `FocusRingBrush` décalé de 1 px, bordure `Sage600Brush` |
| `:disabled` | `:disabled` | fond `DisabledBgBrush`, texte `DisabledInkBrush` |
| `.field.is-error .input` | `Field` en erreur | bordure `DangerBrush` |
| `.field` | `Field` | grille verticale, écart `Space1` |
| `.field-label` | — | `TextSm`, `WeightMedium`, `InkBrush` |
| `.field-label .is-required` | — | `DangerBrush` |
| `.field-help` | — | `TextXs`, `InkMutedBrush` |
| `.field-error` | — | `TextXs`, `DangerBrush`, icône `IconXs` |

**Le décalage d'anneau vaut 1 px ici, pas 2.** `design-system.css:37-42` pose `outline-offset: 2px` en règle générale, mais `:277` le ramène à `1px` pour les champs. C'est délibéré — un champ a déjà une bordure, l'anneau se colle plus près. Ne pas uniformiser.

**Le message d'erreur remplace le texte d'aide, il ne s'ajoute pas.** Dans la maquette, `.field-help` et `.field-error` ne coexistent jamais sur un même champ. Le gabarit doit masquer l'aide quand une erreur est présente.

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/ChampsTests.cs` :

```csharp
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using GenieSoft.Client.Controls;
using Xunit;

namespace GenieSoft.Client.Tests;

public class ChampsTests
{
    private static Window Montrer(Control contenu, double largeur = 400, double hauteur = 200)
    {
        var fenetre = new Window { Width = largeur, Height = hauteur, Content = contenu };
        fenetre.Show();
        fenetre.Measure(new Size(largeur, hauteur));
        fenetre.Arrange(new Rect(0, 0, largeur, hauteur));
        return fenetre;
    }

    private static Color CouleurDeRessource(string cle)
    {
        Assert.True(
            Application.Current!.TryGetResource(
                cle, Application.Current.ActualThemeVariant, out var valeur),
            $"Ressource introuvable : {cle}");
        return Assert.IsType<ISolidColorBrush>(valeur, exactMatch: false).Color;
    }

    // design-system.css:270 — un champ sur une ligne fait 38 de haut.
    [AvaloniaFact]
    public void LeChampSurUneLigneFaitLaHauteurDeControle()
    {
        var champ = new TextBox();
        Montrer(champ);
        Assert.Equal(38d, champ.Bounds.Height, 1);
    }

    // design-system.css:278 — .textarea a une hauteur libre, avec un plancher
    // a --space-24 (96). Le test verifie le plancher, pas une hauteur fixe :
    // un multiligne doit pouvoir grandir.
    [AvaloniaFact]
    public void LeChampMultiligneNeDescendPasSousQuatreVingtSeize()
    {
        var champ = new TextBox { Classes = { "multiline" }, AcceptsReturn = true };
        Montrer(champ, hauteur: 400);
        Assert.True(champ.Bounds.Height >= 96,
            $"Hauteur {champ.Bounds.Height}, attendu au moins 96.");
    }

    [AvaloniaFact]
    public void LeChampPeintSonFondEtSaBordure()
    {
        var champ = new TextBox();
        var fenetre = Montrer(champ);
        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        // Le champ occupe toute la largeur ; on lit son interieur au centre.
        var interieur = CaptureHeadless.Pixel(image!, 200, (int)(champ.Bounds.Height / 2));
        Assert.Equal(CouleurDeRessource("SurfaceBrush"), interieur);
    }

    [AvaloniaFact]
    public void LeChampDesactivePrendLeFondDesactive()
    {
        var champ = new TextBox { IsEnabled = false };
        var fenetre = Montrer(champ);
        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        var interieur = CaptureHeadless.Pixel(image!, 200, (int)(champ.Bounds.Height / 2));
        Assert.Equal(CouleurDeRessource("DisabledBgBrush"), interieur);
    }

    // Le Field expose ses quatre parties. Sans ce test, un gabarit qui
    // oublierait d'afficher le libelle passerait : le champ s'afficherait
    // quand meme.
    [AvaloniaFact]
    public void LeFieldAfficheSonLibelleEtSonAide()
    {
        var field = new Field
        {
            Label = "Nom de l'élève",
            Help = "Tel qu'il figure sur l'acte de naissance",
            Content = new TextBox(),
        };
        Montrer(field);

        var textes = field.GetVisualDescendants().OfType<TextBlock>()
            .Select(t => t.Text).ToList();

        Assert.Contains("Nom de l'élève", textes);
        Assert.Contains("Tel qu'il figure sur l'acte de naissance", textes);
    }

    // design-system.css : .field-help et .field-error ne coexistent jamais.
    [AvaloniaFact]
    public void LErreurRemplaceLAideAuLieuDeSyAjouter()
    {
        var field = new Field
        {
            Label = "Nom",
            Help = "Texte d'aide",
            Error = "Ce champ est obligatoire",
            Content = new TextBox(),
        };
        Montrer(field);

        var visibles = field.GetVisualDescendants().OfType<TextBlock>()
            .Where(t => t.IsVisible)
            .Select(t => t.Text).ToList();

        Assert.Contains("Ce champ est obligatoire", visibles);
        Assert.DoesNotContain("Texte d'aide", visibles);
    }

    // L'asterisque d'obligation est en danger, pas en encre : c'est ce qui le
    // rend reperable. Un test sur sa seule presence ne le verrait pas.
    [AvaloniaFact]
    public void LAsterisqueDObligationEstEnCouleurDeDanger()
    {
        var field = new Field { Label = "Nom", IsRequired = true, Content = new TextBox() };
        Montrer(field);

        var etoile = field.GetVisualDescendants().OfType<TextBlock>()
            .SingleOrDefault(t => t.Text == "*");
        Assert.NotNull(etoile);

        var pinceau = Assert.IsType<ISolidColorBrush>(etoile!.Foreground, exactMatch: false);
        Assert.Equal(CouleurDeRessource("DangerBrush"), pinceau.Color);
    }

    [AvaloniaFact]
    public void LeFieldSansObligationNAffichePasDAsterisque()
    {
        var field = new Field { Label = "Nom", Content = new TextBox() };
        Montrer(field);

        Assert.DoesNotContain("*",
            field.GetVisualDescendants().OfType<TextBlock>()
                 .Where(t => t.IsVisible).Select(t => t.Text));
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ChampsTests"`

Expected: ÉCHEC de compilation — `Field` n'existe pas.

- [ ] **Step 3: Écrire le contrôle Field**

Créer `src/GenieSoft.Client/GenieSoft.Client/Controls/Field.cs` :

```csharp
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Metadata;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Habillage d'un champ de saisie : libellé, marque d'obligation, contenu,
/// puis texte d'aide OU message d'erreur — jamais les deux, comme dans la
/// maquette. Le contenu est n'importe quel contrôle de saisie.
/// </summary>
public class Field : TemplatedControl
{
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<Field, string?>(nameof(Label));

    public static readonly StyledProperty<string?> HelpProperty =
        AvaloniaProperty.Register<Field, string?>(nameof(Help));

    public static readonly StyledProperty<string?> ErrorProperty =
        AvaloniaProperty.Register<Field, string?>(nameof(Error));

    public static readonly StyledProperty<bool> IsRequiredProperty =
        AvaloniaProperty.Register<Field, bool>(nameof(IsRequired));

    [Content]
    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<Field, object?>(nameof(Content));

    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public string? Help
    {
        get => GetValue(HelpProperty);
        set => SetValue(HelpProperty, value);
    }

    /// <summary>Message d'erreur. Non nul, il masque <see cref="Help"/>.</summary>
    public string? Error
    {
        get => GetValue(ErrorProperty);
        set => SetValue(ErrorProperty, value);
    }

    public bool IsRequired
    {
        get => GetValue(IsRequiredProperty);
        set => SetValue(IsRequiredProperty, value);
    }

    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>
    /// Vrai dès qu'un message d'erreur est présent. Sert à la fois à masquer
    /// l'aide et à poser la classe qui rougit la bordure du champ.
    /// </summary>
    public bool EstEnErreur => !string.IsNullOrWhiteSpace(Error);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ErrorProperty)
        {
            PseudoClasses.Set(":erreur", EstEnErreur);
        }
    }
}
```

- [ ] **Step 4: Écrire les gabarits**

Créer `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Champs.axaml`.

Le fichier porte trois `ControlTheme` : `Field`, `TextBox`, `ComboBox`. La forme ci-dessous est un point de départ. **Vérifier avant d'écrire** que `:focus-within` existe bien comme pseudo-classe sous Avalonia 12.1.2 et qu'il s'applique au `TextBox` ; sinon employer `:focus` et rapporter la différence.

```xml
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:controls="using:GenieSoft.Client.Controls">

  <ControlTheme x:Key="{x:Type controls:Field}" TargetType="controls:Field">
    <Setter Property="Template">
      <ControlTemplate>
        <StackPanel Spacing="4">
          <StackPanel Orientation="Horizontal" Spacing="4">
            <TextBlock Text="{TemplateBinding Label}"
                       FontSize="{DynamicResource TextSm}"
                       FontWeight="{DynamicResource WeightMedium}"
                       Foreground="{DynamicResource InkBrush}" />
            <TextBlock Text="*"
                       FontSize="{DynamicResource TextSm}"
                       FontWeight="{DynamicResource WeightMedium}"
                       Foreground="{DynamicResource DangerBrush}"
                       IsVisible="{TemplateBinding IsRequired}" />
          </StackPanel>

          <ContentPresenter Content="{TemplateBinding Content}" />

          <TextBlock Name="PART_Aide"
                     Text="{TemplateBinding Help}"
                     FontSize="{DynamicResource TextXs}"
                     Foreground="{DynamicResource InkMutedBrush}"
                     TextWrapping="Wrap" />

          <StackPanel Name="PART_Erreur" Orientation="Horizontal" Spacing="4"
                      IsVisible="False">
            <controls:Icon Size="14"
                           Data="{DynamicResource IconAlertCircle}"
                           Foreground="{DynamicResource DangerBrush}" />
            <TextBlock Text="{TemplateBinding Error}"
                       FontSize="{DynamicResource TextXs}"
                       Foreground="{DynamicResource DangerBrush}"
                       TextWrapping="Wrap" />
          </StackPanel>
        </StackPanel>
      </ControlTemplate>
    </Setter>

    <!-- En erreur : le message remplace l'aide, il ne s'y ajoute pas. -->
    <Style Selector="^:erreur /template/ TextBlock#PART_Aide">
      <Setter Property="IsVisible" Value="False" />
    </Style>
    <Style Selector="^:erreur /template/ StackPanel#PART_Erreur">
      <Setter Property="IsVisible" Value="True" />
    </Style>
  </ControlTheme>

  <ControlTheme x:Key="{x:Type TextBox}" TargetType="TextBox">
    <Setter Property="Height" Value="{DynamicResource ControlH}" />
    <Setter Property="Padding" Value="12,0" />
    <Setter Property="Background" Value="{DynamicResource SurfaceBrush}" />
    <Setter Property="BorderBrush" Value="{DynamicResource LineStrongBrush}" />
    <Setter Property="BorderThickness" Value="1" />
    <Setter Property="CornerRadius" Value="{DynamicResource RadiusControl}" />
    <Setter Property="FontSize" Value="{DynamicResource TextBase}" />
    <Setter Property="Foreground" Value="{DynamicResource InkBrush}" />
    <Setter Property="VerticalContentAlignment" Value="Center" />
    <Setter Property="Template">
      <ControlTemplate>
        <Border Background="{TemplateBinding Background}"
                BorderBrush="{TemplateBinding BorderBrush}"
                BorderThickness="{TemplateBinding BorderThickness}"
                CornerRadius="{TemplateBinding CornerRadius}">
          <Panel>
            <TextBlock Name="PART_Watermark"
                       Text="{TemplateBinding Watermark}"
                       Margin="{TemplateBinding Padding}"
                       Foreground="{DynamicResource InkFaintBrush}"
                       VerticalAlignment="{TemplateBinding VerticalContentAlignment}"
                       IsVisible="{TemplateBinding Text, Converter={x:Static StringConverters.IsNullOrEmpty}}" />
            <TextPresenter Name="PART_TextPresenter"
                           Text="{TemplateBinding Text, Mode=TwoWay}"
                           CaretIndex="{TemplateBinding CaretIndex}"
                           SelectionStart="{TemplateBinding SelectionStart}"
                           SelectionEnd="{TemplateBinding SelectionEnd}"
                           Margin="{TemplateBinding Padding}"
                           VerticalAlignment="{TemplateBinding VerticalContentAlignment}" />
          </Panel>
        </Border>
      </ControlTemplate>
    </Setter>

    <Style Selector="^.multiline">
      <Setter Property="Height" Value="NaN" />
      <Setter Property="MinHeight" Value="{DynamicResource Space24}" />
      <Setter Property="Padding" Value="12,8" />
      <Setter Property="VerticalContentAlignment" Value="Top" />
      <Setter Property="AcceptsReturn" Value="True" />
      <Setter Property="TextWrapping" Value="Wrap" />
    </Style>

    <Style Selector="^:pointerover">
      <Setter Property="BorderBrush" Value="{DynamicResource InkFaintBrush}" />
    </Style>

    <Style Selector="^:focus">
      <Setter Property="BorderBrush" Value="{DynamicResource Sage600Brush}" />
    </Style>

    <Style Selector="^:disabled">
      <Setter Property="Background" Value="{DynamicResource DisabledBgBrush}" />
      <Setter Property="Foreground" Value="{DynamicResource DisabledInkBrush}" />
    </Style>
  </ControlTheme>

  <!-- Un champ loge dans un Field en erreur rougit sa bordure. Ce Style vit
       hors du ControlTheme parce qu'il regarde un ancetre. -->
  <Style Selector="controls|Field:erreur TextBox">
    <Setter Property="BorderBrush" Value="{DynamicResource DangerBrush}" />
  </Style>
</ResourceDictionary>
```

**Le `ControlTheme` de `ComboBox` suit exactement les mêmes valeurs**, plus deux différences que le CSS énonce en `:293-296` : le padding droit passe à `Space8` (32) pour laisser place au chevron, et un `Icon` portant `IconChevronDown` en `InkFaintBrush` se pose à droite, à `Space3` du bord, sans capter le pointeur. Écrire ce `ControlTheme` sur le même modèle que celui de `TextBox`.

**Un `<Style>` ne peut pas vivre dans un `ResourceDictionary`.** Le dernier bloc ci-dessus est un `Style` à sélecteur, pas une ressource à clé — il doit donc partir dans un fichier `<Styles>` déclaré via `Application.Styles`, comme `Text.axaml`. Adapter la structure des fichiers en conséquence et le rapporter : c'est une correction de mon plan, pas une liberté prise.

- [ ] **Step 5: Déclarer le dictionnaire**

Dans `App.axaml`, après `Button.axaml` :

```xml
                <ResourceInclude Source="avares://GenieSoft.Client/Resources/Controls/Champs.axaml" />
```

- [ ] **Step 6: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`

Expected: 238 + 8 = 246 réussis, 0 échec, build à 0 avertissement.

- [ ] **Step 7: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Controls/Field.cs \
        src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Champs.axaml \
        src/GenieSoft.Client/GenieSoft.Client/App.axaml \
        src/GenieSoft.Client/GenieSoft.Client.Tests/ChampsTests.cs
git commit -m "Porte les champs de saisie et leur habillage"
```

---

### Task 5: Cases, boutons radio et interrupteurs

La §6 de `design-system.css`, seconde moitié (`:298-320`). Trois contrôles de sélection, tous existants dans Avalonia — on ne fait que les rhabiller.

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Selection.axaml`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/App.axaml`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/SelectionTests.cs`

**Interfaces:**
- Consumes: `CheckboxSize`=18, `SwitchW`=40, `SwitchH`=24, `SwitchThumb`=18, `TapTarget`=44, `Space2`=8, `RadiusXs`, `RadiusPill`, `SurfaceBrush`, `LineBrush`, `LineStrongBrush`, `Sage600Brush`, `PaperBrush`, `DisabledBgBrush`, `FocusRingBrush`, `ShadowFloat`, `DurationBase`, `EaseStandard`, `IconCheck`
- Produces: les `ControlTheme` de `CheckBox`, `RadioButton` et `ToggleSwitch`

**Valeurs relevées dans le CSS :**

| Élément | Taille | Bordure | Rayon | Coché |
|---|---|---|---|---|
| `.checkbox` | `CheckboxSize` (18) | 1,5 px `LineStrongBrush` | `RadiusXs` | fond et bordure `Sage600Brush`, coche `PaperBrush` |
| `.radio` | `CheckboxSize` (18) | 1,5 px `LineStrongBrush` | `RadiusPill` | fond et bordure `Sage600Brush`, pastille 7 px `PaperBrush` |
| `.switch` | `SwitchW`×`SwitchH` (40×24) | — | `RadiusPill` | rail `Sage600Brush` |
| `.switch-thumb` | `SwitchThumb` (18) | — | rond | décalé de `SwitchW − SwitchThumb − 6` = **16** |

Désactivés : fond `DisabledBgBrush`, bordure `LineBrush` pour la case et le radio ; rail `DisabledBgBrush` pour l'interrupteur.

**Trois constantes que le CSS écrit en dur** et qu'il faut recopier avec leur ligne d'origine en commentaire : l'épaisseur de bordure **1,5 px** (`:302`), la pastille du radio **7 px** (`:309`), et le retrait du pouce **3 px** de chaque bord (`:314`). Elles n'ont pas de token.

**La coche.** Le CSS la dessine avec un rectangle de 5×9 dont on ne garde que deux côtés, pivoté de 45° (`:308`). En Avalonia, employer l'icône `IconCheck` déjà générée par P1 plutôt que de reproduire ce bricolage CSS : c'est la même forme, elle est déjà testée, et elle évite une géométrie inventée. Le rapporter comme un écart assumé.

**Le pouce de l'interrupteur porte `ShadowFloat`** (`:315`) — c'est la seule ombre de tout ce plan.

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/SelectionTests.cs` :

```csharp
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Xunit;

namespace GenieSoft.Client.Tests;

public class SelectionTests
{
    private static Window Montrer(Control contenu)
    {
        var fenetre = new Window { Width = 200, Height = 120, Content = contenu };
        fenetre.Show();
        fenetre.Measure(new Size(200, 120));
        fenetre.Arrange(new Rect(0, 0, 200, 120));
        return fenetre;
    }

    private static Color CouleurDeRessource(string cle)
    {
        Assert.True(
            Application.Current!.TryGetResource(
                cle, Application.Current.ActualThemeVariant, out var valeur),
            $"Ressource introuvable : {cle}");
        return Assert.IsType<ISolidColorBrush>(valeur, exactMatch: false).Color;
    }

    // design-system.css:299 — la case et le radio font 18x18. La rangee qui
    // les porte fait au moins 44 (--tap-target), mais la boite elle-meme non :
    // ne pas confondre les deux.
    [AvaloniaFact]
    public void LaCaseFaitDixHuitPixels()
    {
        var case_ = new CheckBox();
        Montrer(case_);
        var boite = case_.GetVisualDescendants().OfType<Border>()
            .FirstOrDefault(b => Math.Abs(b.Bounds.Width - 18) < 1.5);
        Assert.True(boite is not null,
            "Aucune boite de 18 px trouvee dans le gabarit de la case.");
    }

    // design-system.css:311 — l'interrupteur fait 40x24.
    [AvaloniaFact]
    public void LInterrupteurFaitQuaranteParVingtQuatre()
    {
        var interrupteur = new ToggleSwitch();
        Montrer(interrupteur);
        Assert.Equal(40d, interrupteur.Bounds.Width, 1);
        Assert.Equal(24d, interrupteur.Bounds.Height, 1);
    }

    // Coche ou non, la difference doit se VOIR : un gabarit qui oublierait
    // l'etat coche laisserait les deux captures identiques.
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void LaCaseCocheeSePeintEnPrimaire(bool cochee)
    {
        var case_ = new CheckBox { IsChecked = cochee };
        var fenetre = Montrer(case_);
        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        // Coin superieur gauche de la boite, a l'interieur de la bordure.
        var pixel = CaptureHeadless.Pixel(image!, 5, 5);
        var attendu = cochee
            ? CouleurDeRessource("Sage600Brush")
            : CouleurDeRessource("SurfaceBrush");
        Assert.Equal(attendu, pixel);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void LeRailDeLInterrupteurChangeAvecSonEtat(bool actif)
    {
        var interrupteur = new ToggleSwitch { IsChecked = actif };
        var fenetre = Montrer(interrupteur);
        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        // Extremite droite du rail : vide quand l'interrupteur est au repos
        // (le pouce est a gauche), donc on y lit la couleur du rail seul.
        var pixel = CaptureHeadless.Pixel(image!, 34, 12);
        var attendu = actif
            ? CouleurDeRessource("Sage600Brush")
            : CouleurDeRessource("LineStrongBrush");
        Assert.Equal(attendu, pixel);
    }

    // design-system.css:316 — le pouce se decale de --switch-w moins
    // --switch-thumb moins 6, soit 16 exactement.
    [AvaloniaFact]
    public void LePouceSeDecaleDeSeize()
    {
        var interrupteur = new ToggleSwitch { IsChecked = true };
        var fenetre = Montrer(interrupteur);
        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        // A droite, le pouce (clair) doit occuper la place ; a gauche, le
        // rail teinte doit etre visible.
        var droite = CaptureHeadless.Pixel(image!, 30, 12);
        var gauche = CaptureHeadless.Pixel(image!, 6, 12);
        Assert.NotEqual(gauche, droite);
        Assert.Equal(CouleurDeRessource("SurfaceBrush"), droite);
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~SelectionTests"`

Expected: ÉCHEC — les contrôles portent encore les dimensions du thème Fluent, pas celles de la maquette.

- [ ] **Step 3: Écrire les gabarits**

Créer `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Selection.axaml`, avec trois `ControlTheme` — `CheckBox`, `RadioButton`, `ToggleSwitch` — suivant le tableau de valeurs ci-dessus.

Points de structure :
- **Case** : une `Border` de `CheckboxSize`, bordure 1,5 px, rayon `RadiusXs`, contenant un `Icon` portant `IconCheck` en `PaperBrush`, masqué tant que `:unchecked`. La rangée entière (`ContentPresenter` compris) a une hauteur minimale de `TapTarget` et un écart de `Space2`.
- **Radio** : identique, mais rayon `RadiusPill` et, à la place de l'icône, une `Ellipse` de 7 px en `PaperBrush`.
- **Interrupteur** : un `Panel` de `SwitchW`×`SwitchH` contenant une `Border` de rail (rayon `RadiusPill`) et une `Ellipse` de pouce de `SwitchThumb`, alignée à gauche avec une marge de 3 px, portant `ShadowFloat`. L'état coché décale le pouce de 16 via un `TranslateTransform`, avec une transition de `DurationBase` et `EaseStandard`.
- **Focus** : les trois portent un anneau de 2 px `FocusRingBrush` décalé de 2 px sous `:focus-visible`.

**Vérifier avant d'écrire** que `:checked` / `:unchecked` sont bien les pseudo-classes d'Avalonia 12.1.2 pour ces trois contrôles, et que `ToggleSwitch` accepte un gabarit sans ses parties nommées par défaut. Adapter et rapporter au besoin.

- [ ] **Step 4: Déclarer le dictionnaire**

Dans `App.axaml`, après `Champs.axaml` :

```xml
                <ResourceInclude Source="avares://GenieSoft.Client/Resources/Controls/Selection.axaml" />
```

- [ ] **Step 5: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`

Expected: 246 + 8 = 254 réussis, 0 échec, build à 0 avertissement.

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Selection.axaml \
        src/GenieSoft.Client/GenieSoft.Client/App.axaml \
        src/GenieSoft.Client/GenieSoft.Client.Tests/SelectionTests.cs
git commit -m "Porte les cases, boutons radio et interrupteurs"
```

---

### Task 6: Badges et pastilles

La §7 (`design-system.css:328-350`). Deux petits contrôles : `Badge`, un statut coloré précédé d'un point ; `Chip`, une étiquette retirable.

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Controls/Badge.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Controls/Chip.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Badge.axaml`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/App.axaml`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/BadgeTests.cs`

**Interfaces:**
- Consumes: `Space1`=4, `Space2`=8, `RadiusPill`, `RadiusControl`, `TextXs`, `TextSm`, `LeadingXs`, `WeightMedium`, `IconXs`, `IconX`, et les couples teinte/texte : `SuccessTintBrush`/`SuccessBrush`, `WarnTintBrush`/`WarnBrush`, `DangerTintBrush`/`DangerBrush`, `InfoTintBrush`/`InfoBrush`, `SurfaceSunkenBrush`/`InkMutedBrush`, `HoneyTintBrush`/`HoneyInkBrush`, `SageTintBrush`/`Sage700Brush`
- Produces: les contrôles `Badge` (propriété `Content`) et `Chip` (propriétés `Content`, `IsRemovable`, événement `Retire`)

**Les six variantes de badge**, relevées dans `:334-340` :

| Classe CSS | Classe Avalonia | Fond | Texte |
|---|---|---|---|
| `.badge--success` | `success` | `SuccessTintBrush` | `SuccessBrush` |
| `.badge--warn` | `warn` | `WarnTintBrush` | `WarnBrush` |
| `.badge--danger` | `danger` | `DangerTintBrush` | `DangerBrush` |
| `.badge--info` | `info` | `InfoTintBrush` | `InfoBrush` |
| `.badge--neutral` | `neutral` | `SurfaceSunkenBrush` | `InkMutedBrush` |
| `.badge--honey` | `honey` | `HoneyTintBrush` | `HoneyInkBrush` |

**Le point du badge fait 6 px et prend la couleur du texte** (`:333`, `background: currentColor`). Il n'a pas de token : 6 px est écrit en dur dans le CSS, à recopier avec sa ligne. Comme il suit `currentColor`, il se lie à `Foreground` et ne se colore pas variante par variante.

**Le padding vertical du badge est de 2 px** (`:331`), pas un token non plus.

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/BadgeTests.cs` :

```csharp
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using GenieSoft.Client.Controls;
using Xunit;

namespace GenieSoft.Client.Tests;

public class BadgeTests
{
    private static Window Montrer(Control contenu)
    {
        var fenetre = new Window { Width = 300, Height = 100, Content = contenu };
        fenetre.Show();
        fenetre.Measure(new Size(300, 100));
        fenetre.Arrange(new Rect(0, 0, 300, 100));
        return fenetre;
    }

    private static Color CouleurDeRessource(string cle)
    {
        Assert.True(
            Application.Current!.TryGetResource(
                cle, Application.Current.ActualThemeVariant, out var valeur),
            $"Ressource introuvable : {cle}");
        return Assert.IsType<ISolidColorBrush>(valeur, exactMatch: false).Color;
    }

    // Les six variantes, relevees dans design-system.css:334-340.
    [AvaloniaTheory]
    [InlineData("success", "SuccessTintBrush", "SuccessBrush")]
    [InlineData("warn", "WarnTintBrush", "WarnBrush")]
    [InlineData("danger", "DangerTintBrush", "DangerBrush")]
    [InlineData("info", "InfoTintBrush", "InfoBrush")]
    [InlineData("neutral", "SurfaceSunkenBrush", "InkMutedBrush")]
    [InlineData("honey", "HoneyTintBrush", "HoneyInkBrush")]
    public void ChaqueVarianteDeBadgePorteSonCoupleDeCouleurs(
        string classe, string cleFond, string cleTexte)
    {
        var badge = new Badge { Content = "Inscrit", Classes = { classe } };
        Montrer(badge);

        var fond = Assert.IsType<ISolidColorBrush>(badge.Background, exactMatch: false);
        var texte = Assert.IsType<ISolidColorBrush>(badge.Foreground, exactMatch: false);

        Assert.Equal(CouleurDeRessource(cleFond), fond.Color);
        Assert.Equal(CouleurDeRessource(cleTexte), texte.Color);
    }

    // Le point precede TOUJOURS le libelle et prend la couleur du texte
    // (design-system.css:333, background: currentColor). Un point qui
    // resterait noir passerait un test de simple presence.
    [AvaloniaFact]
    public void LePointDuBadgeSuitLaCouleurDuTexte()
    {
        var badge = new Badge { Content = "Inscrit", Classes = { "danger" } };
        var fenetre = Montrer(badge);
        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        // Le badge est cale en haut a gauche ; le point est le premier
        // element, a environ 8 px du bord gauche et a mi-hauteur.
        var hauteur = (int)(badge.Bounds.Height / 2);
        var pointTrouve = Enumerable.Range(4, 12)
            .Any(x => CaptureHeadless.Pixel(image!, x, hauteur)
                      == CouleurDeRessource("DangerBrush"));

        Assert.True(pointTrouve,
            "Aucun pixel a la couleur du texte dans la zone du point : le point " +
            "du badge ne suit pas currentColor.");
    }

    // Le chip retirable montre sa croix ; le chip simple ne la montre pas.
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void LaCroixDuChipNApparaitQueSilEstRetirable(bool retirable)
    {
        var chip = new Chip { Content = "Mathématiques", IsRemovable = retirable };
        Montrer(chip);

        var croix = chip.GetVisualDescendants().OfType<Button>()
            .Where(b => b.IsVisible).ToList();

        if (retirable) Assert.Single(croix);
        else Assert.Empty(croix);
    }

    // Retirer doit prevenir : sans evenement, le chip est decoratif.
    [AvaloniaFact]
    public void LeChipPrevientQuandOnLeRetire()
    {
        var chip = new Chip { Content = "Mathématiques", IsRemovable = true };
        Montrer(chip);

        var prevenu = false;
        chip.Retire += (_, _) => prevenu = true;

        var croix = chip.GetVisualDescendants().OfType<Button>().Single();
        croix.Command?.Execute(null);
        if (!prevenu) croix.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));

        Assert.True(prevenu, "L'evenement Retire n'a pas ete leve.");
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~BadgeTests"`

Expected: ÉCHEC de compilation — `Badge` et `Chip` n'existent pas.

- [ ] **Step 3: Écrire les deux contrôles**

`Badge.cs` est un `TemplatedControl` avec une seule propriété `Content` marquée `[Content]`, de type `object?`. Aucune propriété de variante : les six variantes sont des classes de style.

`Chip.cs` est un `TemplatedControl` avec `Content` (`[Content]`, `object?`), `IsRemovable` (`bool`, défaut faux) et un événement `Retire` de type `EventHandler<RoutedEventArgs>` levé quand on clique la croix. Exposer aussi une propriété `PseudoClasses` mise à jour sur `IsRemovable` si le gabarit en a besoin.

- [ ] **Step 4: Écrire les gabarits**

Créer `Resources/Controls/Badge.axaml` avec les `ControlTheme` de `Badge` et `Chip`.

- **Badge** : `Border` au rayon `RadiusPill`, padding `2,8`, contenant un `StackPanel` horizontal d'écart `Space1` : une `Ellipse` de 6 px liée à `Foreground`, puis un `ContentPresenter` en `TextXs` / `LeadingXs` / `WeightMedium`. Les six variantes sont six `Style Selector="^.success"` etc., chacun posant `Background` et `Foreground`.
- **Chip** : `Border` au rayon `RadiusControl`, padding `Space1,Space2`, fond `SageTintBrush`, texte `Sage700Brush`, `TextSm`, `WeightMedium` ; à droite un `Button` de classe `ghost icon sm` portant `IconX` en taille `IconXs`, visible seulement si `IsRemovable`, dont le survol passe en `DangerBrush` (`design-system.css:348`).

- [ ] **Step 5: Déclarer le dictionnaire, lancer, committer**

Dans `App.axaml`, après `Selection.axaml` :

```xml
                <ResourceInclude Source="avares://GenieSoft.Client/Resources/Controls/Badge.axaml" />
```

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`
Expected: 254 + 11 = 265 réussis, 0 échec, build à 0 avertissement.

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Controls/Badge.cs \
        src/GenieSoft.Client/GenieSoft.Client/Controls/Chip.cs \
        src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Badge.axaml \
        src/GenieSoft.Client/GenieSoft.Client/App.axaml \
        src/GenieSoft.Client/GenieSoft.Client.Tests/BadgeTests.cs
git commit -m "Porte les badges de statut et les pastilles retirables"
```

---

### Task 7: Les onglets

La §10 (`design-system.css:545-553`) — trois classes seulement, mais un détail de dessin qui se rate facilement.

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Onglets.axaml`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/App.axaml`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/OngletsTests.cs`

**Interfaces:**
- Consumes: `Space1`=4, `Space3`=12, `Space4`=16, `Space6`=24, `TextBase`, `WeightMedium`, `LineBrush`, `InkBrush`, `InkMutedBrush`, `Sage600Brush`, `Sage700Brush`
- Produces: les `ControlTheme` de `TabControl` et `TabItem`

**Le détail qui se rate.** La barre d'onglets porte un filet gris de 1 px en bas (`LineBrush`), et l'onglet actif porte un trait de 2 px en `Sage600Brush` — mais le CSS remonte l'onglet de 1 px (`margin-bottom: -1px`, `:549`) pour que son trait **recouvre** le filet au lieu de se poser dessous. Sans ce recouvrement, on voit deux traits superposés sous l'onglet actif au lieu d'un seul. C'est ce que le test vérifie.

L'onglet actif prend `Sage700Brush` pour son texte et `Sage600Brush` pour son trait — deux verts différents, ce n'est pas une erreur.

- [ ] **Step 1: Écrire le test qui échoue**

```csharp
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Xunit;

namespace GenieSoft.Client.Tests;

public class OngletsTests
{
    private static (TabControl onglets, Window fenetre) Construire()
    {
        var onglets = new TabControl
        {
            Items =
            {
                new TabItem { Header = "Informations", Content = new TextBlock { Text = "un" } },
                new TabItem { Header = "Scolarité", Content = new TextBlock { Text = "deux" } },
            },
        };
        var fenetre = new Window { Width = 400, Height = 200, Content = onglets };
        fenetre.Show();
        fenetre.Measure(new Size(400, 200));
        fenetre.Arrange(new Rect(0, 0, 400, 200));
        return (onglets, fenetre);
    }

    private static Color CouleurDeRessource(string cle)
    {
        Assert.True(
            Application.Current!.TryGetResource(
                cle, Application.Current.ActualThemeVariant, out var valeur),
            $"Ressource introuvable : {cle}");
        return Assert.IsType<ISolidColorBrush>(valeur, exactMatch: false).Color;
    }

    // design-system.css:553 — le texte de l'onglet actif est en sage-700,
    // celui des autres en ink-muted. Deux verts differents pour texte et
    // trait, ce n'est pas une erreur de transcription.
    [AvaloniaFact]
    public void LOngletActifSeDistingueDesAutres()
    {
        var (onglets, _) = Construire();
        var entetes = onglets.GetVisualDescendants().OfType<TabItem>().ToList();
        Assert.Equal(2, entetes.Count);

        var actif = Assert.IsType<ISolidColorBrush>(entetes[0].Foreground, exactMatch: false);
        var inactif = Assert.IsType<ISolidColorBrush>(entetes[1].Foreground, exactMatch: false);

        Assert.Equal(CouleurDeRessource("Sage700Brush"), actif.Color);
        Assert.Equal(CouleurDeRessource("InkMutedBrush"), inactif.Color);
    }

    // Le trait de l'onglet actif RECOUVRE le filet de la barre : sous
    // l'onglet actif on doit lire du sage, jamais du gris. C'est le
    // margin-bottom negatif de design-system.css:549.
    [AvaloniaFact]
    public void LeTraitDeLOngletActifRecouvreLeFiletDeLaBarre()
    {
        var (onglets, fenetre) = Construire();
        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        var premier = onglets.GetVisualDescendants().OfType<TabItem>().First();
        var basDeLOnglet = (int)Math.Round(premier.Bounds.Bottom) - 1;
        var milieuX = (int)Math.Round(premier.Bounds.Center.X);

        var pixel = CaptureHeadless.Pixel(image!, milieuX, basDeLOnglet);
        Assert.Equal(CouleurDeRessource("Sage600Brush"), pixel);
    }

    // Et hors de l'onglet actif, le filet gris doit bien etre la : sinon le
    // test precedent passerait aussi avec une barre sans filet du tout.
    [AvaloniaFact]
    public void LeFiletGrisCourtSousLaBarreEnDehorsDeLOngletActif()
    {
        var (onglets, fenetre) = Construire();
        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        var premier = onglets.GetVisualDescendants().OfType<TabItem>().First();
        var basDeLaBarre = (int)Math.Round(premier.Bounds.Bottom) - 1;

        var pixel = CaptureHeadless.Pixel(image!, 380, basDeLaBarre);
        Assert.Equal(CouleurDeRessource("LineBrush"), pixel);
    }
}
```

- [ ] **Step 2: Lancer, écrire le gabarit, relancer**

`TabControl` : bande d'en-têtes horizontale, écart `Space4`, filet bas de 1 px `LineBrush`, marge basse `Space6`, sans fond ni bordure propres.
`TabItem` : padding `Space3` vertical et `Space1` horizontal, marge basse de −1 px, trait bas de 2 px transparent au repos, `TextBase`, `WeightMedium`, `InkMutedBrush` ; survol `InkBrush` ; sélectionné `Sage700Brush` avec trait `Sage600Brush`.

**Vérifier avant d'écrire** que la marge négative se comporte comme en CSS sous Avalonia — si le recouvrement ne se produit pas, obtenir le même résultat autrement (par exemple en dessinant le filet dans le gabarit de la bande plutôt qu'en bordure) et rapporter le choix. L'exigence est le pixel, pas la technique.

Expected après implémentation : 265 + 3 = 268 réussis, 0 échec, build à 0 avertissement.

- [ ] **Step 3: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Onglets.axaml \
        src/GenieSoft.Client/GenieSoft.Client/App.axaml \
        src/GenieSoft.Client/GenieSoft.Client.Tests/OngletsTests.cs
git commit -m "Porte les onglets et le recouvrement du filet"
```

---

### Task 8: Les états système

La §12 (`design-system.css:595-638`) : ce que montre un écran quand il n'a rien à montrer, ou qu'il attend, ou qu'il refuse.

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Controls/Banner.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Controls/EmptyState.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Controls/LimitState.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Controls/Skeleton.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/EtatsSysteme.axaml`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/App.axaml`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/EtatsSystemeTests.cs`

**Interfaces:**
- Consumes: `Spinner` (tâche 3) ; `Icon2Xl`=48, `IconLg`=24, `Avatar2Xl`=96, `AvatarSm`=24, `EmptyMax`=360, `Space2`, `Space3`, `Space4`, `Space6`, `Space16`=64, `RadiusCard`, `RadiusControl`, `RadiusXs`, `RadiusPill`, `TextSm`, `TextMd`, `TextBase`, `TextLg`, `LeadingLg`, `LeadingBase`, `WeightSemibold`, `SurfaceSunkenBrush`, `InkBrush`, `InkMutedBrush`, `InkFaintBrush`, et les couples teinte/texte de `warn`, `danger`, `info`, `success`
- Produces: les contrôles `Banner`, `EmptyState`, `LimitState`, `Skeleton`

**Ce que chaque contrôle porte :**

| Contrôle | Propriétés | Classes de variante |
|---|---|---|
| `Banner` | `Title` (string?), `Text` (string?), `Icon` (`Geometry?`) | `warn`, `danger`, `info`, `success` |
| `EmptyState` | `Icon` (`Geometry?`), `Title`, `Text`, `Actions` (`object?`) | — |
| `LimitState` | `Icon` (`Geometry?`), `Title`, `Text`, `Actions`, `Meta` (`object?`) | `danger`, `warn`, `info` sur la pastille |
| `Skeleton` | — (dimensions posées par classes) | `avatar`, `line`, `line-name`, `line-sub`, `line-sm`, `line-md`, `pill` |

**`EmptyState` et `LimitState` ne sont pas la même chose**, et le CSS le dit en commentaire (`:610-611`) : `EmptyState` s'emploie **à l'intérieur d'une liste** qui ne renvoie rien ; `LimitState` interrompt **la page entière** (erreur, accès refusé). Ne pas fusionner les deux au motif qu'ils se ressemblent — ils diffèrent par la taille de la pastille (48 contre 96), par la graisse du titre et par la présence d'une zone `Meta`.

**Le squelette pulse en opacité, il ne balaie pas.** Le spec l'interdit explicitement (§12) et le CSS le redit (`:600-601`) : pas de dégradé qui glisse — non portable en Avalonia — mais un aplat `SurfaceSunkenBrush` dont l'opacité oscille de 1 à 0,55 en 1,1 s, avec `EaseStandard`, en aller-retour. La durée 1,1 s est écrite en dur dans le CSS et n'a pas de token.

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/EtatsSystemeTests.cs` couvrant :

1. **Les quatre variantes de `Banner`** portent bien leur couple teinte/texte — même forme de théorie que `BadgeTests`, avec les clés `WarnTintBrush`/`WarnBrush`, `DangerTintBrush`/`DangerBrush`, `InfoTintBrush`/`InfoBrush`, `SuccessTintBrush`/`SuccessBrush`.
2. **`EmptyState` affiche ses trois parties** — icône, titre, texte — et son texte est borné à `EmptyMax` (360) : construire un `EmptyState` avec un texte très long dans une fenêtre de 900 px de large et vérifier que la largeur rendue du texte ne dépasse pas 360.
3. **La pastille de `LimitState` fait 96 px** et son icône interne 24 — vérifier les deux, parce que confondre `Icon2Xl` (48, celui d'`EmptyState`) avec `Avatar2Xl` (96) est l'erreur naturelle.
4. **`Skeleton` pulse** : capturer deux images à deux instants de l'animation et vérifier que la couleur du bloc a changé. Si le rendu headless ne fait pas avancer les animations, **le dire dans le rapport et vérifier autrement** — par exemple que l'animation est bien déclarée sur le contrôle — plutôt que d'écrire une assertion qui ne peut pas échouer.
5. **`Skeleton` ne balaie pas** : son fond doit être un `SolidColorBrush`, jamais un `LinearGradientBrush`. Une assertion de type suffit et elle est décisive.

- [ ] **Step 2: Écrire les quatre contrôles et leurs gabarits**

Chaque contrôle est un `TemplatedControl` avec les propriétés du tableau ci-dessus. Les gabarits suivent les valeurs du CSS :

- **`Banner`** : `Border` rayon `RadiusCard`, padding `Space3` vertical / `Space4` horizontal, `TextSm` ; en ligne : icône alignée en haut, puis une colonne titre + texte occupant le reste. Le titre est en `WeightSemibold` avec 2 px sous lui (`:607`).
- **`EmptyState`** : colonne centrée, écart `Space3`, padding `Space16` vertical / `Space6` horizontal, texte en `InkMutedBrush` ; icône `Icon2Xl` en `InkFaintBrush` ; titre `TextMd` `WeightSemibold` `InkBrush` ; texte `TextSm` borné à `EmptyMax`.
- **`LimitState`** : colonne centrée bornée à `EmptyMax`, écart `Space3`, padding `Space16`/`Space6` ; pastille ronde `Avatar2Xl` au rayon `RadiusPill` contenant un `Icon` de `IconLg`, teintée par variante ; titre `TextLg`/`LeadingLg`/`WeightSemibold` ; texte `TextBase`/`LeadingBase`/`InkMutedBrush` ; une rangée d'actions d'écart `Space2` et une zone `Meta` à `Space4` en dessous.
- **`Skeleton`** : `Border` fond `SurfaceSunkenBrush`, rayon `RadiusControl`, avec l'animation d'opacité décrite plus haut. Les classes fixent les dimensions : `avatar` → `AvatarSm` carré au rayon `RadiusPill` ; `line` → hauteur 10 px, rayon `RadiusXs` ; `line-name` → largeur 120 ; `line-sub` → largeur 90, hauteur 8 ; `line-sm` → 50 ; `line-md` → 80 ; `pill` → 64×20 au rayon `RadiusPill`. Ces largeurs sont écrites en dur dans le CSS (`:632-638`) et se recopient avec leur ligne.

- [ ] **Step 3: Déclarer, lancer, committer**

Dans `App.axaml`, après `Badge.axaml` :

```xml
                <ResourceInclude Source="avares://GenieSoft.Client/Resources/Controls/EtatsSysteme.axaml" />
```

Expected : 268 + 12 = 280 réussis environ (le compte exact dépend du nombre de cas écrits à l'étape 1), 0 échec, build à 0 avertissement.

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Controls/Banner.cs \
        src/GenieSoft.Client/GenieSoft.Client/Controls/EmptyState.cs \
        src/GenieSoft.Client/GenieSoft.Client/Controls/LimitState.cs \
        src/GenieSoft.Client/GenieSoft.Client/Controls/Skeleton.cs \
        src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/EtatsSysteme.axaml \
        src/GenieSoft.Client/GenieSoft.Client/App.axaml \
        src/GenieSoft.Client/GenieSoft.Client.Tests/EtatsSystemeTests.cs
git commit -m "Porte les états système : bandeau, vide, interruption, squelette"
```

---

### Task 9: L'en-tête de page et le fil d'Ariane

La §4 (`design-system.css:189-208`). Le cadre commun à tous les écrans : titre, surtitre, fil d'Ariane, actions à droite.

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Controls/PageHeader.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Controls/Breadcrumb.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/EnTetePage.axaml`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/App.axaml`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/EnTetePageTests.cs`

**Interfaces:**
- Consumes: `ContentMax`=1280, `Space1`, `Space2`, `Space4`, `Space6`, `Space8`=32, `Space24`=96, `TextSm`, `TextXl`, `WeightMedium`, `InkBrush`, `InkMutedBrush`, `InkFaintBrush`, `Sage600Brush`, `IconXs`, `IconChevronRight`
- Produces: `PageHeader` — propriétés `Title` (string?), `Eyebrow` (object?), `Actions` (object?) ; `Breadcrumb` — propriété `Items` (`IEnumerable<BreadcrumbItem>`), et l'enregistrement `BreadcrumbItem(string Texte, bool EstCourant)`

**Valeurs :** le bloc de page est borné à `ContentMax`, centré, avec un padding de `Space6` en haut, `Space8` sur les côtés et `Space24` en bas (`:191-195`). L'en-tête aligne son texte à gauche et ses actions à droite, alignés en haut, écart `Space4`, marge basse `Space6`. Le surtitre est une rangée d'écart `Space2` en `TextSm`/`InkMutedBrush`, suivie de `Space1`.

**Le fil d'Ariane** (`:204-208`) : rangée d'écart `Space1`, `TextSm`, `InkMutedBrush`, marge basse `Space2` ; séparateurs `IconChevronRight` en `IconXs`/`InkFaintBrush` ; les maillons cliquables sont en `InkMutedBrush` et passent à `Sage600Brush` au survol ; **le dernier maillon n'est pas un lien** — il est en `InkBrush` et `WeightMedium`, et ne réagit pas au survol.

- [ ] **Step 1: Écrire le test qui échoue**

Le test doit couvrir, au minimum :
1. Le titre s'affiche en `TextXl` (classe de texte `page-title` de la tâche 2 — le réutiliser plutôt que de reposer les valeurs).
2. Un fil d'Ariane de trois maillons produit **deux** séparateurs, pas trois — l'erreur naturelle est d'en mettre un après chaque maillon, y compris le dernier.
3. Le dernier maillon est en `InkBrush` et `WeightMedium`, les autres en `InkMutedBrush` — un test qui ne vérifierait que la présence des textes ne verrait pas cette différence, qui est tout l'intérêt du composant.
4. Les actions se rangent à droite : la position de leur bord droit doit coïncider avec celle de l'en-tête, à un pixel près.

- [ ] **Step 2: Écrire les contrôles et le gabarit, lancer, committer**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Controls/PageHeader.cs \
        src/GenieSoft.Client/GenieSoft.Client/Controls/Breadcrumb.cs \
        src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/EnTetePage.axaml \
        src/GenieSoft.Client/GenieSoft.Client/App.axaml \
        src/GenieSoft.Client/GenieSoft.Client.Tests/EnTetePageTests.cs
git commit -m "Porte l'en-tête de page et le fil d'Ariane"
```

---

### Task 10: Le catalogue de composants et son export d'images

La porte de sortie du plan, et le livrable que le partenaire humain regarde. Le spec l'appelle « le livrable le plus rentable du projet » : il prouve la fidélité des composants sans ouvrir un écran métier, et devient la référence de non-régression pour tout ce qui suivra.

**Un composant n'est pas prouvé par son état au repos.** Un bouton qui s'affiche correctement mais dont l'état désactivé est faux ne se verra qu'au moment où un utilisateur tombe dessus. Le catalogue montre donc **chaque composant dans chacun de ses états**, côte à côte, pour que l'écart saute aux yeux.

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Views/CatalogueComposantsView.axaml`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Views/CatalogueComposantsView.axaml.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/CatalogueComposantsViewModel.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Views/MainView.axaml`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/CatalogueComposantsTests.cs`

**Interfaces:**
- Consumes: tous les composants des tâches 2 à 9 ; `CaptureHeadless.Pixel` et `CaptureHeadless.NombreDeCouleurs` (P1)
- Produces: `galerie-composants-light.png` et `galerie-composants-dark.png` dans le dossier temporaire du système

**Les sections du catalogue, et les états que chacune doit montrer :**

| Section | États montrés |
|---|---|
| Boutons | 4 variantes × (repos, désactivé, en chargement) + la taille `sm` + la variante icône, seule et en `sm` |
| Champs | vide avec invite, rempli, focus, désactivé, en erreur, multiligne, liste déroulante |
| Habillage de champ | libellé seul, avec obligation, avec aide, avec erreur |
| Sélection | case non cochée / cochée / désactivée ; radio non coché / coché / désactivé ; interrupteur au repos / actif / désactivé |
| Badges | les 6 variantes |
| Pastilles | simple et retirable |
| Onglets | une barre de 3 onglets, le premier actif |
| Bandeaux | les 4 variantes, avec titre et texte |
| Vide et interruption | un `EmptyState` ; les 3 variantes de `LimitState` |
| Chargement | le rouet aux deux tailles ; les 7 formes de squelette |
| En-tête de page | un en-tête avec surtitre, titre, fil d'Ariane de 3 maillons et 2 actions |

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/CatalogueComposantsTests.cs` :

```csharp
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Views;
using Xunit;

namespace GenieSoft.Client.Tests;

public class CatalogueComposantsTests
{
    private static string DossierSortie()
    {
        var dossier = Path.Combine(Path.GetTempPath(), "geniesoft-catalogue");
        Directory.CreateDirectory(dossier);
        return dossier;
    }

    private static (CatalogueComposantsView vue, Window fenetre) Construire(ThemeVariant variante)
    {
        Application.Current!.RequestedThemeVariant = variante;

        var vue = new CatalogueComposantsView();
        var fenetre = new Window { Width = 1280, Height = 100, Content = vue };
        fenetre.Show();

        // Meme mecanique que la galerie de tokens de P1 : on mesure la hauteur
        // reelle du contenu defilant, puis on redimensionne la fenetre, parce
        // qu'une hauteur figee coupe le bas et que SizeToContent bute sur
        // l'ecran virtuel headless plafonne a 1080 px.
        var defileur = (ScrollViewer)vue.Content!;
        var contenu = (Control)defileur.Content!;
        fenetre.Measure(new Size(1280, double.PositiveInfinity));
        var hauteur = contenu.DesiredSize.Height
                      + defileur.Padding.Top + defileur.Padding.Bottom;
        fenetre.Height = hauteur;
        fenetre.Measure(new Size(1280, hauteur));
        fenetre.Arrange(new Rect(0, 0, 1280, hauteur));

        return (vue, fenetre);
    }

    // Chaque section doit exister. Sans ce compte, une section oubliee ne se
    // verrait que si quelqu'un regarde l'image — et le but du catalogue est
    // justement de ne pas dependre de ca.
    [AvaloniaFact]
    public void LeCatalogueMontreLesOnzeSections()
    {
        var (vue, _) = Construire(ThemeVariant.Light);

        var titres = vue.GetVisualDescendants().OfType<TextBlock>()
            .Where(t => t.Classes.Contains("section-title"))
            .Select(t => t.Text)
            .ToList();

        Assert.Equal(11, titres.Count);
    }

    // Les boutons : 4 variantes x 3 etats, plus sm, icone, icone sm = 15.
    [AvaloniaFact]
    public void LaSectionDesBoutonsMontreTousLesEtats()
    {
        var (vue, _) = Construire(ThemeVariant.Light);

        var boutons = vue.GetVisualDescendants().OfType<Button>()
            .Where(b => b.Classes.Contains("primary")
                     || b.Classes.Contains("secondary")
                     || b.Classes.Contains("ghost")
                     || b.Classes.Contains("destructive"))
            .ToList();

        Assert.True(boutons.Count >= 12,
            $"Seulement {boutons.Count} boutons de variante dans le catalogue ; " +
            "les 4 variantes doivent apparaitre au repos, desactivees et en chargement.");
        Assert.Contains(boutons, b => !b.IsEnabled);
        Assert.Contains(boutons, b => b.Classes.Contains("loading"));
    }

    // Les six variantes de badge, nommement.
    [AvaloniaTheory]
    [InlineData("success")]
    [InlineData("warn")]
    [InlineData("danger")]
    [InlineData("info")]
    [InlineData("neutral")]
    [InlineData("honey")]
    public void ChaqueVarianteDeBadgeFigureAuCatalogue(string variante)
    {
        var (vue, _) = Construire(ThemeVariant.Light);

        Assert.Contains(vue.GetVisualDescendants().OfType<Badge>(),
            b => b.Classes.Contains(variante));
    }

    // Les etats de selection : coche, non coche, desactive, pour les trois
    // contröles. Un catalogue qui ne montrerait que l'etat par defaut ne
    // prouverait rien de ce qui se casse en pratique.
    [AvaloniaFact]
    public void LaSectionDeSelectionMontreLesTroisEtats()
    {
        var (vue, _) = Construire(ThemeVariant.Light);

        var cases_ = vue.GetVisualDescendants().OfType<CheckBox>().ToList();
        var interrupteurs = vue.GetVisualDescendants().OfType<ToggleSwitch>().ToList();

        Assert.Contains(cases_, c => c.IsChecked == true);
        Assert.Contains(cases_, c => c.IsChecked == false && c.IsEnabled);
        Assert.Contains(cases_, c => !c.IsEnabled);
        Assert.Contains(interrupteurs, i => i.IsChecked == true);
        Assert.Contains(interrupteurs, i => !i.IsEnabled);
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void LeCatalogueSExporteEnImage(string nomVariante)
    {
        var variante = nomVariante == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        var (_, fenetre) = Construire(variante);

        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        // La preuve du rendu est le nombre de couleurs distinctes, jamais la
        // taille du fichier : un PNG de 400 octets peut etre un rendu parfait
        // d'un aplat uniforme. Ce piege a coute une tache entiere a P1.
        Assert.True(CaptureHeadless.NombreDeCouleurs(image!) > 100,
            "Moins de 100 couleurs distinctes : le catalogue ne s'est pas peint.");

        var chemin = Path.Combine(DossierSortie(),
            $"galerie-composants-{nomVariante.ToLowerInvariant()}.png");
        image!.Save(chemin, PngBitmapEncoderOptions.Default);

        Assert.True(File.Exists(chemin));
    }

    // Les deux themes doivent produire des images DIFFERENTES. Sans cette
    // verification, un catalogue qui ignorerait la variante passerait tous
    // les tests precedents.
    [AvaloniaFact]
    public void LesDeuxThemesNeDonnentPasLaMemeImage()
    {
        var (_, clair) = Construire(ThemeVariant.Light);
        var imageClaire = clair.CaptureRenderedFrame();
        var fondClair = CaptureHeadless.Pixel(imageClaire!, 5, 5);

        var (_, sombre) = Construire(ThemeVariant.Dark);
        var imageSombre = sombre.CaptureRenderedFrame();
        var fondSombre = CaptureHeadless.Pixel(imageSombre!, 5, 5);

        Assert.NotEqual(fondClair, fondSombre);
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~CatalogueComposantsTests"`

Expected: ÉCHEC de compilation — `CatalogueComposantsView` n'existe pas.

- [ ] **Step 3: Écrire la vue et son modèle**

`CatalogueComposantsView.axaml` est un `UserControl` dont le contenu est un `ScrollViewer` sur une colonne de onze sections. Chaque section commence par un `TextBlock` de classe `section-title` portant son nom, puis dispose ses exemples en rangées enroulantes. Le fond de la vue est `PaperBrush`.

Le `ViewModel` ne porte que les données de démonstration — noms d'élèves, libellés de badges, textes de bandeaux. Il n'a pas de logique.

**Les libellés sont en français et plausibles pour le domaine** : un catalogue rempli de « Lorem ipsum » ne montre pas comment le composant se comporte avec du vrai texte. Employer des noms et des termes du contexte — « Aminata Souleymane », « Inscrit », « 6ème A », « Frais de scolarité » — comme le fait la maquette.

- [ ] **Step 4: Afficher le catalogue dans la fenêtre principale**

Dans `MainView.axaml`, remplacer le contenu par `<views:CatalogueComposantsView />` pour qu'un simple `dotnet run` montre le catalogue.

- [ ] **Step 5: Lancer les tests, regarder les images, committer**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`

Expected: toute la suite verte, build à 0 avertissement.

Les deux fichiers `galerie-composants-light.png` et `galerie-composants-dark.png` existent dans `<dossier temporaire>/geniesoft-catalogue/`. **Leur taille n'est pas un critère** — la preuve du rendu est portée par l'assertion sur le nombre de couleurs. Ces fichiers sont là pour être regardés.

**Les ouvrir et les décrire dans le rapport, section par section.** Un rapport qui dit « les fichiers ont été écrits » sans dire ce qu'ils contiennent n'a pas fait le travail de cette tâche. Signaler tout composant coupé, tout chevauchement, toute couleur qui paraît fausse, et vérifier que le thème sombre est une vraie conception sombre et non un rendu clair reteinté.

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Views/CatalogueComposantsView.axaml \
        src/GenieSoft.Client/GenieSoft.Client/Views/CatalogueComposantsView.axaml.cs \
        src/GenieSoft.Client/GenieSoft.Client/ViewModels/CatalogueComposantsViewModel.cs \
        src/GenieSoft.Client/GenieSoft.Client/Views/MainView.axaml \
        src/GenieSoft.Client/GenieSoft.Client.Tests/CatalogueComposantsTests.cs
git commit -m "Ajoute le catalogue de composants et son export dans les deux thèmes"
```

---

## Après ce plan

**Le balayage inverse est obligatoire avant de déclarer P2a fini.** P1 a montré que les rapports d'implémenteurs vérifient toujours le même sens — chaque chose écrite est-elle correcte — et que ce sens ne peut pas voir ce qu'on a oublié d'écrire. Deux familles de tokens entières ont été omises de P1 et retrouvées uniquement par le balayage inverse.

Ici, le balayage consiste à confronter les **classes CSS des sections portées** (§1, 2, 4, 5, 6, 7, 10, 12 de `design-system.css`) à ce que les composants livrent réellement, et à lister ce qui n'a pas de contrepartie. Toute classe sans équivalent est soit un oubli, soit un report assumé vers P2b ou P3 — et dans le second cas, elle doit être **nommée** dans le registre, pas laissée implicite.

Ensuite : revue finale de branche sur le modèle le plus capable, puis `finishing-a-development-branch`.

**Ce que P2b reprendra :** §8 (cartes, statistiques, graphiques — dont D6), §9 (tableau — dont D2, dont la sonde de la tâche 1 aura donné le verdict), §11 (superpositions — dont D4), §13 (fiche détail), §14 (documents imprimables). §3 et §16 (les deux coquilles) et §15 (responsive, D3) appartiennent à P3.
