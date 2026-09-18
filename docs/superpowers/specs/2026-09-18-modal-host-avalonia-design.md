# ModalHost Avalonia — conception

**Statut** : conception validée en dialogue avec l'utilisateur (2026-09-18), en
attente de relecture avant passage à `writing-plans`.

## Contexte

L'application `GenieSoft.Client` (37 écrans Avalonia portés depuis un
prototype HTML) n'a aujourd'hui **aucun mécanisme de modal/dialog**. Toutes
les interactions "Nouveau X" existantes (Élève, Enseignant, Classe, Matière)
sont des pages dédiées, câblées via une convention déjà validée avec
l'utilisateur : objet créé avec son propre cycle de vie → page ; formulaire
court rattaché à un parent → modal ; confirmation destructive → boîte de
confirmation, jamais un modal de saisie.

Plusieurs actions restent à câbler et ont vocation à être des modals :
ajouter un tuteur (depuis la fiche élève), enregistrer un paiement, justifier
une présence, envoyer un rappel, et les confirmations "Archiver / Désactiver
/ Supprimer" sur Élèves, Classes, Enseignants, Matières. Ce document couvre
la conception du **mécanisme réutilisable**, prouvé sur UN cas réel de bout
en bout : la confirmation "Archiver un élève". Les autres modals (tuteur,
paiement, justification, rappel) restent des tâches séparées, chacune avec
son propre contenu métier, une fois ce mécanisme en place.

**Contrainte d'équipe** : l'utilisateur (Kader) travaille en scope "frontend
view only" pour éviter toute collision avec son collègue Sidikou, qui
travaille sur le moteur de synchro offline-first (`Domain/Common`,
`Persistence.Commun`, `Infrastructure/Persistence`, `Application/
Synchronisation`, `Client.Data`, `ServiceAuthLocale.cs` — voir
`COORDINATION-EQUIPE.md`). Cette conception reste entièrement dans
`GenieSoft.Client` (Views/ViewModels/Services), sans toucher à aucune de ces
zones.

## Exploration du code existant (2026-09-18)

- **Aucune infrastructure de modal n'existe** : zéro usage de `ContentDialog`,
  `DialogHost`, ou `Popup` dans tout le code. `FluentAvalonia` n'est référencé
  ni dans `GenieSoft.Client.csproj` ni dans `Directory.Packages.props`.
- **La vraie navigation d'application n'existe pas encore.**
  `ViewModels/MainViewModel.cs` est explicitement un harnais de développement
  temporaire (commentaire de tête : *"Sélecteur d'écrans provisoire... en
  attendant une vraie navigation"*, *"la vraie navigation est explicitement
  hors périmètre... fin de feuille de route"*). `Controls/AppShell.cs`
  (sidebar + contenu) est un `TemplatedControl` réutilisable qui ne route
  jamais rien lui-même — il expose `NavigationDemandee` comme point
  d'extension pur, à charge de l'hôte d'interpréter la clé. Chaque écran est
  reconstruit à neuf à chaque navigation, jamais mis en cache.
  → **Conséquence pour cette conception** : ancrer le `ModalHost` à ce
  harnais temporaire serait fragile. Le `ModalHost` doit vivre au niveau le
  plus stable et le plus haut de l'app : `Views/MainView.axaml`, indépendant
  de ce qui tourne dessous (harnais actuel ou vraie navigation future).
- **Un précédent de découplage existe déjà** : `IDemandeNavigation` permet à
  un écran de liste de demander une navigation sans connaître le mécanisme
  concret. Le mécanisme de modal suit le même esprit (un service, pas un
  couplage direct entre ViewModels).
- **Un précédent d'état partagé en singleton statique existe déjà** :
  `SessionUtilisateur` porte l'état de session de la même manière. Le service
  de modal suit le même patron plutôt que d'introduire un conteneur DI qui
  n'existe nulle part ailleurs dans ce projet.
- **`IEleveRepository`** (`Services/IEleveRepository.cs`) n'expose
  aujourd'hui que `ObtenirElevesAsync` et `CreerEleveAsync` — aucune méthode
  de changement de statut, alors que l'endpoint serveur
  `POST /api/eleves/{id}/changer-statut` existe déjà.
- **`ElevesFicheViewModel.cs` n'a aucune commande câblée** aujourd'hui
  (commentaire explicite : *"Aucune action (Modifier, menu "…", Ajouter un
  tuteur...) n'est câblée"*) — ajouter `ArchiverCommand` est un ajout propre,
  aucun risque de casser une commande existante.
- **Patron de gestion d'erreur déjà établi** (`ElevesNouveauViewModel.
  Inscrire()`) : une simple propriété bindable de texte (ex.
  `StatutFormulaire`), remplie dans un `catch (AppelApiEchoueException ex)`,
  affichée en ligne dans la vue. Aucun mécanisme de toast/bannière globale
  n'existe — ce document réutilise ce même patron plutôt que d'en inventer un
  nouveau.
- **Aucun test n'existe** pour `ServiceEleves` (`CreerEleveAsync`,
  `ObtenirElevesAsync`) — cohérent avec la convention du projet : le câblage
  HTTP pur n'a pas de test dédié, contrairement à la logique métier réelle.

## Décisions validées avec l'utilisateur

1. **Classification** : architecturale — nouveau sous-système transversal
   dont plusieurs futurs écrans dépendront, pas une modification d'un flux
   existant.
2. **Ancrage** : le `ModalHost` vit dans `Views/MainView.axaml` (racine de
   l'app), en couche superposée plein écran (y compris par-dessus la
   sidebar), indépendant du mécanisme de navigation sous-jacent.
3. **API du service** : asynchrone/awaitable (`Task<bool>` pour les
   confirmations, `Task<TResult?>` pour les formulaires) — pas un simple
   événement fire-and-forget comme `NavigationDemandee`, parce que
   l'appelant a structurellement besoin de connaître le résultat avant
   d'agir (ex. ne PAS archiver si l'utilisateur annule).
4. **Approche retenue** : service + overlay réutilisant le `ViewLocator`
   existant (résolution `ViewModel`→`View` par convention de nom, exactement
   comme `EcranActuel` le fait déjà) — écartées : une vraie fenêtre native
   `Window.ShowDialog()` (plus lourd à styliser pour matcher l'identité
   visuelle déjà établie, plomberie de référence à la fenêtre parente en
   plus) et un `TemplatedControl` dédié avec pile de modals (sur-dimensionné,
   aucun cas identifié n'a besoin d'empiler des modals).
5. **Un seul modal actif à la fois** — pas de pile/empilement (YAGNI : aucun
   cas identifié n'ouvre un modal depuis un modal).
6. **Périmètre de cette conception** : le mécanisme générique **et** un
   exemple réel câblé de bout en bout (confirmation "Archiver un élève",
   avec vrai appel Api) — pas un stub. Les autres contenus de modal (tuteur,
   paiement, justification de présence, rappel) restent des tâches séparées.
7. **Petit ajout hors du périmètre strict "Views/ViewModels"** : une méthode
   `ChangerStatutAsync` sur `IEleveRepository`/`ServiceEleves` — jugé sûr par
   l'utilisateur car (a) additif, ne change aucune signature existante, (b)
   hors des zones actives de Sidikou pour l'étape 6a, (c) nécessaire de toute
   façon pour que l'exemple prouve réellement le mécanisme (pas seulement
   l'affichage d'une boîte de dialogue).

## Architecture — composants et fichiers

| Fichier | Rôle |
|---|---|
| `Services/IServiceModal.cs` (nouveau) | Interface : `ConfirmerAsync(...)`, `OuvrirAsync<TResult>(...)` |
| `Services/ServiceModal.cs` (nouveau) | Implémentation `ObservableObject` (CommunityToolkit.Mvvm), exposant `ModalActif`. Singleton statique `ServiceModal.Instance` (même patron que `SessionUtilisateur`) |
| `ViewModels/Modals/ModalViewModelBase.cs` (nouveau) | Classe abstraite générique `ModalViewModelBase<TResult>` : porte le callback de fermeture, expose `protected void Fermer(TResult? resultat)` |
| `ViewModels/Modals/ConfirmationViewModel.cs` (nouveau) | Titre, message, textes des boutons, `EstDestructif` (styling du bouton) |
| `Views/Modals/ConfirmationView.axaml` (nouveau) | Vue générique réutilisable pour TOUTES les confirmations futures du tableau, pas seulement Archiver élève |
| `Views/MainView.axaml` (modifié) | Ajout de la couche overlay : fond semi-transparent + `ContentControl Content="{Binding ModalActif}"`, visible seulement si `ModalActif` n'est pas null |
| `Services/IEleveRepository.cs` + `Services/ServiceEleves.cs` (modifiés) | + `Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)`, appelle `POST /api/eleves/{id}/changer-statut` |
| `ViewModels/Eleves/ElevesFicheViewModel.cs` (modifié) | + `ArchiverCommand`, + propriété d'erreur en ligne (même patron que `StatutFormulaire`) |

### Interface `IServiceModal`

```csharp
public interface IServiceModal
{
    object? ModalActif { get; }

    Task<bool> ConfirmerAsync(
        string titre, string message,
        string texteConfirmer = "Confirmer", string texteAnnuler = "Annuler",
        bool destructif = false);

    Task<TResult?> OuvrirAsync<TResult>(ModalViewModelBase<TResult> viewModel);
}
```

## Flux

1. Clic "Archiver" sur la fiche élève → `ElevesFicheViewModel.ArchiverCommand`.
2. `await ServiceModal.Instance.ConfirmerAsync("Archiver cet élève ?", "...", destructif: true)`.
3. Le service construit un `ConfirmationViewModel`, l'assigne à `ModalActif`
   → l'overlay de `MainView` devient visible, le `ViewLocator` résout
   `ConfirmationViewModel` → `ConfirmationView` (même mécanisme que
   `EcranActuel` aujourd'hui).
4. Clic "Confirmer"/"Annuler" dans la modal → `ConfirmationViewModel` appelle
   `Fermer(true)` ou `Fermer(false)` → le service complète sa `Task`, remet
   `ModalActif = null`.
5. Si `true` : `ElevesFicheViewModel` appelle
   `IEleveRepository.ChangerStatutAsync(...)`, puis rafraîchit la fiche.

## Gestion d'erreur

Réutilise le patron déjà établi (`ElevesNouveauViewModel.Inscrire()`) : une
propriété bindable de texte, remplie dans un `catch (AppelApiEchoueException
ex)`, affichée en ligne dans la vue. Pas de deuxième modal d'erreur, pas de
nouveau mécanisme de notification globale.

## Tests

- **`ServiceModal`** : logique réelle (une seule modal active à la fois,
  complétion de la tâche au bon moment, remise à `null` après fermeture) →
  tests unitaires TDD dans `GenieSoft.Client.Tests`.
- **`IEleveRepository.ChangerStatutAsync`** : pas de nouveau test — cohérent
  avec l'absence de test existant sur `CreerEleveAsync`/`ObtenirElevesAsync`
  (câblage HTTP pur, pas une règle métier nouvelle).

## Hors périmètre (explicitement différé)

- Le contenu métier des autres modals (tuteur, paiement, justification de
  présence, rappel) — chacun est une tâche séparée, une fois ce mécanisme en
  place.
- L'empilement de modals (pile de plusieurs modals ouverts simultanément) —
  aucun cas identifié n'en a besoin.
- `FluentAvalonia` ou toute autre bibliothèque de dialog externe — écarté
  pour préserver l'identité visuelle custom déjà établie sur les 37 écrans
  et éviter une dépendance externe supplémentaire.
- Le remplacement du harnais de navigation temporaire (`MainViewModel`) par
  une vraie navigation — hors périmètre de ce document, déjà noté comme tel
  dans le code existant.

## Auto-relecture

- **Lacunes** : aucun point discuté avec l'utilisateur n'est resté sans
  décision explicite (classification, ancrage, forme de l'API, approche,
  empilement, périmètre, ajout au repository).
- **Cohérence interne** : le flux (section "Flux") correspond exactement aux
  composants déclarés (section "Architecture") — aucune référence à un
  fichier ou une méthode non définie ailleurs dans ce document.
- **Portée** : ce document couvre le mécanisme générique et un seul exemple
  de bout en bout ; il ne couvre pas le contenu des futurs modals
  (explicitement listé en "Hors périmètre").
- **Ambiguïté** : aucune trouvée — chaque décision de la section
  "Décisions validées" a une justification explicite plutôt qu'un choix
  implicite.
