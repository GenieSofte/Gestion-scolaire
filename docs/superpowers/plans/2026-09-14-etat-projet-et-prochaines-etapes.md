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

## 3. La feuille de route de synchronisation offline-first (validée, pas encore commencée)

**Spec complète** : `docs/superpowers/specs/2026-09-11-synchronisation-offline-first-design.md`
— lire ce document pour l'architecture détaillée (mécanisme de fusion par
champ, protocole push/pull, `Outbox`, etc.). Résumé des 8 étapes :

1. `EntiteBase` (+4 champs de synchro) + migration backend.
2. `GenieSoft.Client.Data` : squelette + `GenieSoftLocalDbContext` SQLite.
3. Endpoints `/api/sync/push` + `/api/sync/pull` + table `ChangementServeur`.
4. Moteur + Outbox, preuve bout-en-bout sur **Eleve** seul.
5. Auth locale (`ServiceAuthLocale`, réutilise l'algo `AuthentifierUtilisateurHandler` contre SQLite).
6. Généraliser le mécanisme validé à l'étape 4 à toutes les entités.
7. Brancher les 37 ViewModels sur les vrais repositories locaux.
8. Écran "Conflits à résoudre" (nouveau, absent du prototype HTML).

**Plan d'implémentation détaillé des étapes 1-4** (TDD, 10 tâches) :
`docs/superpowers/plans/2026-09-11-synchronisation-moteur-eleve.md`.

⚠️ **Ce plan a été écrit AVANT le remplacement du backend par l'ami — il
n'a jamais été exécuté (aucune tâche commencée), donc rien n'a été perdu,
mais il faut le relire et le corriger contre le code actuel avant de
lancer la moindre tâche** : noms de fichiers, structure exacte de
`GenieSoftDbContext`, migrations existantes, etc. peuvent avoir changé.
Vérifier notamment : `src/GenieSoft.Domain/Common/EntiteBase.cs` (doit
être revenu à sa forme d'origine, sans les 4 champs de synchro),
l'organisation des `Configurations/` EF dans `Infrastructure`.

## 4. Impact du fusionnage "Phase I" sur cette feuille de route

Les 8 écrans re-câblés (7 modules + Connexion) parlent **directement en
HTTP** à l'Api via `Services/*.cs` — c'est l'inverse de l'architecture
offline-first cible (le client ne doit jamais parler à l'Api, seulement à
SQLite local ; seul `MoteurSynchronisation` parle HTTP). Ce n'est pas une
régression du plan, mais ça alourdit l'étape 7 : ces 8 écrans devront
être re-câblés une seconde fois plus tard (Service HTTP → Repository
local). Détail complet dans le ledger, section Phase I.

## 5. PROCHAINE ACTION CONCRÈTE — validée par l'utilisateur, pas encore commencée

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

## 6. Fichiers de référence

- Ledger portage + Phase I : `.superpowers/sdd/2026-09-07-p2a-primitives/progress.md`
- Spec sync offline-first : `docs/superpowers/specs/2026-09-11-synchronisation-offline-first-design.md`
- Plan détaillé étapes 1-4 (à revalider) : `docs/superpowers/plans/2026-09-11-synchronisation-moteur-eleve.md`
- Ce document : `docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md`
