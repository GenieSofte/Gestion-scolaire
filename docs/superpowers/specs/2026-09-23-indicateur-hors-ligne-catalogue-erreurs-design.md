# Phase 3 de la feuille de route hors-ligne : indicateur d'état de synchro + catalogue d'erreurs — conception

**Statut** : conception validée en dialogue avec l'utilisateur (2026-09-23).

## Contexte

Suite de la feuille de route hors-ligne de RAPPORT.md (§8.3/§9.4), après la Phase 1 (Documents,
câblage local) et la Phase 2 (navigation Utilisateurs → Fiche utilisateur). Stages et Emploi du
temps restent bloqués (vérifié : ni `LocalStageRepository` ni `LocalCreneauEdtRepository`
n'existent, aucun nouveau commit de Sidikou depuis la fusion). La Phase 3, elle, est indépendante
de Sidikou : « indicateur hors-ligne + catalogue d'erreurs », déjà nommée en RAPPORT.md §10.4.

**Vérifié dans le code avant conception** :
- `ServiceSynchronisationArrierePlan` (`Client/Services`) tourne en tâche de fond (démarrage +
  toutes les 5 min) mais n'expose **aucun état observable** : `ExecuterUnCycleAsync` avale tout
  succès/échec dans un `try/catch` vide, rien n'est jamais lu par le reste de l'application.
- **Découverte utile** : le pied de la sidebar (`AppShell.axaml`, `.sidebar-footer`) porte déjà un
  élément visuel `Border Classes="sync-status"` avec l'icône `IconCloudCheck` et le texte figé
  "Synchronisé à l'instant" — un reliquat du prototype d'origine, jamais branché sur quoi que ce
  soit. Aucune UI nouvelle à construire : câbler l'existant sur un vrai état suffit.
- `AppShell` (`Controls/AppShell.cs`) est un `TemplatedControl` **recréé à chaque navigation**
  (`new AppShell { NavActif = "...", Content = new XxxView() }` dans `MainViewModel.Ecrans`) — pas
  un ViewModel persistant. Toute donnée qu'il affiche doit donc venir d'un état partagé lu à
  chaque (re)construction, pas d'un champ d'instance qui vivrait entre deux navigations.
- Aucun « catalogue d'erreurs » n'existe : les ViewModels affichent `ex.Message` tel quel dans
  leurs `catch (AppelApiEchoueException)`/`catch (DomainException)` — déjà des messages humains
  (serveur/domaine) dans les chemins existants. Le risque réel est une exception **non prévue**
  (`DbUpdateException`, erreur SQLite, etc.) qui remonterait brute jusqu'à l'UI dans un futur
  écran, faute d'un point de traduction central déjà en place.
- Décision de périmètre actée avec l'utilisateur : le catalogue **ne retouche aucun des ~30 écrans
  existants** — le mécanisme est posé, prêt à être appelé par les prochains écrans/retouches,
  jamais un big-bang rétroactif.

## Architecture

### 1. État partagé : `EtatSynchronisation`

Nouvelle classe statique, `src/GenieSoft.Client/GenieSoft.Client/Services/EtatSynchronisation.cs`
— même patron que `SessionUtilisateur` (déjà dans le code, état statique + événement de
changement) :

```csharp
public static class EtatSynchronisation
{
    public static bool? DernierCycleReussi { get; private set; } // null = jamais synchronisé
    public static DateTime? DerniereSynchroReussieLe { get; private set; } // UTC

    public static event EventHandler? Changed;

    public static void EnregistrerReussite(DateTime maintenant) { ... lève Changed ... }
    public static void EnregistrerEchec() { ... lève Changed ... }

    // Pour les tests uniquement — même rôle que SessionUtilisateur.Fermer().
    public static void Reinitialiser() { ... }
}
```

`ServiceSynchronisationArrierePlan.ExecuterUnCycleAsync` appelle `EnregistrerReussite(DateTime.UtcNow)`
juste après un `moteur.SynchroniserAsync` réussi, et `EnregistrerEchec()` dans le `catch` existant
— **aucun détail d'exception n'est stocké ni exposé**, seul le binaire réussi/échoué, cohérent avec
le choix déjà fait de ne jamais remonter le détail technique d'un cycle de synchro à l'utilisateur.

### 2. Câblage `AppShell`

Deux nouvelles `DirectProperty` sur `AppShell`, projetées comme l'est déjà `NavGroupsAffiches` :

- `EtatSynchroIcone` (string, clé de ressource : `IconCloudCheck` / `IconCloudOff`)
- `EtatSynchroTexte` (string, un des 3 libellés ci-dessous)

```
DernierCycleReussi == true  -> IconCloudCheck, "Synchronisé à {DerniereSynchroReussieLe.ToLocalTime():HH:mm}"
DernierCycleReussi == false -> IconCloudOff,  "Hors ligne · vos données sont en sécurité"
DernierCycleReussi == null  -> IconCloudOff,  "Jamais synchronisé"
```

`DerniereSynchroReussieLe` est stocké en UTC (comme `EnregistrerReussite` le reçoit) ; la
conversion `.ToLocalTime()` a lieu uniquement à la projection dans `AppShell`, jamais dans
`EtatSynchronisation` lui-même — même séparation que le reste du client (les DTO/services portent
des `DateTime` UTC, l'affichage convertit au dernier moment).

Le constructeur d'`AppShell` calcule l'état une première fois immédiatement (obligatoire : une
instance neuve est créée à *chaque* navigation, elle doit refléter l'état réel dès l'affichage,
pas attendre le prochain événement) puis s'abonne à `EtatSynchronisation.Changed`. `AppShell`
override `OnDetachedFromVisualTree` pour se désabonner — sans ça, chaque navigation empilerait un
abonnement supplémentaire sur une instance jamais garbage-collectée tant que l'événement statique
la référence : une vraie fuite mémoire sur une session longue (des dizaines de navigations).

`AppShell.axaml` (`Resources/Controls/AppShell.axaml`) : le `Border Classes="sync-status"` déjà
présent passe de littéraux figés à `{TemplateBinding EtatSynchroIcone, Converter=...}` /
`{TemplateBinding EtatSynchroTexte}` (même `RessourceEnGeometrie` déjà utilisé ailleurs dans ce
fichier pour résoudre une clé de ressource en `Geometry`).

### 3. Catalogue d'erreurs : `TraducteurErreurs`

Nouvelle classe statique, `src/GenieSoft.Client/GenieSoft.Client/Services/TraducteurErreurs.cs` :

```csharp
public static class TraducteurErreurs
{
    public static string VersMessageHumain(Exception exception) => exception switch
    {
        AppelApiEchoueException or DomainException => exception.Message,
        _ => "Une erreur inattendue est survenue. Vos données locales restent en sécurité — réessayez dans quelques instants.",
    };
}
```

Pas de nouveau point d'appel dans les écrans existants (décision actée, voir Contexte) : ce lot
livre le mécanisme, à utiliser dans les prochains `catch` génériques que le client ajoutera. Une
ligne de convention est ajoutée à `COLLABORATEUR-DEMARRAGE.md` §5 (conventions non négociables)
pour que la règle survive au-delà de cette session.

## Tests

- `EtatSynchronisationTests.cs` : les 3 états (jamais synchronisé / réussi / échoué), l'horodatage,
  et que `Changed` est bien levé — même soin de réinitialisation entre tests que les tests
  existants sur `SessionUtilisateur` (`Reinitialiser()` en `try/finally`).
- `TraducteurErreursTests.cs` : `AppelApiEchoueException`/`DomainException` → message inchangé ;
  une exception quelconque (`InvalidOperationException` en test) → le message générique fixe.
- **Pas de test dédié sur la projection `AppShell`** (`EtatSynchroIcone`/`EtatSynchroTexte`) — même
  convention que `ProjeterGroupes`, jamais testé directement : transcription déterministe simple,
  pas de logique métier propre. Vérifié manuellement par lancement de l'application (voir État).

## Hors périmètre (explicite)

- Vérification réseau indépendante du cycle de synchro (ping/probe) — écarté par l'utilisateur,
  le résultat du cycle suffit.
- État transitoire « synchronisation en cours » — écarté, un cycle dure quelques secondes.
- Compteur de changements en attente (Outbox) — écarté, touche `Client.Data` (zone Sidikou) et
  nécessiterait le mécanisme de quarantaine de sa Phase 0, pas encore fusionné.
- Retouche des ~30 écrans existants pour utiliser `TraducteurErreurs` — décision actée, un chantier
  séparé si jamais entrepris.

## État

**Statut** : conception validée, rien implémenté à l'écriture de cette spec — le plan
d'implémentation suit (`writing-plans`).
