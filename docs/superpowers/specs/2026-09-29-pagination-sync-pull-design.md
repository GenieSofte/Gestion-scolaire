# Pagination de `/api/sync/pull`

## Contexte

`GET api/sync/pull?curseur={curseur}` renvoie aujourd'hui, en un seul
appel, TOUS les changements du serveur depuis le curseur donné, sans
limite. Recommandation performance §10.3 du rapport du collègue
(`RAPPORT.md`) : « un nouveau poste qui tire tout d'un coup sur ces
volumes est un vrai risque de timeout/mémoire ». Le script de seed a déjà
produit 800 élèves, 6000 notes, 1000 présences, 250 échéanciers — et ces
volumes ne feront que grossir. Un poste neuf (première synchronisation
complète) est le cas le plus exposé : potentiellement des milliers
d'enregistrements en un seul aller-retour HTTP.

## État réel vérifié dans le code

- `TirerChangementsHandler` (`GenieSoft.Application/Synchronisation/
  Queries/TirerChangements/`) appelle `IChangementServeurRepository.
  ObtenirDepuisAsync(etablissementId, curseur, ct)`, qui renvoie la liste
  complète sans limite (`EfChangementServeurRepository.
  ObtenirDepuisAsync`).
- `TirerChangementsReponseDto` (`GenieSoft.Contracts/Synchronisation/`) :
  `(IReadOnlyList<ChangementEntrantDto> Changements, long
  NouveauCurseur)` — aucun mécanisme de pagination ni de version,
  contrairement à `PousserChangementsRequeteDto` qui porte déjà
  `VersionProtocole` (client actuel : 2).
- Côté client, `MoteurSynchronisation.SynchroniserAsync`
  (`GenieSoft.Client.Data/MoteurSynchronisation.cs`) fait un seul appel
  `client.GetFromJsonAsync<TirerChangementsReponseDto>($"api/sync/
  pull?curseur={curseurActuel}", ct)` par cycle de synchronisation (cycle
  programmé toutes les 5 minutes, `ServiceSynchronisationArrierePlan`).
- Aucun client "ancien" à préserver à ce stade du projet (même position
  que pour le chantier de chiffrement, abandonné pour une autre raison) :
  un ajout additif au contrat de réponse ne casse personne.

## Décisions actées

- **Taille de page** : 500 enregistrements par appel.
- **Boucle côté client, dans le même cycle** : plutôt qu'une page par
  cycle programmé (qui laisserait un nouveau poste avec des données
  incomplètes pendant potentiellement plusieurs cycles de 5 minutes),
  `MoteurSynchronisation.SynchroniserAsync` boucle sur `/api/sync/pull`
  jusqu'à épuisement (`PlusDeChangements = false`) avant de considérer le
  pull terminé pour ce cycle. Le push reste un seul appel par cycle (hors
  périmètre — volumes de changements sortants locaux typiquement bien
  plus petits que le volume total côté serveur).
- **Détection "il en reste" sans requête `COUNT` séparée** : le
  repository interroge `tailleMax + 1` lignes ; si la ligne
  supplémentaire (sentinelle) existe, elle est retirée avant de
  construire la réponse et `PlusDeChangements` est posé à `true`.
- **Nom du champ ajouté** : `PlusDeChangements` (booléen,
  `TirerChangementsReponseDto`).
- **Arrêt de boucle sur page entièrement ignorée** : si une page est
  intégralement rejetée par `AppliquerReceptionAsync` (cas déjà existant,
  ex. conflit non résolu — le curseur n'avance pas pour cette page,
  logique déjà présente dans `MoteurSynchronisation.SynchroniserAsync`
  via `toutIgnore`), la boucle s'arrête immédiatement plutôt que de
  retenter indéfiniment la même page dans le même cycle. Le prochain
  cycle programmé (5 min) retentera, comme aujourd'hui pour un pull
  simple ignoré.

## Contrat serveur

```csharp
// GenieSoft.Contracts/Synchronisation/TirerChangementsReponseDto.cs
public sealed record TirerChangementsReponseDto(
    IReadOnlyList<ChangementEntrantDto> Changements,
    long NouveauCurseur,
    bool PlusDeChangements);
```

`IChangementServeurRepository.ObtenirDepuisAsync` gagne un paramètre de
taille de page :

```csharp
Task<IReadOnlyList<ChangementServeur>> ObtenirDepuisAsync(
    Guid etablissementId, long curseur, int tailleMax, CancellationToken ct);
```

`EfChangementServeurRepository.ObtenirDepuisAsync` : `.Take(tailleMax +
1)` après le tri existant par `NumeroSequence`. `TirerChangementsHandler`
retire la ligne sentinelle si présente (`Count > tailleMax`), pose
`PlusDeChangements` en conséquence, calcule `NouveauCurseur` sur les
éléments réellement renvoyés (jamais sur la ligne sentinelle retirée).
`tailleMax` (500) est une constante du handler, pas configurable pour ce
lot (YAGNI — aucun besoin exprimé de le rendre variable).

## Boucle côté client

`MoteurSynchronisation.SynchroniserAsync` remplace son unique appel pull
par une boucle : tant que la dernière réponse a `PlusDeChangements ==
true` ET que le curseur a effectivement avancé (garde contre la boucle
infinie décrite ci-dessus), rappeler `/api/sync/pull` avec le curseur mis
à jour, réappliquer (`AppliquerReceptionAsync`), agréger les compteurs.
`ResultatSynchronisation` (déjà existant) n'a pas besoin d'un nouveau
champ : `Recus`/`Ignores` sont sommés sur toutes les pages du cycle,
`NouveauCurseur` reste le dernier curseur atteint (comportement déjà
correct pour un appelant qui ne voit qu'un seul résultat agrégé par
cycle).

## Hors périmètre (rappel)

- Pagination du push (`/api/sync/push`) — volumes sortants locaux
  typiquement bien plus petits, pas le risque identifié par le rapport.
- Taille de page configurable/adaptative.
- Compression ou format de réponse alternatif (protobuf, etc.).

## Contraintes globales (héritées du reste du projet)

- Nommage français partout, TDD, un commit par tâche.
- Ne jamais toucher `src/GenieSoft.Client/GenieSoft.Client/ViewModels/`,
  `Views/`, `Controls/` — zone du collègue.
- Lancer uniquement les tests filtrés pertinents à chaque tâche.
