# Rapport de session — GénieSoft

**Date :** 21–22 septembre 2026
**Périmètre :** Module Emploi du temps, module Gestion des stages, résolution de plusieurs blocages de démarrage/connexion, mise à niveau du script de données de démonstration.

---

## 1. Résumé exécutif

Cette session a couvert, dans l'ordre :

1. La conception puis l'implémentation **côté client uniquement** d'un module unifié **Emploi du temps** (grille horaire classe/enseignant).
2. La conception puis l'implémentation **complète (Domain → Application → Infrastructure → Api → Client)** d'un nouveau module **Gestion des stages**, réservé aux classes de filière professionnelle (Bac Pro).
3. Le diagnostic et la correction de **quatre blocages successifs** empêchant l'application de démarrer et de se connecter correctement sur le poste de développement.
4. La refonte du script `scripts/seed-demo-data.sh` pour couvrir **l'intégralité des écrans** de l'application avec un volume de données réaliste, et la découverte/correction d'un vrai bug d'infrastructure (base de données 9 migrations en retard) pendant son premier essai.

Rien de tout cela n'est encore commité (voir section 7).

---

## 2. Module Emploi du temps (EDT)

### 2.1 Cadrage

Demande initiale : permettre à un établissement de gérer les emplois du temps de classe et d'enseignant, à l'année ou à la semaine, avec CRUD complet, sans ressaisie manuelle pour les enseignants (leur planning doit se déduire automatiquement de leurs affectations). Un onglet sidebar dédié était demandé, avec une interface « extrêmement avancée, moderne, minimaliste ».

Après présentation d'une recommandation UX/UI, l'utilisateur a validé en précisant explicitement une portée **« client uniquement, pour voir »** — c'est-à-dire une implémentation visuelle sans toucher au backend (celui-ci exposait déjà les endpoints nécessaires).

### 2.2 Décisions de conception

- **Un seul écran unifié** pour la classe et l'enseignant (sélecteur de mode), remplaçant les deux écrans distincts d'origine (`EmploiDuTempsClasseView` / `EmploiDuTempsEnseignantView`), simplifiant la navigation et la sidebar (un seul item `emploi-du-temps`).
- Grille à positionnement pixel (Canvas) plutôt que tableau ligne/colonne classique, pour un rendu proche d'un vrai agenda (blocs de créneaux positionnés selon l'heure réelle).
- **Aucune modification serveur** : les endpoints Créer/Modifier créneaux existaient déjà côté Api ; seul le câblage client (`ICreneauEdtRepository`, `ServiceCreneauxEdt`) a été complété.

### 2.3 Fichiers concernés (tous côté client)

| Fichier | Nature |
|---|---|
| `Controls/AppShell.cs` | Ajout de l'item de sidebar unique `emploi-du-temps` |
| `Services/ICreneauEdtRepository.cs`, `Services/ServiceCreneauxEdt.cs` | Ajout `CreerCreneauAsync` / `ModifierCreneauAsync` |
| `ViewModels/EmploiDuTemps/ModeleGrilleEdt.cs` *(nouveau)* | Modèles de grille (`SujetEdtOption`, `RepereHeureEdt`, `BlocCreneauEdt`, `JourColonneEdt`, `CreneauHoraireOption`) |
| `ViewModels/EmploiDuTemps/EmploiDuTempsViewModel.cs` *(réécrit)* | ViewModel unifié classe/enseignant, logique `ReprojeterGrille()` |
| `Views/EmploiDuTemps/EmploiDuTempsView.axaml` *(réécrit)* | Grille Canvas avec `ItemContainerTheme` |
| `Converters/IntEgalConverter.cs` *(nouveau)* | Filtre segmenté par `RadioButton` |
| `ViewModels/Modals/CreneauEdtViewModel.cs` *(nouveau)* | Modale de création/édition d'un créneau (double constructeur DI/convenance) |
| `Views/Modals/CreneauEdtView.axaml(.cs)` *(nouveau)* | Vue de la modale |
| `ViewModels/MainViewModel.cs` | Fusion des deux anciennes entrées écran en une seule |
| **Supprimés** : `ViewModels/EmploiDuTemps/CreneauLigne.cs`, `EmploiDuTempsEnseignantViewModel.cs`, `Views/EmploiDuTemps/EmploiDuTempsEnseignantView.axaml(.cs)` | Anciens écrans remplacés |

### 2.4 Bugs trouvés et corrigés en cours de route

- **`Canvas.Top`/`Height`/`Width` sans effet** : Avalonia enveloppe le contenu d'un `DataTemplate` dans un `ContentPresenter` généré automatiquement ; les propriétés attachées Canvas doivent être posées via `ItemsControl.ItemContainerTheme` (ciblant `ContentPresenter`), pas sur l'élément du template. Repéré grâce à une capture d'écran headless montrant des blocs superposés.
- **Largeur de colonne incorrecte** (`$parent[Canvas].Bounds.Width` peu fiable) : corrigé via un `x:Name` de référence sur la première colonne et un binding `ElementName` réutilisé sur les 6 colonnes.
- **XAML invalide résiduel** (`IsVisible="{Binding ...}, IsVisible2=false"`, artefact de copier-coller) : supprimé.
- **`TextBox.Watermark` obsolète** : remplacé par `PlaceholderText`.
- **Signature erronée de `ServiceModal.Instance.ConfirmerAsync`** supposée à tort : corrigée après relecture du vrai contrat (l'action de confirmation s'exécute *dans* la modale, qui gère elle-même les erreurs).

---

## 3. Module Gestion des stages

### 3.1 Cadrage

Demande : pour les établissements Bac Pro, suivre les stages en entreprise des élèves de filière professionnelle : nom de l'élève, sa classe, l'entreprise, un tuteur pédagogique (un enseignant), un tuteur professionnel (le maître de stage, une personne externe), le thème du stage, et une note finale. CRUD complet, onglet sidebar dédié.

Après validation de la recommandation, l'utilisateur a autorisé une implémentation **de bout en bout** (contrairement au module EDT), confirmée par l'invocation de `/frontend-design`.

### 3.2 Décisions de conception

- **Entité `Stage` autonome**, plutôt que de réutiliser le système `Evaluation`/`Note` existant : la sémantique est individuelle (un stage par élève, pas une évaluation de classe), la réutilisation aurait été un mauvais ajustement.
- **Rattachée à `EntitesArchivablesSansSynchronisation`** (suppression logique simple `EstSupprime`) plutôt qu'au moteur de synchronisation complet `EntitesSynchronisables` — même convention que `PeriodeNotation`, `TypeEvaluation`, `GrilleTarifaire`.
- **Restriction métier** : la création d'un stage vérifie que `Classe.TypeEnseignement == Professionnel` (sinon `DomainException`), imposée dans le handler applicatif.
- **Immutabilité structurelle** : `ÉlèveId`/`ClasseId`/`AnnéeScolaireId` ne sont jamais modifiables après création (`Stage.Modifier()` ne les prend pas en paramètre) — même convention que `Classe`/`CreneauEdt`.
- Côté client, l'élève n'est sélectionnable qu'à la création, parmi les élèves actuellement inscrits dans une classe de filière professionnelle ; la classe s'en déduit automatiquement (une seule source de vérité).
- 4 permissions RBAC ajoutées : `stage.consulter/creer/modifier/archiver` (indices d'append 148–151, convention de numérotation stricte respectée).

### 3.3 Fichiers créés — pile complète

**Domain**
- `src/GenieSoft.Domain/Entities/Stage.cs`
- `src/GenieSoft.Domain/Interfaces/IStageRepository.cs`

**Application** (CQRS/MediatR)
- `Stages/Commands/CreerStage/{CreerStageCommand,CreerStageHandler,CreerStageValidator}.cs`
- `Stages/Commands/ModifierStage/*.cs`
- `Stages/Commands/ArchiverStage/*.cs`
- `Stages/Queries/ObtenirStages/{StageDto,ObtenirStagesQuery,ObtenirStagesHandler}.cs`

**Infrastructure**
- `Persistence/Configurations/StageConfiguration.cs` (table `stage`, FK en `DeleteBehavior.Restrict`)
- `Persistence/Repositories/EfStageRepository.cs`
- `Persistence/Migrations/20260921205528_AjoutStages.cs` (+ `.Designer.cs`)
- `GenieSoftDbContext.cs` : `DbSet<Stage> Stages` + ajout au tableau `EntitesArchivablesSansSynchronisation`
- `DependencyInjection.cs` : enregistrement `IStageRepository → EfStageRepository`

**Referentiel permissions**
- `GenieSoft.Persistence.Commun/Configurations/PermissionConfiguration.cs` (4 permissions)
- `GenieSoft.Persistence.Commun/Configurations/RolePermissionConfiguration.cs` (attribution au rôle Administrateur)

**Api**
- `Controllers/StagesController.cs` (GET/POST/PUT/DELETE `api/stages`)

**Client**
- `Services/IStageRepository.cs`, `Services/ServiceStages.cs`
- `ViewModels/Stages/StageLigne.cs` (`StatutStage`, `OptionNommee`)
- `ViewModels/Stages/StagesListeViewModel.cs` (liste + volet, filtre par statut dérivé)
- `ViewModels/Modals/StageViewModel.cs` (création/édition)
- `Views/Stages/StagesListeView.axaml(.cs)`, `Views/Modals/StageView.axaml(.cs)`
- `Controls/AppShell.cs` + `ViewModels/MainViewModel.cs` : item de sidebar `stages`

**Tests** (permanents)
- `tests/GenieSoft.Domain.Tests/Entities/StageTests.cs` (7 tests)
- `tests/GenieSoft.Application.Tests/Stages/*` (13 tests : Créer/Modifier/Archiver/Obtenir)
- `src/GenieSoft.Client/GenieSoft.Client.Tests/StagesListeViewModelTests.cs` (4 tests)
- `src/GenieSoft.Client/GenieSoft.Client.Tests/StageViewModelTests.cs` (6 tests)

### 3.4 Statuts dérivés (« collapse honnête »)

Le statut d'un stage (`À venir` / `En cours` / `Terminé sans note` / `Évalué`) n'est **jamais stocké** : il est recalculé à l'affichage à partir des dates et de la présence d'une note finale — pas de redondance d'état.

### 3.5 Bugs trouvés et corrigés en cours de route

- **Bug de culture numérique réel, capturé par un test qui échouait** : `decimal.TryParse(NoteFinale, out ...)` sans culture explicite échouait sur `"16.5"` selon la culture du poste. Corrigé en tentant `CultureInfo.CurrentCulture` puis `CultureInfo.InvariantCulture` en repli.
- **`DatePicker` tronqué** dans une mise en page 2 colonnes (480px / 2 ≈ 205px, année affichée « 20 » au lieu de « 2026 ») — repéré au contrôle visuel headless, corrigé en empilant les champs Date de début/fin en pleine largeur.
- **`CreneauEdtViewModel` incohérent avec le reste du code** : construisait toujours ses propres services (`new ServiceX()`), bloquant les tests. Corrigé par un couple de constructeurs (un « convenance » chaînant vers les vrais services, un DI-testable).
- **Filtre segmenté avec une commande inventée** : XAML liait `RadioButton.Command` à une commande inexistante. Corrigé en reprenant le vrai motif déjà utilisé par `EnseignantsListeView` (binding `IsChecked` TwoWay + `EnumEgalConverter`, sans commande).

---

## 4. Diagnostic et résolution des blocages de démarrage

Quatre problèmes distincts, découverts en cascade au fil des essais de l'utilisateur.

### 4.1 Erreur de build fantôme (`EmploiDuTempsEnseignantView` introuvable)

**Symptôme :** `dotnet run` échouait avec `CS0246` sur un type déjà supprimé.
**Diagnostic :** le code source était propre (vérifié par `grep` et un `dotnet build` indépendant à 0 erreur) — cache incrémental MSBuild périmé.
**Correctif :** suppression de `obj`/`bin` de `GenieSoft.Client` et `GenieSoft.Client.Desktop`, reconstruction complète confirmée (0 erreur).

### 4.2 Page de connexion invisible

**Symptôme :** l'application démarrait toujours sur l'écran « Galerie de tokens » quel que soit le choix dans le sélecteur.
**Diagnostic :** `MainViewModel` est un harnais de développement : un `ComboBox` en haut de fenêtre sélectionne parmi ~34 écrans de démonstration, la sélection par défaut étant `Ecrans[0]` (« Galerie de tokens »), pas un vrai flux de démarrage production. Choisir « Connexion » aurait dû fonctionner, mais échouait silencieusement (voir 4.3).

### 4.3 `client.settings.json` introuvable (œuf-et-poule)

**Symptôme :** sélectionner n'importe quel écran (y compris « Connexion » et « Provisionner un établissement ») échouait silencieusement.
**Diagnostic :** `ServiceApiBase` lit `ConfigurationClient.Actuelle.ApiBaseUrl` dès sa construction ; ce fichier n'existait pas du tout sur le poste — même l'écran censé le créer (Amorçage) en avait besoin pour joindre l'Api.
**Correctif :** création manuelle de `client.settings.json` dans `bin/Debug/net10.0/` du Desktop, avec `ApiBaseUrl = http://localhost:5139` (profil `http` par défaut de `GenieSoft.Api`).

### 4.4 Conteneur PostgreSQL de dev arrêté + mauvais `EtablissementId`

**Symptôme :** connexion `admin`/`MotDePasseSolide123!` refusée par l'Api.
**Diagnostic en deux temps :**
1. `docker ps` a révélé que `geniesoft-postgres-dev` était arrêté depuis 7h alors que l'Api tournait — toute requête base échouait en 500 générique. Redémarré (`docker start geniesoft-postgres-dev`).
2. Une fois la base de retour, l'`EtablissementId` placeholder du fichier de configuration (créé en 4.3) ne correspondait à aucun établissement réel. Interrogation directe de la base : un établissement « École de test » avec un utilisateur `admin` existait déjà (créé lors d'un essai antérieur). `client.settings.json` corrigé avec le vrai id (`23b1a2e9-f845-4b19-b685-805914962d52`), connexion vérifiée par un appel direct à `POST /api/auth/login` (200, jeton JWT valide).

---

## 5. Script de données de démonstration (`scripts/seed-demo-data.sh`)

### 5.1 Avant / après

Le script existant ne couvrait que Élèves, Classes, Enseignants, Matières et Présences (aucune inscription, aucune classe de filière professionnelle — donc le module Stages n'était pas testable).

### 5.2 Sections ajoutées

- **Classes de filière professionnelle** (CAP Électricité, CAP Mécanique Auto, Bac Pro Commerce, Bac Pro Industriel — 8 classes) pour rendre le module Stages testable.
- **Inscriptions** (élève → classe, condition préalable manquante pour tout le reste : affectations, notes, stages).
- **Affectations enseignants** (classe × matière × enseignant, ~5 par classe, un professeur principal par classe).
- **Créneaux d'emploi du temps** (2 par affectation), avec suivi local en Bash des créneaux déjà occupés par classe ET par enseignant pour éviter tout conflit (l'Api rejette les chevauchements et aurait fait échouer le script).
- **Périodes de notation, types d'évaluation, barème**, puis **évaluations + notes saisies en lot** (`/api/notes/lot`) suivies de soumission et validation — respecte la machine à états réelle de `Evaluation` (Brouillon → Soumise → Validée), vérifiée dans le code avant écriture.
- **Finances** : types de frais, périodes de frais, modes de paiement, grille tarifaire, échéanciers et paiements.
- **Sessions d'examen** (BEPC sur les classes de 3ème, Baccalauréat sur les classes de Terminale), export, convocation et résultats des candidats.
- **Utilisateurs additionnels** (secrétaire, censeur, comptable, surveillants).
- **Stages** pour ~80 % des élèves de filière professionnelle inscrits, avec une répartition volontaire sur les 4 statuts (à venir / en cours / terminé sans note / évalué).
- Types de filières + filières (volume léger, pour l'écran Paramètres).

### 5.3 Validation réelle (pas seulement de lecture de code)

Le script a été **exécuté deux fois de bout en bout** contre l'Api et la base réelles de l'établissement de développement pour vérifier chaque section, pas seulement relu :

- **1er essai** : échec à la section « Périodes de notation » (`La requête viole une contrainte de la base de données`).
- **Diagnostic** : en interrogeant Postgres directement (`information_schema.columns`), la colonne `est_supprime` manquait sur `periode_notation`. Comparaison de `__EFMigrationsHistory` avec les fichiers de migration sur disque : **la base avait 9 migrations de retard**, dont `AjoutStages`, `AjoutSessionsExamen`, `AjoutTypeEnseignementActifEtGrilleTarifaire`. L'Api n'applique jamais les migrations automatiquement au démarrage.
- **Correctif** : `dotnet ef database update` exécuté manuellement — corrige un vrai bug d'environnement qui aurait aussi cassé Stages, Sessions d'examen et Grilles tarifaires dans l'application elle-même, indépendamment du script.
- **2e essai** : succès complet, compteurs finaux vérifiés via l'Api (800 élèves, 72 classes, 100 enseignants, 800 inscriptions, 1000 présences, 360 affectations, 720 créneaux EDT, 540 évaluations, 6000 notes, 250 échéanciers, 177 paiements, 2 sessions d'examen, 71 stages, 7 utilisateurs — total cumulé des deux passages, le script étant volontairement additif).

---

## 6. Récapitulatif des fichiers touchés

### 6.1 Modifiés

```
scripts/seed-demo-data.sh
src/GenieSoft.Client/GenieSoft.Client/Controls/AppShell.cs
src/GenieSoft.Client/GenieSoft.Client/Services/ICreneauEdtRepository.cs
src/GenieSoft.Client/GenieSoft.Client/Services/ServiceCreneauxEdt.cs
src/GenieSoft.Client/GenieSoft.Client/ViewModels/EmploiDuTemps/EmploiDuTempsViewModel.cs
src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs
src/GenieSoft.Client/GenieSoft.Client/Views/EmploiDuTemps/EmploiDuTempsView.axaml
src/GenieSoft.Infrastructure/DependencyInjection.cs
src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs
src/GenieSoft.Infrastructure/Persistence/Migrations/GenieSoftDbContextModelSnapshot.cs
src/GenieSoft.Persistence.Commun/Configurations/PermissionConfiguration.cs
src/GenieSoft.Persistence.Commun/Configurations/RolePermissionConfiguration.cs
```

### 6.2 Supprimés

```
src/GenieSoft.Client/GenieSoft.Client/ViewModels/EmploiDuTemps/CreneauLigne.cs
src/GenieSoft.Client/GenieSoft.Client/ViewModels/EmploiDuTemps/EmploiDuTempsEnseignantViewModel.cs
src/GenieSoft.Client/GenieSoft.Client/Views/EmploiDuTemps/EmploiDuTempsEnseignantView.axaml(.cs)
```

### 6.3 Créés

```
src/GenieSoft.Api/Controllers/StagesController.cs
src/GenieSoft.Application/Stages/**
src/GenieSoft.Domain/Entities/Stage.cs
src/GenieSoft.Domain/Interfaces/IStageRepository.cs
src/GenieSoft.Infrastructure/Persistence/Configurations/StageConfiguration.cs
src/GenieSoft.Infrastructure/Persistence/Migrations/20260921205528_AjoutStages.cs(.Designer.cs)
src/GenieSoft.Infrastructure/Persistence/Repositories/EfStageRepository.cs
src/GenieSoft.Client/GenieSoft.Client/Converters/IntEgalConverter.cs
src/GenieSoft.Client/GenieSoft.Client/Services/IStageRepository.cs
src/GenieSoft.Client/GenieSoft.Client/Services/ServiceStages.cs
src/GenieSoft.Client/GenieSoft.Client/ViewModels/EmploiDuTemps/ModeleGrilleEdt.cs
src/GenieSoft.Client/GenieSoft.Client/ViewModels/Modals/CreneauEdtViewModel.cs
src/GenieSoft.Client/GenieSoft.Client/ViewModels/Modals/StageViewModel.cs
src/GenieSoft.Client/GenieSoft.Client/ViewModels/Stages/**
src/GenieSoft.Client/GenieSoft.Client/Views/Modals/CreneauEdtView.axaml(.cs)
src/GenieSoft.Client/GenieSoft.Client/Views/Modals/StageView.axaml(.cs)
src/GenieSoft.Client/GenieSoft.Client/Views/Stages/**
src/GenieSoft.Client/GenieSoft.Client.Tests/StageViewModelTests.cs
src/GenieSoft.Client/GenieSoft.Client.Tests/StagesListeViewModelTests.cs
tests/GenieSoft.Application.Tests/Stages/**
tests/GenieSoft.Domain.Tests/Entities/StageTests.cs
```

*(Liste exhaustive consultable à tout moment via `git status`.)*

---

## 7. État actuel et suite

- **Rien n'est commité.** Tous les changements ci-dessus sont dans l'arbre de travail.
- La **base de données de développement** est désormais à jour (26 migrations appliquées) et contient un volume de données de démonstration conséquent sur l'établissement `23b1a2e9-f845-4b19-b685-805914962d52` (deux passages du script de seed cumulés).
- Le **conteneur Docker `geniesoft-postgres-dev`** doit être surveillé : il s'était arrêté silencieusement pendant la session (cause non identifiée — à surveiller si le problème se reproduit).
- **Point ouvert non tranché :** faut-il commiter l'ensemble du travail (Emploi du temps + Gestion des stages + script de seed) maintenant, ou y a-t-il un ajustement à faire avant ? Décision à prendre par l'utilisateur.
- **Point de vigilance process :** l'Api n'applique pas les migrations EF automatiquement — après tout `git pull` ramenant de nouvelles migrations, il faut penser à relancer manuellement `dotnet ef database update --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`.
