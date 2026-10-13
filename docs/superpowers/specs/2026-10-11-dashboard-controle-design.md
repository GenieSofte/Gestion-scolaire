# Dashboard de contrôle (monitoring + onboarding) — V1

## Contexte

GenieSoft évolue vers un modèle SaaS multi-établissements : l'API centrale
(ASP.NET Core, une seule base Postgres partagée, isolation déjà en place
par `EtablissementId`) sert plusieurs clients, chacun avec son client
desktop Avalonia + sa base SQLite locale synchronisée. Aujourd'hui, deux
opérations n'ont aucune interface :

- **Onboarder un nouvel établissement** : possible uniquement via
  `POST /api/amorcage/etablissement` (`AmorcageController.cs`), protégé
  par une clé secrète unique et globale (`X-Cle-Amorcage`), appelée à la
  main (curl). Aucune traçabilité par client, aucune UI.
- **Surveiller l'état de synchro de chaque client et compter ses élèves
  actifs** (pour la facturation) : les données existent déjà
  (`JournalSynchronisation`, `Appareil.DerniereSync`, `Eleve.Actif`) mais
  rien ne les expose — il faudrait interroger la base à la main.

Décision explicite du propriétaire du produit : les clients ne doivent
**pas** pouvoir créer un établissement eux-mêmes à volonté — seul
l'opérateur du SaaS (l'utilisateur de ce dépôt) déclenche un onboarding,
depuis un outil qu'il contrôle.

## Exigence de sécurité non négociable

> « Même si le dashboard est piraté, on ne doit pas pouvoir accéder à
> l'API. »

Ce n'est pas une réduction de portée d'un jeton (un jeton à portée
réduite reste un chemin vers l'API s'il est volé) : c'est une coupure
réelle de connectivité. Le dashboard ne doit, par défaut, détenir aucun
identifiant qui atteigne l'API applicative — avec une seule exception
explicitement acceptée (onboarding, voir plus bas), après avoir pesé le
compromis avec le propriétaire du produit.

## Portée de la V1

**Dans le périmètre :**
1. Lecture seule : liste des établissements, leurs appareils, dernière
   synchro par appareil, historique succès/échec de synchronisation.
2. Nombre d'élèves actifs par établissement (métrique de facturation).
3. Création d'un nouvel établissement (admin + rôle), depuis un
   formulaire du dashboard.
4. Authentification du dashboard lui-même (accès réservé à l'opérateur,
   pas aux clients).

**Hors périmètre (V1), explicitement écarté pendant le brainstorming :**
- Total des paiements/revenus par établissement — seul le nombre
  d'élèves actifs sert de métrique de facturation pour l'instant.
- Accès des administrateurs de chaque établissement au dashboard (accès
  réservé à l'opérateur uniquement).
- Actions de gestion du cycle de vie (suspendre/réactiver un
  établissement) — rien n'existe encore dans le domaine pour "suspendre".
- Réplique Postgres dédiée (streaming replication) — écartée pour la V1
  au profit d'une connexion directe à la base primaire avec un rôle
  restreint (voir Approches). À reconsidérer si le volume de requêtes du
  dashboard devient une vraie charge sur la base de production, ou si le
  plan Postgres utilisé vient à le permettre.
- Export unidirectionnel périodique (ETL) — écarté : le temps réel est
  requis.

## Approches envisagées (décision actée)

| Approche | Isolation | Fraîcheur | Coût |
|---|---|---|---|
| **A — connexion Postgres directe, rôle dédié restreint (retenue)** | Forte : aucun accès API ; lecture bornée à des tables/vues précises | Temps réel | Faible, faisable avec Postgres standard |
| B — réplique Postgres dédiée | Très forte | Temps réel (léger délai de réplication) | Nécessite un plan Postgres avec répliques — pas disponible aujourd'hui, à revisiter plus tard |
| C — export unidirectionnel périodique | Maximale (zéro connexion live) | Délai de quelques minutes | Écartée : temps réel requis |

**Retenue : A**, avec une évolution possible vers B si le besoin grossit.

## Architecture

Deux composants hébergés **sur un compte/réseau séparé** de l'API
GenieSoft (décision explicite — un piratage du compte d'hébergement de
l'API ne doit pas automatiquement menacer le dashboard, et vice versa) :

- **Backend du dashboard** : petite application (recommandé : .NET, pour
  rester dans l'écosystème déjà maîtrisé ; n'a plus d'impact sur la
  compatibilité du hachage des mots de passe puisque ce hachage reste
  entièrement côté API GenieSoft — voir plus bas).
- **Frontend du dashboard** : pages simples (tableau établissements,
  formulaire de création). Pas de framework lourd nécessaire pour un
  usage à un seul opérateur.

Le dashboard communique avec la production par **deux canaux distincts,
jamais mélangés** :

### Canal 1 — Lecture (monitoring + comptage élèves)

Connexion Postgres directe depuis le backend du dashboard, via un rôle
SQL dédié `dashboard_lecture`, créé spécifiquement pour cet usage :

```sql
GRANT SELECT ON etablissement, appareil, journal_synchronisation
  TO dashboard_lecture;

CREATE VIEW dashboard_nombre_eleves AS
SELECT etablissement_id,
       COUNT(*) FILTER (WHERE actif) AS nombre_actifs,
       COUNT(*)                       AS nombre_total
FROM eleve
GROUP BY etablissement_id;

GRANT SELECT ON dashboard_nombre_eleves TO dashboard_lecture;
```

Point clé : `dashboard_lecture` n'a **jamais** de droit sur la table
`eleve` elle-même, seulement sur la vue agrégée. Même en cas de
compromission totale de ce rôle, l'attaquant obtient un nombre par
établissement, jamais une ligne individuelle (nom, date de naissance,
matricule...). Idem pour les autres tables métier (paiement, utilisateur,
etc.) : aucun droit, jamais.

Si l'hébergeur Postgres le permet, restreindre en plus les IP autorisées
à se connecter avec ce rôle à celles du dashboard (défense en
profondeur, en sus de la restriction par droits SQL).

### Canal 2 — Création d'établissement (la seule écriture)

Exception explicitement acceptée après avoir pesé le compromis avec le
propriétaire du produit (voir "Décision actée" ci-dessous) : le backend
du dashboard appelle, **serveur à serveur** (jamais depuis le
navigateur), l'endpoint déjà existant :

```
POST /api/amorcage/etablissement
X-Cle-Amorcage: <secret dédié au dashboard>
```

qui réutilise `AmorcerEtablissementHandler` (déjà testé, déjà validé par
`AmorcerEtablissementValidator`) sans aucune duplication de logique
métier côté dashboard.

**Décision actée** : réutiliser l'endpoint existant plutôt qu'écrire
directement en base avec un rôle d'écriture dédié. Compromis assumé :
cette unique action donne au dashboard un identifiant qui atteint l'API
(un seul endpoint, jamais les autres) — ce n'est plus "zéro accès API"
au sens strict, mais une exception unique, étroite et délibérée, pesée
contre le coût de dupliquer/maintenir manuellement ~30 lignes de logique
déjà testée côté API. Durcissements compensatoires (voir section
suivante) pour que cette seule exception reste aussi sûre que possible.

## Durcissement du canal 2 (clé d'amorçage)

- **Clé dédiée** : générer une nouvelle valeur `X-Cle-Amorcage`
  spécifiquement pour le dashboard avant mise en service — ne jamais
  réutiliser une clé qui aurait servi à des appels manuels (curl) par le
  passé.
- **Limitation de débit** côté API sur `POST /api/amorcage/etablissement`
  (ex. N créations max par heure) — si la clé fuit, l'abus reste borné.
- **Alerte à chaque création réussie** (log structuré + notification,
  email par exemple) — cet endpoint devient une cible de plus grande
  valeur dès qu'un dashboard existe ; toute activité inhabituelle doit
  être visible rapidement, pas découverte après coup.
- La comparaison à temps constant du secret
  (`CryptographicOperations.FixedTimeEquals`, déjà en place dans
  `AmorcageController`) ne change pas.

## Authentification du dashboard lui-même

Un compte admin unique (l'opérateur), **totalement séparé** du système
`Utilisateur`/JWT de GenieSoft — un piratage de l'un ne doit rien révéler
ni donner accès à l'autre :
- Identifiants configurés via variables d'environnement du dashboard
  (jamais dans une base partagée avec l'API).
- Mot de passe haché, session par cookie après connexion.
- Pas de table dédiée nécessaire pour un seul utilisateur.
- **Recommandé, pas bloquant pour la V1** : ajouter une 2FA (TOTP,
  standard) rapidement après la mise en service, étant donné ce que ce
  compte protège (chaîne de connexion Postgres + clé d'amorçage).

## Gestion des secrets

Vivent **uniquement** dans les variables d'environnement de
l'hébergement du dashboard, jamais commitées, jamais envoyées au
frontend/navigateur :
- Chaîne de connexion du rôle `dashboard_lecture`.
- Valeur de `X-Cle-Amorcage` dédiée au dashboard.
- Identifiants du compte admin du dashboard.

L'accès à l'hébergement du dashboard devient de facto un accès complet
au système d'onboarding/facturation — à restreindre au seul opérateur.

## Flux de données (résumé)

- **Monitoring + comptage** : Frontend → Backend dashboard → requête SQL
  directe (`dashboard_lecture`) → affichage. Aucune donnée ne transite
  par l'API.
- **Création d'établissement** : Frontend (formulaire) → Backend
  dashboard (valide les mêmes règles que `AmorcerEtablissementValidator`
  : champs obligatoires, mot de passe ≥ 12 caractères) → appel serveur à
  serveur à l'API avec la clé dédiée → résultat renvoyé au frontend.

## Tests

- **Le plus important** : prouver que `dashboard_lecture` ne PEUT PAS
  écrire — tenter un INSERT/UPDATE/DELETE avec ce rôle contre une vraie
  base de test, attendre un refus Postgres (`permission denied`). C'est
  la preuve concrète de toute la garantie d'isolation du canal 1.
- Prouver que `dashboard_nombre_eleves` ne renvoie que les colonnes
  agrégées (`etablissement_id`, `nombre_actifs`, `nombre_total`) — aucune
  colonne d'identification individuelle accessible via cette vue.
- Test d'intégration du relais de création d'établissement (dashboard →
  API → établissement effectivement créé) et test que la limitation de
  débit se déclenche après N tentatives.
- Connexion au dashboard : identifiants invalides rejetés, identifiants
  valides créent une session ; accès aux pages refusé sans session valide.

## Contraintes globales (héritées du reste du projet)

- Nommage français partout, TDD, un commit par tâche.
- Ne jamais toucher `src/GenieSoft.Client/GenieSoft.Client/ViewModels/`,
  `Views/`, `Controls/` — zone du collègue. Ce chantier est un projet à
  part ; en pratique ça ne devrait nécessiter aucune modification dans
  ces dossiers.
- Lancer uniquement les tests filtrés pertinents à chaque tâche, jamais
  une suite complète sauf mention explicite.
- Jamais pousser vers un dépôt distant soi-même — donner les commandes
  exactes à l'utilisateur.
