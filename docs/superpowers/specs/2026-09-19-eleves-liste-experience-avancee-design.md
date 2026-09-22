# Éleves — Expérience de consultation avancée (design)

**Contexte :** `ElevesListeView`/`ElevesListeViewModel` reproduisent fidèlement
`PLAN/prototype/eleves.html` sur le plan visuel, mais l'écran ment sur ses
propres affordances : 3 des 4 actions du menu "…" ne mènent nulle part
("Voir la fiche" et "Carte scolaire" ne peuvent pas fonctionner tant
qu'`ElevesFicheViewModel` est figé sur une élève de démonstration unique,
"Modifier" n'a aucun formulaire derrière lui), la recherche et les 2 chips de
filtre sont décoratives, et les boutons "Filtrer"/densité n'ouvrent rien. Cette
conception remplace cet état par une expérience réellement fonctionnelle,
pensée pour dépasser le mockup plutôt que le reproduire — validée par
l'utilisateur (Kader) le 2026-09-19, sur le principe : "ne pas décorer, réparer
la confiance."

**Périmètre :** strictement `src/GenieSoft.Client/GenieSoft.Client/` et
`src/GenieSoft.Client/GenieSoft.Client.Tests/` (mêmes zones interdites que le
plan ModalHost — voir `COORDINATION-EQUIPE.md`). Aucun changement d'API/backend
n'est nécessaire : chaque pilier ci-dessous n'utilise que des données déjà
renvoyées par `GET /api/eleves` (`EleveApiDto` : Id, NumeroMatricule, Prenom,
Nom, StatutEleveId, Actif) et le endpoint déjà câblé
`POST /api/eleves/{id}/changer-statut`.

**Hors périmètre, explicitement :**
- La palette de commandes ⌘K (valeur trop faible sur un écran déjà cherchable).
- Les colonnes Classe / Tuteur principal / Paiement / Dernière activité (l'Api
  ne les fournit pas — les inventer serait mensonger ; elles arriveront dans le
  volet de consultation le jour où l'Api les exposera).
- Le câblage réel de "Modifier" et "Carte scolaire" (aucun formulaire d'édition
  ni de flux d'impression contextualisé n'existe encore).
- Un service de toast applicatif (aucun des 5 piliers validés n'en a besoin).

## Diagnostic → 5 piliers

| # | Aujourd'hui | Décision |
|---|---|---|
| 1 | "Voir la fiche" inerte ; `ElevesFicheViewModel` figé sur une élève fixe | Volet de consultation (peek panel) intégré à la liste + navigation clavier ↑/↓ ; "Ouvrir la fiche complète" transmet enfin la vraie identité de l'élève |
| 2 | 2 chips + bouton "Filtrer" + bouton densité, tous inertes | 1 segmented control réel "Tous · Actifs · Inactifs", filtrage client instantané |
| 3 | 3 boutons d'en-tête à poids visuel égal | 1 seul bouton primaire visible ("Nouvel élève"), le reste dans un menu secondaire "…" |
| 4 | Aucun signal de priorité sur la liste | Bloc "Élèves archivés récemment" avec réactivation en un clic (symétrique d'Archiver) |
| 5 | Tous les avatars ont la même teinte Sage plate | Teinte dérivée du nom, palette de 4 tons déjà existants (jamais de couleur inventée) |

---

## Pilier 1 — Volet de consultation + navigation clavier

### Mise en page

`ElevesListeView` passe d'un unique `StackPanel` pleine largeur à un `Grid`
`ColumnDefinitions="*,Auto"` sous le tableau : la colonne 0 garde le contenu
actuel (toolbar, filtres, tableau, pagination, bulk-bar), la colonne 1 héberge
le volet, `Width="360"` (nouvelle clé `DynamicResource FicheVoletW` dans
`Theme.Light.axaml`/`Theme.Dark.axaml` et `Utilitaires.axaml`, à côté des
largeurs existantes `ModalW`/`ModalWLg` du plan ModalHost — même convention),
`IsVisible="{Binding LigneConsultee, Converter={x:Static ObjectConverters.IsNotNull}}"`.
Le volet est un `Border` `Background="{DynamicResource SurfaceBrush}"`,
`BorderBrush="{DynamicResource LineBrush}"`, `BorderThickness="1,0,0,0"`,
transition d'apparition par `Transitions`/`DoubleTransition` sur `Opacity`
(`DurationBase`/`EaseStandard`, mêmes jetons que `Border.row-actions`
existant) — jamais de glissement de position (translation), qui demanderait un
`RenderTransform` que ce projet n'utilise nulle part ailleurs : cohérence avec
le vocabulaire de mouvement déjà établi.

Contenu du volet (haut vers bas) :
- En-tête : bouton fermeture (`Classes="ghost icon sm"`, `IconX`,
  `Command="{Binding FermerConsultationCommand}"`) aligné à droite.
- Avatar `avatar avatar-lg` (teinté, voir Pilier 5) + nom + matricule + badge
  de statut (mêmes `controls:Badge` que la ligne de tableau).
- Bouton `Classes="primary"` pleine largeur "Ouvrir la fiche complète".
- Bouton `Classes="ghost destructive"` (ou `Classes="ghost"` selon
  `EstActif`) "Archiver" / "Réactiver" — réutilise
  `ArchiverCommand`/`ReactiverCommand` (Pilier 4) avec `CommandParameter=
  {Binding LigneConsultee}`, pour ne pas dupliquer la logique métier entre le
  menu "…" de la ligne et le volet.

### `ElevesListeViewModel`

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

### Sélection de ligne = ouverture du volet, navigation clavier "gratuite"

`ListBox` garde `SelectionMode="Multiple"` (les cases à cocher de sélection
groupée restent indépendantes de la sélection native de `ListBox`, comme
aujourd'hui), mais gagne :

```xml
<ListBox x:Name="ListeEleves"
         ItemsSource="{Binding LignesAffichees}"
         SelectedItem="{Binding LigneConsultee, Mode=TwoWay}"
         ...>
```

`SelectingItemsControl` d'Avalonia déplace `SelectedItem` avec ↑/↓ dès que la
`ListBox` a le focus clavier, y compris en `SelectionMode="Multiple"` (Ctrl/Maj
sont nécessaires pour étendre une multi-sélection ; une flèche seule déplace la
sélection courante) — la navigation clavier du volet n'exige donc AUCUN
gestionnaire de touches écrit à la main, seulement ce binding bidirectionnel.
Cliquer une ligne (y compris sa case à cocher ou son bouton "…", qui
consomment leur propre clic sans empêcher `ListBox` de mettre à jour
`SelectedItem` sur le conteneur parent) ouvre donc le volet sur cette ligne.
Task 1 de l'implémentation DOIT vérifier ce comportement par un test headless
(`AvaloniaFact`, même patron que
`ElevesListeViewFlyoutTests.cs`) avant de considérer le binding acquis — c'est
une hypothèse comportementale, pas un fait déjà vérifié dans ce fichier.

### `ContexteFicheEleve` — mécanisme de transmission (nouveau fichier)

`EntreeEcran.Fabrique` (`MainViewModel.cs`) est un `Func<object>` sans
paramètre, partagé par les 40 entrées de `Ecrans` : changer sa signature pour
transporter un paramètre casserait les 39 autres entrées pour un seul cas
d'usage. Ce projet a déjà un précédent pour ce genre de besoin transversal :
un singleton statique minimal, à la manière de `SessionUtilisateur`/
`ServiceModal.Instance` (aucun conteneur DI n'existe ici). Nouveau fichier
`Services/ContexteFicheEleve.cs` :

```csharp
namespace GenieSoft.Client.Services;

/// <summary>Transmet l'élève à afficher à la prochaine construction
/// d'ElevesFicheViewModel, quand la navigation vient d'ElevesListeViewModel
/// (bouton "Ouvrir la fiche complète" du volet de consultation). Lu UNE
/// SEULE fois par le constructeur d'ElevesFicheViewModel puis remis à null
/// immédiatement, pour qu'une sélection de "Fiche élève" depuis le sélecteur
/// de démonstration (MainViewModel.Ecrans) ne réutilise jamais par accident
/// le contexte d'une navigation précédente.</summary>
public static class ContexteFicheEleve
{
    public static EleveLigne? Prochain { get; set; }
}
```

`ElevesFicheViewModel` (actuellement `sealed class ElevesFicheViewModel :
ViewModelBase`, aucun constructeur explicite) gagne un constructeur qui lit ce
contexte pour surcharger seulement l'identité déjà réelle (nom, matricule,
statut) — **jamais** les Notes/Versements/Fil d'Ariane, qui restent la
démonstration statique existante (leur câblage réel est hors périmètre,
inchangé par cette conception) :

```csharp
public string NomAffiche { get; }
public string MatriculeAffiche { get; }
public bool ActifAffiche { get; }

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
```

`FilAriane` n'est donc plus initialisé en initialiseur de propriété mais dans
le constructeur (dépend désormais de `NomAffiche`). `ElevesFicheView.axaml`
doit lier son en-tête (nom affiché en titre, matricule, badge de statut —
vérifier les lignes exactes lors de l'implémentation, probablement autour du
fil d'Ariane et du bloc d'identité en tête de fiche) à `NomAffiche`/
`MatriculeAffiche`/`ActifAffiche` au lieu du texte actuellement en dur.

### Route `eleves-fiche`

`MainViewModel._ecranParCleNav` gagne une entrée, dans le même bloc que les
autres clés "hors sidebar" (`eleves-nouveau`, etc.) :

```csharp
["eleves-fiche"] = TrouverEcran("Fiche élève"),
```

`ElevesListeViewModel` implémente déjà `IDemandeNavigation` (inchangé) —
`OuvrirFicheComplete` ci-dessus utilise l'événement existant, aucune nouvelle
interface de navigation n'est nécessaire.

---

## Pilier 2 — Segmented control de statut, filtrage réel

Remplace le `StackPanel` des 2 `controls:Chip` (`FiltreCycleVisible`/
`FiltreStatutVisible`, retiré en bloc) et les boutons "Filtrer"/densité de la
toolbar (retirés) par un contrôle à 3 options, réutilisant le patron visuel
`.btn-group` déjà utilisé ailleurs (`Border.bulk-bar`/`btn-group` non trouvé
ici mais le concept existe déjà comme groupe de boutons adjacents avec un état
actif — même idiome que le bouton densité actuel `Background=
"{DynamicResource SurfaceSunkenBrush}"` pour son état "actif").

```csharp
public enum FiltreStatutEleve { Tous, Actifs, Inactifs }

[ObservableProperty]
public partial FiltreStatutEleve FiltreStatut { get; set; } = FiltreStatutEleve.Tous;

public ObservableCollection<EleveLigne> LignesAffichees { get; } = [];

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

`ChargerElevesAsync` appelle `AppliquerFiltre()` à la place du `OnPropertyChanged
(nameof(ToutSelectionne))` final (en plus, pas à la place — les deux sont
nécessaires). `ListBox.ItemsSource` se lie désormais à `LignesAffichees`, pas
à `Lignes` (`Lignes` reste la source de vérité complète, utilisée par
`ToutSelectionne`/`RecalculerSelection`/`AppliquerFiltre`).

XAML (remplace le `Grid` toolbar existant + le `StackPanel` de chips) :

```xml
<StackPanel Orientation="Horizontal" Spacing="1">
  <RadioButton GroupName="FiltreStatut" Classes="segment"
               Content="Tous"
               IsChecked="{Binding FiltreStatut, Converter={StaticResource EnumEgal}, ConverterParameter={x:Static vm:FiltreStatutEleve.Tous}}" />
  <RadioButton GroupName="FiltreStatut" Classes="segment"
               Content="Actifs"
               IsChecked="{Binding FiltreStatut, Converter={StaticResource EnumEgal}, ConverterParameter={x:Static vm:FiltreStatutEleve.Actifs}}" />
  <RadioButton GroupName="FiltreStatut" Classes="segment"
               Content="Inactifs"
               IsChecked="{Binding FiltreStatut, Converter={StaticResource EnumEgal}, ConverterParameter={x:Static vm:FiltreStatutEleve.Inactifs}}" />
</StackPanel>
```

`EnumEgal` (nouveau `IValueConverter` dans `Converters/`, réutilisable) :
compare la valeur liée au `ConverterParameter` et retourne un `bool` ;
`ConvertBack` retourne le `ConverterParameter` si `true`, sinon
`BindingOperations.DoNothing` (patron standard pour un groupe de
`RadioButton` piloté par une seule propriété d'enum — aucun équivalent
n'existe encore dans `Converters/`, celui-ci est le premier). Un
`ControlTheme` `x:Key` avec la classe `segment` doit être ajouté à
`Resources/Controls/` (nouveau fichier `Segmented.axaml` ou ajout à un fichier
existant à trancher par l'implémenteur selon la convention un-fichier-par-
contrôle déjà en place) : apparence `RadioButton` sans le point/cercle
natif, `CornerRadius` `RadiusControl` sur le groupe (coins arrondis
seulement aux extrémités — acceptable de simplifier en un radius uniforme par
bouton avec un `BorderThickness` partagé, à la discrétion de l'implémenteur
tant que le résultat est visuellement un groupe uni), fond
`SageTintBrush`/texte `Sage700Brush` quand coché, `Transparent`/
`InkMutedBrush` sinon — mêmes jetons que le bouton pagination "page courante"
déjà dans ce fichier (`SageTintBrush`/`Sage700Brush`, `ElevesListeView.axaml`
ligne ~454).

---

## Pilier 3 — En-tête réduit à une action

`PageHeader.Actions` passe de 3 boutons à 1 bouton primaire + 1 bouton
secondaire à menu :

```xml
<controls:PageHeader.Actions>
  <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space3}">
    <Button Classes="ghost icon" ToolTip.Tip="Plus d'actions">
      <controls:Icon Data="{DynamicResource IconMore}" Size="{DynamicResource IconSm}" />
      <Button.Flyout>
        <Flyout Placement="BottomEdgeAlignedRight">
          <StackPanel>
            <Button Classes="dropdown-item" ...>Importer</Button>
            <Button Classes="dropdown-item" Command="{Binding NaviguerVersNouvelleInscriptionCommand}">Inscrire un élève</Button>
          </StackPanel>
        </Flyout>
      </Button.Flyout>
    </Button>
    <Button Classes="primary" Command="{Binding NaviguerVersNouvelEleveCommand}">Nouvel élève</Button>
  </StackPanel>
</controls:PageHeader.Actions>
```

Même patron `Button.dropdown-item`/`Flyout` que le menu "…" des lignes du
tableau (`ElevesListeView.axaml` existant) — aucune nouvelle primitive
visuelle. Aucun changement de ViewModel : `NaviguerVersNouvelEleveCommand`/
`NaviguerVersNouvelleInscriptionCommand` existent déjà.

---

## Pilier 4 — "Élèves archivés récemment" + réactivation réelle

Bloc replié par défaut (comme documenté dans la conception validée),
au-dessus du tableau, `IsVisible="{Binding ElevesArchivesRecemment.Count}"`
(masqué s'il n'y a aucun élève inactif — jamais un bloc vide affiché).

### ViewModel

```csharp
public ObservableCollection<EleveLigne> ElevesArchivesRecemment { get; } = [];

[ObservableProperty]
public partial bool BlocAttentionDeplie { get; set; }

[RelayCommand]
private void BasculerBlocAttention() => BlocAttentionDeplie = !BlocAttentionDeplie;
```

Recalculé dans `AppliquerFiltre` (même passage que `LignesAffichees`, sur
`Lignes` non filtrée — le bloc d'attention ignore le segmented control, il
montre TOUJOURS les inactifs, qu'on soit sur l'onglet "Actifs" ou non) :

```csharp
ElevesArchivesRecemment.Clear();
foreach (var ligne in Lignes.Where(l => !l.Actif).Take(5)) ElevesArchivesRecemment.Add(ligne);
```

`Take(5)` : plafond volontaire pour un bloc "glanceable", pas un second
tableau — cohérent avec l'esprit "aperçu, pas duplication" de la conception
validée. Pas de tri par date (aucun champ de date de changement de statut
n'existe dans `EleveApiDto` — inventer un tri par "récence" serait mensonger ;
l'ordre est celui renvoyé par l'Api, inchangé).

### Réactivation

Symétrique exact d'`ArchiverAsync`, sans confirmation modale (réactiver
n'est pas destructif — seul un changement irréversible ou risqué justifie
`ServiceModal.ConfirmerAsync`, voir le principe déjà établi par le plan
ModalHost). L'état "en cours" vit directement sur `EleveLigne`, exactement
comme `EstSelectionne` — pas sur le ViewModel parent : cela évite tout
binding croisé (comparaison de `Guid`) entre le `ItemsControl` du bloc
attention et son `DataContext` ambiant.

`EleveLigne` gagne :

```csharp
[ObservableProperty]
public partial bool EstEnCoursDeReactivation { get; set; }
```

```csharp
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

Réutilise la propriété `ErreurChargement` existante (déjà affichée via
`controls:EmptyState`/`AErreur` sur cet écran) plutôt que d'inventer une
deuxième propriété d'erreur — un échec de réactivation est de la même famille
qu'un échec de chargement pour cet écran (l'utilisateur voit "Impossible de
charger les élèves" se transformer en message de réactivation ; acceptable
car les deux ne peuvent pas se chevaucher dans le temps pour un même
utilisateur). Note : `ChargerElevesAsync` reconstruit entièrement `Lignes`
(nouvelles instances d'`EleveLigne`) — la ligne réactivée avec succès
disparaît donc naturellement du bloc attention au prochain rendu, sans code
dédié ; `EstEnCoursDeReactivation` ne survit à un échec que sur l'instance
existante (remise à `false` dans le `finally`, l'utilisateur revoit "Réactiver"
disponible pour réessayer).

### XAML (bloc attention)

```xml
<Border IsVisible="{Binding ElevesArchivesRecemment.Count}"
        Classes="card"
        ...>
  <StackPanel>
    <Button Classes="ghost" Command="{Binding BasculerBlocAttentionCommand}">
      <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
        <controls:Icon Data="{DynamicResource IconAlertCircle}" Foreground="{DynamicResource WarnBrush}" />
        <TextBlock Text="{Binding ElevesArchivesRecemment.Count, StringFormat='{}{0} élève(s) archivé(s) récemment'}" />
        <controls:Icon Data="{DynamicResource IconChevronDown}" />
      </StackPanel>
    </Button>
    <ItemsControl x:Name="ListeAttention" IsVisible="{Binding BlocAttentionDeplie}"
                  ItemsSource="{Binding ElevesArchivesRecemment}">
      <ItemsControl.ItemTemplate>
        <DataTemplate DataType="vm:EleveLigne">
          <Grid ColumnDefinitions="Auto,*,Auto">
            <Border Classes="avatar avatar-sm" Grid.Column="0"><TextBlock Text="{Binding Initiales}" /></Border>
            <TextBlock Grid.Column="1" Text="{Binding Nom}" />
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

`IconAlertCircle`/`IconChevronDown` : déjà des `DynamicResource` du projet
(vérifiées par grep lors de l'implémentation — `IconAlertCircle` est déjà
utilisé par `controls:EmptyState` plus haut dans ce même fichier).

---

## Pilier 5 — Avatar teinté par élève

Jamais de couleur inventée : réutilise 4 paires ink/tint déjà définies dans
`Theme.Light.axaml`/`Theme.Dark.axaml` (`Sage700Brush`/`SageTintBrush`,
`HoneyInkBrush`/`HoneyTintBrush`, `InfoBrush`/`InfoTintBrush`, et un 4e
"neutre" avec `InkMutedBrush`/`SurfaceSunkenBrush`) — `DangerBrush`/`WarnBrush`
sont exclus délibérément : leur sens sémantique (erreur/alerte) entrerait en
conflit avec un usage purement décoratif sur un avatar.

```csharp
namespace GenieSoft.Client.Utilitaires; // ou Converters/, à trancher selon convention

public static class TeinteAvatar
{
    public static int IndexPourNom(string nom) =>
        Math.Abs(nom.GetHashCode(StringComparison.Ordinal)) % 4;
}
```

`string.GetHashCode()` n'est PAS stable entre exécutions .NET (randomisé par
processus depuis .NET Core) — `GetHashCode(StringComparison.Ordinal)` sur
`string` a le même problème. Utiliser à la place une somme ordinale simple et
déterministe (jamais `GetHashCode`) :

```csharp
public static int IndexPourNom(string nom)
{
    var somme = 0;
    foreach (var c in nom) somme += c;
    return somme % 4;
}
```

Un converter `IMultiValueConverter` ou une propriété calculée sur `EleveLigne`
(plus simple, cohérent avec `Initiales`/`StatutLibelle` déjà calculés dans son
constructeur) expose `int TeinteIndex { get; }`. `ElevesListeView.axaml` et le
volet de consultation utilisent un `ControlTheme`/`Style` avec 4 sélecteurs
`Classes` (`teinte-0`..`teinte-3`) posés sur le `Border.avatar` selon
`TeinteIndex`, chacun fixant `Background`/`Foreground` sur la paire
correspondante — même idiome que `Classes.success`/`Classes.danger` déjà
utilisé sur `controls:Badge` dans ce fichier.

**Test requis (TDD) :** `TeinteAvatarTests.cs` — même nom appelé deux fois
retourne le même index (déterminisme), et une distribution de noms connus
couvre bien les 4 valeurs possibles (pas de test de hasard, un jeu de noms
fixe suffit à documenter le comportement).

---

## Tests

Nouveaux fichiers dans `GenieSoft.Client.Tests/` :
- `TeinteAvatarTests.cs` (Pilier 5, déterminisme).
- `ElevesListeViewModelFiltreTests.cs` (Pilier 2 : `LignesAffichees` reflète
  `FiltreStatut`, `ElevesArchivesRecemment` reflète toujours les inactifs
  indépendamment du filtre).
- `ContexteFicheEleveTests.cs` (Pilier 1 : `ElevesFicheViewModel` lit puis
  efface `ContexteFicheEleve.Prochain` — vérifie qu'une deuxième construction
  sans nouveau contexte retombe sur la démonstration par défaut, pas sur le
  contexte de la fois précédente).
- `ElevesListeViewFlyoutTests.cs` (fichier existant, à COMPLÉTER, pas
  recréer) : ajoute un cas headless vérifiant que sélectionner un item de la
  `ListBox` met à jour `LigneConsultee` (hypothèse comportementale du Pilier 1
  à vérifier avant de s'appuyer dessus).
- `ElevesListeViewModelReactivationTests.cs` (Pilier 4, même patron qu'un
  éventuel test d'`ArchiverAsync` s'il en existe déjà — sinon même style que
  les tests de `ConfirmationViewModelTests.cs` pour un repository/statuts
  factices).

Aucun test pour `ChangerStatutAsync`/`ObtenirStatutsElevesAsync` eux-mêmes
(déjà non testés pour `ArchiverAsync`, cohérence).

## Contraintes globales (héritées et nouvelles)

- Convention de nommage française stricte partout.
- Jamais de couleur/espacement en dur — `DynamicResource` uniquement,
  4 teintes du Pilier 5 explicitement limitées à des paires déjà existantes.
- Zone strictement limitée à `GenieSoft.Client`/`GenieSoft.Client.Tests`.
- Aucune donnée inventée : chaque pilier n'affiche que ce que l'Api fournit
  réellement aujourd'hui.
- Un ViewModel ne montre une confirmation modale (`ServiceModal.ConfirmerAsync`)
  que pour une action destructive/irréversible — jamais pour "Réactiver".
