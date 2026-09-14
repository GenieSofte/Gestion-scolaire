# Clean Architecture — structure complète, GenieSoft.*

**Note de lecture** : les éléments marqués **[DÉCIDÉ]** viennent directement des sources (`ARCHITECTURE_TECHNIQUE.md`, Partie G du docx) — ne pas les remettre en cause. Les éléments marqués **[PROPOSITION]** sont une structure de dossiers/conventions concrète que je recommande pour appliquer ces décisions — cohérente avec elles, mais pas encore validée avec l'utilisateur : à confirmer avant scaffolding réel (voir §11).

---

## 1. La règle de dépendance

**[DÉCIDÉ]** Les dépendances ne pointent que vers l'intérieur. `Domain` ne dépend de rien. Tout le reste dépend de `Domain`, et `Api`/`Client`/`Tests` dépendent de `Application` — jamais l'inverse, jamais de dépendance latérale entre `Api` et `Client`.

```
                    ┌────────────────────┐
                    │   GenieSoft.Domain  │   zéro dépendance
                    └─────────▲──────────┘
                              │
                    ┌─────────┴──────────┐
                    │ GenieSoft.Application│  dépend de Domain uniquement
                    │  (interfaces ici :   │  (IEleveRepository, IPaiementRepository...)
                    │   pas d'implémentation)│
                    └───▲───────▲───────▲──┘
                        │       │       │
        ┌───────────────┘       │       └───────────────┐
        │                       │                        │
┌───────┴────────┐   ┌──────────┴─────────┐   ┌──────────┴─────────┐
│ Infrastructure  │   │  GenieSoft.Api      │   │  GenieSoft.Client   │
│ (implémente les │   │  (ASP.NET Core,     │   │  (Avalonia, appelle │
│  interfaces —   │   │   appelle           │   │   Application       │
│  EF Core PG+SQLite)│  Application)        │   │   DIRECTEMENT —     │
└─────────────────┘   └─────────────────────┘   │   voir §7 ⚠️)       │
                                                  └─────────────────────┘
        ▲
        │ référencée par Client ET Api
        └──────────────────────────────────────────────────────────────

GenieSoft.Application.Tests → référence uniquement Application (+ Domain transitivement)
```

**Pourquoi l'Api appelle Application et pas seulement Domain [DÉCIDÉ]** : pour que la logique métier (cascade de coefficient, verrouillage post-validation, résolution de conflit) vive **une seule fois**, réutilisée par le Client hors-ligne (SQLite) et le serveur (PostgreSQL) sans duplication ni divergence.

---

## 2. Vue d'ensemble des projets

**[DÉCIDÉ]**

| Projet | Rôle | Dépend de |
|---|---|---|
| `GenieSoft.Domain` | Entités + règles métier pures | *(rien)* |
| `GenieSoft.Application` | Un cas d'usage par UC (MediatR), interfaces de dépôt | `Domain` |
| `GenieSoft.Infrastructure` | Implémentations EF Core — PostgreSQL **et** SQLite dans le même projet | `Application`, `Domain` |
| `GenieSoft.Api` | ASP.NET Core Web API | `Application`, `Infrastructure` (composition racine) |
| `GenieSoft.Client` | Avalonia UI, ViewModels | `Application`, `Infrastructure` (composition racine — voir §7) |
| `GenieSoft.Application.Tests` | Tests unitaires des règles métier | `Application` |

**[PROPOSITION]** Deux projets supplémentaires, cohérents avec cette structure sans la modifier :
- `GenieSoft.Contracts` — DTOs/contrats partagés entre `Api` et `Client` pour le protocole de synchronisation (évite que `Client` référence `Api` ou vice-versa).
- `GenieSoft.Infrastructure.Tests` — tests d'intégration EF Core (contre SQLite en mémoire, plus rapides que PostgreSQL réel).

---

## 3. `GenieSoft.Domain`

**[DÉCIDÉ]** Entités + règles métier pures, mêmes classes C# utilisées par EF Core côté PostgreSQL et SQLite.

**[PROPOSITION] Structure de dossiers**, organisée selon les **9 groupes déjà établis** dans le schéma (`ARCHITECTURE_TECHNIQUE.md` §4.2 — 59 tables) :

```
GenieSoft.Domain/
├── Common/
│   ├── AuditableEntity.cs        // date_creation, date_modification — base abstraite
│   ├── ISynchronizable.cs        // appareil_id, version — interface, pas toutes les entités
│   ├── IMultiTenant.cs           // etablissement_id — interface, presque toutes les entités
│   └── Exceptions/
│       ├── InvalidStateTransitionException.cs   // violations des 13 cycles de vie (F.4)
│       ├── PermissionDeniedException.cs
│       └── BusinessRuleViolationException.cs
├── Enums/                         // les 16 enums de workflow (F.2/E.1) — statut_evaluation,
│                                  // statut_presence, statut_paiement_eleve, etc. — RIEN d'autre
│                                  // ici : une liste métier personnalisable (StatutEleve,
│                                  // TypeIncident...) est une ENTITÉ de référence, pas un enum
├── Referentiel/                   // Groupe 1+2 du schéma : Pays, Cycle, EtablissementCycle,
│   │                              // Filiere, CreneauEDT, Etablissement, NiveauClasse, Matiere,
│   │                              // StatutEnseignant, Enseignant, Classe, AffectationEnseignant
│   ├── Etablissement.cs
│   ├── Classe.cs
│   └── ...
├── Notation/                      // Groupe 3 : AnneeScolaire, PeriodeNotation, CoefficientMatiere,
│   │                              // BaremeNotation, TypeEvaluation, Evaluation, Note,
│   │                              // JournalAuditNotes
│   ├── Evaluation.cs              // porte les méthodes Soumettre()/Valider() — cycle F.4
│   └── Note.cs
├── VieScolaire/                   // Groupe 4 : MotifAbsence, Presence, AutorisationSortie,
│   │                              // AlerteAbsence, TypeIncident, IncidentDisciplinaire,
│   │                              // TypeSanction, Sanction, SynthesePeriodeEleve
│   └── Sanction.cs                // Proposer()/Valider()/Annuler(motif) — cycle F.4
├── Finances/                      // Groupe 5 : TypeFrais, PeriodeFrais, Echeancier, ModePaiement,
│   │                              // Recu, Paiement, SyntheseFinanciereEleve
│   ├── Recu.cs                    // Annuler(motif) — irréversible, jamais réactivé (F.4)
│   └── Paiement.cs                // pas de méthode Fusionner() — toujours un ajout (règle sync)
├── Eleves/                        // Groupe 6 : StatutEleve, Eleve, Tuteur, EleveTuteur,
│   │                              // TypeDocument, DocumentEleve, HistoriqueScolaire,
│   │                              // HistoriqueStatutEleve, Inscription
│   └── Eleve.cs                   // Archiver()/Transferer()/Deplacer() — cycle F.4
├── Securite/                      // Groupe 7 : Utilisateur, Role, Permission, UtilisateurRole,
│   │                              // RolePermission, JournalAudit
│   ├── Utilisateur.cs             // RolesEffectifs => union des permissions (F.3)
│   └── Role.cs
├── Synchronisation/                // Groupe 8 : Appareil, JournalSynchronisation, JournalConflit
└── Documents/                      // Groupe 9 : DocumentGenere, GabaritBulletin, Bulletin,
                                    // LigneBulletin, SyntheseBulletin
```

**Les 13 cycles de vie (F.4) vivent ici, comme méthodes des entités concernées** — pas dans `Application`. Une transition invalide lève `InvalidStateTransitionException` plutôt qu'un `bool` silencieux :

```csharp
// GenieSoft.Domain/Notation/Evaluation.cs
public sealed class Evaluation : AuditableEntity, IMultiTenant
{
    public StatutEvaluation Statut { get; private set; } = StatutEvaluation.Brouillon;

    public void Soumettre()
    {
        if (Statut != StatutEvaluation.Brouillon)
            throw new InvalidStateTransitionException(nameof(Evaluation), Statut, StatutEvaluation.Soumise);
        Statut = StatutEvaluation.Soumise;
    }

    public void Valider(Guid validateurId)
    {
        if (Statut != StatutEvaluation.Soumise)
            throw new InvalidStateTransitionException(nameof(Evaluation), Statut, StatutEvaluation.Validee);
        Statut = StatutEvaluation.Validee;
        ValideParId = validateurId;
        // irréversible — toute correction passe par JournalAuditNotes (Partie 7)
    }
}
```

Cette approche **satisfait la recommandation « machine à états explicite » (G.9) sans classe séparée** : les transitions autorisées sont centralisées dans l'entité elle-même, jamais vérifiées par un `if (statut == ...)` dispersé dans `Application`/`Api`/`Client`.

---

## 4. `GenieSoft.Application`

**[DÉCIDÉ]** Un cas d'usage par UC (MediatR), interfaces de dépôt (`IEleveRepository`...).

**[PROPOSITION] Organisation par fonctionnalité** (« vertical slice », pas par type technique) — un dossier par domaine, cohérent avec les 25 UC déjà rédigées :

```
GenieSoft.Application/
├── Common/
│   ├── Interfaces/
│   │   ├── IApplicationDbContext.cs      // abstraction du DbContext, implémentée par Infrastructure
│   │   ├── ICurrentUserService.cs        // utilisateur+établissement+rôles courants (RBAC, F.2/F.3)
│   │   ├── IDateTimeProvider.cs          // testabilité — jamais DateTime.Now en dur
│   │   └── ISyncMetadataProvider.cs      // appareil_id/version courants (hors-ligne)
│   ├── Behaviours/                       // pipeline MediatR — s'applique à TOUTES les commandes/requêtes
│   │   ├── ValidationBehaviour.cs        // exécute les validators avant le Handler
│   │   ├── AuthorizationBehaviour.cs     // vérifie la permission (F.2) avant le Handler
│   │   ├── LoggingBehaviour.cs
│   │   └── UnhandledExceptionBehaviour.cs
│   ├── Mappings/                         // profils de mapping Entité ↔ DTO
│   └── Exceptions/
│       ├── ValidationException.cs
│       └── ForbiddenAccessException.cs
├── Eleves/
│   ├── Commands/
│   │   ├── InscrireEleve/                // UC-001
│   │   │   ├── InscrireEleveCommand.cs
│   │   │   ├── InscrireEleveCommandHandler.cs
│   │   │   └── InscrireEleveCommandValidator.cs
│   │   └── TransfererEleve/              // UC-007
│   ├── Queries/
│   │   ├── GetFicheEleve/
│   │   └── GetListeEleves/
│   └── EleveDto.cs
├── Notes/
│   ├── Commands/
│   │   ├── SaisirNote/                   // UC-002
│   │   ├── ValiderEvaluation/            // UC-002
│   │   └── GenererBulletin/              // UC-003
│   └── Queries/
├── Presences/                            // UC-004
├── Finances/                             // UC-005 EnregistrerPaiementPartiel/
├── Stages/                                // UC-006
├── CartesScolaires/                       // UC-008
├── Identite/                              // UC-009 SeConnecter, UC-010 ReinitialiserMotDePasse
├── Utilisateurs/                          // UC-011 CreerCompteEtAttribuerRoles
├── Etablissements/                        // UC-012, UC-013, UC-014, UC-017
├── ReferentielPedagogique/                // UC-018 Classes, UC-019 Filières, UC-020 Matières,
│                                          // UC-021 Enseignants
├── Portail/                               // UC-022 ConsulterDossierEnfant
├── Examens/                                // UC-023
├── Notifications/                          // UC-024
├── Statistiques/                           // UC-025
└── Securite/                                // UC-015 RevoquerAppareil, UC-016 ConsulterJournalAudit
```

**[PROPOSITION]** Chaque `Command`/`Query` suit le même triplet : `{Nom}Command.cs` (données d'entrée), `{Nom}CommandHandler.cs` (logique — appelle `Domain` + les interfaces de dépôt), `{Nom}CommandValidator.cs` (FluentValidation — recommandé pour s'intégrer nativement au pipeline MediatR, pas encore une décision actée dans les sources). Une **commande** modifie l'état (UC-002, UC-005) ; une **requête** ne fait que lire (UC-025, listes) — CQRS léger **[DÉCIDÉ]**, sans event sourcing complet.

**Domain Events [DÉCIDÉ, G.9]** : une entité `Domain` lève un événement (`NoteValideeEvent`, `PaiementEnregistreEvent`) ; un handler dans `Application/Notifications` s'y abonne pour déclencher UC-024 — la logique de validation de note ne connaît jamais le système de notification.

---

## 5. `GenieSoft.Infrastructure`

**[DÉCIDÉ]** Implémentations EF Core — PostgreSQL (serveur, Npgsql) **et** SQLite (client) dans le même projet, pas deux séparés. ASP.NET Core Identity pour l'authentification/cumul de rôles (F.3), politiques d'autorisation personnalisées par-dessus pour la matrice fine (F.2).

**[PROPOSITION] Structure :**

```
GenieSoft.Infrastructure/
├── Persistence/
│   ├── ApplicationDbContext.cs           // implémente IApplicationDbContext — un seul DbContext,
│   │                                     // le fournisseur (Npgsql/SQLite) se choisit à l'enregistrement DI
│   ├── Configurations/                   // une classe IEntityTypeConfiguration<T> par entité (59)
│   │   ├── EleveConfiguration.cs         // index composites déjà spécifiés dans le schéma
│   │   └── ...
│   ├── Migrations/                       // séparées PostgreSQL vs SQLite (providers différents)
│   │   ├── PostgreSql/
│   │   └── Sqlite/
│   ├── Repositories/                     // une implémentation par IXxxRepository d'Application
│   └── Interceptors/
│       └── AuditableEntitySaveChangesInterceptor.cs   // date_creation/date_modification automatiques
├── Identity/
│   ├── ApplicationUser.cs                // pont entre ASP.NET Core Identity et Utilisateur (Domain)
│   └── PermissionAuthorizationHandler.cs // vérifie RolePermission (F.2) par ressource/action
├── Synchronisation/
│   ├── OutboxMessage.cs + OutboxProcessor.cs      // Outbox Pattern [DÉCIDÉ]
│   ├── SyncBatchProcessor.cs                      // Push puis Pull, par lots, idempotent [DÉCIDÉ]
│   ├── IdempotencyKeyStore.cs                     // clé d'idempotence par lot [DÉCIDÉ]
│   └── ConflictResolver.cs                        // verrouillage post-validation, paiement=ajout jamais fusion
└── ExternalServices/
    ├── Sms/ (stub — hors V1)
    └── MobileMoney/ (stub — étude technique avant V2, D.2)
```

---

## 6. `GenieSoft.Api`

**[DÉCIDÉ]** ASP.NET Core Web API, REST/HTTP/JSON. Rate limiting, secrets via Azure Key Vault, versionnage explicite (un appareil peut ne pas synchroniser pendant des semaines), pagination systématique.

**[PROPOSITION] Structure — endpoints organisés par domaine (miroir d'`Application`), pas par verbe HTTP isolé :**

```
GenieSoft.Api/
├── Endpoints/                     // Minimal APIs groupées, ou Controllers — choix ouvert,
│   │                              // les deux sont compatibles avec MediatR ; Minimal API
│   │                              // recommandé pour un projet neuf en .NET 8+ (moins de
│   │                              // cérémonie, cohérent avec la mise en garde G.8 sur la
│   │                              // cérémonie excessive pour une équipe de 2 développeurs)
│   ├── ElevesEndpoints.cs
│   ├── NotesEndpoints.cs
│   ├── FinancesEndpoints.cs
│   └── SyncEndpoints.cs           // points d'entrée dédiés du protocole de synchronisation (G.6)
├── Middleware/
│   ├── ExceptionHandlingMiddleware.cs    // traduit ValidationException/ForbiddenAccessException
│   │                                     // en réponses HTTP propres, jamais une stack trace brute
│   ├── RateLimitingMiddleware.cs          // [DÉCIDÉ] complète le verrouillage de compte (UC-009)
│   └── ApiVersioningMiddleware.cs         // [DÉCIDÉ]
├── Filters/
│   └── AuthorizeByPermissionAttribute.cs  // décoratif par endpoint, s'appuie sur RolePermission
└── Program.cs                             // composition racine : DI de Application+Infrastructure,
                                            // Identity, versioning, rate limiting, Key Vault
```

---

## 7. `GenieSoft.Client` (Avalonia)

**[DÉCIDÉ, nuance essentielle]** Le Client **appelle `Application` directement**, pas via `Api`. Ce n'est PAS un client HTTP classique consommant une API distante pour ses opérations courantes : c'est une **application autonome hors-ligne d'abord**, avec sa propre base SQLite locale, qui exécute la **même logique métier** que le serveur (même `Application`, même `Domain`) contre une implémentation `Infrastructure` locale (SQLite au lieu de PostgreSQL). L'`Api` n'intervient que pour le **protocole de synchronisation** (push/pull par lots) entre l'appareil et le serveur central — jamais pour une lecture/écriture individuelle du quotidien.

```
                    Utilisation normale (hors-ligne ou en ligne, sans différence de code) :
   GenieSoft.Client → GenieSoft.Application → GenieSoft.Infrastructure (SQLite local)

                    Synchronisation uniquement (quand une connexion existe) :
   GenieSoft.Client → SyncClientService → HTTP/JSON → GenieSoft.Api → GenieSoft.Application
                                                                     → GenieSoft.Infrastructure (PostgreSQL)
```

**[PROPOSITION] Structure — Views/ViewModels organisés selon les 37 écrans du prototype déjà catégorisés (`ARCHITECTURE_TECHNIQUE.md` §7/`code-frontend.md` §12) :**

```
GenieSoft.Client/
├── App.axaml / App.axaml.cs               // composition racine côté client (DI Application+Infrastructure SQLite)
├── Views/
│   ├── Shell/                              // coquille administrative (sidebar, palette de commandes)
│   │   └── PortailShell/                   // coquille dédiée minimale — voir code-frontend.md §11
│   ├── Authentification/                   // Connexion, MotDePasseOublie, PremiereConnexion
│   ├── TableauxDeBord/
│   ├── ReferentielPedagogique/             // Classes, Matières, Enseignants (+Fiche/+Nouveau chacun)
│   ├── ElevesTuteurs/                      // Élèves, CarteScolaire, Certificat
│   ├── Suivi/                              // Présences, Notes, Bulletin, Examens
│   ├── Financiere/                         // Finances, Reçu
│   ├── Administration/                     // Utilisateurs, Documents, Statistiques
│   ├── Securite/                           // JournalAudit
│   ├── Parametres/
│   └── Portail/                            // PortailParent, PortailEleve
├── ViewModels/                             // un ViewModel par vue, même arborescence que Views/
├── Services/
│   ├── NavigationService.cs
│   ├── SyncClientService.cs                // seul point qui parle HTTP à GenieSoft.Api
│   ├── ThemeService.cs                     // bascule clair/sombre — ResourceDictionary (code-frontend.md §3)
│   └── SessionService.cs                   // utilisateur courant, rôles effectifs (F.3)
├── Behaviors/                              // Avalonia Behaviors — équivalent des interactions app.js
├── Converters/                             // ex. StatutToBadgeBrushConverter (16 enums → couleur)
└── Resources/
    ├── Theme.Light.axaml / Theme.Dark.axaml
    ├── Typography.axaml
    └── Controls/                           // ControlTemplates personnalisés (code-frontend.md §5)
```

---

## 8. `GenieSoft.Application.Tests`

**[DÉCIDÉ]** Tests unitaires des règles métier — les 25 UC sont déjà rédigées avec des critères d'acceptation testables (Partie C.9), directement réutilisables comme cas de test.

**[PROPOSITION] Un dossier miroir d'`Application`, un fichier de test par Handler :**

```
GenieSoft.Application.Tests/
├── Eleves/
│   └── InscrireEleveCommandHandlerTests.cs   // un test par critère d'acceptation de l'UC-001
├── Notes/
│   └── ValiderEvaluationCommandHandlerTests.cs  // ex. « une note manquante n'est jamais un 0 »
├── Finances/
│   └── EnregistrerPaiementCommandHandlerTests.cs // ex. « un trop-perçu est crédité, jamais remboursé auto »
└── Common/
    └── TestDbContextFactory.cs                // SQLite en mémoire pour isoler chaque test
```

---

## 9. Traçabilité bout-en-bout — un exemple complet (UC-005, paiement partiel)

Pour vérifier que la structure ci-dessus tient bout en bout sur un cas réel :

| Couche | Élément |
|---|---|
| Écran prototype | `finances.html` (modal « Enregistrer un paiement ») |
| `Client` | `Views/Financiere/FinancesView.axaml` + `FinancesViewModel.cs` |
| `Application` | `Finances/Commands/EnregistrerPaiement/EnregistrerPaiementCommand.cs` |
| `Domain` | `Finances/Paiement.cs` (création), `Finances/Echeancier.cs` (recalcul auto du solde — cycle F.4, entièrement automatique) |
| `Infrastructure` | `Persistence/Configurations/PaiementConfiguration.cs`, `Repositories/PaiementRepository.cs` |
| Règle de synchronisation | `ConflictResolver.cs` — un paiement est **toujours un ajout**, jamais fusionné, même en cas de reprise après hors-ligne |
| `Api` | `Endpoints/FinancesEndpoints.cs` (utilisé par le serveur ; le Client, lui, exécute la Command en local — voir §7) |

---

## 10. Conventions de nommage

**[PROPOSITION]**
- Classes/méthodes publiques : `PascalCase` ; champs privés : `_camelCase`.
- Un dossier `Application` = une fonctionnalité métier (« vertical slice »), jamais un dossier par type technique (`Commands/`, `Queries/`, `Handlers/` à plat) — cohérent avec « un cas d'usage par UC ».
- Une Command/Query = un verbe à l'infinitif + l'entité (`InscrireEleve`, `ValiderEvaluation`), jamais un CRUD générique (`CreateEleve`/`UpdateEleve` uniquement quand il n'y a réellement aucune règle métier — cohérent avec la nuance G.8 « CRUD direct sur les domaines administratifs simples »).
- Une entité `Domain` expose des méthodes métier nommées comme les transitions F.4 (`Soumettre()`, `Valider()`, `Annuler(motif)`), jamais un setter public nu sur son statut.

---

## 11. Ce qui reste à décider avec l'utilisateur avant de scaffolder

Tout ce document au-delà des lignes **[DÉCIDÉ]** est une proposition cohérente, pas encore validée :
1. FluentValidation vs `DataAnnotations` pour les validators d'`Application`.
2. AutoMapper vs mapping manuel (`Common/Mappings`).
3. Minimal APIs vs Controllers pour `GenieSoft.Api`.
4. Découpage `GenieSoft.Contracts` séparé, ou DTOs directement dans `Application` (proposé en option §2, pas acté).
5. Les **3 points ouverts du modèle de données** (`ARCHITECTURE_TECHNIQUE.md` §8 : Secteur, collision « Cycle », grille tarifaire, champ email de `Tuteur`) doivent être tranchés **avant** d'écrire les `EntityTypeConfiguration` correspondantes — un changement de schéma après coup coûte une migration, pas juste une relecture.
