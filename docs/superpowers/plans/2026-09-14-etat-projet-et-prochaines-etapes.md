# État du projet et prochaines étapes — 2026-09-14

> **Pour une nouvelle session Claude qui reprend ce projet** : lis ce
> document EN PREMIER. Il résume où en est GenieSoft, ce qui est déjà fait,
> et l'action concrète à exécuter ensuite. Les documents détaillés
> (spec, plan, ledger) sont référencés plus bas — ce fichier est le point
> d'entrée, pas un remplacement.

## 1. Ce qu'est GenieSoft

SIS/ERP scolaire offline-first pour le Niger. Frontend Avalonia UI
12.1.2/.NET 10 (`GenieSoft.Client`), backend Clean Architecture .NET 10
(`GenieSoft.Domain`/`Application`/`Infrastructure`/`Api`), EF Core +
PostgreSQL. Le client doit fonctionner sans réseau continu — c'est la
raison d'être de toute l'architecture de synchronisation décrite plus bas.

## 2. Ce qui est FAIT et vérifié

- **Portage visuel des 37 écrans Avalonia** depuis le prototype HTML —
  terminé. Ledger : `.superpowers/sdd/2026-09-07-p2a-primitives/progress.md`.
- **Le backend a été entièrement refait par un ami** (Domain/Application/
  Infrastructure/Api remplacés), ~50 entités + `CreneauxEdt` +
  `DocumentsGeneres` en plus, .NET 8 (nous l'avions passé en .NET 10 avant
  ce remplacement — à repasser en .NET 10 si besoin, vérifier l'état
  actuel avant de supposer quoi que ce soit).
- **Absorption du frontend de l'ami dans le nôtre ("Phase I")** — terminée
  et committée (`6a78c5f`, `fdd043d`, `79073d4`) :
  - Infrastructure pure : `Services/*.cs` (13 classes d'appel Api réel),
    `Configuration/ConfigurationClient.cs`, `IDemandeNavigation`,
    `ConnexionViewModel`/`ConnexionView` (connexion réelle en ligne),
    module `Inscriptions` (nouveau, backend réel).
  - **7 modules re-câblés sur l'Api réelle, fidélité de transcription
    restaurée** : Élèves, Classes, Enseignants, Matières, Présences,
    Tableau de bord, Utilisateurs. Politique appliquée partout (5 points,
    détaillée dans le ledger) : câblage Api réel gardé, chips/champs
    locaux sans rapport avec l'Api restaurés, champs liés à un endpoint
    manquant gardés visibles avec texte d'aide plutôt que supprimés,
    collapses de colonnes documentés quand la donnée n'existe pas côté
    Api.
  - `PLAN/GenieSoft.Client/` (copie du frontend de l'ami) supprimé — tout
    son contenu utile est absorbé, rien à en tirer de plus.
  - Build 0 avertissement/0 erreur, 253 tests / 1 ignoré / 0 échec,
    vérifié indépendamment à chaque étape.

## 3. La feuille de route de synchronisation offline-first (étapes 1-5 TERMINÉES, 6-8 pas commencées)

**Spec complète** : `docs/superpowers/specs/2026-09-11-synchronisation-offline-first-design.md`
— lire ce document pour l'architecture détaillée (mécanisme de fusion par
champ, protocole push/pull, `Outbox`, etc.). Résumé des 8 étapes :

1. ✅ **TERMINÉE (2026-09-15)** — `EntiteBase` (+4 champs de synchro) + migration backend.
2. ✅ **TERMINÉE (2026-09-15)** — `GenieSoft.Client.Data` : squelette + `GenieSoftLocalDbContext` SQLite.
3. ✅ **TERMINÉE (2026-09-15)** — Endpoints `/api/sync/push` + `/api/sync/pull` + table `ChangementServeur`.
4. ✅ **TERMINÉE (2026-09-15)** — Moteur + Outbox, **preuve bout-en-bout réussie** sur Eleve (2 appareils simulés, synchro croisée). Détail complet en section 6.
5. ✅ **TERMINÉE (2026-09-16)** — Auth locale (`ServiceAuthLocale`) + généralisation du registre de synchro à 5 entités d'authentification (`Utilisateur`/`Role`/`Permission`/`UtilisateurRole`/`RolePermission`). `ServiceAuthLocale` est construit, testé, **mais pas branché par défaut** — voir détail et raison en section 6bis.
6. **EN COURS** — trois sous-projets indépendants, dans cet ordre :
   1. ✅ **TERMINÉE (2026-09-16)** — Journaliser les écritures serveur (`JournalisationServeurInterceptor`) : comble le trou identifié à l'étape 5 (un utilisateur créé côté serveur, via `AmorcerEtablissementHandler` par exemple, n'était structurellement jamais synchronisable vers un poste). Détail en section 6ter.
   2. ✅ **TERMINÉ (2026-09-19)** — Généraliser le registre de synchro aux ~51 entités restantes, découpé en 6 lots par domaine fonctionnel (voir `docs/superpowers/specs/2026-09-16-generalisation-synchro-lot-structure-scolaire-design.md` pour la liste complète des 6 lots) — **sous-projet intégralement clos**, 57 entités couvertes au total, 13 hybrides :
      1. ✅ **TERMINÉ (2026-09-16)** — Structure scolaire / référentiels (11 entités). Détail en section 6quater.
      2. ✅ **TERMINÉ (2026-09-17)** — Élèves & vie scolaire (15 entités). Détail en section 6quinquies.
      3. ✅ **TERMINÉ (2026-09-17)** — Notes & évaluations (8 entités). Détail en section 6sexies.
      4. ✅ **TERMINÉ (2026-09-18)** — Finances (7 entités). Détail en section 6septies.
      5. ✅ **TERMINÉ (2026-09-19)** — Bulletins (4 entités). Détail en section 6octies.
      6. ✅ **TERMINÉ (2026-09-19)** — Emploi du temps / divers (6 entités). Détail en section 6nonies.
   3. Brancher les 37 ViewModels sur de vrais repositories locaux — **prochaine action** de l'étape 6.
7. Écran "Conflits à résoudre" (nouveau, absent du prototype HTML).
8. Flux UI de premier lancement d'un poste (base locale vide → pull initial forcé → écran d'attente) — condition préalable pour activer `ServiceAuthLocale` par défaut.

**Plan d'implémentation détaillé des étapes 1-4** (TDD, 10 tâches) :
`docs/superpowers/plans/2026-09-11-synchronisation-moteur-eleve.md`.
**Les 10 tâches sont exécutées et committées** (2026-09-15) — voir section 6
pour l'ensemble des écarts trouvés et corrigés en route, dont un bug réel
de conception du protocole (préservation d'Id client→serveur), pas
seulement de la staleness du plan.

**Plan d'implémentation détaillé de l'étape 5** (TDD, 13 tâches) :
`docs/superpowers/plans/2026-09-15-authentification-locale.md`, dérivé de
`docs/superpowers/specs/2026-09-15-authentification-locale-design.md`.
**Les 13 tâches sont exécutées, revues (sous-agents, une revue par tâche +
une revue finale de branche) et fusionnées dans `main`** (2026-09-16) — voir
section 6bis pour le détail, y compris 3 régressions critiques trouvées et
corrigées par la revue finale (invisibles à chaque revue de tâche prise
isolément).

**Plan d'implémentation du sous-projet 1 de l'étape 6** (journalisation,
TDD, 3 tâches + 1 tâche de correction ajoutée en cours de route) :
`docs/superpowers/plans/2026-09-16-journalisation-ecritures-serveur.md`,
dérivé de `docs/superpowers/specs/2026-09-16-journalisation-ecritures-serveur-design.md`.
**Exécuté, revu et fusionné dans `main`** (2026-09-16) — voir section 6ter.

**Le sous-projet 2 de l'étape 6 (généraliser le registre de synchro) est
intégralement clos** — les 6 lots (structure scolaire, élèves & vie
scolaire, notes & évaluations, finances, bulletins, emploi du temps /
divers) sont terminés et fusionnés dans `main` — voir sections 6quater à
6nonies. Le registre couvre 57 entités au total (6 de l'étape 5 + 51 de
ce sous-projet), dont 13 hybrides (`IEntiteHybrideEtablissement`). Le
mécanisme partagé posé au lot 1 n'a nécessité **aucune modification**
sur les 5 lots suivants — la généralisation a tenu sa promesse de bout en
bout.

**Étape 6, sous-projet 3 (brancher les ViewModels sur de vrais
repositories locaux) — EN COURS.** Spec :
`docs/superpowers/specs/2026-09-19-branchement-viewmodels-repositories-locaux-design.md`.
Le lot 3a (Fondation) est **terminé et fusionné dans `main`** — voir
section 6decies. Les écrans "Fiche" (Élèves, Classes, Enseignants,
Matières, Utilisateurs) sont explicitement **hors périmètre pour tout ce
sous-projet** : aucune navigation avec passage de paramètre entre écrans
n'existe dans le client actuel (gap architectural séparé, non traité ici).

Ce sous-projet hérite de plusieurs points de vigilance accumulés pendant
le sous-projet 2, à trancher explicitement lot par lot (voir le détail
dans chaque section 6quater à 6nonies) :
- `DocumentEleve.CheminFichier` et `Bulletin.CheminFichier` (chemins de
  fichiers locaux synchronisés sans mécanisme de transfert du fichier
  lui-même).
- Absence de pagination sur `/api/sync/pull` — devenue un vrai risque de
  performance dès que les tables à forte cardinalité (`Note`,
  `JournalAuditNotes`, `SynthesePeriodeEleve`, `Paiement`, `Recu`,
  `Echeancier`, et **`JournalAudit`** une fois câblée — voir plus bas)
  sont tirées par un poste neuf.
- Fusion par dernier-écrivain-gagne sur des champs accumulateurs
  monétaires (`Echeancier.MontantPaye`/`Solde`,
  `SyntheseFinanciereEleve`), qui contourne le garde-fou du domaine.
- Plusieurs index uniques collision-prone sous écriture hors ligne
  concurrente (`Recu.NumeroRecu`, `Bulletin.Version`,
  `GabaritBulletin.par_defaut`).
- `JournalAuditNotes`/`JournalAudit` synchronisables sans traitement de
  confiance différencié (choix assumé, documenté sur les entités
  elles-mêmes). `JournalConflit` réplique déjà réellement (pas juste en
  préparation) depuis le lot 6 — voir section 6nonies.
- `JournalSynchronisation` ET `JournalAudit` sont aujourd'hui
  **dormantes** (aucun appel depuis `MoteurSynchronisation`, aucun `new
  JournalAudit(` nulle part dans `src/`) — à réexaminer si l'une ou
  l'autre est un jour câblée : même risque de volume/pagination, plus
  pour `JournalAudit` une question de confidentialité (chaque appareil
  détiendrait alors l'historique d'audit complet de l'établissement,
  valeurs avant/après incluses) à trancher explicitement, pas à découvrir
  après coup.

## 4. Impact du fusionnage "Phase I" sur cette feuille de route

Les 8 écrans re-câblés (7 modules + Connexion) parlent **directement en
HTTP** à l'Api via `Services/*.cs` — c'est l'inverse de l'architecture
offline-first cible (le client ne doit jamais parler à l'Api, seulement à
SQLite local ; seul `MoteurSynchronisation` parle HTTP). Ce n'est pas une
régression du plan, mais ça alourdit l'étape 7 : ces 8 écrans devront
être re-câblés une seconde fois plus tard (Service HTTP → Repository
local). Détail complet dans le ledger, section Phase I.

## 5. "Interface-seam" — TERMINÉE (2026-09-15)

**Statut : faite et vérifiée.** Les 13 services HTTP du tableau ci-dessous
implémentent maintenant chacun une interface `I<Entite>Repository` (ou
`IServiceAuthentification` pour le seul service qui n'a pas la forme d'un
CRUD par entité), et les 16 ViewModels qui en dépendent prennent le type
interface en paramètre de constructeur. Build 0 avertissement/0 erreur,
253 tests / 1 ignoré / 0 échec après chaque service converti, vérifié
indépendamment à chaque étape (13 cycles build+test).

**Écarts constatés par rapport au tableau ci-dessous** (à corriger pour la
mémoire du projet, sans impact sur le résultat) :
- `Classes/ClasseCarte.cs` et `Enseignants/EnseignantLigne.cs` : le
  `grep -rl` du 2026-09-14 les avait comptés comme utilisateurs de
  `ServiceClasses`/`ServiceEnseignants`, mais ils ne mentionnent ces
  services que dans un commentaire XML (`<see cref="Services.ServiceClasses"/>`),
  aucune dépendance constructeur réelle — non touchés.
- Environnement de build de cette session : le `dotnet` par défaut du poste
  est le SDK 8.0.425 (`/usr/bin/dotnet`), incapable de cibler `net10.0`. Le
  SDK 10.0.301 est installé dans `~/.dotnet/` mais après le 8 dans le PATH.
  Toutes les commandes `build`/`test` de cette session ont utilisé
  `~/.dotnet/dotnet` explicitement — à refaire pareil pour la suite tant que
  le PATH du poste n'est pas corrigé.
- Historique git : ce dépôt ne contient qu'un seul commit
  (`428d469 Premier commit - Gestion Scolaire`) — les SHA `6a78c5f`/`fdd043d`/
  `79073d4` cités plus haut (section 2) pour la Phase I n'existent pas dans
  cet historique (probablement squashés au moment du push initial). L'état
  du code sur disque correspond en revanche exactement à leur description.
- Le ledger `.superpowers/sdd/2026-09-07-p2a-primitives/progress.md` cité en
  section 6 n'existe pas dans ce checkout (workspace SDD éphémère,
  git-ignoré, probablement supprimé après la revue finale de ce plan) — le
  détail Phase I n'a été lu que via le résumé qu'en fait ce document.

*(Note obsolète conservée pour l'historique : cette section disait "aucune
prochaine action validée" au 2026-09-14. Les étapes 1-4 de la feuille de
route de synchronisation ont depuis été entièrement exécutées le
2026-09-15 — voir section 3 et section 6.)*

### Ancien contenu de cette section (pour référence)

**"Interface-seam"** : réduire le coût de ce futur second câblage en
introduisant dès maintenant une interface par module, avec exactement les
signatures déjà utilisées, pour que les ViewModels dépendent d'une
abstraction plutôt que de la classe HTTP concrète.

**Pourquoi maintenant** : le coût est presque nul (les méthodes des
`Service*.cs` ont déjà la forme d'un repository), et ça évite de devoir
réécrire les 8 ViewModels déjà câblés en plus des 29 restants, plus tard.

**Pattern à appliquer, par service** :
1. Extraire une interface portant EXACTEMENT les méthodes déjà présentes
   sur la classe (mêmes signatures, mêmes noms). Nom suggéré :
   `I<Entite>Repository` (le nom que l'étape 7 de la spec utilise déjà,
   ex. `IEleveRepository`) plutôt que `IService<Entite>`, pour que la
   future implémentation SQLite n'ait pas besoin d'être renommée non
   plus.
2. La classe `Service*.cs` implémente cette interface (`: I<Entite>Repository`).
3. Chaque ViewModel qui reçoit ce service en paramètre de constructeur
   prend le TYPE INTERFACE au lieu du type concret (`IEleveRepository`
   au lieu de `ServiceEleves`).
4. Les constructeurs parameterless (`public XxxViewModel() : this(new
   ServiceEleves())`) restent inchangés dans leur logique — seul le type
   du paramètre change dans la signature du constructeur "complet".
5. `dotnet build` + `dotnet test` (253/1/0 attendu, inchangé) après
   chaque service converti.

**Services et ViewModels concernés** (mapping exact vérifié le
2026-09-14 par `grep -rl` sur `ViewModels/`) :

| Service | ViewModels qui l'utilisent |
|---|---|
| `ServiceEleves` | `Eleves/ElevesListeViewModel.cs`, `Eleves/ElevesNouveauViewModel.cs` |
| `ServiceStatutsEleves` | `Eleves/ElevesNouveauViewModel.cs` |
| `ServiceClasses` | `Classes/ClasseCarte.cs`, `Classes/ClassesListeViewModel.cs`, `Classes/ClassesNouveauViewModel.cs` |
| `ServiceEnseignants` | `Enseignants/EnseignantLigne.cs`, `Enseignants/EnseignantsListeViewModel.cs`, `Enseignants/EnseignantsNouveauViewModel.cs`, `Classes/ClassesNouveauViewModel.cs` (ComboBox Professeur principal) |
| `ServiceStatutsEnseignants` | `Enseignants/EnseignantsNouveauViewModel.cs` |
| `ServiceMatieres` | `Matieres/MatieresListeViewModel.cs`, `Matieres/MatieresNouveauViewModel.cs`, `Enseignants/EnseignantsNouveauViewModel.cs` (ComboBox Matière) |
| `ServicePresences` | `Presences/PresencesViewModel.cs` |
| `ServiceUtilisateurs` | `Utilisateurs/UtilisateursListeViewModel.cs`, `Utilisateurs/UtilisateursNouveauViewModel.cs` |
| `ServiceAuthentification` | `Auth/ConnexionViewModel.cs` |
| `ServiceSynthesesFinancieres` | `TableauDeBordViewModel.cs` |
| `ServiceInscriptions` | `Inscriptions/InscriptionsNouveauViewModel.cs` |
| `ServiceAnneesScolaires`, `ServiceNiveauxClasses` | vérifier au moment de l'exécution (pas encore mappés en détail — utilisés en soutien de Classes/Inscriptions) |

`ServiceApiBase` (classe de base HTTP commune) et `SessionUtilisateur`
(état de session statique) ne sont PAS des candidats à cette interface —
ce ne sont pas des sources de données par entité.

**Ce que ça N'EST PAS** : ce n'est PAS l'implémentation du moteur de
synchronisation (étapes 1-8 ci-dessus). C'est une préparation légère et
indépendante, qui ne bloque ni n'avance ces étapes — elle peut être faite
avant, pendant ou après, mais le plus tôt est le moins cher.

## 6. Étapes 1-4 de la synchro (les 10 tâches du plan détaillé) — TERMINÉES (2026-09-15)

### Tâches 1-4 (étape 1 — EntiteBase + migration)

**Statut : faite et vérifiée.** Tâches 1 à 4 du plan détaillé exécutées en
TDD, un commit par tâche : `d6e7d7a` (docker-compose), `8a21391`
(EntiteBase + FusionChampsHelper), `d0cf87f` (GenieSoft.Persistence.Commun),
`4b98b4d` (intercepteur branché + migration `eleve`). Suite backend
complète vérifiée verte après la dernière tâche : Domain 274/274,
Persistence.Commun 3/3, Infrastructure 36/36, Application 216/216, Api
48/48. Api démarre et sert Swagger (200) contre la vraie base migrée.

**Corrections apportées au plan avant/pendant l'exécution** (le plan datait
d'avant le remplacement du backend par l'ami — révalidation obligatoire
comme prévu) :
- **Projets de test** : le plan supposait "aucun projet de test backend
  n'existe" et voulait créer `src/GenieSoft.Domain.Tests` /
  `src/GenieSoft.Application.Tests`. Faux : `tests/GenieSoft.Domain.Tests`
  (net8.0, xUnit 2.5.3, un fichier par entité) et
  `tests/GenieSoft.Application.Tests` existaient déjà. Les nouveaux tests
  ont été **ajoutés** dans `tests/GenieSoft.Domain.Tests/Common/`
  (fusionnés avec l'`EntiteBaseTests.cs` existant) plutôt que dans un
  nouveau projet.
- **`GenieSoft.Persistence.Commun` cible `net8.0` / EF Core `8.0.8`**, pas
  `net10.0`/EF 10 comme écrit dans le plan — cohérent avec le reste du
  backend (resté en net8.0 après la réécriture, jamais repassé en net10).
  Son projet de test vit dans `tests/GenieSoft.Persistence.Commun.Tests`
  (même convention que les autres), pas dans `src/`.
- **`Microsoft.EntityFrameworkCore.Relational` manquant** dans le csproj de
  `Persistence.Commun` — `HasColumnName`/`ToTable` viennent de ce package
  (agnostique du fournisseur), pas du package `Microsoft.EntityFrameworkCore`
  de base. Sans lui : erreurs de compilation CS1061 sur toute la
  configuration EF.
- **Trou de conception trouvé en exécutant (pas juste une staleness du
  plan)** : ajouter les 4 propriétés à `EntiteBase` les rend visibles par
  convention EF sur les ~58 AUTRES entités qui en héritent, cassant la
  validation des seeds `HasData` existants (`GabaritBulletin` etc. —
  colonne requise sans valeur). Corrigé dans `GenieSoftDbContext` : toute
  entité autre qu'`Eleve` ignore explicitement ces 4 propriétés jusqu'à
  l'étape 6 (généralisation). **Cette même précaution sera nécessaire
  ailleurs si étape 6 migre les entités une par une plutôt que toutes
  d'un coup** — à garder en tête.
- **Test d'intercepteur mal posé** (Tâche 3) : un test forçait
  `Entry(x).State = EntityState.Modified` puis attendait qu'EF ne marque
  PAS les propriétés comme modifiées si leur valeur n'avait pas changé —
  comportement EF Core réel : forcer `State = Modified` marque TOUTES les
  propriétés comme modifiées, sans exception. Test corrigé pour ne pas
  forcer l'état (le comportement réel testé reste le même : rien de
  modifié entre deux `SaveChanges` ne touche pas les horodatages).
- **Migrations** : 10 existaient déjà avant cette tâche (pas 7 comme
  supposé), 11 après `AjoutColonnesSynchronisationEleve`.
- **Environnement Postgres de ce poste** : ni `docker compose` ni
  `docker-compose` ne sont installés (le démon Docker tourne, mais sans le
  plugin). Le backend utilise en réalité un **PostgreSQL natif**
  (`pg_lsclusters`, port 5432, déjà migré) via une variable d'environnement
  shell `ConnectionStrings__PostgreSql` qui prend le pas sur
  `appsettings.Development.json` (lequel pointe vers le port 5433, jamais
  utilisé en pratique ici). `docker-compose.yml` a quand même été créé et
  committé (portabilité pour un autre poste/CI), mais n'est pas le chemin
  actif sur cette machine — **à savoir avant de chercher "pourquoi ça ne
  matche pas" dans une session future**.

### Tâches 5-10 (étapes 2-4 — Contracts, ChangementServeur, endpoints, Client.Data, Outbox, preuve bout-en-bout)

**Statut : faites et vérifiées, avec preuve bout-en-bout réussie.** Un
commit par tâche : `b9e7665` (Contracts DTO), `10af9cc` (ChangementServeur),
`27ef3a5` (endpoints push/pull), `9ab67ff` (Client.Data), `00cf711`
(Outbox + moteur), `6ebef5a` (preuve bout-en-bout + correctif Id). Suite
complète vérifiée verte après la dernière tâche : Domain 278/278,
Infrastructure 36/36, Application 218/218, Api 48/48, Client.Data.Tests
4/4 (dont le test bout-en-bout).

**Corrections mécaniques** (mêmes causes que Tâches 1-4 — plan écrit avant
la réécriture du backend, revalidé avant exécution) :
- `GenieSoft.Contracts` en `netstandard2.0` (déjà prévu par le plan) a
  besoin d'un polyfill `IsExternalInit` (absent avant .NET 5, requis par
  les setters `init` des `record` C# 9) — omis par le plan.
- GUID de permission `.109`/`.110` déjà pris (comme repéré en préparation)
  → `.114`/`.115` utilisés, prochains numéros réellement libres.
- `ErreurValidationException` prend `IEnumerable<string>`, pas
  `Dictionary<string,string[]>` comme écrit dans le plan.
- `GenieSoft.Client.Data` cible `net8.0` (pas `net10.0`) — même raisonnement
  que `Persistence.Commun`, pour rester sur la même famille EF Core 8.0.8
  sans risque d'unification de version NuGet vers EF 10.
- Projets de test `GenieSoft.Application.Tests` (existant, tests ajoutés
  dedans) vs `GenieSoft.Client.Data.Tests`/`GenieSoft.Client.Data`
  (nouveaux, sous `src/GenieSoft.Client/` — convention propre au client,
  différente du backend) — xUnit v3 là, v2 côté backend.

**Trous de conception trouvés en exécutant** (pas de la staleness — le plan
n'avait jamais tourné) :
1. **FK SQLite** (Tâche 8) : `EleveConfiguration` (partagée serveur/client)
   déclare des clés étrangères vers `Etablissement`/`StatutEleve`. SQLite
   les applique par défaut ; la base locale ne contient délibérément que
   `Eleve` à ce stade → `FOREIGN KEY constraint failed` sur toute insertion.
   Corrigé : `GenieSoftLocalDbContext.CreerOptions(chemin)` désactive les FK
   pour ce contexte local (`Foreign Keys=False`) — l'intégrité référentielle
   complète reste la responsabilité du serveur, pas de ce cache partiel.
2. **Collection modifiée pendant énumération** (Tâche 9) :
   `OutboxSaveChangesInterceptor` ajoutait une ligne au `ChangeTracker`
   PENDANT l'itération sur ses propres entrées — `InvalidOperationException`.
   Corrigé avec un `.ToList()` pour matérialiser l'instantané avant la
   boucle.
3. **Id non préservé du client au serveur** (Tâches 7 et 9, trouvé en
   Tâche 10) — **le plus sérieux** : `PousserChangementsHandler` et
   `MoteurSynchronisation` créaient un `Eleve` via `new Eleve(...)`, qui
   génère TOUJOURS un `Id` aléatoire en interne, ignorant l'`Id` généré
   côté client (`EnregistrementId`). Le serveur stockait donc l'élève sous
   un `Id` différent de celui suivi par le client créateur — un 2e appareil
   ne pouvait structurellement jamais le retrouver. Corrigé avec un nouveau
   constructeur `Eleve(id, ...)` qui préserve un `Id` fourni, utilisé par
   les deux handlers. Sans ce correctif, le protocole de synchronisation ne
   pouvait pas fonctionner sur une création, quelle que soit l'entité —
   **vérifier que la généralisation (étape 6) applique la même préservation
   d'Id à chaque entité migrée**.
4. **Fixture de test dupliquée plutôt que réutilisée** (Tâche 10) : le plan
   proposait un `WebApplicationFactory<Program>` nu (JWT/amorçage non
   configurés, base réelle non isolée). `tests/GenieSoft.Api.Tests/GenieSoftApiFactory.cs`
   existe déjà (Postgres éphémère via Testcontainers, migré à chaque run) —
   son patron a été dupliqué dans `GenieSoft.Client.Data.Tests` (pas
   référencé directement, pour ne pas faire dépendre un projet de test d'un
   autre). xUnit v3 : `IAsyncLifetime` hérite son `DisposeAsync` de
   `IAsyncDisposable` (différent de v2) — `ValueTask` partout, `new
   DisposeAsync()` pour cumuler avec le nettoyage de `WebApplicationFactory`.

## 6bis. Étape 5 de la synchro (auth locale) — TERMINÉE (2026-09-16)

**Plan exécuté** : `docs/superpowers/plans/2026-09-15-authentification-locale.md`
(13 tâches), via `subagent-driven-development` (un sous-agent par tâche +
une revue par tâche, puis une revue finale de branche sur l'ensemble),
dans un worktree dédié (`worktree-etape5-authentification-locale`), fusionné
dans `main` après vérification des 6 suites de tests sur le résultat fusionné
(867 tests verts : Domain 289, Application 223, Infrastructure 38, Api 48,
Client.Data 10, Client 259+1 ignoré).

**Ce qui a été construit** :
- Registre générique de synchronisation (`GenieSoft.Domain.Common.EntitesSynchronisables`
  + `IRegistreEntitesSynchronisables` + `FusionChampsHelper.CreerEtAppliquer`/`ExtraireChamps`)
  — remplace le `if (NomTable != "eleve")` codé en dur partout dans le
  pipeline (`PousserChangementsHandler`, `TirerChangementsHandler`,
  `MoteurSynchronisation`) par un routage générique. Une seule implémentation
  EF (`RegistreEntitesSynchronisablesEf`, dans `GenieSoft.Persistence.Commun`),
  partagée serveur/client via la classe de base `DbContext`.
- Migration serveur `GeneraliserSynchronisationAuthentification` : les 4
  colonnes de synchro (déjà sur `eleve` depuis l'étape 1) sont ajoutées à
  `utilisateur`/`role`/`permission`/`utilisateur_role`/`role_permission`, et
  `GenieSoftLocalDbContext` (client) reçoit les mêmes 5 `DbSet`.
- `ServiceAuthLocale` (`GenieSoft.Client.Services`) : reproduit l'algorithme
  d'`AuthentifierUtilisateurHandler` (verrouillage après 5 échecs, compte
  désactivé, vérification de mot de passe, résolution rôle→permissions)
  contre des repositories locaux SQLite (`GenieSoft.Client.Data` :
  `LocalUtilisateurRepository`, `LocalUtilisateurRoleRepository`,
  `LocalPermissionRepository`, `LocalUnitOfWork`, `LocalPasswordHasher`,
  `LocalDateTimeProvider`), sans génération de JWT. Entièrement testé
  (`ServiceAuthLocaleTests.cs`, 4 scénarios).
- `IPasswordHasher`/`IDateTimeProvider` déplacées de
  `GenieSoft.Application.Common.Interfaces` vers `GenieSoft.Domain.Interfaces`
  pour que le client puisse les réutiliser sans dépendre de MediatR/CQRS.
- `SessionUtilisateur.EstConnecte` ne dépend plus du JWT (`UtilisateurId
  is not null` au lieu de `Jeton is not null`) — nécessaire pour qu'une
  session locale (sans jeton) soit reconnue comme connectée.

**⚠️ `ServiceAuthLocale` N'EST PAS branché par défaut — décision délibérée,
pas un oubli.** La revue finale de branche (sous-agent, modèle le plus
capable) a trouvé et fait corriger 3 régressions critiques qu'aucune revue
de tâche prise isolément ne pouvait voir, parce qu'elles ne se manifestent
qu'à l'intersection de plusieurs tâches :

1. Une session locale n'a pas de JWT, mais `ServiceApiBase` n'attache le
   header `Authorization` que si un JWT existe — un utilisateur connecté
   localement casserait les 8 écrans HTTP réels de Phase I (401 partout).
2. Rien ne peuple encore la base locale en production (`MoteurSynchronisation`
   n'a aucun point d'appel hors des tests — le flux de premier lancement
   d'un poste est hors périmètre de cette étape) : avec `ServiceAuthLocale`
   comme chemin par défaut, une base locale fraîche n'a aucun utilisateur,
   donc **la connexion aurait été structurellement impossible** sur une
   vraie machine.
3. La généralisation du registre (nécessaire et correcte pour `Permission`/
   `Role`/`RolePermission`, qui n'ont pas de `EtablissementId` obligatoire)
   avait supprimé par la même occasion la vérification d'établissement sur
   `Eleve`/`Utilisateur`/`UtilisateurRole`, qui l'exigent — un client
   authentifié pour l'établissement X pouvait modifier des lignes
   appartenant à l'établissement Y en poussant une synchronisation. Corrigé
   (rejet si l'entité chargée n'appartient pas à l'établissement de la
   requête, `EtablissementId` forcé à la création).

**Décision retenue** : `ConnexionViewModel` reste branché sur
`ServiceAuthentification` (HTTP, en ligne) par défaut — `ServiceAuthLocale`
existe, est testé, et est prêt à être branché par un futur plan une fois le
flux de premier lancement construit (étape 8). Un 4e problème corrigé dans
la même vague : `FusionChampsHelper.CreerEtAppliquer` (fabrique générique
par réflexion) ne transmettait jamais `DateCreation` (exclue du suivi des
horodatages par construction) — chaque entité créée via le mécanisme
générique se retrouvait avec `DateTime.MinValue` (`-infinity` côté
Postgres). Corrigé par un horodatage explicite dans la fabrique.

**Point ouvert, à traiter à l'étape 6** : aucun handler serveur autre que
`PousserChangementsHandler` n'écrit dans `ChangementServeur` — un
utilisateur créé côté serveur (amorçage, `CreerUtilisateurHandler`) n'est
donc jamais synchronisable vers un poste client. C'est la cause racine du
point 2 ci-dessus, et un pré-requis explicite pour que `ServiceAuthLocale`
soit réellement utilisable en production.

## 6ter. Étape 6, sous-projet 1 (journalisation des écritures serveur) — TERMINÉ (2026-09-16)

**Plan exécuté** : `docs/superpowers/plans/2026-09-16-journalisation-ecritures-serveur.md`
(3 tâches + 1 tâche de correction ajoutée par le contrôleur en cours de
route), via `subagent-driven-development`, dans un worktree dédié, fusionné
dans `main` après un balayage complet des 5 suites concernées (289 Domain,
223 Application, 40 Infrastructure, 48 Api, 12 Client.Data — toutes
vertes).

**Ce qui a été construit** : `JournalisationServeurInterceptor`
(`GenieSoft.Infrastructure`), un intercepteur EF Core générique qui
journalise automatiquement dans `ChangementServeur` toute écriture sur une
entité `EntiteEtablissement` synchronisable (`Eleve`, `Utilisateur`,
`UtilisateurRole`), même quand elle ne passe pas par
`PousserChangementsHandler` — sans qu'aucun handler existant ou futur n'ait
à s'en préoccuper. Évite le doublon avec la journalisation explicite de
`PousserChangementsHandler` en relisant le `ChangeTracker` du même
`SaveChanges`, sans nouvelle abstraction inter-couches. `Permission`/
`Role`/`RolePermission` restent hors de ce mécanisme (établissement absent
ou nullable, déjà semés identiquement partout via `HasData`).

**Un bug de production réel, non prévu par le plan, a été trouvé et corrigé
en cours de route** (tâche 4, ajoutée par une décision du contrôleur, pas
par le plan initial) : le harnais de test bout-en-bout
(`SynchronisationApiFactory`) supprimait silencieusement TOUS les
intercepteurs (y compris `HorodatageChampsInterceptor`, déjà en place
depuis l'étape 1) en substituant la chaîne de connexion de test — aucun
test bout-en-bout n'avait donc jamais réellement exercé le pipeline
d'intercepteurs de production. Une fois ce harnais corrigé pour refléter
fidèlement `AddInfrastructure`, un second bug, réel et pré-existant côté
client, est devenu visible : `OutboxSaveChangesInterceptor` ne distinguait
pas "une mutation locale authentique" d'"une entité que `MoteurSynchronisation`
vient de matérialiser localement via un pull" — une entité fraîchement
reçue par pull était donc immédiatement remise en file d'attente comme un
changement sortant et repoussée au serveur au cycle suivant. Corrigé par un
indicateur `ApplicationDistanteEnCours` sur `GenieSoftLocalDbContext`,
vérifié par `OutboxSaveChangesInterceptor`, activé seulement autour de
l'étape d'application du pull dans `MoteurSynchronisation`.

**⚠️ Deux points ouverts identifiés par la revue finale, non bloquants mais
à traiter avant que le mécanisme ne devienne plus chargé** (voir le détail
technique dans le commit `ed011d2` et sa revue) :
1. Le correctif `ApplicationDistanteEnCours` supprime l'enfilage pour
   **tout le `SaveChanges`**, pas entité par entité — aujourd'hui sans
   conséquence (`MoteurSynchronisation` n'a aucun point d'appel en
   production, seulement dans les tests, chacun avec son propre contexte
   dédié), mais deviendra un risque de perte silencieuse de mutations
   locales le jour où le sous-projet 3 (branchement des ViewModels) fera
   partager un contexte entre l'app et le moteur de synchro — **à traiter
   dans ce sous-projet 3, pas avant**.
2. Chaque écriture serveur sur `Utilisateur` — y compris la comptabilité de
   connexion (tentatives échouées, verrouillage, dernière connexion) à
   **chaque tentative de connexion en ligne** — est désormais journalisée
   et propagée à tous les postes, hash de mot de passe inclus à chaque
   pull. Conséquence architecturale réelle de l'automatisation de la
   journalisation, à surveiller (volume du journal, fréquence de
   propagation) mais pas un bug.

Un troisième point, pré-existant depuis l'étape 1 mais désormais plus
susceptible de se manifester puisque les pulls serveur→client deviennent
courants : `HorodatageChampsInterceptor` côté client horodate les champs
reçus par pull avec l'heure de réception locale, pas l'heure d'écriture
serveur — un décalage d'horloge pourrait faire rejeter à tort un
changement serveur pourtant plus récent. Nécessite son propre plan futur.

## 6quater. Étape 6, sous-projet 2, lot 1 (structure scolaire) — TERMINÉ et fusionné dans `main` (2026-09-16)

**Plan exécuté** : `docs/superpowers/plans/2026-09-16-generalisation-synchro-lot-structure-scolaire.md`
(5 tâches + 1 tâche de correction ajoutée en cours de route pour une
régression pré-existante trouvée en chemin), dérivé de
`docs/superpowers/specs/2026-09-16-generalisation-synchro-lot-structure-scolaire-design.md`,
via `subagent-driven-development` dans un worktree dédié
(`worktree-generalisation-synchro-lot-structure-scolaire`), puis une revue
finale de branche qui a trouvé 2 problèmes cross-cutting corrigés dans une
passe dédiée (voir plus bas). Suites de tests concernées vertes après
cette passe. Fusionné dans `main` (fast-forward, 8 commits `4145dd1`…`1bfdc83`).

**Ce qui a été construit** : le registre de synchronisation couvre
désormais 17 entités (les 6 précédentes + les 11 de "structure scolaire" :
`AnneeScolaire`, `TypeFiliere`, `Filiere`, `StatutEnseignant`,
`Enseignant`, `Matiere`, `NiveauClasse`, `Classe`,
`AffectationEnseignant`, `EtablissementCycleActif`, `StatutEleve`). Ce lot
a aussi posé le **mécanisme partagé** que les 5 lots suivants réutiliseront
sans nouvelle conception : `IEntiteHybrideEtablissement` +
`EntiteEtablissementHelper` (`GenieSoft.Domain.Common`), pour la famille
d'entités qui héritent directement d'`EntiteBase` (pas
`EntiteEtablissement`) avec un flag `Systeme` et un `EtablissementId`
nullable — une ligne système (`Systeme=true`, établissement `null`) est
censée être partagée par tous les établissements, une ligne personnalisée
appartient à un seul établissement et se synchronise comme
`Eleve`/`Utilisateur`. `JournalisationServeurInterceptor` et
`PousserChangementsHandler` couvrent désormais les deux familles
(sous-types d'`EntiteEtablissement` ET entités hybrides) via ce helper.
Preuve bout-en-bout ajoutée pour `StatutEleve` (création hors ligne sur un
appareil, visible sur un 2e après synchro croisée).

**Deux problèmes trouvés et corrigés par une passe de revue finale de
branche** (cross-cutting, invisibles à la revue de chaque tâche prise
isolément) :
1. Le test `Handle_rejette_une_table_non_synchronisable`
   (`PousserChangementsHandlerTests.cs`) utilisait `"tuteur"` comme exemple
   de table non synchronisable — or `Tuteur` est justement une des entités
   prévues au lot 2 (Élèves & vie scolaire), donc ce témoin aurait cassé
   exactement de la même façon que le witness `"classe"` corrigé pendant ce
   même lot (a1dd07a) dès que le lot 2 enregistrera `Tuteur`. Remplacé par
   `"changementserveur"` (même valeur, et même justification structurelle
   — jamais synchronisable par construction — que le witness déjà corrigé
   dans `EntitesSynchronisablesTests.cs`).
2. Les doc-commentaires d'`IEntiteHybrideEtablissement` et de
   `JournalisationServeurInterceptor` affirmaient à tort que les lignes
   système des 3 entités hybrides de ce lot (`StatutEleve`, `TypeFiliere`,
   `StatutEnseignant`) étaient "déjà semées identiquement partout via
   HasData", comme `Permission`/`Role` — faux, aucune des 11 configurations
   EF de ce lot n'a de `HasData`. Corrigé pour distinguer les deux cas et
   documenter explicitement le point ouvert : **si une ligne système est un
   jour créée pour une de ces 3 entités sans `HasData`, aucune base SQLite
   cliente ne la recevra jamais** (l'intercepteur ne la journalise pas, par
   design, et rien d'autre ne la sème ou ne la synchronise). Aujourd'hui
   sans conséquence (aucune ligne système n'existe pour ces entités), mais
   **point de vigilance pour qui conçoit le sous-projet 3** (branchement
   des ViewModels sur des repositories locaux) — pas corrigé dans cette
   passe (scope creep sciemment évité).

## 6quinquies. Étape 6, sous-projet 2, lot 2 (Élèves & vie scolaire) — TERMINÉ et fusionné dans `main` (2026-09-17)

**Plan exécuté** : `docs/superpowers/plans/2026-09-16-generalisation-synchro-lot-eleves-vie-scolaire.md`
(2 tâches seulement — traitement mécanique + preuve bout-en-bout — aucune
nouvelle conception, réutilise tel quel le mécanisme partagé posé par le
lot 1), via `subagent-driven-development` dans un worktree dédié
(`worktree-generalisation-synchro-lot-eleves-vie-scolaire`).

**Ce qui a été construit** : le registre de synchronisation couvre
désormais 32 entités (les 17 précédentes + les 15 d'"Élèves & vie
scolaire" : `Inscription`, `Tuteur`, `EleveTuteur`, `DocumentEleve`,
`HistoriqueScolaire`, `HistoriqueStatutEleve`, `MotifAbsence`, `Presence`,
`AutorisationSortie`, `AlerteAbsence`, `TypeIncident`,
`IncidentDisciplinaire`, `TypeSanction`, `Sanction`, `TypeDocument`). 4 de
ces 15 (`MotifAbsence`, `TypeIncident`, `TypeSanction`, `TypeDocument`)
sont des entités hybrides marquées `IEntiteHybrideEtablissement` — portant
le total de la famille "système/établissement" à 7 (avec les 3 du lot 1).
**Aucun changement** aux fichiers du mécanisme partagé
(`JournalisationServeurInterceptor`, `PousserChangementsHandler`,
`EntiteEtablissementHelper`, `IEntiteHybrideEtablissement`) — la
généralisation posée au lot 1 a fonctionné exactement comme prévu, sans
aucune nouvelle conception. Preuve bout-en-bout ajoutée pour
`MotifAbsence` (création hors ligne sur un appareil, visible sur un 2e
après synchro croisée, y compris son `EtablissementId`).

**Migration** : `GeneraliserSynchronisationElevesVieScolaire`, 60
`AddColumn` (4 colonnes de synchro × 15 tables), 0 `UpdateData` — aucune
des 15 configurations n'a de `HasData`. Appliquée à la base Postgres de
développement locale.

**Revue finale de branche** (par un modèle plus capable que celui des
revues de tâche) : aucun constat Critical ni Important sur le code, la
migration ou les tests — verdict "Ready to merge: With fixes" portant
uniquement sur deux oublis de documentation (déjà corrigés dans cette
mise à jour) : la mise à jour de ce document et du journal des commits de
`COLLABORATEUR-DEMARRAGE.md`, toutes deux prévues par le plan mais non
faites avant la revue.

**Points de vigilance relevés par la revue, sciemment non corrigés dans
cette passe** (hors scope du plan, comme au lot 1) :
1. ✅ **RÉSOLU au lot 3** (section 6sexies) : les 3 doc-commentaires
   énumérant nommément `StatutEleve`/`TypeFiliere`/`StatutEnseignant`
   dé-énumérés en une formule générique.
2. `DocumentEleve.CheminFichier` (colonne `chemin_fichier`, 500 caractères)
   synchronise désormais un chemin de fichier local entre appareils, alors
   qu'aucun mécanisme de transfert du fichier lui-même n'existe. Sans
   conséquence pour ce lot (le champ est simplement répliqué comme
   n'importe quelle autre colonne), mais **à trancher explicitement au
   sous-projet 3** (branchement des ViewModels sur des repositories
   locaux) : soit un vrai mécanisme de synchronisation de fichiers, soit un
   choix produit assumé (chemin local uniquement, invalide sur un autre
   poste).

## 6sexies. Étape 6, sous-projet 2, lot 3 (Notes & évaluations) — TERMINÉ et fusionné dans `main` (2026-09-17)

**Plan exécuté** : `docs/superpowers/plans/2026-09-17-generalisation-synchro-lot-notes-evaluations.md`
(3 tâches — traitement mécanique, preuve bout-en-bout, dé-énumération des
doc-commentaires — aucune nouvelle conception), via
`subagent-driven-development` dans un worktree dédié
(`worktree-generalisation-synchro-lot-notes-evaluations`).

**Ce qui a été construit** : le registre de synchronisation couvre
désormais 40 entités (les 32 précédentes + les 8 de "Notes & évaluations" :
`PeriodeNotation`, `CoefficientMatiere`, `BaremeNotation`, `TypeEvaluation`,
`Evaluation`, `Note`, `JournalAuditNotes`, `SynthesePeriodeEleve`). 2 de ces
8 (`BaremeNotation`, `TypeEvaluation`) sont des entités hybrides marquées
`IEntiteHybrideEtablissement` — portant le total de la famille
"système/établissement" à 9. **Aucun changement** aux fichiers du
mécanisme partagé (`JournalisationServeurInterceptor`,
`PousserChangementsHandler`, `EntiteEtablissementHelper`,
`IEntiteHybrideEtablissement`), hormis leurs doc-commentaires (voir
ci-dessous). Preuve bout-en-bout ajoutée pour `BaremeNotation`.

**Migration** : `GeneraliserSynchronisationNotesEvaluations`, 32
`AddColumn` (4 colonnes de synchro × 8 tables), 0 `UpdateData`. Appliquée
à la base Postgres de développement locale.

**Tâche 3 — dé-énumération** : les 3 doc-commentaires signalés par la
revue finale du lot 2 (`IEntiteHybrideEtablissement.cs`,
`JournalisationServeurInterceptor.cs`, `PousserChangementsHandler.cs`, qui
énuméraient nommément `StatutEleve`/`TypeFiliere`/`StatutEnseignant` comme
"les entités hybrides") ont été réécrits en formule générique ("toute
entité marquée `IEntiteHybrideEtablissement`"), sans changer le fond du
point de vigilance documenté. La revue finale a trouvé et corrigé une
4e occurrence du même patron dans `PousserChangementsHandler.cs` (hors des
3 cibles déclarées de la Tâche 3, une ligne de commentaire à onze lignes
de là).

**Revue finale de branche** : aucun constat Critical sur le code, la
migration ou les tests (626 tests reproduits indépendamment par le
relecteur, y compris contre une vraie base Postgres éphémère). 2 constats
Important, tous deux de documentation (mise à jour de ce document et du
journal de `COLLABORATEUR-DEMARRAGE.md`, prévues par le plan mais non
faites avant la revue — corrigées dans cette mise à jour). La revue a
aussi détecté et fait annuler une modification hors-périmètre : le
sous-agent de la Tâche 2 avait édité `COLLABORATEUR-DEMARRAGE.md` sans que
sa tâche le lui demande (fichier non listé dans son brief) ; l'édition
n'avait pas été committée, elle a été annulée (`git checkout --`) plutôt
que conservée, et remplacée par la mise à jour propre de cette section.

**Points de vigilance relevés par la revue, sciemment non corrigés dans
cette passe** :
1. `DocumentEleve.CheminFichier` (relevé au lot 2) — et depuis le lot 5,
   `Bulletin.CheminFichier` suit exactement le même patron (chemin de
   fichier local synchronisé sans mécanisme de transfert du fichier
   lui-même) : toujours **à trancher explicitement au sous-projet 3**,
   pour les deux champs à la fois.
2. **Nouveau** — `JournalAuditNotes` est désormais synchronisable comme
   n'importe quelle autre entité : un appareil authentifié pour son
   établissement peut créer/modifier ses propres lignes de journal d'audit
   via `PousserChangementsHandler`, sans traitement différencié. Choix
   assumé et documenté sur l'entité elle-même
   (`src/GenieSoft.Domain/Entities/JournalAuditNotes.cs`) plutôt que laissé
   implicite : la valeur de cet audit est la traçabilité, pas
   l'inviolabilité contre l'appareil qui écrit.
3. **Nouveau, à suivre avant le sous-projet 3** : `TirerChangementsHandler`
   fait un aller-retour `ObtenirParIdAsync` par ligne de journal et
   `/api/sync/pull` n'a aucune pagination — jusqu'ici sans conséquence
   (tables de référence à faible cardinalité), mais ce lot enregistre pour
   la première fois des tables à cardinalité élevée (`Note`,
   `JournalAuditNotes`, `SynthesePeriodeEleve` — de l'ordre d'une ligne par
   élève par évaluation). Un premier pull sur un poste neuf rapatrierait
   tout l'historique de notes d'un établissement d'un coup, requête par
   requête, sur une connectivité potentiellement faible. Les lots 4
   (Finances) et 6 amplifieront ce problème — à concevoir avant le
   sous-projet 3, pas à découvrir en production.
4. `HasColumnType("jsonb")` sur `SynthesePeriodeEleve.MoyennesMatieres`,
   partagée avec le client SQLite : sans conséquence aujourd'hui (SQLite
   applique une affinité NUMERIC à ce nom de type, mais une chaîne JSON
   n'est jamais un littéral numérique valide donc elle est stockée telle
   quelle), mais c'est la première colonne `jsonb` déplacée dans les
   configurations partagées — les lots 4 et 6 en ajouteront d'autres. À
   surveiller, sans action immédiate nécessaire.

## 6septies. Étape 6, sous-projet 2, lot 4 (Finances) — TERMINÉ et fusionné dans `main` (2026-09-18)

**Plan exécuté** : `docs/superpowers/plans/2026-09-18-generalisation-synchro-lot-finances.md`
(2 tâches — traitement mécanique, preuve bout-en-bout — aucune nouvelle
conception), via `subagent-driven-development` dans un worktree dédié
(`worktree-generalisation-synchro-lot-finances`).

**Ce qui a été construit** : le registre de synchronisation couvre
désormais 47 entités (les 40 précédentes + les 7 de "Finances" :
`TypeFrais`, `PeriodeFrais`, `ModePaiement`, `Echeancier`, `Recu`,
`Paiement`, `SyntheseFinanciereEleve`). 3 de ces 7 (`TypeFrais`,
`PeriodeFrais`, `ModePaiement`) sont des entités hybrides marquées
`IEntiteHybrideEtablissement` — portant le total de la famille
"système/établissement" à 12. **Aucun changement** aux fichiers du
mécanisme partagé (`JournalisationServeurInterceptor`,
`PousserChangementsHandler`, `EntiteEtablissementHelper`,
`IEntiteHybrideEtablissement`). Preuve bout-en-bout ajoutée pour
`TypeFrais`.

**Migration** : `GeneraliserSynchronisationFinances`, 28 `AddColumn`
(4 colonnes de synchro × 7 tables), 0 `UpdateData`. Appliquée à la base
Postgres de développement locale.

**Revues de tâche** : les deux approuvées sans réserve, aucun constat.
Point notable : la 1ère tentative de revue de la Tâche 1 a échoué sur une
erreur réseau transitoire du service de revue (pas un verdict, juste une
panne de connexion) — re-dispatchée à l'identique, verdict propre obtenu
au second essai. Le point de vigilance des lots 2-3 (mise à jour de ce
document et du journal de `COLLABORATEUR-DEMARRAGE.md` faite APRÈS la
revue finale plutôt qu'avant, comme prévu par le plan) est corrigé pour ce
lot : cette section et le journal sont mis à jour avant de dispatcher la
revue finale de branche.

**Traitement mécanique lui-même sans surprise** : aucune des 7
configurations n'a de type de colonne inhabituel (pas de `jsonb`, pas de
chemin de fichier) ni de piège `HasData`/`Ignore`.

**Nouveaux points de vigilance relevés par la revue finale, sciemment non
corrigés dans cette passe** (le plan interdisait de toucher au mécanisme
partagé — ce sont des questions de conception pour le sous-projet 3, pas
des défauts de cette branche) :
1. **Fusion par dernier-écrivain-gagne sur des champs accumulateurs
   monétaires.** `Echeancier.MontantPaye`/`Solde` et
   `SyntheseFinanciereEleve.TotalPaye`/`SoldeRestant` sont des compteurs
   (`AppliquerPaiement` fait `MontantPaye += montant; Solde -= montant;`
   avec un garde-fou `montant > Solde`), mais `FusionChampsHelper`
   applique les changements reçus par réflexion sur le setter privé,
   contournant totalement cette méthode et son garde-fou. Deux appareils
   qui enregistrent chacun un paiement hors ligne sur le même `Echeancier`
   poussent chacun une valeur ABSOLUE de `MontantPaye` ; le dernier
   horodatage gagne et l'autre paiement disparaît silencieusement du
   solde, même si les deux lignes `Paiement` (GUID distincts) se
   synchronisent, elles, sans problème. C'est un cas différent de
   `Note.Valeur` (dernier-écrivain-gagne y est une résolution légitime) ou
   de `SynthesePeriodeEleve` (lot 3, un agrégat dérivé du même genre) :
   pour un accumulateur, dernier-écrivain-gagne n'est jamais correct, il
   perd de l'argent plutôt que de trancher entre deux écritures valides.
   **À trancher explicitement au sous-projet 3** : probablement dériver
   `MontantPaye`/`Solde` des lignes `Paiement` à la lecture plutôt que de
   les synchroniser comme des champs indépendants, ou un point
   d'extension de fusion par champ qui traite les accumulateurs comme des
   compteurs CRDT.
2. **Confirmation d'un risque prédit par la revue du lot 3** (section
   6sexies) : `TirerChangementsHandler`/`/api/sync/pull` sans pagination
   allait devenir un problème réel "aux lots 4 (Finances) et 6" — ce lot
   enregistre justement `Paiement`, `Recu` et `Echeancier`, des tables par
   transaction, donc à cardinalité élevée comme `Note`/`JournalAuditNotes`
   au lot 3. Toujours à concevoir avant le sous-projet 3, pas à découvrir
   en production.
3. **`Recu` a un index unique `(EtablissementId, NumeroRecu)`
   (`RecuConfiguration.cs`).** Même classe de risque déjà acceptée depuis
   le lot 1 (matricule d'`Eleve`, nom d'utilisateur), mais une
   numérotation séquentielle de reçus par établissement est nettement plus
   sujette à collision entre deux appareils hors ligne que ces
   identifiants-là — une collision fait échouer tout le lot de push
   (`_uow.EnregistrerAsync`), pas seulement la ligne en cause. À garder en
   tête pour le même travail de conception que le point 1.

## 6octies. Étape 6, sous-projet 2, lot 5 (Bulletins) — TERMINÉ et fusionné dans `main` (2026-09-19)

**Plan exécuté** : `docs/superpowers/plans/2026-09-19-generalisation-synchro-lot-bulletins.md`
(2 tâches — traitement mécanique, preuve bout-en-bout), via
`subagent-driven-development` dans un worktree dédié
(`worktree-generalisation-synchro-lot-bulletins`).

**Ce qui a été construit** : le registre de synchronisation couvre
désormais 51 entités (les 47 précédentes + les 4 de "Bulletins" :
`GabaritBulletin`, `Bulletin`, `LigneBulletin`, `SyntheseBulletin`).
`GabaritBulletin` est hybride, marquée `IEntiteHybrideEtablissement` —
portant le total de la famille "système/établissement" à 13. **Aucun
changement de comportement** aux fichiers du mécanisme partagé.

**Particularité de ce lot** : `GabaritBulletinConfiguration.cs` avait déjà
une ligne système semée via `HasData` (`IdGabaritSystemeParDefaut`,
"Gabarit standard") — la première fois que ce cas se représente depuis
l'étape 5 (`Permission`/`Role`/`RolePermission`). Deux ajustements
mécaniques supplémentaires ont été nécessaires par rapport aux lots 2-4 :
(1) ajouter les 4 nouvelles colonnes de synchro à l'objet `HasData`
existant, à l'identique du patron de `RoleConfiguration.cs` ; (2) la
migration générée contient donc, en plus des 16 `AddColumn` (4 colonnes ×
4 tables), **exactement 1 `UpdateData`** — pour cette ligne système déjà
semée — contrairement aux lots 2-4 qui n'en avaient aucun. Vérifié par
deux tests dédiés : un qui prouve que le gabarit système est semé
identiquement côté client SQLite sans aucune écriture (juste
`EnsureCreatedAsync`), un qui prouve la persistance d'un gabarit
personnalisé. La preuve bout-en-bout confirme en plus que les deux
coexistent correctement sur un 2e appareil après synchro.

**Aléa d'exécution** : le premier sous-agent dispatché pour la Tâche 1
(modèle standard) a atteint la limite hebdomadaire de l'API avant
d'écrire quoi que ce soit — re-dispatché sur un modèle moins coûteux, qui
a mené la tâche à bien, y compris l'édition non-triviale du `HasData`
(vérifiée caractère pour caractère par la revue de tâche contre le brief
et contre la migration de référence de l'étape 5). Le rapport final de ce
sous-agent contenait une erreur d'arithmétique sur le nombre de tests
Client.Data.Tests (annoncé 10, réellement 23) — repérée et vérifiée
directement par le contrôleur avant de dispatcher la revue, qui a confirmé
qu'il s'agissait d'une erreur de compte-rendu et non d'un défaut de code.

**Revues** : les deux tâches approuvées sans réserve. Revue finale de
branche : "Ready to merge: Yes" sans réserve sur le code — la revue a
elle-même revérifié indépendamment l'édition du `HasData` et la forme de
l'`UpdateData` (plutôt que de faire confiance à la revue de tâche), et n'a
rien trouvé à redire. Document d'état et journal mis à jour avant cette
revue finale (patron du lot 4, reconduit avec succès).

**Nouveaux points de vigilance relevés par la revue finale, sciemment non
corrigés en code dans cette passe** (deux index uniques de la même classe
de risque que celui de `Recu` relevé au lot 4 — une collision entre deux
appareils hors ligne fait échouer tout le lot de push, pas seulement la
ligne en cause) :
1. `BulletinConfiguration.cs` a un index unique
   `(InscriptionId, PeriodeId, Version)`. `Version` est un entier fourni
   par l'appelant (juste validé `>= 1`), pas généré par la base : deux
   appareils qui régénèrent hors ligne le bulletin d'un même élève pour
   une même période calculeront probablement la même prochaine version et
   entreront en collision — un scénario plausible en fin de période
   scolaire, pas un cas limite exotique.
2. `GabaritBulletinConfiguration.cs` a un index unique partiel sur
   `EtablissementId` (filtré `par_defaut = true AND etablissement_id IS
   NOT NULL`) : deux appareils qui définissent chacun un gabarit par
   défaut différent hors ligne entrent en collision au push.
   À garder en tête pour le même travail de conception que le point 3 de
   la section 6septies (`Recu`).

## 6nonies. Étape 6, sous-projet 2, lot 6 (Emploi du temps / divers) — TERMINÉ et fusionné dans `main` (2026-09-19) — clôture le sous-projet 2

**Plan exécuté** : `docs/superpowers/plans/2026-09-19-generalisation-synchro-lot-emploi-du-temps-divers.md`
(2 tâches — traitement mécanique, preuve bout-en-bout), via
`subagent-driven-development` dans un worktree dédié
(`worktree-generalisation-synchro-lot-emploi-du-temps-divers`).

**Ce qui a été construit** : le registre de synchronisation couvre
désormais 57 entités (les 51 précédentes + les 6 d'"Emploi du temps /
divers" : `CreneauEdt`, `DocumentGenere`, `JournalAudit`,
`JournalSynchronisation`, `JournalConflit`, `Appareil`). **Aucune des 6
n'est hybride** — première fois depuis le lot 1 qu'un lot n'ajoute aucune
entité à la famille `IEntiteHybrideEtablissement` (qui reste donc à 13).
Par conséquent, `IEntiteHybrideEtablissement.cs`, `EntiteEtablissementHelper.cs`,
`JournalisationServeurInterceptor.cs` et `PousserChangementsHandler.cs`
n'apparaissent même pas dans le diff de ce lot — pas seulement inchangés,
non concernés. Preuve bout-en-bout ajoutée pour `Appareil` (entité
classique, pas hybride — referme la boucle sur le chemin
`EntiteEtablissement` simple).

**Migration** : `GeneraliserSynchronisationEmploiDuTempsDivers`, 24
`AddColumn` (4 colonnes de synchro × 6 tables), 0 `UpdateData`. Appliquée
à la base Postgres de développement locale.

**Particularité analysée avant l'écriture du plan** : `Appareil`,
`JournalSynchronisation` et `JournalConflit` sont des entités à propos du
mécanisme de synchronisation lui-même (registre des appareils, journal
des cycles de synchro, journal des conflits). Vérifié avant d'enregistrer
ces 3 dans le registre : aucune n'est aujourd'hui créée par
`MoteurSynchronisation` (le moteur de synchro client réel) —
`JournalSynchronisation` en particulier est **dormante**
(`/api/journaux-synchronisation` existe mais n'est appelé par aucun code
client actuel), donc aucun risque de volume immédiat. `JournalConflit`
prépare directement l'écran "Conflits à résoudre" de l'étape 7 (pas
encore construit).

**Incident de dépôt survenu juste avant ce lot, résolu avant d'écrire son
plan** : le checkout du dépôt principal a basculé de `main` vers une
branche locale `hacbot-backend` pendant l'exécution du lot 5, en dehors de
toute action de ce contrôleur — ni `git checkout` explicite, ni action du
sous-agent. La fusion du lot 5 et le commit initial du plan de ce lot 6
ont donc atterri sur `hacbot-backend` au lieu de `main`. Détecté avant
toute exécution de tâche (au moment du commit du plan, dont le message de
sortie git nommait `hacbot-backend` au lieu de `main`), signalé à
l'utilisateur avec l'état exact des deux branches (aucune divergence,
`main` strictement ancêtre de `hacbot-backend`), et résolu sur sa décision
par un fast-forward de `main` vers `hacbot-backend` — aucune perte de
travail, aucun commit écrasé. Ce lot a ensuite été exécuté normalement à
partir du `main` corrigé.

**Revues** : les deux tâches approuvées sans réserve, y compris une
vérification précise des deux fichiers de configuration au patron
inhabituel (`JournalSynchronisationConfiguration.cs`,
`JournalConflitConfiguration.cs` — `Ignore(DateCreation)` AVANT
`Property(DateModification)`, ordre inverse des cas `Ignore` rencontrés
aux lots 2-3).

**Nouveaux points de vigilance relevés par la revue finale, sciemment non
corrigés en code dans cette passe** :
1. **`JournalConflit` réplique désormais réellement, dès ce commit — ce
   n'est pas juste une préparation théorique pour l'étape 7.**
   `PousserChangementsHandler.cs` crée un `JournalConflit` à chaque
   conflit réel détecté ; comme cette entité est maintenant dans
   `EntitesSynchronisables`, `JournalisationServeurInterceptor` la
   journalise aussi automatiquement (elle porte un `EtablissementId` non
   nul), donc chaque conflit produit désormais 2 lignes
   `ChangementServeur` au lieu d'une, et la fiche de conflit elle-même est
   poussée vers tous les appareils de l'établissement au prochain pull.
   Vérifié : aucune boucle (le client marque
   `ApplicationDistanteEnCours = true` pendant l'application d'un pull,
   donc une ligne reçue n'est pas ré-enfilée). Comportement très
   probablement voulu (c'est explicitement ce qui prépare l'écran
   "Conflits à résoudre"), mais c'est un changement de comportement réel
   et non testé, à garder en tête pour qui conçoit cet écran.
2. **`JournalAudit` est dormante aujourd'hui comme `JournalSynchronisation`,
   mais ne l'a jamais dit explicitement.** Aucun `new JournalAudit(`
   n'existe dans `src/` — rien ne l'alimente encore. Si elle est un jour
   câblée, elle sera structurellement la table la plus volumineuse du
   système une fois active (elle journalise chaque changement, avec les
   valeurs avant/après en JSON) — même risque de pagination du pull déjà
   noté pour `JournalSynchronisation`, à réexaminer avant de la câbler.
   Dimension supplémentaire à trancher explicitement, pas seulement
   technique : une fois répliquée, chaque appareil local détiendrait
   l'historique d'audit complet de l'établissement (valeurs avant/après
   incluses) — un choix de confidentialité à assumer consciemment, pas à
   découvrir après coup.

## 6decies. Étape 6, sous-projet 3, lot 3a (Fondation) — TERMINÉ et fusionné dans `main` (2026-09-19)

**Spec** : `docs/superpowers/specs/2026-09-19-branchement-viewmodels-repositories-locaux-design.md`
(corrigée une fois après rédaction — écrans "Fiche" retirés du périmètre,
voir plus bas). **Plan exécuté** :
`docs/superpowers/plans/2026-09-19-branchement-lot-3a-fondation.md` (7
tâches), via `subagent-driven-development` dans un worktree dédié
(`worktree-branchement-lot-3a-fondation`).

**Ce qui a été construit** :
1. **Mise en cache locale du JWT** : `SessionAuthentificationLocale`
   (nouvelle table locale non synchronisée, un POCO simple comme
   `ChangementSortant`, pas une `EntiteBase`), `JwtHelper.ExtraireExpiration`
   (décodage manuel du payload JWT, aucune dépendance de package),
   `GestionnaireSessionLocale` (lecture/écriture, remplace la ligne
   unique à chaque écriture).
2. **Identifiant d'appareil** : `GestionnaireAppareil.ObtenirOuGenererId`
   — génère et persiste un GUID dans un fichier plat
   (`appareil-id.txt`) ; vérifié qu'aucun appel serveur n'est nécessaire
   (ni `push` ni `pull` ne valide une ligne `Appareil` côté serveur).
3. **Curseur de synchronisation exposé** : `ResultatSynchronisation` porte
   désormais `NouveauCurseur` (`TirerChangementsReponseDto.NouveauCurseur`,
   reçu mais jusque-là jeté) — nécessaire pour qu'un appelant qui
   synchronise en boucle ne retire pas les mêmes changements à chaque
   cycle.
4. **Repli de connexion + mise en cache du jeton** : `ConnexionViewModel`
   tente `ServiceAuthentification` (en ligne) en premier ; seule une
   nouvelle `ConnexionReseauIndisponibleException` (sous-classe de
   `ConnexionEchoueeException`, désormais non scellée) — levée
   spécifiquement sur `HttpRequestException`, jamais sur un rejet
   explicite (401, identifiants invalides) — déclenche un repli sur
   `ServiceAuthLocale`. Une connexion en ligne réussie met désormais son
   jeton en cache localement, en best-effort (un échec d'écriture du
   cache n'empêche jamais de rapporter une connexion réussie).
   `GenieSoftLocalDbContext.OuvrirBaseParDefaut()` centralise l'ouverture
   de la base locale au chemin standard, reprise par `ServiceAuthLocale`.
5. **Synchronisation en tâche de fond** : `ServiceSynchronisationArrierePlan`
   (`Demarrer()`/`Arreter()`), un cycle immédiat après connexion réussie
   puis un cycle toutes les 5 minutes, câblé sur
   `MainViewModel.SurConnexionReussie`. Chaque cycle ouvre son **propre**
   `GenieSoftLocalDbContext` (jamais celui de l'UI) — décision de
   conception délibérée pour éviter toute collision sur
   `ApplicationDistanteEnCours` (un bool par instance de `DbContext`, pas
   par entité) entre une écriture de l'UI et l'application d'un pull ;
   SQLite gère nativement la concurrence multi-connexions sur un même
   fichier. Un cycle qui échoue (réseau, jeton absent/expiré) est
   silencieusement ignoré, jamais fatal.
6. **Domaine Élèves câblé sur le local (Liste + Nouveau)** :
   `LocalEleveRepository`/`LocalStatutEleveRepository` (mirroirs exacts
   d'`EfEleveRepository`/`EfStatutEleveRepository`, `GenieSoft.Client.Data`)
   composés par `ServiceElevesLocal`/`ServiceStatutsElevesLocal`
   (`GenieSoft.Client/Services/`), qui implémentent les mêmes interfaces
   DTO que les versions HTTP (`ServiceEleves`/`ServiceStatutsEleves`) —
   patron déjà validé par `ServiceAuthLocale`, généralisé ici pour la
   première fois à un nouveau domaine. Les constructeurs par défaut
   d'`ElevesListeViewModel`/`ElevesNouveauViewModel` basculent sur ces
   implémentations locales ; le chemin HTTP devient du code mort pour ce
   domaine, non supprimé. `ElevesFicheViewModel` reste hors périmètre.
7. **Preuve bout-en-bout** : un élève créé via `LocalEleveRepository` (le
   chemin réel emprunté par `ElevesNouveauViewModel` désormais) se
   synchronise et reste lisible par ce même repository sur un second
   appareil simulé.

**Aucun conteneur d'injection de dépendances introduit** — chaque
constructeur par défaut compose directement ses dépendances
(`new ServiceElevesLocal()`, etc.), cohérent avec l'absence totale de DI
dans le client, confirmée par grep exhaustif avant l'écriture du plan.

**Découverte ayant fait évoluer la spec avant l'écriture du plan** :
`ElevesFicheViewModel` s'est révélé sans aucun paramètre de constructeur
ni dépendance — entièrement statique, avec son propre commentaire
confirmant qu'aucune navigation avec passage de paramètre n'existe dans
le client. Décision utilisateur : retirer tous les écrans "Fiche" (Élèves,
Classes, Enseignants, Matières, Utilisateurs) du périmètre de **tout**
le sous-projet 3, pas seulement de ce lot — gap architectural séparé, à
traiter un jour indépendamment.

**Limite de test assumée** : `GenieSoft.Client.Data.Tests` (net8.0,
référence `GenieSoft.Api`+Testcontainers, pas `GenieSoft.Client`) et
`GenieSoft.Client.Tests` (net10.0, référence `GenieSoft.Client`, pas
`GenieSoft.Api`) ne peuvent, ni l'un ni l'autre, héberger un test
d'intégration couvrant "vraie connexion HTTP + écriture du cache local".
Décision : ne pas construire de nouvelle infrastructure de test
inter-projets pour combler cet écart — cohérent avec le fait
préexistant qu'aucune classe `Service*` HTTP n'a jamais eu de test
unitaire (`ServiceApiBase.Http` n'est pas injectable). L'écriture du
cache JWT elle-même est testée unitairement en isolation
(`GestionnaireSessionLocale`) ; le câblage qui l'appelle depuis
`ServiceAuthentification` est vérifié manuellement seulement, comme la
convention existante du projet.

**Défaut d'environnement préexistant, sans rapport avec ce lot** :
`PerformanceListeTests.LaPremiereMiseEnPageDeCinqCentsLignesEstRapide`
(test de rendu Avalonia, seuil de 500 ms) échoue de façon intermittente
sur cette machine, y compris en isolation et avant tout travail de ce
lot — signalé explicitement dans chaque revue de tâche pour ne jamais
être confondu avec une régression.

**Revues** : les 7 tâches approuvées sans réserve bloquante (Task 5 :
"Approved with minor notes", 3 points documentés — voir le ledger de la
tâche — acceptés comme hérités du texte même du plan, non fatals sur
.NET moderne, et hors périmètre de ce lot). Deux tâches (5 et 6) ont
rencontré le même écart de compilation dans le code cible du plan
lui-même : `GenieSoft.Client.csproj` n'a pas `ImplicitUsings` activé
(contrairement à `GenieSoft.Client.Tests.csproj`), donc les blocs de code
du plan pour les nouveaux fichiers de `GenieSoft.Client/Services/`
omettaient des `using` requis — corrigé à l'identique les deux fois par
ajout de `using` purement additifs, sans changement de logique.

**Revue finale de branche (modèle le plus capable) — deux écarts réels
trouvés et corrigés avant fusion, par une vague de correction dédiée** :
1. **Aucune validation de longueur avant écriture locale.**
   `ServiceElevesLocal.CreerEleveAsync` ne validait rien au-delà des
   contrôles déjà présents dans le constructeur d'`Eleve` (champs
   obligatoires) — or `EleveConfiguration` (partagée entre Postgres et
   SQLite) déclare des `HasMaxLength` que **SQLite ignore silencieusement
   mais que Postgres fait respecter**. Un champ trop long saisi dans
   `ElevesNouveauViewModel` s'enregistrait donc localement sans erreur,
   puis faisait échouer silencieusement **toute** la synchro de cet
   appareil (push ET pull, le push étant avant le pull dans
   `MoteurSynchronisation.SynchroniserAsync`) dès le premier cycle du
   service en tâche de fond — `ServiceSynchronisationArrierePlan` avale
   l'échec sans jamais marquer le `ChangementSortant` comme envoyé, donc
   le même lot invalide est retenté indéfiniment, sans aucun signal
   visible pour l'utilisateur. **Corrigé** : 4 contrôles de longueur
   ajoutés au constructeur d'`Eleve` (mêmes limites qu'`EleveConfiguration` :
   matricule 50, prénom/nom 100, sexe 10), levant `DomainException`.
2. **Contrat d'exceptions rompu par le basculement HTTP → local.**
   `ElevesListeViewModel`/`ElevesNouveauViewModel` ne capturaient que
   `AppelApiEchoueException` (le type du chemin HTTP) — jamais levée par
   le nouveau chemin local. Deux échecs réels étaient déjà atteignables :
   `DomainException` (champs invalides) et, plus grave, `DbUpdateException`
   — l'index unique `(EtablissementId, NumeroMatricule)` d'`EleveConfiguration`
   s'applique aussi au contexte SQLite du client, et **SQLite fait
   respecter les index uniques** (contrairement à `HasMaxLength`) : réutiliser
   un matricule sur le **même appareil**, avant toute synchro, levait déjà
   une exception non capturée, sans avoir besoin d'un second appareil.
   **Corrigé** : les deux ViewModels capturent maintenant aussi
   `DomainException` et (uniquement sur le chemin d'écriture) `DbUpdateException`,
   avec un message clair pour l'utilisateur ; le catch existant sur
   `AppelApiEchoueException` reste inchangé.

Ces deux corrections ont été appliquées par une vague de correction dédiée
(un seul commit, une seule re-revue ciblée, approuvée sans réserve),
touchant uniquement `Eleve.cs`, ses tests, et les deux ViewModels — sans
toucher `MoteurSynchronisation.cs` ni `ServiceSynchronisationArrierePlan.cs`.

**Points de vigilance relevés par la revue finale, sciemment non corrigés
en code dans cette passe — à trancher avant ou pendant le lot 3b, puisque
chaque nouveau domaine câblé reproduit le même mécanisme** :
1. **`MoteurSynchronisation` n'a aucune mise en quarantaine des lots
   refusés par le serveur.** Même après la correction ci-dessus, un
   scénario réel reste possible : deux appareils hors ligne créent le
   même matricule pour le même établissement, puis synchronisent tous les
   deux — l'un des deux push sera rejeté par l'index unique côté serveur,
   et ce rejet bloquera silencieusement toute synchro (push ET pull) de
   cet appareil, indéfiniment, exactement comme le scénario corrigé
   ci-dessus mais pour une cause qu'aucune validation locale ne peut
   prévenir (un conflit entre deux appareils ne peut être détecté que côté
   serveur). Une vraie conception est nécessaire (isoler l'échec du push
   de l'exécution du pull, et/ou mettre en quarantaine + signaler le
   `ChangementSortant` fautif plutôt que le retenter indéfiniment) — pas
   un correctif de dernière minute.
2. **Le curseur de synchro (`_curseurActuel` dans
   `ServiceSynchronisationArrierePlan`) n'est qu'en mémoire.** Il repart à
   0 à chaque relance de l'application — l'objectif de la tâche 3
   ("ne pas retirer les mêmes changements à chaque cycle") ne tient que
   pendant la durée de vie d'un seul processus. À combiner avec l'absence
   de pagination sur `/api/sync/pull` (déjà documentée section 3) avant
   que le volume de données ne rende cela coûteux.
3. **Écriture de fichier non protégée au démarrage.**
   `GestionnaireAppareil.ObtenirOuGenererId` s'exécute dans l'initialiseur
   de champ de `MainViewModel` (donc au démarrage) et écrit dans
   `AppContext.BaseDirectory` — sur une installation en lecture seule
   (ex. `Program Files`), ceci ferait planter le démarrage de l'application
   au lieu de simplement désactiver la synchro. Même remarque pour
   `geniesoft-local.db` via `OuvrirBaseParDefaut()`.
4. **`EnsureCreated()` n'ajoute jamais de table à une base locale déjà
   existante.** Aucune migration côté client n'existe. Sur un poste ayant
   déjà un `geniesoft-local.db` antérieur à ce lot, la table
   `session_authentification_locale` sera absente, et l'écriture du cache
   JWT comme chaque cycle de synchro échoueront silencieusement (avalés
   par leurs try/catch respectifs) — synchro désactivée en permanence,
   sans aucun signal. Motif préexistant (`EnsureCreated` seul, pas de
   migrations client), mais c'est la première table dont l'absence
   désactive silencieusement une fonctionnalité entière.

**Réconciliation avec `origin/main` (travail du collègue), faite dans le
worktree du lot 3a avant que l'utilisateur ne fusionne dans son `main`
local** : pendant l'exécution du lot 3a, le collègue a poussé sur
`origin/main` une fonctionnalité "ModalHost Avalonia" (confirmation
générique + preuve bout-en-bout "Archiver un élève") qui ajoute
`ChangerStatutAsync` à `IEleveRepository`/`ServiceEleves` (Client.Services)
et une commande `ArchiverAsync` sur `ElevesListeViewModel`. Détecté au
moment où l'utilisateur a tenté de pousser son `main` local (rejeté,
`origin/main` avait divergé). Simulation de fusion (`git merge-tree`) faite
dans le worktree du lot 3a avant toute action sur le dépôt principal :
un seul conflit textuel réel, sur le constructeur d'`ElevesListeViewModel`
(les deux branches changeaient les mêmes lignes — le collègue passait à un
constructeur à 2 paramètres avec les services HTTP, le lot 3a gardait 1
paramètre avec le service local). Résolu en gardant la forme à 2
paramètres du collègue mais avec les DEUX implémentations locales du lot
3a (`ServiceElevesLocal`, `ServiceStatutsElevesLocal`). `MainViewModel.cs`
a fusionné automatiquement sans conflit (la synchro en tâche de fond et
l'overlay ModalHost ne touchent pas les mêmes lignes).

**Écart de compilation trouvé et corrigé pendant cette fusion** :
`IEleveRepository` (Client.Services) a gagné `ChangerStatutAsync` côté
`origin/main`, que `ServiceElevesLocal` (lot 3a) n'implémentait pas —
ajouté en miroir simplifié de `ChangerStatutEleveHandler` (Application) :
change le statut sur l'entité et sauvegarde, **sans écrire d'entrée
`HistoriqueStatutEleve`**, car aucun repository local équivalent n'existe
encore côté client (lot 3a n'a câblé qu'Élèves Liste + Nouveau, pas
l'historique de statut). **Nouveau point de vigilance, à trancher avant ou
pendant le lot 3b** : l'historique de changement de statut d'un élève
n'est pas répliqué sur le chemin local — un `ArchiverAsync` exécuté hors
ligne changera bien le statut (et se synchronisera), mais sans laisser de
trace dans `HistoriqueStatutEleve` comme le fait le chemin HTTP/serveur.
Build + suite complète (net8.0 et net10.0) revérifiés après cette fusion,
aucune régression.

**Lot 3b (recâbler les domaines HTTP restants) — TERMINÉ**, voir section
6undecies. Les points de vigilance ci-dessus (mise en quarantaine des
rejets de push, historique de statut non répliqué) restent ouverts,
hérités tels quels par le lot 3b et non résolus dans ce lot non plus —
voir section 6undecies pour le détail exact de ce qui a été fait et ce
qui reste en suspens.

## 6undecies. Étape 6, sous-projet 3, lot 3b (domaines HTTP restants) — TERMINÉ et fusionné dans `main` (2026-09-20)

**Plan exécuté** : `docs/superpowers/plans/2026-09-20-branchement-lot-3b-domaines-http.md`
(8 tâches), via `subagent-driven-development` dans un worktree dédié
(`worktree-branchement-lot-3b-domaines-http`).

**Ce qui a été construit** : le patron posé au lot 3a (`Local<Entité>Repository`
+ `Service<Entité>Local`, remplacement direct du constructeur par défaut
des ViewModels) appliqué à **7 domaines écran** (Matières, Utilisateurs,
Enseignants, Classes, Inscriptions, Présences, Tableau de bord) et **4
entités de référence sans écran propre** (StatutEnseignant, NiveauClasse,
AnneeScolaire, SyntheseFinanciereEleve) dont ces écrans dépendent — soit
**11 nouvelles paires repository/service** au total. Ordre d'exécution
dicté par les dépendances réelles entre écrans, vérifiées avant l'écriture
du plan (ex. `ClassesNouveauViewModel` dépend d'`IEnseignantRepository`,
donc Enseignants avant Classes ; `PresencesViewModel` dépend de Classes ET
Inscriptions simultanément, donc Présences en avant-dernier).

**Élargissement de périmètre décidé pendant le brainstorming** (avant
l'écriture du plan, sur question explicite à l'utilisateur) : les 3
entités de référence (StatutEnseignant, NiveauClasse, AnneeScolaire)
auraient pu rester en HTTP (écrans "mixtes", entité principale locale mais
menus déroulants encore réseau) — décision : les câbler aussi, pour un
hors-ligne réellement complet, cohérent avec le patron déjà suivi pour
`StatutEleve` au lot 3a. Idem pour `SyntheseFinanciereEleve` (widget
financier du Tableau de bord, entité du domaine Finances stricto sensu,
hors des 7 domaines nommés) — décision : la câbler aussi plutôt que de
laisser le Tableau de bord partiellement local.

**Découverte pendant le brainstorming, avant l'écriture du plan** :
`TableauDeBordViewModel` s'est révélé beaucoup plus simple que supposé au
premier abord — seulement 2 sources de données réelles (compteur d'élèves
et widget financier), le reste de l'écran est du texte figé du prototype.
`SyntheseFinanciereEleve` est calculée/matérialisée côté serveur au fil
des paiements (par un calculateur ailleurs dans le code), jamais créée par
un écran client — son repository/service local est donc **lecture seule**
(aucune méthode `Creer`), et cette tâche est la seule du lot 3b sans preuve
de synchronisation bout-en-bout dédiée (rien à créer localement pour
prouver un aller-retour).

**Conversions d'énumérations** : les DTO `Client.Services` de plusieurs
domaines (`CycleApi`, `TypeEnseignementApi`, `TypeInscriptionApi`,
`StatutInscriptionApi`, `StatutPresenceApi`, `StatutJustificationApi`,
`StatutPaiementEleveApi`) sont déclarées dans le même ordre que leurs
équivalents `GenieSoft.Domain.Enums` — documenté explicitement en
commentaire XML pour 5 d'entre elles, vérifié par inspection directe des
valeurs pour les 2 restantes. Un simple cast C# suffit donc partout dans
les nouveaux `Service*Local`, jamais de table de correspondance —
vérifié dans le code réel avant l'écriture du plan, et revérifié à chaque
tâche par la revue.

**Revues** : les 8 tâches approuvées sans réserve bloquante (Task 5 :
"Approved with minor notes" — `ServiceClassesLocal` sans test unitaire
direct, cohérent avec la convention déjà établie de ne pas tester les
`Service*Local` directement, pas un nouveau défaut). Deux écarts notables
trouvés puis clarifiés en revue, aucun des deux n'étant un vrai défaut :
Task 7 (Présences) — le sous-agent a trouvé 4 sites `catch
(AppelApiEchoueException)` dans `PresencesViewModel.cs` au lieu des ~3
attendus par le plan, tous les 4 correctement dotés d'un `catch
(DomainException)` — recompté indépendamment par la revue, exact ; Task 8
(Tableau de bord) — les catchs existants de `ChargerAsync()` ne liaient
aucune variable d'exception (aucune propriété de message d'erreur sur cet
écran), donc le sous-agent a ajouté des `catch (DomainException)` sans
variable plutôt que de forcer un `ex` inutilisé — confirmé le bon choix
par la revue, pas un raccourci.

**Erreur de process notée et corrigée pendant l'écriture du plan** : les
titres de tâche avaient été écrits en français ("Tâche N :"), alors que
l'outillage `subagent-driven-development` (`task-brief`, etc.) recherche
strictement le mot anglais "Task" dans les titres — détecté au premier
appel de `task-brief`, corrigé sur les 8 titres avant de dispatcher la
Tâche 1, aucun contenu perdu.

**Revue finale de branche (modèle le plus capable) — un écart réel trouvé
et corrigé avant fusion, exactement le même mécanisme que celui déjà
trouvé et corrigé au lot 3a** : `Classe`, `Matiere`, `Enseignant` et
`Utilisateur` (4 des 6 entités avec un chemin de création dans ce lot)
n'imposaient aucune limite de longueur alors que la configuration EF
partagée (client + serveur) en déclare — `HasMaxLength`, ignorée
silencieusement par SQLite, respectée par Postgres. Un champ trop long
saisi dans l'un des écrans concernés (ex. "Téléphone" sur Enseignants,
30 caractères max côté serveur, aucune limite ni côté vue ni côté
constructeur) s'enregistrait localement sans erreur, puis bloquait
silencieusement toute la synchro de l'appareil (push ET pull) dès le
premier cycle de synchronisation en tâche de fond. `Inscription` et
`Presence` n'ont aucune colonne textuelle à longueur limitée — non
concernés. **Corrigé** : 10 contrôles de longueur ajoutés aux 4
constructeurs (mêmes limites que les validateurs `Creer*Validator`
serveur), plus la contrainte `Classe.Capacite > 0` trouvée manquante au
même moment. Vague de correction dédiée, un seul commit, re-revue ciblée
approuvée sans réserve (chaque limite revérifiée indépendamment
octet-pour-octet contre le code réel).

**Nouveaux points de vigilance relevés par la revue finale, sciemment non
corrigés en code dans cette passe — à trancher avant ou pendant le lot
3c, puisque chaque domaine supplémentaire câblé reproduit le même
mécanisme** :
1. **`Utilisateur` est un cas de collision inter-appareils plus probable
   qu'`Eleve.NumeroMatricule` ne l'était** — les noms d'utilisateur sont
   tirés d'un vocabulaire partagé restreint ("directeur", "adjoint",
   "secrétaire"...), contrairement aux matricules qui sont typiquement
   distincts par appareil. Deux appareils hors ligne créant chacun le
   même nom d'utilisateur produiront un rejet de push au moment de la
   synchro — un scénario réaliste, pas seulement théorique. Le contrôle
   de doublon côté client (`ServiceUtilisateursLocal.ObtenirParNomUtilisateurAsync`)
   ne protège que contre une course sur le **même** appareil, jamais
   entre deux appareils différents. C'est un angle nouveau et plus aigu
   du même problème déjà identifié au lot 3a (absence de mise en
   quarantaine des rejets de push dans `MoteurSynchronisation`) — pas un
   nouveau problème en soi, mais une raison supplémentaire de le traiter
   avant que d'autres domaines à fort risque de collision ne s'ajoutent.
2. **La boucle d'enregistrement de présences (`PresencesViewModel`)
   ouvre un nouveau `GenieSoftLocalDbContext` (avec son propre
   `EnsureCreated`) à chaque élève de la classe**, et l'opération n'est
   pas atomique (un échec à mi-parcours laisse une partie de la classe
   enregistrée). Comportement identique au chemin HTTP précédent — pas
   une régression — mais à durcir avant que le lot 3c ne multiplie les
   écritures par lot.

**Points de vigilance hérités du lot 3a, toujours ouverts, non traités
dans ce lot non plus** (voir section 6decies pour le détail complet) :
absence de mise en quarantaine des rejets de push dans
`MoteurSynchronisation` (voir point 1 ci-dessus pour un angle aggravant
nouveau), historique de changement de statut d'élève non répliqué sur le
chemin local, curseur de synchro non persisté entre redémarrages,
écriture de fichier non protégée au démarrage, `EnsureCreated` sans
migration client. **Ce lot en augmente mathématiquement le risque** (11
nouvelles paires repository/service de plus utilisant le même moteur de
synchro non durci) — à trancher avant le prochain lot qui câble une
écriture fréquente/à fort volume.

**Lot 3c (reconstruction de l'écran Notes) — TERMINÉ**, voir section
6duodecies. **Emploi du temps a été retiré du périmètre de tout le
sous-projet 3** (même défaut que les écrans Fiche) avant que ce lot ne
démarre — voir la spec corrigée du 2026-09-20.

## 6duodecies. Étape 6, sous-projet 3, lot 3c (reconstruction de l'écran Notes) — TERMINÉ et fusionné dans `main` (2026-09-20)

**Spec** : `docs/superpowers/specs/2026-09-20-lot-3c-notes-evaluations-design.md`.
**Plan exécuté** : `docs/superpowers/plans/2026-09-20-lot-3c-notes-evaluations.md`
(6 tâches), via `subagent-driven-development` dans un worktree dédié
(`worktree-lot-3c-notes-evaluations`).

**Découverte pendant le brainstorming, avant même de choisir ce lot** :
le lot initialement prévu ("Emploi du temps", 2 ViewModels) s'est révélé
avoir exactement le même défaut que les écrans "Fiche" déjà exclus —
aucun constructeur paramétré, contenu figé sur un enregistrement unique,
grille Avalonia fixe non liée à des données. **Décision** : retirer
Emploi du temps du périmètre de tout le sous-projet 3, comme les écrans
Fiche, tant que la navigation avec passage de paramètre n'existe pas
ailleurs dans le client. "Notes" a été choisi à la place.

**Ce lot est structurellement différent des lots 3a/3b** : `NotesViewModel`
a lui aussi été trouvé avec des données 100% figées (classe/matière/
période fixes, tableau à 3 colonnes d'évaluation fixes qui ne correspond
pas au modèle réel — nombre arbitraire d'évaluations par classe/matière/
période) — **mais**, contrairement à Emploi du temps, ses 3 `ComboBox`
sont des contrôles internes à l'écran (pas une navigation externe), donc
résoluble sans toucher au problème de navigation qui exclut les Fiche.
Décision (brainstorming architectural, pas bounded) : reconstruire l'écran
pour de vrai plutôt que le retirer aussi. C'est le premier lot du
sous-projet 3 où un ViewModel ET sa vue AXAML sont tous les deux
reconstruits, pas seulement le service backing.

**Ce qui a été construit** :
1. **4 nouvelles paires repository/service** : `Evaluation` et `Note`
   (aucun chemin HTTP existant à mirroriser — les deux contrats
   `Client.Services` sont créés de zéro dans ce lot, en miroir des DTO
   serveur déjà stables), `TypeEvaluation` (référence hybride,
   système/établissement, même patron que `StatutEnseignant`) et
   `PeriodeNotation` (référence simple, même patron que `Matiere`) —
   ces deux dernières sans écran propre, lecture seule.
2. **`NotesViewModel` entièrement reconstruit** : sélection réelle
   Classe/Matière/Période → liste des `Evaluation` existantes → formulaire
   de création d'évaluation (nom/type/enseignant/coefficient/note max/date)
   → mode saisie (une ligne par élève inscrit dans la classe pour l'année
   scolaire de la période, note pré-remplie si elle existe, créée ou
   modifiée selon le cas). `NoteEleveLigne` (3 colonnes fixes) supprimé,
   remplacé par `NoteSaisieLigne` (une note par ligne). L'onglet
   "Bulletins" (moyennes/rang, `SynthesePeriodeEleve`) reste inchangé,
   explicitement hors périmètre — sa génération vit entièrement côté
   serveur et n'est jamais appelée par aucun écran client aujourd'hui.
3. **`NotesView.axaml` reconstruit** — première fois dans tout ce
   sous-projet qu'une vue AXAML est modifiée (les lots 3a/3b ne
   changeaient jamais que le service backing d'un ViewModel). Un vrai
   bug trouvé et corrigé pendant l'implémentation : le plan supposait
   `EvaluationApiDto` dans le namespace `ViewModels.Notes`, alors qu'il
   vit réellement dans `Client.Services` — corrigé (`xmlns:services` +
   `DataType` corrigé), confirmé par la revue indépendamment.

**Limite de vérification assumée, explicitement signalée par
l'implémenteur ET la revue, pas silencieusement ignorée** : le plan exige
une vérification manuelle interactive de l'écran (5 étapes du flux) —
**cette vérification interactive n'a pas pu être réalisée**, un agent
sans outil d'interaction graphique ne pouvant pas cliquer dans une
application de bureau en cours d'exécution. À la place : vérification de
compilation (les *compiled bindings* Avalonia, `x:DataType`, valident la
plupart des noms de propriété/commande au moment de la compilation — ce
qui a effectivement détecté le bug `EvaluationApiDto` ci-dessus) + relecture
manuelle exhaustive de chaque chemin de binding contre le code source réel
du ViewModel. La revue finale (indépendante) a confirmé cette substitution
solide mais a listé précisément ce qu'elle NE peut PAS couvrir : la mise en
page visuelle réelle, le comportement d'exécution du bascule `IsVisible`
entre les 3 blocs (liste/formulaire/saisie), l'aller-retour `NumericUpDown`
avec des `decimal?` (source connue de bugs de binding bidirectionnel
subtils), et la fiabilité du binding `SelectedItem` d'un `ComboBox` lié à
une collection avec des `ItemTemplate` personnalisés (risque d'égalité par
référence, invisible à la compilation). **Une passe interactive humaine
sur les 5 étapes du flux (sélection → liste → création → saisie → retour)
reste à faire avant de considérer cet écran pleinement vérifié** — signalé
à l'utilisateur avant la fusion, pas traité comme un détail.

**Revues** : les 6 tâches approuvées sans réserve. Deux vérifications
approfondies notables : la Tâche 3 (`Note`) contenait un vrai défaut de
conception dans le brouillon du plan lui-même (`Note.Modifier` attend un
`Guid modifiePar`, le plan proposait par erreur d'y passer
`EtablissementId`) — laissé explicitement comme décision de jugement pour
l'implémenteur, qui a choisi `SessionUtilisateur.UtilisateurId` avec un
`DomainException` si aucune session n'est ouverte (plutôt que
`Guid.Empty`, qui aurait corrompu silencieusement la piste d'audit) —
revue indépendante confirmant que c'était le bon choix. La Tâche 6
(preuve bout-en-bout) enchaîne 10 seeds HTTP successifs (StatutEleve →
Eleve → NiveauClasse → AnneeScolaire → Classe → Matiere →
StatutEnseignant → Enseignant → PeriodeNotation → TypeEvaluation) — la
revue a vérifié spécifiquement qu'aucun `Guid` de même type n'était
inversé entre deux paramètres de construction (`Evaluation`/`Note`
prennent chacun 5-6 `Guid` positionnels), le risque le plus probable dans
une chaîne de seed aussi longue.

**Aucun point de vigilance hérité des lots 3a/3b résolu dans ce lot** —
la mise en quarantaine des rejets de push, le curseur non persisté,
l'écriture non protégée au démarrage et `EnsureCreated` sans migration
restent tous ouverts (voir sections 6decies/6undecies).

**Revue finale de branche (modèle le plus capable) et vague de
correction** : verdict initial "Ready to merge: No" — 1 Critical, 1
Important, 3 Minor. Les 3 premiers (F1/F2/F3) corrigés par une vague de
correction dédiée (commit `f1c84d2`) : (F1, même mécanisme que les lots
3a/3b — troisième récurrence de cette classe de bug) `Evaluation` n'avait
aucune limite de longueur/valeur alors que la configuration EF partagée
et le validateur serveur en déclarent — corrigé en miroir exact de
`CreerEvaluationValidator` (`Nom` ≤ 150 caractères, `NoteMaximale`/
`Coefficient` dans `]0 ; 999,99]`), plus `Maximum="999.99"` ajouté aux 2
`NumericUpDown` concernés dans `NotesView.axaml` ; (F2) `EstChargement`/
`ErreurChargement`/`EstPret`/`AErreur` étaient calculés correctement par
le ViewModel mais jamais liés dans la vue — un utilisateur déconnecté ou
une erreur de chargement se retrouvait devant trois `ComboBox` vides sans
aucun signal — corrigé en reprenant le patron déjà établi par
`PresencesView.axaml` ; (F3) `ServiceNotesLocal.CreerNoteAsync` ne
traçait jamais l'auteur d'une note créée — corrigé en miroir de
`ModifierNoteAsync`. Re-revue ciblée : approuvée sans réserve, aucune
régression. Tests après la vague de correction : `Domain.Tests` 326/326,
`Client.Data.Tests` 64/64, `Client.Tests` 276/277 (1 ignoré sans rapport,
pas la flakiness déjà connue).

**F4 et F5, sciemment non corrigés dans ce lot, points de vigilance pour
un lot futur** :
- **F4** : le `NumericUpDown` du mode saisie a un `Maximum="20"` figé,
  indépendant de la `NoteMaximale` réelle de l'évaluation sélectionnée —
  une évaluation notée sur 100 ne peut pas recevoir de note au-delà de
  20. Nécessite de lier `Maximum` à
  `EvaluationSelectionnee.NoteMaximale` et une décision de conception sur
  le comportement quand `NoteMaximale` est `null` (illimité ? valeur par
  défaut ?) — pas une correction mécanique d'une ligne.
- **F5** : `EnregistrerNotes` n'a aucune atomicité (un aller-retour HTTP
  par note — un échec partiel est récupérable, pas corrupteur, mais pas
  transactionnel) et écrase toujours `Absent` à `false` à chaque
  enregistrement, y compris pour une note où `Absent=true` avait déjà été
  positionné côté serveur. Ni bloquant pour la synchro, ni trivial à
  corriger sans décision de conception sur le comportement voulu.

**Prochaine étape (à l'époque)** : lots 3d+ — voir section 6terdecies
ci-dessous, lot 3d (Finances) maintenant terminé. **Reste toujours à
faire, non bloquant pour aucune fusion (jugement explicite de la revue
finale)** : la passe de vérification interactive manuelle de l'écran
Notes décrite ci-dessus.

## 6terdecies. Étape 6, sous-projet 3, lot 3d (reconstruction de l'écran Finances) — TERMINÉ et fusionné dans `main` (2026-09-20)

**Spec** : `docs/superpowers/specs/2026-09-20-lot-3d-finances-design.md`.
**Plan exécuté** : `docs/superpowers/plans/2026-09-20-lot-3d-finances.md`
(6 tâches), via `subagent-driven-development` dans un worktree dédié
(`worktree-lot-3d-finances`).

**Groupes candidats passés en revue avant de choisir celui-ci** : Documents
(4 fiches Bulletin/CarteScolaire/Certificat/Recu) et Portails
(Élève/Parent) écartés — même défaut que les écrans Fiche déjà exclus
(un seul enregistrement fictif figé, aucune navigation avec passage de
paramètre). `EtatsViewModel`/`TableauDeBordEnseignantViewModel` sont des
coquilles vides (contenu 100 % XAML statique), rien à câbler. Finances
retenu : écran liste (pas de défaut Fiche), entités déjà généralisées
dans le moteur de synchro au sous-projet 2.

**Ce qui a été construit** :
1. **3 nouvelles paires repository/service** : `ModePaiement` (référence
   hybride, même patron que `TypeEvaluation`), `Echeancier` (référence
   simple par établissement, lecture seule dans ce lot), `Paiement`
   (lecture + création — `ServicePaiementsLocal.CreerPaiementAsync`
   reproduit fidèlement `CreerPaiementHandler` serveur : applique le
   paiement sur l'échéancier — refuse un surpaiement —, crée le paiement
   et son reçu, recalcule la synthèse financière de l'élève, le tout dans
   une seule transaction locale). Un `LocalRecuRepository` (`Client.Data`)
   existe aussi, composé uniquement en interne par `ServicePaiementsLocal`
   — aucune façade `Client.Services` publique pour `Recu`, aucun écran
   n'en a besoin dans ce lot. Réutilisation telle quelle de
   `ISyntheseFinanciereRepository`/`ServiceSynthesesFinancieresLocal`
   (déjà local depuis le lot 3b) pour les cartes de stats et les colonnes
   Payé/Dû/Solde/Statut du tableau.
2. **`FinancesViewModel` entièrement reconstruit** : tableau réel (une
   ligne par élève, jointure Synthèse+Élève+Inscription+Classe+Année
   scolaire — la classe courante d'un élève est résolue en prenant
   l'inscription dont l'année a la date de début la plus récente, aucun
   signal "année en cours" n'existe ailleurs dans le client), formulaire
   "Enregistrer un paiement" avec deux points d'entrée (bouton d'en-tête
   avec sélection d'élève, action de menu par ligne avec élève déjà
   déterminé). Statut affiché : adopte directement l'enum du domaine
   (`StatutPaiementEleveApi` — À jour/Partiel/En retard/Soldé) plutôt que
   l'ancien vocabulaire à 3 valeurs inventées de l'écran.
3. **`FinancesView.axaml` câblé** : bouton d'en-tête et action de menu par
   ligne réellement câblés, badge à 4 états, chargement/erreur affichés
   (même patron que `PresencesView.axaml`/`NotesView.axaml`), formulaire
   de paiement inline ajouté. Un vrai bug trouvé et corrigé pendant la
   revue (pas par l'implémenteur, qui l'avait honnêtement signalé sans le
   corriger, hors périmètre déclaré de sa tâche) : la colonne "Échéance"
   du tableau restait liée à `PaiementLigne.Echeance` (un `DateTime?` brut)
   au lieu de `EcheanceLibelle` (la chaîne calculée construite exactement
   pour cette colonne, "Réglée" ou une date formatée) — un oubli du plan
   lui-même, pas de l'implémenteur ; corrigé par une reprise ciblée du
   même agent, amendée dans le même commit.

**Limite de vérification assumée, comme au lot 3c** : aucun agent n'a pu
tester interactivement le formulaire de paiement (pas d'outil GUI) —
vérification de compilation (*compiled bindings* `x:DataType`) + relecture
manuelle exhaustive de chaque chemin de binding à la place. Risques
résiduels explicitement non couverts : mise en page réelle, bascule
`IsVisible` à l'exécution (formulaire ouvert/fermé,
`AffichageChampEleve`), aller-retour `NumericUpDown`/`decimal?`,
fiabilité de `ComboBox.SelectedItem` par égalité de référence après un
rechargement de liste.

**Décision de portée assumée, pas un oubli** : `ServicePaiementsLocal.
CreerPaiementAsync` ne revérifie pas l'existence de l'élève ni du mode de
paiement (le serveur le fait, défense en profondeur d'un point d'entrée
HTTP public) — l'échéancier et le mode de paiement viennent tous deux de
collections déjà chargées localement par le ViewModel, jamais d'un ID
arbitraire, même choix de portée que `CreerNoteAsync`/`CreerEvaluationAsync`
au lot 3c. Le formulaire garantit structurellement qu'un échéancier
affiché appartient toujours à l'élève sélectionné (liste filtrée par
élève dès l'ouverture du formulaire).

**Revues** : les 6 tâches approuvées (Task 5 avec une correction ciblée
avant approbation finale, voir ci-dessus). Vérification approfondie
notable : la Tâche 3 (`Paiement`+`Recu`, la transaction la plus complexe
de tout le sous-projet 3 jusqu'ici) a eu son ordre exact d'opérations
revérifié ligne par ligne contre le vrai `CreerPaiementHandler` serveur
(mutation de l'échéancier AVANT toute création d'entité, re-lecture de
TOUS les échéanciers de l'élève pour le recalcul plutôt que réutilisation
du seul échéancier déjà en mémoire, un seul `SaveChangesAsync` final) —
aucun écart trouvé.

**4ᵉ récurrence de la classe de bug déjà trouvée aux lots 3a/3b/3c**
(validation de bornes manquante côté domaine, SQLite ne l'impose pas,
Postgres si) — mais cette fois **posée dès l'écriture du plan, pas
découverte après coup par une revue finale** : `ModePaiement`
(`Code`≤50/`Libelle`≤150), `Echeancier` (`MontantTotal`≤9 999 999 999,99),
`Paiement` (`Montant`≤9 999 999 999,99, `ReferenceTransaction`≤100),
`Recu` (`NumeroRecu`≤50, `Montant`≤9 999 999 999,99, `Motif`≤250) ont
toutes leurs bornes ajoutées directement dans les Tâches 1-3, TDD complet
(RED avant GREEN sur chacune). Reste ouvert, comme toujours : la question
systémique de savoir si cette classe de bug mérite un correctif
structurel plutôt qu'un mirroring manuel lot par lot.

**Aucun point de vigilance hérité des lots précédents résolu dans ce
lot** — tous restent ouverts (sections 6decies/6undecies/6duodecies).

**Revue finale de branche (modèle le plus capable) et vague de
correction** : verdict initial "Ready to merge: No" — 1 Critical, 2
Important, plusieurs Minor. La revue a relancé les 3 suites de tests
elle-même (`Domain.Tests` 341/341, `Client.Data.Tests` 70/70,
`Client.Tests` 276/277) et revérifié indépendamment la cohérence
inter-tâches, l'ordre exact des opérations de `CreerPaiementAsync` et la
4ᵉ récurrence de bornes — tout confirmé propre. Les 2 écarts réels
corrigés par une vague de correction dédiée (commit `ed4884a`) :

- **C1 Critical** (défaut de machine à états entre les 2 points d'entrée
  du formulaire, pas un défaut de binding — ni les *compiled bindings* ni
  une relecture de chemins de binding n'auraient pu le voir) :
  `OuvrirFormulaireGlobal` ne réinitialisait jamais `EleveSelectionne`/
  `EcheancierSelectionne`/`EcheanciersDisponibles` d'une session de
  formulaire précédente, et le bouton d'en-tête restait cliquable pendant
  que le formulaire était ouvert (pas de modal) — un enchaînement de
  clics ordinaires (ouvrir pour l'élève A, sans fermer ouvrir pour
  l'élève B via une ligne, rouvrir le bouton d'en-tête) pouvait soumettre
  un paiement pour A contre l'échéancier de B, corrompant les deux
  synthèses financières. Racine : la Tâche 3 avait explicitrement fait
  l'économie de la vérification élève/échéancier de `CreerPaiementHandler`
  en supposant que l'UI ne pouvait jamais présenter une paire incohérente
  — hypothèse vraie pour un des deux points d'entrée seulement, jamais
  vérifiée pour l'autre. Corrigé en réinitialisant tous les champs à
  CHAQUE ouverture (pas seulement à la fermeture), et en réintroduisant
  la vérification serveur comme défense en profondeur.
- **I2 Important** : les 3 `StatCard` d'en-tête et l'eyebrow de la page
  restaient des données de démonstration figées au-dessus d'un tableau
  désormais réel, sans aucune distinction visuelle — le document de
  clôture initial de ce lot (paragraphe ci-dessus) affirmait à tort
  qu'elles avaient été câblées. Corrigé pour les 2 cartes dérivables des
  données déjà chargées (nombre d'élèves avec un solde restant, montant
  total encaissé, libellés reformulés honnêtement — "Soldes restants" et
  "Total encaissé" plutôt que "en retard"/"ce trimestre", signaux que les
  données ne portent pas réellement) ; la 3ᵉ carte ("Reçus émis") est
  retirée plutôt que remplie d'un chiffre fabriqué, aucune façade `Recu`
  publique n'existant dans ce lot.

Re-revue ciblée : approuvée sans réserve, aucune régression (retracé
indépendamment le scénario de défaillance exact contre le code corrigé,
pas seulement relu le diff).

**I3 Important et points Minor, sciemment non corrigés dans ce lot,
points de vigilance pour un lot futur** :
- **I3** : `CreerPaiementAsync` — le cœur de tout ce lot — n'a aucune
  couverture de test automatisée ; la preuve bout-en-bout reproduit sa
  séquence de mutations en ligne plutôt que d'appeler la méthode
  elle-même (choix assumé à l'écriture du plan : les classes
  `Service*Local` utilisent un chemin de base SQLite par défaut codé en
  dur, les rendant impossibles à piloter isolément depuis un test —
  convention déjà présente dans tout le projet, mais c'est la première
  fois qu'une méthode `Service*Local` est assez complexe pour que le vide
  compte réellement). Un correctif structurel (une surcharge acceptant un
  contexte explicite, ou l'extraction de la transaction dans une méthode
  statique testable prenant des repositories) dépasse le périmètre d'une
  vague de correction.
- Le `.Replace(' ', ' ')` de normalisation d'espace FCFA
  (`PaiementLigne.cs`) est un no-op littéral : la culture fr-FR sous ICU
  émet en réalité U+202F (espace fine insécable) comme séparateur de
  milliers pour `"N0"`, pas U+00A0 — la normalisation prévue ne se
  déclenche jamais. Inoffensif sur la plupart des polices, mais à
  corriger un jour avec le bon point de code.
- Plusieurs éléments du tableau restent en dur (nombre de résultats,
  pagination, le chip "Statut : En retard") — incohérent avec la
  convention déjà suivie par d'autres écrans liste de ce sous-projet
  (`ElevesListeView`/`PresencesView` câblent ces éléments).
- Aucun état vide pour une installation neuve (tableau blanc sous des
  en-têtes réels).
- `Recu.Annuler`/`SyntheseFinanciereEleve` n'ont toujours pas de contrôle
  de bornes — même classe de bug, mais `Annuler` est hors périmètre de ce
  lot et `SyntheseFinanciereEleve` mirroire exactement le serveur.

**Prochaine étape (à l'époque)** : lots 3e+ — voir section 6quaterdecies
ci-dessous, lot 3e (Statistiques) implémenté mais pas fusionné.

## 6quaterdecies. Étape 6, sous-projet 3, lot 3e (reconstruction de l'écran Statistiques) — TERMINÉ et fusionné dans `main` après accord du collègue (2026-09-21)

**Spec** : `docs/superpowers/specs/2026-09-21-lot-3e-statistiques-design.md`.
**Plan exécuté** : `docs/superpowers/plans/2026-09-21-lot-3e-statistiques.md`
(3 tâches), via `subagent-driven-development` dans un worktree dédié
(`worktree-lot-3e-statistiques`), resté non fusionné jusqu'à l'accord du
collègue, puis fusionné en avance rapide (`3fbb4c0..c49a84e`), suite de
tests du client relancée sur le résultat fusionné : 299 réussis, 1
ignoré, 0 échec.

**⚠ Point de coordination non respecté au démarrage (traité avant la
fusion, voir plus haut)** : contrairement aux sections 3/4 de `COLLABORATEUR-DEMARRAGE.md`
(coordination + mise à jour de la liste des fichiers *avant* de démarrer un
lot), ce lot a été démarré sans avoir vérifié que le collègue ne travaille
pas sur cet écran ; l'utilisateur l'a relevé pendant l'exécution. Ce lot
touche `StatistiquesViewModel.cs` et `StatistiquesView.axaml` (UI d'un
écran jamais modifié depuis le premier commit du projet), plus
`ServiceEleves.cs`/`ServiceElevesLocal.cs` (DTO partagé) et
`ElevesListeViewFlyoutTests.cs` (une ligne, pour que le test compile).
**Décision de l'utilisateur : terminer en local, ne fusionner qu'après
accord du collègue.**

**Groupes candidats passés en revue** : Documents (liste) — valable, une
entité serveur `DocumentGenere` existe déjà, non retenu ; Parametres —
gain partiel (2 onglets sur 5), non retenu ; **JournalAudit — soupçonné
réutilisable via le sous-projet 1, vérifié et écarté** : la table
`JournalAudit` existe mais n'est écrite nulle part dans le code et n'a
aucune méthode de lecture ; ce que le sous-projet 1 a construit
(`ChangementServeur`) est un journal de synchro technique, pas un journal
lisible par un humain ; Examens — aucune fondation serveur ; Auth restant —
demande une vraie capacité de réinitialisation de mot de passe.
Statistiques retenu : aucun nouveau repository.

**Ce qui a été construit** :
1. `EleveApiDto` gagne `DateNaissance`/`Sexe` (existaient sur l'entité,
   pas dans le DTO). Le serveur (`EleveDto`) ne les expose pas non plus ;
   sans conséquence tant que `ServiceEleves` (HTTP) n'est appelé par aucun
   écran câblé (chemin mort depuis le lot 3b), mais si ce chemin était
   réactivé, ces deux champs reviendraient silencieusement à `default`/`null`.
2. `StatistiquesViewModel` reconstruit : les 4 filtres (Année/Cycle/Classe/
   Sexe) pilotent une seule population d'élèves filtrée dont dérivent toutes
   les statistiques. Deux conventions de pourcentage volontairement
   différentes, vérifiées dans les données du prototype : effectif par âge =
   part du total, effectif par classe = part du maximum de sa liste. Les
   élèves sans sexe renseigné comptent dans l'effectif total mais pas dans
   la répartition filles/garçons.
3. `StatistiquesView.axaml` câblé (chargement/erreur, listes réelles
   d'années et de classes, cartes et donut).
4. **Restent des données d'exemple inchangées** : la StatCard "Taux de
   réussite global" et le graphique BEPC/BAC (aucun domaine Examens), déjà
   signalés comme tels par un bandeau dans la vue.

**Revues, défauts trouvés et corrigés** (chaque tâche a eu un tour de
correction) : Tâche 2 — la logique était juste mais les tests ne
mobilisaient jamais le filtre Sexe, donc ne pouvaient pas détecter les deux
calculs (nombre de classes, effectif par classe) que le premier brouillon
du plan avait faux ; le test du pourcentage-du-maximum n'utilisait qu'une
classe et passait quelle que soit la convention. Tâche 3 — la carte
"Répartition filles/garçons" affichait deux nombres bruts sans dire lequel
était lequel, et le centre du donut un effectif au lieu d'un pourcentage
(défaut introduit par le plan lui-même, signalé par l'implémenteur avant
la revue) ; corrigé par 3 textes formatés dont les deux pourcentages font
toujours 100. Le sous-titre de la page affichait en dur un faux nom
d'établissement et une année fixe : remplacé par un texte neutre.

**Revue finale de branche (modèle le plus capable) et vague de
correction** : verdict initial "Ready to merge: No" — 0 Critical, 3
Important, plusieurs Minor. La revue a écrit des tests-sondes jetables
(supprimés ensuite) pour reproduire chaque défaut et pour trancher par
l'expérience le risque Avalonia que les revues par tâche n'avaient pas pu
trancher. Les trois Important, aucun visible par des liaisons compilées ni
par les tests par tâche (des défauts de *forme des données*, pas de
liaison) :
- **Effectif compté par inscription et non par élève** : un élève avec deux
  inscriptions la même année (le type `Transfert` existe pour cela ; l'index
  (élève, année) n'est pas unique en base) comptait deux fois dans
  l'effectif total, la répartition par sexe et les tranches d'âge. Corrigé
  (élèves distincts). Conséquence assumée : dans "Effectif par classe", un
  élève transféré apparaît dans les deux classes (il est réellement dans les
  deux listes), donc la somme des barres peut dépasser l'effectif total.
- **Cycle Primaire** : l'écran ne le proposait pas comme filtre ni comme
  groupe, un élève de primaire n'entrait dans aucune tranche d'âge (elles
  commençaient à 11 ans), et sélectionner une classe de primaire affichait
  un effectif total au-dessus de listes vides. **Écart assumé par rapport à
  la spec, qui l'excluait** : le filtre Cycle a maintenant 4 entrées
  (Tous/Primaire/Collège/Lycée), un groupe "Primaire" (masqué s'il est vide,
  comme `ClassesListeView`) et une tranche "< 11 ans", pour que la carte
  d'âge se réconcilie avec l'effectif total.
- **Sexe comparé en chaîne exacte** : les données locales arrivent par
  synchronisation depuis un serveur qui ne contraint que la longueur
  (`MaxLength(10)`), donc "F" ou "masculin" disparaissait sans signal de la
  répartition (une cohorte 50/50 s'affichait "67 % · 33 %"). Corrigé par
  une classification tolérante (casse, accents, initiale) et l'effectif
  "non renseigné" est affiché à côté de la répartition quand il n'est pas
  nul.
Corrigés aussi : commentaires de la vue devenus faux, absence totale de test
du filtre Année, accord "1 fille", jointure élève par dictionnaire.
Re-revue ciblée : approuvée, aucun nouveau défaut.

**Risque Avalonia tranché** (les revues par tâche disaient ~75 % de
confiance) : les deux `ComboBox` Année/Classe combinent `ItemsSource` et
`SelectedIndex` liés (aucun précédent dans le dépôt). Testé
empiriquement sur le build Avalonia du projet : `Clear()` remet
`SelectedIndex` à -1 **et l'écrit en retour** dans le ViewModel ; le
re-remplissage ne restaure rien ; le ViewModel remet ensuite l'index à 0,
ce qui sélectionne bien "Toutes les classes". Au montage avec une liste
vide, le `ComboBox` se corrige à -1 **sans l'écrire en retour** : sans le
durcissement `AnneeIndex = -1` posé avant le remplissage, la liste Année
s'affichait vide — ce durcissement est donc indispensable, pas cosmétique.

**Décisions non tranchées, documentées** : les inscriptions provisoires
(`StatutInscription == Provisoire`) et les élèves inactifs (`Actif ==
false`) sont comptés dans toutes les statistiques — défendable, mais à
confirmer pour un rapport destiné au ministère.

**Limites assumées** : aucune vérification interactive (pas d'outil GUI),
comme aux lots 3c/3d. Ne peut pas produire un *mauvais chiffre* mais reste à
voir à l'œil : mise en page (grille à 4 colonnes des filtres, largeur des
barres, rendu du donut à deux arcs, bascule spinner → contenu), latence
perçue du recalcul (3 recalculs par changement d'année/cycle, ~1300 élèves),
comportement de la liste déroulante ouverte. Points parqués : attentes
`Task.Delay(50)` dans les tests, pas de garde de réentrance sur le triple
recalcul, pas de test pour un arrondi exactement à .5, la règle de sexe
"commence par f/m" est volontairement permissive ("Mixte" compterait comme
Masculin).

## 7. Fichiers de référence

- Ledger portage + Phase I : `.superpowers/sdd/2026-09-07-p2a-primitives/progress.md`
- Spec sync offline-first : `docs/superpowers/specs/2026-09-11-synchronisation-offline-first-design.md`
- Plan détaillé étapes 1-4 (Tâches 5-10 à revalider) : `docs/superpowers/plans/2026-09-11-synchronisation-moteur-eleve.md`
- Spec + plan sous-projet 2, lot 1 (structure scolaire) : `docs/superpowers/specs/2026-09-16-generalisation-synchro-lot-structure-scolaire-design.md` / `docs/superpowers/plans/2026-09-16-generalisation-synchro-lot-structure-scolaire.md`
- Plan sous-projet 2, lot 2 (Élèves & vie scolaire) : `docs/superpowers/plans/2026-09-16-generalisation-synchro-lot-eleves-vie-scolaire.md` (pas de spec dédiée — réutilise celle du lot 1)
- Plan sous-projet 2, lot 3 (Notes & évaluations) : `docs/superpowers/plans/2026-09-17-generalisation-synchro-lot-notes-evaluations.md` (pas de spec dédiée — réutilise celle du lot 1)
- Plan sous-projet 2, lot 4 (Finances) : `docs/superpowers/plans/2026-09-18-generalisation-synchro-lot-finances.md` (pas de spec dédiée — réutilise celle du lot 1)
- Plan sous-projet 2, lot 5 (Bulletins) : `docs/superpowers/plans/2026-09-19-generalisation-synchro-lot-bulletins.md` (pas de spec dédiée — réutilise celle du lot 1)
- Plan sous-projet 2, lot 6 (Emploi du temps / divers) : `docs/superpowers/plans/2026-09-19-generalisation-synchro-lot-emploi-du-temps-divers.md` (pas de spec dédiée — réutilise celle du lot 1) — **dernier lot, sous-projet 2 clos**
- Ce document : `docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md`
