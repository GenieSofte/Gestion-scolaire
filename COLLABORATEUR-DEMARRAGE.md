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

Je (Sidikou) suis en train de travailler sur **l'étape 6 de la feuille de
route de synchronisation offline-first** : généraliser le mécanisme de
synchro (aujourd'hui limité à 6 entités) à toutes les entités restantes,
brancher les ViewModels sur des repositories locaux, et journaliser les
écritures serveur. Ça touche principalement :

- `src/GenieSoft.Domain/Common/` (`EntitesSynchronisables`, `FusionChampsHelper`)
- `src/GenieSoft.Persistence.Commun/`
- `src/GenieSoft.Infrastructure/Persistence/` (`GenieSoftDbContext.cs`, les migrations)
- `src/GenieSoft.Application/Synchronisation/`
- `src/GenieSoft.Client/GenieSoft.Client.Data/`
- `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceAuthLocale.cs`

**Évite ces zones pour l'instant**, ou préviens-moi avant d'y toucher — le
risque de conflit de fusion et de travail en double y est le plus élevé.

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
