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

## 3. La feuille de route de synchronisation offline-first (étape 1 TERMINÉE, 2-8 pas commencées)

**Spec complète** : `docs/superpowers/specs/2026-09-11-synchronisation-offline-first-design.md`
— lire ce document pour l'architecture détaillée (mécanisme de fusion par
champ, protocole push/pull, `Outbox`, etc.). Résumé des 8 étapes :

1. ✅ **TERMINÉE (2026-09-15)** — `EntiteBase` (+4 champs de synchro) +
   migration backend. Détail complet en section 6.
2. `GenieSoft.Client.Data` : squelette + `GenieSoftLocalDbContext` SQLite.
3. Endpoints `/api/sync/push` + `/api/sync/pull` + table `ChangementServeur`.
4. Moteur + Outbox, preuve bout-en-bout sur **Eleve** seul.
5. Auth locale (`ServiceAuthLocale`, réutilise l'algo `AuthentifierUtilisateurHandler` contre SQLite).
6. Généraliser le mécanisme validé à l'étape 4 à toutes les entités.
7. Brancher les 37 ViewModels sur les vrais repositories locaux.
8. Écran "Conflits à résoudre" (nouveau, absent du prototype HTML).

**Plan d'implémentation détaillé des étapes 1-4** (TDD, 10 tâches) :
`docs/superpowers/plans/2026-09-11-synchronisation-moteur-eleve.md`.
Tâches 1-4 (= étape 1) exécutées et committées le 2026-09-15 — voir
section 6 pour les écarts trouvés et corrigés en route.

⚠️ **Tâches 5-10 de ce plan (= étapes 2-4 de la spec) restent à revalider
contre le code actuel avant exécution**, comme l'a été la Tâche 1-4 —
elles n'ont pas encore été relues ligne à ligne contre l'état réel du
backend. Deux écarts déjà repérés en passant (non corrigés, à traiter
quand on y arrivera) : `ErreurValidationException` prend
`IEnumerable<string>` et non `Dictionary<string,string[]>` (Tâche 7) ; les
GUID de permission proposés (`...0109`/`...0110`) sont déjà pris, prendre
`114`/`115` à la place (Tâche 7 aussi).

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

**Prochaine action concrète : aucune validée pour l'instant.** L'étape 1 de
la feuille de route de synchronisation (section 3) reste la suite logique,
mais son plan détaillé (`2026-09-11-synchronisation-moteur-eleve.md`) doit
d'abord être revalidé contre le code actuel avant tout lancement de tâche
(voir l'avertissement en section 3).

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

## 6. Étape 1 de la synchro (EntiteBase + migration) — TERMINÉE (2026-09-15)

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

## 7. Fichiers de référence

- Ledger portage + Phase I : `.superpowers/sdd/2026-09-07-p2a-primitives/progress.md`
- Spec sync offline-first : `docs/superpowers/specs/2026-09-11-synchronisation-offline-first-design.md`
- Plan détaillé étapes 1-4 (Tâches 5-10 à revalider) : `docs/superpowers/plans/2026-09-11-synchronisation-moteur-eleve.md`
- Ce document : `docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md`
