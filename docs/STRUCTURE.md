# STRUCTURE.md

> Document fixe. Rempli le 2026-11-04 à partir de l'arborescence réelle du dépôt.

## Arborescence
```
Gestion-scolaire/
├── GenieSoft.slnx                     # solution principale (serveur + poste)
├── Directory.Packages.props           # versions NuGet centralisées
├── Dockerfile                         # image de l'Api (Render)
├── docker-compose.yml                 # Postgres de développement (127.0.0.1:5433)
├── RAPPORT.md                         # journal central de toutes les sessions (sections numérotées)
├── AUDIT.md                           # audit de sécurité + suivi des corrections
├── COLLABORATEUR-DEMARRAGE.md         # mise en route d'un développeur
├── COORDINATION-EQUIPE.md             # qui fait quoi (Kader / Sidikou)
├── PROMPT_Gestion_Scolaire.md         # cahier des charges de la refonte (points 1 à 14)
├── src/
│   ├── GenieSoft.Domain/              # entités, règles métier pures, moteur de bulletin (partagé poste + serveur)
│   │   ├── Entities/                  # 80 entités (EntiteBase)
│   │   ├── Regles/                    # règles (mot de passe, connexion, périmètre enseignant…)
│   │   ├── Bulletins/                 # MoteurBulletin, modèles de bulletin
│   │   ├── Common/                    # EntitesSynchronisables, FusionChampsHelper, constantes d'audit
│   │   ├── Enums/  Exceptions/  Interfaces/
│   ├── GenieSoft.Contracts/           # DTO échangés entre poste et serveur (dont Synchronisation)
│   ├── GenieSoft.Application/         # cas d'usage serveur : <Module>/Commands|Queries/<Cas>/ (Command, Handler, Validator)
│   ├── GenieSoft.Infrastructure/      # EF Core Postgres, migrations, dépôts, sécurité (JWT, hachage)
│   │   └── Persistence/Migrations/    # migrations serveur
│   ├── GenieSoft.Persistence.Commun/  # configurations EF partagées Postgres/SQLite, registre de synchro
│   ├── GenieSoft.Api/                 # contrôleurs REST, middleware d'erreurs, Program.cs
│   └── GenieSoft.Client/              # poste (Avalonia)
│       ├── GenieSoft.Client/          # application : Views/, ViewModels/, Services/, Controls/, Resources/
│       ├── GenieSoft.Client.Data/     # base locale SQLite chiffrée, migrations locales, moteur de synchronisation
│       ├── GenieSoft.Client.Desktop/  # exécutable Windows / Linux
│       ├── GenieSoft.Client.Android/  GenieSoft.Client.iOS/  GenieSoft.Client.Browser/   # non livrés
│       ├── GenieSoft.Client.Tests/    # tests du poste (ViewModels, services, vues headless)
│       └── GenieSoft.Client.Data.Tests/
├── tests/
│   ├── GenieSoft.Domain.Tests/        # règles pures
│   ├── GenieSoft.Application.Tests/   # handlers (Moq)
│   ├── GenieSoft.Infrastructure.Tests/# dépôts sur Postgres réel (Testcontainers)
│   ├── GenieSoft.Persistence.Commun.Tests/
│   └── GenieSoft.Api.Tests/           # intégration HTTP (WebApplicationFactory + Testcontainers)
├── dashboard-controle/                # dashboard éditeur (Razor Pages) + ses tests, son Dockerfile
├── installeur/                        # Inno Setup (GenieSchool.iss), script PowerShell, guide PDF
├── scripts/                           # données de démonstration (seed-demo-complet.sh), exemple d'import CSV
├── tools/                             # générateur d'icônes, police embarquée
├── PLAN/                              # cahiers d'études, maquettes, PROGRESSION.md, RECOMMANDATIONS.md
│   └── carte-scolaire/                # ⚠️ données personnelles : JAMAIS commité
├── docs/
│   ├── VISION.md … DOCUMENTATION.md   # cadre project-foundation (9 documents)
│   └── superpowers/specs|plans/       # spécifications et plans datés par fonctionnalité
└── project-foundation/                # méthode et templates des 9 documents
```

## Règles de placement par type de fichier
- **Entité ou règle métier** → `src/GenieSoft.Domain/Entities/` ou `Regles/` (jamais de dépendance à EF, HTTP ou UI).
- **Cas d'usage serveur** → `src/GenieSoft.Application/<Module>/Commands/<Verbe><Objet>/` (`…Command.cs`, `…Handler.cs`, `…Validator.cs`) ou `Queries/`.
- **DTO poste ↔ serveur** → `src/GenieSoft.Contracts/`.
- **Configuration EF d'une table** → `src/GenieSoft.Persistence.Commun/Configurations/` (partagée serveur et poste).
- **Migration serveur** → `src/GenieSoft.Infrastructure/Persistence/Migrations/` ; **migration poste** → `src/GenieSoft.Client/GenieSoft.Client.Data/Migrations/`.
- **Contrôleur** → `src/GenieSoft.Api/Controllers/<Ressource>Controller.cs`.
- **Écran du poste** → `Views/<Module>/<Ecran>View.axaml` + `ViewModels/<Module>/<Ecran>ViewModel.cs` ; modale → `Views/Modals/` et `ViewModels/Modals/`.
- **Accès aux données du poste** → `Services/Service<Objet>Local.cs` (base locale) ; enregistrement dans `Composition/EnregistrementServices.cs`.
- **Composant réutilisable** → `Controls/` (code) + `Resources/Controls/` (style) ; jetons dans `Resources/`.
- **Test** → miroir du projet testé dans `tests/` (serveur) ou `*.Tests` (poste).
- **Spécification / plan d'une fonctionnalité** → `docs/superpowers/specs/AAAA-MM-JJ-<sujet>-design.md` et `plans/`.

## Fichiers spéciaux
- Configuration serveur : `src/GenieSoft.Api/appsettings.json` (sans secret), `appsettings.Development.json` (clés de dév seulement), `appsettings.Production.json` (clés vides : elles viennent des variables Render).
- Configuration du poste : `client.settings.json` à côté de l'exécutable.
- Données du poste à l'exécution : `%LOCALAPPDATA%\GenieSoft\` (Windows) ou `~/.local/share/GenieSoft/` (Linux) : base `geniesoft-local.db`, clé, `appareil-id.txt`, `poste.json`, session, préférences, impressions temporaires.
- Réglages de l'agent IA : `.claude/settings.json` (autorisations et interdictions).
- Scripts : `scripts/`, `installeur/`.

## Ne jamais commiter
**Déjà dans `.gitignore`** (vérifié le 2026-11-04) :
- `bin/`, `obj/`, `[Dd]ebug/`, `[Rr]elease/`, `artifacts/`, `*.user`, `*.suo` : ils couvrent aussi les données du poste créées à côté de l'exécutable en Debug (base, clé, session) ;
- `.backups/`, `*.dump` (sauvegardes de base, AUDIT W1) ;
- `scripts/seed-demo/sortie/` (mots de passe de démonstration), `installeur/sortie/` ;
- `.superpowers/`, `.worktrees/`, `.DS_Store`, `.~lock.*#`.

**À exclure à la main à chaque commit** : `PLAN/carte-scolaire/` (données personnelles réelles), jamais suivi par Git :
`git add -A -- . ':!PLAN/carte-scolaire'`

**À ajouter au `.gitignore` (recommandé, pas encore fait)** : `*.db`, `*.db-wal`, `*.db-shm`, `cle-base-locale.dat`, `cles-protection/`, `session-persistante.dat`, `.env`, `*.pfx`, `PLAN/carte-scolaire/`. Aucun de ces fichiers n'est suivi aujourd'hui, mais rien n'empêche de les ajouter par erreur hors de `bin/`.

## Exemple type : ajout d'une nouvelle fonctionnalité
Exemple réel : « Salaires des enseignants » (2026-11-03).
1. Spec et plan : `docs/superpowers/specs/2026-11-03-salaires-enseignants-design.md`, `docs/superpowers/plans/2026-11-03-salaires-enseignants.md`.
2. Domaine : `src/GenieSoft.Domain/Entities/RemunerationEnseignant.cs` + règles + tests dans `tests/GenieSoft.Domain.Tests/`.
3. Persistance : configuration dans `GenieSoft.Persistence.Commun/Configurations/`, migration serveur (`…_SalairesEnseignants`) et migration poste.
4. Synchronisation : entité déclarée dans `EntitesSynchronisables`, droits dans `DroitsPoussee`, filtrage de lecture dans `TirerChangementsHandler`.
5. Serveur : handler + validateur dans `GenieSoft.Application/Depenses/…`, route dans `DepensesController`.
6. Poste : service local, `ViewModels/Finances/` + `Views/Finances/` (onglet Salaires), modale dans `Views/Modals/`.
7. Tests à chaque couche, puis mise à jour de `PLAN/PROGRESSION.md`, `RAPPORT.md` et des documents vivants de `docs/`.
