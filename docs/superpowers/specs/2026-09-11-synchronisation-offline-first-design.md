# Synchronisation offline-first — conception

**Statut** : conception validée en dialogue avec l'utilisateur (2026-09-11), en
attente de relecture avant passage à `writing-plans`.

## Contexte

Le backend (`GenieSoft.Domain`/`Application`/`Infrastructure`/`Api`, ~50
entités, ~48 contrôleurs REST, EF Core + PostgreSQL, JWT) est déjà construit
et fonctionnel — voir `docs/superpowers/plans/2026-09-08-synchronisation.md`
pour le détail du travail déjà fait sur `Appareil`/`JournalSynchronisation`/
`JournalConflit`, qui reste un **carnet de bord** (CRUD pur, aucun protocole
push/pull réel) et non le moteur lui-même.

Le client Avalonia (`GenieSoft.Client`, 37 écrans transcrits depuis le
prototype HTML) n'a, à ce stade, **aucune couche de données** : chaque
ViewModel contient des données de démonstration en dur. Le portage visuel
est terminé (voir `.superpowers/sdd/2026-09-07-p2a-primitives/progress.md`) ;
ce document couvre ce qui vient après : rendre le client réellement
fonctionnel, hors-ligne d'abord.

Le backend a été migré de .NET 8 vers .NET 10 avant cette conception (aucune
rupture de compilation constatée) — précisément pour que
`GenieSoft.Client.Data` (ce document) puisse référencer `GenieSoft.Domain`
sans conflit de version de framework.

## Décisions validées avec l'utilisateur

1. **Topologie** : plusieurs appareils par établissement peuvent modifier les
   données hors-ligne en parallèle (ex. PC secrétariat + tablette direction).
   Les conflits sont donc fréquents, pas un cas limite — le moteur doit être
   robuste dès le départ (pas de simplification "un seul appareil").
2. **Portée** : TOUT est modifiable hors-ligne, y compris le référentiel/la
   configuration (Paramètres, types, rôles, année scolaire, grilles
   tarifaires). Aucune table n'est "en ligne uniquement". Conséquence
   directe : le moteur doit être **générique** (un seul mécanisme pour les
   ~50 entités), écrire une synchro sur mesure par entité est hors de
   portée.
3. **Résolution de conflit** : fusion **par champ** (comparaison
   d'horodatage par champ, pas par ligne entière) ; un vrai conflit (même
   champ, horodatages égaux, valeurs différentes) part dans
   `JournalConflit` pour tranchage manuel. Les tables append-only
   (`Paiement`, `Note`, `Presence`, `IncidentDisciplinaire`, `JournalAudit`)
   ne sont jamais fusionnées ni écrasées : insertion seule.
4. **Suppressions** : suppression douce partout, portée par `EntiteBase`
   (`EstSupprime`/`SupprimeLe`/`SupprimeParId`). Aucune suppression dure sur
   une entité synchronisée.
5. **Amorçage d'un nouveau poste** : connexion réseau obligatoire une seule
   fois, au premier lancement — création du schéma SQLite local (migrations
   EF) puis pull initial complet de l'état de l'établissement. Ensuite,
   fonctionnement hors-ligne indéfini.
6. **Connexion hors-ligne** : pas de mécanisme séparé — `Utilisateur` (avec
   son `MotDePasseHash`) et `Role`/`Permission`/`UtilisateurRole`/
   `RolePermission` se synchronisent comme toute autre entité ; la connexion
   hors-ligne réexécute le même algorithme que
   `AuthentifierUtilisateurHandler`, simplement contre SQLite au lieu de
   PostgreSQL. Le JWT réel n'est nécessaire qu'au moment où le
   synchroniseur parle au serveur — jamais pour ouvrir l'app localement.

## Architecture — structure des projets

```
GenieSoft.Domain            (.NET 10) — entités partagées + règles métier
        ▲           ▲
        │           │
GenieSoft.Infrastructure    GenieSoft.Client.Data   ← NOUVEAU (.NET 10)
  (serveur, PostgreSQL)       (client, SQLite)
        ▲                            ▲
        │                            │
GenieSoft.Api  ◄────HTTP/JSON────►  GenieSoft.Client (Avalonia)
        ▲                            ▲
        └────────┬───────────────────┘
        GenieSoft.Contracts  (DTO du protocole de synchro)
```

- **`GenieSoft.Client.Data`** (nouveau projet, référencé par
  `GenieSoft.Client`) : `GenieSoftLocalDbContext` (EF Core + SQLite),
  repositories locaux, Outbox, moteur de synchronisation, service d'auth
  locale.
- **`GenieSoft.Contracts`** (actuellement vide, `Class1.cs` seul) : passe en
  `netstandard2.0` (au lieu de `net10.0`) pour rester référençable à la fois
  par `GenieSoft.Api` (.NET 10) et `GenieSoft.Client.Data` (.NET 10) sans
  contrainte de version — reçoit les DTO du protocole push/pull.
- **Configurations EF** (`XxxConfiguration.cs`, aujourd'hui ~50 fichiers
  dans `Infrastructure`, spécifiques PostgreSQL par endroits) : la partie
  commune (clés, longueurs de colonne, relations) doit devenir partageable
  entre le `DbContext` serveur (Npgsql) et le `DbContext` client (SQLite) —
  soit par extraction dans un projet commun, soit par duplication
  volontaire et documentée si les deux fournisseurs divergent trop pour
  être factorisés proprement. Ce choix précis (extraction vs duplication)
  est laissé à la phase de plan, à trancher fichier par fichier si
  nécessaire — hors du périmètre de cette conception de haut niveau.

## Le mécanisme de suivi des changements

**Un seul mécanisme générique**, porté par `EntiteBase`, dont héritent déjà
toutes les entités :

```csharp
public abstract class EntiteBase
{
    public Guid Id { get; protected set; }
    public DateTime DateCreation { get; protected set; }
    public DateTime? DateModification { get; protected set; }

    // NOUVEAU — synchronisation
    public bool EstSupprime { get; protected set; }
    public DateTime? SupprimeLe { get; protected set; }
    public Guid? SupprimeParId { get; protected set; }
    public string HorodatagesChamps { get; protected set; } = "{}";
}
```

- **`HorodatagesChamps`** : JSON `{ "NomPropriete": "2026-09-10T14:03:00Z", ... }`
  — un horodatage UTC par propriété métier modifiable de l'entité (PAS
  `Id`/`DateCreation` ; `EstSupprime` a sa propre clé, traité comme un champ
  parmi d'autres pour la fusion — une suppression est "juste" un champ qui
  change).
- **Algorithme de fusion** (appliqué aussi bien au push serveur qu'au pull
  client, c'est LE même algorithme des deux côtés) : pour chaque champ
  entrant, comparer son horodatage à celui déjà stocké pour ce champ.
  - Horodatage entrant plus récent → le champ entrant remplace la valeur
    stockée, l'horodatage stocké est mis à jour.
  - Horodatage stocké plus récent ou égal avec valeur identique → aucun
    changement, la valeur entrante est ignorée (déjà appliquée, ou
    dépassée).
  - Horodatages égaux, valeurs différentes → **vrai conflit** : la valeur
    stockée n'est PAS modifiée, mais une entrée est journalisée dans
    `JournalConflit` avec `DonneesConflit` = JSON listant, pour chaque champ
    en conflit, `{ champ, valeurLocale, valeurDistante, horodatage }`.
- **Tables append-only** : marquées comme telles dans le code (interface de
  marqueur `IEntiteAjoutSeul`, par exemple) — aucune fusion n'est jamais
  tentée, chaque entrée entrante devient une insertion.
- **Coût de cette section** : une migration backend
  (`AjoutChampsSynchronisation`) qui `ALTER` les ~50 tables existantes ; le
  même schéma reproduit côté SQLite ; tous les repositories/queries
  ajoutent `WHERE EstSupprime = false` à leurs lectures (sauf, le cas
  échéant, un futur écran d'administration qui aurait besoin de voir les
  éléments supprimés — hors périmètre ici).

## Côté serveur — journal des changements et endpoints

**Nouvelle table `ChangementServeur`** (append-only) :

| Colonne | Type | Note |
|---|---|---|
| `EtablissementId` | Guid | |
| `NumeroSequence` | long | compteur **par établissement**, pas global |
| `NomTable` | string | |
| `EnregistrementId` | Guid | |
| `TypeOperation` | enum | Creation / Modification |
| `DateApplication` | DateTime | UTC, serveur |

Chaque écriture serveur qui touche une entité synchronisée (qu'elle vienne
d'un push de synchro ou, plus tard, d'un futur écran web) ajoute une ligne
ici. C'est ce qui rend `GET /sync/pull?curseur=N` une requête indexée
triviale plutôt qu'un scan des ~50 tables.

**Deux nouveaux endpoints** (les seuls réellement nouveaux — les 3
contrôleurs `Appareils`/`JournauxSynchronisation`/`JournauxConflit`
existants encadrent le cycle, voir plus bas) :

- `POST /api/sync/push` — `PousserChangementsRequete { AppareilId,
  Changements: [{ IdChangement (Guid, généré client, clé d'idempotence),
  NomTable, EnregistrementId, TypeOperation, Champs (JSON valeurs),
  HorodatagesChamps (JSON) }] }`. Applique chaque changement avec
  l'algorithme de fusion ci-dessus, journalise les vrais conflits, répond
  `PousserChangementsReponse { Resultats: [{ IdChangement, Statut
  (Applique/Fusionne/Conflit), JournalConflitId? }] }`.
- `GET /api/sync/pull?curseur={long}` — `TirerChangementsReponse {
  Changements: [...même forme...], NouveauCurseur: long }`.

**Idempotence** : `IdChangement` (généré côté client, une seule fois par
changement, jamais régénéré sur retry) est la clé qui protège les tables
append-only d'une double insertion si un push échoue après avoir été reçu
mais avant que le client ne reçoive la confirmation (coupure réseau en plein
échange). Le serveur garde trace des `IdChangement` déjà appliqués
(réutilisable : `ChangementServeur` peut porter cet id) et rejette silencieusement
un doublon plutôt que de le réappliquer.

**Le cycle complet** (déclenché par le synchroniseur client, section
suivante) :

```
1. POST /api/journaux-synchronisation/commencer        (déjà existant)
2. POST /api/sync/push       — vide l'Outbox local vers le serveur
3. GET  /api/sync/pull        — récupère les changements des autres appareils/écoles
4. POST /api/journaux-synchronisation/{id}/terminer     (déjà existant,
                                met à jour Appareil.DerniereSync en effet de bord)
   ou .../echouer si une étape échoue                     (déjà existant)
```

## Côté client — `GenieSoft.Client.Data`

- **`GenieSoftLocalDbContext`** (EF Core + `Microsoft.EntityFrameworkCore.Sqlite`)
  — mêmes entités `GenieSoft.Domain`, même mécanisme de suivi des
  changements que le serveur.
- **Table `ChangementSortant` (l'Outbox)** — remplie automatiquement par un
  **intercepteur `SaveChanges`** d'EF Core (`ISaveChangesInterceptor`) :
  toute insertion/modification/suppression sur une entité synchronisée,
  quel que soit l'écran qui l'a déclenchée, produit une ligne d'Outbox
  (table, id, champs changés + valeurs, horodatages) **sans qu'aucun
  ViewModel n'ait à s'en préoccuper**. C'est ce qui rend le mécanisme
  générique plutôt qu'à câbler écran par écran.
- **`MoteurSynchronisation`** — service hébergé en tâche de fond, déclenché
  par (a) un minuteur périodique, (b) le bouton "Synchroniser" déjà présent
  visuellement dans le pied de sidebar (`AppShell`, jusqu'ici décoratif),
  (c) éventuellement le retour de connectivité détecté. Vérifie la
  connectivité avant de tenter le cycle ; sinon, no-op silencieux (l'Outbox
  continue de s'accumuler, rien ne bloque l'utilisateur).
- **`ServiceAuthLocale`** — réexécute l'algorithme de
  `AuthentifierUtilisateurHandler` contre les repositories locaux :
  recherche l'utilisateur (par établissement + nom d'utilisateur) dans la
  table `Utilisateur` locale, vérifie le mot de passe contre
  `MotDePasseHash` (synchronisé), résout les permissions via les tables
  `Role`/`Permission`/`UtilisateurRole`/`RolePermission` locales. Produit
  une session locale (pas de JWT) ; le JWT n'est demandé au serveur que
  lorsque le moteur de synchronisation en a besoin pour s'authentifier
  au push/pull.

## Impact sur les 37 écrans et ordre de mise en œuvre

- Chaque ViewModel perd ses données en dur et reçoit un repository local
  (`IEleveRepository`, etc., implémenté dans `GenieSoft.Client.Data`) —
  mécanique, à répéter pour chacun des 37 écrans, pas de nouvelle
  conception par écran une fois le patron posé sur le premier.
- **Nouvel écran, absent du prototype HTML** : "Conflits à résoudre" — la
  file `JournalConflit`, où un responsable choisit quelle valeur garder
  pour chaque vrai conflit détecté. À concevoir (brainstorming dédié) une
  fois le moteur lui-même construit et démontré.

**Ordre de construction proposé** (chaque étape prouve la précédente avant
la suivante) :

1. `EntiteBase` (les 4 nouveaux champs) + migration backend — sur le
   backend d'abord, sans risque puisque `GenieSoft.Client.Data` n'existe
   pas encore.
2. `GenieSoft.Client.Data` : squelette du projet + `GenieSoftLocalDbContext`
   + migrations EF SQLite locales.
3. Endpoints `/api/sync/push` et `/api/sync/pull` côté API + table
   `ChangementServeur`.
4. Le moteur de synchro + l'Outbox, prouvés **sur une seule entité**
   (`Eleve`, la plus simple) bout-en-bout : créer un élève hors-ligne,
   synchroniser, vérifier qu'il arrive sur le serveur ET qu'un 2e appareil
   le reçoit à son propre pull.
5. Auth locale + écran de connexion réellement câblé (remplace l'écran
   `ConnexionView` actuellement inerte).
6. Généraliser le mécanisme validé à l'étape 4 à toutes les entités
   restantes.
7. Brancher les 37 ViewModels un par un sur les vrais repositories locaux
   (le plus gros volume de travail, mais répétitif une fois le patron
   posé).
8. Concevoir et construire l'écran "Conflits à résoudre".

## Contraintes globales

1. **Conventions de nommage** : français partout, cohérent avec
   l'existant (`Eleve`, `MotDePasseHash`, `EstSupprime`, etc.) — jamais de
   mélange anglais/français dans un même nom.
2. **Discipline de tests** : le backend existant (`Domain`/`Application`/
   `Infrastructure`/`Api`) a été construit en TDD strict (xUnit, un test
   par règle métier) — cette convention **continue** pour tout le travail
   de cette conception qui touche `EntiteBase`, le moteur de fusion, les
   endpoints push/pull, et `GenieSoft.Client.Data` (Outbox, moteur de
   synchro, auth locale) : c'est de la logique métier/protocole, pas de la
   transcription visuelle. **Seule l'étape 7** (brancher les 37 ViewModels
   sur les repositories) reste sans tests nouveaux, dans la continuité du
   pivot déjà acté pour tout le portage Avalonia — c'est du câblage, pas
   une règle métier nouvelle à chaque écran.
3. **Idempotence obligatoire** sur `/sync/push` (voir section dédiée) —
   toute implémentation qui ignore `IdChangement` est un défaut, pas une
   simplification acceptable.
4. **`EtablissementId` toujours dérivé du contexte serveur (JWT)**, jamais
   accepté tel quel dans le corps d'une requête de synchro — même
   convention anti-IDOR que le reste de l'API.
5. **Aucune suppression dure** sur une entité qui hérite d'`EntiteBase` une
   fois cette conception implémentée.

## Hors périmètre (explicitement différé)

- Le chiffrement au repos du fichier SQLite local (le mot de passe haché
  d'un utilisateur y transite, ce qui est acceptable — un hash bcrypt/argon2
  est conçu pour être stocké — mais un chiffrement de fichier type SQLCipher
  reste une amélioration de sécurité future, pas un prérequis pour un
  premier moteur fonctionnel).
- La politique exacte de retry/backoff réseau du moteur de synchronisation
  (nombre de tentatives, délai) — à préciser dans le plan d'implémentation,
  pas dans cette conception.
- L'écran "Conflits à résoudre" (conception visuelle et mécanique propre,
  différée après la preuve du moteur sur `Eleve`, étape 4).
- Toute agrégation multi-établissements côté web/reporting central — hors
  sujet, ce document ne couvre que le chemin école ↔ serveur.
- L'extraction ou la duplication des configurations EF partagées
  (mentionnée en section Architecture) — détail d'implémentation à trancher
  en phase de plan.

## Auto-relecture

- **Lacunes** : aucune section du dialogue de conception n'est restée sans
  décision explicite (topologie, portée, conflits, suppressions, amorçage,
  auth hors-ligne — les 6 décisions validées couvrent tout ce qui a été
  discuté).
- **Cohérence interne** : l'algorithme de fusion (section "mécanisme de
  suivi") est le MÊME des deux côtés (push serveur, pull client) — vérifié,
  aucune divergence décrite entre les deux usages.
- **Portée** : ce document couvre la conception du moteur ; il ne couvre
  PAS le détail entité-par-entité (quels champs de `Eleve` sont
  "append-only" vs "fusionnables" par exemple) — c'est le niveau de détail
  attendu d'un plan d'implémentation, pas d'une conception.
- **Ambiguïté** : le point non tranché ici (configurations EF partagées vs
  dupliquées) est explicitement marqué "à trancher en phase de plan" plutôt
  que laissé implicite.
