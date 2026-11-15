# TECH_SPEC.md

> Document fixe. Rempli le 2026-11-04 à partir du code (`*.csproj`, `Directory.Packages.props`, `Program.cs`, `Controllers/`, `Domain/Entities/`).
> Détail historique de chaque choix : `RAPPORT.md` (sections numérotées) et `PLAN/ARCHITECTURE_TECHNIQUE.md`.

## Stack technique
- **Front-end (poste)** : Avalonia 12.1.6 (XAML, thème Fluent), MVVM avec CommunityToolkit.Mvvm 8.4.2, injection de dépendances `Microsoft.Extensions.DependencyInjection`. Cible principale : Windows desktop (`GenieSoft.Client.Desktop`). Projets Android, iOS et Browser présents, non livrés.
- **Back-end (serveur)** : ASP.NET Core sur **.NET 10** (`GenieSoft.Api`), MediatR 12.5.0 (commandes et requêtes ; figé en 12.x, licence payante dès la v13), FluentValidation 11.12.0, Swagger (Swashbuckle 10.2.3).
- **Dashboard de contrôle** (éditeur) : ASP.NET Core Razor Pages (`dashboard-controle/DashboardControle.Web`), double authentification TOTP.
- **Base de données** : PostgreSQL (serveur, via Npgsql 10.0.3) ; **SQLite chiffré par SQLCipher** sur chaque poste (`SQLitePCLRaw.bundle_e_sqlcipher` 2.1.11).
- **ORM / outils de build** : Entity Framework Core 10.0.15 (Npgsql 10.0.3) (Postgres et SQLite, configurations partagées dans `GenieSoft.Persistence.Commun`), `dotnet` CLI, solutions `.slnx`, gestion centralisée des versions (`Directory.Packages.props`). Documents : DocumentFormat.OpenXml 3.5.1 (Word), génération PDF interne, QRCoder 1.8.1 (QR des cartes).
- **Hébergement** : Render (images Docker `aspnet:10.0` pour l'Api et le dashboard, Postgres managé). Installateur Windows Inno Setup 6 (`installeur/`).

## Justification des choix
- **.NET partout** : un seul langage (C#) pour le Domaine, partagé tel quel entre le poste et le serveur ; mêmes règles de calcul des deux côtés (exemple : `MoteurBulletin`).
- **Avalonia** : interface native multiplateforme en XAML, qui marche hors ligne, sans navigateur.
- **SQLite + SQLCipher sur le poste** : base locale complète pour travailler sans internet, chiffrée au repos (données d'enfants).
- **PostgreSQL sur le serveur** : base de référence multi-écoles, contraintes fortes, transactions.
- **MediatR + FluentValidation** : un handler par cas d'usage, validation à l'entrée, contrôleurs minces.
- **Render** : hébergement simple sans administration de serveur, adapté à une petite équipe.

## Architecture générale
Monolithe serveur en couches (Clean Architecture) + client lourd hors ligne d'abord, reliés par une API **REST** et un protocole de **synchronisation** push/pull.

```
 Poste (Windows)                                   Serveur (Render)
┌──────────────────────────────┐                 ┌──────────────────────────────┐
│ Views (XAML)                 │                 │ GenieSoft.Api (contrôleurs)  │
│ ViewModels (MVVM)            │   HTTPS + JWT   │ GenieSoft.Application         │
│ Services *Local              │ ──────────────► │  (MediatR, validateurs)      │
│ GenieSoft.Client.Data        │  api/sync/push  │ GenieSoft.Domain (règles)    │
│  (SQLite chiffré, outbox,    │  api/sync/pull  │ GenieSoft.Infrastructure     │
│   MoteurSynchronisation)     │ ◄────────────── │  (EF Core, Postgres, JWT)    │
└──────────────────────────────┘                 └──────────────────────────────┘
        partagés : GenieSoft.Domain, GenieSoft.Contracts, GenieSoft.Persistence.Commun
                                                  ┌──────────────────────────────┐
                                                  │ Dashboard de contrôle (Razor) │
                                                  │ lecture seule Postgres + Api  │
                                                  └──────────────────────────────┘
```

- **Écriture** : le poste écrit d'abord dans sa base locale ; chaque changement va dans une file d'attente (`changement_sortant`, avec son auteur), envoyée par lots de 500 sur `POST api/sync/push`.
- **Serveur seul juge** : au push, il revérifie les droits par table et par opération (`DroitsPoussee`), l'école, le périmètre enseignant, les règles métier, et journalise chaque écriture dans `ChangementServeur`.
- **Lecture** : `GET api/sync/pull?curseur=N` renvoie les changements depuis le curseur, filtrés par permission, par champ et par périmètre enseignant.
- **Fusion** : par champ, selon l'horodatage de chaque champ (horodatages futurs ramenés à l'heure du serveur) ; les conflits sont journalisés (`JournalConflit`), les rejets définitifs vont en quarantaine sur le poste.

## Modèle de données
80 entités dans `src/GenieSoft.Domain/Entities/`, toutes dérivées de `EntiteBase` (Id, dates, archivage doux `EstSupprime`, horodatages par champ). Principales familles :
- **Établissement** : `Etablissement` (rattaché à un `Pays`), cycles et types d'enseignement actifs, `Appareil` (licence d'un poste), codes de rattachement.
- **Comptes et droits** : `Utilisateur` → `UtilisateurRole` → `Role` → `RolePermission` → `Permission` ; `CodeSecours`, `AcceptationConditions`.
- **Structure scolaire** : `AnneeScolaire` → `PeriodeNotation` ; `NiveauClasse` → `Classe` ; `Matiere` + `CoefficientMatiere` (par niveau) ; `Filiere`.
- **Élèves** : `Eleve` → `Inscription` (classe × année) ; `Tuteur` via `EleveTuteur` ; `StatutEleve`, `HistoriqueStatutEleve`, `DocumentEleve`, `PhotoEleve`, `CarteScolaire`.
- **Enseignants** : `Enseignant` (lié à un `Utilisateur`), `AffectationEnseignant` (classe × matière × année), `EnseignantMatiere`, `RemunerationEnseignant`.
- **Notes et bulletins** : `TypeEvaluation` (avec catégorie) → `Evaluation` (classe, matière, période ; Brouillon → Soumise → Validée) → `Note` ; `JournalAuditNotes` ; `GabaritBulletin` (modèle) ; `Bulletin` → `LigneBulletin`, `SyntheseBulletin`, `SynthesePeriodeEleve`, `AppreciationMatiere`, `DecisionConseilClasse`.
- **Vie scolaire** : `Presence` → `HistoriquePresence` ; `MotifAbsence`, `AlerteAbsence`, `AutorisationSortie`, `IncidentDisciplinaire`, `Sanction`, `CreneauEdt` (emploi du temps), `Stage`, `SessionExamen` → `CandidatExamen`.
- **Finances** : `TypeFrais`, `PeriodeFrais`, `GrilleTarifaire` → `Echeancier` (par élève) → `Paiement` → `Recu` ; `SyntheseFinanciereEleve` ; `CategorieDepense` → `Depense` (dont les salaires).
- **Traçabilité et synchro** : `JournalAudit`, `ChangementServeur`, `JournalConflit`, `JournalSynchronisation`, `DocumentGenere`, `VisuelOfficiel` (signature et cachet).

## API et conventions
- **Routes** : `api/<ressource-au-pluriel>` en kebab-case français (`api/eleves`, `api/periodes-notation`). `GET` liste, `POST` création, `PUT {id:guid}` modification, `POST {id}/<action>` pour une action métier (`changer-statut`, `soumettre`, `valider`). Synchronisation : `api/sync/push`, `api/sync/pull`. Accès du dashboard : en-tête `X-Cle-Dashboard-Etablissements` (une clé par capacité).
- **Format des réponses** : JSON (DTO de `GenieSoft.Contracts`). Erreur : `{ "erreur": "<message en français, sans détail technique>" }`, produite par `GestionnaireExceptionsGlobalMiddleware`. Synchro : un résultat par changement (`Applique`, `Conflit`, `Rejete` + motif).
- **Codes HTTP utilisés** : 200, 201, 204 ; 400 (validation, règle métier) ; 401 (identifiants, jeton absent ou révoqué) ; 403 (compte désactivé, école suspendue, mot de passe temporaire expiré, droit manquant) ; 404 (introuvable, ou appartient à une autre école) ; 409 (doublon) ; 423 (compte verrouillé) ; 429 (limite de débit) ; 500 (erreur interne, détail dans les journaux seulement).

## Authentification et sécurité
- **Connexion** : identifiant + mot de passe (PBKDF2 Identity, 210 000 itérations), jeton **JWT HS256** de 8 h, tolérance d'horloge 30 s. Le jeton porte les permissions et un **tampon de sécurité** : changer de mot de passe, de rôle, ou suspendre l'école le révoque immédiatement.
- **Protection** : verrouillage après 5 échecs (compteur atomique, remis à zéro à l'expiration), même temps de réponse pour un compte inconnu ou verrouillé, limites de débit (connexion, amorçage, dashboard, synchro 600/min par compte), Api fermée par défaut (toute route exige un compte, sauf `[AllowAnonymous]` listées et testées).
- **Autorisations** : vérifiées dans la logique métier et au push (`DroitsPoussee`), pas seulement dans l'interface. Rôle Enseignant limité à son périmètre (classes et matières affectées).
- **Poste** : base SQLCipher, clé protégée par DPAPI sous Windows ; session « Rester connecté » 12 h ; verrouillage après 15 min d'inactivité ; connexion hors ligne jusqu'à 14 jours sans confirmation de licence.
- **Mots de passe** : 12 à 128 caractères, refus des mots de passe évidents ; mot de passe temporaire (72 h) à changer à la première connexion ; 10 codes de secours par administrateur ; récupération assistée par le support.
- **Dashboard** : mot de passe + code TOTP, verrou global, adresse réelle lue derrière les relais de Render.
- **Démarrage** : refus de démarrer hors développement si une clé de développement est configurée. HSTS, conteneurs non root.
- Audit complet et suivi des corrections : `AUDIT.md`.

## Dépendances externes
- **Render** : hébergement de l'Api, du dashboard et de Postgres.
- **GitHub** : dépôt privé `GenieSofte/Gestion-scolaire`.
- **Application d'authentification (TOTP)** : pour la double authentification du dashboard.
- Aucune autre API tierce à l'exécution (pas de paiement en ligne, pas d'envoi d'e-mails ni de SMS).

## Environnements
- **Dev** : Postgres dans Docker (`geniesoft-postgres-dev`, `127.0.0.1:5433`), Api locale (`http://localhost:5139`), poste en Debug. Clés de développement dans `appsettings.Development.json` (refusées ailleurs).
- **Test** : xUnit ; Testcontainers démarre un Postgres jetable pour les tests d'intégration.
- **Prod** : Render. Variables d'environnement de l'Api (noms seulement, jamais de valeur dans le dépôt) :
  - `ConnectionStrings__PostgreSql`
  - `Jwt__CleSecrete` (≥ 32 caractères), `Jwt__Emetteur`, `Jwt__Audience`, `Jwt__DureeValiditeHeures`
  - `Amorcage__CleSecrete`, `DashboardAppareils__CleSecrete`
  - `DashboardEtablissements__CleSecrete` (repli), `DashboardEtablissements__CleSuspension`, `DashboardEtablissements__CleReferentielPays`, `DashboardEtablissements__CleRecuperation`
  - `Relais__Nombre` (nombre de relais devant l'Api)
  - `LimitationDebit__*` (facultatif)
- Variables du dashboard : connexion de lecture Postgres (rôle `dashboard_lecture`), `ApiAmorcage__*`, `ApiDashboardAppareils__*`, `ApiDashboardEtablissements__UrlBase` et les mêmes clés par capacité, `CompteAdmin__*` (compte opérateur et secret TOTP), `Relais__Nombre`.
- **Poste** : `client.settings.json` à côté de l'exécutable (`ApiBaseUrl`, `EtablissementId`).
