# P1 — Socle de ressources : plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Produire toutes les ressources de conception dont dépendra la bibliothèque de composants — police embarquée, tokens de couleur des deux thèmes, typographie, dimensions, mouvement, et les 57 icônes — chacune prouvée par un test automatisé.

**Architecture:** Les tokens vivent dans des `ResourceDictionary` XAML fusionnés par `App.axaml`, les deux thèmes étant portés par `ThemeDictionaries` et bascule par `ThemeVariant`. Chaque valeur est reprise verbatim de `PLAN/prototype/tokens.css` et **vérifiée par un test piloté par les données** qui compare la ressource résolue à la valeur CSS — c'est le filet contre la faute de frappe dans un hexadécimal. Les icônes sont générées à partir de `PLAN/prototype/icons.svg` par un outil C# dont les fonctions de conversion sont testées unitairement.

**Tech Stack:** .NET 10 · Avalonia 12.1.2 · CommunityToolkit.Mvvm 8.4.2 · xunit.v3 3.2.2 · Avalonia.Headless.XUnit 12.1.2 (rendu hors écran et export PNG depuis les tests)

**Spec:** `docs/superpowers/specs/2026-09-06-portage-avalonia-design.md`

## Global Constraints

Ces contraintes lient **toutes** les tâches de ce plan.

- **Aucune valeur inventée.** Toute couleur, taille, durée, dimension provient de `PLAN/prototype/tokens.css`. Si une valeur semble manquer, s'arrêter et le signaler — ne jamais en choisir une.
- **Les noms de ressources reprennent les noms CSS**, en PascalCase : `--ink-muted` → `InkMutedBrush`, `--space-6` → `Space6`, `--radius-card` → `RadiusCard`. Aucune renumérotation : `Space6` vaut 24 px parce que `--space-6` vaut 24 px.
- **Les ratios de contraste documentés dans `tokens.css` sont recopiés en commentaire XAML**, à côté de la valeur qu'ils qualifient — **intégralement**. Plusieurs tokens en portent deux (`--danger` : `7.21:1 sur --paper — AAA ; 6.37:1 sur --danger-tint — AA`), parfois assortis d'un qualificatif (`--focus-ring` : `largement au-dessus du 3:1 requis`). Tout doit passer. Ces commentaires sont la piste d'audit d'accessibilité du projet : quelqu'un qui contrôle une conformité doit pouvoir le faire sans quitter le fichier.
- **La source des commentaires est `tokens.css`, jamais le texte d'exemple d'une tâche.** Les blocs de code des tâches font autorité sur la *structure* et sur les *valeurs* ; leur texte de commentaire est indicatif et a déjà été pris en défaut. En cas de divergence, `tokens.css` gagne.
- **Le thème sombre n'est pas une inversion.** Ses valeurs sont lues dans le bloc `:root[data-theme="dark"]` de `tokens.css`, jamais calculées.
- **Graisses autorisées : 400 / 500 / 600 / 700 uniquement.**
- **Espacement autorisé : 4 · 8 · 12 · 16 · 24 · 32 · 48 · 64 · 96 px uniquement.**
- **Rayons : 4 · 6 · 10 · 16 · 999**, différenciés par hiérarchie, jamais uniformisés.
- **Mouvement : 120 / 180 / 220 ms**, courbe `cubic-bezier(0.16, 1, 0.3, 1)`.
- **Aucune dépendance NuGet nouvelle** au-delà de celles listées à la tâche 1.
- **Langue du code :** noms de classes, méthodes et tests en français, comme le reste du projet (`ConvertirCercle`, `LeThemeSombreResoutLesBonnesCouleurs`). Les types Avalonia gardent évidemment leur nom.
- **Toutes les versions de paquets sont centralisées** dans `src/GenieSoft.Client/Directory.Packages.props`. Aucun numéro de version dans un `.csproj`.

## Note de séquencement — écart assumé par rapport au spec

Le spec ordonne phase 0 (banc d'essai des verrous) puis phase 1 (tokens). Ce plan **fusionne les deux** : chaque verrou est prouvé par le livrable réel qui en dépend, au lieu d'être prouvé une première fois par une maquette jetable puis une seconde fois pour de bon.

- **D5 (police OTF)** est prouvé par la tâche 2, qui construit la vraie `Typography.axaml`.
- **La bascule de thème** est prouvée par la tâche 3, qui construit les vrais dictionnaires.
- **D1 (icônes `StreamGeometry`)** est prouvé par les tâches 6 et 7, sur les 57 icônes réelles plutôt que sur une seule.

**Conséquence : ce plan ne produit aucun code jetable.** Les verrous restants sont levés là où ils sont utiles :

- **D2** (performance de liste longue), **D4** (overlay maison) et **D6** (donut en `Path`) passent en tête du plan **P2**, où chacun est immédiatement suivi du composant réel qu'il valide.
- **D3** (classes de taille responsive) est levé au plan **P3**, avec la coquille d'application qui en est la seule consommatrice.

Aucun livrable de P1 n'est perdu si l'un d'eux devait mal tourner — c'est ce qui rend ce report sans risque.

## File Structure

| Fichier | Responsabilité |
|---|---|
| `GenieSoft.slnx` | Déclare les projets — actuellement **vide**, à peupler |
| `src/GenieSoft.Client/Directory.Packages.props` | Versions centralisées de tous les paquets |
| `src/GenieSoft.Client/GenieSoft.Client.Tests/` | Projet de tests xunit.v3 + rendu headless |
| `src/GenieSoft.Client/GenieSoft.Client/Assets/Fonts/` | Les 4 fichiers Public Sans |
| `src/GenieSoft.Client/GenieSoft.Client/Resources/Typography.axaml` | Police, 8 paliers de taille/interligne, 4 graisses |
| `src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Light.axaml` | Tous les pinceaux du thème clair |
| `src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Dark.axaml` | Tous les pinceaux du thème sombre |
| `src/GenieSoft.Client/GenieSoft.Client/Resources/Dimensions.axaml` | Espacement, rayons, densité, dimensions de composants |
| `src/GenieSoft.Client/GenieSoft.Client/Resources/Motion.axaml` | 3 durées + la courbe |
| `src/GenieSoft.Client/GenieSoft.Client/Resources/Icons.axaml` | Les 57 géométries — **fichier généré, jamais édité à la main** |
| `src/GenieSoft.Client/GenieSoft.Client/Controls/Icon.cs` | Contrôle d'icône (trait + remplissage optionnel) |
| `src/GenieSoft.Client/GenieSoft.Client/Views/GalerieTokensView.axaml` | Écran de vérification visuelle de tous les tokens |
| `tools/GenieSoft.IconGen/SvgVersGeometrie.cs` | Fonctions pures de conversion SVG → données de chemin |
| `tools/GenieSoft.IconGen/Program.cs` | Lit `icons.svg`, écrit `Icons.axaml` |

---

### Task 1: Câbler la solution, le projet de tests et la capture headless

Le dépôt a une solution vide et aucun projet de tests. Sans les deux, aucune tâche suivante n'est vérifiable.

**Files:**
- Modify: `GenieSoft.slnx`
- Modify: `src/GenieSoft.Client/Directory.Packages.props`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Tests/TestAppBuilder.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Tests/CaptureHeadless.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/CablageTests.cs`

**Interfaces:**
- Consumes: rien (première tâche)
- Produces:
  - `GenieSoft.Client.Tests.TestAppBuilder.BuildAvaloniaApp()` — point d'entrée Avalonia headless utilisé par tous les `[AvaloniaFact]` du projet.
  - `GenieSoft.Client.Tests.CaptureHeadless.Pixel(WriteableBitmap image, int x, int y) → Color` et `CaptureHeadless.NombreDeCouleurs(WriteableBitmap image) → int` — lecture du contenu réel d'une capture, réutilisées par les tâches 7 et 8.

**Pourquoi le contenu du pixel et non la taille du fichier.** Une première version de ce plan prouvait le rendu par un seuil sur la taille du PNG. C'était faux : PNG/deflate compresse un aplat de 24 000 pixels à environ 400 octets, que le rendu soit réel ou non — le test échouait alors même que la capture était pixel-parfaite. Le fichier PNG continue d'être écrit (les tâches 7 et 8 produisent des images à regarder), mais **la preuve du rendu est le pixel**, jamais le poids du fichier.

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/CablageTests.cs` :

```csharp
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using GenieSoft.Client;
using Xunit;

namespace GenieSoft.Client.Tests;

public class CablageTests
{
    [Fact]
    public void LAssemblyClientEstReferencee()
    {
        Assert.Equal("GenieSoft.Client", typeof(App).Assembly.GetName().Name);
    }

    [AvaloniaFact]
    public void UneFenetreHeadlessSeRendReellement()
    {
        var vert = Color.Parse("#2D6A4F");
        var fenetre = new Window
        {
            Width = 200,
            Height = 120,
            Background = new SolidColorBrush(vert),
        };
        fenetre.Show();

        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);
        Assert.Equal(200, image!.PixelSize.Width);
        Assert.Equal(120, image.PixelSize.Height);

        // La preuve du rendu est le pixel, jamais le poids du PNG : deflate
        // compresse un aplat de 24 000 pixels à ~400 octets, rendu réel ou non.
        Assert.Equal(vert, CaptureHeadless.Pixel(image, 100, 60));
        Assert.Equal(vert, CaptureHeadless.Pixel(image, 0, 0));
        Assert.Equal(1, CaptureHeadless.NombreDeCouleurs(image));

        // Le fichier s'écrit quand même : les tâches suivantes exportent des
        // images destinées à être regardées.
        var chemin = Path.Combine(Path.GetTempPath(), "geniesoft-cablage.png");
        image.Save(chemin);
        Assert.True(new FileInfo(chemin).Length > 0, "Aucun PNG écrit sur le disque.");
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`
Expected: ÉCHEC — le projet de tests n'existe pas encore, `dotnet test` renvoie « MSB1009: Le fichier projet n'existe pas ».

- [ ] **Step 3: Ajouter les paquets au fichier de versions centralisées**

Modifier `src/GenieSoft.Client/Directory.Packages.props` — ajouter dans le `<ItemGroup>` existant, après la ligne `Xamarin.AndroidX.Core.SplashScreen` :

```xml
        <!-- Tests : Avalonia.Headless.XUnit 12.1.2 dépend de xunit.v3 (≥ 3.2.2),
             pas de xunit 2.x — d'où xunit.v3 épinglé sur la version contre
             laquelle il a été construit. -->
        <PackageVersion Include="Microsoft.NET.Test.Sdk" Version="18.9.0" />
        <PackageVersion Include="xunit.v3" Version="3.2.2" />
        <PackageVersion Include="xunit.runner.visualstudio" Version="3.1.5" />
        <PackageVersion Include="Avalonia.Headless" Version="12.1.2" />
        <PackageVersion Include="Avalonia.Headless.XUnit" Version="12.1.2" />
        <PackageVersion Include="Avalonia.Skia" Version="12.1.2" />
```

- [ ] **Step 4: Créer le projet de tests**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj` :

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <!-- xunit.v3 exige un projet exécutable -->
    <OutputType>Exe</OutputType>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" />
    <PackageReference Include="xunit.v3" />
    <PackageReference Include="xunit.runner.visualstudio" />
    <PackageReference Include="Avalonia.Headless.XUnit" />
    <PackageReference Include="Avalonia.Skia" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\GenieSoft.Client\GenieSoft.Client.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 5: Créer le point d'entrée Avalonia headless**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/TestAppBuilder.cs` :

```csharp
using Avalonia;
using Avalonia.Headless;
using GenieSoft.Client;

[assembly: AvaloniaTestApplication(typeof(GenieSoft.Client.Tests.TestAppBuilder))]

namespace GenieSoft.Client.Tests;

public static class TestAppBuilder
{
    // UseHeadlessDrawing = false + UseSkia : indispensable pour que
    // CaptureRenderedFrame produise une vraie image plutôt qu'un cadre vide.
    public static AppBuilder BuildAvaloniaApp() => AppBuilder
        .Configure<App>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
```

- [ ] **Step 6: Écrire l'aide de lecture de pixels**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/CaptureHeadless.cs` :

```csharp
using System.Runtime.InteropServices;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Lit le contenu réel d'une image capturée en headless.
///
/// La taille du fichier PNG n'est PAS une preuve de rendu : PNG/deflate
/// compresse un aplat de 24 000 pixels à environ 400 octets, que le rendu
/// soit réel ou non. Toute vérification de rendu passe donc par le pixel.
/// </summary>
public static class CaptureHeadless
{
    public static Color Pixel(WriteableBitmap image, int x, int y)
    {
        using var tampon = image.Lock();
        var ligne = new byte[tampon.RowBytes];
        Marshal.Copy(tampon.Address + (y * tampon.RowBytes), ligne, 0, tampon.RowBytes);
        return LirePixel(ligne, x * 4, tampon.Format);
    }

    /// <summary>
    /// Nombre de couleurs distinctes dans l'image. Sert à prouver qu'un tracé
    /// a réellement eu lieu : un fond seul donne 1, un fond plus un trait
    /// antialiasé en donne beaucoup plus.
    /// </summary>
    public static int NombreDeCouleurs(WriteableBitmap image)
    {
        using var tampon = image.Lock();
        var couleurs = new HashSet<uint>();
        var ligne = new byte[tampon.RowBytes];

        for (var y = 0; y < tampon.Size.Height; y++)
        {
            Marshal.Copy(tampon.Address + (y * tampon.RowBytes), ligne, 0, tampon.RowBytes);
            for (var x = 0; x < tampon.Size.Width; x++)
            {
                couleurs.Add(LirePixel(ligne, x * 4, tampon.Format).ToUInt32());
            }
        }

        return couleurs.Count;
    }

    private static Color LirePixel(byte[] ligne, int decalage, PixelFormat format) =>
        format == PixelFormats.Rgba8888
            ? Color.FromArgb(ligne[decalage + 3], ligne[decalage], ligne[decalage + 1], ligne[decalage + 2])
            : Color.FromArgb(ligne[decalage + 3], ligne[decalage + 2], ligne[decalage + 1], ligne[decalage]);
}
```

**Si l'API d'`ILockedFramebuffer` diffère dans Avalonia 12.1.2** — nom de membre, type de `Format`, nullabilité — adapter ce code pour qu'il compile et **signaler dans le rapport ce qui a été changé**. L'exigence est « la vérification porte sur le contenu du pixel » ; ce code en est une réalisation, pas la lettre à respecter.

**Sortie de test irréprochable.** Le compilateur signale `CS0618` sur `Bitmap.Save(string, int?)` dans Avalonia 12.1.2. Les contraintes globales du plan exigent une sortie sans avertissement : utiliser la surcharge non obsolète que nomme le message d'obsolescence, et indiquer dans le rapport laquelle a été retenue. Ne pas masquer l'avertissement par un `#pragma`.

- [ ] **Step 7: Peupler la solution**

Run :

```bash
dotnet sln GenieSoft.slnx add \
  src/GenieSoft.Domain/GenieSoft.Domain.csproj \
  src/GenieSoft.Application/GenieSoft.Application.csproj \
  src/GenieSoft.Infrastructure/GenieSoft.Infrastructure.csproj \
  src/GenieSoft.Contracts/GenieSoft.Contracts.csproj \
  src/GenieSoft.Api/GenieSoft.Api.csproj \
  src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj \
  src/GenieSoft.Client/GenieSoft.Client.Desktop/GenieSoft.Client.Desktop.csproj \
  src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj
```

Les têtes de pont Android, iOS et Browser sont **volontairement laissées hors de la solution** pour ce plan : elles exigent des charges de travail .NET supplémentaires et ne servent qu'à la passe appareil de la phase 6.

- [ ] **Step 8: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`
Expected: PASS — 2 tests réussis, 0 échec, aucun avertissement.

Si `UneFenetreHeadlessProduitUnPngNonVide` échoue sur la taille du fichier, le rendu Skia headless n'est pas actif : vérifier que `UseSkia()` précède `UseHeadless(...)` et que `UseHeadlessDrawing` vaut bien `false`. **Ne pas contourner en assouplissant l'assertion** — toute la stratégie de vérification visuelle du projet en dépend.

- [ ] **Step 9: Commit**

```bash
git add GenieSoft.slnx src/GenieSoft.Client/Directory.Packages.props src/GenieSoft.Client/GenieSoft.Client.Tests/
git commit -m "Câble la solution, le projet de tests xunit.v3 et la capture headless"
```

---

### Task 1b: Débloquer les tests headless multiples

**Tâche ajoutée en cours d'exécution.** La tâche 1 a découvert que ce dépôt ne peut porter qu'**un seul** test `[AvaloniaFact]` : en ajouter un second fait tomber la suite entière, y compris les tests déjà verts. Cause : `App.Initialize()` appelle `this.AttachDeveloperTools()` sous `#if DEBUG`, donc à chaque initialisation de l'application — y compris en headless, où les outils de développement n'ont aucun sens et où la ré-attache échoue.

**Toutes les tâches suivantes du plan ajoutent des tests `[AvaloniaFact]` ou `[AvaloniaTheory]`.** Sans ce correctif, les tâches 2 à 8 sont irréalisables. Cette tâche passe donc avant elles.

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/App.axaml.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/CaptureHeadlessTests.cs`

**Interfaces:**
- Consumes: `TestAppBuilder.BuildAvaloniaApp()` et `CaptureHeadless.Pixel/NombreDeCouleurs` (tâche 1)
- Produces: rien de nouveau — la tâche rétablit une capacité, elle n'ajoute pas d'API

- [ ] **Step 1: Écrire les tests qui échouent**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/CaptureHeadlessTests.cs` :

```csharp
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Xunit;

namespace GenieSoft.Client.Tests;

public class CaptureHeadlessTests
{
    private static WriteableBitmap Capturer(Color fond, Control? contenu = null)
    {
        var fenetre = new Window
        {
            Width = 80,
            Height = 40,
            Background = new SolidColorBrush(fond),
            Content = contenu,
        };
        fenetre.Show();
        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);
        return image!;
    }

    // Ce test existe d'abord pour lui-même, mais aussi parce qu'il est le
    // deuxième [AvaloniaFact] de l'assembly : sa seule présence prouve que
    // plusieurs tests headless coexistent.
    [AvaloniaFact]
    public void UnFondUniNeCompteQuUneCouleur()
    {
        var image = Capturer(Color.Parse("#FBFAF7"));
        Assert.Equal(1, CaptureHeadless.NombreDeCouleurs(image));
    }

    [AvaloniaFact]
    public void UnTraceAugmenteLeNombreDeCouleurs()
    {
        var image = Capturer(
            Color.Parse("#FBFAF7"),
            new Border
            {
                Width = 40,
                Height = 20,
                Background = new SolidColorBrush(Color.Parse("#2D6A4F")),
                CornerRadius = new CornerRadius(6),
            });

        // Fond + rectangle + antialiasing des coins arrondis : bien plus d'une teinte.
        Assert.True(CaptureHeadless.NombreDeCouleurs(image) > 2,
            "Le contenu ne s'est pas dessiné : la capture est un aplat.");
    }

    [AvaloniaFact]
    public void LaCouleurLueCorrespondAuFond()
    {
        var bleu = Color.Parse("#2B5F8A");
        Assert.Equal(bleu, CaptureHeadless.Pixel(Capturer(bleu), 40, 20));
    }
}
```

- [ ] **Step 2: Lancer les tests pour vérifier qu'ils échouent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`
Expected: ÉCHEC — la suite entière tombe dès qu'un second `[AvaloniaFact]` existe, `CablageTests` compris. **Noter le message d'erreur exact dans le rapport** : c'est la preuve du diagnostic, et la seule façon de savoir que le correctif du Step 3 traite bien cette cause et pas une autre.

- [ ] **Step 3: N'attacher les outils de développement qu'à une vraie session bureau**

Dans `src/GenieSoft.Client/GenieSoft.Client/App.axaml.cs`, retirer l'appel de `Initialize()` :

```csharp
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }
```

et le déplacer dans la branche bureau d'`OnFrameworkInitializationCompleted()`, juste après l'affectation de `MainWindow` :

```csharp
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel()
            };
#if DEBUG
            // Les outils de développement n'ont de sens que dans une vraie
            // session bureau interactive. Les attacher depuis Initialize() les
            // attachait aussi en headless, où la ré-attache fait tomber toute
            // la suite de tests dès le deuxième [AvaloniaFact].
            this.AttachDeveloperTools();
#endif
        }
```

Ne rien changer d'autre dans ce fichier : les branches `IActivityApplicationLifetime` et `ISingleViewApplicationLifetime` restent telles quelles.

- [ ] **Step 4: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`
Expected: PASS — 5 tests réussis (2 de `CablageTests`, 3 de `CaptureHeadlessTests`), 0 échec, aucun avertissement.

- [ ] **Step 5: Vérifier que l'application de bureau démarre toujours**

Run: `timeout 25 dotnet run --project src/GenieSoft.Client/GenieSoft.Client.Desktop/GenieSoft.Client.Desktop.csproj; echo "code de sortie : $?"`
Expected: la fenêtre s'ouvre et le processus tourne jusqu'à l'expiration du délai (code 124). Un plantage immédiat signifierait que le déplacement de `AttachDeveloperTools()` a cassé la session bureau réelle — le correctif serait alors à revoir, pas à conserver.

- [ ] **Step 6: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/App.axaml.cs src/GenieSoft.Client/GenieSoft.Client.Tests/CaptureHeadlessTests.cs
git commit -m "N'attache les outils de développement qu'en session bureau — débloque les tests headless multiples"
```

---

### Task 2: Embarquer Public Sans et écrire Typography.axaml

Prouve **D5** : le rendu des `.otf` par Avalonia, le risque identifié comme le plus susceptible d'imposer un repli.

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Assets/Fonts/PublicSans-Regular.otf` (copie)
- Create: `src/GenieSoft.Client/GenieSoft.Client/Assets/Fonts/PublicSans-Medium.otf` (copie)
- Create: `src/GenieSoft.Client/GenieSoft.Client/Assets/Fonts/PublicSans-SemiBold.otf` (copie)
- Create: `src/GenieSoft.Client/GenieSoft.Client/Assets/Fonts/PublicSans-Bold.otf` (copie)
- Create: `src/GenieSoft.Client/GenieSoft.Client/Resources/Typography.axaml`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/App.axaml`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/TypographieTests.cs`

**Interfaces:**
- Consumes: `TestAppBuilder.BuildAvaloniaApp()` (tâche 1)
- Produces: ressources résolubles par `Application.Current.TryFindResource` — `FontUi` (`FontFamily`), `TextXs`/`TextSm`/`TextBase`/`TextMd`/`TextLg`/`TextXl`/`Text2Xl`/`Text3Xl` (`double`), `LeadingXs`/`LeadingSm`/`LeadingBase`/`LeadingMd`/`LeadingLg`/`LeadingXl`/`Leading2Xl`/`Leading3Xl` (`double`), `WeightRegular`/`WeightMedium`/`WeightSemibold`/`WeightBold` (`FontWeight`)

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/TypographieTests.cs` :

```csharp
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Xunit;

namespace GenieSoft.Client.Tests;

public class TypographieTests
{
    private static object Ressource(string cle)
    {
        Assert.True(Application.Current!.TryFindResource(cle, out var valeur),
            $"Ressource introuvable : {cle}");
        return valeur!;
    }

    [AvaloniaFact]
    public void LaPolicePublicSansEstReellementChargee()
    {
        var famille = Assert.IsType<FontFamily>(Ressource("FontUi"));

        // Si l'OTF n'est pas lisible par Avalonia, le gestionnaire de polices
        // retombe silencieusement sur la police par défaut — c'est exactement
        // ce que ce test doit attraper.
        var trouvee = FontManager.Current.TryGetGlyphTypeface(
            new Typeface(famille, FontStyle.Normal, FontWeight.Normal),
            out var glyphes);

        Assert.True(trouvee, "Aucun glyphe résolu pour Public Sans.");
        Assert.Equal("Public Sans", glyphes!.FamilyName);
    }

    [AvaloniaFact]
    public void LesQuatreGraissesSontDistinctes()
    {
        var famille = Assert.IsType<FontFamily>(Ressource("FontUi"));
        FontWeight[] graisses =
        [
            FontWeight.Normal, FontWeight.Medium, FontWeight.SemiBold, FontWeight.Bold,
        ];

        foreach (var graisse in graisses)
        {
            var trouvee = FontManager.Current.TryGetGlyphTypeface(
                new Typeface(famille, FontStyle.Normal, graisse), out var glyphes);
            Assert.True(trouvee, $"Graisse non résolue : {graisse}");
            Assert.Equal("Public Sans", glyphes!.FamilyName);

            // Sans cette assertion, le test passerait alors que les quatre
            // demandes résolvent vers le MÊME fichier — un Bold synthétisé à
            // partir du Regular, par exemple. Le nom de famille seul ne prouve
            // pas que les quatre graisses sont réellement distinctes.
            Assert.Equal(graisse, glyphes.Weight);
        }
    }

    [AvaloniaTheory]
    [InlineData("TextXs", 12.0)]
    [InlineData("LeadingXs", 16.0)]
    [InlineData("TextSm", 13.0)]
    [InlineData("LeadingSm", 20.0)]
    [InlineData("TextBase", 14.0)]
    [InlineData("LeadingBase", 21.0)]
    [InlineData("TextMd", 16.0)]
    [InlineData("LeadingMd", 24.0)]
    [InlineData("TextLg", 18.0)]
    [InlineData("LeadingLg", 26.0)]
    [InlineData("TextXl", 21.0)]
    [InlineData("LeadingXl", 28.0)]
    [InlineData("Text2Xl", 26.0)]
    [InlineData("Leading2Xl", 32.0)]
    [InlineData("Text3Xl", 32.0)]
    [InlineData("Leading3Xl", 40.0)]
    public void LEchelleTypographiqueCorrespondAuCss(string cle, double attendu)
    {
        Assert.Equal(attendu, Assert.IsType<double>(Ressource(cle)));
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~TypographieTests"`
Expected: ÉCHEC sur les 3 tests — « Ressource introuvable : FontUi ».

- [ ] **Step 3: Copier les 4 fichiers de police**

```bash
mkdir -p src/GenieSoft.Client/GenieSoft.Client/Assets/Fonts
cp PLAN/prototype/fonts/PublicSans-Regular.otf \
   PLAN/prototype/fonts/PublicSans-Medium.otf \
   PLAN/prototype/fonts/PublicSans-SemiBold.otf \
   PLAN/prototype/fonts/PublicSans-Bold.otf \
   src/GenieSoft.Client/GenieSoft.Client/Assets/Fonts/
```

Le `.csproj` du client contient déjà `<AvaloniaResource Include="Assets\**" />` — aucune modification n'y est nécessaire.

- [ ] **Step 4: Écrire Typography.axaml**

Créer `src/GenieSoft.Client/GenieSoft.Client/Resources/Typography.axaml` :

```xml
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

  <!-- Public Sans embarquée — code-frontend.md §4 : ne jamais substituer
       par une police système. Le nom après # est le nom de famille interne
       de l'OTF, pas le nom de fichier. -->
  <FontFamily x:Key="FontUi">avares://GenieSoft.Client/Assets/Fonts#Public Sans</FontFamily>

  <!-- Échelle typographique — tokens.css : taille / interligne, en px -->
  <x:Double x:Key="TextXs">12</x:Double>
  <x:Double x:Key="LeadingXs">16</x:Double>
  <x:Double x:Key="TextSm">13</x:Double>
  <x:Double x:Key="LeadingSm">20</x:Double>
  <x:Double x:Key="TextBase">14</x:Double>
  <x:Double x:Key="LeadingBase">21</x:Double>
  <x:Double x:Key="TextMd">16</x:Double>
  <x:Double x:Key="LeadingMd">24</x:Double>
  <x:Double x:Key="TextLg">18</x:Double>
  <x:Double x:Key="LeadingLg">26</x:Double>
  <x:Double x:Key="TextXl">21</x:Double>
  <x:Double x:Key="LeadingXl">28</x:Double>
  <x:Double x:Key="Text2Xl">26</x:Double>
  <x:Double x:Key="Leading2Xl">32</x:Double>
  <x:Double x:Key="Text3Xl">32</x:Double>
  <x:Double x:Key="Leading3Xl">40</x:Double>

  <!-- Les 4 seules graisses autorisées : 400 / 500 / 600 / 700 -->
  <FontWeight x:Key="WeightRegular">Normal</FontWeight>
  <FontWeight x:Key="WeightMedium">Medium</FontWeight>
  <FontWeight x:Key="WeightSemibold">SemiBold</FontWeight>
  <FontWeight x:Key="WeightBold">Bold</FontWeight>
</ResourceDictionary>
```

- [ ] **Step 5: Fusionner le dictionnaire dans App.axaml**

Remplacer le contenu de `src/GenieSoft.Client/GenieSoft.Client/App.axaml` par :

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:local="using:GenieSoft.Client"
             x:Class="GenieSoft.Client.App"
             RequestedThemeVariant="Default">

    <Application.DataTemplates>
        <local:ViewLocator />
    </Application.DataTemplates>

    <Application.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <ResourceInclude Source="avares://GenieSoft.Client/Resources/Typography.axaml" />
            </ResourceDictionary.MergedDictionaries>
        </ResourceDictionary>
    </Application.Resources>

    <Application.Styles>
        <FluentTheme />
    </Application.Styles>
</Application>
```

`FluentTheme` reste en place pour ce plan : il fournit les gabarits par défaut dont les écrans de vérification ont besoin. Il sera retiré au plan P2, quand chaque contrôle aura son propre `ControlTemplate`.

- [ ] **Step 6: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~TypographieTests"`
Expected: PASS — 18 tests réussis (2 + 16 cas de théorie).

**Si `LaPolicePublicSansEstReellementChargee` échoue**, D5 s'est réalisé : Avalonia ne lit pas ces OTF. Appliquer le repli prévu au spec — convertir les 4 fichiers en TTF avec `fonttools` (`pip install fonttools`, puis `fonttools ttLib.woff2` n'est pas la bonne commande ; utiliser `python3 -c "from fontTools.ttLib import TTFont; f=TTFont('x.otf'); f.save('x.ttf')"`), reposer les fichiers, relancer. **Signaler ce repli dans le message de commit** — c'est un écart au spec.

- [ ] **Step 7: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Assets/ src/GenieSoft.Client/GenieSoft.Client/Resources/Typography.axaml src/GenieSoft.Client/GenieSoft.Client/App.axaml src/GenieSoft.Client/GenieSoft.Client.Tests/TypographieTests.cs
git commit -m "Embarque Public Sans et l'échelle typographique (D5 levé)"
```

---

### Task 3: Les deux thèmes de couleur

Le cœur du socle. Le test piloté par les données est le filet contre une faute de frappe dans un hexadécimal — une erreur invisible à l'œil qui se propagerait dans les 37 écrans.

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Light.axaml`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Dark.axaml`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/App.axaml`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/ThemeTests.cs`

**Interfaces:**
- Consumes: `TestAppBuilder.BuildAvaloniaApp()` (tâche 1) ; le bloc `<Application.Resources>` d'`App.axaml` créé à la tâche 2
- Produces: 34 pinceaux résolubles dans les deux variantes de thème — `PaperBrush`, `SurfaceBrush`, `SurfaceSunkenBrush`, `SurfaceRaisedBrush`, `InkBrush`, `InkMutedBrush`, `InkFaintBrush`, `LineBrush`, `LineStrongBrush`, `Sage600Brush`, `Sage700Brush`, `SageTintBrush`, `SageTintStrongBrush`, `HoneyBrush`, `HoneyInkBrush`, `HoneyTintBrush`, `DangerBrush`, `DangerInkBrush`, `DangerTintBrush`, `WarnBrush`, `WarnTintBrush`, `InfoBrush`, `InfoTintBrush`, `SuccessBrush`, `SuccessTintBrush`, `FocusRingBrush`, `SelectedBgBrush`, `DisabledBgBrush`, `DisabledInkBrush`, `OverlayScrimBrush`, plus les 4 valeurs figées `AuthBrandBgBrush`, `AuthBrandFgBrush`, et les nuances du sélecteur de thème `SwatchLightPaperBrush`, `SwatchDarkPaperBrush`

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/ThemeTests.cs` :

```csharp
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Xunit;

namespace GenieSoft.Client.Tests;

public class ThemeTests
{
    private static Color CouleurDe(string cle, ThemeVariant variante)
    {
        var trouvee = Application.Current!.TryGetResource(cle, variante, out var valeur);
        Assert.True(trouvee, $"Ressource introuvable en {variante} : {cle}");
        // Le compilateur XAML d'Avalonia 12.1.2 optimise tout SolidColorBrush à
        // couleur statique en ImmutableSolidColorBrush à la compilation. La
        // ressource se résout bien et porte la bonne couleur — seul le type
        // concret change, d'où l'interface plutôt que la classe.
        var pinceau = Assert.IsType<ISolidColorBrush>(valeur, exactMatch: false);
        return pinceau.Color;
    }

    // Valeurs relevées dans PLAN/prototype/tokens.css, bloc :root
    [AvaloniaTheory]
    [InlineData("PaperBrush", "#FBFAF7")]
    [InlineData("SurfaceBrush", "#FFFFFF")]
    [InlineData("SurfaceSunkenBrush", "#F4F2EC")]
    [InlineData("SurfaceRaisedBrush", "#FFFFFF")]
    [InlineData("InkBrush", "#12211B")]
    [InlineData("InkMutedBrush", "#5A6B62")]
    [InlineData("InkFaintBrush", "#66756C")]
    [InlineData("LineBrush", "#E5E2D9")]
    [InlineData("LineStrongBrush", "#928869")]
    [InlineData("Sage600Brush", "#2D6A4F")]
    [InlineData("Sage700Brush", "#1E4636")]
    [InlineData("SageTintBrush", "#EAF2ED")]
    [InlineData("SageTintStrongBrush", "#D7E8DE")]
    [InlineData("HoneyBrush", "#E9C46A")]
    [InlineData("HoneyInkBrush", "#5C4415")]
    [InlineData("HoneyTintBrush", "#FBF3E0")]
    [InlineData("DangerBrush", "#9B2C2C")]
    [InlineData("DangerInkBrush", "#9B2C2C")]
    [InlineData("DangerTintBrush", "#F7E9E9")]
    [InlineData("WarnBrush", "#8A5A2B")]
    [InlineData("WarnTintBrush", "#F5EBDF")]
    [InlineData("InfoBrush", "#2B5F8A")]
    [InlineData("InfoTintBrush", "#E8EFF5")]
    [InlineData("SuccessBrush", "#2D6A4F")]
    [InlineData("SuccessTintBrush", "#EAF2ED")]
    [InlineData("FocusRingBrush", "#2D6A4F")]
    [InlineData("SelectedBgBrush", "#EAF2ED")]
    [InlineData("DisabledBgBrush", "#F4F2EC")]
    [InlineData("DisabledInkBrush", "#A9B3AC")]
    public void LeThemeClairCorrespondAuCss(string cle, string hexAttendu)
    {
        Assert.Equal(Color.Parse(hexAttendu), CouleurDe(cle, ThemeVariant.Light));
    }

    // Valeurs relevées dans tokens.css, bloc :root[data-theme="dark"]
    [AvaloniaTheory]
    [InlineData("PaperBrush", "#12211B")]
    [InlineData("SurfaceBrush", "#182A22")]
    [InlineData("SurfaceSunkenBrush", "#0E1A15")]
    [InlineData("SurfaceRaisedBrush", "#1F332A")]
    [InlineData("InkBrush", "#FBFAF7")]
    [InlineData("InkMutedBrush", "#9AA8A0")]
    [InlineData("InkFaintBrush", "#7D8C83")]
    [InlineData("LineBrush", "#2A3B32")]
    [InlineData("LineStrongBrush", "#61816F")]
    [InlineData("Sage600Brush", "#8FBFA8")]
    [InlineData("Sage700Brush", "#B7DBC7")]
    [InlineData("SageTintBrush", "#1E332A")]
    [InlineData("SageTintStrongBrush", "#26402F")]
    [InlineData("HoneyBrush", "#E9C46A")]
    [InlineData("HoneyInkBrush", "#FBF3E0")]
    [InlineData("HoneyTintBrush", "#3A2F16")]
    [InlineData("DangerBrush", "#E29797")]
    [InlineData("DangerInkBrush", "#E29797")]
    [InlineData("DangerTintBrush", "#3A2020")]
    [InlineData("WarnBrush", "#D8B27C")]
    [InlineData("WarnTintBrush", "#3A2E1A")]
    [InlineData("InfoBrush", "#8FB4D8")]
    [InlineData("InfoTintBrush", "#1C2C3A")]
    [InlineData("SuccessBrush", "#8FBFA8")]
    [InlineData("SuccessTintBrush", "#1E332A")]
    [InlineData("FocusRingBrush", "#8FBFA8")]
    [InlineData("SelectedBgBrush", "#1E332A")]
    [InlineData("DisabledBgBrush", "#1A2921")]
    [InlineData("DisabledInkBrush", "#52605A")]
    public void LeThemeSombreCorrespondAuCss(string cle, string hexAttendu)
    {
        Assert.Equal(Color.Parse(hexAttendu), CouleurDe(cle, ThemeVariant.Dark));
    }

    [AvaloniaTheory]
    [InlineData("OverlayScrimBrush", "#5212211B", "#8C040A07")]
    public void LesScrimsPortentLeurAlpha(string cle, string clairAttendu, string sombreAttendu)
    {
        Assert.Equal(Color.Parse(clairAttendu), CouleurDe(cle, ThemeVariant.Light));
        Assert.Equal(Color.Parse(sombreAttendu), CouleurDe(cle, ThemeVariant.Dark));
    }

    // tokens.css : ces quatre valeurs sont volontairement HORS du système
    // sémantique — un panneau de marque et les nuances du sélecteur de thème
    // ne s'inversent pas. Le bug de thème sombre de .auth-brand venait de là.
    [AvaloniaTheory]
    [InlineData("AuthBrandBgBrush", "#1E4636")]
    [InlineData("AuthBrandFgBrush", "#FBFAF7")]
    [InlineData("SwatchLightPaperBrush", "#FBFAF7")]
    [InlineData("SwatchDarkPaperBrush", "#12211B")]
    public void LesValeursFigeesNeChangentPasAvecLeTheme(string cle, string hexAttendu)
    {
        var attendu = Color.Parse(hexAttendu);
        Assert.Equal(attendu, CouleurDe(cle, ThemeVariant.Light));
        Assert.Equal(attendu, CouleurDe(cle, ThemeVariant.Dark));
    }
}
```

`#5212211B` est l'écriture Avalonia `#AARRGGBB` de `rgba(18, 33, 27, 0.32)` — l'alpha 0,32 vaut `0x52`. `#8C040A07` est celle de `rgba(4, 10, 7, 0.55)` — l'alpha 0,55 vaut `0x8C`.

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ThemeTests"`
Expected: ÉCHEC sur les 63 cas — « Ressource introuvable en Light : PaperBrush ».

- [ ] **Step 3: Écrire Theme.Light.axaml**

Créer `src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Light.axaml` :

```xml
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <!-- Thème clair — tokens.css, bloc :root.
       Ratios WCAG recopiés du fichier source : cible texte 4.5:1 AA / 7:1 AAA,
       cible bordures et composants non textuels 3:1. -->

  <SolidColorBrush x:Key="PaperBrush">#FBFAF7</SolidColorBrush>
  <SolidColorBrush x:Key="SurfaceBrush">#FFFFFF</SolidColorBrush>
  <SolidColorBrush x:Key="SurfaceSunkenBrush">#F4F2EC</SolidColorBrush>
  <SolidColorBrush x:Key="SurfaceRaisedBrush">#FFFFFF</SolidColorBrush>

  <SolidColorBrush x:Key="InkBrush">#12211B</SolidColorBrush>           <!-- 15.98:1 sur Paper — AAA -->
  <SolidColorBrush x:Key="InkMutedBrush">#5A6B62</SolidColorBrush>      <!-- 5.42:1 sur Paper — AA -->
  <SolidColorBrush x:Key="InkFaintBrush">#66756C</SolidColorBrush>      <!-- 4.65:1 sur Paper — AA -->

  <SolidColorBrush x:Key="LineBrush">#E5E2D9</SolidColorBrush>          <!-- filet décoratif — jamais seul porteur d'une limite -->
  <SolidColorBrush x:Key="LineStrongBrush">#928869</SolidColorBrush>    <!-- 3.53:1 sur Surface — AA composant -->

  <SolidColorBrush x:Key="Sage600Brush">#2D6A4F</SolidColorBrush>       <!-- 6.12:1 sur Paper — AA -->
  <SolidColorBrush x:Key="Sage700Brush">#1E4636</SolidColorBrush>
  <SolidColorBrush x:Key="SageTintBrush">#EAF2ED</SolidColorBrush>
  <SolidColorBrush x:Key="SageTintStrongBrush">#D7E8DE</SolidColorBrush>

  <SolidColorBrush x:Key="HoneyBrush">#E9C46A</SolidColorBrush>
  <SolidColorBrush x:Key="HoneyInkBrush">#5C4415</SolidColorBrush>      <!-- 8.29:1 sur HoneyTint — AAA -->
  <SolidColorBrush x:Key="HoneyTintBrush">#FBF3E0</SolidColorBrush>

  <SolidColorBrush x:Key="DangerBrush">#9B2C2C</SolidColorBrush>        <!-- 7.21:1 sur Paper — AAA -->
  <SolidColorBrush x:Key="DangerInkBrush">#9B2C2C</SolidColorBrush>
  <SolidColorBrush x:Key="DangerTintBrush">#F7E9E9</SolidColorBrush>

  <SolidColorBrush x:Key="WarnBrush">#8A5A2B</SolidColorBrush>          <!-- 5.62:1 sur Paper — AA -->
  <SolidColorBrush x:Key="WarnTintBrush">#F5EBDF</SolidColorBrush>

  <SolidColorBrush x:Key="InfoBrush">#2B5F8A</SolidColorBrush>          <!-- 6.48:1 sur Paper — AA -->
  <SolidColorBrush x:Key="InfoTintBrush">#E8EFF5</SolidColorBrush>

  <SolidColorBrush x:Key="SuccessBrush">#2D6A4F</SolidColorBrush>       <!-- = Sage600 -->
  <SolidColorBrush x:Key="SuccessTintBrush">#EAF2ED</SolidColorBrush>

  <SolidColorBrush x:Key="FocusRingBrush">#2D6A4F</SolidColorBrush>     <!-- 6.39:1 sur Surface -->
  <SolidColorBrush x:Key="SelectedBgBrush">#EAF2ED</SolidColorBrush>
  <SolidColorBrush x:Key="DisabledBgBrush">#F4F2EC</SolidColorBrush>
  <SolidColorBrush x:Key="DisabledInkBrush">#A9B3AC</SolidColorBrush>   <!-- 1.93:1 — sous AA, volontaire : WCAG 1.4.3 exempte un composant désactivé -->
  <SolidColorBrush x:Key="OverlayScrimBrush">#5212211B</SolidColorBrush><!-- rgba(18,33,27,0.32) -->

  <!-- Volontairement hors du système sémantique : ces valeurs ne s'inversent
       jamais. Identiques dans Theme.Dark.axaml. -->
  <SolidColorBrush x:Key="AuthBrandBgBrush">#1E4636</SolidColorBrush>
  <SolidColorBrush x:Key="AuthBrandFgBrush">#FBFAF7</SolidColorBrush>
  <SolidColorBrush x:Key="SwatchLightPaperBrush">#FBFAF7</SolidColorBrush>
  <SolidColorBrush x:Key="SwatchDarkPaperBrush">#12211B</SolidColorBrush>
</ResourceDictionary>
```

- [ ] **Step 4: Écrire Theme.Dark.axaml**

Créer `src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Dark.axaml` :

```xml
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <!-- Thème sombre — tokens.css, bloc :root[data-theme="dark"].
       Conçu comme un thème à part entière, pas une inversion : mêmes cibles
       de contraste que le clair, valeurs indépendantes. -->

  <SolidColorBrush x:Key="PaperBrush">#12211B</SolidColorBrush>
  <SolidColorBrush x:Key="SurfaceBrush">#182A22</SolidColorBrush>
  <SolidColorBrush x:Key="SurfaceSunkenBrush">#0E1A15</SolidColorBrush>
  <SolidColorBrush x:Key="SurfaceRaisedBrush">#1F332A</SolidColorBrush>

  <SolidColorBrush x:Key="InkBrush">#FBFAF7</SolidColorBrush>           <!-- 15.98:1 sur Paper — AAA -->
  <SolidColorBrush x:Key="InkMutedBrush">#9AA8A0</SolidColorBrush>      <!-- 6.74:1 sur Paper — AAA -->
  <SolidColorBrush x:Key="InkFaintBrush">#7D8C83</SolidColorBrush>      <!-- 4.73:1 sur Paper — AA -->

  <SolidColorBrush x:Key="LineBrush">#2A3B32</SolidColorBrush>
  <SolidColorBrush x:Key="LineStrongBrush">#61816F</SolidColorBrush>    <!-- 3.50:1 sur Surface — AA composant -->

  <SolidColorBrush x:Key="Sage600Brush">#8FBFA8</SolidColorBrush>       <!-- 8.09:1 sur Paper — AAA -->
  <SolidColorBrush x:Key="Sage700Brush">#B7DBC7</SolidColorBrush>
  <SolidColorBrush x:Key="SageTintBrush">#1E332A</SolidColorBrush>
  <SolidColorBrush x:Key="SageTintStrongBrush">#26402F</SolidColorBrush>

  <SolidColorBrush x:Key="HoneyBrush">#E9C46A</SolidColorBrush>         <!-- 9.98:1 sur Paper — AAA -->
  <SolidColorBrush x:Key="HoneyInkBrush">#FBF3E0</SolidColorBrush>      <!-- 11.89:1 sur HoneyTint — AAA -->
  <SolidColorBrush x:Key="HoneyTintBrush">#3A2F16</SolidColorBrush>

  <SolidColorBrush x:Key="DangerBrush">#E29797</SolidColorBrush>        <!-- 7.23:1 sur Paper — AAA -->
  <SolidColorBrush x:Key="DangerInkBrush">#E29797</SolidColorBrush>
  <SolidColorBrush x:Key="DangerTintBrush">#3A2020</SolidColorBrush>

  <SolidColorBrush x:Key="WarnBrush">#D8B27C</SolidColorBrush>          <!-- 8.40:1 sur Paper — AAA -->
  <SolidColorBrush x:Key="WarnTintBrush">#3A2E1A</SolidColorBrush>

  <SolidColorBrush x:Key="InfoBrush">#8FB4D8</SolidColorBrush>          <!-- 7.69:1 sur Paper — AAA -->
  <SolidColorBrush x:Key="InfoTintBrush">#1C2C3A</SolidColorBrush>

  <SolidColorBrush x:Key="SuccessBrush">#8FBFA8</SolidColorBrush>       <!-- = Sage600 -->
  <SolidColorBrush x:Key="SuccessTintBrush">#1E332A</SolidColorBrush>

  <SolidColorBrush x:Key="FocusRingBrush">#8FBFA8</SolidColorBrush>     <!-- 7.31:1 sur Surface -->
  <SolidColorBrush x:Key="SelectedBgBrush">#1E332A</SolidColorBrush>
  <SolidColorBrush x:Key="DisabledBgBrush">#1A2921</SolidColorBrush>
  <SolidColorBrush x:Key="DisabledInkBrush">#52605A</SolidColorBrush>   <!-- 2.30:1 — sous AA, volontaire -->
  <SolidColorBrush x:Key="OverlayScrimBrush">#8C040A07</SolidColorBrush><!-- rgba(4,10,7,0.55) -->

  <!-- Identiques au thème clair — voir le commentaire de Theme.Light.axaml -->
  <SolidColorBrush x:Key="AuthBrandBgBrush">#1E4636</SolidColorBrush>
  <SolidColorBrush x:Key="AuthBrandFgBrush">#FBFAF7</SolidColorBrush>
  <SolidColorBrush x:Key="SwatchLightPaperBrush">#FBFAF7</SolidColorBrush>
  <SolidColorBrush x:Key="SwatchDarkPaperBrush">#12211B</SolidColorBrush>
</ResourceDictionary>
```

- [ ] **Step 5: Brancher les deux thèmes dans App.axaml**

Dans `src/GenieSoft.Client/GenieSoft.Client/App.axaml`, remplacer le bloc `<Application.Resources>` par :

```xml
    <Application.Resources>
        <ResourceDictionary>
            <ResourceDictionary.ThemeDictionaries>
                <ResourceInclude x:Key="Light" Source="avares://GenieSoft.Client/Resources/Theme.Light.axaml" />
                <ResourceInclude x:Key="Dark" Source="avares://GenieSoft.Client/Resources/Theme.Dark.axaml" />
            </ResourceDictionary.ThemeDictionaries>
            <ResourceDictionary.MergedDictionaries>
                <ResourceInclude Source="avares://GenieSoft.Client/Resources/Typography.axaml" />
            </ResourceDictionary.MergedDictionaries>
        </ResourceDictionary>
    </Application.Resources>
```

- [ ] **Step 6: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ThemeTests"`
Expected: PASS — 63 cas réussis, 0 échec.

- [ ] **Step 7: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Light.axaml src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Dark.axaml src/GenieSoft.Client/GenieSoft.Client/App.axaml src/GenieSoft.Client/GenieSoft.Client.Tests/ThemeTests.cs
git commit -m "Traduit les deux thèmes de couleur, vérifiés valeur par valeur contre tokens.css"
```

---

### Task 4: Dimensions et mouvement

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Resources/Dimensions.axaml`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Resources/Motion.axaml`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/App.axaml`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/DimensionsTests.cs`

**Interfaces:**
- Consumes: le bloc `MergedDictionaries` d'`App.axaml` (tâches 2 et 3)
- Produces: `Space1`…`Space24`, `RadiusXs`/`RadiusControl`/`RadiusCard`/`RadiusFloat`/`RadiusPill` (`CornerRadius`), `RowHeightComfortable`/`RowHeightCompact`/`RowHeightHeader`, `TapTarget`, `ControlH`/`ControlHSm`, `IconXs`/`IconSm`/`IconMd`/`IconLg`/`Icon2Xl`, `AvatarSm`/`AvatarMd`/`AvatarLg`/`Avatar2Xl`, `SidebarW`/`SidebarWCollapsed`, `ContentMax`, `ModalW`/`ModalWLg`, `ToastW`, `SearchFieldW`, `FormW`, `EmptyMax`, `DropdownWMin`, `PaletteW`, `TableMinW`, `DonutSize`/`DonutStrokeW`, `BrandMark`, `SwitchW`/`SwitchH`/`SwitchThumb`, `CheckboxSize`, `SettingsNavW`, `ParamInputW`, `ThemePreviewW`/`ThemePreviewH`, `SkelBtnW`, `PaletteListMaxH` (tous `double`) — et `DurationFast`/`DurationBase`/`DurationSlow` (`TimeSpan`), `EaseStandard` (`SplineEasing`)

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/DimensionsTests.cs` :

```csharp
using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Headless.XUnit;
using Xunit;

namespace GenieSoft.Client.Tests;

public class DimensionsTests
{
    private static object Ressource(string cle)
    {
        Assert.True(Application.Current!.TryFindResource(cle, out var valeur),
            $"Ressource introuvable : {cle}");
        return valeur!;
    }

    // tokens.css — grille d'espacement 4px stricte. Le nom garde l'indice CSS :
    // Space6 vaut 24 parce que --space-6 vaut 24px.
    [AvaloniaTheory]
    [InlineData("Space1", 4.0)]
    [InlineData("Space2", 8.0)]
    [InlineData("Space3", 12.0)]
    [InlineData("Space4", 16.0)]
    [InlineData("Space6", 24.0)]
    [InlineData("Space8", 32.0)]
    [InlineData("Space12", 48.0)]
    [InlineData("Space16", 64.0)]
    [InlineData("Space24", 96.0)]
    [InlineData("RowHeightComfortable", 48.0)]
    [InlineData("RowHeightCompact", 36.0)]
    [InlineData("RowHeightHeader", 40.0)]
    [InlineData("TapTarget", 44.0)]
    [InlineData("ControlH", 38.0)]
    [InlineData("ControlHSm", 32.0)]
    [InlineData("IconXs", 14.0)]
    [InlineData("IconSm", 16.0)]
    [InlineData("IconMd", 20.0)]
    [InlineData("IconLg", 24.0)]
    [InlineData("Icon2Xl", 48.0)]
    [InlineData("AvatarSm", 24.0)]
    [InlineData("AvatarMd", 32.0)]
    [InlineData("AvatarLg", 56.0)]
    [InlineData("Avatar2Xl", 96.0)]
    [InlineData("SidebarW", 248.0)]
    [InlineData("SidebarWCollapsed", 72.0)]
    [InlineData("BrandMark", 32.0)]
    [InlineData("SwitchW", 40.0)]
    [InlineData("SwitchH", 24.0)]
    [InlineData("SwitchThumb", 18.0)]
    [InlineData("CheckboxSize", 18.0)]
    [InlineData("ContentMax", 1280.0)]
    [InlineData("SearchFieldW", 280.0)]
    [InlineData("ToastW", 340.0)]
    [InlineData("EmptyMax", 360.0)]
    [InlineData("FormW", 360.0)]
    [InlineData("ModalW", 480.0)]
    [InlineData("ModalWLg", 640.0)]
    [InlineData("DropdownWMin", 200.0)]
    [InlineData("PaletteW", 560.0)]
    [InlineData("PaletteListMaxH", 360.0)]
    [InlineData("TableMinW", 720.0)]
    [InlineData("DonutSize", 120.0)]
    [InlineData("DonutStrokeW", 14.0)]
    [InlineData("SettingsNavW", 220.0)]
    [InlineData("ParamInputW", 160.0)]
    [InlineData("ThemePreviewW", 88.0)]
    [InlineData("ThemePreviewH", 60.0)]
    [InlineData("SkelBtnW", 96.0)]
    public void LesDimensionsCorrespondentAuCss(string cle, double attendu)
    {
        Assert.Equal(attendu, Assert.IsType<double>(Ressource(cle)));
    }

    [AvaloniaTheory]
    [InlineData("RadiusXs", 4.0)]
    [InlineData("RadiusControl", 6.0)]
    [InlineData("RadiusCard", 10.0)]
    [InlineData("RadiusFloat", 16.0)]
    [InlineData("RadiusPill", 999.0)]
    public void LesRayonsSontDifferenciesParHierarchie(string cle, double attendu)
    {
        var rayon = Assert.IsType<CornerRadius>(Ressource(cle));
        Assert.Equal(attendu, rayon.TopLeft);
        Assert.Equal(attendu, rayon.BottomRight);
    }

    [AvaloniaTheory]
    [InlineData("DurationFast", 120)]
    [InlineData("DurationBase", 180)]
    [InlineData("DurationSlow", 220)]
    public void LesDureesCorrespondentAuCss(string cle, int millisecondesAttendues)
    {
        var duree = Assert.IsType<TimeSpan>(Ressource(cle));
        Assert.Equal(millisecondesAttendues, (int)duree.TotalMilliseconds);
    }

    [AvaloniaFact]
    public void LaCourbeEstCelleDuCss()
    {
        // cubic-bezier(0.16, 1, 0.3, 1)
        var courbe = Assert.IsType<SplineEasing>(Ressource("EaseStandard"));
        Assert.Equal(0.16, courbe.X1, 4);
        Assert.Equal(1.0, courbe.Y1, 4);
        Assert.Equal(0.3, courbe.X2, 4);
        Assert.Equal(1.0, courbe.Y2, 4);
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~DimensionsTests"`
Expected: ÉCHEC sur les 58 cas — « Ressource introuvable : Space1 ».

- [ ] **Step 3: Écrire Dimensions.axaml**

Créer `src/GenieSoft.Client/GenieSoft.Client/Resources/Dimensions.axaml` :

```xml
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

  <!-- Espacement — grille 4px stricte. Aucune valeur hors de cette suite.
       L'indice reprend celui de tokens.css : Space6 = --space-6 = 24px. -->
  <x:Double x:Key="Space1">4</x:Double>
  <x:Double x:Key="Space2">8</x:Double>
  <x:Double x:Key="Space3">12</x:Double>
  <x:Double x:Key="Space4">16</x:Double>
  <x:Double x:Key="Space6">24</x:Double>
  <x:Double x:Key="Space8">32</x:Double>
  <x:Double x:Key="Space12">48</x:Double>
  <x:Double x:Key="Space16">64</x:Double>
  <x:Double x:Key="Space24">96</x:Double>

  <!-- Rayons — différenciés par hiérarchie, jamais uniformisés -->
  <CornerRadius x:Key="RadiusXs">4</CornerRadius>
  <CornerRadius x:Key="RadiusControl">6</CornerRadius>
  <CornerRadius x:Key="RadiusCard">10</CornerRadius>
  <CornerRadius x:Key="RadiusFloat">16</CornerRadius>
  <CornerRadius x:Key="RadiusPill">999</CornerRadius>

  <!-- Densité de tableau — les deux modes doivent exister -->
  <x:Double x:Key="RowHeightComfortable">48</x:Double>
  <x:Double x:Key="RowHeightCompact">36</x:Double>
  <x:Double x:Key="RowHeightHeader">40</x:Double>

  <!-- Cible tactile minimale (Android) -->
  <x:Double x:Key="TapTarget">44</x:Double>

  <!-- Dimensions de composants réutilisables -->
  <x:Double x:Key="ControlH">38</x:Double>
  <x:Double x:Key="ControlHSm">32</x:Double>
  <x:Double x:Key="IconXs">14</x:Double>
  <x:Double x:Key="IconSm">16</x:Double>
  <x:Double x:Key="IconMd">20</x:Double>
  <x:Double x:Key="IconLg">24</x:Double>
  <x:Double x:Key="Icon2Xl">48</x:Double>
  <x:Double x:Key="AvatarSm">24</x:Double>
  <x:Double x:Key="AvatarMd">32</x:Double>
  <x:Double x:Key="AvatarLg">56</x:Double>
  <x:Double x:Key="Avatar2Xl">96</x:Double>
  <x:Double x:Key="SidebarW">248</x:Double>
  <x:Double x:Key="SidebarWCollapsed">72</x:Double>
  <x:Double x:Key="BrandMark">32</x:Double>
  <x:Double x:Key="SwitchW">40</x:Double>
  <x:Double x:Key="SwitchH">24</x:Double>
  <x:Double x:Key="SwitchThumb">18</x:Double>
  <x:Double x:Key="CheckboxSize">18</x:Double>
  <x:Double x:Key="ContentMax">1280</x:Double>
  <x:Double x:Key="SearchFieldW">280</x:Double>
  <x:Double x:Key="ToastW">340</x:Double>
  <x:Double x:Key="EmptyMax">360</x:Double>
  <x:Double x:Key="FormW">360</x:Double>
  <x:Double x:Key="ModalW">480</x:Double>
  <x:Double x:Key="ModalWLg">640</x:Double>
  <x:Double x:Key="DropdownWMin">200</x:Double>
  <x:Double x:Key="PaletteW">560</x:Double>
  <x:Double x:Key="PaletteListMaxH">360</x:Double>
  <x:Double x:Key="TableMinW">720</x:Double>
  <x:Double x:Key="DonutSize">120</x:Double>
  <x:Double x:Key="DonutStrokeW">14</x:Double>
  <x:Double x:Key="SettingsNavW">220</x:Double>
  <x:Double x:Key="ParamInputW">160</x:Double>
  <x:Double x:Key="ThemePreviewW">88</x:Double>
  <x:Double x:Key="ThemePreviewH">60</x:Double>
  <x:Double x:Key="SkelBtnW">96</x:Double>
</ResourceDictionary>
```

- [ ] **Step 4: Écrire Motion.axaml**

Créer `src/GenieSoft.Client/GenieSoft.Client/Resources/Motion.axaml` :

```xml
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:sys="using:System"
                    xmlns:anim="using:Avalonia.Animation.Easings">

  <!-- tokens.css — transitions subtiles uniquement (couleur, ombre, position
       légère). Jamais de rebond ni d'effet spectaculaire. -->
  <sys:TimeSpan x:Key="DurationFast">00:00:00.120</sys:TimeSpan>
  <sys:TimeSpan x:Key="DurationBase">00:00:00.180</sys:TimeSpan>
  <sys:TimeSpan x:Key="DurationSlow">00:00:00.220</sys:TimeSpan>

  <!-- cubic-bezier(0.16, 1, 0.3, 1) -->
  <anim:SplineEasing x:Key="EaseStandard" X1="0.16" Y1="1" X2="0.3" Y2="1" />
</ResourceDictionary>
```

- [ ] **Step 5: Fusionner les deux dictionnaires dans App.axaml**

Dans `src/GenieSoft.Client/GenieSoft.Client/App.axaml`, ajouter deux lignes dans `<ResourceDictionary.MergedDictionaries>`, après celle de `Typography.axaml` :

```xml
                <ResourceInclude Source="avares://GenieSoft.Client/Resources/Dimensions.axaml" />
                <ResourceInclude Source="avares://GenieSoft.Client/Resources/Motion.axaml" />
```

- [ ] **Step 6: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~DimensionsTests"`
Expected: PASS — 58 cas réussis, 0 échec.

- [ ] **Step 7: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Resources/Dimensions.axaml src/GenieSoft.Client/GenieSoft.Client/Resources/Motion.axaml src/GenieSoft.Client/GenieSoft.Client/App.axaml src/GenieSoft.Client/GenieSoft.Client.Tests/DimensionsTests.cs
git commit -m "Traduit dimensions, rayons, densité et mouvement depuis tokens.css"
```

---

### Task 4b: Les deux ombres

**Pourquoi cette tâche existe.** Le spec (§5.1) liste `--shadow-float` et
`--shadow-modal` dans la fondation de tokens, au même titre que les couleurs.
Aucune tâche de ce plan ne les transcrivait : les tâches 2, 3 et 4 couvrent la
typographie, la couleur, les dimensions et le mouvement, et les ombres sont
tombées entre les mailles. C'est un défaut du plan, découvert après la tâche 4.

Les corriger ici, et non au plan P2, pour trois raisons. Elles sont
**dépendantes du thème** — `rgba(18,33,27,…)` en clair, `rgba(4,10,7,…)` en
sombre — donc elles appartiennent aux dictionnaires de thème que la tâche 3
vient de construire, pas à une bibliothèque de composants. Elles sont
**utilisées 8 fois dans `design-system.css`** : le premier implémenteur de
surface flottante de P2 buterait dessus et, par contrainte globale, devrait
s'arrêter et le signaler — un blocage garanti. Et la galerie de la tâche 8 est
**la porte de validation humaine** de tout le socle : une ombre absente de la
galerie est une ombre que personne ne regarde avant qu'elle ne se propage.

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Light.axaml`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Dark.axaml`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/ThemeTests.cs` (modifier)

**Interfaces:**
- Consumes: les deux dictionnaires de thème (tâche 3) et leur résolution par
  `Application.Current!.TryGetResource(cle, variante, out var valeur)`
- Produces: deux ressources `Avalonia.Media.BoxShadows`, résolues par variante
  de thème — `ShadowFloat` et `ShadowModal`. Consommées par la tâche 8
  (section « Ombres » de la galerie) et par toutes les surfaces flottantes de
  P2 (menus, listes déroulantes, toasts, modales).

**Les valeurs, et d'où vient chaque chiffre.**

`tokens.css` écrit les ombres en CSS, avec une couleur `rgba()` dont l'alpha
est un flottant de 0 à 1. Avalonia veut une couleur `#AARRGGBB`. La conversion
de l'alpha est `round(alpha × 255)` — **la même convention que celle déjà
appliquée aux scrims par la tâche 3**, où `0.32` a donné `0x52` (81,6 → 82) et
`0.55` a donné `0x8C` (140,25 → 140). Ne pas en inventer une autre.

| Ressource | Thème | `tokens.css` | Calcul de l'alpha | Valeur Avalonia |
|---|---|---|---|---|
| `ShadowFloat` | clair | `0 8px 24px rgba(18, 33, 27, 0.14)` | 0,14 × 255 = 35,7 → 36 = `0x24` | `0 8 24 0 #2412211B` |
| `ShadowModal` | clair | `0 16px 40px rgba(18, 33, 27, 0.20)` | 0,20 × 255 = 51 = `0x33` | `0 16 40 0 #3312211B` |
| `ShadowFloat` | sombre | `0 8px 24px rgba(4, 10, 7, 0.45)` | 0,45 × 255 = 114,75 → 115 = `0x73` | `0 8 24 0 #73040A07` |
| `ShadowModal` | sombre | `0 16px 40px rgba(4, 10, 7, 0.6)` | 0,6 × 255 = 153 = `0x99` | `0 16 40 0 #99040A07` |

Le `0` en quatrième position est l'étalement (*spread*). CSS l'omet, ce qui
vaut zéro ; on l'écrit explicitement pour lever toute ambiguïté de lecture.

**Une seule couche par ombre.** `tokens.css` le dit en toutes lettres : « Ombre
unique (jamais multi-couche), teintée avec `--ink` — réservée aux surfaces
flottantes (menus, modales, popovers), jamais aux cartes. » Le test l'exige.

**Vérifier l'API avant d'écrire.** `BoxShadows` et `BoxShadow` sont les seuls
types de ce plan dont la construction en XAML n'a pas encore été prouvée dans
ce dépôt. Avant d'écrire le XAML, contrôler dans `Avalonia.Base.dll` (12.1.2)
que `BoxShadow` expose bien `OffsetX`, `OffsetY`, `Blur`, `Spread`, `Color`,
`IsInset`, et que `BoxShadows` expose `Count` et un indexeur — c'est
exactement ce que l'implémenteur de la tâche 4 a fait pour `SplineEasing`, et
ça a évité un aller-retour. Si la forme XAML ci-dessous ne compile pas ou ne se
résout pas, **l'adapter** pour que la ressource soit bien du type
`Avalonia.Media.BoxShadows` avec les bonnes composantes, puis rapporter
précisément ce qui a changé et pourquoi. L'exigence porte sur le type résolu et
sur les valeurs, pas sur la survie de mon XAML au caractère près.

- [ ] **Step 1: Écrire le test qui échoue**

Ajouter à `src/GenieSoft.Client/GenieSoft.Client.Tests/ThemeTests.cs`. Les
ombres se résolvent par variante de thème exactement comme les pinceaux : elles
appartiennent à ce fichier de test, pas à un nouveau.

Ajouter `using Avalonia.Media;` si absent (il y est déjà pour `Color`).

```csharp
    private static BoxShadow OmbreDe(string cle, ThemeVariant variante)
    {
        var trouvee = Application.Current!.TryGetResource(cle, variante, out var valeur);
        Assert.True(trouvee, $"Ressource introuvable en {variante} : {cle}");
        var ombres = Assert.IsType<BoxShadows>(valeur);
        // tokens.css : « Ombre unique (jamais multi-couche) ».
        Assert.Equal(1, ombres.Count);
        return ombres[0];
    }

    // Valeurs relevées dans tokens.css, blocs :root et :root[data-theme="dark"].
    // L'alpha rgba() est converti en #AARRGGBB par round(alpha × 255), même
    // convention que les scrims de la tâche 3.
    [AvaloniaTheory]
    [InlineData("ShadowFloat", false, 8d, 24d, "#2412211B")]   // rgba(18,33,27,0.14)
    [InlineData("ShadowModal", false, 16d, 40d, "#3312211B")]  // rgba(18,33,27,0.20)
    [InlineData("ShadowFloat", true, 8d, 24d, "#73040A07")]    // rgba(4,10,7,0.45)
    [InlineData("ShadowModal", true, 16d, 40d, "#99040A07")]   // rgba(4,10,7,0.6)
    public void LesOmbresCorrespondentAuCss(
        string cle, bool sombre, double decalageY, double flou, string couleurAttendue)
    {
        var ombre = OmbreDe(cle, sombre ? ThemeVariant.Dark : ThemeVariant.Light);

        Assert.Equal(0d, ombre.OffsetX);
        Assert.Equal(decalageY, ombre.OffsetY);
        Assert.Equal(flou, ombre.Blur);
        Assert.Equal(0d, ombre.Spread);
        Assert.Equal(Color.Parse(couleurAttendue), ombre.Color);
        Assert.False(ombre.IsInset);
    }

    // Le thème sombre n'est pas une inversion : ses ombres sont plus opaques et
    // plus noires, pas les mêmes valeurs recopiées. Ce test attrape le
    // copier-coller d'un fichier de thème à l'autre.
    [AvaloniaFact]
    public void LesOmbresDiffererentEntreLesDeuxThemes()
    {
        Assert.NotEqual(OmbreDe("ShadowFloat", ThemeVariant.Light).Color,
                        OmbreDe("ShadowFloat", ThemeVariant.Dark).Color);
        Assert.NotEqual(OmbreDe("ShadowModal", ThemeVariant.Light).Color,
                        OmbreDe("ShadowModal", ThemeVariant.Dark).Color);
    }
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~Ombre"`

Expected: 5 cas en échec, tous sur `Ressource introuvable`.

- [ ] **Step 3: Ajouter les deux ombres aux deux thèmes**

Dans `Theme.Light.axaml`, juste après `OverlayScrimBrush` et **avant** le bloc
commenté « Volontairement hors du système sémantique » — c'est l'ordre de
`tokens.css`, où les ombres suivent immédiatement le scrim :

```xml
  <!-- Ombre unique (jamais multi-couche), teintée avec Ink — réservée aux
       surfaces flottantes (menus, modales, popovers), jamais aux cartes.
       L'alpha rgba() devient #AARRGGBB par round(alpha × 255). -->
  <BoxShadows x:Key="ShadowFloat">0 8 24 0 #2412211B</BoxShadows>  <!-- 0 8px 24px rgba(18,33,27,0.14) -->
  <BoxShadows x:Key="ShadowModal">0 16 40 0 #3312211B</BoxShadows> <!-- 0 16px 40px rgba(18,33,27,0.20) -->
```

Dans `Theme.Dark.axaml`, au même endroit :

```xml
  <!-- Voir le commentaire de Theme.Light.axaml. Le sombre assombrit et
       opacifie l'ombre au lieu de la reprendre telle quelle. -->
  <BoxShadows x:Key="ShadowFloat">0 8 24 0 #73040A07</BoxShadows>  <!-- 0 8px 24px rgba(4,10,7,0.45) -->
  <BoxShadows x:Key="ShadowModal">0 16 40 0 #99040A07</BoxShadows> <!-- 0 16px 40px rgba(4,10,7,0.6) -->
```

Attention : un commentaire XML ne peut pas contenir `--`. Ne pas y écrire les
noms de variables CSS sous leur forme `--shadow-float` ; ce piège a déjà coûté
une compilation à la tâche 4.

- [ ] **Step 4: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`

Expected: 149 réussis (144 + 5), 0 échec. Puis
`dotnet build src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`
avec 0 avertissement.

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Light.axaml \
        src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Dark.axaml \
        src/GenieSoft.Client/GenieSoft.Client.Tests/ThemeTests.cs
git commit -m "Ajoute les deux ombres de surface flottante aux deux thèmes"
```

---

### Task 4c: Les quatre nuances de thème manquantes

**Pourquoi cette tâche existe.** Même origine que la tâche 4b : un balayage
exhaustif de `tokens.css` contre l'ensemble des clés de `Resources/*.axaml`,
fait après coup. `tokens.css` déclare **six** nuances pour le sélecteur de
thème ; la tâche 3 n'en a transcrit que deux.

| Déclaré dans `tokens.css` | État |
|---|---|
| `swatch-light-paper` `#FBFAF7` | transcrit (tâche 3) |
| `swatch-dark-paper` `#12211B` | transcrit (tâche 3) |
| `swatch-light-surface` `#FFFFFF` | **manquant** |
| `swatch-light-accent` `#2D6A4F` | **manquant** |
| `swatch-dark-surface` `#182A22` | **manquant** |
| `swatch-dark-accent` `#8FBFA8` | **manquant** |

**Pourquoi les transcrire alors que le prototype ne les utilise pas.** Les
quatre manquantes n'ont aucun consommateur dans le prototype : `parametres.css`
ne peint que le fond des vignettes, avec les deux nuances `paper`. On pourrait
donc les laisser de côté au nom du YAGNI. Trois raisons de ne pas le faire.

D'abord, **une famille de six tokens amputée de quatre est un piège**, pas une
économie : l'implémenteur qui construira l'écran Paramètres > Apparence verra
deux `SwatchLightPaperBrush` / `SwatchDarkPaperBrush` et devra deviner si les
quatre autres ont été écartées à dessein ou oubliées. Il a déjà été prouvé
qu'elles peuvent être oubliées.

Ensuite, **P1 livre la traduction complète de `tokens.css`**, et c'est à cette
complétude qu'on la mesure. Un socle qui laisse tomber quatre tokens déclarés
n'est pas un socle terminé, il est terminé « sauf ce qu'on n'a pas vu ».

Enfin le coût est de huit lignes de XAML et de quatre cas de test, et l'ajout
est purement additif : rien d'existant ne change.

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Light.axaml`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Dark.axaml`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/ThemeTests.cs` (modifier)

**Interfaces:**
- Consumes: le bloc de valeurs figées déjà présent en fin des deux fichiers de
  thème, et le test `LesValeursFigeesNeChangentPasAvecLeTheme` de la tâche 3
- Produces: quatre `SolidColorBrush` supplémentaires, **identiques dans les
  deux thèmes** — `SwatchLightSurfaceBrush`, `SwatchLightAccentBrush`,
  `SwatchDarkSurfaceBrush`, `SwatchDarkAccentBrush`

**Ces valeurs ne s'inversent jamais.** `tokens.css` l'explique à l'endroit où
il les déclare : « Nuances fixes pour le sélecteur de thème (Paramètres >
Apparence) : doivent rester constantes quel que soit le thème actif de la page,
donc volontairement en dehors du système de tokens sémantiques. » Une vignette
qui montre à quoi ressemble le thème sombre doit rester sombre même quand
l'application est en clair — sinon elle ne montre plus rien. Les quatre
pinceaux sont donc écrits **à l'identique dans les deux fichiers**, exactement
comme `AuthBrandBgBrush` et les deux nuances `paper` déjà en place.

- [ ] **Step 1: Écrire le test qui échoue**

Dans `src/GenieSoft.Client/GenieSoft.Client.Tests/ThemeTests.cs`, ajouter
quatre `InlineData` au théorème existant `LesValeursFigeesNeChangentPasAvecLeTheme`.
Ne pas créer de nouveau test : celui-ci vérifie déjà exactement la bonne
propriété — même valeur en clair et en sombre.

```csharp
    [InlineData("SwatchLightPaperBrush", "#FBFAF7")]
    [InlineData("SwatchLightSurfaceBrush", "#FFFFFF")]
    [InlineData("SwatchLightAccentBrush", "#2D6A4F")]
    [InlineData("SwatchDarkPaperBrush", "#12211B")]
    [InlineData("SwatchDarkSurfaceBrush", "#182A22")]
    [InlineData("SwatchDarkAccentBrush", "#8FBFA8")]
```

Les deux lignes `SwatchLightPaperBrush` et `SwatchDarkPaperBrush` existent
déjà : les laisser où elles sont, ou les regrouper avec les quatre nouvelles
pour que les six nuances se lisent d'un bloc. Ne pas les dupliquer.

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~LesValeursFigees"`

Expected: 4 nouveaux cas en échec sur `Ressource introuvable`, les cas
existants toujours au vert.

- [ ] **Step 3: Ajouter les quatre pinceaux aux deux thèmes**

Dans `Theme.Light.axaml`, le bloc des valeurs figées se termine aujourd'hui
par `SwatchLightPaperBrush` puis `SwatchDarkPaperBrush`. Le remplacer par les
six nuances dans l'ordre de `tokens.css` :

```xml
  <SolidColorBrush x:Key="SwatchLightPaperBrush">#FBFAF7</SolidColorBrush>
  <SolidColorBrush x:Key="SwatchLightSurfaceBrush">#FFFFFF</SolidColorBrush>
  <SolidColorBrush x:Key="SwatchLightAccentBrush">#2D6A4F</SolidColorBrush>
  <SolidColorBrush x:Key="SwatchDarkPaperBrush">#12211B</SolidColorBrush>
  <SolidColorBrush x:Key="SwatchDarkSurfaceBrush">#182A22</SolidColorBrush>
  <SolidColorBrush x:Key="SwatchDarkAccentBrush">#8FBFA8</SolidColorBrush>
```

Écrire **exactement les mêmes six lignes** dans `Theme.Dark.axaml`, au même
endroit. Ce n'est pas une duplication à factoriser : c'est la façon dont ce
projet exprime « cette valeur ne dépend pas du thème », déjà employée par la
tâche 3 pour `AuthBrandBgBrush`. Le commentaire qui précède le bloc dans
chaque fichier dit déjà pourquoi — le laisser tel quel.

- [ ] **Step 4: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`

Expected: 153 réussis (149 + 4), 0 échec. Puis
`dotnet build src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`
avec 0 avertissement.

- [ ] **Step 5: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Light.axaml \
        src/GenieSoft.Client/GenieSoft.Client/Resources/Theme.Dark.axaml \
        src/GenieSoft.Client/GenieSoft.Client.Tests/ThemeTests.cs
git commit -m "Complète les six nuances du sélecteur de thème"
```

---

### Task 5: Générateur d'icônes — fonctions de conversion

Prouve **D1**. Les 57 symboles ne sont pas des chemins simples : ils mélangent 7 primitives SVG (`circle` ×32, `line` ×47, `path` ×43, `rect` ×32, `polyline` ×23, `polygon` ×2, `ellipse` ×1) et sont rendus **au trait**, pas au remplissage (`fill:none; stroke:currentColor; stroke-width:1.75; stroke-linecap:round; stroke-linejoin:round`). Cette tâche construit et teste les fonctions de conversion ; la tâche 6 les applique au fichier réel.

**Files:**
- Create: `tools/GenieSoft.IconGen/GenieSoft.IconGen.csproj`
- Create: `tools/GenieSoft.IconGen/SvgVersGeometrie.cs`
- Modify: `GenieSoft.slnx`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/SvgVersGeometrieTests.cs`

**Interfaces:**
- Consumes: le projet de tests de la tâche 1
- Produces: `GenieSoft.IconGen.SvgVersGeometrie` — classe statique exposant
  `string Ligne(double x1, double y1, double x2, double y2)`,
  `string Cercle(double cx, double cy, double r)`,
  `string Ellipse(double cx, double cy, double rx, double ry)`,
  `string Rectangle(double x, double y, double largeur, double hauteur, double rayon)`,
  `string Points(string points, bool ferme)`,
  `string Nombre(double valeur)`

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/SvgVersGeometrieTests.cs` :

```csharp
using GenieSoft.IconGen;
using Xunit;

namespace GenieSoft.Client.Tests;

public class SvgVersGeometrieTests
{
    [Fact]
    public void UneLigneDevientUnSegment()
    {
        // <line x1="12" y1="9.5" x2="12" y2="14"/> de i-alert-triangle
        Assert.Equal("M12,9.5 L12,14", SvgVersGeometrie.Ligne(12, 9.5, 12, 14));
    }

    [Fact]
    public void UnCercleDevientDeuxDemiArcs()
    {
        // <circle cx="12" cy="12" r="9"/> de i-alert-circle
        Assert.Equal("M3,12 A9,9 0 1 0 21,12 A9,9 0 1 0 3,12 Z",
            SvgVersGeometrie.Cercle(12, 12, 9));
    }

    [Fact]
    public void UneEllipseUtiliseSesDeuxRayons()
    {
        Assert.Equal("M4,12 A8,5 0 1 0 20,12 A8,5 0 1 0 4,12 Z",
            SvgVersGeometrie.Ellipse(12, 12, 8, 5));
    }

    [Fact]
    public void UnRectangleSansRayonEstUnCheminDroit()
    {
        // <rect x="3" y="3" width="8" height="8"/> — cas sans rx
        Assert.Equal("M3,3 H11 V11 H3 Z", SvgVersGeometrie.Rectangle(3, 3, 8, 8, 0));
    }

    [Fact]
    public void UnRectangleArrondiPoseQuatreArcs()
    {
        // <rect x="3" y="3" width="8" height="8" rx="1.5"/> de i-dashboard
        Assert.Equal(
            "M4.5,3 H9.5 A1.5,1.5 0 0 1 11,4.5 V9.5 A1.5,1.5 0 0 1 9.5,11 " +
            "H4.5 A1.5,1.5 0 0 1 3,9.5 V4.5 A1.5,1.5 0 0 1 4.5,3 Z",
            SvgVersGeometrie.Rectangle(3, 3, 8, 8, 1.5));
    }

    [Fact]
    public void UnePolyligneNEstPasFermee()
    {
        // <path d="M17 14.5l1.6 1.6L22 12.5"/> exprimé en polyline
        Assert.Equal("M17,14.5 L18.6,16.1 L22,12.5",
            SvgVersGeometrie.Points("17,14.5 18.6,16.1 22,12.5", ferme: false));
    }

    [Fact]
    public void UnPolygoneEstFerme()
    {
        // <polygon points="12,3 21,8 12,13 3,8"/> de i-layers
        Assert.Equal("M12,3 L21,8 L12,13 L3,8 Z",
            SvgVersGeometrie.Points("12,3 21,8 12,13 3,8", ferme: true));
    }

    [Fact]
    public void LesPointsAcceptentLesEspacesCommeSeparateurs()
    {
        // SVG autorise "12 3 21 8" autant que "12,3 21,8"
        Assert.Equal("M12,3 L21,8", SvgVersGeometrie.Points("12 3 21 8", ferme: false));
    }

    [Theory]
    [InlineData(12.0, "12")]
    [InlineData(9.5, "9.5")]
    [InlineData(19.3, "19.3")]
    [InlineData(1.25, "1.25")]
    public void LesNombresSontEcritsEnCultureInvariante(double valeur, string attendu)
    {
        // Sur une machine en locale française, 9.5 s'écrirait "9,5" et casserait
        // l'analyse du chemin par Avalonia.
        Assert.Equal(attendu, SvgVersGeometrie.Nombre(valeur));
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~SvgVersGeometrieTests"`
Expected: ÉCHEC de compilation — `CS0246: le nom de type ou d'espace de noms 'GenieSoft.IconGen' est introuvable`.

- [ ] **Step 3: Créer le projet outil**

Créer `tools/GenieSoft.IconGen/GenieSoft.IconGen.csproj` :

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <!-- Bibliothèque à ce stade, volontairement : cette tâche ne livre que des
         fonctions pures, sans point d'entrée. La tâche 6 y ajoute Program.cs et
         bascule le projet en OutputType Exe pour pouvoir le lancer.
         Déclarer Exe dès maintenant donnerait CS5001 (« ne contient pas de
         méthode Main statique ») et la tâche ne compilerait pas. -->
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <IsPackable>false</IsPackable>
  </PropertyGroup>
</Project>
```

Ce projet vit sous `tools/`, **hors de l'arborescence couverte par
`src/GenieSoft.Client/Directory.Packages.props`**. La gestion centralisée des
versions ne s'y applique donc pas. Ce n'est pas un problème tant qu'il ne
référence aucun paquet NuGet — et il n'en a besoin d'aucun : tout ce qu'il
utilise (`System.Xml.Linq`, `System.Globalization`) est dans la bibliothèque de
base. **N'ajouter ni `PackageReference`, ni un second
`Directory.Packages.props`.**

Ce projet est un outil de développement : il ne fait partie d'aucun livrable et n'est référencé par aucun projet applicatif.

- [ ] **Step 4: Écrire les fonctions de conversion**

Créer `tools/GenieSoft.IconGen/SvgVersGeometrie.cs` :

```csharp
using System.Globalization;
using System.Text;

namespace GenieSoft.IconGen;

/// <summary>
/// Convertit les primitives SVG du fichier PLAN/prototype/icons.svg en données
/// de chemin acceptées par la mini-syntaxe de StreamGeometry d'Avalonia.
/// Toutes les fonctions sont pures : mêmes entrées, même sortie, aucun état.
/// </summary>
public static class SvgVersGeometrie
{
    /// <summary>
    /// Écrit un nombre en culture invariante, sans zéros de queue.
    /// Indispensable : sur une machine en locale française, "9.5" deviendrait
    /// "9,5" et Avalonia ne saurait plus analyser le chemin.
    /// </summary>
    public static string Nombre(double valeur) =>
        valeur.ToString("0.####", CultureInfo.InvariantCulture);

    public static string Ligne(double x1, double y1, double x2, double y2) =>
        $"M{Nombre(x1)},{Nombre(y1)} L{Nombre(x2)},{Nombre(y2)}";

    /// <summary>
    /// Un cercle s'exprime en deux demi-arcs : aucune primitive « cercle »
    /// n'existe dans la syntaxe de chemin.
    /// </summary>
    public static string Cercle(double cx, double cy, double r) =>
        Ellipse(cx, cy, r, r);

    public static string Ellipse(double cx, double cy, double rx, double ry)
    {
        var gauche = Nombre(cx - rx);
        var droite = Nombre(cx + rx);
        var centreY = Nombre(cy);
        var rayons = $"{Nombre(rx)},{Nombre(ry)}";
        return $"M{gauche},{centreY} A{rayons} 0 1 0 {droite},{centreY} " +
               $"A{rayons} 0 1 0 {gauche},{centreY} Z";
    }

    /// <param name="rayon">Valeur de l'attribut rx ; 0 pour un rectangle droit.</param>
    public static string Rectangle(double x, double y, double largeur, double hauteur, double rayon)
    {
        var droite = x + largeur;
        var bas = y + hauteur;

        if (rayon <= 0)
        {
            return $"M{Nombre(x)},{Nombre(y)} H{Nombre(droite)} " +
                   $"V{Nombre(bas)} H{Nombre(x)} Z";
        }

        // Le rayon ne peut pas dépasser la moitié du plus petit côté.
        var r = Math.Min(rayon, Math.Min(largeur, hauteur) / 2);
        var arc = $"A{Nombre(r)},{Nombre(r)} 0 0 1";

        return $"M{Nombre(x + r)},{Nombre(y)} " +
               $"H{Nombre(droite - r)} {arc} {Nombre(droite)},{Nombre(y + r)} " +
               $"V{Nombre(bas - r)} {arc} {Nombre(droite - r)},{Nombre(bas)} " +
               $"H{Nombre(x + r)} {arc} {Nombre(x)},{Nombre(bas - r)} " +
               $"V{Nombre(y + r)} {arc} {Nombre(x + r)},{Nombre(y)} Z";
    }

    /// <summary>
    /// Convertit l'attribut points d'un polyline ou d'un polygon.
    /// SVG accepte indifféremment la virgule et l'espace comme séparateurs.
    /// </summary>
    public static string Points(string points, bool ferme)
    {
        var nombres = points
            .Split([' ', ',', '\t', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries)
            .Select(t => double.Parse(t, CultureInfo.InvariantCulture))
            .ToArray();

        if (nombres.Length < 4 || nombres.Length % 2 != 0)
        {
            throw new ArgumentException(
                $"Liste de points invalide : « {points} » donne {nombres.Length} coordonnées.",
                nameof(points));
        }

        var sb = new StringBuilder();
        sb.Append($"M{Nombre(nombres[0])},{Nombre(nombres[1])}");
        for (var i = 2; i < nombres.Length; i += 2)
        {
            sb.Append($" L{Nombre(nombres[i])},{Nombre(nombres[i + 1])}");
        }
        if (ferme) sb.Append(" Z");
        return sb.ToString();
    }
}
```

- [ ] **Step 5: Référencer l'outil depuis le projet de tests**

Dans `src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`, ajouter dans le `<ItemGroup>` des `ProjectReference` :

```xml
    <ProjectReference Include="..\..\..\tools\GenieSoft.IconGen\GenieSoft.IconGen.csproj" />
```

Puis ajouter l'outil à la solution :

```bash
dotnet sln GenieSoft.slnx add tools/GenieSoft.IconGen/GenieSoft.IconGen.csproj
```

- [ ] **Step 6: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~SvgVersGeometrieTests"`
Expected: PASS — 12 cas réussis, 0 échec.

- [ ] **Step 7: Commit**

```bash
git add tools/GenieSoft.IconGen/ GenieSoft.slnx src/GenieSoft.Client/GenieSoft.Client.Tests/
git commit -m "Ajoute les fonctions pures de conversion SVG vers données de chemin"
```

---

### Task 6: Générer les 57 géométries d'icônes

**Files:**
- Create: `tools/GenieSoft.IconGen/Program.cs`
- Modify: `tools/GenieSoft.IconGen/GenieSoft.IconGen.csproj`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Resources/Icons.axaml` (généré)
- Modify: `src/GenieSoft.Client/GenieSoft.Client/App.axaml`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/IconesTests.cs`

**Interfaces:**
- Consumes: `SvgVersGeometrie.Ligne/Cercle/Ellipse/Rectangle/Points/Nombre` (tâche 5)
- Produces: 57 ressources `StreamGeometry` nommées `IconDashboard`, `IconUsers`, `IconUserCheck`, … (le `i-` initial tombe, chaque segment séparé par un tiret devient une capitale). Pour les 6 icônes à éléments pleins, une ressource supplémentaire suffixée `Solid` : `IconWifiSolid`, `IconWifiOffSolid`, `IconAlertTriangleSolid`, `IconAlertCircleSolid`, `IconInfoSolid`, `IconServerOffSolid`

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/IconesTests.cs` :

```csharp
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Xunit;

namespace GenieSoft.Client.Tests;

public class IconesTests
{
    private static StreamGeometry Geometrie(string cle)
    {
        Assert.True(Application.Current!.TryFindResource(cle, out var valeur),
            $"Géométrie d'icône introuvable : {cle}");
        return Assert.IsType<StreamGeometry>(valeur);
    }

    [AvaloniaFact]
    public void LesCinquanteSeptIconesSontPresentes()
    {
        string[] cles =
        [
            "IconDashboard", "IconUsers", "IconUserCheck", "IconLayers", "IconBook",
            "IconEdit", "IconAttendance", "IconWallet", "IconSliders", "IconFileText",
            "IconBarChart", "IconLogOut", "IconSearch", "IconFilter", "IconSort",
            "IconChevronDown", "IconChevronRight", "IconChevronLeft", "IconChevronUp",
            "IconX", "IconCheck", "IconPlus", "IconMore", "IconTrash", "IconDownload",
            "IconUpload", "IconEye", "IconEyeOff", "IconPrinter", "IconQrcode",
            "IconBell", "IconWifi", "IconWifiOff", "IconSync", "IconCloudCheck",
            "IconAlertTriangle", "IconAlertCircle", "IconInfo", "IconMoon", "IconSun",
            "IconLock", "IconMail", "IconPhone", "IconMapPin", "IconIdCard",
            "IconArrowLeft", "IconArrowRight", "IconCalendar", "IconClock",
            "IconUserCircle", "IconGrip", "IconInbox", "IconServerOff", "IconBuilding",
            "IconGlobe", "IconHome", "IconMessage",
        ];

        Assert.Equal(57, cles.Length);
        foreach (var cle in cles)
        {
            var geometrie = Geometrie(cle);
            Assert.False(geometrie.Bounds.IsEmpty(), $"Géométrie vide : {cle}");
        }
    }

    [AvaloniaFact]
    public void LesIconesAElementsPleinsOntLeurGeometrieSeparee()
    {
        // 5 icônes portent un point plein (fill="currentColor" stroke="none")
        // et i-server-off deux points obtenus par des traits de longueur nulle.
        string[] cles =
        [
            "IconWifiSolid", "IconWifiOffSolid", "IconAlertTriangleSolid",
            "IconAlertCircleSolid", "IconInfoSolid", "IconServerOffSolid",
        ];

        foreach (var cle in cles)
        {
            Assert.False(Geometrie(cle).Bounds.IsEmpty(), $"Géométrie pleine vide : {cle}");
        }
    }

    [AvaloniaFact]
    public void UneGeometrieTientDansLaZoneDeDessinDeVingtQuatre()
    {
        // Toutes les icônes ont viewBox="0 0 24 24" : rien ne doit en sortir,
        // sinon la mise à l'échelle par le contrôle Icon serait fausse.
        var bornes = Geometrie("IconDashboard").Bounds;
        Assert.True(bornes.X >= 0 && bornes.Y >= 0, "Géométrie hors de la zone 24×24.");
        Assert.True(bornes.Right <= 24 && bornes.Bottom <= 24, "Géométrie hors de la zone 24×24.");
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~IconesTests"`
Expected: ÉCHEC — « Géométrie d'icône introuvable : IconDashboard ».

- [ ] **Step 3: Écrire le générateur**

D'abord, basculer le projet en exécutable. La tâche 5 l'a créé en bibliothèque
parce qu'il n'avait pas encore de point d'entrée ; maintenant qu'il en gagne
un, ajouter dans le `<PropertyGroup>` de
`tools/GenieSoft.IconGen/GenieSoft.IconGen.csproj` :

```xml
    <OutputType>Exe</OutputType>
```

Sans cette bascule, le `dotnet run` de l'étape 4 échoue. Le commentaire de la
tâche 5 qui explique pourquoi le projet était une bibliothèque peut être
supprimé : il ne décrit plus l'état du fichier.

Créer `tools/GenieSoft.IconGen/Program.cs` :

```csharp
using System.Globalization;
using System.Text;
using System.Xml.Linq;
using GenieSoft.IconGen;

// Usage : dotnet run --project tools/GenieSoft.IconGen -- <icons.svg> <Icons.axaml>
var entree = args.Length > 0 ? args[0] : "PLAN/prototype/icons.svg";
var sortie = args.Length > 1
    ? args[1]
    : "src/GenieSoft.Client/GenieSoft.Client/Resources/Icons.axaml";

var document = XDocument.Load(entree);
var svg = XNamespace.Get("http://www.w3.org/2000/svg");

double Att(XElement e, string nom, double defaut = 0) =>
    e.Attribute(nom) is { } a
        ? double.Parse(a.Value, CultureInfo.InvariantCulture)
        : defaut;

// i-user-check -> IconUserCheck
static string CleDe(string idSvg) => "Icon" + string.Concat(
    idSvg["i-".Length..].Split('-')
        .Select(m => char.ToUpperInvariant(m[0]) + m[1..]));

string ConvertirElement(XElement e) => e.Name.LocalName switch
{
    "path" => e.Attribute("d")!.Value.Replace('\n', ' ').Trim(),
    "line" => SvgVersGeometrie.Ligne(Att(e, "x1"), Att(e, "y1"), Att(e, "x2"), Att(e, "y2")),
    "circle" => SvgVersGeometrie.Cercle(Att(e, "cx"), Att(e, "cy"), Att(e, "r")),
    "ellipse" => SvgVersGeometrie.Ellipse(Att(e, "cx"), Att(e, "cy"), Att(e, "rx"), Att(e, "ry")),
    "rect" => SvgVersGeometrie.Rectangle(
        Att(e, "x"), Att(e, "y"), Att(e, "width"), Att(e, "height"), Att(e, "rx")),
    "polyline" => SvgVersGeometrie.Points(e.Attribute("points")!.Value, ferme: false),
    "polygon" => SvgVersGeometrie.Points(e.Attribute("points")!.Value, ferme: true),
    _ => throw new NotSupportedException($"Primitive SVG non gérée : {e.Name.LocalName}"),
};

var sb = new StringBuilder();
sb.AppendLine("""
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <!-- FICHIER GÉNÉRÉ — ne pas éditer à la main.
       Source : PLAN/prototype/icons.svg
       Régénérer : dotnet run --project tools/GenieSoft.IconGen

       Les icônes se rendent AU TRAIT (design-system.css : fill:none;
       stroke:currentColor; stroke-width:1.75; linecap et linejoin ronds).
       Les clés suffixées Solid portent les éléments à remplir, jamais à tracer. -->
""");

var compteur = 0;
foreach (var symbole in document.Descendants(svg + "symbol"))
{
    var cle = CleDe(symbole.Attribute("id")!.Value);
    var traits = new List<string>();
    var pleins = new List<string>();

    foreach (var e in symbole.Elements())
    {
        var estPlein = e.Attribute("fill")?.Value == "currentColor";
        var epaisseur = e.Attribute("stroke-width")?.Value;

        if (estPlein)
        {
            pleins.Add(ConvertirElement(e));
        }
        else if (epaisseur == "2.5"
                 && e.Name.LocalName == "line"
                 && Att(e, "x1") == Att(e, "x2")
                 && Att(e, "y1") == Att(e, "y2"))
        {
            // i-server-off : deux traits de longueur nulle dont le bout rond
            // dessine un point. Un trait de longueur nulle ne se rend pas de
            // façon fiable ; on le remplace par le disque équivalent (r = 2.5/2).
            pleins.Add(SvgVersGeometrie.Cercle(Att(e, "x1"), Att(e, "y1"), 1.25));
        }
        else
        {
            traits.Add(ConvertirElement(e));
        }
    }

    if (traits.Count > 0)
    {
        sb.AppendLine($"""  <StreamGeometry x:Key="{cle}">{string.Join(" ", traits)}</StreamGeometry>""");
        compteur++;
    }
    if (pleins.Count > 0)
    {
        sb.AppendLine($"""  <StreamGeometry x:Key="{cle}Solid">{string.Join(" ", pleins)}</StreamGeometry>""");
    }
}

sb.AppendLine("</ResourceDictionary>");
File.WriteAllText(sortie, sb.ToString());
Console.WriteLine($"{compteur} icônes écrites dans {sortie}");
```

- [ ] **Step 4: Générer le fichier**

Run :

```bash
dotnet run --project tools/GenieSoft.IconGen
```

Expected: `57 icônes écrites dans src/GenieSoft.Client/GenieSoft.Client/Resources/Icons.axaml`

Si le compte diffère de 57, s'arrêter : soit une primitive n'est pas gérée (une exception l'aura signalé), soit `icons.svg` a changé. **Ne pas ajuster le test pour qu'il corresponde au résultat.**

- [ ] **Step 5: Fusionner Icons.axaml dans App.axaml**

Dans `src/GenieSoft.Client/GenieSoft.Client/App.axaml`, ajouter dans `<ResourceDictionary.MergedDictionaries>`, après `Motion.axaml` :

```xml
                <ResourceInclude Source="avares://GenieSoft.Client/Resources/Icons.axaml" />
```

- [ ] **Step 6: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~IconesTests"`
Expected: PASS — 3 tests réussis, 0 échec.

- [ ] **Step 7: Commit**

```bash
git add tools/GenieSoft.IconGen/Program.cs src/GenieSoft.Client/GenieSoft.Client/Resources/Icons.axaml src/GenieSoft.Client/GenieSoft.Client/App.axaml src/GenieSoft.Client/GenieSoft.Client.Tests/IconesTests.cs
git commit -m "Génère les 57 géométries d'icônes depuis icons.svg (D1 levé)"
```

---

### Task 7: Le contrôle Icon

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Controls/Icon.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Icon.axaml`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/App.axaml`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/ControleIconTests.cs`

**Interfaces:**
- Consumes: les ressources `IconXxx` (tâche 6), `IconMd` (tâche 4), `TestAppBuilder` (tâche 1)
- Produces: `GenieSoft.Client.Controls.Icon`, un `TemplatedControl` avec
  `Geometry? Data` (`StyledProperty`),
  `Geometry? SolidData` (`StyledProperty`),
  `double Size` (`StyledProperty`, défaut 20 — la valeur de `IconMd`),
  et `Foreground` hérité de `TemplatedControl`

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/ControleIconTests.cs` :

```csharp
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using GenieSoft.Client.Controls;
using Xunit;

namespace GenieSoft.Client.Tests;

public class ControleIconTests
{
    private static StreamGeometry Geometrie(string cle)
    {
        Assert.True(Application.Current!.TryFindResource(cle, out var valeur),
            $"Géométrie introuvable : {cle}");
        return (StreamGeometry)valeur!;
    }

    private static Window FenetreAvec(Control contenu)
    {
        var fenetre = new Window { Width = 60, Height = 60, Content = contenu };
        fenetre.Show();
        return fenetre;
    }

    [AvaloniaFact]
    public void LaTailleParDefautEstCelleDIconMd()
    {
        var icone = new Icon { Data = Geometrie("IconDashboard") };
        FenetreAvec(icone);

        // tokens.css : --icon-md: 20px
        Assert.Equal(20.0, icone.Size);
        Assert.Equal(20.0, icone.Bounds.Width, 1);
        Assert.Equal(20.0, icone.Bounds.Height, 1);
    }

    [AvaloniaFact]
    public void LaTailleDemandeeEstRespectee()
    {
        var icone = new Icon { Data = Geometrie("IconSearch"), Size = 16 };
        FenetreAvec(icone);

        // tokens.css : --icon-sm: 16px
        Assert.Equal(16.0, icone.Bounds.Width, 1);
        Assert.Equal(16.0, icone.Bounds.Height, 1);
    }

    [AvaloniaFact]
    public void LIconeSeDessineReellement()
    {
        var icone = new Icon
        {
            Data = Geometrie("IconDashboard"),
            Size = 48,
            Foreground = new SolidColorBrush(Color.Parse("#12211B")),
        };
        var fenetre = FenetreAvec(icone);

        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        // Un fond seul donnerait 1 couleur. Un trait antialiasé de 1,75 px en
        // produit largement plus — c'est la preuve que le tracé a eu lieu.
        Assert.True(CaptureHeadless.NombreDeCouleurs(image!) > 5,
            "L'icône ne s'est pas dessinée : la capture est un aplat.");

        image!.Save(Path.Combine(Path.GetTempPath(), "geniesoft-icone.png"));
    }

    [AvaloniaFact]
    public void UneIconeAElementPleinAcceptSaSecondeGeometrie()
    {
        var icone = new Icon
        {
            Data = Geometrie("IconAlertCircle"),
            SolidData = Geometrie("IconAlertCircleSolid"),
            Size = 48,
        };
        FenetreAvec(icone);

        Assert.NotNull(icone.SolidData);
        Assert.Equal(48.0, icone.Bounds.Width, 1);
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ControleIconTests"`
Expected: ÉCHEC de compilation — `CS0246: le nom de type 'Icon' est introuvable`.

- [ ] **Step 3: Écrire le contrôle**

Créer `src/GenieSoft.Client/GenieSoft.Client/Controls/Icon.cs` :

```csharp
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Icône vectorielle rendue au trait, fidèle au rendu SVG de la maquette
/// (design-system.css : fill:none; stroke:currentColor; stroke-width:1.75;
/// stroke-linecap:round; stroke-linejoin:round).
///
/// Le gabarit met une zone de dessin de 24×24 à l'échelle demandée via un
/// Viewbox : l'épaisseur du trait suit la même mise à l'échelle que dans un
/// SVG, ce qui préserve exactement les proportions d'origine.
/// </summary>
public class Icon : TemplatedControl
{
    public static readonly StyledProperty<Geometry?> DataProperty =
        AvaloniaProperty.Register<Icon, Geometry?>(nameof(Data));

    /// <summary>
    /// Éléments à remplir plutôt qu'à tracer — les 6 icônes qui portent un
    /// point plein. Nulle pour les 51 autres.
    /// </summary>
    public static readonly StyledProperty<Geometry?> SolidDataProperty =
        AvaloniaProperty.Register<Icon, Geometry?>(nameof(SolidData));

    /// <summary>Côté de l'icône en pixels. Défaut 20 = tokens.css --icon-md.</summary>
    public static readonly StyledProperty<double> SizeProperty =
        AvaloniaProperty.Register<Icon, double>(nameof(Size), defaultValue: 20d);

    public Geometry? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    public Geometry? SolidData
    {
        get => GetValue(SolidDataProperty);
        set => SetValue(SolidDataProperty, value);
    }

    public double Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }
}
```

- [ ] **Step 4: Écrire le gabarit**

Créer `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/Icon.axaml` :

```xml
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:controls="using:GenieSoft.Client.Controls">

  <ControlTheme x:Key="{x:Type controls:Icon}" TargetType="controls:Icon">
    <Setter Property="Foreground" Value="{DynamicResource InkBrush}" />
    <Setter Property="Template">
      <ControlTemplate>
        <Viewbox Width="{TemplateBinding Size}"
                 Height="{TemplateBinding Size}"
                 Stretch="Uniform">
          <!-- Zone de dessin fixe 24×24 : le viewBox de tous les symboles SVG -->
          <Canvas Width="24" Height="24">
            <Path Data="{TemplateBinding Data}"
                  Stroke="{TemplateBinding Foreground}"
                  StrokeThickness="1.75"
                  StrokeLineCap="Round"
                  StrokeJoin="Round" />
            <Path Data="{TemplateBinding SolidData}"
                  Fill="{TemplateBinding Foreground}" />
          </Canvas>
        </Viewbox>
      </ControlTemplate>
    </Setter>
  </ControlTheme>
</ResourceDictionary>
```

- [ ] **Step 5: Fusionner le gabarit dans App.axaml**

Dans `src/GenieSoft.Client/GenieSoft.Client/App.axaml`, ajouter dans `<ResourceDictionary.MergedDictionaries>`, après `Icons.axaml` :

```xml
                <ResourceInclude Source="avares://GenieSoft.Client/Resources/Controls/Icon.axaml" />
```

- [ ] **Step 6: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ControleIconTests"`
Expected: PASS — 4 tests réussis, 0 échec.

- [ ] **Step 7: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Controls/ src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/ src/GenieSoft.Client/GenieSoft.Client/App.axaml src/GenieSoft.Client/GenieSoft.Client.Tests/ControleIconTests.cs
git commit -m "Ajoute le contrôle Icon, rendu au trait fidèle au SVG source"
```

---

### Task 8: La galerie de tokens et son export d'images

La porte de sortie du plan. Un écran qui affiche chaque token, exporté en PNG dans les deux thèmes — c'est ainsi qu'une valeur fausse se voit d'un coup d'œil au lieu de se propager dans 37 écrans.

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Views/GalerieTokensView.axaml`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Views/GalerieTokensView.axaml.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/GalerieTokensViewModel.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Views/MainView.axaml`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/GalerieTokensTests.cs`

**Interfaces:**
- Consumes: toutes les ressources des tâches 2, 3, 4, 4b, 4c, 6, 7 ; `Icon` (tâche 7)
- Produces: `GenieSoft.Client.ViewModels.GalerieTokensViewModel` avec
  `IReadOnlyList<EntreeToken> Couleurs`, `IReadOnlyList<EntreeToken> Espacements`, `IReadOnlyList<string> Icones`,
  et l'enregistrement `EntreeToken(string Nom, string Description)`

- [ ] **Step 1: Écrire le test qui échoue**

Créer `src/GenieSoft.Client/GenieSoft.Client.Tests/GalerieTokensTests.cs` :

```csharp
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using GenieSoft.Client.ViewModels;
using GenieSoft.Client.Views;
using Xunit;

namespace GenieSoft.Client.Tests;

public class GalerieTokensTests
{
    // Les images produites servent à la vérification visuelle humaine.
    private static string DossierSortie()
    {
        var dossier = Path.Combine(Path.GetTempPath(), "geniesoft-galerie");
        Directory.CreateDirectory(dossier);
        return dossier;
    }

    [AvaloniaFact]
    public void LaGalerieListeTousLesTokensDeCouleur()
    {
        var vm = new GalerieTokensViewModel();

        // 30 pinceaux sémantiques + 8 valeurs figées (2 de marque auth
        // + 6 nuances du sélecteur de thème) = 38
        Assert.Equal(38, vm.Couleurs.Count);
        Assert.Contains(vm.Couleurs, c => c.Nom == "PaperBrush");
        Assert.Contains(vm.Couleurs, c => c.Nom == "AuthBrandBgBrush");
    }

    [AvaloniaFact]
    public void LaGalerieListeLesNeufPasDEspacement()
    {
        var vm = new GalerieTokensViewModel();
        Assert.Equal(9, vm.Espacements.Count);
    }

    [AvaloniaFact]
    public void LaGalerieListeLesCinquanteSeptIcones()
    {
        var vm = new GalerieTokensViewModel();
        Assert.Equal(57, vm.Icones.Count);
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void LaGalerieSExporteEnImage(string nomVariante)
    {
        Application.Current!.RequestedThemeVariant =
            nomVariante == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;

        var fenetre = new Window
        {
            Width = 1280,
            Height = 1600,
            Content = new GalerieTokensView { DataContext = new GalerieTokensViewModel() },
        };
        fenetre.Show();

        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        // 34 pastilles de couleur, du texte antialiasé et 57 icônes : une
        // galerie réellement rendue dépasse largement la centaine de teintes.
        Assert.True(CaptureHeadless.NombreDeCouleurs(image!) > 100,
            $"L'export {nomVariante} n'a pas rendu la galerie : trop peu de couleurs distinctes.");

        var chemin = Path.Combine(DossierSortie(), $"galerie-tokens-{nomVariante.ToLowerInvariant()}.png");
        image!.Save(chemin);
        Assert.True(new FileInfo(chemin).Length > 0, "Aucun PNG écrit sur le disque.");
    }
}
```

- [ ] **Step 2: Lancer le test pour vérifier qu'il échoue**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~GalerieTokensTests"`
Expected: ÉCHEC de compilation — `CS0246: le nom de type 'GalerieTokensViewModel' est introuvable`.

- [ ] **Step 3: Écrire le ViewModel**

Créer `src/GenieSoft.Client/GenieSoft.Client/ViewModels/GalerieTokensViewModel.cs` :

```csharp
namespace GenieSoft.Client.ViewModels;

/// <param name="Nom">Clé de la ressource, telle qu'employée en XAML.</param>
/// <param name="Description">Son rôle et, quand il existe, le ratio WCAG documenté.</param>
public sealed record EntreeToken(string Nom, string Description);

/// <summary>
/// Alimente l'écran de vérification visuelle du socle de tokens.
/// Les listes sont écrites en dur à dessein : cet écran doit échouer si une
/// ressource disparaît, pas s'adapter silencieusement.
/// </summary>
public sealed class GalerieTokensViewModel
{
    public IReadOnlyList<EntreeToken> Couleurs { get; } =
    [
        new("PaperBrush", "Fond de page"),
        new("SurfaceBrush", "Surface : carte, champ"),
        new("SurfaceSunkenBrush", "Surface enfoncée"),
        new("SurfaceRaisedBrush", "Surface surélevée"),
        new("InkBrush", "Texte principal — 15.98:1 AAA"),
        new("InkMutedBrush", "Texte atténué — 5.42:1 AA"),
        new("InkFaintBrush", "Texte fin : libellés, horodatages — 4.65:1 AA"),
        new("LineBrush", "Filet décoratif"),
        new("LineStrongBrush", "Bordure de composant — 3.53:1 AA"),
        new("Sage600Brush", "Primaire — 6.12:1 AA"),
        new("Sage700Brush", "Primaire survol et appui"),
        new("SageTintBrush", "Fond pâle primaire"),
        new("SageTintStrongBrush", "Fond pâle primaire appuyé"),
        new("HoneyBrush", "Accent secondaire"),
        new("HoneyInkBrush", "Texte sur fond miel — 8.29:1 AAA"),
        new("HoneyTintBrush", "Fond pâle miel"),
        new("DangerBrush", "Danger — 7.21:1 AAA"),
        new("DangerInkBrush", "Texte de danger"),
        new("DangerTintBrush", "Fond pâle danger"),
        new("WarnBrush", "Avertissement — 5.62:1 AA"),
        new("WarnTintBrush", "Fond pâle avertissement"),
        new("InfoBrush", "Information — 6.48:1 AA"),
        new("InfoTintBrush", "Fond pâle information"),
        new("SuccessBrush", "Succès"),
        new("SuccessTintBrush", "Fond pâle succès"),
        new("FocusRingBrush", "Anneau de focus — jamais supprimé"),
        new("SelectedBgBrush", "Fond de sélection"),
        new("DisabledBgBrush", "Fond désactivé"),
        new("DisabledInkBrush", "Texte désactivé — sous AA, volontaire"),
        new("OverlayScrimBrush", "Voile des surfaces flottantes"),
        new("AuthBrandBgBrush", "Panneau de marque auth — figé, ne s'inverse pas"),
        new("AuthBrandFgBrush", "Texte du panneau de marque — figé"),
        new("SwatchLightPaperBrush", "Nuance du sélecteur de thème — figée"),
        new("SwatchLightSurfaceBrush", "Nuance du sélecteur de thème — figée"),
        new("SwatchLightAccentBrush", "Nuance du sélecteur de thème — figée"),
        new("SwatchDarkPaperBrush", "Nuance du sélecteur de thème — figée"),
        new("SwatchDarkSurfaceBrush", "Nuance du sélecteur de thème — figée"),
        new("SwatchDarkAccentBrush", "Nuance du sélecteur de thème — figée"),
    ];

    public IReadOnlyList<EntreeToken> Espacements { get; } =
    [
        new("Space1", "4 px"),
        new("Space2", "8 px"),
        new("Space3", "12 px"),
        new("Space4", "16 px"),
        new("Space6", "24 px"),
        new("Space8", "32 px"),
        new("Space12", "48 px"),
        new("Space16", "64 px"),
        new("Space24", "96 px"),
    ];

    public IReadOnlyList<string> Icones { get; } =
    [
        "IconDashboard", "IconUsers", "IconUserCheck", "IconLayers", "IconBook",
        "IconEdit", "IconAttendance", "IconWallet", "IconSliders", "IconFileText",
        "IconBarChart", "IconLogOut", "IconSearch", "IconFilter", "IconSort",
        "IconChevronDown", "IconChevronRight", "IconChevronLeft", "IconChevronUp",
        "IconX", "IconCheck", "IconPlus", "IconMore", "IconTrash", "IconDownload",
        "IconUpload", "IconEye", "IconEyeOff", "IconPrinter", "IconQrcode",
        "IconBell", "IconWifi", "IconWifiOff", "IconSync", "IconCloudCheck",
        "IconAlertTriangle", "IconAlertCircle", "IconInfo", "IconMoon", "IconSun",
        "IconLock", "IconMail", "IconPhone", "IconMapPin", "IconIdCard",
        "IconArrowLeft", "IconArrowRight", "IconCalendar", "IconClock",
        "IconUserCircle", "IconGrip", "IconInbox", "IconServerOff", "IconBuilding",
        "IconGlobe", "IconHome", "IconMessage",
    ];
}
```

- [ ] **Step 4: Écrire la vue**

Créer `src/GenieSoft.Client/GenieSoft.Client/Views/GalerieTokensView.axaml` :

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:controls="using:GenieSoft.Client.Controls"
             xmlns:vm="using:GenieSoft.Client.ViewModels"
             x:Class="GenieSoft.Client.Views.GalerieTokensView"
             x:DataType="vm:GalerieTokensViewModel"
             Background="{DynamicResource PaperBrush}">

  <ScrollViewer Padding="24">
    <StackPanel Spacing="32">

      <TextBlock Text="Socle de tokens — GénieSoft"
                 FontFamily="{DynamicResource FontUi}"
                 FontSize="{DynamicResource Text3Xl}"
                 FontWeight="{DynamicResource WeightBold}"
                 Foreground="{DynamicResource InkBrush}" />

      <!-- Couleurs -->
      <StackPanel Spacing="12">
        <TextBlock Text="Couleur"
                   FontFamily="{DynamicResource FontUi}"
                   FontSize="{DynamicResource TextXl}"
                   FontWeight="{DynamicResource WeightSemibold}"
                   Foreground="{DynamicResource InkBrush}" />
        <ItemsControl ItemsSource="{Binding Couleurs}">
          <ItemsControl.ItemsPanel>
            <ItemsPanelTemplate>
              <WrapPanel />
            </ItemsPanelTemplate>
          </ItemsControl.ItemsPanel>
          <ItemsControl.ItemTemplate>
            <DataTemplate DataType="vm:EntreeToken">
              <Border Width="280" Margin="0,0,16,16" Padding="12"
                      Background="{DynamicResource SurfaceBrush}"
                      BorderBrush="{DynamicResource LineBrush}"
                      BorderThickness="1"
                      CornerRadius="{DynamicResource RadiusCard}">
                <StackPanel Orientation="Horizontal" Spacing="12">
                  <Border Width="48" Height="48"
                          CornerRadius="{DynamicResource RadiusControl}"
                          BorderBrush="{DynamicResource LineStrongBrush}"
                          BorderThickness="1"
                          Background="{DynamicResource PaperBrush}">
                    <Border CornerRadius="{DynamicResource RadiusControl}"
                            Background="{Binding Nom, Converter={StaticResource RessourceEnPinceau}}" />
                  </Border>
                  <StackPanel VerticalAlignment="Center" Spacing="2">
                    <TextBlock Text="{Binding Nom}"
                               FontFamily="{DynamicResource FontUi}"
                               FontSize="{DynamicResource TextSm}"
                               FontWeight="{DynamicResource WeightMedium}"
                               Foreground="{DynamicResource InkBrush}" />
                    <TextBlock Text="{Binding Description}"
                               FontFamily="{DynamicResource FontUi}"
                               FontSize="{DynamicResource TextXs}"
                               Foreground="{DynamicResource InkFaintBrush}"
                               TextWrapping="Wrap" MaxWidth="180" />
                  </StackPanel>
                </StackPanel>
              </Border>
            </DataTemplate>
          </ItemsControl.ItemTemplate>
        </ItemsControl>
      </StackPanel>

      <!-- Typographie : les 8 paliers -->
      <StackPanel Spacing="12">
        <TextBlock Text="Typographie" FontFamily="{DynamicResource FontUi}"
                   FontSize="{DynamicResource TextXl}"
                   FontWeight="{DynamicResource WeightSemibold}"
                   Foreground="{DynamicResource InkBrush}" />
        <TextBlock Text="3xl 32/40 — Aminata Souleymane" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource Text3Xl}" LineHeight="{DynamicResource Leading3Xl}" Foreground="{DynamicResource InkBrush}" />
        <TextBlock Text="2xl 26/32 — Aminata Souleymane" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource Text2Xl}" LineHeight="{DynamicResource Leading2Xl}" Foreground="{DynamicResource InkBrush}" />
        <TextBlock Text="xl 21/28 — Aminata Souleymane" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextXl}" LineHeight="{DynamicResource LeadingXl}" Foreground="{DynamicResource InkBrush}" />
        <TextBlock Text="lg 18/26 — Aminata Souleymane" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextLg}" LineHeight="{DynamicResource LeadingLg}" Foreground="{DynamicResource InkBrush}" />
        <TextBlock Text="md 16/24 — Aminata Souleymane" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextMd}" LineHeight="{DynamicResource LeadingMd}" Foreground="{DynamicResource InkBrush}" />
        <TextBlock Text="base 14/21 — Aminata Souleymane" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextBase}" LineHeight="{DynamicResource LeadingBase}" Foreground="{DynamicResource InkBrush}" />
        <TextBlock Text="sm 13/20 — Aminata Souleymane" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextSm}" LineHeight="{DynamicResource LeadingSm}" Foreground="{DynamicResource InkMutedBrush}" />
        <TextBlock Text="xs 12/16 — Aminata Souleymane" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextXs}" LineHeight="{DynamicResource LeadingXs}" Foreground="{DynamicResource InkFaintBrush}" />
        <StackPanel Orientation="Horizontal" Spacing="16">
          <TextBlock Text="400 Regular" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextMd}" FontWeight="{DynamicResource WeightRegular}" Foreground="{DynamicResource InkBrush}" />
          <TextBlock Text="500 Medium" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextMd}" FontWeight="{DynamicResource WeightMedium}" Foreground="{DynamicResource InkBrush}" />
          <TextBlock Text="600 SemiBold" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextMd}" FontWeight="{DynamicResource WeightSemibold}" Foreground="{DynamicResource InkBrush}" />
          <TextBlock Text="700 Bold" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextMd}" FontWeight="{DynamicResource WeightBold}" Foreground="{DynamicResource InkBrush}" />
        </StackPanel>
      </StackPanel>

      <!-- Rayons -->
      <StackPanel Spacing="12">
        <TextBlock Text="Rayons" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextXl}" FontWeight="{DynamicResource WeightSemibold}" Foreground="{DynamicResource InkBrush}" />
        <StackPanel Orientation="Horizontal" Spacing="16">
          <Border Width="72" Height="72" Background="{DynamicResource SageTintBrush}" CornerRadius="{DynamicResource RadiusXs}" />
          <Border Width="72" Height="72" Background="{DynamicResource SageTintBrush}" CornerRadius="{DynamicResource RadiusControl}" />
          <Border Width="72" Height="72" Background="{DynamicResource SageTintBrush}" CornerRadius="{DynamicResource RadiusCard}" />
          <Border Width="72" Height="72" Background="{DynamicResource SageTintBrush}" CornerRadius="{DynamicResource RadiusFloat}" />
          <Border Width="72" Height="72" Background="{DynamicResource SageTintBrush}" CornerRadius="{DynamicResource RadiusPill}" />
        </StackPanel>
      </StackPanel>

      <!-- Ombres — traitées comme les rayons : deux surfaces fixes, sans
           machinerie de ViewModel. La marge laisse la place au flou. -->
      <StackPanel Spacing="12">
        <TextBlock Text="Ombres — surfaces flottantes uniquement" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextXl}" FontWeight="{DynamicResource WeightSemibold}" Foreground="{DynamicResource InkBrush}" />
        <StackPanel Orientation="Horizontal" Spacing="48" Margin="16,16,16,32">
          <Border Width="200" Height="96" Padding="16"
                  Background="{DynamicResource SurfaceRaisedBrush}"
                  CornerRadius="{DynamicResource RadiusFloat}"
                  BoxShadow="{DynamicResource ShadowFloat}">
            <StackPanel VerticalAlignment="Center" Spacing="4">
              <TextBlock Text="ShadowFloat" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextSm}" FontWeight="{DynamicResource WeightMedium}" Foreground="{DynamicResource InkBrush}" />
              <TextBlock Text="menus, listes, popovers" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextXs}" Foreground="{DynamicResource InkFaintBrush}" />
            </StackPanel>
          </Border>
          <Border Width="200" Height="96" Padding="16"
                  Background="{DynamicResource SurfaceRaisedBrush}"
                  CornerRadius="{DynamicResource RadiusFloat}"
                  BoxShadow="{DynamicResource ShadowModal}">
            <StackPanel VerticalAlignment="Center" Spacing="4">
              <TextBlock Text="ShadowModal" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextSm}" FontWeight="{DynamicResource WeightMedium}" Foreground="{DynamicResource InkBrush}" />
              <TextBlock Text="modales" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextXs}" Foreground="{DynamicResource InkFaintBrush}" />
            </StackPanel>
          </Border>
        </StackPanel>
      </StackPanel>

      <!-- Espacement -->
      <StackPanel Spacing="12">
        <TextBlock Text="Espacement — grille 4px" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextXl}" FontWeight="{DynamicResource WeightSemibold}" Foreground="{DynamicResource InkBrush}" />
        <ItemsControl ItemsSource="{Binding Espacements}">
          <ItemsControl.ItemTemplate>
            <DataTemplate DataType="vm:EntreeToken">
              <StackPanel Orientation="Horizontal" Spacing="12" Margin="0,0,0,4">
                <TextBlock Text="{Binding Nom}" Width="80" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextSm}" Foreground="{DynamicResource InkMutedBrush}" />
                <Border Height="12" Background="{DynamicResource Sage600Brush}"
                        Width="{Binding Nom, Converter={StaticResource RessourceEnLargeur}}" />
                <TextBlock Text="{Binding Description}" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextXs}" Foreground="{DynamicResource InkFaintBrush}" />
              </StackPanel>
            </DataTemplate>
          </ItemsControl.ItemTemplate>
        </ItemsControl>
      </StackPanel>

      <!-- Les 57 icônes -->
      <StackPanel Spacing="12">
        <TextBlock Text="Icônes — 57" FontFamily="{DynamicResource FontUi}" FontSize="{DynamicResource TextXl}" FontWeight="{DynamicResource WeightSemibold}" Foreground="{DynamicResource InkBrush}" />
        <ItemsControl ItemsSource="{Binding Icones}">
          <ItemsControl.ItemsPanel>
            <ItemsPanelTemplate>
              <WrapPanel />
            </ItemsPanelTemplate>
          </ItemsControl.ItemsPanel>
          <ItemsControl.ItemTemplate>
            <DataTemplate x:DataType="x:String">
              <Border Width="96" Height="72" Margin="0,0,8,8" Padding="8"
                      Background="{DynamicResource SurfaceBrush}"
                      BorderBrush="{DynamicResource LineBrush}" BorderThickness="1"
                      CornerRadius="{DynamicResource RadiusControl}">
                <StackPanel Spacing="6" HorizontalAlignment="Center">
                  <controls:Icon Size="24"
                                 Data="{Binding Converter={StaticResource RessourceEnGeometrie}}"
                                 Foreground="{DynamicResource InkBrush}"
                                 HorizontalAlignment="Center" />
                  <TextBlock Text="{Binding}" FontFamily="{DynamicResource FontUi}"
                             FontSize="{DynamicResource TextXs}"
                             Foreground="{DynamicResource InkFaintBrush}"
                             TextTrimming="CharacterEllipsis" HorizontalAlignment="Center" />
                </StackPanel>
              </Border>
            </DataTemplate>
          </ItemsControl.ItemTemplate>
        </ItemsControl>
      </StackPanel>

    </StackPanel>
  </ScrollViewer>
</UserControl>
```

- [ ] **Step 5: Écrire les trois convertisseurs et le code-behind**

Créer `src/GenieSoft.Client/GenieSoft.Client/Converters/RessourceConverters.cs` :

```csharp
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace GenieSoft.Client.Converters;

/// <summary>Résout une clé de ressource en pinceau — usage strictement réservé
/// à la galerie de tokens, qui est le seul écran à parcourir des noms de
/// ressources en données. Aucun écran métier ne doit faire ça.</summary>
public sealed class RessourceEnPinceau : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string cle && Application.Current!.TryFindResource(cle, out var v) ? v : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class RessourceEnGeometrie : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string cle && Application.Current!.TryFindResource(cle, out var v) ? v as Geometry : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class RessourceEnLargeur : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string cle && Application.Current!.TryFindResource(cle, out var v) && v is double d
            ? d
            : 0d;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
```

Créer `src/GenieSoft.Client/GenieSoft.Client/Views/GalerieTokensView.axaml.cs` :

```csharp
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views;

public partial class GalerieTokensView : UserControl
{
    public GalerieTokensView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
```

Déclarer les convertisseurs comme ressources : dans `src/GenieSoft.Client/GenieSoft.Client/App.axaml`, ajouter l'espace de noms `xmlns:conv="using:GenieSoft.Client.Converters"` sur l'élément `<Application>`, puis, à l'intérieur du `<ResourceDictionary>` d'`Application.Resources` et **après** le bloc `MergedDictionaries` :

```xml
            <conv:RessourceEnPinceau x:Key="RessourceEnPinceau" />
            <conv:RessourceEnGeometrie x:Key="RessourceEnGeometrie" />
            <conv:RessourceEnLargeur x:Key="RessourceEnLargeur" />
```

- [ ] **Step 6: Afficher la galerie dans la fenêtre principale**

Remplacer le contenu de `src/GenieSoft.Client/GenieSoft.Client/Views/MainView.axaml` par :

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:views="using:GenieSoft.Client.Views"
             xmlns:vm="using:GenieSoft.Client.ViewModels"
             x:Class="GenieSoft.Client.Views.MainView">
  <views:GalerieTokensView>
    <views:GalerieTokensView.DataContext>
      <vm:GalerieTokensViewModel />
    </views:GalerieTokensView.DataContext>
  </views:GalerieTokensView>
</UserControl>
```

- [ ] **Step 7: Lancer les tests pour vérifier qu'ils passent**

Run: `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj`
Expected: PASS — la suite complète, 0 échec.

- [ ] **Step 8: Vérifier les deux images exportées**

Run: `ls -la /tmp/geniesoft-galerie/`
Expected: `galerie-tokens-light.png` et `galerie-tokens-dark.png` existent. Leur taille n'est pas un critère — la preuve du rendu est portée par l'assertion sur le nombre de couleurs distinctes ; ces fichiers sont là pour être regardés.

Ouvrir les deux images et vérifier à l'œil : la police est bien Public Sans (et non une police système), les 34 pastilles de couleur sont distinctes dans chaque thème, les 4 valeurs figées sont **identiques** entre les deux images, les 5 rayons sont visiblement différents, les 57 icônes se dessinent toutes au trait et aucune n'est vide.

- [ ] **Step 9: Commit**

```bash
git add src/GenieSoft.Client/GenieSoft.Client/Views/ src/GenieSoft.Client/GenieSoft.Client/ViewModels/ src/GenieSoft.Client/GenieSoft.Client/Converters/ src/GenieSoft.Client/GenieSoft.Client/App.axaml src/GenieSoft.Client/GenieSoft.Client.Tests/GalerieTokensTests.cs
git commit -m "Ajoute la galerie de tokens et son export PNG dans les deux thèmes"
```

---

## Porte de sortie du plan

P1 est terminé quand, et seulement quand :

1. `dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj` passe intégralement — environ 160 cas, 0 échec.
2. `/tmp/geniesoft-galerie/galerie-tokens-light.png` et `-dark.png` existent et ont été **regardés**.
3. Le partenaire humain a validé les deux images.

Le plan P2 (bibliothèque de composants) ne commence pas avant ce troisième point.
