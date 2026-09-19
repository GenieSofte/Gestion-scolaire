# Démarrage — pour le collègue qui rejoint le projet

Ce fichier est un point d'entrée rapide pour savoir où se situer et quoi
prendre en charge sans marcher sur le travail déjà en cours. Il ne remplace
pas la documentation détaillée du projet — il t'y renvoie.

## 1. À lire avant toute chose

`docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md`

C'est LE document de référence de ce projet — état réel du code, ce qui est
fait et vérifié, ce qui reste à faire, et les pièges déjà rencontrés. Lis-le
en entier avant d'écrire la moindre ligne de code : il t'évitera de refaire
des erreurs déjà identifiées (SDK .NET, conventions de test, etc.).

Résumé ultra-rapide de GenieSoft : SIS/ERP scolaire offline-first pour le
Niger. Frontend Avalonia UI/.NET 10, backend Clean Architecture .NET 8
(Domain/Application/Infrastructure/Api), EF Core + PostgreSQL. Le client
doit pouvoir fonctionner sans réseau continu — c'est pour ça qu'il y a un
mécanisme de synchronisation entre une base locale SQLite et le serveur.

## 2. Mise en route locale

Aucun README n'existe encore pour ça — voici les étapes concrètes pour
avoir le projet qui tourne chez toi, dans l'ordre.

**Prérequis** : SDK .NET 10 installé. Si tu as aussi une version plus
ancienne du SDK sur ta machine, vérifie avec `dotnet --version` lequel est
résolu par défaut — les projets `net10.0` (le client Avalonia) ont besoin
du SDK 10, les projets `net8.0` (tout le backend) fonctionnent avec les
deux.

1. **PostgreSQL** — `docker compose up -d` à la racine du dépôt (ou
   `docker-compose up -d` selon ta version de Docker). Le
   `docker-compose.yml` du dépôt correspond exactement à la config par
   défaut de `src/GenieSoft.Api/appsettings.Development.json` (port 5433) —
   rien à modifier.
2. **Appliquer les migrations** :
   ```bash
   dotnet ef database update --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api
   ```
   (installe l'outil si besoin : `dotnet tool install --global dotnet-ef`)
3. **Lancer l'Api** : `dotnet run --project src/GenieSoft.Api` — écoute par
   défaut sur `http://localhost:5139` (Swagger sur `/swagger`).
4. **Amorcer le premier établissement** (une seule fois, l'Api doit
   tourner) — la clé de développement est déjà dans
   `appsettings.Development.json` (`Amorcage:CleSecrete`) :
   ```bash
   curl -X POST http://localhost:5139/api/amorcage/etablissement \
     -H "Content-Type: application/json" \
     -H "X-Cle-Amorcage: cle-amorcage-developpement-uniquement" \
     -d '{"codePays":"NE","nomEtablissement":"École de test","secteur":0,"nomUtilisateurAdmin":"admin","motDePasseAdmin":"MotDePasseSolide123!","nomCompletAdmin":"Administrateur"}'
   ```
   (`secteur: 0` = Public, `1` = Privé — voir `GenieSoft.Domain.Enums.Secteur`.)
   La réponse contient `etablissementId` — note-le, il te sert à l'étape
   suivante.
5. **`client.settings.json`** — le client Avalonia le lit au démarrage
   (`ConfigurationClient.cs`) mais ce fichier est volontairement gitignoré
   (il est propre à chaque machine) : personne ne va le créer pour toi, et
   son absence plante la connexion **silencieusement**, sans message
   d'erreur visible — c'est le bug qu'on a mis du temps à comprendre au
   début de cette session. Crée-le à la main, à côté de l'exécutable compilé
   (`src/GenieSoft.Client/GenieSoft.Client.Desktop/bin/Debug/net10.0/client.settings.json`
   — le dossier `bin/` n'existe qu'après un premier build) :
   ```json
   {
     "ApiBaseUrl": "http://localhost:5139",
     "EtablissementId": "<le GUID retourné à l'étape 4>"
   }
   ```
   À recréer si jamais tu supprimes le dossier `bin/` (nettoyage, `dotnet
   clean`, etc.) — rien ne te préviendra s'il manque.
6. **Lancer le client** : `dotnet run --project src/GenieSoft.Client/GenieSoft.Client.Desktop`.
   Connecte-toi avec `admin` / `MotDePasseSolide123!` (ou les identifiants
   que tu as choisis à l'étape 4).

## 3. Ce qui est EN COURS — ne pas y toucher sans se coordonner

**Règle simple : si tu ne touches jamais aux dossiers listés ci-dessous, on
ne peut pas se marcher dessus.** Je (Sidikou, avec Claude) travaille
exclusivement sur les couches données/moteur de synchro, jamais sur l'UI.

État actuel : l'étape 6 de la feuille de route de synchronisation
offline-first est découpée en 3 sous-projets indépendants. Le sous-projet 1
(journaliser les écritures serveur) est **terminé et fusionné**. Le
**sous-projet 2 (généraliser le registre de synchro) est maintenant
intégralement terminé et fusionné dans `main`** — les 6 lots (structure
scolaire, élèves & vie scolaire, notes & évaluations, finances, bulletins,
emploi du temps / divers) sont clos, 57 entités couvertes au total, 13
hybrides, aucune modification du mécanisme partagé depuis le lot 1.

Je passe maintenant au **sous-projet 3 : brancher les 37 ViewModels sur de
vrais repositories locaux** — pas encore de plan écrit à ce stade. **Point
de coordination important** : ce sous-projet touche directement les
ViewModels et les écrans, c'est-à-dire exactement la zone que la section 4
ci-dessous te proposait jusqu'ici comme "libre, sans collision" (câbler
d'autres écrans sur l'Api réelle en HTTP direct). Une fois que j'aurai un
plan concret pour le sous-projet 3, je préciserai ici la liste exacte des
écrans que je vais prendre en charge, pour qu'on évite de travailler sur
les mêmes en même temps — **vérifie ce fichier avant de démarrer un
nouvel écran à partir de maintenant**, la situation va changer plus vite
qu'avant.

En attendant ce plan, les dossiers ci-dessous restent ceux où j'ai
travaillé jusqu'ici (sous-projets 1 et 2, désormais terminés) :

- `src/GenieSoft.Domain/` (entités, `EntitesSynchronisables`, `FusionChampsHelper`, `IEntiteHybrideEtablissement`)
- `src/GenieSoft.Application/Synchronisation/`
- `src/GenieSoft.Infrastructure/Persistence/` (`GenieSoftDbContext.cs`, `JournalisationServeurInterceptor.cs`, les migrations)
- `src/GenieSoft.Persistence.Commun/` (configurations EF)
- `src/GenieSoft.Client/GenieSoft.Client.Data/` (le moteur de synchro côté client)

**`ServiceAuthLocale.cs` est terminé** (authentification locale hors-ligne,
étape 5) — construit et testé, mais pas encore branché par défaut
(`ConnexionViewModel` reste sur l'authentification en ligne pour l'instant,
voir section 6bis du document d'état pour la raison). Tu peux le lire, pas
besoin de le modifier.

**Aucun fichier de `GenieSoft.Client/Services/` ni de
`GenieSoft.Client/ViewModels/` n'est touché par ce travail** — c'est
exactement la zone que la section 4 ci-dessous te propose.

**Évite les 5 dossiers listés ci-dessus**, ou préviens-moi avant d'y
toucher — le risque de conflit de fusion et de travail en double y est le
plus élevé.

## 4. Ce que tu peux prendre en charge en parallèle, sans collision

### Option recommandée : câbler d'autres écrans sur l'Api réelle

Sur les 37 écrans portés visuellement depuis le prototype HTML, seuls 8
parlent réellement au backend (Élèves, Classes, Enseignants, Matières,
Présences, Tableau de bord, Utilisateurs, Connexion). **Les 29 autres
tournent encore sur des données locales/statiques du prototype.**

Le patron à suivre existe déjà et est documenté :
- `docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md`,
  section 5 ("Interface-seam") — chaque écran câblé a une classe `Service*`
  qui implémente une interface `I<Entite>Repository`, et le ViewModel prend
  ce type interface en paramètre de constructeur (pas la classe concrète).
- Regarde `src/GenieSoft.Client/GenieSoft.Client/Services/` pour un exemple
  concret déjà fait (ex. `ServiceEleves.cs` + `IEleveRepository.cs`) et le
  ViewModel correspondant qui le consomme.

**Piège déjà identifié et accepté** (section 4 du document d'état) : câbler
un écran en HTTP direct aujourd'hui crée un peu de travail en double plus
tard (l'étape 6 les fera passer sur des repositories locaux à la place).
C'est un compromis déjà fait consciemment sur les 8 premiers écrans — pas
une raison de ne pas continuer, juste à savoir.

**Choisis des écrans que je ne suis pas en train de toucher** (donc pas les
8 déjà câblés) — vérifie avec `git log`/`git status` avant de démarrer sur
un module au cas où il aurait bougé depuis ce fichier.

**Liste concrète d'écrans pas encore branchés** (dans
`src/GenieSoft.Client/GenieSoft.Client/ViewModels/`), à prendre dans
n'importe quel ordre :
- `Finances/FinancesViewModel.cs`
- `Notes/NotesViewModel.cs`
- `Documents/*.cs` (Bulletin, Certificat, Reçu, Carte scolaire)
- `EmploiDuTemps/*.cs`
- `JournalAudit/JournalAuditViewModel.cs`
- `Parametres/ParametresViewModel.cs`
- `Examens/ExamensViewModel.cs`
- `Etats/EtatsViewModel.cs`
- `Statistiques/StatistiquesViewModel.cs`
- `Portails/PortailEleveViewModel.cs`, `Portails/PortailParentViewModel.cs`

Ignore `GalerieTokensViewModel.cs` et `PrimitivesGraphiquesDemoViewModel.cs`
— ce sont des démos internes du design system, pas des écrans métier.

### Autre piste indépendante : vérifier la cible .NET du backend

Le backend a été entièrement refait par toi en .NET 8, alors que le client
Avalonia cible .NET 10. Le document d'état note que ce point n'a jamais été
tranché explicitement (repasser le backend en .NET 10, ou rester en .NET 8
délibérément). Une vérification + décision documentée serait utile et ne
touche aucun fichier du travail en cours sur l'étape 6.

### Stretch goal : étape 7 (écran "Conflits à résoudre")

Nouvel écran, absent du prototype HTML — liste les lignes de la table
`JournalConflit` (déjà présente côté serveur) et permet de les marquer
résolues. Indépendant du moteur de synchro lui-même, mais demande un peu
de conception avant de coder (nouvel endpoint Api si aucun n'existe encore,
maquette de l'écran). À ne prendre que si les deux options précédentes sont
épuisées, ou si tu préfères commencer par une petite spec.

## 5. Conventions du projet — non négociables

- **Nommage français partout dans le code** (classes, méthodes, variables,
  messages) — cohérent avec l'existant.
- **TDD** sur toute logique métier, pas sur la pure transcription visuelle.
- **SDK .NET** : le `dotnet` du PATH peut résoudre vers une version trop
  ancienne pour cibler `net10.0` selon la machine — vérifie avec
  `dotnet --version` avant de lancer un build qui échoue bizarrement.
- **Squelette superpowers** (`.claude/skills/`) : ce projet utilise le
  framework de skills Claude Code pour tout travail non trivial —
  `brainstorming` avant de concevoir quoi que ce soit de plus qu'un
  correctif isolé, `writing-plans` pour poser un plan avant l'implémentation
  d'une fonctionnalité complète, `subagent-driven-development` ou
  `executing-plans` pour l'exécuter. Si tu utilises Claude Code aussi,
  invoque ces skills plutôt que d'improviser.
- **Aucune régression** : lance la suite de tests concernée avant de
  committer (`dotnet test <projet>` — voir le document d'état pour les
  spécificités par projet, net8.0 vs net10.0 n'utilisent pas le même SDK).

## 6. Git — pour travailler en parallèle sans se marcher dessus

- Travaille sur une branche séparée (ou un worktree — voir
  `.claude/skills/using-git-worktrees/` si tu utilises aussi Claude Code)
  pour ton lot d'écrans, pas directement sur `main`.
- Un commit par écran/fonctionnalité, message clair.
- `git pull`/`git fetch` avant de démarrer une session de travail — je pousse
  régulièrement sur l'étape 6, autant repartir d'une base à jour pour éviter
  les conflits sur les fichiers partagés (`GenieSoftDbContext.cs`,
  `Directory.Packages.props`, etc. — ceux-là, coordonne-toi avec moi avant
  d'y toucher, même en dehors de la liste de la section 2).

## 7. Journal des commits (mis à jour à chaque commit sur mon côté)

Pour que tu puisses suivre l'avancement sans avoir à décortiquer `git log`.
Une entrée par commit ou petit groupe de commits fortement liés, avec la
date/heure réelle du commit. Le plus récent en premier.

- **2026-09-19 (soir)** (ce commit) — Document d'état et journal mis à
  jour pour le lot 6 (Emploi du temps / divers) **et pour la clôture
  complète du sous-projet 2**, avant de dispatcher la revue finale de
  branche. Section 3 réécrite : le sous-projet 2 est terminé, je passe au
  sous-projet 3 (branchement des ViewModels) — point de coordination
  explicite ajouté, car ce sous-projet va toucher la même zone (écrans)
  que celle proposée jusqu'ici en section 4.
- **2026-09-19 (après-midi)** (`f3dcb79`) — Tâche 2 (dernière) du lot 6,
  et dernière tâche du sous-projet 2 : preuve bout-en-bout qu'un
  `Appareil` créé hors ligne arrive sur un 2e appareil après synchro.
  Première preuve bout-en-bout du sous-projet sur une entité NON hybride
  depuis le lot 1 (Eleve/Utilisateur) — referme la boucle sur le chemin
  classique du mécanisme. Aucun code de production changé. Revue de
  tâche : approuvée sans réserve.
- **2026-09-19 (après-midi)** (`96460e7`) — Tâche 1 du lot 6 (Emploi du
  temps / divers) : les 6 entités (`CreneauEdt`, `DocumentGenere`,
  `JournalAudit`, `JournalSynchronisation`, `JournalConflit`, `Appareil`)
  rejoignent `EntitesSynchronisables` — aucune hybride cette fois,
  première fois depuis le lot 1. Deux fichiers de configuration avaient un
  ordre `Ignore`/`Property` inversé par rapport au patron habituel
  (`Ignore(DateCreation)` avant `Property(DateModification)`), géré
  correctement et vérifié précisément par la revue de tâche. Migration :
  24 `AddColumn`, 0 `UpdateData`, appliquée à Postgres local. **Incident
  de dépôt découvert juste avant cette tâche** : le checkout du dépôt
  principal avait basculé de `main` vers une branche locale
  `hacbot-backend` en dehors de toute action de ma part pendant le lot 5 ;
  la fusion du lot 5 et le commit du plan de ce lot 6 avaient atterri là
  au lieu de `main`. Signalé immédiatement, résolu par un fast-forward de
  `main` sur décision de l'utilisateur (aucune divergence, aucune perte).
  Ce lot a été exécuté normalement à partir du `main` corrigé. Revue de
  tâche : approuvée sans réserve.
- **2026-09-19 (après-midi)** (`b961499`) — Vague de correction issue de
  la revue finale du lot 5 : points de vigilance financiers et d'index
  uniques consignés dans le document d'état.
- **2026-09-19 (après-midi)** (`432c9c0`) — Document d'état et journal mis
  à jour pour le lot 5 (Bulletins), avant de dispatcher la revue finale de
  branche (patron du lot 4, reconduit).
- **2026-09-19 (après-midi)** (`f8d4b06`) — Tâche 2 (dernière) du lot 5 :
  preuve bout-en-bout qu'un `GabaritBulletin` personnalisé créé hors ligne
  sur un appareil arrive, après synchro croisée, sur un 2e appareil, et que
  le gabarit système pré-semé via `HasData` reste présent identiquement
  sur les deux appareils sans passer par la synchro. Aucun code de
  production changé. Revue de tâche : approuvée sans réserve.
- **2026-09-19 (après-midi)** (`66db411`) — Tâche 1 du lot 5 (Bulletins) :
  les 4 entités (`GabaritBulletin`, `Bulletin`, `LigneBulletin`,
  `SyntheseBulletin`) rejoignent `EntitesSynchronisables` ; `GabaritBulletin`
  marquée `IEntiteHybrideEtablissement`. Particularité de ce lot : sa
  ligne système était déjà semée via `HasData` (`IdGabaritSystemeParDefaut`)
  — première fois depuis l'étape 5 — d'où une migration avec 16
  `AddColumn` ET 1 `UpdateData` (au lieu de 0 pour les lots 2-4). Le premier
  sous-agent dispatché pour cette tâche a atteint la limite hebdomadaire de
  l'API avant d'écrire quoi que ce soit ; re-dispatché sur un modèle moins
  coûteux, qui a mené la tâche à bien. Revue de tâche : approuvée sans
  réserve, avec vérification caractère pour caractère de l'édition du
  `HasData` (la seule partie non mécanique de cette tâche).
- **2026-09-18 (après-midi)** (`93dab43`) — Document d'état et journal mis à jour pour
  le lot 4 (Finances) **avant** de dispatcher la revue finale de branche,
  pour la première fois depuis le lot 1 : les lots 2 et 3 avaient tous
  deux oublié cette étape (prévue par leur propre plan) et elle avait dû
  être rattrapée après coup par la revue finale.
- **2026-09-18 (après-midi)** (`290e6d1`) — Tâche 2 (dernière) du lot 4 : preuve
  bout-en-bout qu'un `TypeFrais` personnalisé créé hors ligne sur un
  appareil arrive, après synchro croisée, sur un 2e appareil, avec son
  `EtablissementId`. Aucun code de production changé. Revue de tâche :
  approuvée sans réserve.
- **2026-09-18 (après-midi)** (`500de52`) — Tâche 1 du lot 4 (Finances) : les 7 entités
  (`TypeFrais`, `PeriodeFrais`, `ModePaiement`, `Echeancier`, `Recu`,
  `Paiement`, `SyntheseFinanciereEleve`) rejoignent
  `EntitesSynchronisables` ; 3 marquées `IEntiteHybrideEtablissement`
  (`TypeFrais`, `PeriodeFrais`, `ModePaiement`) ; 7 configurations EF
  déplacées vers `Persistence.Commun` ; migration
  `GeneraliserSynchronisationFinances` (28 `AddColumn`, 0 `UpdateData`)
  appliquée à Postgres local. Revue de tâche : approuvée sans réserve (la
  1ère tentative de revue a échoué sur une panne réseau transitoire du
  service de revue, pas un vrai verdict — re-dispatchée à l'identique).
- **2026-09-17 (après-midi)** (correctif hors plan) — Revue finale de
  branche du lot 3 : 2 constats Important corrigés — document d'état mis à
  jour (lot 3 marqué terminé, section 6sexies ajoutée) et ce journal
  rattrapé pour les 3 commits du lot 3 (`c0bc15c`, `dabe829`, `d4547e6`).
  1 constat Minor plié dans la même passe : une 4e occurrence du patron que
  la Tâche 3 dé-énumérait, restée dans `PousserChangementsHandler.cs` (11
  lignes après le fragment que la Tâche 3 avait ciblé), corrigée. 1 constat
  Minor documenté sur l'entité elle-même plutôt que corrigé en code :
  `JournalAuditNotes` synchronisable sans traitement différencié — décision
  assumée, désormais explicite dans son doc-commentaire. La revue a aussi
  détecté que le sous-agent de la Tâche 2 avait édité ce fichier
  (`COLLABORATEUR-DEMARRAGE.md`) sans que sa tâche le lui demande —
  modification non committée, annulée plutôt que conservée. Branche
  fusionnée dans `main` juste après.
- **2026-09-17 (après-midi)** (`d4547e6`) — Tâche 3 (dernière) du lot 3 :
  dé-énumération des 3 doc-commentaires du mécanisme partagé
  (`IEntiteHybrideEtablissement.cs`, `JournalisationServeurInterceptor.cs`,
  `PousserChangementsHandler.cs`) qui citaient encore nommément
  `StatutEleve`/`TypeFiliere`/`StatutEnseignant` — recommandation de la
  revue finale du lot 2. Remplacé par une formule générique, aucun
  changement de code exécutable. Revue de tâche : approuvée sans réserve.
- **2026-09-17 (matin)** (`dabe829`) — Tâche 2 du lot 3 : preuve
  bout-en-bout qu'un `BaremeNotation` personnalisé créé hors ligne sur un
  appareil arrive, après synchro croisée, sur un 2e appareil, avec son
  `EtablissementId`. Aucun code de production changé (la capacité était
  déjà construite par la Tâche 1). Revue de tâche : approuvée sans réserve.
- **2026-09-17 (matin)** (`c0bc15c`) — Tâche 1 du lot 3 (Notes &
  évaluations) : les 8 entités (`PeriodeNotation`, `CoefficientMatiere`,
  `BaremeNotation`, `TypeEvaluation`, `Evaluation`, `Note`,
  `JournalAuditNotes`, `SynthesePeriodeEleve`) rejoignent
  `EntitesSynchronisables` ; 2 marquées `IEntiteHybrideEtablissement`
  (`BaremeNotation`, `TypeEvaluation`) ; 8 configurations EF déplacées vers
  `Persistence.Commun` ; migration `GeneraliserSynchronisationNotesEvaluations`
  (32 `AddColumn`, 0 `UpdateData`) appliquée à Postgres local. Revue de
  tâche : approuvée sans réserve.
- **2026-09-17 (matin)** (`620f494`) — Tâche 2 (dernière) du lot 2 : preuve
  bout-en-bout qu'un `MotifAbsence` personnalisé créé hors ligne sur un
  appareil arrive, après synchro croisée, sur un 2e appareil — avec son
  `EtablissementId`, ce qui exerce vraiment le chemin hybride
  (`ForcerEtablissement` + `EntiteEtablissementHelper`), pas seulement le
  push/pull générique. Aucun code de production changé (la capacité était
  déjà construite par la Tâche 1). Revue de tâche : approuvée (1 constat
  Important mineur — ligne d'attribution de commit manquante — sciemment
  non corrigé, ce n'est pas un défaut de code). Revue finale de branche
  (3 commits, modèle le plus capable) : "Ready to merge: With fixes" — zéro
  constat Critical/Important sur le code, la migration ou les tests ; 2
  oublis de documentation relevés (ce document et le document d'état, tous
  deux corrigés dans la foulée). Lot 2 **terminé**, fusion dans `main` à
  suivre.
- **2026-09-17 (matin)** (`8fb0ecb`) — Tâche 1 du lot 2 (Élèves & vie
  scolaire) exécutée via sous-agent : les 15 entités (`Inscription`,
  `Tuteur`, `EleveTuteur`, `DocumentEleve`, `HistoriqueScolaire`,
  `HistoriqueStatutEleve`, `MotifAbsence`, `Presence`,
  `AutorisationSortie`, `AlerteAbsence`, `TypeIncident`,
  `IncidentDisciplinaire`, `TypeSanction`, `Sanction`, `TypeDocument`)
  rejoignent `EntitesSynchronisables` ; 4 marquées
  `IEntiteHybrideEtablissement` (`MotifAbsence`, `TypeIncident`,
  `TypeSanction`, `TypeDocument`) ; 15 configurations EF déplacées vers
  `Persistence.Commun` ; migration `GeneraliserSynchronisationElevesVieScolaire`
  (60 `AddColumn`, 0 `UpdateData`) appliquée à Postgres local. Revue de
  tâche : approuvée sans réserve.
- **2026-09-16 (soir)** (`5006ef7`) — Plan d'implémentation écrit pour le
  lot 2 (Élèves & vie scolaire, 15 entités) du sous-projet 2 : aucune
  nouvelle conception nécessaire, réutilise tel quel le mécanisme partagé
  posé par le lot 1. 2 tâches seulement (traitement mécanique + preuve
  bout-en-bout).
- **2026-09-16 23:xx** (`edc2bfc`, `1bfdc83`) — Revue finale de branche du
  lot 1 : 2 constats Important corrigés — témoin `"tuteur"` (fragile,
  `Tuteur` prévu au lot 2) remplacé par `"changementserveur"` dans
  `PousserChangementsHandlerTests`, et 2 doc-commentaires affirmant à tort
  un seed `HasData` sur les 3 entités hybrides du lot 1 corrigés
  (`edc2bfc`) ; document d'état mis à jour avec le détail des 6 lots et ce
  journal rattrapé pour les 8 commits du lot 1 (`1bfdc83`). Branche
  fusionnée dans `main` juste après (fast-forward, 8 commits
  `4145dd1`…`1bfdc83`) — le lot 1 est donc **terminé et fusionné**,
  contrairement à la note "pas encore fusionné" de l'entrée précédente
  (corrigée en section 3 ci-dessus).
- **2026-09-16 21:29–22:50** (`4145dd1`…`512729d`, 5 commits + 1 correctif) —
  Lot 1 (structure scolaire, sous-projet 2 de l'étape 6) exécuté et clôturé :
  mécanisme partagé `IEntiteHybrideEtablissement` + `EntiteEtablissementHelper`
  posé (`4145dd1`), registre généralisé aux 11 entités de structure scolaire
  (`87ce4dd`), `JournalisationServeurInterceptor` (`3e4c157`) et
  `PousserChangementsHandler` (`c090220`) mis à jour pour couvrir les deux
  familles (sous-types d'`EntiteEtablissement` et entités hybrides), preuve
  bout-en-bout sur `StatutEleve` (`512729d`). Un correctif de test trouvé en
  route (`a1dd07a`) : le witness `"classe"` d'un test pré-existant
  (`EntitesSynchronisablesTests`) était devenu faux dès que `Classe` a
  rejoint le registre — remplacé par `"changementserveur"` (jamais
  synchronisable par construction). Revue finale de branche : témoin
  `"tuteur"` du même bug class dans `PousserChangementsHandlerTests`
  remplacé de la même façon (`Tuteur` est prévue au lot 2), et 2 doc-
  commentaires corrigés (affirmaient à tort que les 3 entités hybrides de ce
  lot ont des lignes système semées via `HasData`, comme
  `Permission`/`Role` — faux, aucune ne l'est). Pas encore fusionné dans
  `main` (worktree dédié `worktree-generalisation-synchro-lot-structure-scolaire`).
  Voir section 6quater du document d'état pour le détail complet.
- **2026-09-16 21:06** (`7fc4f70`) — Plan d'implémentation écrit pour le
  sous-projet 2 de l'étape 6 (5 tâches TDD). Prochaine étape : exécution
  via sous-agents.
- **2026-09-16 20:58** (`c7132fb`) — Spec écrite pour le sous-projet 2 de
  l'étape 6 : mécanisme partagé (`IEntiteHybrideEtablissement` +
  `EntiteEtablissementHelper`, pour les entités "système/établissement"
  type `StatutEleve`/`TypeFiliere`) + détail du lot 1 (structure scolaire,
  11 entités). Pas encore de code — le plan d'implémentation suit.
- **2026-09-16 20:52** (`2ce47a6`) — `COLLABORATEUR-DEMARRAGE.md` précisé :
  répartition exacte des zones de travail (5 dossiers pour moi, aucun
  recoupement avec `Services`/`ViewModels`) + liste concrète d'écrans
  disponibles + ce journal des commits.
- **2026-09-16 20:17** (`18f5dc6`) — Document d'état mis à jour : sous-projet 1
  de l'étape 6 (journalisation) marqué terminé.
- **2026-09-16 17:59–19:50** (`59a8132`…`d7b2c93`, 4 commits) — Sous-projet 1
  de l'étape 6 : `JournalisationServeurInterceptor` (journalise
  automatiquement les écritures serveur), test anti-doublon, correctif d'un
  bug réel découvert en route dans l'Outbox client (ré-enfilait les entités
  reçues par pull), preuve bout-en-bout qu'un utilisateur amorcé côté
  serveur devient synchronisable. Fusionné dans `main`.
- **2026-09-16 17:07–17:34** — Spec + plan du sous-projet 1 écrits.
- **2026-09-16 16:09–17:26** — Créé et étoffé `COLLABORATEUR-DEMARRAGE.md`
  (ce fichier).
- **2026-09-16 15:56** (`75f32ac`) — Document d'état mis à jour : étape 5
  (auth locale) marquée terminée.
- **2026-09-15 20:48–2026-09-16 14:55** (13 commits + 1 correctif final) —
  Étape 5 complète : registre générique de synchronisation étendu à
  `Utilisateur`/`Role`/`Permission`/`UtilisateurRole`/`RolePermission`,
  `ServiceAuthLocale` (authentification hors-ligne), rebranchement de
  `ConnexionViewModel`. Revue finale de branche : 3 régressions critiques
  trouvées et corrigées (401 sur les écrans HTTP, connexion impossible en
  pratique, cloisonnement multi-établissement cassé) — voir section 6bis du
  document d'état pour le détail. `ServiceAuthLocale` n'est **pas** branché
  par défaut (voir section 3 ci-dessus). Fusionné dans `main`.
- **2026-09-15 15:34–19:15** (10 commits) — Étapes 1 à 4 de la
  synchronisation offline-first : colonnes de synchro sur `EntiteBase`,
  `GenieSoft.Client.Data` (base locale SQLite), endpoints
  `/api/sync/push`/`pull`, moteur de synchronisation + Outbox, preuve
  bout-en-bout réussie sur `Eleve` (2 appareils simulés).
- **Avant le 2026-09-15** — "Interface-seam" (13 services HTTP + 16
  ViewModels re-câblés sur des interfaces) et absorption du frontend
  ("Phase I", 8 écrans branchés sur l'Api réelle) — voir sections 2 et 5 du
  document d'état pour le détail complet.
