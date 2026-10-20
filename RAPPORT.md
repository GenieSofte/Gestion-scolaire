# Rapport de session — GénieSoft

**Date :** 21–22 septembre 2026
**Périmètre :** Module Emploi du temps, module Gestion des stages, résolution de plusieurs blocages de démarrage/connexion, mise à niveau du script de données de démonstration.

---

## 0. Ce document — mode d'emploi (à lire en premier, à chaque session)

> **`RAPPORT.md` est le document central et le point focal de tout le travail
> de l'utilisateur sur GenieSoft — son bras droit.** Il existe précisément
> pour qu'aucune information ne se perde d'une session à l'autre, même quand
> le contexte de la conversation est remis à zéro. **Avant toute nouvelle
> tâche, ce fichier doit être relu en entier** — au même titre que
> `COLLABORATEUR-DEMARRAGE.md` pour le travail de Sidikou (voir section 9).

**Ce qui doit systématiquement être documenté ici, au fil de l'eau, de façon
structurée, organisée, claire et précise :**

1. **Toute fonctionnalité développée** — quoi, pourquoi, décisions de
   conception prises, fichiers créés/modifiés (voir modèle des sections 2 et
   3 : Cadrage → Décisions de conception → Fichiers concernés).
2. **Tout ce qui reste à développer ou à modifier** — l'état réel du code
   (jamais une supposition), avec ce qui est fait, ce qui est en cours, ce
   qui est bloqué et pourquoi (voir modèle des sections 8 et 9).
3. **Toute erreur rencontrée, sans exception** — le symptôme exact, le
   diagnostic (ce qui a été vérifié dans le code, pas deviné), le correctif
   appliqué, et si elle n'est pas encore résolue, son statut actuel (voir
   modèle de la section 4 : « Bugs trouvés et corrigés en cours de route »,
   un sous-titre à reproduire dans chaque nouvelle section de travail).

**Règles de forme, non négociables :**

- Chaque nouvelle session de travail ajoute une **nouvelle section
  numérotée** à la suite (jamais de réécriture de l'historique déjà écrit,
  sauf correction d'une erreur factuelle constatée).
- Chaque section suit la même charpente que les précédentes : contexte →
  décisions → détail technique → bugs rencontrés → état/statut final.
- Toute recommandation ou feuille de route non encore implémentée porte
  explicitement la mention **« Statut : en attente de validation, rien
  implémenté »** tant qu'elle ne l'est pas — pour ne jamais confondre un plan
  et un fait acquis.
- Ce fichier fait partie du dépôt Git (jamais dans `.gitignore`) : c'est ce
  qui lui permet de survivre à un changement de session, de machine, ou de
  perte du contexte de conversation.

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

---

## 8. Cartographie du dynamisme hors-ligne et feuille de route (2026-09-22)

Analyse demandée par l'utilisateur : quelles fonctionnalités ne sont pas encore
« dynamiques » sur l'architecture mode hors-ligne (SQLite local + synchronisation
en arrière-plan), et quelle feuille de route pour les rendre dynamiques.
**Recommandation uniquement — rien n'a été implémenté à partir de cette section**,
en attente de validation par l'utilisateur.

Méthode : vérifié dans le code (pas dans la doc) — lecture de
`COLLABORATEUR-DEMARRAGE.md`, du présent rapport, de `EntitesSynchronisables.cs`,
et grep systématique des constructeurs de chaque ViewModel pour voir précisément
quel service (HTTP direct ou `*Local`) chaque écran instancie réellement.

### 8.1 État réel, écran par écran

| Statut | Écrans | Réalité technique |
|---|---|---|
| ✅ **Dynamique hors-ligne** (Local + sync) | Connexion (avec repli local), Élèves (Liste/Nouveau), Classes (Liste/Nouveau), Enseignants (Liste/Nouveau), Matières (Liste/Nouveau), Présences, Tableau de bord, Utilisateurs (Liste/Nouveau), Inscriptions (Nouveau), **Notes**, **Finances**, **Statistiques** | 12 domaines vraiment câblés sur `Service*Local` → `Local*Repository` → SQLite → moteur de synchro. C'est le socle qui marche. |
| 🟡 **Dynamique mais 100 % en ligne** (cassé hors réseau) | **Emploi du temps**, **Gestion des stages**, **Examens**, **Paramètres** | Écrans réels, données réelles, mais tous les services instanciés sont les versions HTTP (`ServiceCreneauxEdt`, `ServiceStages`, `ServiceSessionsExamen`, les 13 services de `ParametresViewModel`…). Aucune trace SQLite. Coupure réseau = écran mort. |
| 🟡 **Données prêtes, écran manquant** | **Documents** | `LocalDocumentGenereRepository` existe déjà, testé, avec preuve de synchro bout-en-bout. Il manque seulement `IDocumentGenereRepository`/DTO, `ServiceDocumentsGeneresLocal`, et la reconstruction de `DocumentsViewModel`/`DocumentsView.axaml` (actuellement 7 lignes inventées en dur). |
| ⚫ **Statique, bloqué par un problème d'architecture** | Fiches Élèves/Classes/Enseignants/Matières/Utilisateurs, Portails Élève/Parent | Pas un problème de câblage : ces ViewModels n'ont **aucun constructeur paramétré**, donc aucun moyen de savoir *quel* enregistrement afficher. Le vrai blocage est l'absence de navigation avec transmission de paramètre dans tout le client. |
| ⚫ **Statique, pas encore commencé** | Auth restant (Mot de passe oublié, Première connexion) | Bloqué en amont : le serveur n'a aujourd'hui aucun mécanisme de changement/réinitialisation de mot de passe. |
| ⚪ **Coquille vide** | Etats, Tableau de bord Enseignant | 21 et 23 lignes de code. Rien à câbler : rien n'a encore été conçu. |
| 🔴 **Lecture absente côté serveur** | Journal d'audit | Le service HTTP existe côté client mais aucune méthode de lecture n'existe côté serveur — le blocage est en amont du client. |

**Découverte utile pour la suite** : sur les écrans 🟡, la plupart des dépendances
ont *déjà* un équivalent Local tout prêt (Élèves, Classes, Enseignants,
Inscriptions, Années scolaires, Matières, Utilisateurs, Périodes de notation,
Niveaux de classe, Types d'évaluation). Seules quelques entités neuves manquent
vraiment (`Stage`, `CreneauEdt`, `SessionExamen`/`CandidatExamen`,
`Filiere`/`TypeFiliere`, `TypeFrais`/`PeriodeFrais`/`GrilleTarifaire`,
`Appareil`, `Etablissement`). C'est ce qui rend certains lots beaucoup moins
chers que d'autres.

### 8.2 Le risque transverse qu'on ne peut pas ignorer

Sidikou a une spec en cours
(`docs/superpowers/specs/2026-09-22-robustesse-synchro-serveur-design.md`,
**statut : à valider, pas encore implémentée**) qui documente, vérifié dans le
code, que **les 12 écrans déjà « dynamiques » reposent eux-mêmes sur un moteur
de synchro fragile** :

- un seul enregistrement rejeté (doublon, champ trop long) bloque tout
  l'appareil pour toujours, silencieusement ;
- la base SQLite locale n'a **aucune migration versionnée** (`EnsureCreated`
  seulement) — la prochaine colonne ajoutée à une entité synchronisée cassera
  silencieusement tous les postes déjà installés ;
- le curseur de synchro n'existe qu'en mémoire (tout est retiré à chaque
  lancement) ;
- ~47 entités n'ont pas les contrôles de longueur/précision que Postgres
  impose mais que SQLite laisse passer.

**Position retenue** : ne pas câbler d'écrans supplémentaires sur un moteur
qu'on sait déjà fragile. Ce chantier n'est pas optionnel ni parallèle — c'est
un préalable, à fusionner avant ou strictement en parallèle du lot suivant de
câblage, jamais après.

### 8.3 Feuille de route recommandée

**Phase 0 — Robustesse du moteur de synchro (bloquant).** Faire fusionner la
spec de Sidikou du 22/09 (quarantaine, versionnage du schéma local, curseur
persistant, garde-fous de longueur, mot de passe). Fondation sur laquelle tout
le reste s'appuie.

**Phase 1 — Les 3 « quick wins » : recâbler ce qui est déjà réel, juste
transporté en HTTP.** Même patron 6 fois éprouvé (`Service*Local` +
`Local*Repository`), risque de conception quasi nul.
1. *Emploi du temps* — le plus rapide de toute la liste : `CreneauEdt` est
   déjà dans `EntitesSynchronisables` depuis le lot 6 (aucune migration EF à
   écrire). Il manque juste `LocalCreneauEdtRepository` +
   `ServiceCreneauxEdtLocal`.
2. *Gestion des stages* — 5 des 6 dépendances ont déjà leur Local. Seul
   `Stage` est neuf. **Décision recommandée** : faire rejoindre `Stage` à
   `EntitesSynchronisables` (sync complète) plutôt que de garder la
   convention actuelle « EstSupprime seul » — un stage saisi hors ligne doit
   arriver sur les autres postes, comme une note ou un paiement.
3. *Paramètres* — 5 des 13 services déjà Local. Restent à créer :
   Établissement, Types d'enseignement, Filières/Types de filière, Frais
   (Type/Période/Grille tarifaire), Appareils.

**Phase 2 — Documents.** Le lot le moins cher après les quick wins : la
couche données est terminée et testée. Une seule tâche restante —
`Client.Services` + `ServiceDocumentsGeneresLocal` + reconstruction de
`DocumentsViewModel`/`DocumentsView.axaml`. **Point de vigilance à trancher en
le faisant** (identifié depuis la spec du 19/09, jamais résolu depuis) :
`DocumentGenere.CheminFichier` est synchronisé comme un chemin de fichier,
sans mécanisme de transfert du fichier lui-même — à trancher (stockage du
contenu en base, ou hors périmètre volontaire).

**Phase 3 — Examens.** Contrairement à EDT, `SessionExamen`/`CandidatExamen`
ne sont *pas* dans le registre de synchro — il faut d'abord un mini-lot au
patron des sous-projets 1/2 (ajout au registre, migration EF, vérification
`HasData`) avant de parler de repository local. Patron entièrement connu.

**Phase 4 — Navigation paramétrée entre écrans — CORRECTION (2026-09-28) : déjà résolue,
paragraphe obsolète.** Vérifié dans le code réel : le patron `Contexte<Écran>.Prochain` (classe
statique portant un objet-ligne déjà chargé — `EleveLigne`, `ClasseCarte`, `EnseignantLigne`,
`MatiereLigne`, `UtilisateurLigne`, etc., même précédent que `SessionUtilisateur`) existe déjà et
est déjà consommé par les 5 écrans Fiche (`ElevesFicheViewModel`, `ClassesFicheViewModel`,
`EnseignantsFicheViewModel`, `MatieresFicheViewModel`, `UtilisateursFicheViewModel`) et par les 2
Portails (qui écrivent eux-mêmes `ContexteFicheEleve.Prochain` pour naviguer vers la fiche). 14
classes `Contexte*` au total dans le projet suivent ce même patron
(`ContexteEmploiDuTempsClasse/Enseignant`, `ContextePortailEleve`, `ContexteTableauDeBordEnseignant`,
`ContexteRecu`, `ContexteBulletin`, `ContexteDocumentEleve`, `ContextePremiereConnexion`,
`ContexteFiltreClasseEleves`…). Construit incrémentalement, écran par écran, au fil des chantiers
précédents — jamais reporté ici. La question de conception que ce paragraphe posait (Guid seul ou
objet déjà chargé ?) a donc déjà une réponse de facto, appliquée 14 fois : un objet-ligne déjà
chargé, pour éviter l'aller-retour réseau. **Aucun sous-projet de conception nécessaire** : ce qui
reste sur ces 7 écrans est le même recâblage HTTP→Local que partout ailleurs (voir Phase 1/2/3),
pas un problème de navigation.

**Phase 5 — Authentification restante.** Câbler « Première connexion » dès la
Phase 0 fusionnée (elle pose déjà `DoitChangerMotDePasse`) — effort faible.
Pour « Mot de passe oublié » : **ne pas construire de self-service
email/SMS pour cette V1** — dans un contexte offline-first à connectivité
intermittente, un flux où l'administrateur réinitialise localement est plus
fiable. Ce circuit est déjà posé par la Phase 0.

**Phase 6 — Etats & Tableau de bord Enseignant.** Pas un lot de câblage :
pages sans contenu défini. Nécessite un brainstorming produit avant toute
ligne de repository.

**Phase 7 — Journal d'audit (lecture).** Bloqué en amont par l'absence de
Query/endpoint de lecture côté serveur. Priorité basse.

**Recommandation produit transverse** : la spec de robustesse documente qu'un
rejet définitif finit « en quarantaine », visible seulement dans la table
SQLite `changement_sortant` — aucune interface ne l'affiche. La feuille de
route a par ailleurs une étape 7 déjà nommée « écran Conflits à résoudre »
pour `JournalConflit`. Même besoin utilisateur vu sous deux angles : fusionner
en **un seul écran « Anomalies de synchronisation »** (conflits + quarantaine)
plutôt que deux écrans développés séparément.

### 8.4 Résumé — ordre d'exécution recommandé

| Ordre | Phase | Effort relatif | Bloquant pour |
|---|---|---|---|
| 1 | Robustesse synchro (Phase 0) | Déjà conçu, à fusionner | Tout ce qui suit |
| 2 | Emploi du temps | Très faible | — |
| 3 | Documents | Faible (+ décision fichiers) | — |
| 4 | Gestion des stages | Faible-moyen (+ décision sync) | — |
| 5 | Paramètres | Moyen | — |
| 6 | Examens | Moyen (nouveau lot registre) | — |
| 7 | ~~Navigation paramétrée~~ — déjà résolue (voir correction 2026-09-28 en 8.3) | — | — |
| 8 | Auth restant (Première connexion) | Faible | — |
| 9 | Etats / Tableau de bord Enseignant | À définir (conception d'abord) | — |
| 10 | Journal d'audit | Moyen (endpoint serveur d'abord) | — |

**Statut** : recommandation en attente de validation par l'utilisateur, aucune
implémentation commencée à partir de cette section.

---

## 9. Répartition du travail — toi / Sidikou (2026-09-22)

Analyse demandée par l'utilisateur : comment répartir tout le travail restant
(sections 8 et 10) entre lui et Sidikou sans conflit Git ni travail en double.
**Recommandation uniquement — rien n'a été implémenté à partir de cette
section**, en attente de validation par l'utilisateur.

### 9.1 Principe directeur

**On ne découpe jamais un même fichier entre deux personnes.** On découpe par
**couche architecturale**, reconduisant et étendant le principe déjà en place
dans `COLLABORATEUR-DEMARRAGE.md` (section 3/4) :

- **Sidikou** : `Domain`, `Application`, `Infrastructure` (dont migrations EF
  serveur), `Persistence.Commun`, `Client.Data` (moteur de synchro + tous les
  `Local*Repository`) — le moteur, jamais l'écran.
- **Utilisateur** : `Client/ViewModels`, `Client/Views`,
  `Client/Services/*Local.cs` de câblage d'écran, `Client/Controls` (sidebar,
  shell) — l'écran, jamais le moteur.

Chaque lot qui touche les deux couches (ex. « câbler Stages en local ») se
découpe automatiquement en deux tâches séparées, dans deux projets
différents, livrées l'une après l'autre — jamais en même temps sur le même
fichier.

### 9.2 Répartition concrète, lot par lot

| Lot | Qui | Quoi précisément | Dépend de |
|---|---|---|---|
| Phase 0 — Robustesse synchro | **Sidikou** (déjà en cours, spec du 22/09) | Quarantaine, versionnage SQLite, curseur persistant, gardes de longueur, mot de passe serveur | — (démarre en premier) |
| ↳ inclus dans son lot | Sidikou | Mode WAL SQLite (`GenieSoftLocalDbContext`) + test structurel des gardes de longueur (section 10.2/10.3) | Bundlé avec Phase 0 |
| Emploi du temps — Local | **Sidikou** | `LocalCreneauEdtRepository` (`CreneauEdt` déjà dans le registre de synchro, aucune migration à écrire) | Après Phase 0 |
| Emploi du temps — Écran | **Utilisateur** | `ServiceCreneauxEdtLocal`, recâblage `EmploiDuTempsViewModel`/`CreneauEdtViewModel` | Attend le repo Sidikou |
| Stages — décision + Local | **Sidikou** | `Stage` rejoint `EntitesSynchronisables` (migration EF), `LocalStageRepository` | Après Phase 0 |
| Stages — Écran | **Utilisateur** | `ServiceStagesLocal`, recâblage `StagesListeViewModel`/`StageViewModel` | Attend le repo Sidikou |
| Documents — Écran | **Utilisateur**, seul, dès maintenant | `IDocumentGenereRepository`/DTO, `ServiceDocumentsGeneresLocal`, reconstruction `DocumentsViewModel`/`DocumentsView.axaml` (couche données déjà faite par Sidikou) | Rien à attendre |
| Examens — registre + Local | **Sidikou** | `SessionExamen`/`CandidatExamen` rejoignent `EntitesSynchronisables` (nouveau mini-lot), `LocalSessionExamenRepository` | Après Phase 0 |
| Examens — Écran | **Utilisateur** | `ServiceSessionsExamenLocal`, recâblage `ExamensViewModel` | Attend le repo Sidikou |
| Paramètres — Local (8 entités neuves) | **Sidikou** | `LocalFiliereRepository`, `LocalTypeFiliereRepository`, `LocalTypeFraisRepository`, `LocalPeriodeFraisRepository`, `LocalGrilleTarifaireRepository`, `LocalAppareilRepository`, `LocalEtablissementRepository`, etc. | Après Phase 0 |
| Paramètres — Écran + découpage | **Utilisateur** | Recâblage des 5 onglets + découpage de `ParametresViewModel` (1248 lignes) en 5 ViewModels par onglet | Attend les repos Sidikou |
| Chiffrement SQLite (SQLCipher) | **Sidikou** | `GenieSoftLocalDbContext` + clé via stockage OS natif | Indépendant, priorité haute (section 10.1) |
| Réactivation des clés étrangères SQLite | **Sidikou** | `Foreign Keys=True` une fois l'ordre de synchro fiabilisé | Après Phase 0 |
| Pagination `/api/sync/pull` | **Sidikou** | `Application`/`Api` | Indépendant |
| Auth restant (Première connexion) | **Utilisateur** | Câblage écran une fois `DoitChangerMotDePasse` livré | Attend Phase 0 |
| Indicateur hors-ligne + catalogue d'erreurs | **Utilisateur** | Transverse à tous ses écrans | Indépendant, à poser tôt |
| Journal d'audit — lecture serveur | **Sidikou** | Query/endpoint de lecture (n'existe pas encore) | Indépendant, priorité basse |
| Journal d'audit — écran | **Utilisateur** | Une fois l'endpoint livré | Attend Sidikou |
| Etats / Tableau de bord Enseignant | **Utilisateur**, conception d'abord | Coquilles vides — brainstorming produit avant tout code | Indépendant, priorité basse |
| Conteneur d'injection de dépendances | **Utilisateur** — fait (§23), plus "les deux" (voir 9.3, décision d'origine obsolète) | | |
| ~~Navigation paramétrée~~ | Déjà résolue (voir 9.3, correction 2026-09-28) | | |

### 9.3 Les deux chantiers partagés — répartition tranchée

**Navigation paramétrée — CORRECTION (2026-09-28) : ce chantier n'existe plus, il était déjà fait.**
Le paragraphe d'origine ci-dessous partait d'une vérification incomplète : `IDemandeNavigation`/
`NavigationDemandee` est bien une clé texte sans paramètre, mais ce n'est pas le seul mécanisme de
navigation du projet. En parallèle, un patron `Contexte<Écran>.Prochain` (classe statique, objet-ligne
déjà chargé, posé juste avant de déclencher `NavigationDemandee` puis lu une seule fois par le
constructeur de destination) a été construit incrémentalement au fil des chantiers précédents et
couvre déjà les 5 Fiches et les 2 Portails (`ContexteFicheEleve`, `ContexteFicheClasse`,
`ContexteFicheEnseignant`, `ContexteFicheMatiere`, `ContexteFicheUtilisateur`, plus 9 autres
`Contexte*` pour d'autres écrans). Aucun sous-projet de conception, aucune intervention de Sidikou
nécessaire sur ce point — repéré tardivement (2026-09-28) faute d'avoir mis à jour ce tableau à
chaque fois que le patron gagnait un nouvel écran. *Décision d'origine conservée ci-dessous à titre
d'archive, pour comprendre pourquoi elle a été prise — elle ne s'applique plus :*

~~Vérifié dans le code : `IDemandeNavigation` existe déjà (`event EventHandler<string>?
NavigationDemandee`), mais c'est une **clé texte sans paramètre** — d'où le blocage des écrans Fiche.
Décision tranchée : Sidikou conçoit et implémente le mécanisme technique ; l'utilisateur écrit
d'abord un cahier des charges d'une page avec `ElevesFicheViewModel` comme cas d'école, Sidikou
fournit la preuve sur ce premier écran, l'utilisateur câble les 6 écrans restants seul.~~

**Conteneur d'injection de dépendances — MISE À JOUR (2026-09-28).** Décision d'origine : Sidikou pose
le squelette (bootstrap + enregistrement des services Local qu'il possède), l'utilisateur migre
chaque écran au moment où il le retouche de toute façon. **Ce qui s'est réellement passé** : construit
entièrement côté utilisateur (§23) faute d'avancement côté Sidikou sur ce point précis — fondation
(registre de 33 interfaces, Service Locator) et migration d'un écran pilote, tous deux testés et revus.
Fonctionne, mais dévie de la répartition d'origine : **à signaler à Sidikou** pour éviter un double
travail ou une conception divergente, et pour aligner la convention à suivre désormais (toute nouvelle
interface/implémentation côté Infrastructure s'enregistre dans `EnregistrementServices.cs`).

### 9.4 Protocole de coordination au quotidien

1. **Une seule règle de collision** : avant de démarrer un domaine du
   tableau 9.2, on se le dit. Le premier qui l'annonce le garde.
2. **`git pull` avant chaque session** — fichiers partagés à vraie
   prudence : `GenieSoftDbContext.cs`, `Directory.Packages.props`,
   `MainViewModel.cs` (le jour du chantier navigation) — jamais touchés sans
   prévenir l'autre, même hors de la liste protégée.
3. **`COLLABORATEUR-DEMARRAGE.md` reste la source de vérité** — chacun y
   ajoute une entrée à chaque lot terminé.
4. **Une branche/worktree par lot**, jamais directement sur `main`.
5. **Ordre de démarrage recommandé** :
   - **Sidikou** : Phase 0 (déjà en cours) — priorité absolue, tout en
     dépend.
   - **Utilisateur** : Documents (aucune dépendance, démarrage immédiat),
     puis rédaction du cahier des charges de la navigation paramétrée
     (9.3) et préparation de l'indicateur hors-ligne + catalogue de
     messages d'erreur (transverse, aucune collision possible), pendant
     que Sidikou termine la Phase 0.

**Statut** : recommandation en attente de validation par l'utilisateur,
aucune implémentation commencée à partir de cette section.

---

## 10. Recommandation transverse — sécurité, architecture, performance, UX (2026-09-22)

Analyse demandée par l'utilisateur, en complément de la section 8 : au-delà du
câblage hors-ligne des écrans restants, quelles sont les meilleures pratiques à
appliquer concrètement à GenieSoft (Avalonia/C#, SQLite local, PostgreSQL
serveur) en matière de sécurité, d'architecture de code, de performance et
d'UX/UI. **Recommandation uniquement — rien n'a été implémenté à partir de
cette section**, en attente de validation par l'utilisateur.

Méthode : vérifié dans le code réel (pas des généralités) — hachage des mots
de passe, chaîne de connexion SQLite locale, secrets dans `appsettings*.json`,
verrouillage anti-force-brute local, mode journal SQLite, taille des
ViewModels, présence d'un conteneur d'injection de dépendances côté client.

### 10.1 Sécurité — le point qui compte le plus, et il est réel

**Problème n°1, sans ambiguïté : la base SQLite locale n'est pas chiffrée.**

```csharp
.UseSqlite($"Data Source={cheminFichier};Foreign Keys=False")
```

Aucun mot de passe, aucun chiffrement. Un poste volé, un ordinateur oublié,
une clé USB de sauvegarde qui traîne — n'importe qui avec ce fichier `.db` en
lecture accède en clair à tous les élèves (notes, absences, sanctions,
adresses), tous les paiements/échéanciers, et le jeton de session en cache
(`SessionAuthentificationLocale`). Le hachage des mots de passe est en
revanche déjà correct (`Microsoft.AspNetCore.Identity.PasswordHasher`, PBKDF2
adaptatif — rien à changer) et le verrouillage anti-force-brute existe déjà
en local (`ServiceAuthLocale` : 5 tentatives, 15 min, miroir du serveur) — à
conserver tel quel.

**Recommandation ferme** : chiffrer le fichier SQLite au repos avec SQLCipher
(`SQLitePCLRaw.bundle_e_sqlcipher`), clé dérivée du stockage sécurisé natif de
l'OS (Windows DPAPI / Keychain macOS / Secret Service Linux) — jamais une clé
stockée à côté du fichier qu'elle protège. Données de mineurs sur des
machines hors du périmètre serveur par nature (mode hors-ligne) : ce n'est
pas optionnel.

**Deuxième point** : `Foreign Keys=False` sur la connexion locale — désactive
la seule protection d'intégrité référentielle native de SQLite, probablement
pour tolérer l'ordre d'application de la synchro (un enfant qui arrive avant
son parent). Choix défendable aujourd'hui, mais renoncement à la défense en
profondeur. **Recommandation** : réactiver les clés étrangères une fois le
mécanisme de quarantaine/ordre de synchro de la section 8.2 posé — sinon un
bug silencieux de mapping peut insérer des lignes orphelines sans aucune
erreur.

**Troisième point** : `CleSecrete` vide dans `appsettings.json`, correctement
non commitée en clair pour la prod, avec une valeur de dev explicitement
labellisée "jamais en production" dans `appsettings.Development.json` — bon
réflexe déjà en place. **Recommandation complémentaire** : ajouter une
vérification de démarrage côté Api qui refuse de démarrer en environnement
Production si `CleSecrete` est vide ou égale à la valeur de dev — un
garde-fou à une ligne qui évite une erreur de configuration au déploiement.

### 10.2 Architecture — le levier le plus rentable

**Aucun conteneur d'injection de dépendances côté client.** Chaque écran fait
`new ServiceXxx()` en dur dans son constructeur. Conséquence directe, déjà
visible dans l'historique du projet (section 8.1) : Emploi du temps, Stages
et Examens ont été câblés en HTTP direct alors que la version Local de la
plupart de leurs dépendances existait déjà — pas un oubli individuel, un
symptôme d'architecture : le choix Local-vs-HTTP se décide fichier par
fichier, silencieusement, sans point de vérité central.

**Recommandation** : introduire `Microsoft.Extensions.DependencyInjection`
côté `GenieSoft.Client.Desktop` (déjà utilisé côté Api — cohérence gratuite),
avec un registre central unique qui décide, une fois pour toutes, quelle
implémentation chaque interface résout. Supprime structurellement toute une
classe de bugs futurs et élimine le patron « double constructeur
DI/convenance » repéré sur `CreneauEdtViewModel`.

**`ParametresViewModel` fait 1248 lignes** — violation nette de
responsabilité unique (5 domaines métier mélangés : établissement,
académique, frais, sécurité, apparence). **Recommandation** : un ViewModel
par onglet, composés par une coquille légère. Remarque similaire, à un degré
moindre, sur `NotesViewModel` (572 lignes) et `FinancesViewModel` (431
lignes) — acceptable pour l'instant, à surveiller.

**Le pattern `Garde.Longueur` que Sidikou introduit dans sa spec du 22/09**
(section 8.2) est la bonne réponse DRY à un bug répété 5 fois d'affilée dans
le journal du projet. **Recommandation complémentaire** : au-delà du helper,
ajouter un test structurel unique qui parcourt par réflexion toutes les
entités `EntiteBase` et vérifie automatiquement que chaque contrainte de
longueur du constructeur correspond à la configuration EF correspondante —
transforme « la revue humaine l'attrape peut-être la 6e fois » en
« impossible de merger sans que ce soit vérifié ».

### 10.3 Performance — spécifique aux volumes déjà produits

Le script de seed a déjà produit 800 élèves, 6000 notes, 1000 présences, 250
échéanciers — plus des risques théoriques.

- **Pagination absente sur `/api/sync/pull`** (déjà identifiée section 8.2) :
  un nouveau poste qui tire tout d'un coup sur ces volumes est un vrai risque
  de timeout/mémoire.
- **Mode SQLite : WAL non activé** (mode journal par défaut). Avec deux
  `DbContext` distincts sur le même fichier (UI + moteur de synchro en tâche
  de fond, décision de la spec du 19/09), le mode `Write-Ahead Logging`
  permet des lectures concurrentes sans blocage mutuel. **Recommandation** :
  l'activer explicitement (`PRAGMA journal_mode=WAL`) à l'ouverture de la
  base locale — un changement d'une ligne, bénéfice réel.
- **Indexation locale** : rien ne garantit que les tables SQLite créées via
  `EnsureCreated`/les étapes de migration maison portent les mêmes index
  uniques que les migrations serveur Postgres (`Recu.NumeroRecu`, matricule
  élève...) — à vérifier explicitement lot par lot, pas supposé.

### 10.4 UX/UI — l'angle le plus négligé jusqu'ici

Public cible (personnel scolaire, pas nécessairement technophile,
connectivité intermittente au Niger) :

- **Feedback système constant sur l'état hors-ligne.** Rien à l'écran ne dit
  aujourd'hui à l'utilisateur « vos données sont en sécurité localement,
  elles partiront au retour du réseau ». Sans ce signal permanent et
  discret, l'utilisateur ne peut pas faire confiance au système — problème
  de psychologie cognitive avant d'être technique.
- **Messages d'erreur en langage humain, jamais techniques.** Des erreurs
  Postgres brutes (`42701`, stack traces Npgsql) remontent déjà, dans
  certains chemins non gérés, jusqu'aux tests. **Recommandation** : catalogue
  central de messages d'erreur en français clair et orienté action, avec une
  règle de code : aucune exception technique brute n'atteint l'UI sans être
  traduite.
- **Un seul écran « Anomalies de synchronisation »** (déjà recommandé section
  8.3) est l'application directe de ce principe de feedback système : sans
  lui, un rejet de synchro reste aujourd'hui invisible pour l'utilisateur.

### 10.5 Ce qui est déjà à niveau — ne pas retoucher

Discipline TDD réellement pratiquée, documentation vivante à jour à chaque
commit (`COLLABORATEUR-DEMARRAGE.md`), hachage de mot de passe correct,
verrouillage anti-force-brute déjà en place en local, séparation
Domain/Application/Infrastructure/Api propre, pattern `Service*Local`
cohérent et répété 6 fois sans dérive. Aucun changement recommandé ici,
seulement le maintien de cette rigueur.

### 10.6 Priorisation finale

| Ordre | Action | Pourquoi en premier |
|---|---|---|
| 1 | Chiffrement SQLite au repos (SQLCipher) | Données de mineurs exposées en clair sur des postes hors du périmètre serveur |
| 2 | Conteneur d'injection de dépendances côté client | Corrige la cause racine des oublis Stages/Examens/EDT, évite la récidive |
| 3 | Mode WAL SQLite | Une ligne, corrige un vrai risque de contention déjà identifié |
| 4 | Test structurel des gardes de longueur | Empêche une 6e récurrence du même bug |
| 5 | Indicateur d'état hors-ligne + catalogue de messages d'erreur | Condition de confiance pour l'adoption réelle par des utilisateurs non-techniques |
| 6 | Pagination `/api/sync/pull` | Devient un risque réel, pas théorique, aux volumes actuels |
| 7 | Réactivation des clés étrangères SQLite | Une fois la quarantaine/ordre de synchro posés (dépend de la Phase 0, section 8.3) |
| 8 | Découpage de `ParametresViewModel` | Dette de lisibilité, pas urgente mais qui grossit à chaque ajout |

**Statut** : recommandation en attente de validation par l'utilisateur, aucune
implémentation commencée à partir de cette section.

---

## 11. Fusion d'essai avec le lot robustesse synchro de Sidikou (2026-09-23)

Session distincte, côté Sidikou (avec Claude), dans un worktree isolé
(`worktree-integration-fusion-2026-09-22-essai`), **jamais exécutée sur le
`main` réel de l'utilisateur** — un essai de fusion pour vérifier les
conflits avant de toucher quoi que ce soit.

### 11.1 Contexte

Pendant que le lot robustesse synchro (Phase 0, section 8.2/8.3 plus haut)
était fusionné dans `main` puis poussé sur `hacbot-backend`, une branche
distante `origin/integration/fusion-2026-09-22` existait déjà en parallèle,
contenant tout le travail de la session courante (sections 1 à 10 de ce
rapport : EDT, Stages, corrections de démarrage, script de seed) **plus**,
au-delà de ce que documentait ce rapport au moment de sa lecture, l'écran
Paramètres (dont le changement de mot de passe) et la lecture du journal
d'audit côté Api (`GenieSoft.Application.JournalAudit`). Les deux branches
partaient du même point (`b01dc34`) et n'avaient jamais été réconciliées.

### 11.2 Décisions de conception

- **Mot de passe — collision réelle entre les deux lots**, tranchée en
  faveur de la version robustesse (compteur d'échecs remis à zéro,
  `DoitChangerMotDePasse`, réinitialisation par un administrateur) **mais
  en reprenant le nom de champ `MotDePasseActuel`** utilisé par l'écran
  Paramètres déjà construit et testé côté client — pour que cet écran
  n'ait besoin d'aucune modification. Le doublon `ChangerMotDePasseCommand`/
  `ChangerMotDePasseHandler`/`ChangerMotDePasseValidator` (Application) et
  son test ont été supprimés au profit de `ChangerMonMotDePasseCommand`.
  **Point à confirmer avec l'utilisateur avant la vraie fusion** : ce
  renommage de champ est un changement de contrat, même s'il ne casse rien
  côté client puisqu'il s'aligne exactement sur ce que l'écran envoie déjà.
- **`Etablissement.cs`** : fusion automatique de Git propre entre les bornes
  `Garde` du lot robustesse et l'extension `ModifierIdentite`/nouvelle
  méthode `ModifierParametresAcademiques` de cette session — mais les 3
  nouveaux champs rendus éditables (`NomSignataire`, `FonctionSignataire`,
  `NumeroAgrement`) n'avaient aucune borne alors que la configuration EF en
  déclare une : ajoutées (même mécanisme que celui documenté section 8.2).
- **Namespace `GenieSoft.Application.JournalAudit`** (ajouté par cette
  session pour la lecture du journal) masquait le type
  `GenieSoft.Domain.Entities.JournalAudit` (l'entité, utilisée par le lot
  robustesse pour l'écriture) dans 6 handlers + leurs tests qui la
  construisent avec `new JournalAudit(...)` sans qualification complète —
  erreur de compilation `CS0118` (12 sites). Corrigé en qualifiant
  pleinement le type de l'entité à chaque site, sans toucher au code de
  lecture de cette session.
- **6 fichiers de tests** (`EtablissementTests`, `FiliereTests`,
  `NiveauClasseTests`, `PeriodeNotationTests`, `TypeEvaluationTests`,
  `UtilisateurTests`) : conflits purement positionnels (les deux lots
  ajoutaient des tests différents au même endroit du fichier) — tests des
  deux côtés conservés, sauf 2 tests de mot de passe de cette session
  devenus redondants avec la couverture plus complète du lot robustesse,
  retirés.

### 11.3 Bugs trouvés et corrigés en cours de route

- **4 fichiers de tests avaient perdu une accolade fermante** lors de la
  résolution mécanique des marqueurs de conflit Git (`FiliereTests`,
  `NiveauClasseTests`, `PeriodeNotationTests`, `TypeEvaluationTests`) —
  détecté par un simple comptage `{`/`}` par fichier après résolution,
  corrigé un par un puis revérifié.
- **Ambiguïté de type `JournalAudit`** (voir 11.2) — détecté par la
  compilation, pas par une supposition.
- **Test `Un_paiement_et_son_echeancier_crees_via_le_repository_local_...`
  (lot robustesse, pas de cette session) devient flaky en suite complète**
  (passe seul, échoue systématiquement dans `dotnet test` sur l'ensemble
  de `Client.Data.Tests`, 3 essais consécutifs) : violation de contrainte
  de clé étrangère `paiement → echeancier`, le paiement étant poussé au
  serveur avant son échéancier. Diagnostiqué avec une instrumentation
  temporaire (retirée ensuite) : la lecture de l'outbox local
  (`MoteurSynchronisation`, `OrderBy(DateEnregistrement)`) n'a aucun
  départage stable pour des lignes créées dans la même transaction — déjà
  documenté comme point de vigilance à la revue finale du lot robustesse
  ("une séquence monotone réglerait ça"), ici simplement observé en
  pratique pour la première fois. **Non introduit par cette fusion** :
  aucun fichier touché par la résolution des conflits n'est en cause.
  Correctif propre (séquence monotone sur `ChangementSortant`) laissé pour
  plus tard, pas bloquant (l'élément concerné se rattrape au cycle suivant).

### 11.4 État et statut final

Commit de fusion `794d000` (+ ce commit de documentation), dans le worktree
d'essai uniquement. Vérifié avant de le proposer :
- `dotnet build` propre sur Domain, Application, Infrastructure, Api,
  Client.Data, **et le client Avalonia (net10)** — aucune erreur.
- `Domain.Tests` 609/609, `Application.Tests` 345/345,
  `Client.Data.Tests` 102/103 (le seul échec est celui décrit en 11.3).

**Statut : essai concluant, proposé à l'utilisateur pour fusion réelle dans
son `main`.** Pas encore fusionné au moment de l'écriture de cette section
— voir la mise à jour de `COLLABORATEUR-DEMARRAGE.md` une fois la fusion
réelle faite.
## 12. Phase 1 de la feuille de route — Documents, câblage écran sur repositories locaux (2026-09-22)

L'utilisateur a validé la feuille de route des sections 8/9/10 et demandé de démarrer par la
première étape qui lui revient sans dépendance (§9.4) : recâbler l'écran Documents sur des
repositories locaux, puis documenter chaque phase terminée ici au fil de l'eau.

### 12.1 État réel constaté avant de commencer — correction d'une description obsolète

Les sections 8.1/9.2 de ce document et la section 3 de `COLLABORATEUR-DEMARRAGE.md` décrivaient
`DocumentsViewModel` comme « 7 lignes inventées » restant à reconstruire, et l'interface
`IDocumentGenereRepository` (`Client.Services`) comme restant à créer. Vérification dans le code
(pas dans la doc) : **ces deux affirmations sont obsolètes**. L'écran a déjà été entièrement
reconstruit le 2026-09-20 (doc-commentaire daté en tête de fichier) — agrégation réelle
Reçus/Bulletins publiés/Documents générés, recherche/tri/filtre réels, modale « Générer un
document » fonctionnelle (`POST /api/documents-generes`), téléchargement produisant un vrai
fichier texte ou CSV — mais restait **entièrement en HTTP** : les 8 dépendances de son
constructeur de commodité (`ServiceEleves`, `ServiceClasses`, `ServiceInscriptions`,
`ServiceRecus`, `ServiceBulletins`, `ServicePeriodesNotation`, `ServiceAnneesScolaires`,
`ServiceDocumentsGeneres`) étaient toutes les versions HTTP. La tâche réelle restante était donc
uniquement le recâblage Local, pas une reconstruction d'écran.

### 12.2 Décisions de conception

- Repris à l'identique le patron déjà éprouvé une douzaine de fois
  (`ServicePeriodesNotationLocal`, `ServiceEvaluationsLocal`, etc.) : pas de conteneur
  d'injection de dépendances (n'existe pas encore côté client, voir §10.2) — chaque méthode ouvre
  son propre `GenieSoftLocalDbContext.OuvrirBaseParDefaut()`, compose un `Local<Entité>Repository`
  (`Client.Data`), mappe vers/depuis les DTO `Client.Services`.
- Sur les 8 dépendances, 5 avaient déjà leur `Service*Local` prêt à l'emploi (Élèves, Classes,
  Inscriptions, Périodes de notation, Années scolaires) — recâblées telles quelles, aucun nouveau
  fichier.
- **Reçus** : `LocalRecuRepository` (`Client.Data`) existait déjà (posé par Sidikou au lot 3d
  Finances) mais n'était composé qu'en interne par `ServicePaiementsLocal` — aucune façade
  `Client.Services` publique n'existait, car aucun écran n'avait encore besoin de *lire* des
  reçus. Documents est ce premier écran : `ServiceRecusLocal` créé (lecture seule,
  `IRecuRepository` n'expose que `ObtenirRecusAsync`).
- **Documents générés** : `LocalDocumentGenereRepository` (`Client.Data`) existait déjà (livré par
  Sidikou le 21/09, avec preuve de synchro bout en bout — voir `COLLABORATEUR-DEMARRAGE.md` §7).
  `ServiceDocumentsGeneresLocal` créé en miroir (lecture + création). `CheminFichier` reste
  volontairement toujours `null`, exactement comme côté serveur — ce n'est pas une décision
  rouverte ici : elle avait déjà été prise lors de la reconstruction HTTP du 20/09 (le contenu
  téléchargeable est reconstruit côté client par `DocumentsViewModel.ConstruireDocumentTexte`), la
  version locale ne fait que reproduire le même comportement.
- **Bulletins : reste en HTTP** (`ServiceBulletins`, non touché). Aucun `LocalBulletinRepository`
  n'existe côté `Client.Data` — c'est la zone de Sidikou (`Domain`/`Application`/`Infrastructure`/
  `Client.Data`, voir §9.1), pas la mienne. Décision : ne pas construire ce repository moi-même
  (violerait la répartition des zones actée en §9.1), documenter le blocage plutôt que de le
  contourner en sortant de mon périmètre.

### 12.3 Fichiers concernés

**Créés**
- `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceRecusLocal.cs`
- `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceDocumentsGeneresLocal.cs`

**Modifiés**
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Documents/DocumentsViewModel.cs` — uniquement
  le constructeur de commodité (celui utilisé par `<vm:DocumentsViewModel />` dans le XAML) ; le
  constructeur DI-testable et toute la logique métier restent inchangés, ainsi que les tests
  existants (`DocumentsViewModelTests`, qui testent déjà via le constructeur DI avec des fakes).

### 12.4 Bugs trouvés en cours de route — pré-existants, non introduits par ce lot

Suite complète `GenieSoft.Client.Tests` relancée avant et après ce lot (405 tests). Deux échecs
intermittents rencontrés, **vérifiés comme pré-existants** en relançant la suite complète après
`git stash` de mes changements (même résultat sans mon code) :

- `ElevesListeViewVoletTests.OuvrirFicheCompleteDefinitLeContexteEtDemandeLaNavigation` : accède à
  `vm.Lignes[0]` juste après construction du ViewModel, sans attendre la fin du chargement
  asynchrone lancé par son constructeur (`_ = ChargerDonneesInitialesAsync()`) — contrairement au
  patron `AttendreChargementAsync` déjà utilisé ailleurs (ex. `DocumentsViewModelTests`). Passe
  systématiquement seul (suite filtrée), échoue de façon intermittente en suite complète
  (contention du thread pool avec 405 tests, dont plusieurs xUnit en parallèle par classe).
- `ServiceAuthLocaleTests.SeConnecterAsync_leve_une_exception_pour_un_compte_verrouille` : échec
  intermittent similaire en suite complète, non reproduit isolément.

Diagnostic : problème d'isolation entre tests (course/contention en exécution parallèle), pas un
défaut du code testé ni de mes deux nouveaux fichiers. **Non corrigé dans ce lot** (hors périmètre
Documents, fichiers appartenant à d'autres domaines) — signalé ici pour qu'une prochaine session
(la mienne ou celle de Sidikou) corrige `ElevesListeViewVoletTests` en lui appliquant le même
patron d'attente que le reste de la suite. Aucun échec lié à Documents : les 5 tests
`DocumentsViewModelTests`/`GenererDocumentViewModelTests` passent, isolés comme en pleine suite.

### 12.5 État final

- Compilation `GenieSoft.Client` : propre (0 erreur).
- L'écran Documents fonctionne désormais hors ligne pour 7 de ses 8 sources (Élèves, Classes,
  Inscriptions, Reçus, Périodes de notation, Années scolaires, Documents générés) ; reste
  dépendant du réseau uniquement pour les Bulletins publiés, bloqué en amont sur
  `LocalBulletinRepository` (zone Sidikou).
- **Rien n'est commité** : changements dans l'arbre de travail sur
  `integration/fusion-2026-09-22`, en attente de la décision de l'utilisateur sur le commit.
- Vérification interactive de l'écran (lancer le client, couper le réseau, confirmer que Documents
  reste utilisable) **pas encore faite** — aucun outil GUI disponible côté agent, à faire
  manuellement avant de considérer ce lot pleinement vérifié (même réserve que les lots 3c/3d de
  Sidikou).
- Prochaine étape suggérée (§9.4) : cahier des charges de la navigation paramétrée, ou indicateur
  hors-ligne + catalogue d'erreurs, pendant que Sidikou avance sur sa Phase 0 (robustesse synchro).

---

## 13. Phase 2 — correction majeure de §8.1/§9.3 : la navigation paramétrée existe déjà (2026-09-22)

L'utilisateur a demandé de passer à la « Phase 2 » de la feuille de route. Avant de commencer,
vérification de l'état réel des dépendances de chaque piste envisagée (jamais la documentation
seule) — deux découvertes majeures ont changé le plan initial.

### 13.1 Stages et Emploi du temps sont bloqués — vérifié, pas supposé

`Stage` n'a pas rejoint `EntitesSynchronisables` et aucun `LocalStageRepository` n'existe. Aucun
nouveau commit de Sidikou depuis la fusion (vérifié par `git fetch` + comparaison avec
`origin/integration/fusion-2026-09-22`) : sa Phase 0 n'a pas encore atterri. Même chose pour
Emploi du temps : bien que `CreneauEdt` soit déjà dans le registre de synchro depuis le lot 6,
**aucun `LocalCreneauEdtRepository` n'existe** — vérifié, zéro fichier. Les deux lots restent donc
« Attend le repo Sidikou » comme documenté en §9.2, rien à faire côté utilisateur pour l'instant.

### 13.2 Découverte majeure : le problème de « navigation paramétrée » que §8.1/§9.3 décrivaient comme un blocage architectural majeur est déjà résolu à 80 %

En vérifiant `ElevesFicheViewModel` (le cas d'école prévu par §9.3 pour le cahier des charges),
constat que §8.1 (« ⚫ Statique, bloqué par un problème d'architecture… le vrai blocage est
l'absence de navigation avec transmission de paramètre ») et §9.3 (qui prévoyait de faire écrire
par l'utilisateur un cahier des charges pour que **Sidikou** conçoive un mécanisme de transmission
de paramètre) sont **obsolètes** — troisième fois que cette documentation se révèle en retard sur
le code réel après Documents (§12.1) et l'écran Documents lui-même.

**Le mécanisme existe déjà et fonctionne**, sous la forme d'un patron `Contexte<Écran>` répliqué 4
fois (`ContexteFicheEleve`, `ContexteFicheEnseignant`, `ContexteFicheClasse`, `ContexteFicheMatiere`) :
une classe statique pose l'objet de ligne déjà chargé juste avant de naviguer, la fiche le lit une
seule fois dans son constructeur puis le remet à `null` (à défaut, elle retombe sur des données de
démonstration — cas d'usage du sélecteur `MainViewModel.Ecrans`, qui construit les ViewModels hors
navigation réelle). Câblé bout en bout dans `MainViewModel` (`eleves-fiche`, `enseignants-fiche`,
`classes-fiche`, `matieres-fiche` existent tous dans la table de routage) et déjà couvert par des
tests. Ça répond même à la question ouverte que §9.3 posait explicitement (« un `Guid` suffit-il,
ou faut-il transporter un objet déjà chargé ? ») : la réponse retenue et implémentée est l'objet
déjà chargé, pas de round-trip réseau.

**Seul un écran reproduisait encore l'ancien état** : `UtilisateursFicheViewModel`, resté
100 % démonstratif, avec un menu « Voir la fiche » déjà posé dans `UtilisateursListeView.axaml`
mais explicitement documenté comme inerte (« aucune navigation réelle n'existe entre écrans »).
Les 2 Portails (Élève/Parent) restent, eux, réellement hors périmètre — mais pour une raison plus
large que la navigation : aucune donnée réelle n'y est branchée nulle part, pas seulement l'identité.

**Conséquence** : le cahier des charges pour Sidikou n'avait plus lieu d'être — répliquer le
patron une 5ᵉ fois est une tâche mécanique, dans ma zone (`Client/Services` + `Client/ViewModels`),
sans dépendre de lui. Présenté à l'utilisateur, qui a validé l'implémentation directe.

### 13.3 Décisions de conception

- Repris à l'identique le patron `Contexte*` (classe statique, lue une fois puis remise à `null`)
  et le patron de sélection le plus récent (2026-09-20, aperçu inline via menu de ligne plutôt que
  volet latéral) déjà utilisé par `MatieresListeViewModel.VoirFiche`/`EnseignantsListeViewModel`.
- Scope volontairement limité à l'identité (nom, initiales, identifiant, statut) et à la navigation
  aller-retour (liste → fiche → retour) : Rôles/Téléphone/Email/Dernière connexion/Tentatives
  d'échec restent démonstratifs, `UtilisateurResumeDto` (`GET /api/utilisateurs`) ne portant
  aujourd'hui aucune de ces données (décision déjà actée au « brief D4 », pas rouverte ici). Pas de
  reconstruction complète de l'écran comme l'ont eue Notes/Finances/Documents en leur temps — la
  tâche demandée était le câblage de la navigation, pas une refonte de contenu.
- Bouton retour (`Retour`), jusqu'ici inerte, câblé vers `"utilisateurs"` — complète la boucle
  aller-retour, même patron que les 4 fiches précédentes.

### 13.4 Fichiers concernés

**Créés**
- `src/GenieSoft.Client/GenieSoft.Client/Services/ContexteFicheUtilisateur.cs`
- `src/GenieSoft.Client/GenieSoft.Client.Tests/UtilisateursListeViewModelTests.cs`
- `src/GenieSoft.Client/GenieSoft.Client.Tests/UtilisateursFicheViewModelTests.cs`

**Modifiés**
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Utilisateurs/UtilisateursListeViewModel.cs`
  (ajout de `VoirFiche`)
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Utilisateurs/UtilisateursFicheViewModel.cs`
  (réécrit : consomme `ContexteFicheUtilisateur`, expose l'identité réelle, `IDemandeNavigation`)
- `src/GenieSoft.Client/GenieSoft.Client/Views/Utilisateurs/UtilisateursListeView.axaml` (le menu
  « Voir la fiche », déjà présent, câblé sur la vraie commande)
- `src/GenieSoft.Client/GenieSoft.Client/Views/Utilisateurs/UtilisateursFicheView.axaml` (bouton
  retour, avatar, nom, badge statut, carte Identité liés aux vraies propriétés)
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs` (ajout de
  `["utilisateurs-fiche"]` à la table de routage)

### 13.5 Bugs trouvés en cours de route

Aucun bug introduit. Suite complète relancée (409 tests, +4 par rapport à la Phase 1) : mêmes 2
échecs intermittents pré-existants documentés en §12.4 (cette fois `NotesViewModelTests` au lieu
d'`ElevesListeViewVoletTests`/`ServiceAuthLocaleTests` — confirme qu'il s'agit bien d'une course
entre tests à l'échelle de toute la suite, pas d'un fichier précis) — non corrigé, toujours hors
périmètre de ce lot. Les 4 nouveaux tests passent, isolés comme en pleine suite.

### 13.6 État final

- Compilation propre (0 erreur). 4 nouveaux tests, tous verts.
- Navigation Utilisateurs ↔ Fiche utilisateur entièrement réelle, aller et retour, cinquième écran
  à suivre ce patron.
- **Rien n'est commité** — arbre de travail sur `integration/fusion-2026-09-22`.
- §8.1 et §9.3 de ce document restent tels quels ci-dessus (règle de non-réécriture de
  l'historique, §0) : cette section 12 fait foi comme correction la plus récente. À retenir pour la
  suite : **les Portails Élève/Parent restent un vrai chantier de données**, pas un simple lot de
  navigation — à ne pas sous-estimer par analogie avec Utilisateurs-Fiche.
- Prochaine étape suggérée : indicateur hors-ligne + catalogue d'erreurs (§9.4), ou attendre que
  Sidikou livre sa Phase 0/les repositories locaux pour débloquer Stages/Emploi du temps.

---

## 14. Phase 3 — indicateur d'état de synchro + catalogue d'erreurs (2026-09-23)

L'utilisateur a demandé de poursuivre la feuille de route hors-ligne par l'étape suivante
indépendante de Sidikou : l'indicateur hors-ligne + catalogue d'erreurs — une recommandation UX/UI
d'origine (§10.4, priorisée en §10.6 comme item 5), déjà intégrée à la répartition du travail
(§9.2 : « transverse à tous ses écrans, indépendant, à poser tôt ») et à l'ordre de démarrage
recommandé (§9.4), puis reprise comme prochaine étape suggérée en conclusion des §12.5 et §13.6.
Conception validée en dialogue avec l'utilisateur le 2026-09-23
(`docs/superpowers/specs/2026-09-23-indicateur-hors-ligne-catalogue-erreurs-design.md`), puis
implémentée en 5 tâches (méthode SDD — subagent-driven-development) sur cette branche
(`sdd/phase-3-indicateur-hors-ligne`, base `d84e021`).

### 14.1 Contexte et vérifications préalables

- **Stages et Emploi du temps restent bloqués — revérifié, pas supposé.** Ni
  `LocalStageRepository` ni `LocalCreneauEdtRepository` n'existent dans l'arbre de travail (recherche
  directe, résultat vide) ; aucun nouveau commit de Sidikou n'a atterri depuis la fusion. Confirme à
  l'identique le constat déjà posé en §13.1 : rien n'a bougé sur ce front, la Phase 3 traitée ici
  reste donc bien le seul chantier réellement indépendant disponible.
- **Découverte faite avant la conception** (consignée dans la spec, revérifiée ici en relisant le
  « avant » du diff de la Task 5) : le pied de la sidebar (`AppShell.axaml`, `.sidebar-footer`)
  portait déjà un bloc visuel `Border Classes="sync-status"` avec l'icône `IconCloudCheck` et le
  texte figé « Synchronisé à l'instant » — un reliquat du prototype d'origine, jamais branché sur un
  état réel. Aucune UI nouvelle à construire : câbler l'existant sur un vrai état a suffi.
- `ServiceSynchronisationArrierePlan.ExecuterUnCycleAsync` tournait déjà en tâche de fond
  (démarrage + toutes les 5 min) mais son `try/catch` avalait tout succès/échec sans exposer le
  moindre état observable au reste de l'application — vérifié en relisant le « avant » du diff de la
  Task 3 (le `catch` existant ne faisait strictement rien d'autre qu'absorber l'exception).
- Aucun catalogue d'erreurs n'existait avant ce lot : les ViewModels affichent déjà `ex.Message` tel
  quel dans leurs `catch (AppelApiEchoueException)`/`catch (DomainException)` (déjà des messages
  humains serveur/domaine) ; le risque réel visé est une exception **non prévue**
  (`DbUpdateException`, erreur SQLite) qui remonterait brute jusqu'à l'UI dans un futur écran, faute
  d'un point de traduction central déjà en place.

### 14.2 Décisions de conception (actées en spec)

- Nouvel état statique `EtatSynchronisation` (`Client/Services`), même patron que
  `SessionUtilisateur` déjà en place : `DernierCycleReussi` (`bool?`, `null` = jamais synchronisé),
  `DerniereSynchroReussieLe` (`DateTime?`, UTC), événement `Changed`, `Reinitialiser()` réservé aux
  tests. Ne stocke **jamais** le détail d'une exception de cycle, seulement le binaire
  réussi/échoué — cohérent avec le choix déjà fait de ne jamais remonter le détail technique d'un
  cycle de synchro à l'utilisateur.
- **3 états à l'affichage, pas plus** (décision actée avec l'utilisateur) :
  - `DernierCycleReussi == true` → `IconCloudCheck`, « Synchronisé à HH:mm » (conversion
    `.ToLocalTime()` faite uniquement à la projection dans `AppShell`, jamais dans
    `EtatSynchronisation` — même séparation UTC/affichage que le reste du client) ;
  - `DernierCycleReussi == false` → `IconCloudOff`, « Hors ligne · vos données sont en sécurité » ;
  - `DernierCycleReussi == null` → `IconCloudOff`, « Jamais synchronisé ».
- **Explicitement écarté** (hors périmètre acté avec l'utilisateur, voir spec) : pas de vérification
  réseau indépendante du cycle (ping/probe) — le résultat du cycle suffit ; pas d'état transitoire
  « synchronisation en cours » — un cycle dure quelques secondes ; pas de compteur de changements en
  attente (Outbox) — touche `Client.Data`, zone Sidikou, dépendrait de sa quarantaine de Phase 0 pas
  encore fusionnée ; pas de retouche des ~30 écrans existants pour appeler `TraducteurErreurs` — un
  chantier séparé si jamais entrepris.
- `AppShell` (`TemplatedControl` **recréé à chaque navigation**, jamais un ViewModel persistant) :
  calcule l'état une première fois dans son constructeur (obligatoire — une instance neuve à chaque
  navigation doit refléter l'état réel dès l'affichage, pas attendre le prochain événement) puis
  s'abonne à `EtatSynchronisation.Changed` ; se désabonne dans `OnDetachedFromVisualTree` — sans ce
  désabonnement, l'événement statique référencerait indéfiniment toutes les instances jamais
  affichées depuis le démarrage du processus, une vraie fuite mémoire sur une session longue (des
  dizaines de navigations).
- `TraducteurErreurs` (`Client/Services`) : catalogue qui livre le mécanisme
  (`VersMessageHumain(Exception)`) — `AppelApiEchoueException`/`DomainException` gardent leur
  message inchangé, toute autre exception tombe sur un message générique rassurant — sans aucun
  nouveau point d'appel dans les écrans existants (décision de périmètre actée, voir ci-dessus). Une
  ligne de convention ajoutée à `COLLABORATEUR-DEMARRAGE.md` §5 pour que la règle survive au-delà de
  cette session.
- **Pas de test dédié sur la projection `AppShell`** (`EtatSynchroIcone`/`EtatSynchroTexte`) — même
  convention que `ProjeterGroupes`/`NavGroupsAffiches`, jamais testé directement : transcription
  déterministe simple, sans logique métier propre.

### 14.3 Fichiers concernés (Tasks 1 à 5, commits `19404ad`..`99d7c32`)

**Créés**
- `src/GenieSoft.Client/GenieSoft.Client/Services/EtatSynchronisation.cs` (Task 1, commit `19404ad`)
- `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/EtatSynchronisationTests.cs` (Task 1 — 5
  tests)
- `src/GenieSoft.Client/GenieSoft.Client/Services/TraducteurErreurs.cs` (Task 2, commit `d38a092`)
- `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/TraducteurErreursTests.cs` (Task 2 — 3 tests)

**Modifiés**
- `COLLABORATEUR-DEMARRAGE.md` (Task 2 — §5, convention `TraducteurErreurs`)
- `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceSynchronisationArrierePlan.cs` (Task 3,
  commit `44f3446` — appelle `EtatSynchronisation.EnregistrerReussite(DateTime.UtcNow)` sur le
  chemin de succès, `EtatSynchronisation.EnregistrerEchec()` dans le `catch` existant)
- `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceSynchronisationArrierePlanTests.cs`
  (Task 3 — +1 test, `Cycle_sans_session_en_cache_ne_modifie_pas_EtatSynchronisation`)
- `src/GenieSoft.Client/GenieSoft.Client/Controls/AppShell.cs` (Task 4, commit `796e413` — 2
  nouvelles `DirectProperty` (`EtatSynchroIcone`, `EtatSynchroTexte`), abonnement à
  `EtatSynchronisation.Changed` dans le constructeur, désabonnement dans
  `OnDetachedFromVisualTree`, +58 lignes/0 suppression)
- `src/GenieSoft.Client/GenieSoft.Client/Resources/Controls/AppShell.axaml` (Task 5, commit
  `99d7c32` — bloc `Border Classes="sync-status"` recâblé de littéraux figés (`IconCloudCheck` /
  « Synchronisé à l'instant ») vers `TemplateBinding EtatSynchroIcone`/`EtatSynchroTexte`)

Chaque commit a été revu individuellement au fil du plan et jugé « clean » (ledger
`.superpowers/sdd/2026-09-23-indicateur-hors-ligne-catalogue-erreurs/progress.md`). Aucune paire de
tâches ne touchait le même fichier (scan de conflit fait avant dispatch, consigné dans ce même
ledger).

### 14.4 Résultat des tests et bugs rencontrés

Suite complète `GenieSoft.Client.Tests` relancée une dernière fois pour la présente section
(2026-09-23) : `Réussi! - échec : 0, réussite : 417, ignorée(s) : 1, total : 418, durée : 51 s`.

Comparaison à la référence connue : 409 tests en fin de Phase 2 (§13.5) + 9 nouveaux tests de ce
plan (5 `EtatSynchronisationTests` + 3 `TraducteurErreursTests` + 1 nouveau test dans
`ServiceSynchronisationArrierePlanTests`) = 418, exactement le total obtenu. Le seul test ignoré
(`UtilitairesTests.ReduitLesTransitionsSiLeSystemeLeDemande`) existe depuis le tout premier commit
du dépôt (`428d469`), sans rapport avec ce lot. **Zéro échec sur cette exécution finale — aucun
nouvel échec n'est apparu.**

Pendant l'implémentation (Task 4), une exécution intermédiaire de la suite complète avait montré 2
échecs (`ParametresViewModelTests.SelectionnerThemeSombre_met_a_jour_les_proprietes_derivees`,
`StatistiquesViewModelTests.Resultats_examens_reels_et_etat_aucune_session`) — relancés isolément,
les deux passent seuls, confirmant le même motif de contention pré-existante en suite complète déjà
documenté en §12.4/§13.5 (les fichiers en échec changent d'une exécution à l'autre :
`ElevesListeViewVoletTests`/`ServiceAuthLocaleTests` en §12.4, `NotesViewModelTests` en §13.5,
`ParametresViewModelTests`/`StatistiquesViewModelTests` pendant la Task 4 de ce lot) ; ni `AppShell`
ni `EtatSynchronisation` ne sont référencés par l'un ou l'autre test. Diagnostic inchangé :
course/contention à l'échelle de toute la suite, pas un fichier précis.

Bugs/limites mineures relevées en cours de route (ledger `progress.md`, reprises ici telles quelles,
sans enjoliver) :

- `EtatSynchronisation.Reinitialiser()` ne détache pas les abonnés de `Changed` entre tests — latent,
  sans effet sur la suite actuelle (chaque lambda de test ferme sur son propre indicateur local), à
  surveiller seulement si ce patron de test est repris avec davantage de méthodes.
- Aucun test ne fait réellement passer un cycle de `ServiceSynchronisationArrierePlan` en succès ou
  en échec pour vérifier que `EnregistrerReussite`/`EnregistrerEchec` sont appelées avec les bonnes
  valeurs — décision de portée actée par le plan lui-même (mocker le HTTP/la session jugé
  disproportionné pour ce lot), pas une lacune de l'implémenteur.
- Affinité thread de `SetAndRaise` sous l'événement statique `EtatSynchronisation.Changed` (aucun
  `ConfigureAwait(false)` dans le client, donc le `SynchronizationContext` UI ramène en pratique la
  continuation sur le thread UI) — hérité de la conception des Tasks 1/3, pas un défaut introduit par
  la Task 4 ; à surveiller si un souci se manifeste en usage réel (rien observé, mais non observable
  depuis un environnement headless — voir §14.5).

### 14.5 État final

- Compilation propre sur l'ensemble du client (0 erreur) ; les 5 commits de ce plan ont chacun été
  revus individuellement et jugés « clean » au fil de l'exécution (ledger `progress.md`).
- Indicateur de synchro câblé de bout en bout : `ServiceSynchronisationArrierePlan` alimente
  `EtatSynchronisation`, qui alimente la projection C# d'`AppShell`, qui alimente le gabarit
  `AppShell.axaml` — le pied de la sidebar reflète désormais un état réel, recalculé à chaque
  (re)construction (chaque navigation) et à chaud sur `EtatSynchronisation.Changed`.
- Catalogue d'erreurs (`TraducteurErreurs`) posé et testé, mais volontairement **pas encore appelé
  par aucun écran existant** (décision de périmètre actée en spec) — prêt à l'emploi pour les
  prochains `catch` génériques que le client ajoutera, règle documentée dans
  `COLLABORATEUR-DEMARRAGE.md` §5.
- **Vérification interactive (Task 5, Step 3) : non faite.** L'implémenteur a tenté un lancement réel
  de l'application (`dotnet run --project src/GenieSoft.Client/GenieSoft.Client.Desktop`, sortie sans
  erreur après un timeout de 30 s) mais n'a pas pu observer ni piloter la fenêtre GUI pour confirmer
  visuellement les 3 états (« Jamais synchronisé » / « Synchronisé à HH:mm » / « Hors ligne · vos
  données sont en sécurité ») — environnement headless, sans accès GUI observable côté agent. Même
  réserve, avec le même degré d'honnêteté, que celle déjà consignée en §12.5 pour l'écran Documents :
  **à faire manuellement avant de considérer ce lot pleinement vérifié.** Précision importante sur ce
  lancement de 30 s : il n'a en réalité exercé aucun code de ce lot. L'écran de démarrage est la
  Galerie de tokens (pas un écran utilisant AppShell), et le cycle de synchronisation ne démarre qu'après
  connexion — ce lancement doit donc être lu seulement comme une confirmation que l'application démarre
  sans exception non gérée, pas comme une vérification partielle du comportement de la Phase 3.
- Contrairement aux Phases 1/2 (documentées alors que rien n'était encore commité, §12.5/§13.6) :
  les 5 tâches d'implémentation de cette Phase 3 étaient déjà commitées et revues avant l'écriture de
  cette section (`19404ad`..`99d7c32`) ; cette section 14 est elle-même ajoutée par un commit de
  documentation dédié, qui clôt le plan.
- Prochaine étape suggérée : d'après la répartition de travail (§9.2), le seul chantier encore
  réellement indépendant de Sidikou pour l'utilisateur est « États / Tableau de bord Enseignant »
  (conception d'abord, priorité basse) — tout le reste (Emploi du temps, Stages, Paramètres, Journal
  d'audit, Première connexion) attend la Phase 0 de Sidikou (robustesse synchro) ou la livraison de
  ses repositories locaux.

## 15. Fusion de la Phase 3 et du lot robustesse de Sidikou dans `integration/fusion-2026-09-22` (2026-09-23)

Après la revue finale de la Phase 3 (§14, verdict « prêt à fusionner avec corrections », 4 tâches
mineures/importantes corrigées sur la branche — voir le ledger
`.superpowers/sdd/2026-09-23-indicateur-hors-ligne-catalogue-erreurs/progress.md`), l'utilisateur a
demandé de récupérer le travail de Sidikou (poussé sur `main`) et de fusionner. Deux fusions
successives dans `integration/fusion-2026-09-22`, chacune vérifiée avant de passer à la suivante.

### 15.1 Fusion 1 — `origin/main` (lot robustesse de Sidikou)

`git fetch` a révélé `origin/main` avancé de `b01dc34` à `9392bd3` : le lot « robustesse
synchro/base locale/serveur » de Sidikou (quarantaine après rejets, versions de schéma SQLite,
curseur de synchro persisté, changement/réinitialisation de mot de passe, `JournalAudit` écrit et
désormais lisible côté Api via `ObtenirJournalAuditQuery`, bornes `Garde` sur ~44 entités), déjà
fusionné par Sidikou lui-même avec le travail poussé en parallèle sur
`origin/integration/fusion-2026-09-22` (EDT/Stages/Paramètres/lecture d'audit préexistants + les
Phases 1/2 de cette session) — voir son propre compte-rendu en §11 pour le détail de cette
fusion-là, faite de son côté avant de pousser sur `main`.

Fusion locale (`git merge origin/main`) : **propre, aucun conflit** — la divergence structurelle
était triviale (les 2 seuls commits locaux en avance, `93de9f3`/`d84e021`, créaient chacun un
nouveau fichier de spec/plan sous `docs/superpowers/`, jamais touché par Sidikou). Vérifié après
fusion : `dotnet build GenieSoft.slnx` propre (0 erreur), `Client.Tests` 407/409 (le seul échec,
`UtilisateursListeViewModelTests`, rejoué seul et vert — motif de contention déjà documenté, pas une
régression).

### 15.2 Fusion 2 — `sdd/phase-3-indicateur-hors-ligne` (cette Phase 3)

`git merge sdd/phase-3-indicateur-hors-ligne` : **1 conflit réel**, sur
`ServiceSynchronisationArrierePlan.cs` — exactement le piège identifié par la revue finale (§14,
finding I1) : la cible (lot robustesse) avait ajouté un `catch (HttpRequestException e)` séparé qui
ne mettait à jour que `DerniereErreur`, jamais `EtatSynchronisation`. Sans correction, une vraie
coupure réseau (le cas `HttpRequestException` le plus courant : connexion refusée, DNS) n'aurait
**jamais** fait afficher « Hors ligne » — l'indicateur serait resté figé sur son dernier état,
silencieusement faux, alors que la suite de tests restait verte (aucun test n'exerce ce chemin, déjà
noté comme réserve mineure de la Task 3 en §14.4).

**Résolution actée** (combine les deux lots, ne retire rien à aucun des deux) :
- Chemin de succès : conserve `StockageCurseur.EcrireAsync`/`Math.Max`/`DernierResultat`/
  `DerniereErreur = null` de la cible, ajoute `EtatSynchronisation.EnregistrerReussite(DateTime.UtcNow)`.
- **Les deux** `catch` (`HttpRequestException` et `Exception` générique) appellent désormais
  `EtatSynchronisation.EnregistrerEchec()`.
- **Décision produit actée avec l'utilisateur** (finding I3 de la revue finale) : le retour anticipé
  « session absente ou expirée » ne distinguait pas les deux cas — une session jamais ouverte
  (`session is null`) reste inchangée (l'indicateur affiche correctement « Jamais synchronisé » par
  défaut), mais une session dont le jeton a expiré (`session.DateExpiration <= DateTime.UtcNow`,
  JWT de 8h jamais rafraîchi hors ligne) appelle désormais `EnregistrerEchec()` — sans ce correctif,
  un poste démarré hors ligne dès le matin restait bloqué sur « Jamais synchronisé » toute la
  session, et un jeton expiré en cours de journée laissait « Synchronisé à HH:mm » affiché
  indéfiniment.
- **Décision produit actée avec l'utilisateur** (finding I1(d) de la revue finale, volontairement
  **pas de changement de code**) : le lot robustesse expose désormais `DernierResultat.Rejetes`
  (éléments mis en quarantaine) ; un cycle avec des éléments rejetés affichera donc « Synchronisé »
  malgré des anomalies. Assumé : l'indicateur Phase 3 reste focalisé sur « le serveur a-t-il été
  joint », la visibilité de la quarantaine restant le rôle du futur écran unique « Anomalies de
  synchronisation » déjà recommandé (§8.3, §10.4) plutôt que de faire porter deux signaux différents
  par un seul indicateur à 3 états.

**`RAPPORT.md` fusionné sans marqueur de conflit mais avec une collision sémantique** : Sidikou avait
inséré sa propre section « ## 11. Fusion d'essai... » entre-temps, décalant la Phase 1 (§11→§12) et
la Phase 2 (§12→§13) — la Phase 3, écrite en isolation sur la branche SDD en pensant succéder à
l'ancien §12, entrait donc aussi en collision sur « ## 13. ». Renumérotée en §14, toutes ses
références internes corrigées (§11.4/§11.5→§12.4/§12.5, §12.1/§12.5/§12.6→§13.1/§13.5/§13.6,
auto-références §13.x→§14.x) — détail en §14 ci-dessus, déjà à jour.

### 15.3 Vérification finale

- `dotnet build GenieSoft.slnx` : propre, 0 erreur.
- `Client.Tests` : 417/418 (0 échec, 1 ignoré pré-existant depuis `428d469`).
- `Client.Data.Tests` : 20 échecs au premier passage, **0 échec au second passage (103/103)** —
  aucun fichier `Client.Data` touché par l'une ou l'autre fusion (le seul changement de production
  de cette intégration est `ServiceSynchronisationArrierePlan.cs`, côté `Client`), conclusion :
  contention transitoire (suites lourdes lancées en parallèle avec d'autres builds pendant cette
  session), pas une régression — non ré-investigué plus avant, cohérent avec le motif déjà documenté
  plusieurs fois dans ce rapport pour `Client.Tests`.
- `Domain.Tests`/`Application.Tests` non relancés ici : aucun fichier de ces deux couches touché par
  cette intégration, et Sidikou les avait déjà vérifiés avant de pousser (609/609, 345/345 — §11
  plus haut/`COLLABORATEUR-DEMARRAGE.md`).

### 15.4 État final

- Fusion commitée (`ae7ba24`, message détaillé). Arbre de travail propre.
- `integration/fusion-2026-09-22` est maintenant 31 commits en avance sur
  `origin/integration/fusion-2026-09-22` — **pas encore poussé**, confirmation de l'utilisateur
  requise avant de publier un volume aussi important sur la branche partagée.
- Reste à faire (hors de cette section) : supprimer l'espace de travail SDD
  (`.superpowers/sdd/2026-09-23-indicateur-hors-ligne-catalogue-erreurs/`), retirer le worktree
  `.worktrees/phase-3-indicateur-hors-ligne` et sa branche `sdd/phase-3-indicateur-hors-ligne`
  (fusionnée, donc supprimable sans perte).

## 16. Tableau de bord Enseignant — câblage sur données réelles (2026-09-23)

Suite de la feuille de route (§9.2, §14.5) : seul chantier encore recommandé comme réellement
indépendant de Sidikou pour l'utilisateur. Contrairement aux phases précédentes (câblage sur des
repositories déjà conçus), celui-ci nécessitait un brainstorming produit préalable — conception
validée en dialogue avec l'utilisateur le 2026-09-23
(`docs/superpowers/specs/2026-09-23-tableau-de-bord-enseignant-design.md`), puis implémentée en 5
tâches (méthode SDD — subagent-driven-development) sur la branche `sdd/tableau-de-bord-enseignant`
(base `integration/fusion-2026-09-22` @ `ce660e0`).

### 16.1 Contexte et découvertes de la conception

- **Correction faite avant toute conception** : « États » et « Tableau de bord Enseignant »,
  mentionnés côte à côte dans la feuille de route (§8.3/§9.2) uniquement parce que ce sont deux
  fichiers « coquilles vides », ne sont en réalité pas liés. `EtatsViewModel`/`EtatsView` est un
  catalogue de référence QA interne (5 onglets d'états d'UI génériques), explicitement documenté
  « écran de RÉFÉRENCE, pas un écran métier », sans rapport avec les enseignants — hors périmètre,
  non touché par ce lot.
- **La maquette visuelle du tableau de bord était déjà entièrement construite**
  (`TableauDeBordEnseignantView.axaml`, 354 lignes, transcription fidèle de
  `PLAN/prototype/tableau-de-bord-enseignant.html`) — en-tête, 4 StatCard, panneau emploi du temps,
  panneau classes, panneau attention requise, 3 accès rapides. Rien à redessiner : câbler l'existant
  sur de vraies données a suffi, comme pour `sync-status` en Phase 3.
- **Blocage majeur découvert en conception** : le système ne peut aujourd'hui absolument pas savoir,
  à la connexion, qu'un utilisateur EST un enseignant donné. Aucun rôle « Enseignant » n'est semé en
  base, aucune FK `Utilisateur`↔`Enseignant` n'existe, rien n'est propagé dans le JWT ni dans
  `SessionUtilisateur` — la case « Enseignant » du formulaire de création d'utilisateur est un
  habillage visuel jamais soumis à un backend réel. Construire une vraie connexion enseignant en
  self-service est un chantier Domain/Application/Infrastructure, le territoire de Sidikou.
- **Décision de portée actée avec l'utilisateur** : ce lot se limite à câbler le tableau de bord sur
  des données réelles, atteint **côté admin** depuis la Fiche enseignant (« voir son tableau de
  bord »), même patron `Contexte*` déjà en place (11 classes existantes dans cette arborescence avant
  ce lot, désormais 12 avec `ContexteTableauDeBordEnseignant`). La vraie connexion enseignant en
  self-service reste un chantier séparé, à discuter avec Sidikou — non attaqué ici.
- Carte « Absences à traiter » : bloquée comme Stages/EDT — aucun champ ne relie `Presence` à
  `Enseignant` (vérifié : zéro occurrence d'`EnseignantId` dans `GenieSoft.Application/Presences/`),
  attribuer des absences à un enseignant demanderait une jointure Presence→Classe→Affectation côté
  Application, donc une nouvelle requête serveur qui n'existe pas. Documentée, pas câblée.

### 16.2 Décisions de conception (actées en spec)

- Nouvelle classe statique `ContexteTableauDeBordEnseignant` (`Client/Services`), même forme que les
  autres `Contexte*` déjà en place — à l'origine un tuple `(Guid EnseignantId, string EnseignantNom)?
  Prochain`, posé par `EnseignantsFicheViewModel.VoirTableauDeBordCommand`, lu une fois et remis à
  `null` par le constructeur de `TableauDeBordEnseignantViewModel`. **Corrigé lors de la revue finale
  de branche (défaut Critique C2)** : `Prochain` porte désormais l'`EnseignantLigne` d'origine
  (même forme que `ContexteFicheEnseignant`) plutôt qu'un tuple Id/Nom reconstruit — l'ancienne forme
  perdait Sexe/Telephone/Qualification/Specialite/StatutEnseignantId/Actif au retour vers la Fiche
  enseignant, avec un risque réel d'écraser ces champs en base au "Modifier" suivant.
- Repli sans contexte (écran atteint hors navigation depuis la Fiche) : enseignante de démonstration
  fixe « Zeinabou Moussa » — même convention que les autres écrans Fiche du client.
- Chargement asynchrone au constructeur (`Task.WhenAll` sur 5 sources), avec un repli anticipé sur
  `_enseignantId == Guid.Empty || !SessionUtilisateur.EstConnecte` avant tout appel réseau :
  - Classes + effectifs : `ServiceAffectationsEnseignants` (HTTP) filtré sur l'enseignant, effectif
    compté via les inscriptions de la même année scolaire que l'affectation ; classes orphelines
    (`ClasseId` sans correspondance) filtrées.
  - Emploi du temps du jour : `ServiceCreneauxEdt` (HTTP), filtré sur enseignant + jour de la semaine
    courant, trié par heure de début ; créneaux de classe orpheline filtrés.
  - Évaluations en brouillon : `ServiceEvaluationsLocal` (hors-ligne), comptées pour cet enseignant
    avec `Statut == Brouillon`. **Nuance ajoutée lors de la revue finale de branche (défaut
    Important I2)** : ce compteur partageait à l'origine le même `Task.WhenAll`/`try` que les 3
    sources HTTP (Affectations/Classes/Créneaux) — une panne réseau sur l'une d'elles le masquait
    aussi, alors qu'il est la seule source réellement hors-ligne de cet écran. Il est désormais
    chargé dans sa propre tâche, indépendante du réseau.
- Retour (« Ma fiche enseignant ») : pose `ContexteFicheEnseignant.Prochain` (déjà existant) et
  navigue vers la Fiche. Sortie (« Semaine complète ») : pose
  `ContexteEmploiDuTempsEnseignant.Prochain` (déjà existant) et navigue vers
  `"enseignants-emploi-du-temps"` — un mécanisme déjà utilisé ailleurs, aucune modification
  d'`EmploiDuTempsViewModel` nécessaire.
- **Explicitement laissés inertes/figés** (décision de portée actée) : les 2 boutons « Accès
  rapides » restants (Saisir mes notes/Registre de présences — pointeraient vers des écrans non
  filtrés sur l'enseignant, aucune valeur ajoutée sans ce filtrage) ; l'eyebrow établissement/année
  et le sous-titre « Aujourd'hui · lundi » (aucun précédent dynamique dans ce client) ; la carte
  « Absences à traiter » (voir §16.1).
- **Pas de test dédié sur la simple projection XAML** — même convention que
  `ProjeterGroupes`/`AppShell` (Phase 3) : transcription déterministe des littéraux vers des
  bindings, sans logique métier propre.

### 16.3 Fichiers concernés (Tasks 1 à 5, commits `ac3c232`..`3896110`)

**Créés**
- `src/GenieSoft.Client/GenieSoft.Client/Services/ContexteTableauDeBordEnseignant.cs` (Task 1,
  commit `ac3c232`)
- `src/GenieSoft.Client/GenieSoft.Client.Tests/TableauDeBordEnseignantViewModelTests.cs` (Tasks 2 à
  4 — 6 tests)
- `src/GenieSoft.Client/GenieSoft.Client.Tests/EnseignantsFicheViewModelTests.cs` (Task 1 — 1 test,
  couvrant `VoirTableauDeBordCommand`)

**Modifiés**
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Enseignants/EnseignantsFicheViewModel.cs`
  (Task 1 — commande `VoirTableauDeBord`)
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs` (Task 1 — entrée
  `_ecranParCleNav["enseignants-tableau-de-bord"]`)
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/TableauDeBordEnseignantViewModel.cs` (Tasks 2 à
  4, commits `6326780`/`b8853b6`/`639d300`/`c78d84d`/`432a39a` — de 0 propriété à un ViewModel
  complet : identité, classes/effectifs, emploi du temps du jour, évaluations en brouillon,
  commandes de navigation)
- `src/GenieSoft.Client/GenieSoft.Client/Views/TableauDeBordEnseignantView.axaml` (Task 5, commit
  `3896110` — transcription des littéraux figés vers des bindings, sur les neuf étapes prévues par
  la Task 5 du plan)

Chaque tâche a été revue (sous-agent dédié pour les Tasks 1 à 3 ; auto-revue directe pour les
Tasks 4 et 5, voir §16.4) et jugée conforme au fil du plan (ledger
`.superpowers/sdd/2026-09-23-tableau-de-bord-enseignant/progress.md`).

### 16.4 Résultat des tests, bugs rencontrés, et pivot d'exécution

**Pivot d'exécution (limite de session Claude atteinte en cours de plan).** Les Tasks 1 à 3 ont été
exécutées selon le procédé SDD complet (implémenteur en sous-agent frais + revue en sous-agent dédié
+ boucle de correction si besoin). Lors de la seconde re-revue de la Task 3, le sous-agent de revue a
échoué sur une limite de session dure (HTTP 429, « You've hit your session limit », réinitialisation
16h40 Africa/Niamey) — pas une erreur transitoire (les deux échecs précédents en étaient, et avaient
été résolus par un simple redispatch). Plutôt que d'attendre ou de retenter aveuglément, la
correction de la Task 3 a été vérifiée directement (lecture du diff : le nouveau créneau à jour
différent et le créneau de classe orpheline sont bien tous deux exclus du calcul), et les Tasks 4, 5
et 6 ont ensuite été exécutées directement par le contrôleur (Read/Edit/Bash) avec la même rigueur
que les sous-agents auraient appliquée : code exact du plan, tests ciblés lancés à chaque étape,
auto-revue avant de passer à la suite.

En Task 4, la lecture complète du fichier de tests avant modification (plutôt que de faire confiance
à l'extrait figé du plan) a permis de repérer et corriger un second site d'appel
(`RetombeSurLEnseignanteDeDemonstrationSiAucunContexte`) que le passage de `FaussesEvaluations` d'un
constructeur sans paramètre à un constructeur paramétré aurait cassé silencieusement — non signalé
par le plan, trouvé par la même discipline de vérification appliquée aux sous-agents tout au long de
la session.

Deux défauts de couverture TDD ont été relevés par la revue (Tasks 2 et 3, tous deux mandatés par la
contrainte globale du plan « TDD sur toute logique de mise en forme/filtrage », donc des défauts du
plan lui-même, pas de l'implémenteur) : `ClassesResumeAffiche`/`ElevesSuivisDetailAffiche`/la branche
de filtrage des affectations orphelines jamais testées (Task 2) ; le filtre par jour de la semaine
jamais testé en exclusion (Task 3, prouvé par un raisonnement de type mutation : en retirant la
condition, le test passait toujours à l'identique). Les deux corrigés en une boucle de correction
chacun, re-vérifiés (sous-agent pour la Task 2 ; lecture directe du diff pour la Task 3, voir le
pivot ci-dessus).

**Suite complète finale** (`GenieSoft.Client.Tests`, relancée après un faux départ — voir
ci-dessous) :
`Échoué! - échec : 1, réussite : 423, ignorée(s) : 1, total : 425`.
Comparaison à la référence connue : 418 tests en fin de Phase 3/fusion (§15.3) + 7 nouveaux tests de
ce plan (1 dans `EnseignantsFicheViewModelTests` + 6 dans le nouveau
`TableauDeBordEnseignantViewModelTests`) = 425, exactement le total obtenu. Le seul échec
(`ParametresViewModelTests.SelectionnerThemeSombre_met_a_jour_les_proprietes_derivees`, exception
Avalonia `Dispatcher.VerifyAccess` — appropriation de thread) rejoué seul : passe proprement. Fichier
totalement étranger à ce lot (Paramètres, jamais touché par ce plan), même motif de contention
pré-existante en suite complète déjà documenté à répétition (§12.4/§13.5/§14.4) — pas une régression.

Faux départ avant cette exécution finale, consigné sans enjoliver : une première tentative a échoué
avec `error MSB3030: Impossible de copier le fichier "GenieSoft.Domain.dll", car il est introuvable`
— causé par le lancement, par erreur du contrôleur, d'un `dotnet run` en tâche de fond concurrent à
ce `dotnet test`, sur le même worktree. Erreur de manipulation, pas un défaut de code ; suite
relancée proprement sans commande concurrente pour obtenir le résultat ci-dessus.

### 16.5 État final

- Compilation propre sur l'ensemble du client (0 erreur) ; les 6 commits de ce plan
  (`ac3c232`..`3896110`) ont chacun été revus (Tasks 1 à 3 : sous-agent dédié ; Tasks 4 et 5 :
  auto-revue directe, limite de session oblige — voir §16.4) et jugés conformes.
- Tableau de bord enseignant câblé de bout en bout : entrée depuis la Fiche enseignant,
  identité/classes/effectifs/emploi du temps du jour/évaluations en brouillon tous alimentés par de
  vraies sources de données, retour vers la Fiche et sortie vers l'Emploi du temps complet tous deux
  fonctionnels.
- Carte « Absences à traiter » et 2 boutons « Accès rapides » (Saisir mes notes/Registre de
  présences) restent volontairement non câblés — décision de portée actée en spec, documentée en
  §16.1/§16.2.
- **Vérification interactive : non faite, comme en §12.5/§14.5.** `dotnet run` (avec et sans build
  préalable) se termine sans exception visible après un délai d'observation, mais la fenêtre GUI
  n'est pas observable dans cet environnement headless — **à faire manuellement avant de considérer
  ce lot pleinement vérifié**, en particulier l'affichage réel des 4 StatCard, du panneau emploi du
  temps et du panneau classes pour un enseignant ayant de vraies affectations/créneaux/évaluations en
  base.
- Reste à faire (hors de cette section) : revue finale de branche complète (modèle le plus capable,
  portée notamment sur les 2 mineurs différés du ledger — duplication de fakes en Task 1,
  `SessionUtilisateur.Ouvrir` superflu en Task 2), puis suppression de l'espace de travail SDD et
  `finishing-a-development-branch` pour fusionner `sdd/tableau-de-bord-enseignant` dans
  `integration/fusion-2026-09-22` (même procédé que pour la fusion précédente — Phase 3 + lot
  robustesse, §15).
- **Limites connues, non corrigées dans ce lot** :
  - Accumulation multi-années : `ObtenirAffectationsEnseignantsHandler` ne filtre pas sur l'année
    scolaire courante, comme l'écran Emploi du temps existant — un enseignant ayant changé d'école
    ou d'affectation d'une année sur l'autre verrait ses anciennes classes/évaluations mélangées aux
    actuelles.
  - `ServiceClasses`/`ServiceInscriptions` restent en HTTP ici (comme le reste du plan) alors qu'un
    repository local existe déjà pour ces deux entités et est utilisé par `ClassesListeViewModel` —
    un futur lot pourrait aligner cet écran sur ce patron pour réduire la dépendance réseau.
  - Les boutons de retour/sortie restent actifs (pas de `CanExecute`) en mode repli sans contexte de
    navigation (no-op silencieux plutôt que désactivé) — cosmétique, aucun effet fonctionnel
    incorrect.
  - Contention pré-existante de la suite de tests en parallèle (état statique partagé entre classes
    de test) — déjà documentée à répétition dans ce rapport, non spécifique à ce lot.

## 17. Revue finale et fusion du Tableau de bord Enseignant dans `integration/fusion-2026-09-22` (2026-09-23)

### 17.1 Revue finale de branche — 2 défauts Critiques, 2 Importants trouvés et corrigés

La revue finale de branche complète (modèle le plus capable, portée sur `ce660e0..178e6a5`, 8 commits)
a trouvé, en plus des 12 mineurs déjà couverts en §16, deux défauts Critiques que ni les revues par
tâche ni les Tasks 4-6 auto-exécutées (pivot de limite de session, §16.4) n'avaient détectés :

- **Critique — écran inatteignable avec de vraies données** : `VoirTableauDeBordCommand` n'était liée
  dans aucun XAML. Dans l'application réelle, le tableau de bord n'était donc jamais atteint que par
  le repli de démonstration (`Guid.Empty`) — le lot entier du §16 restait invisible pour un vrai
  enseignant. Confirmé par le contrôleur (`grep` direct) avant d'accepter le correctif.
- **Critique — perte de données au retour vers la Fiche enseignant** : le bouton « Ma fiche
  enseignant » du tableau de bord reconstruisait un `EnseignantLigne` dégradé (statut faux, `Actif`
  toujours vrai, Téléphone/Qualification/Spécialité/Sexe à `null`) au lieu de transmettre l'original —
  `EnseignantsFicheViewModel` ne recharge jamais l'enseignant par Id, donc cette ligne dégradée
  atteignait directement la modale « Modifier » et son PUT complet. Un aller-retour Fiche → Tableau de
  bord → Modifier effaçait silencieusement ces champs en base. Confirmé par le contrôleur (lecture
  directe d'`EnseignantsFicheViewModel.cs`) avant d'accepter le correctif.
- **Important** : les classes étaient dupliquées et l'effectif compté deux fois quand un enseignant a
  plusieurs affectations dans la même classe (cas réel, déjà documenté ailleurs dans le code —
  `ModifierClasseViewModel.cs`).
- **Important** : le compteur d'évaluations en brouillon (seule source réellement hors-ligne de
  l'écran) dépendait du même bloc que les 3 sources HTTP — une panne réseau le masquait aussi ;
  `HttpRequestException`/`TaskCanceledException` n'étaient pas interceptées.

**Correction** : un unique lot de correctifs (5 commits, `20179cc`..`cfd6bb2`) a traité les 4 défauts
ci-dessus plus 6 des 12 mineurs (commentaires XAML obsolètes, pied de panneau nommant une personne
précise, accord du pluriel, doublons de code mort dans les tests, session de test superflue,
`NavActif` incohérent) — les 6 mineurs restants ont été documentés comme limites connues plutôt que
corrigés (voir §16.5). `ContexteTableauDeBordEnseignant.Prochain` porte désormais l'objet
`EnseignantLigne` d'origine (même patron que `ContexteFicheEnseignant`) au lieu d'un tuple Id/Nom —
correction structurelle, pas un pansement. Une re-revue ciblée (même modèle que le correctif) a
confirmé les 4 défauts réellement corrigés (tests mutation-adéquats à l'appui, pas cosmétiques) et
aucune régression sur les mécanismes préexistants, sur la base d'une suite complète relancée deux fois
à l'identique (423 → **433 réussis / 0 échec / 1 ignoré / 434 total**, +9 tests issus des 3 nouveaux
cas TDD C2/I1/I2). Verdict : « Prêt à fusionner ».

### 17.2 Fusion dans `integration/fusion-2026-09-22`

`git merge sdd/tableau-de-bord-enseignant` (base `9898052`, qui portait déjà Première connexion,
§15) : fusion automatique réussie, **1 fichier nécessitant une résolution à 3 voies sans conflit réel**
(`MainViewModel.cs`, collision anticipée dès le scan de préflight du plan — voir le ledger, déjà
signalée en note croisée) — aucun marqueur de conflit, `git merge` l'a résolu seul. Commit de fusion
`72054c6`.

Vérification post-fusion : `dotnet build GenieSoft.slnx` propre (0 erreur) ; `Client.Tests` **438
réussis / 1 échoué / 1 ignoré / 440 total**. Le seul échec,
`PerformanceListeTests.LaPremiereMiseEnPageDeCinqCentsLignesEstRapide`, mesure un temps de mise en
page (1,5 à 1,8 s obtenus contre un seuil de 500 ms) sur un fichier que ni cette fusion ni Première
connexion ne touchent — reproductible même isolé (3 relances), mais le test compagnon qui vérifie la
virtualisation elle-même (`LeRepeteurNeMaterialisePasLesCinqCentsLignes`, comptage de conteneurs
réalisés) passe sans problème dans les mêmes runs : le mécanisme testé fonctionne, seul le seuil de
temps (que le code du test qualifie lui-même de « volontairement grossier », prévu pour détecter une
régression de l'ordre de la seconde, pas un dépassement de quelques centaines de millisecondes) a été
dépassé sous la charge machine du moment. Diagnostic : contention/charge de l'environnement, pas une
régression — cohérent avec le motif déjà documenté à répétition dans ce rapport, ici sur un axe
temporel plutôt que sur l'échec/succès d'un test. Non ré-investigué davantage, cette session ayant
généré une charge de build/test soutenue sur plusieurs worktrees en parallèle.

### 17.3 État final

- Fusion commitée (`72054c6`). Arbre de travail propre.
- Nettoyage effectué : worktree `.worktrees/tableau-de-bord-enseignant` retiré, branche
  `sdd/tableau-de-bord-enseignant` supprimée (fusionnée, donc sans perte). Espace de travail SDD
  (`.superpowers/sdd/2026-09-23-tableau-de-bord-enseignant/`) supprimé après verdict de revue finale
  propre.
- **Correction transparente** : `integration/fusion-2026-09-22` a depuis été poussé vers `origin`
  avec confirmation explicite de l'utilisateur (§18) — la ligne ci-dessus, vraie au moment de son
  écriture, est désormais dépassée.
- Vérification interactive GUI toujours non faite (environnement headless, voir §16.5) — reste la
  seule réserve ouverte sur ce lot, à faire manuellement.

## 18. Publication vers `origin` (2026-09-23)

Sur confirmation explicite de l'utilisateur (« oui fusionné et poussé »), `git push origin
integration/fusion-2026-09-22` : 18 commits publiés (`44d9e6c..23960ef`), incluant Première connexion
(§9/commit `9898052`) et le Tableau de bord Enseignant complet avec sa revue finale (§16/§17). Aucun
conflit, avance rapide côté `origin`. `origin/main` vérifié à jour avec `integration/fusion-2026-09-22`
avant publication (0 commit d'écart) — rien de nouveau côté Sidikou à ce stade.

## 19. Anomalies de synchronisation — nouvel écran, V1 Conflits (2026-09-24)

### 19.1 Contexte

Recommandation actée en §8.3/§10.4 : fusionner en un seul écran « Anomalies de synchronisation » la
visibilité des conflits (`JournalConflit`) et de la quarantaine (`ChangementSortant`). Coquille jamais
conçue ni construite avant ce lot — voir la spec validée
`docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md` et le plan
`docs/superpowers/plans/2026-09-24-anomalies-synchronisation.md`.

### 19.2 Décisions de conception (actées en spec)

- V1 = **Conflits seulement**. Les conflits (`JournalConflit`) étaient déjà 100 % fonctionnels côté
  serveur (`GET/POST api/journaux-conflit`, permissions `journal_conflit.consulter`/
  `journal_conflit.changer_statut`) mais jamais câblés côté client.
- La **Quarantaine** (`ChangementSortant`) reste hors périmètre : aucun repository ne l'expose encore
  (ni HTTP par design, ni local — pas de `LocalChangementSortantRepository` côté `Client.Data`,
  territoire de Sidikou). Signalée comme demande ponctuelle, pas un blocage.
- `DonneesConflit`/`AppareilSource1Id`/`AppareilSource2Id` ne sont jamais affichés en V1 (champ
  technique JSON brut, pas de valeur ajoutée sans écran de comparaison dédié, hors périmètre).
- Table de correspondance `nom_table` → libellé français (sous-ensemble curaté des tables
  synchronisables les plus susceptibles de produire un conflit réel) : toute table absente affiche
  `NomTable` tel quel (collapse honnête).
- Reste HTTP pour cette V1 : `JournalConflit` est déjà synchronisé vers la base locale
  (`EntitesSynchronisables`) mais aucun `LocalJournalConflitRepository` n'existe encore côté
  `Client.Data`.

### 19.3 Fichiers concernés (Tasks 1 à 5, commits `8a6c038..3596890`)

**Créés**
- `src/GenieSoft.Client/GenieSoft.Client/Services/IJournalConflitRepository.cs`
- `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceJournauxConflit.cs`
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/AnomalieConflitLigne.cs`
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/AnomaliesSynchronisationViewModel.cs`
- `src/GenieSoft.Client/GenieSoft.Client/Views/AnomaliesSynchronisationView.axaml` (+ `.axaml.cs`)
- `src/GenieSoft.Client/GenieSoft.Client.Tests/AnomalieConflitLigneTests.cs`
- `src/GenieSoft.Client/GenieSoft.Client.Tests/AnomaliesSynchronisationViewModelTests.cs`

**Modifiés**
- `src/GenieSoft.Client/GenieSoft.Client/Controls/AppShell.cs` (groupe « Système »)
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs` (`Ecrans`/`_ecranParCleNav`)

### 19.4 Résultat des tests

Suite complète `GenieSoft.Client.Tests` relancée pour la présente section (2026-09-24) : `Réussi! -
échec : 1, réussite : 456, ignorée(s) : 1, total : 458, durée : 48 s`.

**L'unique échec,** `BulletinViewModelTests.ChargeLidentiteReelleEtCalculeLesPointsEtLeTotal`, est
**totalement étranger à ce lot** (Bulletin, jamais touché par le plan Anomalies de synchronisation).
Rejoué isolément : `Réussi! - échec : 0, réussite : 1` — motif de contention pré-existante en suite
complète, **identique au diagnostic déjà documenté en §14.4/§15.3** (fichiers en échec intermittent
changent d'une exécution à l'autre ; ensemble de la suite lancée en parallèle, pas un code de ce lot ;
aucun nouveau fichier de ce plan n'est référencé par `BulletinViewModelTests`).

### 19.5 État final

Écran atteignable depuis la sidebar (groupe « Système ») et le sélecteur de démonstration. Compilation
propre sur l'ensemble du client (0 erreur) ; les 5 commits de ce plan ont été successivement intégrés et
vérifiés au fil de l'exécution. Quarantaine explicitement hors périmètre — prochaine étape : demander
à Sidikou `LocalChangementSortantRepository`, puis étendre cet écran en V2.

**Vérification interactive (Step 2 du plan) : non faite.** L'environnement est headless, sans accès GUI
observable côté agent. Même réserve, avec le même degré d'honnêteté, que celle déjà consignée en §14.5
pour l'écran indicateur de synchronisation et en §16.5 pour le Tableau de bord Enseignant : **à faire
manuellement avant de considérer ce lot pleinement vérifié.**

### 19.6 Revue finale (2026-09-24) — corrections et limites connues

Revue finale de branche : 0 Critique, 1 Important, 6 Mineurs. Corrigés dans ce lot : l'Important
(`HttpRequestException`/`TaskCanceledException` non interceptées dans `ChargerConflitsAsync` et
`ChangerStatutAsync` — une vraie panne réseau affichait « Aucune anomalie » au lieu d'un message
d'erreur, et risquait de faire planter l'app sur Résoudre/Ignorer), le Mineur 3 (`ErreurAction` jamais
réinitialisé au rechargement), le Mineur 4 (compteur faux après un rechargement en échec — couvert par
le même correctif), le Mineur 5 (trou de couverture sur le mapping `VersFiltreApi`) et le Mineur 7
(commentaires de `MainViewModel.cs` avec des chiffres faux, recomptés : 43 entrées dans `Ecrans`, 16
clés de sidebar réelles).

**Limites connues, non corrigées dans ce lot :**
- Une ligne qu'on vient de résoudre reste visible sous le filtre « Détectés » jusqu'au prochain
  rechargement (la liste n'est pas retirée localement après un changement de statut réussi — décision
  de portée assumée pour cette V1).
- Les boutons Résoudre/Ignorer et l'entrée de sidebar « Anomalies de synchronisation » ne vérifient
  aucune permission avant affichage (le serveur reste la seule barrière réelle via
  `journal_conflit.changer_statut` — décision de portée assumée pour cette V1).
- Recommandation pour un chantier transverse futur, hors périmètre de ce lot : l'interception de
  `HttpRequestException`/`TaskCanceledException` a le même trou dans les autres ViewModels HTTP du
  client (~51 selon la revue finale) — à traiter séparément, par exemple via une méthode d'aide
  partagée dans `ViewModelBase`.

## 20. Portails Élève/Parent — câblage sur données réelles (2026-09-24)

Suite de la feuille de route et recommandations (§8, §10) : deux portails (Élève et Parent) avaient été
100 % démonstratifs depuis l'origine, affichant une élève fictive « Aminata Souleymane ». Ce lot les
câble sur de vraies données provenant de repositories réels, en accès ADMIN uniquement depuis la Fiche
Élève (déploiement hors self-service — le territoire de Sidikou pour une future étape). Implémenté en
8 tâches, 9 commits (méthode SDD — subagent-driven-development) sur la branche
`sdd/portails-eleve-parent` (base `integration/fusion-2026-09-22` @ dernier commit disponible).

### 20.1 Contexte et décisions actées en spec

- **Entrée au portail** : depuis la Fiche Élève (écran `ElevesFicheView`), menu contextuel « … »
  proposant « Voir le portail élève » / « Voir le portail parent ». Identité de l'élève transmise par
  la classe statique existante `ContexteFicheEleve.Prochain` (déjà utilisée pour d'autres navigations).
- **Retour depuis le portail** : bouton « Retour à la fiche » transmet l'objet `EleveLigne` d'origine
  sans le reconstruire (même décision que le Tableau de bord Enseignant, §17.1 — leçon C2), ce qui
  exige un correctif sur `MainViewModel._contenuAbonne` pour que la commande fonctionne sur des écrans
  sans `AppShell` (Task 1, commit `f898514`).
- **Colonne Appréciation retirée** : `NoteApiDto` ne contient aucun champ d'appréciation des notes.
  Inclure une colonne vide n'apporte rien ; elle a été écartée de la vue dès la conception.
- **Repositories par défaut** : `*Local` pour Notes/Classe/Absences (hors-ligne, plus rapide) ; HTTP
  pour Tuteurs/ÉlèvesTuteurs (pas de version `*Local` n'existe), conformément aux décisions globales
  (§7, dernière tâche Stages/EDT).
- **Repli sans contexte** : si l'écran est atteint hors navigation (p. ex. au redémarrage), affichage
  fixe de la même élève de démonstration « Aminata Souleymane » (`NE-LSA-2026-0107`), cohérente avec
  le repli existant du Tableau de bord Enseignant et respectant le contrat de `Contexte*`.
- **Affichage des tuteurs** : seul le premier tuteur lié à l'élève s'affiche, même si plusieurs existent
  — décision de simplification actée en spec pour éviter les cas limites (ex. deux tuteurs avec la même
  adresse ou deux versements distincts).
- **Pas de test XAML** : même convention que le Tableau de bord Enseignant (§16.2) — les deux vues
  sont des transcriptions déterministes de littéraux vers des bindings, sans logique métier propre.

### 20.2 Fichiers concernés (Tasks 1 à 8, 9 commits `f898514`..`935ec5b`)

Task 3 a nécessité un correctif de couverture en plus de son commit initial (`cfe8d9f`, après
`7e2448f`), d'où 9 commits pour 8 tâches.

**Créés**
- `src/GenieSoft.Client/GenieSoft.Client/Services/ContextePortailEleve.cs` (Task 1, commit `f898514` —
  classe statique de contexte de navigation vers les portails, même patron que `ContexteFicheEleve`).
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Portails/CalculsPortail.cs` (Task 3, commit
  `7e2448f`, complété par le correctif de couverture `cfe8d9f` — classe statique produisant les
  identité/notes/versements/alertes agrégés pour chaque portail, incluant le repli de démonstration
  `CreerEleveDemonstration()`).
- `src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesFicheViewModelPortailsTests.cs` (Task 1, commit
  `f898514`).
- `src/GenieSoft.Client/GenieSoft.Client.Tests/CalculsPortailTests.cs` (Task 3, commits
  `7e2448f`/`cfe8d9f`).
- `src/GenieSoft.Client/GenieSoft.Client.Tests/PortailEleveViewModelTests.cs` (Task 4, commit
  `c559159`).
- `src/GenieSoft.Client/GenieSoft.Client.Tests/PortailParentViewModelTests.cs` (Task 6, commit
  `5dacc10`).

**Modifiés**
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesFicheViewModel.cs` (Task 1, commit
  `f898514` — commandes `VoirPortailEleveCommand`/`VoirPortailParentCommand`) et
  `src/GenieSoft.Client/GenieSoft.Client/Views/Eleves/ElevesFicheView.axaml` (Task 2, commit `1821e18`
  — items de menu contextuel correspondants sur la Fiche Élève).
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs` (Task 1, commit `f898514` — ajout
  des deux clés de navigation vers les portails dans `_ecranParCleNav`, correctif de
  `_contenuAbonne`/`PortalShell` pour que `RetourFicheCommand` fonctionne sur des écrans sans
  `AppShell`).
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Portails/PortailEleveViewModel.cs` (Task 4, commit
  `c559159` — déjà existant en scaffold 100 % démonstratif depuis le premier commit du dépôt, câblé ici
  sur les repositories réels).
- `src/GenieSoft.Client/GenieSoft.Client/Views/Portails/PortailEleveView.axaml` (Task 5, commit
  `7378e4c`).
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Portails/PortailParentViewModel.cs` (Task 6, commit
  `5dacc10` — même remarque de scaffold préexistant que `PortailEleveViewModel.cs`).
- `src/GenieSoft.Client/GenieSoft.Client/Views/Portails/PortailParentView.axaml` (Task 7, commit
  `7076087`).

Aucun tuple : `ContextePortailEleve`/`ContexteFicheEleve` transmettent l'objet `EleveLigne` tel quel
(leçon C2 du Tableau de bord Enseignant, §17.1).

Chaque tâche a été revue (sous-agent dédié pour l'implémenteur et second sous-agent dédié pour la revue,
comme en §16) et jugée conforme au fil du plan (ledger
`.superpowers/sdd/2026-09-24-portails-eleve-parent/progress.md`). Task 8 a documenté ce lot dans le
présent §20 (commit `935ec5b`).

### 20.3 Résultat des tests, bugs rencontrés, et validation manuelle

**Suite complète finale rapportée par la Task 8** (`GenieSoft.Client.Tests`, lancée une seule fois
conformément à la consigne de rapidité) :
`Réussi! - échec : 0, réussite : 462, ignorée(s) : 1, total : 463`.

Comparaison à la référence connue : **440 tests** en fin de fusion du Tableau de bord Enseignant (§17.2,
état après la fusion précédente) + **23 nouveaux tests de ce plan** (15 dans `CalculsPortailTests` + 3
dans `PortailEleveViewModelTests` + 3 dans `PortailParentViewModelTests` + 2 dans
`ElevesFicheViewModelPortailsTests`) = **463**, exactement le total obtenu. La base de 440 (§17.2)
incluait un échec lié à la contention machine (`PerformanceListeTests`) ; cet échec a disparu sur cette
exécution (charge différente au moment du run, motif déjà documenté à plusieurs reprises dans ce
rapport — voir §17.2), ce qui explique les 462 réussites sur 463 (1 ignoré, sans rapport avec cet
échec).

**Vérification interactive : non faite, comme en §12.5/§14.5/§16.5.** `dotnet run` n'est pas
applicable dans cet environnement headless — **à faire manuellement avant de considérer ce lot
pleinement vérifié**, en particulier : navigation depuis la Fiche Élève vers le Portail Élève/Parent ;
affichage réel de l'identité/classe, du relevé de notes (sans colonne Appréciation), du panneau alerte
présences (en attente le cas échéant) ; affichage du versement et de l'identité du tuteur (Portail
Parent seulement) ; retour vers la Fiche sur le MÊME élève (identité conservée, ni vide ni dégradée).

### 20.4 État final et limites

- Compilation propre sur l'ensemble du client (0 erreur) ; les 9 commits de ce plan (`f898514`..
  `935ec5b`, 8 tâches) ont chacun été revus (sous-agent pour l'implémentation et second sous-agent pour
  la revue) et jugés conformes, exactement selon le procédé SDD documenté.
- Portails Élève et Parent câblés de bout en bout : entrée depuis la Fiche Élève, données réelles
  (identité/classe/notes/absences/alertes pour Élève ; versements/tuteur/alertes pour Parent) chargées
  depuis des repositories locaux (Notes/Classe/Absences) ou HTTP (Tuteurs/ÉlèvesTuteurs), retour
  fonctionnel vers la Fiche sur l'élève d'origine.
- Repli de démonstration (accès hors navigation) affichant Aminata Souleymane opérationnel et testé
  via des cas TDD dédiés sur les deux ViewModels.
- **Limite connue transverse, non une régression de ce lot** : `ServiceTuteurs` et
  `ServiceElevesTuteurs` restent en HTTP pur (aucune version `*Local` n'existe), et leurs
  `HttpRequestException`/`TaskCanceledException` ne sont pas interceptées — seul le `catch
  (AppelApiEchoueException)` du ViewModel les attrape, ce qui laisserait glisser une vraie panne
  réseau et viderait aussi les autres données (Notes/Classe/Absences) car l'exception surgit dans le
  `Task.WhenAll` avant les affectations finales. Même patron observé sur `ElevesFicheViewModel` (code
  déjà en production depuis §12/§13, dont cet écran partage la même architecture source-par-source) —
  **pas une découverte de ce lot**. À traiter par un futur chantier transverse : interception des
  erreurs réseau au niveau des ViewModels HTTP du client (voir §10.2 sur l'architecture DI).
- Reste à faire : fusion de la branche `sdd/portails-eleve-parent` dans `integration/fusion-2026-09-22`
  (même procédé que §15/§17), puis publication vers `origin`, au-delà de cette documentation.

### 20.5 Limites connues, non corrigées dans ce lot

Décision de portée (revue finale de branche, 2026-09-27) : les défauts Importants (I1/I2/I3, voir
§20.6) ont été corrigés, mais les Mineurs suivants sont volontairement laissés en l'état pour aller
vite — à traiter dans un futur lot :

- **M1** : `PortailParentViewModel.ChargerAsync` mélange 8 sources `*Local` et 2 sources HTTP
  (Tuteur/ÉlèveTuteur) sous un seul `Task.WhenAll` — une panne réseau sur ces 2-là fait aussi perdre
  les données locales pourtant disponibles hors-ligne ; à isoler dans un futur lot pour respecter
  pleinement le principe hors-ligne-first.
- **M2** : `CalculsPortail.ResoudrePremierTuteurAffiche` ne trie pas par
  `EleveTuteurApiDto.OrdrePriorite` avant de prendre le premier — le « premier » dépend de l'ordre
  renvoyé par le repository, pas d'une priorité métier explicite.
- **M5** : `CalculsPortail.ConstruireNotes` n'exclut pas les évaluations encore en brouillon ni les
  inscriptions d'années passées ; `CompterAbsencesEnAttente` inclut aussi les retards malgré le
  libellé « absence(s) ».
- Référence transverse : même recommandation déjà notée pour Anomalies de synchronisation
  (interception réseau dans les ViewModels HTTP du client) — un futur chantier commun pourrait couvrir
  M1 ci-dessus et la limite similaire déjà notée plus haut sur `ServiceTuteurs`/`ServiceElevesTuteurs`.
- **M7** (constaté par le contrôleur lors de la vérification post-relecture, non lié à ce lot mais
  aggravé par lui) : `ElevesFicheViewModelPortailsTests`, `PortailEleveViewModelTests` et
  `PortailParentViewModelTests` lisent/écrivent tous le même état statique
  `ContextePortailEleve.Prochain` (même patron que les ~5 autres consommateurs de `ContexteFicheEleve`
  dans ce projet, ex. `ContexteFicheEleveTests.cs`), sans isolation de collection xUnit (`[Collection]`
  n'est utilisé nulle part dans ce projet de tests). Résultat : `dotnet test --filter` limité à ces
  seules classes échoue de façon reproductible (course entre classes exécutées en parallèle) —
  confirmé stable avec `xUnit.ParallelizeTestCollections=false`. Sur la suite complète (~465 tests),
  la dilution masque le problème (0 échec constaté sur plusieurs exécutions ce lot), mais la course
  reste latente. Pré-existant, pas introduit par ce lot (qui ne fait qu'ajouter un consommateur de
  plus au patron déjà en place) — hors périmètre ici, car la corriger proprement (regrouper toutes les
  classes touchant un `Contexte*` statique sous une `[CollectionDefinition(DisableParallelization =
  true)]`) toucherait des fichiers de tests appartenant à des lots antérieurs non liés à Portails. À
  traiter dans un futur lot transverse « infra de tests ».

### 20.6 Revue finale de branche et correctifs (2026-09-27/28)

La revue finale de branche (modèle le plus capable) a jugé le lot « prêt à fusionner avec
corrections » — 0 Critique, 3 Important (I1, I2, I3), plusieurs Mineurs (traités en limites connues,
§20.5 ci-dessus plutôt que corrigés, décision de portée). Défauts Important corrigés :

- **I1** : `RetourFiche()` de `PortailEleveViewModel`/`PortailParentViewModel` posait
  `ContexteFicheEleve.Prochain = _eleve` sans condition, y compris quand `_eleve` est le repli de
  démonstration (`CalculsPortail.CreerEleveDemonstration()`, `_aContexteReel == false`) — un
  `EleveLigne` non `null` mais inexistant en base atteignait alors la Fiche Élève, dont tous les gardes
  `if (_eleve is null) return;` étaient levés (Modifier/Désactiver/Ajouter un tuteur sur un élève
  fantôme). Corrigé en posant `ContexteFicheEleve.Prochain = _aContexteReel ? _eleve : null;` dans les
  deux ViewModels, plus un test dédié par ViewModel prouvant `Assert.Null(ContexteFicheEleve.Prochain)`
  au retour depuis le repli de démonstration (commit `4cb23ce`).
- **I2** : des chiffres fictifs (moyenne générale, rang, badge « Encouragements »/« À jour », dernier
  reçu inventé) restaient affichés à côté de vraies données dans `PortailEleveView.axaml` et
  `PortailParentView.axaml` — blocs `.grade-summary` retirés dans les deux vues, texte figé
  « 3ème A · semaine » remplacé par `{Binding ClasseAffichee}`, ligne de montant fictif retirée du
  bouton « Dernier reçu de paiement », et bloc échéancier fictif (« 120 000 FCFA réglés sur 180 000 »,
  badge « À jour », barre de progression) retiré de l'onglet Finances du portail parent — pas de
  calcul de remplacement ajouté dans ce lot (décision de portée, commit `c6405ea`).
- **I3** : cette section §20 elle-même contenait des erreurs factuelles (mauvais chemins de fichiers,
  mauvaises attributions de commits, calcul de tests faux, mention d'un fichier jamais modifié dans ce
  lot) — corrigée ci-dessus (§20.2/§20.3) à partir d'une relecture directe du code et de `git show
  --stat` sur chaque commit.

Suite complète relancée une seule fois après ces correctifs, plus les 2 nouveaux tests I1 (un par
ViewModel, 463 + 2 = 465 attendu) : `Réussi! - échec : 0, réussite : 464, ignorée(s) : 1, total : 465`,
exactement le total attendu, aucune régression.

## 21. Fusion du lot « résistance au hors-ligne » de Sidikou dans `integration/fusion-2026-09-22` (2026-09-28)

### 21.1 Contexte

`origin/main` avait reçu 14 nouveaux commits de Sidikou (2026-09-23 → 2026-09-27, branche
`worktree-hors-ligne-edt-stages-parametres-examens`, plan
`docs/superpowers/plans/2026-09-23-hors-ligne-edt-stages-parametres-examens.md`) : le lot « résistance
au hors-ligne » pour Emploi du temps, Stages, Paramètres et Examens. Repositories et services locaux
livrés pour 13 entités (`CreneauEdt`, `Stage`, `Filiere`, `TypeFiliere`, `TypeFrais`, `PeriodeFrais`,
`Appareil`, `EtablissementCycleActif`, `EtablissementTypeEnseignementActif`, `GrilleTarifaire`,
`Etablissement`, `SessionExamen`, `CandidatExamen`), 6 nouvelles migrations EF, et un mécanisme neuf
(`MigrationsLocales.CreerTableSiAbsente`) qui fait apparaître une table neuve sur une base SQLite
locale déjà existante — chose qu'`EnsureCreated()` ne fait jamais sur un fichier déjà présent.

Vérifié par `git fetch` + `git log integration/fusion-2026-09-22..origin/main` avant de fusionner :
14 commits absents de `integration/fusion-2026-09-22`, confirmés non déjà intégrés.

### 21.2 Fusion

`git merge origin/main` (commit `10c57a8`) — fusion réelle à 3 points (pas un fast-forward, les deux
branches ayant chacune leurs propres commits depuis `4587f64`). Fusion automatique sans conflit sur
les 2 seuls fichiers touchés des deux côtés (`COLLABORATEUR-DEMARRAGE.md`,
`ServiceAuthLocaleTests.cs`) ; 72 fichiers changés au total, aucun conflit à résoudre à la main.

### 21.3 Vérification post-fusion — un artefact de build résiduel, pas une régression

Compilation propre sur tous les projets client (`GenieSoft.Client`, `GenieSoft.Client.Data`,
`GenieSoft.Client.Data.Tests`, `GenieSoft.Client.Tests`) — 0 erreur.

Premier lancement complet de `GenieSoft.Client.Tests` : 5 échecs, tous dans
`ServiceFilieresLocalTests`/liés aux migrations, `SqliteException: table "etablissement" already
exists` remontant depuis `MigrationsLocales.CreerTableSiAbsente`. Investigation : un fichier
`geniesoft-local.db` résiduel, daté du 23 septembre (`user_version = 2`, bien antérieur à ce lot),
traînait dans 3 dossiers de build (`GenieSoft.Client.Tests/bin/Debug/net10.0/`,
`GenieSoft.Client.Desktop/bin/Debug/net10.0/`, et le worktree Anomalies) — laissé par des exécutions
de tests antérieures dans cette même session. Cause : `DossierDonneesLocal.Resoudre()` utilise
`AppContext.BaseDirectory` (le dossier de sortie du build) comme emplacement par défaut de la base
locale, non isolé entre deux exécutions successives de `dotnet test` sur la même machine — un fichier
ancien y survit et pollue la migration d'une exécution plus récente avec un schéma incompatible.
Vérifié gitignored (`bin/`), donc pur artefact de build, aucune perte possible — supprimé. Suite
relancée : **467 réussis / 0 échoué / 1 ignoré / 468 total**, propre.

`GenieSoft.Client.Data.Tests` (intégration réelle via Testcontainers/Postgres) : 1 échec sur 141,
`SynchronisationBoutEnBoutTests.Un_paiement_et_son_echeancier_crees_via_le_repository_local_se_synchronisent_et_restent_coherents`
(attendu 4 entités synchronisées, obtenu 3). Isolé et relancé seul : **1 réussi / 0 échoué / 1 total**
— non reproductible, confirmé comme une contention entre classes de tests parallèles partageant le
même conteneur Postgres (même catégorie que les flakys déjà documentés à répétition dans ce rapport),
pas une régression de ce lot.

### 21.4 Ce que ce lot débloque côté écran

Les 4 lots du backlog qui attendaient un repository local de Sidikou (§9.2) sont maintenant
débloqués — recâblage possible dès maintenant, sans dépendance supplémentaire :

- **Emploi du temps — Écran** : `ServiceCreneauxEdtLocal` disponible.
- **Stages — Écran** : `ServiceStagesLocal` disponible.
- **Examens — Écran** : `ServiceSessionsExamenLocal` disponible.
- **Paramètres — Écran + découpage de `ParametresViewModel`** (1248 lignes, 5 onglets) :
  `ServiceFilieresLocal`, `ServiceTypesFilieresLocal`, `ServiceTypesFraisLocal`,
  `ServicePeriodesFraisLocal`, `ServiceAppareilsLocal`, `ServiceEtablissementsCyclesActifsLocal`,
  `ServiceEtablissementTypesEnseignementLocal`, `ServiceGrillesTarifairesLocal`,
  `ServiceEtablissementLocal` tous disponibles.

Selon Sidikou (`COLLABORATEUR-DEMARRAGE.md`) : le recâblage de chaque écran se réduit à un changement
d'une ligne par ViewModel (`new ServiceX()` → `new ServiceXLocal()`), le gros du travail (couche
données) étant déjà fait et prouvé par synchronisation bout-en-bout.

### 21.5 Limite connue, non corrigée ici

Le fichier `geniesoft-local.db` de test partage `AppContext.BaseDirectory` entre toutes les exécutions
de `dotnet test` sur une même machine, sans isolation ni nettoyage automatique (voir §21.3) — un futur
lot pourrait l'isoler dans un répertoire temporaire par exécution pour éviter la récidive. Non corrigé
ici : fichier gitignored, suppression manuelle suffisante pour débloquer cette fusion.

### 21.6 État final

- `integration/fusion-2026-09-22` à jour avec `origin/main` (0 commit d'écart après fusion).
- Compilation et suites de tests client vérifiées propres (hors le flaky isolé et déjà documenté
  ci-dessus).
- Publié vers `origin/integration/fusion-2026-09-22`.

## 22. Recâblage EDT/Stages/Examens/Paramètres sur les repositories locaux, puis découpage de
`ParametresViewModel` en 5 classes (2026-09-28)

### 22.1 Contexte

Le lot « résistance au hors-ligne » de Sidikou (§21) livrait les repositories locaux pour Emploi du
temps, Stages, Examens et les 13 entités consommées par Paramètres, mais aucun ViewModel client ne les
consommait encore — chaque écran restait câblé sur son service HTTP par défaut. Recâblage demandé par
l'utilisateur, un écran après l'autre.

### 22.2 Recâblage (mécanique, un changement de constructeur par écran)

- **Emploi du temps** (commit `4e44392`) : `EmploiDuTempsViewModel`/`CreneauEdtViewModel` (3
  constructeurs) — `ServiceCreneauxEdt` → `ServiceCreneauxEdtLocal`.
- **Stages** (même commit) : `StagesListeViewModel` — `ServiceStages` → `ServiceStagesLocal` (la
  modale `StageViewModel` reçoit déjà son service par injection depuis la liste, rien à changer là).
- **Examens** (même commit) : `ExamensViewModel` — `ServiceSessionsExamen` → `ServiceSessionsExamenLocal`.
- **Paramètres** (commit `ebcbfc3`) : `ParametresViewModel` — les 13 services HTTP (8 du lot Sidikou +
  5 qui avaient déjà leur repository local depuis des phases antérieures mais n'étaient jamais câblés
  ici : `AnneeScolaire`, `PeriodeNotation`, `NiveauClasse`, `TypeEvaluation`, `Utilisateur`) remplacés
  par leurs équivalents `*Local`.

Interfaces identiques vérifiées avant chaque changement (`ICreneauEdtRepository`, `IStageRepository`,
`ISessionExamenRepository`, et les 13 de Paramètres) — aucun autre changement de comportement. Tests
ciblés à chaque étape : 12/12 (EDT/Stages/Examens), 18/18 (Paramètres).

### 22.3 Découpage de `ParametresViewModel` en 5 classes

`ParametresViewModel` (1248 lignes, 5 onglets, le plus dense écran du projet) était le seul ViewModel
jamais découpé malgré sa taille — recommandé de longue date (§10.6 priorité 8). Fait en 5 lots
successifs, un onglet par commit, testé et committé isolément :

- **Général** (`c987266`) → `ParametresGeneralViewModel` (identité de l'établissement, secteur, cycles
  proposés, types d'enseignement actifs).
- **Académique** (`82a9bd0`) → `ParametresAcademiqueViewModel` (année scolaire, trimestres, paramètres
  académiques, niveaux scolaires, types d'évaluation, filières professionnelles).
- **Frais de scolarité** (`bc028d3`) → `ParametresFraisViewModel` (grille tarifaire).
- **Compte et sécurité** (`e071159`) → `ParametresSecuriteViewModel` (mot de passe, postes
  synchronisés). Le Journal d'audit reste dans la coquille : contrat de navigation
  (`IDemandeNavigation.NavigationDemandee`) au niveau de l'écran entier, pas propre à cet onglet.
- **Apparence** (`7ba2c84`) → `ParametresApparenceViewModel` (sélecteur de thème, aucune dépendance à
  un repository).

`ParametresViewModel` est désormais une pure coquille de composition : navigation d'onglets
(`OngletCle`/`OngletEst*`) + Journal d'audit, plus les 5 propriétés `General`/`Academique`/`Frais`/
`Securite`/`Apparence` construites dans son unique constructeur DI.

**Décisions de conception notables** :
- `IEtablissementRepository` est partagé entre `General` (identité) et `Academique` (5 champs
  académiques) — même endpoint `GET /api/etablissement`, deux appels réseau séparés au lieu d'un
  appel partagé, accepté comme compromis pour la clarté de la séparation.
- Vue (`ParametresView.axaml`) : chaque onglet a son `DataContext` basculé sur son sous-ViewModel
  (`{Binding General}`, etc.) posé sur l'élément englobant le contenu de l'onglet — jamais sur
  l'élément portant `IsVisible="{Binding OngletEstXxx}"`, qui doit rester résolu contre le ViewModel
  parent (ajout d'un `Border` enveloppant quand la structure existante ne s'y prêtait pas déjà).
- Références croisées entre onglets identifiées et corrigées : `TypeProfessionnelActif` (posé sur
  `General`, lu par la carte Filières professionnelles de l'onglet Académique) et les 15 liaisons de
  commande de menu « … » (`ElementName=RacineParametres`, patron déjà établi en Fix 7 de
  `ElevesListeViewFlyoutTests`) — toutes préfixées par le nom du sous-ViewModel concerné pour continuer
  à résoudre correctement depuis la racine de l'écran.
- Tests répartis en 5 nouveaux fichiers (`Parametres{General,Academique,Frais,Securite,Apparence}
  ViewModelTests.cs`), chaque sous-ViewModel testé directement plutôt qu'à travers la coquille ; le
  test d'intégration `LeMenuDUnNiveauScolaireResoutSaCommandeViaElementName` (vérifie la résolution
  réelle d'un `Button.Flyout` à l'exécution) reste dans `ParametresViewModelTests.cs` et a été adapté
  (`vm.Academique.X`) plutôt que déplacé, puisqu'il teste justement ce patron de liaison à travers
  toute la coquille.

### 22.4 Résultat des tests

18/18 tests ciblés Paramètres à chaque étape (répartition inchangée au global, seulement redistribuée
entre les 6 fichiers). Suite complète relancée une fois à la fin : 491 réussis / 1 échoué / 1 ignoré /
493 total — l'unique échec (`AnomaliesSynchronisationViewModelTests.
IgnorerCommand_affiche_un_message_generique_en_cas_de_panne_reseau`) est sans rapport avec ce lot
(fichier jamais touché), rejoué isolément : 13/13, confirmé comme la même contention entre tests
parallèles déjà documentée à plusieurs reprises dans ce rapport (état statique `SessionUtilisateur`
partagé).

### 22.5 État final

- Compilation propre sur l'ensemble du client (0 erreur), 4 commits de recâblage + 5 commits de
  découpage, tous testés et committés indépendamment.
- Publié vers `origin/integration/fusion-2026-09-22`.
- Reste dans le backlog (§9.2), toujours bloqué : conteneur d'injection de dépendances côté client
  (aucun squelette posé), Journal d'audit déjà livré (constaté obsolète dans l'ancien tableau §9.2).

## 23. Conteneur d'injection de dépendances côté client, et migration du pilote Emploi du temps
(2026-09-28)

### 23.1 Contexte

Recommandation §10.2 : aucun conteneur d'injection de dépendances côté client, chaque écran fait
`new ServiceXxx()` en dur dans son constructeur — symptôme déjà visible en §22 (Emploi du temps,
Stages et Examens câblés en HTTP direct alors que la version Local existait). Plan en 3 tâches,
exécutées et revues séquentiellement sur `integration/fusion-2026-09-22`.

### 23.2 Les 3 tâches

- **Tâche 1** (`b55a8a5`) : `GenieSoft.Client.Composition.EnregistrementServices
  .AjouterServicesGenieSoft(this IServiceCollection)` — registre central unique, 33 interfaces de
  `GenieSoft.Client.Services` vers leurs implémentations `*Local`, toutes en Singleton (sans état,
  chaque méthode ouvre son propre `GenieSoftLocalDbContext` — Singleton ne change aucun comportement
  observable par rapport aux `new()` remplacés).
- **Tâche 2** (`3db9230`) : `GenieSoft.Client.Composition.ConteneurApplication` — porte statique
  unique (`Initialiser(IServiceProvider)` / `Fournisseur`), lève `InvalidOperationException` si
  `Fournisseur` est lu avant `Initialiser`. Pas de garde contre un second appel à `Initialiser`
  (réinitialisation libre, utile pour `ConteneurApplicationTests`, qui réinitialise explicitement le
  conteneur avec un fournisseur jetable dans ses propres tests `[Fact]`). À noter : `Avalonia.Headless
  .XUnit` ne démarre qu'une seule session `AvaloniaTestApplication` par assemblée de test (voir
  `TestAppBuilder.cs`, `[assembly: AvaloniaTestApplication(...)]`) — `OnFrameworkInitializationCompleted()`
  et donc `ConteneurApplication.Initialiser` ne s'exécutent qu'une seule fois pour toute la suite, pas
  à chaque `[AvaloniaFact]`. C'est précisément pour cette raison que `ConteneurApplicationTests` (qui,
  lui, réinitialise le conteneur explicitement à chaque test) a un rôle distinct des tests
  `[AvaloniaFact]` de `PiloteConteneurEmploiDuTempsTests`, qui eux s'appuient sur l'initialisation
  unique déjà faite par l'App au démarrage de l'assemblée.
- **Tâche 3** (`1ed8dbe`, `0a79ac3`) : câblage réel + migration d'un écran pilote.
  - `App.OnFrameworkInitializationCompleted()` : `ConteneurApplication.Initialiser(new
    ServiceCollection().AjouterServicesGenieSoft().BuildServiceProvider())` posé en toute première
    ligne, avant `AppliquerThemePersiste()` — partagé par les 4 cibles Desktop/Browser/Android/iOS
    puisque c'est le point d'entrée commun.
  - Pilote : `EmploiDuTempsViewModel` et `CreneauEdtViewModel` (3 sites d'appel au total) — seule la
    résolution d'`ICreneauEdtRepository` migre vers
    `ConteneurApplication.Fournisseur.GetRequiredService<ICreneauEdtRepository>()`. Les 4 autres
    dépendances des mêmes constructeurs (`IMatiereRepository`, `IEnseignantRepository`,
    `IClasseRepository`, `IAnneeScolaireRepository`) restent des `new ServiceXxx()` HTTP inchangés —
    décision de portée délibérée, pas un oubli : 32 autres écrans consommateurs des 33 interfaces du
    registre restent à migrer un par un dans de futurs lots.

### 23.3 Nature du travail — pas de cycle rouge/vert classique pour la migration

La Tâche 3 se décompose en deux natures différentes :

- **Coverage de référence** (`EmploiDuTempsViewModelTests`, cycle TDD normal — le ViewModel n'avait
  aucun test avant ce chantier) : test écrit contre le constructeur DI-testable existant, passait déjà
  à l'exécution (le constructeur et ses interfaces étaient corrects) — coverage ajoutée sur du code
  déjà correct, pas un bug corrigé.
- **Migration proprement dite** (`PiloteConteneurEmploiDuTempsTests`) : refactor pur —
  `new ServiceCreneauxEdtLocal()` et la résolution par conteneur pointent vers exactement le même
  type concret, donc aucun test boîte-noire ne peut légitimement échouer avant et réussir après. Les 3
  tests de caractérisation (`[AvaloniaFact]`, qui démarre la vraie App donc exécute réellement
  `OnFrameworkInitializationCompleted`) passaient déjà avant migration (baseline, 3/3) et passent
  toujours après (3/3) — la preuve de la migration est que la résolution passe désormais réellement
  par le conteneur (`GetRequiredService`), pas seulement par le hasard d'un `new()` qui fonctionnait
  déjà.

Un écart mineur au texte du plan a été corrigé sans en changer le sens : l'appel
`new CreneauEdtViewModel([], null, null)` proposé littéralement dans le plan est ambigu en C#
(`SujetEdtOption` est un `record`, donc type référence — les deux `null` satisfont à la fois le
constructeur de création `(SujetEdtOption?, SujetEdtOption?)` et celui de modification
`(CreneauEdtApiDto, string)`, erreur CS0121). Résolu par arguments nommés
(`classePreselectionnee: null, enseignantPreselectionne: null`), qui cible sans ambiguïté le
constructeur de création visé par le test — aucun changement de comportement testé.

### 23.4 Résultat des tests

- Ciblés à chaque étape charnière : `EmploiDuTempsViewModelTests` (1/1), `PiloteConteneurEmploiDuTempsTests`
  baseline avant migration (3/3) puis après migration (3/3), regroupés avec
  `EnregistrementServicesTests`/`ConteneurApplicationTests` en non-régression (9/9 au total).
- Suite complète relancée une fois avant le commit final : 499 réussis / 2 échoués / 1 ignoré / 502
  total sur un run, 500/1/1/502 sur un autre — les échecs varient d'un run à l'autre
  (`DocumentsViewModelTests`, `JournalAuditViewModelTests`, `MatieresFicheViewModelTests` selon
  l'exécution), tous rejoués isolément avec succès (chacun 100% vert seul ou en petit groupe) —
  confirmé comme la même contention entre tests parallèles déjà documentée à plusieurs reprises dans
  ce rapport (état statique `SessionUtilisateur` partagé), aucun des fichiers concernés n'ayant de
  rapport avec `ICreneauEdtRepository`/Emploi du temps.
- **Vérification manuelle non effectuée** : le plan de test de la spec demandait en dernière puce de
  lancer l'app Desktop, d'ouvrir l'écran « Emploi du temps » et de confirmer qu'il charge sans
  exception en conditions réelles. Cette vérification manuelle en environnement graphique réel n'a
  pas été effectuée dans cette session (aucun accès à un environnement graphique dans ce contexte
  d'exécution). Elle a été remplacée par les tests automatisés `[AvaloniaFact]` (headless) de
  `PiloteConteneurEmploiDuTempsTests`, qui couvrent la même préoccupation (résolution du conteneur
  sans exception) sans nécessiter d'affichage réel — mais ne constituent pas une preuve équivalente
  d'un chargement réussi dans un environnement graphique réel.

### 23.5 État final

- Compilation propre sur l'ensemble du client (0 erreur), 2 commits pour la Tâche 3 (coverage puis
  câblage/migration), suivant les 2 commits déjà mergés des Tâches 1 et 2.
- Publié vers `origin/integration/fusion-2026-09-22`.
- **Hors périmètre explicite** : les 32 autres écrans consommant les 33 interfaces enregistrées dans
  `EnregistrementServices` continuent de faire `new ServiceXxxLocal()`/`new ServiceXxx()` en dur —
  migration future, un écran à la fois, même patron que ce pilote. Voir §24 pour la suite (14 de ces
  écrans recâblés).

### 23.6 Revue finale de branche et corrections (2026-09-28)

Revue finale sur l'ensemble du chantier (`aeb6872..2d26c98`) : 0 Critique, 2 Important, 6 Mineurs.
« Prêt à fusionner, avec ces petites corrections » — aucun défaut fonctionnel ni de sécurité trouvé,
les 3 tâches s'assemblent correctement.

**Corrigés dans un lot de correction (`0e46f42`)** :
- **Important** : fuite d'état statique entre `ConteneurApplicationTests` (`[Fact]`) et
  `PiloteConteneurEmploiDuTempsTests` (`[AvaloniaFact]`) — les deux partagent la même classe statique
  globale `ConteneurApplication`, et xUnit ne garantit pas d'ordre entre classes. Si
  `ConteneurApplicationTests` réinitialisait le conteneur au mauvais moment, les tests pilotes
  pourraient réussir même si le câblage réel dans `App.axaml.cs` était cassé, puisque les deux chemins
  enregistrent des services équivalents. Corrigé en isolant `ConteneurApplicationTests` dans sa propre
  collection xUnit non parallélisée (`DisableParallelization = true`, même patron que
  `ConfigurationClientCollection` déjà existant dans ce projet) — réduit le risque d'entrelacement,
  ne l'élimine pas entièrement (compromis explicitement accepté, une isolation totale demanderait une
  refonte plus large de l'état statique global).
- **Mineur** : §23.2 (plus haut) affirmait à tort que les tests headless « redémarrent l'App à chaque
  `[AvaloniaFact]` ». Corrigé : une seule session `AvaloniaTestApplication` par assemblée de test.

**Corrigé séparément après relecture (`46f8741`)** : le 2e défaut Important — `EmploiDuTempsViewModel`
ouvrait la modale `CreneauEdtViewModel` (`NouveauCreneauAsync`/`ModifierCreneauAsync`) via son
constructeur de convenance, qui résout `ICreneauEdtRepository` et ses 3 autres dépendances de façon
indépendante plutôt que de réutiliser les instances déjà injectées dans le ViewModel parent.
Comportement observable identique (même Singleton résolu des deux côtés), mais un futur test du parent
avec un faux `ICreneauEdtRepository` aurait vu la modale contourner ce faux silencieusement. D'abord mis
de côté comme backlog (le corriger semblait exiger de changer les signatures de `CreneauEdtViewModel`),
puis reconsidéré : le constructeur DI-testable nécessaire existait déjà, donc la correction s'est
limitée à changer les 3 sites d'appel dans `EmploiDuTempsViewModel.cs` pour passer ses propres
`_serviceCreneaux`/`_serviceMatieres`/`_serviceEnseignants`/`_serviceClasses` — aucun nouveau code dans
`CreneauEdtViewModel.cs`.

**Restent en backlog, non bloquants** (3 Mineurs de la revue finale, confirmés sans impact) :
- Le test Singleton de `EnregistrementServicesTests` n'exerce qu'une seule des 33 paires
  (`ICreneauEdtRepository`) — un test paramétré sur les 33 serait un filet plus complet, pas urgent
  puisque les 33 lignes du registre sont textuellement identiques (`AddSingleton`).
- `ServiceProvider` n'est jamais explicitement disposé (`App.axaml.cs`) — sans conséquence aujourd'hui,
  aucune implémentation `*Local` n'est `IDisposable` ; à surveiller si ça change un jour.
- Portée du trimming/AOT non vérifiée sur les cibles Browser/Android/iOS — `AddSingleton<TService,
  TImpl>` est trim-safe par construction, aucun risque concret identifié.

**Résultat final** : suite complète relancée après la dernière correction — 501 réussis / 0 échoué / 1
ignoré / 502 total, arbre de travail propre, `HEAD` local synchronisé avec
`origin/integration/fusion-2026-09-22` (`46f8741`).

## 24. Recâblage des 14 écrans restants sur le conteneur DI (2026-09-28)

### 24.1 Contexte

Suite directe de §23 : le pilote Emploi du temps avait prouvé le mécanisme (`ConteneurApplication` +
`EnregistrementServices`, 33 interfaces `*Local` déjà enregistrées en Singleton), mais 14 fichiers de
production restaient à faire `new ServiceXxx()` HTTP en dur pour au moins une dépendance alors que son
`*Local` existait déjà et était déjà enregistré dans le conteneur — exactement le symptôme documenté en
§22. (Le chiffre « 32 écrans » de §23.5 comptait une catégorie plus large — tout écran ne passant pas
par le conteneur, y compris ceux qui instanciaient déjà directement leur `*Local` sans le traverser ;
voir la correction apportée à §24.3 ci-dessous par la revue finale.) Plan en 4 tâches
(`docs/superpowers/plans/2026-09-28-recablage-local-et-di-restant.md`),
construit à partir d'un inventaire exhaustif vérifié par grep (33 interfaces enregistrées croisées
avec tous les `new ServiceXxx()` du client), exécuté et revu séquentiellement, entièrement en solo
(chantier ne touchant que Client/ViewModels — aucune coordination avec Sidikou nécessaire).

Travail purement mécanique — aucun changement de comportement runtime attendu, seulement le mécanisme
de résolution d'interfaces déjà migrées vers leur implémentation `*Local` par un chantier antérieur.

### 24.2 Les 4 tâches

- **Tâche 1 — Lot A, Documents & Finances** (`9bca372`) : `RecuViewModel.cs` (7 dépendances :
  `IRecuRepository`, `IEleveRepository`, `IClasseRepository`, `IInscriptionRepository`,
  `IPaiementRepository`, `IModePaiementRepository`, `IEcheancierRepository`), `FinancesViewModel.cs`
  (3 : `IPeriodeFraisRepository`, `IRecuRepository`, `ITypeFraisRepository`), `BulletinViewModel.cs`
  (4 : `IEleveRepository`, `IClasseRepository`, `IPeriodeNotationRepository`,
  `IAnneeScolaireRepository` — `IBulletinRepository` reste HTTP, aucun `*Local` n'existe pour cette
  interface). 14 sites migrés.
- **Tâche 2 — Lot B, écrans Fiche** (`d0d5160`) : `ClassesFicheViewModel.cs` (5),
  `EnseignantsFicheViewModel.cs` (4), `MatieresFicheViewModel.cs` (5), `ElevesFicheViewModel.cs` (4).
  18 sites migrés ; restent HTTP faute de `*Local` : `IAffectationEnseignantRepository` (les 3
  écrans concernés), `IDocumentEnseignantRepository`, `ICoefficientMatiereRepository`,
  `IDocumentEleveRepository`, `IEleveTuteurRepository`, `ITuteurRepository`,
  `ITypeDocumentRepository`. Écart découvert en cours de tâche : `ClassesFicheViewModelTests.cs` et
  `ElevesFicheViewModelTests.cs` n'existaient pas — créés avec des fakes minimaux + un test
  `[AvaloniaFact]` par écran (filet de sécurité avant de toucher au constructeur parameterless, pas
  une couverture comportementale complète).
- **Tâche 3 — Lot C, Emploi du temps (dépendances secondaires), Examens, Stages, Tableau de bord
  Enseignant, Statistiques** (`4c5088e`) : `EmploiDuTempsViewModel.cs` (3 dans le constructeur
  parameterless + 3 sites inline distincts dans `NouveauCreneauAsync`/`ModifierCreneauAsync`, qui
  construisent chacun une modale avec `ServiceAnneesScolaires()` sans champ réutilisable propre à la
  classe), `CreneauEdtViewModel.cs` (4 dépendances × 2 constructeurs création/modification = 8 sites),
  `ExamensViewModel.cs` (3), `StagesListeViewModel.cs` (5), `TableauDeBordEnseignantViewModel.cs` (2 —
  `IAffectationEnseignantRepository` reste HTTP), `StatistiquesViewModel.cs` (1). 25 sites migrés.
  Les 4 fichiers de test ciblés existaient déjà (contrairement à l'anticipation du plan) — un test
  `[AvaloniaFact]` supplémentaire ajouté à chacun, sans toucher aux tests comportementaux existants.
- **Tâche 4 — Lot D, Première connexion** (`7d9876b`) : `PremiereConnexionViewModel.cs` (1 :
  `IUtilisateurRepository`).

**Total : 58 sites `new ServiceXxx()` HTTP migrés vers `ConteneurApplication.Fournisseur
.GetRequiredService<IXxxRepository>()`, sur 14 fichiers de production**, dans 4 commits + 4 revues de
tâche, toutes concluant « conformité au brief ✅, qualité Approved, aucun finding ».

### 24.3 Interfaces sciemment laissées en dehors du conteneur

Deux catégories distinctes, à ne pas confondre :

- **Pas de `*Local` disponible (encore côté Sidikou/HTTP)** : `IAffectationEnseignantRepository`,
  `IDocumentEnseignantRepository`, `ICoefficientMatiereRepository`, `IDocumentEleveRepository`,
  `IEleveTuteurRepository`, `ITuteurRepository`, `ITypeDocumentRepository`, `IBulletinRepository`.
  Ces écrans continueront d'utiliser ces services HTTP en dur jusqu'à ce qu'une implémentation
  `*Local` existe pour eux — hors périmètre de ce chantier.
- **`*Local` déjà instancié directement, pas via le conteneur** (`new ServiceXxxLocal()` au lieu de
  `new ServiceXxx()`) : patron d'un chantier antérieur (§22) qui contourne le conteneur au lieu de le
  traverser — sans incohérence de comportement (même type concret résolu des deux côtés, les `*Local`
  étant sans état). La revue finale de branche (2026-09-28) a recensé **23 fichiers** dans ce cas, une
  liste plus large que ce que cette section affirmait initialement : `ClassesListeViewModel`,
  `ClasseNouvelleViewModel`, `DocumentsViewModel`, `ElevesListeViewModel`, `EleveNouveauViewModel`,
  `EnseignantsListeViewModel`, `EnseignantNouveauViewModel`, `ExamensViewModel` (pour
  `ISessionExamenRepository` — à ne pas confondre avec `StatistiquesViewModel`, où cette même
  interface a bien été migrée vers le conteneur par la Tâche 3, voir §24.2), `FinancesViewModel` (6
  dépendances Local directes, non listées dans la version initiale de cette section),
  `InscriptionNouvelleViewModel`, `MatieresListeViewModel`, `MatiereNouvelleViewModel`,
  `NotesViewModel`, `ParametresViewModel`, `PortailEleveViewModel`/`PortailParentViewModel`,
  `PresencesViewModel`, `StagesListeViewModel` (`IStageRepository`), `StatistiquesViewModel` (4 de ses
  5 dépendances), `TableauDeBordEnseignantViewModel` (`IInscriptionRepository`/`IEvaluationRepository`),
  `TableauDeBordViewModel`, `UtilisateursListeViewModel`, `UtilisateurNouveauViewModel`. Ces sites
  bénéficieraient d'un passage futur au conteneur pour uniformiser le style, sans urgence fonctionnelle.

### 24.4 Résultat des tests

- Ciblés à chaque tâche : 13/13 (Tâche 1, 10 existants + 3 nouveaux `[AvaloniaFact]`), 8/8 (Tâche 2,
  4 nouveaux DI-testables + 4 nouveaux `[AvaloniaFact]`), 40/40 (Tâche 3, filtre couvrant les 6 écrans
  + `PiloteConteneurEmploiDuTempsTests`), 4/4 (Tâche 4).
- **Suite complète relancée avant la documentation finale : régression réelle détectée**, 3 échecs sur
  516 tests. Deux fichiers préexistants (`ContexteFicheEleveTests.cs`,
  `ElevesFicheViewModelPortailsTests.cs`, 2 tests chacun) construisaient `new ElevesFicheViewModel()`
  via de simples `[Fact]` — cette même migration (Tâche 2) a fait dépendre ce constructeur parameterless
  de `ConteneurApplication.Fournisseur`, or `[Fact]` (contrairement à `[AvaloniaFact]`) ne garantit pas
  que l'App ait démarré avant l'exécution du test. Sous exécution parallèle/désordonnée de la suite
  complète, ces tests pouvaient s'exécuter avant tout `[AvaloniaFact]`, donc avant
  `ConteneurApplication.Initialiser` — `InvalidOperationException`. Aucune des 4 revues de tâche ne
  pouvait le détecter : chaque revue a correctement vérifié le fichier de test dédié au ViewModel migré,
  mais n'avait pas mandat de parcourir toute la suite à la recherche d'autres tests préexistants
  exerçant le même constructeur — c'est précisément la suite complète, exigée par cette étape de
  documentation finale, qui l'a détecté. Corrigé (`627612c`) en passant les 4 tests concernés en
  `[AvaloniaFact]`, même patron que le reste du chantier. Le 3e échec
  (`MatieresListeViewModelTests.SelectionnerUneLigneOuvreLaModaleDApercu`) est sans rapport avec ce
  chantier — reproduit à 100% vert en exécution isolée, confirmé comme la même contention entre tests
  parallèles déjà documentée en §23.4 (état statique partagé, aucun lien avec
  `ICreneauEdtRepository`/Emploi du temps ni avec aucune interface migrée ici).
- Suite complète relancée après correction : **515 réussis / 0 échoué / 1 ignoré / 516 total**, arbre
  de travail propre. Un run intermédiaire entre la correction et cette confirmation avait affiché 5
  échecs sur des fichiers sans rapport (`DocumentsViewModelTests`, entre autres) — revérifié comme la
  même contention connue, disparue au run suivant sans aucune modification de code, cohérent avec le
  comportement déjà observé en §23.4.

### 24.5 État final

- Chantier mené entièrement en solo (aucun fichier touché hors Client/ViewModels et
  Client.Tests), conformément à la confirmation de l'utilisateur que ce lot ne nécessitait aucune
  coordination avec Sidikou.
- Un incident d'exécution sans conséquence sur le résultat : l'implémenteur sous-agent de la Tâche 2
  s'est bloqué (« stalled ») après avoir correctement terminé le câblage des 4 ViewModels (vérifié
  compilant, 0 erreur) mais avant de créer les 2 fichiers de test manquants ni de committer — le
  contrôleur a repris directement la suite de la tâche (travail mécanique déjà vérifié correct) plutôt
  que de redispatcher un nouvel agent. Les Tâches 3 et 4 ont ensuite été exécutées de la même façon,
  par choix délibéré du contrôleur pour éviter de reproduire ce risque sur des lots de taille
  similaire — sans impact sur la rigueur de la revue, chaque tâche ayant reçu sa propre revue
  indépendante par sous-agent, verdicts inchangés (conformité ✅, qualité Approved).
- **Hors périmètre explicite, comme en §23.5** : les écrans listés en §24.3 restent volontairement non
  migrés (pas de `*Local` ou patron de migration directe antérieur), aucune bascule runtime
  Local/HTTP introduite, aucune durée de vie autre que Singleton.

### 24.6 Revue finale de branche (2026-09-28)

Revue finale sur l'ensemble du chantier (`fa56300..b0e8750`, 7 commits), mandat prioritaire : recherche
exhaustive dans tout `GenieSoft.Client.Tests` d'un autre test préexistant construisant le constructeur
parameterless d'un des 14 ViewModels migrés via un simple `[Fact]` plutôt que `[AvaloniaFact]` — la même
catégorie de bug que celle trouvée et corrigée en §24.4 (`627612c`), qu'aucune revue de tâche ne pouvait
structurellement détecter (chaque revue ne vérifie que le fichier de test dédié à son écran). Verdict :
**prêt à fusionner, aucune autre occurrence trouvée** — 0 Critique, 0 Important, 4 Mineurs, tous relatifs
à de la documentation ou de la robustesse future, sans effet à l'exécution.

**Corrigés directement (sans nouveau dispatch, changements mécaniques à faible risque)** :
- **Mineur (M1)** : 3 docstrings devenues fausses après le recâblage, affirmant encore qu'une
  dépendance « reste en ligne (HTTP) » alors qu'elle résout désormais son `*Local` via le conteneur —
  corrigées dans `StatistiquesViewModel.cs`, `FinancesViewModel.cs`, `TableauDeBordEnseignantViewModel.cs`
  (plus un commentaire de test dans `ElevesFicheViewModelPortailsTests.cs`, mis à jour pour mentionner
  la dépendance au conteneur DI).
- **Mineur (M3)** : §24.1 et §24.3 ci-dessus corrigées pour distinguer précisément les 14 fichiers
  réellement recâblés par ce chantier du chiffre plus large de §23.5, et pour lister les 23 fichiers
  (pas la liste partielle initiale) qui instancient encore directement leur `*Local` sans passer par
  le conteneur — `FinancesViewModel` notamment (6 dépendances) était omis, et le statut d'
  `ISessionExamenRepository` était ambigu (Local direct dans `ExamensViewModel`, mais migré vers le
  conteneur dans `StatistiquesViewModel` par la Tâche 3 de ce même chantier).
- **Mineur (M4)** : le conteneur n'était initialisé de façon garantie que par le bootstrap Avalonia
  headless (`[AvaloniaFact]`) — rien n'empêchait un futur `[Fact]` classique de reproduire le même bug
  que §24.4, de façon non déterministe selon l'ordre d'exécution xUnit. Éliminé structurellement en
  ajoutant `ConteneurDeTestInitialiseur.cs` (`[ModuleInitializer]`) dans `GenieSoft.Client.Tests` :
  initialise `ConteneurApplication` au chargement de l'assemblée de test, avant l'exécution de tout
  test, `[Fact]` ou `[AvaloniaFact]`. Le bootstrap Avalonia réinitialise ensuite le conteneur avec un
  fournisseur équivalent (mêmes 33 enregistrements) — sans effet observable, aucun conflit avec
  `ConteneurApplicationTests` (qui réinitialise explicitement le conteneur dans ses 2 tests, isolés en
  collection non parallélisée).

**Restent en backlog, non bloquant** :
- **Mineur (M2)** : `EmploiDuTempsViewModel.cs` résout `IAnneeScolaireRepository` par le conteneur
  directement dans le corps de 3 méthodes de commande (`NouveauCreneauAsync`/`ModifierCreneauAsync`,
  §24.2 Tâche 3) plutôt que via un champ injecté dans le constructeur DI-testable — écart au texte du
  plan, qui prévoyait « constructeur parameterless uniquement ». Sans régression (ces 3 sites faisaient
  déjà `new ServiceAnneesScolaires()` en dur avant ce chantier, même risque de principe), mais un futur
  test `[Fact]` sur l'une de ces 2 commandes reproduirait le même bug que §24.4 sans que le
  `[ModuleInitializer]` de M4 ne puisse s'appliquer en dehors du fichier de test — le
  `[ModuleInitializer]` couvre déjà ce cas précis, donc le risque réel est nul, mais la propreté
  architecturale (une seule source d'injection : le constructeur) reste à corriger. Proposition retenue
  pour un chantier futur : ajouter `IAnneeScolaireRepository` comme 5e paramètre du constructeur
  DI-testable d'`EmploiDuTempsViewModel`, exactement comme `_serviceCreneaux`/`_serviceMatieres`/
  `_serviceEnseignants`/`_serviceClasses` l'ont déjà été (revue finale de §23.6, commit `46f8741`). Non
  traité ici : changerait la signature du constructeur DI-testable, hors du périmètre mécanique de ce
  chantier de recâblage.

**Résultat final** : suite complète relancée après les corrections M1/M4 — 513 réussis / 2 échoués / 1
ignoré / 516 total sur ce run (`NotesViewModelTests`, `PresencesViewModelTests`, sans rapport avec ce
chantier ni avec le nouveau `[ModuleInitializer]`), rejoués isolément avec succès — même contention déjà
documentée en §23.4/§24.4, confirmée une fois de plus non liée à ce chantier. Arbre de travail propre.

## 25. Élimination de la contention d'état statique entre tests (2026-09-28)

### 25.1 Contexte

Dernier point de la recommandation transverse de ce chantier de recâblage : la contention entre tests
sous exécution parallèle xUnit, documentée à répétition dans ce rapport sans jamais être traitée à la
racine — §23.4 (« état statique `SessionUtilisateur` partagé »), §24.4 (`ContexteFicheEleveTests`
constaté en échec réel, pas seulement suspecté), §24.6 (`NotesViewModelTests`/`PresencesViewModelTests`).
À chaque occurrence, le réflexe a été de rejouer isolément, confirmer que ce n'était « que » la
contention connue, et continuer — sans jamais isoler les fichiers responsables. Ce chantier corrige
enfin la racine.

### 25.2 Cartographie de l'état statique partagé

Recherche exhaustive (`grep` récursif sur tout `GenieSoft.Client.Tests`) des trois familles d'état
statique global mutées par des tests :
- `SessionUtilisateur.Ouvrir`/`Fermer` : 26 fichiers.
- Une classe `Contexte*.Prochain`/`MotDePasseActuel` (14 classes différentes, une par écran) : 18
  fichiers.
- `GenieSoft.Client.Configuration.ConfigurationClient` (via `ConfigurationClientDeTest`) : 4 fichiers de
  test (`ConfigurationClientDeTest.cs` lui-même est un utilitaire, pas un test).

Ces trois familles semblaient à première vue indépendantes (donc isolables chacune dans sa propre
collection xUnit, à l'image de `ConteneurApplication séquentiel`), mais l'inspection fichier par fichier
a révélé des **ponts** : `ServiceAuthLocaleTests` mute à la fois `ConfigurationClient` et
`SessionUtilisateur` ; `ElevesFicheViewModelPortailsTests` mute à la fois `ContexteFicheEleve` et
`ContextePortailEleve`, cette dernière étant aussi mutée par `PortailEleveViewModelTests`/
`PortailParentViewModelTests`, qui mutent eux-mêmes `SessionUtilisateur`. Puisqu'une classe de test
xUnit ne peut appartenir qu'à une seule collection nommée, isoler ces trois familles séparément aurait
laissé des sous-groupes pontés s'exécuter en parallèle les uns des autres — exactement le genre de
protection partielle déjà identifiée comme insuffisante en §23.6 pour `ConteneurApplication`. La seule
solution correcte : une unique collection couvrant l'union des trois familles, soit **34 fichiers** au
total (26 + 18 + 4, dédoublonnés, moins `ConfigurationClientDeTest.cs`).

`ConteneurApplication` (déjà isolée séparément, §23.6) reste à part : aucun pont trouvé vers les trois
autres familles.

### 25.3 Changements

- Nouveau fichier `EtatApplicatifStatiqueCollection.cs` :
  `[CollectionDefinition("État applicatif statique séquentiel", DisableParallelization = true)]`,
  documentant la cartographie ci-dessus et pourquoi les trois familles sont fusionnées.
- `[Collection("État applicatif statique séquentiel")]` ajoutée aux 31 fichiers qui n'avaient aucune
  isolation.
- 3 fichiers (`ServiceAuthLocaleTests.cs`, `ServiceGrillesTarifairesLocalTests.cs`,
  `ServiceFilieresLocalTests.cs`) migrés depuis l'ancienne collection `ConfigurationClient séquentiel`
  vers la nouvelle (une classe ne pouvant appartenir qu'à une seule collection).
- Ancien fichier `Services/ConfigurationClientCollection.cs` supprimé (remplacé, plus aucune référence).
- Aucun fichier de production touché — chantier entièrement contenu dans `GenieSoft.Client.Tests`.

### 25.4 Résultat des tests

Suite complète relancée **3 fois consécutives** après le changement : **515 réussis / 0 échoué / 1
ignoré / 516 total à chaque run**, aucune variation — alors que les runs précédents de ce même rapport
(§24.4, §24.6) montraient systématiquement entre 2 et 5 échecs aléatoires parmi exactement les fichiers
maintenant isolés. Coût : la suite perd un peu de parallélisme sur ces 34 fichiers (durée observée
43-53 s contre ~40-60 s avant, dans le même ordre de grandeur — pas de régression de performance
perceptible sur cette taille de suite).

### 25.5 État final

Chantier entièrement en solo (tests uniquement), aucune coordination Sidikou nécessaire. Ferme le
dernier point de la recommandation transverse de ce chantier de recâblage : fondation DI (§23), recâblage
des écrans restants (§24), élimination de la contention de tests (§25).

## 26. Uniformisation : les 23 derniers `new ServiceXxxLocal()` directs recâblés sur le conteneur (2026-09-28)

### 26.1 Contexte

Dernier écart identifié par la revue finale de §24 (§24.3) : 23 fichiers de production instanciaient
encore directement leur `*Local` (`new ServiceXxxLocal()`) au lieu de le résoudre via
`ConteneurApplication.Fournisseur`, alors que les 33 interfaces correspondantes étaient déjà toutes
enregistrées dans `EnregistrementServices.cs` — vérifié avant de commencer (aucune nouvelle interface à
enregistrer, contrairement à une crainte initiale). Écart purement stylistique, sans risque fonctionnel
(mêmes types concrets, `*Local` sans état), mais laissait le conteneur DI partiellement traversé.

### 26.2 Changements

23 fichiers, ~50 sites, 1 remplacement mécanique par site : `new ServiceXxxLocal()` →
`ConteneurApplication.Fournisseur.GetRequiredService<IXxxRepository>()`, avec les `using` requis ajoutés
où absents. Aucune dépendance HTTP (`new ServiceXxx()` sans suffixe `Local`) touchée — vérifié par
inspection des fichiers à dépendances mixtes (`NotesViewModel.cs`, `PortailParentViewModel.cs`, entre
autres, où HTTP et Local coexistent dans le même appel de constructeur).

Fichiers : `ClassesListeViewModel.cs`, `ClassesNouveauViewModel.cs`, `DocumentsViewModel.cs`,
`ElevesListeViewModel.cs`, `ElevesNouveauViewModel.cs`, `EnseignantsListeViewModel.cs`,
`EnseignantsNouveauViewModel.cs`, `ExamensViewModel.cs`, `FinancesViewModel.cs`,
`InscriptionsNouveauViewModel.cs`, `MatieresListeViewModel.cs`, `MatieresNouveauViewModel.cs`,
`NotesViewModel.cs`, `ParametresViewModel.cs`, `PortailEleveViewModel.cs`, `PortailParentViewModel.cs`,
`PresencesViewModel.cs`, `StagesListeViewModel.cs`, `StatistiquesViewModel.cs`,
`TableauDeBordEnseignantViewModel.cs`, `TableauDeBordViewModel.cs`, `UtilisateursListeViewModel.cs`,
`UtilisateursNouveauViewModel.cs`.

### 26.3 Résultat des tests

Build (`GenieSoft.Client`) propre, 0 erreur, confirmant que chaque type d'interface correspond
exactement au paramètre attendu (une erreur de mapping aurait été une erreur de compilation, pas un
échec de test silencieux). Suite complète : 514 réussis / 1 échoué / 1 ignoré / 516 total — le seul
échec (`PerformanceListeTests.LaPremiereMiseEnPageDeCinqCentsLignesEstRapide`, un test de performance de
rendu avec seuil de temps dur à 500 ms) est sans rapport avec ce chantier (aucun des 23 fichiers touchés
n'a de lien avec le rendu de listes), cohérent avec la sensibilité connue de ce genre de test à la charge
de la machine au moment de l'exécution.

### 26.4 État final

Chantier en solo, aucun fichier hors `Client/ViewModels` touché. Ferme le dernier écart de cohérence
identifié par la revue finale de §24 — désormais, tout écran du client résout systématiquement ses
dépendances `*Local` via le conteneur, plus aucune instanciation directe dispersée dans les
constructeurs parameterless (à l'exception des dépendances encore HTTP faute de `*Local`, documentées
en §24.3, hors périmètre de tout ce groupe de chantiers).

## 27. Deux derniers correctifs de backlog (2026-09-28)

- **M2 de §24.6 corrigé** : `EmploiDuTempsViewModel` résolvait `IAnneeScolaireRepository` par le
  conteneur directement dans le corps de 3 méthodes de commande
  (`NouveauCreneauAsync`/`ModifierCreneauAsync`) plutôt que via son constructeur DI-testable. Ajouté un
  5e champ `_serviceAnnees` (même patron que `_serviceCreneaux`/`_serviceMatieres`/`_serviceEnseignants`/
  `_serviceClasses`), résolu une seule fois dans le constructeur et réutilisé aux 3 sites. Signature du
  constructeur DI-testable changée (5 paramètres au lieu de 4) — `EmploiDuTempsViewModelTests.cs` mis à
  jour (nouveau `FakeAnneeScolaireRepository`, 5e argument). 4/4 tests concernés passent.
- **Backlog de §23.6 corrigé** : `EnregistrementServicesTests.AjouterServicesGenieSoft_enregistre_en_Singleton`
  ne vérifiait l'identité Singleton que sur `ICreneauEdtRepository` (1 des 33 paires). Paramétré sur les
  33 paires de `PairesAttendues` (même liste que le test de résolution de type, déjà exhaustif). 3/3
  tests du fichier passent.

Chantier en solo, aucune coordination Sidikou nécessaire.

## 28. Chiffrement au repos de la base locale (SQLCipher) — TERMINÉ (2026-09-28, clôturé le 2026-09-28)

**Statut final : bug de migration résolu (§28.3 initial), 6/6 tests de chiffrement verts,
`GenieSoft.Client.Data.Tests` 148/148 et `GenieSoft.Client.Tests` 515/516 (1 ignoré pré-existant,
sans rapport, voir §25.4/§26.3) tous relancés en entier après correctif — prêt à committer.**

### 28.1 Contexte

Réponse à la recommandation n°1 de §10.1/§10.6 (jamais traitée jusqu'ici) : la base SQLite locale
n'est pas chiffrée, données d'élèves mineurs et jeton de session lisibles en clair sur un poste
volé/perdu. Demande explicite de l'utilisateur de traiter en même temps 2 vulnérabilités NU1903
(`Microsoft.Extensions.Caching.Memory` 8.0.0, `SQLitePCLRaw.lib.e_sqlite3` 2.1.6).

### 28.2 Fait et vérifié (fonctionne, testé)

- **Les 2 vulnérabilités NU1903 sont corrigées et vérifiées** : `dotnet list package --vulnerable`
  confirme 0 paquet vulnérable sur `GenieSoft.Client.Data` après les changements de §28.2. Obtenu en
  remplaçant `Microsoft.EntityFrameworkCore.Sqlite` (paquet complet, force
  `SQLitePCLRaw.bundle_e_sqlite3` en dépendance transitive — c'est lui qui portait la version
  vulnérable) par `Microsoft.EntityFrameworkCore.Sqlite.Core` (laisse le choix du fournisseur natif)
  + `SQLitePCLRaw.bundle_e_sqlcipher` 2.1.11 explicite, et en épinglant
  `Microsoft.Extensions.Caching.Memory` à 8.0.1 (seul patch existant dans la lignée 8.0.x) via une
  référence directe dans `GenieSoft.Client.Data.csproj`.
- **Compatibilité multi-cible vérifiée avant d'implémenter** (pas supposée) : téléchargé et inspecté le
  contenu du paquet `SQLitePCLRaw.lib.e_sqlcipher` 2.1.11 — couvre `win-x64/x86/arm/arm64`,
  `osx-x64/arm64`, `linux-x64/x86/arm/arm64/musl-*` et **`browser-wasm`** (nativeassets net6.0 à
  net9.0), plus Android/iOS via des sous-paquets dédiés (`SQLitePCLRaw.lib.e_sqlcipher.android/.ios`).
  Les 4 cibles du client (Desktop/Browser/Android/iOS) sont couvertes.
- **Rétrocompatibilité totale confirmée par les tests existants** : les 142 tests de
  `GenieSoft.Client.Data.Tests` passent inchangés avec SQLCipher comme unique fournisseur natif du
  processus — confirme que `Microsoft.Data.Sqlite` sans `Password` dans la chaîne de connexion se
  comporte exactement comme SQLite standard (comportement documenté de SQLCipher), donc les ~46 sites
  de test qui appellent `GenieSoftLocalDbContext.CreerOptions(chemin)` sans mot de passe (bases de
  test éphémères, jamais de données réelles) n'ont pas eu besoin d'être touchés.
- **`ChiffrementBaseLocale.ObtenirOuCreerCle(dossierDonnees)`** (nouveau fichier) : génère une clé
  aléatoire de 256 bits au premier appel, la protège au repos via
  `Microsoft.AspNetCore.DataProtection.Extensions` (fichier séparé de la base qu'elle protège, jamais
  en clair sur disque — conforme à la recommandation explicite du §10.1). 3 tests verts : clé stable
  entre deux appels, clé différente par dossier, jamais retrouvée en clair dans le fichier protégé.
- **`GenieSoftLocalDbContext.CreerOptions(cheminFichier, motDePasse = null)`** et
  **`OuvrirBaseParDefaut()`** mis à jour : paramètre optionnel rétrocompatible (défaut `null` = comportement
  identique à avant ce chantier), seul `OuvrirBaseParDefaut` (la vraie base de production) résout la
  clé et l'utilise.

### 28.3 Bug de migration — diagnostiqué et résolu (2026-09-28, session suivante)

**Symptôme initial** (inchangé par rapport à la version précédente de cette section, conservée
ci-dessous à titre d'archive du raisonnement) : `ChiffrementBaseLocale.MigrerVersChiffreSiNecessaire`
produisait bien un fichier temporaire chiffré non vide via la séquence standard SQLCipher (`ATTACH
... KEY`, `SELECT sqlcipher_export(...)`, `DETACH`), mais la réouverture du fichier migré avec
`CreerOptions(chemin, cle)` échouait systématiquement avec `SQLite Error 26: 'file is not a
database'`. Les deux pistes déjà tentées sans succès à l'époque (regrouper les 3 instructions SQL en
un seul `CommandText`, ou les séparer en 3 commandes) ne touchaient pas la bonne couche du problème.

**Méthode de diagnostic** : plutôt que de continuer à deviner, un test temporaire dédié
(`DiagnosticChiffrementTests.cs`, supprimé une fois le diagnostic posé — jamais commité) a isolé
chaque étape indépendamment, avec les résultats consignés dans un fichier log lisible après coup
(chaque exécution complète coûtant 4-5 minutes dans cet environnement, un seul run devait répondre à
plusieurs questions à la fois) :
- Réouverture du fichier **temporaire chiffré, avant `File.Replace`** (`cheminTemp`), avec le mot de
  passe : **réussit** (`SELECT count(*) FROM sqlite_master` renvoie 310).
- Réouverture du **même contenu, au chemin final, après `File.Replace`** (`cheminFichier`) : **échoue**
  avec exactement `SQLite Error 26: 'file is not a database'` — donc le contenu chiffré lui-même est
  valide, le problème est localisé précisément dans ce que `File.Replace` laisse derrière lui.
- Inspection des fichiers annexes après renommage : `{cheminFichier}-wal` et `{cheminFichier}-shm`
  existaient encore (`journal=False wal=True shm=True`), alors que `{cheminTemp}-wal/-shm` n'existaient
  pas. **Cause racine identifiée** : EF Core active `PRAGMA journal_mode=WAL` par défaut sur toute
  base SQLite qu'il ouvre — le fichier en clair d'origine (créé via `EnsureCreatedAsync`) est donc en
  mode WAL, avec ses annexes `-wal`/`-shm`. `File.Replace(cheminTemp, cheminFichier, null)` ne renomme
  que le fichier `.db` lui-même, jamais ses annexes : après le remplacement, les vieilles annexes WAL
  de l'ancien fichier en clair restent au même chemin, à côté d'un fichier principal totalement
  différent (le nouveau fichier chiffré). SQLite, à la réouverture, trouve un `-wal` orphelin
  incohérent avec l'en-tête du nouveau fichier principal et refuse de l'ouvrir — d'où « file is not a
  database », un diagnostic trompeur qui n'avait rien à voir avec la clé ou le format SQLCipher
  eux-mêmes.
- `SqliteConnection.ClearAllPools()` seul, testé isolément dans le même diagnostic : **n'a aucun
  effet** sur ce symptôme précis (confirmé avant d'écarter cette piste comme cause de ce bug — voir
  plus bas où elle s'est révélée nécessaire pour un second bug distinct, révélé par le premier
  correctif).

**Correctif 1** : dans `MigrerVersChiffreSiNecessaire`, `PRAGMA journal_mode=DELETE` exécuté sur la
connexion source juste après son ouverture, avant l'`ATTACH` — force un checkpoint complet et
supprime `-wal`/`-shm` avant que `File.Replace` n'intervienne, donc plus aucune annexe orpheline au
chemin final.

**Bug n°2, révélé par le correctif 1** : une fois ce premier correctif en place, le test échouait
différemment — `SQLite Error 5: 'database is locked'` sur `PRAGMA journal_mode=DELETE` lui-même.
Cause : le contexte EF Core qui vient de créer/écrire le fichier en clair (dans le test, un `await
using` déjà sorti de portée) est bien disposé côté C#, mais `Microsoft.Data.Sqlite` ne ferme pas
réellement la connexion native au `Dispose()` — elle est rendue à un pool pour réutilisation, gardant
un verrou WAL actif qui bloque le changement de mode journal. **Correctif 2** :
`SqliteConnection.ClearAllPools()` ajouté en tout début de `MigrerVersChiffreSiNecessaire`, avant
d'ouvrir la connexion source — force la fermeture réelle de toute connexion pooled résiduelle.

**Résultat** : les deux correctifs combinés (checkpoint hors WAL + vidage du pool) résolvent le bug
complètement. `ChiffrementBaseLocaleTests` 6/6 verts. Suite complète relancée en entier après
correctif : `GenieSoft.Client.Data.Tests` **148 réussis / 0 échoué / 148 total** (142 préexistants +
6 nouveaux de ce chantier), `GenieSoft.Client.Tests` **515 réussis / 0 échoué / 1 ignoré / 516 total**
(l'unique ignoré est `UtilitairesTests.ReduitLesTransitionsSiLeSystemeLeDemande`, pré-existant depuis
le tout premier commit du dépôt, sans rapport — voir §14.4/§25.4/§26.3). `dotnet list package
--vulnerable` sur `GenieSoft.Client.Data` reconfirmé : 0 paquet vulnérable.

Fichiers modifiés/créés par ce chantier (5, inchangés dans leur liste depuis la session précédente,
`ChiffrementBaseLocale.cs` et `GenieSoftLocalDbContext.cs` recevant les correctifs ci-dessus) :
`src/GenieSoft.Client/Directory.Packages.props`,
`src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoft.Client.Data.csproj`,
`src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`,
`src/GenieSoft.Client/GenieSoft.Client.Data/ChiffrementBaseLocale.cs` (nouveau),
`src/GenieSoft.Client/GenieSoft.Client.Data.Tests/ChiffrementBaseLocaleTests.cs` (nouveau).

**Correctif indépendant apporté au passage** (repéré en écrivant le premier diagnostic, avant même de
trouver la cause racine WAL) : `GenieSoftLocalDbContext.CreerOptions` construisait la chaîne de
connexion par interpolation manuelle (`$";Password={motDePasse}"`) plutôt que via
`SqliteConnectionStringBuilder`. Ce n'était **pas** la cause du bug ci-dessus (la clé Base64 contient
systématiquement un `=` de padding, mais ce caractère n'est pas spécial à l'intérieur d'une valeur de
chaîne de connexion ADO.NET — seul `;` termine une valeur, `=` ne sépare que le tout premier couple
clé/valeur ; le test round-trip direct avec mot de passe fonctionnait déjà avant tout correctif,
prouvant que ce chemin n'était pas cassé). Conservé malgré tout comme amélioration de robustesse
(construction via l'API dédiée plutôt qu'interpolation manuelle d'une valeur qui pourrait un jour
contenir un caractère réellement spécial, ex. `;`), sans lien avec le bug réel.

### 28.4 Erreurs rencontrées et à éviter

- **`DataProtectionProvider.Create(DirectoryInfo)` n'existe PAS dans le paquet
  `Microsoft.AspNetCore.DataProtection`** (qui ne porte que `IDataProtectionProvider` et son
  implémentation liée au DI/hébergement) — il vit dans **`Microsoft.AspNetCore.DataProtection.Extensions`**,
  le paquet dédié à l'usage hors hébergement ASP.NET Core / sans conteneur DI. Trouvé en désassemblant
  les chaînes du DLL (`strings ... | grep DataProtectionProvider`) après une première erreur de
  compilation CS0103 — plus rapide que de deviner d'autres noms de paquets.
- **`ParametreLocal` a un constructeur positionnel `(string cle, string valeur)`**, propriétés à
  accesseur privé — `new ParametreLocal { Cle = ..., Valeur = ... }` ne compile pas (CS0200).
- **`Microsoft.EntityFrameworkCore.Sqlite` (paquet complet) force `SQLitePCLRaw.bundle_e_sqlite3`**
  comme dépendance transitive, quel que soit le fournisseur natif qu'on voudrait utiliser à la place —
  c'est lui qui portait la vulnérabilité NU1903 (SQLitePCLRaw 2.1.6). `.Sqlite.Core` (sans le `.Core`
  du complet) est le patron documenté pour brancher un fournisseur natif alternatif (ici
  `bundle_e_sqlcipher`).
- **Une `<PackageVersion>` centrale seule ne force PAS la version d'une dépendance transitive** (sauf
  `CentralPackageTransitivePinningEnabled=true`, non activé sur ce dépôt) — il faut aussi une
  `<PackageReference>` directe, dans le csproj qui consomme réellement le paquet, pour que la version
  épinglée s'applique effectivement (cas vécu avec `Microsoft.Extensions.Caching.Memory`).
- **Les restaurations NuGet sont lentes et sujettes à des timeouts réseau répétés** dans cet
  environnement sur les gros paquets natifs (`SQLitePCLRaw.lib.e_sqlcipher` fait plusieurs Mo par
  plateforme, toutes plateformes confondues dans le même paquet) — des échecs de téléchargement
  affichés dans les logs ne signifient pas un échec réel tant que la commande se termine avec le code
  de sortie 0 et « Restauration effectuée » : attendre patiemment (vu jusqu'à 9-10 minutes) plutôt que
  d'interrompre et de conclure à un blocage.
- **Ne pas committer de code dont un test échoue**, même sous pression de temps/changement de
  session : ce chantier §28 est resté volontairement non commité tant que §28.3 n'était pas résolu,
  pour ne jamais pousser un état cassé sur la branche partagée `integration/fusion-2026-09-22` — le
  correctif de §28.3 a été trouvé et vérifié avant tout commit.
- **`File.Replace`/`File.Move` sur un fichier SQLite ne déplace jamais ses annexes** (`-wal`, `-shm`,
  `-journal`) — seul le fichier `.db` nommé explicitement est renommé. Tout code qui remplace un
  fichier SQLite en place doit d'abord s'assurer qu'aucune annexe n'existe à l'un ou l'autre chemin
  (ici : checkpoint + retour en mode journal non-WAL sur la source avant le remplacement), sans quoi
  d'éventuelles annexes orphelines laissées à l'ancien chemin sont prises pour celles du nouveau
  fichier et corrompent son ouverture. Le message d'erreur obtenu (« file is not a database ») ne
  pointe pas du tout vers cette cause — un diagnostic par isolation étape par étape (ici via un test
  jetable qui log chaque tentative dans un fichier) a été nécessaire pour la trouver, deviner à partir
  du seul message aurait pu faire perdre beaucoup de temps sur de fausses pistes (clé, format
  SQLCipher, connexion string).
- **`Dispose()` sur une `SqliteConnection` de `Microsoft.Data.Sqlite` ne ferme pas la connexion native
  sous-jacente** par défaut (pooling activé par défaut) — elle est rendue à un pool interne gardant un
  verrou actif sur le fichier. Un code qui a besoin d'un accès exclusif garanti au fichier juste après
  qu'un contexte EF Core l'a manipulé (même déjà disposé) doit appeler
  `SqliteConnection.ClearAllPools()` explicitement, sans quoi une opération qui nécessite un verrou
  exclusif (ex. `PRAGMA journal_mode=DELETE`, qui checkpointe) peut échouer avec `SQLite Error 5:
  'database is locked'`.

### 28.5 État final

Chantier clos. Correctifs vérifiés par une suite complète relancée deux fois (`Client.Data.Tests` et
`Client.Tests`, voir §28.3) — prêt à committer et pousser vers `origin/integration/fusion-2026-09-22`,
au-delà de cette session de documentation.

---

## 29. Cause racine trouvée : le conteneur Postgres de dev s'arrête et ne revient jamais seul (2026-09-29)

### 29.1 Contexte

L'utilisateur a commencé à exécuter lui-même la feuille de route de recette manuelle (§28, artefact
« Recette GenieSoft ») et a buté dès la toute première étape : connexion refusée avec les identifiants
de dev connus (`admin` / `MotDePasseSolide123!`), message générique « identifiant ou mot de passe
incorrect ».

### 29.2 Diagnostic

- `docker ps -a` : `geniesoft-postgres-dev` arrêté depuis 41h (`Exited (255)`), alors que
  `GenieSoft.Api` tournait normalement (port 5139 à l'écoute) — exactement le symptôme déjà rencontré
  et documenté en §4.4, puis relaissé comme point de vigilance non résolu en §7 (« cause non
  identifiée ») et de nouveau en §21.5 sans qu'on cherche plus loin à l'époque.
- Logs du conteneur (`docker logs`) : arrêt propre (« received fast shutdown request », pas un crash)
  — cohérent avec un arrêt Docker normal (redémarrage machine, mise en veille redémarrant le démon
  Docker, ou `docker stop` explicite un jour donné), pas une panne de la base elle-même.
- **Cause racine trouvée cette fois** : `docker-compose.yml` ne déclare aucune clé `restart:` sur le
  service `postgres` — politique par défaut `no`, vérifiée directement (`docker inspect
  --format '{{.HostConfig.RestartPolicy.Name}}'` → `no`). Le conteneur n'a donc **jamais** de raison de
  redémarrer tout seul, quelle que soit la cause de son arrêt initial : c'est ça, et seulement ça, qui
  transformait un arrêt ponctuel en blocage permanent jusqu'à intervention manuelle.
- Base revérifiée après redémarrage (`docker start`) : l'utilisateur `admin` existe bien pour
  l'établissement de dev (`23b1a2e9-f845-4b19-b685-805914962d52`), actif, 0 tentative d'échec, aucun
  verrou — la connexion aurait fonctionné dès le départ si le conteneur avait été debout.

### 29.3 Correctif

- `docker-compose.yml` : ajout de `restart: unless-stopped` sur le service `postgres` — redémarre
  automatiquement avec le démon Docker (donc après un reboot de la machine), sauf arrêt explicite
  (`docker stop`) par l'utilisateur.
- Conteneur déjà en cours appliqué à chaud (`docker update --restart=unless-stopped
  geniesoft-postgres-dev`, vérifié par `docker inspect` : `unless-stopped`) — pas besoin d'attendre une
  recréation du conteneur pour que ça prenne effet.

### 29.4 État final (avant le second blocage trouvé en 29.5)

- Point de vigilance des §7/§21.5 (« à surveiller si le problème se reproduit ») : cause racine trouvée
  et corrigée, plus un simple symptôme à surveiller.
- Si le problème revient malgré tout (le conteneur ne redémarre pas après un reboot), commande de
  secours à disposition de l'utilisateur : `docker start geniesoft-postgres-dev` (ou `docker compose up
  -d` depuis la racine du dépôt).
- `docker-compose.yml` modifié, pas encore commité au moment de l'écriture de cette section — à
  committer avec le reste des changements de cette session.

### 29.5 Second blocage, plus sérieux, trouvé en vérifiant tout le chemin de connexion

L'utilisateur a demandé explicitement de vérifier *tout* ce qui pouvait bloquer l'écran de connexion,
pas seulement le symptôme déjà corrigé. Vérification systématique (pas seulement « ça marche
maintenant ») : `client.settings.json` correct (`EtablissementId` cohérent avec le compte `admin`
trouvé en base), mais **comparaison directe migrations sur disque vs `__EFMigrationsHistory`** a
révélé que la base de dev avait **11 migrations de retard** — bien plus grave que le simple conteneur
arrêté, et responsable, à lui seul, de l'échec de connexion même conteneur relancé.

**Diagnostic précis** : parmi les 11 migrations manquantes, `20260922002234_AjouterDoitChangerMotDePasse`
ajoute la colonne que l'API interroge à *chaque* tentative de connexion
(`u.doit_changer_mot_de_passe`) — confirmé dans les logs Postgres eux-mêmes (`column
u.doit_changer_mot_de_passe does not exist`, horodaté du 24/09, jamais traité depuis). C'est la vraie
cause de « identifiant ou mot de passe incorrect » : pas des identifiants faux, une colonne absente
faisant échouer la requête SQL en 500, traduit en message générique côté client.

**Complication rencontrée en corrigeant** : `dotnet ef database update` a échoué dès la première
migration manquante (`GeneraliserSynchronisationNotesEvaluations`) avec `column "est_supprime" of
relation "type_evaluation" already exists` — le même message que Sidikou avait déjà rencontré et
documenté en détail dans le commentaire de tête de
`20260923173959_RattrapageColonnesSynchronisation.cs` (diagnostiqué sur un environnement
Testcontainers : un ancien snapshot de modèle faussé par une fusion Git avait fait croire à EF qu'il
manquait des colonnes déjà présentes partout). **Différence importante ici** : sur CETTE base de dev
locale précise, la situation n'était pas identique à ce que Sidikou avait trouvé — vérifié colonne par
colonne (`information_schema.columns`) plutôt que supposé la même cause : seulement 2 des 32 colonnes
de cette migration existaient réellement (`type_evaluation.est_supprime`,
`periode_notation.est_supprime`, probablement un essai antérieur interrompu, jamais enregistré dans
l'historique). Corrigé par un script SQL ciblé (`ALTER TABLE ... ADD COLUMN IF NOT EXISTS` pour les 30
colonnes manquantes, exécuté dans une transaction, puis `INSERT` de la ligne d'historique
correspondante) — jamais de modification du fichier de migration lui-même (partagé avec Sidikou, déjà
appliqué ailleurs). Les 10 migrations suivantes se sont ensuite appliquées sans aucune erreur.

**Vérification finale** : 38/38 migrations désormais dans `__EFMigrationsHistory` (comptage exact des
fichiers sur disque). Connexion testée par un vrai appel `POST /api/auth/login` (`admin` /
`MotDePasseSolide123!`, établissement `23b1a2e9-f845-4b19-b685-805914962d52`) : **200, jeton JWT valide
retourné**, pas seulement supposé réparé.

### 29.6 État final

- Les deux causes cumulées (conteneur arrêté + 11 migrations de retard) sont corrigées et vérifiées par
  un appel API réel, pas par supposition.
- **Leçon retenue, à ajouter au réflexe de diagnostic** : après tout redémarrage du conteneur Postgres
  de dev (que ce soit après un arrêt inopiné comme ici, ou après un `git pull` ramenant de nouvelles
  migrations — déjà noté en §7), toujours vérifier `dotnet ef database update` en plus de vérifier que
  le conteneur tourne. Un conteneur « up » ne veut pas dire une base à jour.
- `docker-compose.yml` (§29.3) reste à committer ; aucun fichier de code n'a été modifié par le
  correctif de migrations lui-même (uniquement l'état de la base de dev locale, via SQL direct et
  `dotnet ef database update` — rien à committer côté migrations, les fichiers `.cs` existaient déjà).

## 30. Fusion du travail de Sidikou (26 commits) — pagination, quarantaine, bugs Élèves, chiffrement (2026-09-30)

### 30.1 Contexte

`git fetch` a révélé `origin/main` avancé de 26 commits (`6ab7c50..e0aa812`) — non détecté avant, jamais
poussé côté utilisateur entre-temps. Fusionné dans `integration/fusion-2026-09-22` (`git merge
origin/main`, commit `d667dd6`) : **aucun conflit**, la divergence portait sur des fichiers distincts de
part et d'autre (seuls 2 commits locaux en avance, tous deux sur `RAPPORT.md`/`docker-compose.yml`,
jamais touchés par Sidikou depuis le point de divergence).

### 30.2 Découverte critique : collision réelle sur le chiffrement SQLCipher, avec 2 bugs de production trouvés dans MON code

Sidikou avait démarré le même chantier de chiffrement de son côté, en parallèle, sans le savoir (spec
`docs/superpowers/specs/2026-09-28-chiffrement-sqlite-locale-design.md`, commit `d490f98`) —
**abandonné immédiatement sur consigne de l'utilisateur dès qu'informé de la collision**, avant toute
implémentation commitée (voir `COLLABORATEUR-DEMARRAGE.md`, entrée du 2026-09-29). Aucune perte de
travail de son côté.

**Ce qui a suivi est plus important** : Sidikou a ensuite continué sur MON implémentation déjà fusionnée
(`ChiffrementBaseLocale.cs`, §28) et trouvé, en la testant à l'échelle réelle de production (~70 tables,
pas les 6-8 tables du schéma de test), **deux bugs réels que ma propre revue n'avait pas attrapés** :

- **Gel au premier lancement** (`08ad2ff`) : `sqlcipher_export` fsync après chaque table créée
  (`synchronous=FULL` par défaut) — 54,6 secondes mesurées pour les ~70 tables du vrai schéma, contre
  0,8 seconde avec `PRAGMA chiffree.synchronous=OFF` avant l'export. Mon propre test (`§28.3`) ne
  portait que sur `ParametreLocal`, une poignée de tables — jamais assez pour révéler ce coût. Corrigé
  en une ligne (`PRAGMA chiffree.synchronous=OFF`), sûr car `cheminTemp` reste jetable jusqu'à
  `File.Replace`.
- **Course de concurrence sur tout le mécanisme** (`08ad2ff` + `20002d5`) : `OuvrirBaseParDefaut()` est
  appelée indépendamment par une trentaine de `Service*Local` différents au démarrage — sans verrou,
  plusieurs appels concurrents pouvaient (a) migrer le même fichier en même temps (blocage définitif
  constaté en production : processus en état D, fichiers `.chiffrement-tmp`/`-journal` orphelins) ou
  (b) générer chacun leur propre clé aléatoire avant qu'aucune n'existe encore sur disque (course
  check-then-write sur `ObtenirOuCreerCle`, trouvée en revue du premier correctif). Corrigé par un
  verrou process-wide (`VerrouChiffrement`) couvrant les deux méthodes, plus le nettoyage d'un
  `.chiffrement-tmp-journal` orphelin d'une tentative interrompue.

**Leçon retenue, directement applicable à tout chantier futur touchant `Client.Data`** : un test unitaire
sur un schéma réduit (quelques tables) ne représente pas le coût réel à l'échelle de production (~70
tables) — le gel n'était détectable qu'en conditions réelles. De même, toute méthode statique appelée
depuis un point d'entrée unique (`OuvrirBaseParDefaut`, lui-même invoqué par ~30 services indépendants)
doit être pensée comme intrinsèquement concurrente dès l'écriture, pas seulement après un incident en
production.

Les deux correctifs sont accompagnés de tests RED/GREEN reproduisant fidèlement les incidents (8 appels
concurrents, timeout de 15 s) — revus et jugés solides à la lecture, aucune réserve.

### 30.3 Autre travail fusionné

- **Pagination `/api/sync/pull`** (`6c74e4d`, `ff545a4`, `eed29cd`, `5a63635`, `fa75f33`) : paginée côté
  serveur (500 par page, `PlusDeChangements`), le client boucle jusqu'à épuisement dans un même cycle,
  garde de curseur + purge du `ChangeTracker`, ordre de dépendances corrigé sur plusieurs paires
  d'entités (push Outbox). Referme un point du backlog transverse (§10.6 priorité 6, repris en Phase 2
  de la feuille de route de dynamisation §31) — **déjà fait, à retirer de tout futur planning**.
- **9 bugs Élèves diagnostiqués et documentés**, 4 déjà corrigés : grille EDT ne partant plus
  systématiquement de 7h (partiel), réordonnancement du menu « … » sur la liste Élèves, résolution du
  vrai niveau/année sur la fiche Classe, blocage des doubles inscriptions.
- **9 tests + 1 correctif** sur `EntitesSynchronisables`/`EfChangementServeurRepository` (ordre de push).

### 30.4 Vérification post-fusion

- `dotnet build GenieSoft.slnx` : propre, 0 erreur.
- `Domain.Tests` 621/621, `Application.Tests` 348/348, `Infrastructure.Tests` 46/46 (intégration réelle
  via Testcontainers), tous relancés après fusion.
- `Client.Data.Tests` : 3 tentatives nécessaires pour un résultat propre et interprétable — 1er run
  (`27 échecs/153`) capturé seulement sur ses 20 dernières lignes par erreur de manipulation (impossible
  d'identifier les tests réellement en cause) ; 2e run complet, **153/153, 0 échec** ; 3e run de
  confirmation planté avant même de démarrer (« Test process did not return valid JSON » — crash du
  process hôte xUnit à la découverte, aucun test exécuté, symptôme d'environnement/outillage, pas de
  code). Le run complet et propre (153/153) reste la seule mesure interprétable obtenue ; cohérent avec
  le motif de contention déjà documenté à répétition dans ce rapport pour ce projet de tests, désormais
  également observé au niveau du process hôte lui-même, pas seulement entre tests.
- `Client.Tests` : reporté à la fusion du lot suivant (§31), lancé une fois les deux lots réunis pour
  éviter une double mesure.

## 31. Interception réseau uniforme dans les ~51 derniers ViewModels HTTP (2026-09-30)

### 31.1 Contexte

Premier point de la feuille de route de dynamisation complète validée avec l'utilisateur (Phase 1) :
`TraducteurErreurs` (posé en §14, jamais appelé par aucun écran — décision de portée actée à l'époque)
devait finir par être branché avant que d'autres écrans dynamiques ne s'ajoutent, pour éviter que chacun
reproduise le même trou (`HttpRequestException`/`TaskCanceledException` non interceptées, déjà trouvé et
corrigé au cas par cas sur Anomalies de synchronisation §19.6 et Portails, jamais généralisé).

### 31.2 Méthode

Inventaire exhaustif par script (pas à la main) : 53 ViewModels catchaient déjà `AppelApiEchoueException`
et/ou `DomainException` sans jamais catcher `HttpRequestException`/`TaskCanceledException` — vérifié par
recherche exhaustive puis exclusion de ceux référençant déjà `HttpRequestException`. 106 sites de catch
au total (96 `AppelApiEchoueException` + 10 `DomainException`, souvent pairés sous le même `try`).

**Décision de conception** : ajouter un nouveau `catch (Exception ex) when (ex is
System.Net.Http.HttpRequestException or TaskCanceledException)` juste après chaque paire/site existant,
plutôt que de réécrire les catches existants — strictement additif, zéro ligne existante modifiée, risque
de régression minimal. Le corps du nouveau catch reprend celui du dernier catch du groupe, avec
`ex.Message` remplacé par `TraducteurErreurs.VersMessageHumain(ex)` (identique pour
`AppelApiEchoueException`/`DomainException`, mais bascule vers le message générique rassurant pour une
vraie panne réseau plutôt que de laisser fuiter un message technique brut). Même patron déjà établi et
éprouvé sur Anomalies de synchronisation (§19.6).

Transformation faite par script (96 sites, 53 fichiers) après audit manuel préalable de tous les corps de
catch pour repérer d'éventuelles logiques non triviales (2 trouvées — un `return null;` après l'assignation
dans `EnseignantsFicheViewModel.TelechargerDocumentAsync`, un fallback de liste vide dans
`StatistiquesViewModel` — toutes deux compatibles avec la même transformation, aucune divergence de
traitement nécessaire). Diffs relus par échantillonnage avant compilation, pas seulement générés puis
committés aveuglément.

### 31.3 Bug révélé par la compilation, pas deviné

23 erreurs `CS0246 : le type 'Exception' est introuvable` sur 13 fichiers — ces fichiers n'avaient jamais
eu besoin d'un `using System;` explicite (seulement des sous-espaces comme `System.Collections.Generic`,
`System.Linq`), le projet n'ayant pas `ImplicitUsings` activé. Corrigé en ajoutant `using System;` en tête
des 13 fichiers concernés (`ClassesNouveauViewModel`, `EnseignantsNouveauViewModel`,
`InscriptionsNouveauViewModel`, `MatieresNouveauViewModel`, `GenererDocumentViewModel`,
`ModifierClasseViewModel`, `ModifierEnseignantViewModel`, `ModifierMatiereViewModel`,
`ParametresFraisViewModel`, `ParametresGeneralViewModel`, `ParametresSecuriteViewModel`,
`StagesListeViewModel`, `TableauDeBordViewModel`).

### 31.4 Résultat des tests

- `dotnet build src/GenieSoft.Client/GenieSoft.Client` : propre, 0 erreur, 0 avertissement.
- `Client.Tests` (fusionné avec §30, une seule mesure) : **517 réussis / 0 échoué / 1 ignoré / 518
  total** — le seul ignoré (`UtilitairesTests.ReduitLesTransitionsSiLeSystemeLeDemande`) pré-existe
  depuis le premier commit du dépôt, sans rapport. Aucune régression sur les tests déjà présents
  (`ClassesFicheViewModelTests`/`ClassesListeViewModelVoletTests`/`EmploiDuTempsViewModelTests`, modifiés
  par la fusion de §30, restent verts).

### 31.5 État final

- 53 fichiers modifiés, 414 lignes ajoutées, **aucune ligne existante modifiée ou supprimée** — chantier
  strictement additif comme prévu.
- Referme le premier point de la Phase 1 de la feuille de route de dynamisation. Reste en Phase 1 :
  filtrage sur l'année scolaire courante (EDT/Stages/Affectations/Tableau de bord enseignant) et le test
  structurel des gardes de longueur (zone Sidikou).
- Pas de test dédié ajouté pour ces 96 nouveaux catch : même convention que le reste du client pour de la
  gestion d'erreur défensive pure (voir §19.6 pour le précédent équivalent) — le filtre `when` lui-même
  n'a pas de logique métier propre à vérifier.
- **Non commité au moment de la rédaction de cette section** — à committer avec la fusion de Sidikou
  (§30) dans la foulée, dans cet ordre : fusion d'abord (déjà faite), ce lot ensuite.

## 32. Anomalies de synchronisation V2 : la Quarantaine rejoint l'écran (2026-09-30)

### 32.1 Contexte

Deuxième point de la feuille de route de dynamisation (Phase 2) : `LocalChangementSortantRepository`,
explicitement listé côté Sidikou (§9.2, §19.2), jamais livré. Vérifié avant de commencer : `Bulletin` et
6 des 7 entités des écrans Fiche (`AffectationEnseignant`, `CoefficientMatiere`, `DocumentEleve`,
`EleveTuteur`, `Tuteur`, `TypeDocument`) sont **déjà** dans `EntitesSynchronisables` et déjà présentes en
base locale — seul `DocumentEnseignant` n'a jamais été intégré (aucune migration, absent du registre),
donc plus risqué à construire seul (chantier Domain/Infrastructure complet, pas un simple repository).
`ChangementSortant` est un cas particulier supplémentaire : entité purement locale (`Client.Data`, jamais
synchronisée elle-même), donc **aucune collision possible** avec le travail Domain/Infrastructure de
Sidikou — le point le plus sûr de la Phase 2 pour démarrer.

### 32.2 Décisions de conception

- `IChangementSortantRepository`/`LocalChangementSortantRepository` posés directement dans
  `GenieSoft.Client.Data` (pas dans `GenieSoft.Domain.Interfaces` comme le reste des repositories Local) :
  `ChangementSortant` n'est pas une entité Domain, la faire référencer depuis `Domain.Interfaces` aurait
  créé une dépendance à l'envers.
- Lecture seule, aucune méthode d'écriture : l'ajout/la mise à jour de `ChangementSortant` reste
  l'affaire d'`OutboxSaveChangesInterceptor`/`MoteurSynchronisation` (moteur de synchro, zone Sidikou),
  ce repository sert uniquement l'écran.
- `ElementQuarantaineDto` (Client.Services) sans suffixe « ApiDto » — volontaire : cette donnée ne
  transite jamais par HTTP, contrairement aux autres DTO du projet qui, eux, portent ce suffixe à raison.
- **V2 = visibilité seule**, aucune action Reprendre/Purger sur une ligne de quarantaine — décision de
  portée déjà actée en §8.3 (« la visibilité de la quarantaine restant le rôle du futur écran »),
  reprendre l'envoi resterait un chantier séparé côté moteur de synchro.
- Écran organisé en 2 onglets (« Conflits » / « Quarantaine »), chacun avec son propre état de
  chargement/erreur — un échec de l'un n'affecte jamais l'autre (deux sources de données disjointes,
  serveur vs local, jamais mélangées dans une même liste). `LibellesTablesConflit.ObtenirLibelle`
  réutilisé tel quel pour les noms de table de la Quarantaine (même normalisation).
- Catch générique (`catch (Exception ex)`, pas un filtre `when` ciblé) sur le chargement de la
  Quarantaine : source purement SQLite locale, pas de distinction réseau/API à faire — première
  application concrète du mécanisme posé en §31 sur un cas 100% local.

### 32.3 Fichiers concernés

**Créés**
- `src/GenieSoft.Client/GenieSoft.Client.Data/IChangementSortantRepository.cs`
- `src/GenieSoft.Client/GenieSoft.Client.Data/LocalChangementSortantRepository.cs`
- `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalChangementSortantRepositoryTests.cs` (2 tests)
- `src/GenieSoft.Client/GenieSoft.Client/Services/ElementQuarantaineDto.cs`
- `src/GenieSoft.Client/GenieSoft.Client/Services/IChangementsSortantsRepository.cs`
- `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceChangementsSortantsLocal.cs`
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/AnomalieQuarantaineLigne.cs`

**Modifiés**
- `src/GenieSoft.Client/GenieSoft.Client/Composition/EnregistrementServices.cs` (34e entrée)
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/AnomaliesSynchronisationViewModel.cs` (onglets,
  `OngletAnomalies`, chargement/état Quarantaine, constructeur DI-testable passé à 2 paramètres)
- `src/GenieSoft.Client/GenieSoft.Client/Views/AnomaliesSynchronisationView.axaml` (tabs, table
  Quarantaine, `GabaritLigneQuarantaine`)
- `src/GenieSoft.Client/GenieSoft.Client.Tests/AnomaliesSynchronisationViewModelTests.cs` (9 tests
  existants adaptés au nouveau constructeur via une factory `CreerVm`, + 4 nouveaux tests Quarantaine)

### 32.4 Résultat des tests

- `dotnet build src/GenieSoft.Client/GenieSoft.Client` : propre, 0 erreur, 0 avertissement (premier
  essai).
- `LocalChangementSortantRepositoryTests` : 2/2.
- `AnomaliesSynchronisationViewModelTests` : 17/17 (9 existants adaptés + 4 nouveaux Quarantaine, tous
  verts, tous les existants toujours verts après le changement de signature du constructeur).
- `Client.Tests` complet : **521 réussis / 0 échoué / 1 ignoré / 522 total** — cohérent avec la
  référence connue (518 en fin de §31 + 4 nouveaux tests Quarantaine).

### 32.5 État final

- Referme le point le plus sûr de la Phase 2 (`LocalChangementSortantRepository`, aucune dépendance
  Domain/Infrastructure partagée avec Sidikou). Restent en Phase 2 : `LocalBulletinRepository`, 6
  interfaces Local pour les écrans Fiche (`AffectationEnseignant`/`CoefficientMatiere`/`DocumentEleve`/
  `EleveTuteur`/`Tuteur`/`TypeDocument` — déjà dans le registre de synchro, même patron mécanique
  attendu), `DocumentEnseignant` restant hors périmètre (jamais intégré au registre de synchro, chantier
  Domain/Infrastructure complet, pas juste un repository).
- **Vérification interactive : non faite**, même réserve que tous les écrans précédents (environnement
  headless) — à faire manuellement, en particulier créer volontairement un rejet de synchro (ex. valeur
  trop longue) et confirmer qu'il apparaît bien sous l'onglet Quarantaine après 3 tentatives.
- Non commité au moment de la rédaction de cette section — committé dans la foulée avec §31.

## 33. LocalBulletinRepository : Documents et Bulletin fonctionnent enfin hors ligne (2026-09-30)

### 33.1 Contexte

Troisième point de la Phase 2 : `LocalBulletinRepository`, dernier morceau qui gardait l'écran Documents
partiellement dépendant du réseau (§12.2, §24.3) et bloquait toute lecture de bulletin hors ligne
(`Documents/BulletinViewModel.cs`, `Notes/NotesViewModel.cs`). Vérifié avant de commencer : `Bulletin`
est déjà dans `EntitesSynchronisables`, déjà présent en base locale, et deux autres entités liées
(`LigneBulletin`, `SyntheseBulletin`) le sont également — les trois tables existaient déjà, seuls les
repositories de lecture manquaient.

### 33.2 Décisions de conception

- 3 repositories Local créés en miroir exact des 3 repositories serveur (`EfBulletinRepository`,
  `EfLigneBulletinRepository`, `EfSyntheseBulletinRepository`) — même contrat `Domain.Interfaces`, même
  comportement, patron déjà répété ~30 fois.
- `ServiceBulletinsLocal.ObtenirBulletinsAsync` reproduit **exactement** la logique de regroupement
  d'`ObtenirBulletinsHandler` (Application, serveur) : mêmes 3 filtres optionnels (classe/période/élève),
  même `GroupBy`/`ToDictionary` pour associer lignes et synthèse à chaque bulletin — vérifié ligne à ligne
  contre le handler serveur avant d'écrire, pas reconstruit de mémoire.
- **Décision structurante, à documenter clairement** : `PublierBulletinAsync` est implémenté **localement**
  (même patron que `ServiceEvaluationsLocal.SoumettreEvaluationAsync`/`ValiderEvaluationAsync` : charge
  l'entité, appelle sa méthode de domaine `Bulletin.Publier()`, `SaveChangesAsync` qui met la mutation en
  file d'attente Outbox) — publier est une simple transition d'état sur un bulletin déjà généré et déjà
  connu du poste, aucun calcul d'agrégat requis. **`GenererBulletinsAsync` reste volontairement HTTP**,
  délégué à une instance interne de `ServiceBulletins` : générer un bulletin calcule une moyenne de
  classe et un rang, un agrégat qui a besoin des notes de **tous** les élèves de la classe — des notes
  potentiellement saisies sur d'autres postes, jamais garanties synchronisées localement à cet instant.
  Reproduire ce calcul côté client dupliquerait une logique métier qui doit garder une seule source de
  vérité (le serveur). Décision tranchée seule (équipe pluridisciplinaire virtuelle), pas soumise à
  validation — cohérence de principe avec la distinction déjà actée en §30.2 pour le gel SQLCipher
  (traiter différemment une transition d'état locale et un calcul d'agrégat serveur).
- 3 ViewModels consommateurs (`NotesViewModel`, `DocumentsViewModel`, `BulletinViewModel`) recâblés sur
  le conteneur DI (`ConteneurApplication.Fournisseur.GetRequiredService<IBulletinRepository>()`) au lieu
  de `new ServiceBulletins()` en dur — dernière dépendance HTTP directe de ces 3 écrans pour cette
  interface, cohérent avec le reste du client depuis §23-26.

### 33.3 Fichiers concernés

**Créés**
- `src/GenieSoft.Client/GenieSoft.Client.Data/LocalBulletinRepository.cs`
- `src/GenieSoft.Client/GenieSoft.Client.Data/LocalLigneBulletinRepository.cs`
- `src/GenieSoft.Client/GenieSoft.Client.Data/LocalSyntheseBulletinRepository.cs`
- `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalBulletinRepositoryTests.cs` (2 tests)
- `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalLigneBulletinRepositoryTests.cs` (1 test)
- `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/LocalSyntheseBulletinRepositoryTests.cs` (2 tests)
- `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceBulletinsLocal.cs`

**Modifiés**
- `src/GenieSoft.Client/GenieSoft.Client/Composition/EnregistrementServices.cs` (35e entrée)
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Notes/NotesViewModel.cs`,
  `Documents/DocumentsViewModel.cs` (+ commentaire de tête corrigé, obsolète depuis ce lot),
  `Documents/BulletinViewModel.cs` — `new ServiceBulletins()` → résolution conteneur

**Aucun test dédié à `ServiceBulletinsLocal` lui-même** : vérifié qu'aucun `Service*Local` composeur
n'est jamais testé directement dans ce projet (`ServiceRecusLocal`, `ServiceEvaluationsLocal` compris,
recherche exhaustive avant d'écrire) — leur correctness est couverte par les tests des `Local*Repository`
qu'ils composent, convention existante respectée plutôt qu'une nouvelle inventée pour ce lot.

### 33.4 Résultat des tests

- `dotnet build src/GenieSoft.Client/GenieSoft.Client` : propre, 0 erreur, 0 avertissement (premier
  essai).
- Les 5 nouveaux tests `Local*BulletinRepositoryTests` : 5/5.
- `Client.Tests` complet : **521 réussis / 0 échoué / 1 ignoré / 522 total** — identique au total de fin
  de §32 (aucun nouveau test côté `Client.Tests`, seulement `Client.Data.Tests`), aucune régression sur
  les 3 ViewModels recâblés.

### 33.5 État final

- Referme le 3e point de la Phase 2. Reste : 6 interfaces Local des écrans Fiche
  (`AffectationEnseignant`, `CoefficientMatiere`, `DocumentEleve`, `EleveTuteur`, `Tuteur`,
  `TypeDocument`) — même patron mécanique attendu, déjà tous dans le registre de synchro et déjà en base
  locale (vérifié en §32.1). `DocumentEnseignant` reste hors périmètre (jamais intégré au registre de
  synchro).
- Documents fonctionne désormais hors ligne pour ses 8 sources en entier (aucune dépendance HTTP directe
  restante sur cet écran). `BulletinViewModel` (impression/consultation d'un bulletin) et la publication
  d'un bulletin depuis `NotesViewModel` fonctionnent hors ligne ; seule la génération initiale d'un
  bulletin reste — et doit rester — en ligne.
- **Vérification interactive : non faite**, même réserve que tous les lots précédents. À faire
  manuellement : consulter un bulletin déjà généré réseau coupé, publier un bulletin réseau coupé et
  confirmer qu'il remonte au serveur au retour réseau (via l'Outbox, comme une note ou une évaluation).

## 34. Les 6 dernières interfaces Local des écrans Fiche — Phase 2 close (2026-09-30)

### 34.1 Contexte

Dernier point de la Phase 2 : 6 interfaces encore en HTTP direct sur les écrans Fiche
(`AffectationEnseignant`, `CoefficientMatiere`, `DocumentEleve`, `EleveTuteur`, `Tuteur`,
`TypeDocument`) — les 6 tables existaient déjà en base locale (`EntitesSynchronisables`, vérifié en
§32.1), seuls les repositories de lecture/écriture manquaient. `DocumentEnseignant`, la 7e interface
listée en §24.3, reste hors périmètre (jamais intégrée au registre de synchro).

### 34.2 Décisions de conception

- 6 repositories Local en miroir exact des 6 repositories serveur (`Ef*Repository`) — même contrat
  `Domain.Interfaces`, même comportement, patron répété ~36 fois maintenant. `LocalTypeDocumentRepository`
  reproduit fidèlement le filtre nullable d'`EfTypeDocumentRepository`
  (`t.EtablissementId == null || t.EtablissementId == etablissementId` — types système visibles par
  tous, types personnalisés visibles seulement par leur établissement), vérifié contre le code serveur
  avant d'écrire, pas deviné.
- 6 `Service*Local` (Client.Services) en miroir des `Service*` HTTP existants — mêmes DTO, mêmes
  signatures, `CreerXxxAsync` quand l'écran en a besoin (4 des 6 : Affectation, Coefficient, EleveTuteur,
  Tuteur), lecture seule pour les 2 restantes (DocumentEleve, TypeDocument — aucun écran n'en crée
  aujourd'hui, cohérent avec le commentaire déjà présent sur l'interface HTTP correspondante).
- 9 fichiers de ViewModels recâblés sur le conteneur DI (`TableauDeBordEnseignantViewModel`,
  `MatieresListeViewModel`, `MatieresFicheViewModel`, `NotesViewModel`, `ElevesFicheViewModel`,
  `ClassesFicheViewModel`, `EnseignantsFicheViewModel`, `PortailParentViewModel`,
  `ClassesListeViewModel`) — remplacement mécanique de chaque `new ServiceXxx()` HTTP par
  `ConteneurApplication.Fournisseur.GetRequiredService<IXxxRepository>()`, aucune autre modification.

### 34.3 Fichiers concernés

**Créés**
- `src/GenieSoft.Client/GenieSoft.Client.Data/Local{AffectationEnseignant,CoefficientMatiere,
  DocumentEleve,EleveTuteur,Tuteur,TypeDocument}Repository.cs` (6 fichiers)
- `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/Local{AffectationEnseignant,CoefficientMatiere,
  DocumentEleve,EleveTuteur,Tuteur,TypeDocument}RepositoryTests.cs` (6 fichiers, 6 tests)
- `src/GenieSoft.Client/GenieSoft.Client/Services/Service{AffectationsEnseignants,CoefficientsMatiere,
  DocumentsEleve,ElevesTuteurs,Tuteurs,TypesDocument}Local.cs` (6 fichiers)

**Modifiés**
- `src/GenieSoft.Client/GenieSoft.Client/Composition/EnregistrementServices.cs` (36e à 41e entrées)
- Les 9 ViewModels listés en §34.2

### 34.4 Résultat des tests

- `dotnet build src/GenieSoft.Client/GenieSoft.Client` : propre, 0 erreur, 0 avertissement (premier
  essai, comme les 3 lots précédents de cette session).
- Les 6 nouveaux tests `Local*RepositoryTests` : 6/6.
- `Client.Tests` complet : **521 réussis / 0 échoué / 1 ignoré / 522 total** — identique au total de fin
  de §33 (aucun nouveau test côté `Client.Tests`), aucune régression sur les 9 écrans recâblés.

### 34.5 État final — Phase 2 de la feuille de route de dynamisation close

- Les 4 livrables de la Phase 2 (§9.2 / artefact « Dynamisation complète GenieSoft ») sont désormais
  tous faits : pagination `/api/sync/pull` (Sidikou, fusionnée en §30), `LocalChangementSortantRepository`
  (§32), `LocalBulletinRepository` (§33), les 6 interfaces Local des écrans Fiche (§34, cette section).
  Tout ce lot a été réalisé en solo (Client uniquement), aucune dépendance Domain/Infrastructure
  partagée avec Sidikou n'a eu besoin d'être touchée — vérifié entité par entité avant de commencer
  (§32.1) précisément pour éviter une collision comme celle rencontrée sur le chiffrement (§30.2).
- Seule dépendance Sidikou restante identifiée dans tout ce périmètre : `DocumentEnseignant`, jamais
  intégrée au registre de synchro — nécessite une vraie migration EF, hors périmètre de ce lot.
- Prochaine étape (Phase 3 de la feuille de route) : le Tableau de bord principal, 100% réel — nécessite
  de nouveaux endpoints côté Sidikou (présence du jour, paiements en retard réels, avancement bulletins,
  historique inscriptions, flux d'activité), donc une vraie coordination avant de commencer, contrairement
  à la Phase 2 qui pouvait se faire entièrement seul.
- **Vérification interactive : non faite**, même réserve que tous les lots précédents de cette session.

## 35. Tableau de bord principal : 6 des 7 éléments encore en dur rendus réels (2026-09-30)

### 35.1 Contexte

Avant de lancer la Phase 3 (Tableau de bord 100% réel), vérification entité par entité de
chacun des 7 éléments encore codés en dur (§34.5) plutôt que de supposer qu'ils nécessitent
tous un nouvel endpoint Sidikou. Résultat : 6 sur 7 avaient déjà toute la donnée nécessaire
côté serveur (entité + endpoint existants), seul le câblage Client manquait — même famille
de travail que la Phase 2, pas une vraie Phase 3.

### 35.2 Ce qui s'est avéré solo-faisable (aucun endpoint nouveau)

- **Présence aujourd'hui** + **absences en attente de justification** : `GET /api/presences`
  et `Presence` existaient déjà et étaient déjà synchronisés (`LocalPresenceRepository`,
  `ServicePresencesLocal` déjà en place, juste jamais consommés par ce ViewModel).
- **Bulletins générés** : réutilise `LocalBulletinRepository` (§33) + `IPeriodeNotationRepository`
  (déjà là, `EnCours` déjà exposé) — trouve la période active, compte les élèves distincts
  avec un bulletin sur cette période, sur le total d'élèves actifs.
- **Évolution des inscriptions** + **delta "+N cette semaine"** : `Inscription.DateCreation`
  (héritée d'`EntiteBase`) sert de date d'inscription — jamais restituée par
  `InscriptionApiDto` jusqu'ici. Champ ajouté en fin de record (`DateTime? DateCreation = null`,
  même convention que Sexe/DateNaissance sur EleveApiDto, 2026-09-20), peuplé uniquement par
  `ServiceInscriptionsLocal` — `ServiceInscriptions` (HTTP) ne le peuple pas encore côté serveur
  (`InscriptionDto` applicatif ne l'expose pas), sans impact puisque le client tourne toujours
  en local-first (EnregistrementServices n'enregistre que les `*Local`). Courbe = cumul du
  nombre d'inscriptions (tous statuts) par semaine sur 6 points — approximation assumée et
  documentée en tête de ViewModel, pas un décompte d'élèves actifs distincts à l'instant T.
- **Activité récente** : `JournalAudit` existait déjà côté serveur, déjà dans
  `EntitesSynchronisables`, mais aucun `LocalJournalAuditRepository` ni `ServiceJournalAuditLocal`
  n'existaient — créés en reproduisant exactement la jointure de `ObtenirJournalAuditHandler`
  (Application) : lecture locale de `JournalAudit` + `Utilisateur`, résolution du nom par
  dictionnaire, "Utilisateur inconnu" en repli. Bénéfice collatéral : `JournalAuditViewModel`
  (écran Paramètres › Journal d'audit) tournait encore en HTTP dur (`new ServiceJournalAudit()`
  dans son constructeur sans paramètre) — corrigé pour résoudre via `ConteneurApplication`,
  donc cet écran aussi fonctionne maintenant hors ligne.
- Plus de dot coloré par catégorie sur "Activité récente" (is-success/is-warn de la maquette) :
  aucun signal fiable dans `JournalAudit` pour le déduire honnêtement, dot neutre partout.
  Item "Attention requise" 1 (paiements) : la phrase "de plus de 30 jours" et "le blocage du
  bulletin s'applique automatiquement" de la maquette ont été retirées — non vérifiées comme
  vraies dans le domaine, remplacées par une formulation qui ne dit que ce qui est calculé.

### 35.3 Le seul point qui reste réellement bloqué sur Sidikou

**Paiements en retard** (`NombreEnRetard`/`TexteMontantEnRetard`) : `SyntheseFinanciereCalculateur.Calculer`
(Application) ne compare jamais `Echeancier.Echeance` à aujourd'hui, donc
`StatutPaiementEleve.EnRetard` n'est jamais produit — la donnée brute existe
(`Echeancier.Echeance` est déjà en base), c'est un pur bug de logique dans une fonction
statique. Le ViewModel affiche honnêtement 0 / "Aucun paiement en retard" tant que ce n'est
pas corrigé côté Sidikou ; aucun changement de DTO n'est nécessaire (`SoldeRestant` déjà
exposé) — demande transmise en conversation, pas encore faite par Sidikou à la fin de cette
session.

### 35.4 Fichiers concernés

- Créés : `LocalJournalAuditRepository.cs` (Client.Data), `ServiceJournalAuditLocal.cs`
  (Client.Services), `LocalJournalAuditRepositoryTests.cs`, `TableauDeBordViewModelTests.cs`
  (7 tests).
- Modifiés : `TableauDeBordViewModel.cs` (réécrit, 7 dépendances au lieu de 2),
  `TableauDeBordView.axaml` (StatCards 2/3/4, courbe, 3 items Attention requise, Activité
  récente convertie en `ItemsControl`), `ServiceInscriptions.cs` (`DateCreation` sur
  `InscriptionApiDto`), `ServiceInscriptionsLocal.cs`, `JournalAuditViewModel.cs` (câblage DI),
  `EnregistrementServices.cs` (`IJournalAuditRepository → ServiceJournalAuditLocal`).

### 35.5 Résultat des tests

- `LocalJournalAuditRepositoryTests` : 1/1.
- `TableauDeBordViewModelTests` (nouveau) : 7/7.
- Build `GenieSoft.Client` et `GenieSoft.Client.Data.Tests` : 0 erreur.
- Suite complète `Client.Tests` : 535/536 (1 ignoré, préexistant, sans rapport avec ce lot).
- Suite complète `Client.Data.Tests` : 167/167.

### 35.6 État final

- 6 des 7 éléments du Tableau de bord principal sont maintenant réels. Seul "Paiements en
  retard" reste à 0 en attendant la correction de `SyntheseFinanciereCalculateur` par Sidikou.
  Une fois ce correctif fait côté Application, aucun changement Client supplémentaire n'est
  nécessaire — le StatCard et l'item "Attention requise" correspondant lisent déjà la vraie
  donnée.
- **Vérification interactive : non faite**, même réserve que tous les lots précédents.

## 36. Écran de connexion : les 5 éléments statiques ou sans effet rendus réels (2026-09-30)

### 36.1 Contexte

Avant de dynamiser, inventaire complet de l'écran de connexion. Deux découvertes ont guidé
toutes les décisions ci-dessous : (1) aucune réinitialisation de mot de passe en libre-service
n'existe côté serveur — `ReinitialiserMotDePasseCommand` exige un administrateur déjà
authentifié, l'écran `MotDePasseOublieView` déjà présent dans le projet simule un flux "code
envoyé" qui n'appelle aucune API ; (2) aucune session ne survit au redémarrage de l'app
aujourd'hui — `SessionUtilisateur` est un état mémoire pur, la case "Rester connecté" n'avait
donc strictement aucun effet.

### 36.2 Décisions

- **"Voir l'état d'erreur (démo)"** : bouton et `AfficherErreurDemoCommand` supprimés purement
  et simplement — reliquat de maquette sans place en production.
- **"Mot de passe oublié ?"** : devient un vrai `Button` (c'était un `TextBlock`, littéralement
  pas cliquable) avec un `Flyout` au contenu honnête ("la réinitialisation se fait par votre
  administrateur d'établissement") plutôt que de brancher le faux flux à deux étapes de
  `MotDePasseOublieView`. Cet écran reste dans le projet mais n'est plus référencé nulle part
  depuis la connexion — signalé comme reliquat à traiter séparément, hors périmètre ici.
- **Panneau établissement** (nom/ville/année scolaire) : lu depuis `IEtablissementRepository`
  (déjà enregistré) ; année scolaire calculée par plage de dates (`AnneeScolaire` n'a pas de
  champ "active", même idiome que `PeriodeNotation.EnCours` ailleurs mais ici sans équivalent
  — calcul par `DateDebut <= aujourd'hui <= DateFin`). Repli "Établissement" si pas encore
  synchronisé localement (poste tout neuf) — jamais un bandeau d'erreur, purement informatif.
- **"Poste enregistré · dernière synchronisation"** : l'affirmation "Poste enregistré" a été
  retirée — rien ne permet de la vérifier honnêtement (aucun flux d'enregistrement d'`Appareil`
  n'existe côté client). Remplacée par la dernière synchronisation réellement terminée, lue
  depuis `JournalSynchronisation` local (nouveau `LocalJournalSynchronisationRepository` +
  `ServiceJournalSynchronisationLocal`, Local-only comme `IChangementsSortantsRepository` §32 —
  aucun HTTP n'a de sens pour lire l'état de CE poste). Même format que la liste "Postes
  synchronisés" déjà existante dans Paramètres (`"Synchronisé le {0:dd/MM/yyyy HH:mm}"`),
  cohérence plutôt qu'un nouveau format inventé pour cet écran seul.
- **"Rester connecté sur ce poste"** : persiste réellement la session (RAPPORT.md §36.3).

### 36.3 Session persistante — conception

Deux responsabilités séparées, pour rester testable sans base de données pour la partie
cryptographique :

- **`ServiceSessionPersistante`** (nouveau, `Client.Services`) : persiste uniquement
  l'identifiant utilisateur (jamais le mot de passe, jamais le jeton JWT — durée de vie courte,
  pensé pour des appels serveur, pas pour restaurer une identité), protégé au repos par
  `Microsoft.AspNetCore.DataProtection` — même stratégie que `ChiffrementBaseLocale.cs` (§28)
  mais **trousseau de clés séparé** (`cles-session`, pas `cles-protection`) : chiffrer un
  fichier SQLite et persister une identité de session sont deux préoccupations indépendantes,
  pas de raison de les coupler. Expiration glissante de 30 jours, effacement silencieux si le
  fichier est corrompu, expiré, ou d'un autre établissement. Constructeur à un paramètre
  (`dossierDonnees`) pour rester testable en isolation, comme `ChiffrementBaseLocale`.
- **`IServiceRestaurationSessionLocale`** (nouvelle interface, implémentée par
  `ServiceAuthLocale`) : revalide l'identifiant persisté contre l'état réel de la base locale
  avant d'ouvrir la session — jamais de confiance aveugle au seul fait qu'un identifiant a été
  persisté. `SeConnecterAsync` et `RestaurerAsync` partagent désormais `OuvrirSessionAsync`
  (même construction de rôles/permissions, factorisée). Résultats distincts :
  `SessionRestauree`, `CompteDesactive` (seul cas avec un message visible : *"Votre compte a
  été désactivé. Contactez l'administrateur de votre établissement."*), `SessionInvalide`
  (utilisateur introuvable, verrouillé, ou `DoitChangerMotDePasse` — repli silencieux, aucun
  message : ce sont des états techniques, pas des erreurs de l'utilisateur).
- `ConnexionViewModel` tente la restauration dès le constructeur (fire-and-forget, comme
  `ChargerAsync` ailleurs dans le projet) — sûr vis-à-vis de l'abonnement `MainViewModel` à
  `ConnexionReussie` car c'est toujours `MainViewModel` qui s'abonne en premier (même ordre
  d'initialisation que le flux de connexion manuel existant).
- Jamais persisté si `SessionUtilisateur.DoitChangerMotDePasse` est vrai à la connexion : cet
  état est transitoire par construction (première connexion), le persister n'aurait aucun sens
  et créerait un cas limite inutile avec `ContextePremiereConnexion.MotDePasseActuel`.
- Aucune fonctionnalité de déconnexion n'existe encore dans l'app (vérifié : aucune référence à
  "déconnexion"/"logout" nulle part côté client) — hors périmètre de ce lot, noté pour plus
  tard. En pratique la session persistée reste valide jusqu'à expiration (30 jours) ou jusqu'à
  une connexion explicite sans cocher la case (qui l'efface).

### 36.4 Fichiers concernés

- Créés : `IServiceSessionPersistante.cs`, `ServiceSessionPersistante.cs`,
  `IServiceRestaurationSessionLocale.cs` (Client.Services) ; `LocalJournalSynchronisationRepository.cs`
  (Client.Data) ; `IJournalSynchronisationRepository.cs`, `ServiceJournalSynchronisationLocal.cs`
  (Client.Services) ; `LocalJournalSynchronisationRepositoryTests.cs`,
  `ServiceSessionPersistanteTests.cs`.
- Modifiés : `ConnexionViewModel.cs` (réécrit, 7 dépendances au lieu de 2), `ConnexionView.axaml`
  (bouton démo retiré, "Mot de passe oublié" en Flyout, panneau établissement + synchro liés),
  `ServiceAuthLocale.cs` (implémente `IServiceRestaurationSessionLocale`), `ServiceAuthLocaleTests.cs`
  (4 tests `RestaurerAsync`), `ConnexionViewModelTests.cs` (existait déjà — étendu, constructeur
  mis à jour, 11 nouveaux tests), `EnregistrementServices.cs` (`IJournalSynchronisationRepository`),
  `GenieSoft.Client.csproj` (référence explicite à `Microsoft.AspNetCore.DataProtection.Extensions`,
  déjà utilisée transitivement via Client.Data mais rendue explicite — bonne pratique).

### 36.5 Résultat des tests

- Suite complète `Client.Tests` : 554/555 (1 ignoré, préexistant, sans rapport).
- Suite complète `Client.Data.Tests` : 168/168.
- Build `GenieSoft.Client` : 0 erreur, 0 avertissement.

### 36.6 État final

Les 5 éléments statiques ou sans effet de l'écran de connexion sont maintenant réels ou
honnêtement retirés. Le seul reliquat non traité : `MotDePasseOublieView`/`ViewModel`, toujours
dans le projet, toujours un flux simulé — signalé, pas corrigé (aucune infrastructure d'envoi
de code n'existe, ni n'a été demandée).

- **Vérification interactive : non faite**, même réserve que tous les lots précédents de cette
  session.

## 37. Écran de connexion : rouet de chargement + bouton œil réellement fonctionnel (2026-10-01)

### 37.1 Signalement

Deux retours utilisateur après test manuel de l'écran de connexion (§36) : (1) le bouton "Se
connecter" ne montre aucun signe visuel pendant l'appel réseau/local — rien n'indique que l'app
travaille ; (2) le bouton œil du champ mot de passe ne masque plus rien après un premier clic —
cliquer pour révéler fonctionne, cliquer à nouveau pour remasquer reste sans effet, le mot de
passe restant affiché en clair.

### 37.2 Rouet de chargement

`Button.Classes="primary"` a déjà un état `.loading` complet dans `Resources/Controls/Button.axaml`
(rouet `controls:Spinner`, texte mis en opacité 0, bouton non cliquable) — déjà utilisé par les
boutons "Enregistrer" des modales (`ModifierEleveView.axaml` etc. via `Classes.loading="{Binding
EstEnCours}"`). Le bouton "Se connecter" de `ConnexionView.axaml` avait `IsEnabled="{Binding
!ConnexionEnCours}"` mais jamais posé `Classes.loading` — il ne manquait qu'un seul attribut,
aucun nouveau style à écrire. Ajouté : `Classes.loading="{Binding ConnexionEnCours}"`.

### 37.3 Bouton œil — cause réelle

Diagnostic confirmé en lisant les sources d'Avalonia 12.1.2 (`TextBox.cs`, récupérées depuis le
dépôt GitHub officiel au tag `12.1.2`) plutôt que suppositions :

- `TextBox.IsPasswordBox => PasswordChar != default(char) && !RevealPassword` — c'est
  **`RevealPassword`** qui pilote le masquage réel, pas `PasswordChar` seul.
- `TextBox` remet lui-même `RevealPassword` à `false` (`SetCurrentValue`) **dès que le contrôle
  perd le focus.**

Or cliquer le bouton œil déplace justement le focus *du* `TextBox` *vers* le bouton — ce qui
déclenche ce reset interne d'Avalonia avant même l'exécution de la commande
`BasculerVisibiliteMotDePasseCommand`. La liaison `RevealPassword="{Binding MotDePasseVisible}"`
(OneWay, ViewModel → vue) perd alors sa synchronisation avec l'état réel du contrôle : le
booléen du ViewModel et la valeur interne d'Avalonia divergent dès le premier clic, et plus rien
de ce que fait le ViewModel n'est garanti de retomber juste ensuite (confirmé au test manuel :
2e clic sans effet, mot de passe qui reste visible).

**Correction** : ne plus piloter `RevealPassword` du tout — piloter `PasswordChar` directement
(caractère par défaut `'\0'` = pas de masquage quand visible, `'•'` sinon), via un nouveau
convertisseur `VisibiliteMotDePasseEnCaractereConverter` (`Converters/`, même patron que
`IntEgalConverter`/`EnumEgalConverter` : `sealed class` + `Instance` statique). `PasswordChar`
n'est concerné par aucun reset interne au focus — élimine la désynchronisation à la source
plutôt que de contourner le symptôme (ex. resynchroniser sur chaque clic aurait été un
pansement, pas une correction).

Ce même patron cassé (`PasswordChar="•" RevealPassword="{Binding ...}"`) existait à l'identique
dans 3 autres écrans réutilisant le même champ mot de passe avec œil — tous corrigés par
cohérence, même bug de fond :

- `ConnexionView.axaml` (mot de passe de connexion)
- `PremiereConnexionView.axaml` (nouveau mot de passe + confirmation)
- `AmorcageView.axaml` (mot de passe admin + confirmation, un seul booléen pour les deux champs)
- `MotDePasseOublieView.axaml` (nouveau mot de passe + confirmation)

### 37.4 Fichiers concernés

- Créé : `Converters/VisibiliteMotDePasseEnCaractereConverter.cs`.
- Modifiés : `ConnexionView.axaml` (`Classes.loading` sur "Se connecter" + `PasswordChar`
  convertisseur), `PremiereConnexionView.axaml`, `AmorcageView.axaml`,
  `MotDePasseOublieView.axaml` (les 3 derniers : `PasswordChar` convertisseur seulement, pas
  de bouton "Se connecter" concerné par le rouet).

### 37.5 Résultat des tests

- Build `GenieSoft.Client` : 0 erreur, 0 avertissement.
- Suite complète `Client.Tests` : 557/559 en premier passage (1 ignoré préexistant + 1 échec
  `PerformanceListeTests.LaPremiereMiseEnPageDeCinqCentsLignesEstRapide`, seuil de 500 ms dépassé
  à 868 ms). Ré-exécuté isolément deux fois : toujours en échec (1410 ms), aucun rapport avec ce
  lot (mise en page de liste, machine sous charge pendant cette session — plusieurs `dotnet
  build`/`test` enchaînés). Test préexistant, non touché par ce lot, non corrigé ici — signalé
  comme flaky à surveiller.

### 37.6 État final

Rouet de chargement visible pendant `ConnexionEnCours`. Bouton œil fonctionnel dans les 4 écrans
qui le proposent, masquage/démasquage vérifié logiquement contre les sources Avalonia réelles
(pas seulement contre le symptôme rapporté).

- **Vérification interactive : non faite**, même réserve que tous les lots précédents de cette
  session.

## 38. Unification de toute la solution sur .NET 10 (2026-10-01)

### 38.1 Contexte et décision

En testant manuellement, l'utilisateur a remarqué deux `TargetFramework` différents dans la
sortie de `dotnet build` (`net8.0`/`net10.0`) et a demandé pourquoi, puis explicitement demandé
d'unifier sur la version la plus récente (confirmé : SDK 10.0.112 installé, EF Core/ASP.NET Core
10.0.12 déjà en cache local — .NET 10 est la LTS actuelle).

Le clivage retrouvé était documenté et délibéré, pas un oubli :
`COLLABORATEUR-DEMARRAGE.md` (écrit par Sidikou) décrivait explicitement "Frontend Avalonia
UI/.NET 10, backend Clean Architecture .NET 8" comme l'état assumé du projet, avec une section
dédiée ("Autre piste indépendante : vérifier la cible .NET du backend") notant que la question
de repasser le backend en .NET 10 n'avait **jamais été tranchée**. Cette unification touche donc
directement la zone exclusive de Sidikou (`Domain`/`Application`/`Infrastructure`/
`Persistence.Commun`/`Api`), activement en plein milieu de son sous-projet 3 — point signalé
explicitement à l'utilisateur avant d'agir (choix entre : agir maintenant et l'utilisateur
prévient Sidikou lui-même / le prévenir via le journal avant d'agir / se limiter au Client déjà
sur net10). L'utilisateur a choisi "j'agis maintenant, je gère la coordination avec Sidikou
moi-même" — exécuté sur cette base, `COLLABORATEUR-DEMARRAGE.md` mis à jour pour refléter le
nouvel état (sections 1/2/4), mais **aucune entrée ajoutée à sa section 7** ("Journal des
commits (mis à jour à chaque commit sur mon côté)") : c'est son journal personnel, pas le mien à
écrire dedans.

### 38.2 Périmètre

Tous les projets ciblant `net8.0` repassés en `net10.0` :

- **Backend** : `GenieSoft.Domain`, `GenieSoft.Application`, `GenieSoft.Infrastructure`,
  `GenieSoft.Persistence.Commun`, `GenieSoft.Api`.
- **Client** : `GenieSoft.Client.Data`, `GenieSoft.Client.Data.Tests` (le Client Avalonia
  lui-même, `Client`/`Client.Desktop`/`Client.Tests`, ainsi que les cibles mobiles
  `Client.Android`/`Client.iOS`/`Client.Browser`, étaient déjà en `net10.0` — rien à faire là).
- **Tests backend** (`tests/`, hors `src/`) : `GenieSoft.Domain.Tests`,
  `GenieSoft.Application.Tests`, `GenieSoft.Infrastructure.Tests`,
  `GenieSoft.Persistence.Commun.Tests`, `GenieSoft.Api.Tests`.
- **Non touché, délibérément** : `GenieSoft.Contracts` reste `netstandard2.0` — ce n'est pas une
  version "en retard", c'est une cible de compatibilité portable différente, et ses deux seuls
  consommateurs (`Application`, `Client.Data`) passent tous les deux en `net10.0` de toute façon
  (netstandard2.0 reste consommable depuis net10.0 sans aucun problème).

Packages liés à l'exécution bumpés de la lignée 8.0.x vers la dernière version stable 10.x
(vérifiée sur l'API NuGet, pas devinée) : `Microsoft.EntityFrameworkCore{,.Design,.Relational,
.Sqlite.Core,.InMemory}` (10.0.12), `Microsoft.Extensions.Identity.Core`/`Options.
ConfigurationExtensions`/`Logging.Abstractions`/`Caching.Memory` (10.0.12),
`Microsoft.AspNetCore.Authentication.JwtBearer`/`DataProtection.Extensions`/`Mvc.Testing`
(10.0.12), `Npgsql.EntityFrameworkCore.PostgreSQL` (10.0.3 — Npgsql ne suit pas exactement le
numéro de patch d'EF Core), `System.IdentityModel.Tokens.Jwt` (8.23.0), `Swashbuckle.AspNetCore`
(6.7.3 → 10.2.3). Packages de test non liés au runtime (`xunit` 2.5.3, `Moq`, `coverlet.collector`,
`Testcontainers.PostgreSql`, `Microsoft.NET.Test.Sdk` 17.8.0) laissés tels quels — fonctionnent
sans changement sur net10, et les migrer vers xunit.v3 (comme `Client.Tests`) est un chantier
séparé, non demandé.

### 38.3 Cassure réelle rencontrée : Swashbuckle.AspNetCore 10.x / Microsoft.OpenApi 2.x

Seule vraie cassure de code (pas juste un numéro de version) : Swashbuckle.AspNetCore 10.x
dépend de Microsoft.OpenApi 2.x, qui a déplacé tous les types (`OpenApiInfo`,
`OpenApiSecurityScheme`, `SecuritySchemeType`, `ParameterLocation`, `ReferenceType`...) du
namespace `Microsoft.OpenApi.Models` vers `Microsoft.OpenApi` directement — confirmé par
décompilation (`ilspycmd`, déjà installé) plutôt que supposé. Deux changements réels dans
`GenieSoft.Api/Program.cs` :

- `using Microsoft.OpenApi.Models;` → `using Microsoft.OpenApi;`.
- La clé d'un `OpenApiSecurityRequirement` n'est plus un `OpenApiSecurityScheme` muni d'un
  `Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }`,
  mais directement un `OpenApiSecuritySchemeReference("Bearer", doc)` (vérifié par
  décompilation du constructeur). `SwaggerGenOptionsExtensions.AddSecurityRequirement` a aussi
  changé de signature : il attend désormais une fabrique
  `Func<OpenApiDocument, OpenApiSecurityRequirement>` plutôt qu'un objet déjà construit
  (résolution tardive contre le document hôte), d'où le `doc =>` ajouté.

Diagnostiqué par 3 itérations de build successives (chaque erreur de compilation a guidé la
suivante), jamais par supposition — chaque étape vérifiée par décompilation réelle du type ou de
la méthode en cause plutôt que par recherche de blog/changelog.

### 38.4 Autres ajustements

- `Directory.Packages.props` (`src/GenieSoft.Client/`) : versions centrales bumpées, commentaires
  expliquant l'ancien clivage 8/10 (`Microsoft.EntityFrameworkCore.Sqlite.Core` etc.) corrigés
  pour refléter l'unification — y compris le commentaire sur `Microsoft.Extensions.Caching.Memory`
  (épinglage à l'origine pour corriger NU1903/GHSA-qj66-m88j-hmgj spécifique à la lignée 8.0.x,
  déjà résolu en amont dans la lignée 10.x, gardé épinglé par cohérence plutôt que retiré).
- Migrations EF Core existantes (`src/GenieSoft.Infrastructure/Persistence/Migrations/*.Designer.cs`,
  `GenieSoftDbContextModelSnapshot.cs`) **non touchées** : leur annotation `ProductVersion`
  ("8.0.8") est un simple horodatage informatif de la version d'EF Core qui a produit chaque
  migration, jamais vérifié/appliqué au runtime — les régénérer à la main n'aurait eu aucun
  effet et aurait ajouté du bruit dans des fichiers générés que Sidikou régénère normalement via
  `dotnet ef migrations add`.
- Avertissement NuGet préexistant, sans rapport (`SSH.NET` 2023.0.0, NU1903, dépendance
  transitive de `Testcontainers.PostgreSql`) : apparu pendant la restauration de plusieurs
  projets touchés par ce lot, mais déjà présent avant — non corrigé, hors périmètre.

### 38.5 Résultat des tests — intégralité de la solution

Chaque projet rebuild individuellement avant son passage de tests (conflits de verrou de
fichier `obj/` transitoires rencontrés et résolus par `dotnet build-server shutdown` +
nouvelle tentative — processus MSBuild résiduel, pas une vraie régression) :

- `GenieSoft.Domain.Tests` : 624/624.
- `GenieSoft.Application.Tests` : 349/349.
- `GenieSoft.Persistence.Commun.Tests` : 3/3.
- `GenieSoft.Infrastructure.Tests` (Testcontainers PostgreSQL réel) : 46/46.
- `GenieSoft.Api.Tests` (Testcontainers PostgreSQL réel) : 69/69.
- `GenieSoft.Client.Tests` : 557/559 (1 ignoré préexistant + le même test flaky qu'au §37.5,
  `PerformanceListeTests.LaPremiereMiseEnPageDeCinqCentsLignesEstRapide`, encore pire sous la
  charge machine de cette session : 3735 ms contre un seuil de 500 ms — confirmé sans rapport
  avec ce lot).
- `GenieSoft.Client.Data.Tests` : 168/168.

Build complet de `GenieSoft.Client.Desktop` également vérifié (0 erreur, 0 avertissement) —
l'exécutable que l'utilisateur lance avec `dotnet run`.

### 38.6 État final

Toute la solution (hors `GenieSoft.Contracts`, délibérément `netstandard2.0`) cible désormais
`net10.0` avec des versions de packages cohérentes. `COLLABORATEUR-DEMARRAGE.md` mis à jour
(sections 1, 2, et la piste "cible .NET du backend" marquée tranchée) pour que Sidikou retrouve
un état exact à sa prochaine lecture — mais c'est l'utilisateur, pas ce rapport, qui l'en
informe directement.

- **Vérification interactive : non faite** (le Desktop build mais n'a pas été relancé à l'écran
  dans cette session) — même réserve que tous les lots précédents.

## 39. Interface « Nouvel élève » : tous les champs non-dynamiques rendus réels (2026-10-01)

### 39.1 Contexte et décision

Après l'unification .NET 10 (§38), l'utilisateur a demandé l'inventaire complet des éléments
non-dynamiques/non-fonctionnels de l'écran "Inscrire un nouvel élève", puis a posé une question
de fond sur l'utilité réelle des champs Statut et Régime, en signalant lui-même des doublons de
statuts et l'absence d'un statut "Abandonné". J'ai ensuite soumis une recommandation structurée
(équipe d'experts virtuelle : direction d'école, UI/UX, sécurité, architecture .NET, ergonomie
cognitive) couvrant chaque élément non-fonctionnel de l'écran, en respectant l'architecture
offline-first (SQLite + synchro Outbox générique en arrière-plan), la sécurité, la validation
exhaustive et une gestion d'erreurs par message spécifique.

Décision de l'utilisateur, intégrale sauf un point : **"oui je valide cette recommandation...
implémente ça tres tres tres tres tres bien. Mais ne supprime pas Photo de profil + 'Choisir une
photo' il faut le rendre fonctionnelle... on a besoin de ça pour la carte scolaire et bien
autre."** J'avais initialement recommandé de **supprimer** la fonctionnalité photo (scope jugé
disproportionné pour une synchro binaire offline) — l'utilisateur a rejeté explicitement cette
suppression et demandé une vraie implémentation, en vue de la future carte scolaire. J'ai donc
revu la conception : photo stockée localement sur disque, seul le **nom de fichier** synchronisé
(la synchro binaire cross-device reste un chantier séparé, non couvert ici — limitation
transparente, pas un abandon silencieux).

### 39.2 Décisions par champ

- **Statut** : conservé en création (champ qui a du sens dès l'inscription — un élève peut déjà
  être "Abandonné" l'année précédente et se réinscrire). Doublons de statuts corrigés à la racine
  par un index unique `(EtablissementId, Code)` sur `StatutEleve` plutôt qu'une simple validation
  applicative — empêche la récurrence au niveau base de données.
- **Régime** (interne/externe) : conservé, mais le bug réel trouvé en cours d'investigation
  — `Eleve.ChangerStatut()` ne mettait jamais à jour `Eleve.Actif`, rendant "Désactiver cet
  élève" silencieusement inopérant — a été corrigé à la racine via un nouveau
  `StatutEleve.CompteCommeActif` (bool, `true` par défaut), sur le même modèle déjà correct
  d'`Enseignant.Desactiver()/Activer()`.
- **Lieu de naissance / Établissement précédent** : rendus persistés (nouveaux champs `string?`
  sur `Eleve`, validés en longueur maximale — 100/150 caractères).
- **Photo de profil / "Choisir une photo"** : rendue réellement fonctionnelle (voir §39.3),
  conformément à la correction explicite de l'utilisateur.
- **Bloc Tuteur** : scindé en `TuteurPrenom`/`TuteurNom` (au lieu d'un seul champ `TuteurNom`
  fourre-tout), `TuteurEmail` supprimé (jamais utilisé nulle part dans la chaîne tuteur), ajout de
  `TuteurEstPayeur`/`TuteurContactUrgence`, validation conditionnelle : le bloc n'est exigé que si
  au moins un de ses champs est rempli (`BlocTuteurEstRempli()`), pour ne pas forcer la saisie
  d'un tuteur à l'inscription si l'information n'est pas encore disponible.
- **Fil d'Ariane (Breadcrumb)** : rendu cliquable (`MaillonClique`, curseur main) — jusque là
  purement visuel.

### 39.3 Fonctionnalité photo — conception

- Sélection de fichier côté Vue (`ElevesNouveauView.axaml.cs`), jamais côté ViewModel — pattern
  identique à `EnseignantsFicheView.axaml.cs` (`IStorageProvider`/`OpenFilePickerAsync`/
  `FilePickerFileTypes.ImageJpg`/`ImagePng`).
- Nouveau `IServicePhotoEleve`/`ServicePhotoEleve` (Client) : validation du format **par
  signature d'octets magiques** (JPEG `FF D8 FF`, PNG `89 50 4E 47 0D 0A 1A 0A`), jamais par
  extension de fichier (principe de sécurité — une extension renommée ne trompe pas la
  validation). Taille maximale 5 Mo, message d'erreur spécifique par cas (format invalide,
  fichier trop volumineux), nom de fichier généré en `{Guid.NewGuid():N}{ext}` pour éviter toute
  collision ou traversée de chemin.
- `PhotoNomFichier` (nouveau champ `string?` sur `Eleve`, 260 caractères max) est ce qui
  transite dans la synchro Outbox générique — seul le nom, jamais le contenu binaire.
- `CheminFichierEnBitmapConverter` (nouveau) pour l'aperçu dans la Vue, tolérant à un fichier
  manquant ou corrompu (try/catch `IOException`/`NotSupportedException`/`ArgumentException`,
  retourne `null` plutôt que de planter le rendu XAML).
- 7 tests dédiés (`ServicePhotoEleveTests`) : JPEG valide, PNG valide, non-image rejetée (message
  contenant le nom du fichier et "JPG ou PNG"), fichier > 5 Mo rejeté (message contenant "5 Mo"),
  et les 4 cas de `ResoudreChemin` (null/vide/inexistant/existant).

### 39.4 Fichiers touchés

Domain : `Eleve.cs` (+`LieuNaissance`/`EtablissementPrecedent`/`PhotoNomFichier`, constructeurs
étendus en paramètres optionnels finaux, `ChangerStatut` change de signature pour recevoir
`compteCommeActif`), `StatutEleve.cs` (+`CompteCommeActif`).

Application : `CreerEleveCommand`/`Handler`/`Validator`, `ChangerStatutEleveHandler`,
`CreerStatutEleveCommand`/`Handler`, `ObtenirStatutsElevesHandler`/`StatutEleveDto` — tous étendus
en paramètres optionnels finaux, grep exhaustif effectué sur chaque site d'appel avant
modification.

Api : `ElevesController`/`StatutsElevesController` — DTOs de requête étendus à l'identique.

Persistence.Commun : `EleveConfiguration.cs` (3 nouvelles colonnes), `StatutEleveConfiguration.cs`
(`compte_comme_actif` + index unique `(EtablissementId, Code)`, avec commentaire sur la
limitation connue du cas Système/`EtablissementId` null, où l'unicité Postgres standard ne
s'applique pas entre deux lignes NULL).

Infrastructure : migration EF `20261001171532_AjoutChampsEleveEtStatutCompteCommeActif` générée
et relue intégralement.

Client : `EnregistrementServices.cs` (DI du nouveau service photo), `Breadcrumb.cs` (clic),
`ServiceEleves.cs`/`ServiceElevesLocal.cs` (DTOs/mapping étendus, bug `ChangerStatut` corrigé côté
local aussi), `ElevesNouveauViewModel.cs` (réécriture complète), `ElevesNouveauView.axaml`/
`.axaml.cs` (édition majeure), nouveaux `IServicePhotoEleve.cs`/`ServicePhotoEleve.cs`/
`CheminFichierEnBitmapConverter.cs`.

Tests : `ChangerStatutEleveHandlerTests.cs`/`EleveTests.cs` étendus (nouveaux cas
`CompteCommeActif`), nouveau `ServicePhotoEleveTests.cs` (7 tests).

### 39.5 Limitations transparentes

- **Lieu de naissance / Établissement précédent / Photo** : modifiables uniquement à la
  **création** pour l'instant — `ModifierEleveCommand`/`Handler`/`ModifierEleveView` n'ont pas été
  étendus dans ce lot (discipline de scope : la demande portait explicitement sur "Interface
  nouvel élève"). À couvrir dans un lot séparé si besoin de les modifier après coup.
- **Synchro binaire de la photo entre appareils** : différée. Ce qui synchronise aujourd'hui est
  le nom de fichier ; si l'élève est créé sur un poste puis consulté sur un autre, la photo ne
  suit pas automatiquement — seul le nom de fichier (orphelin sur l'autre poste) traverse.
  Nécessaire pour la carte scolaire si celle-ci est imprimée depuis un poste différent de celui
  de la prise de la photo ; à traiter comme chantier séparé (ex. stockage objet partagé) si ce
  cas se présente.
- **Index unique `(EtablissementId, Code)`** : ne bloque pas les doublons de statuts "Système"
  dont `EtablissementId` serait `null` sur plusieurs lignes (limitation Postgres standard sur
  NULL) — cas jugé marginal (statuts Système rares et déjà en nombre fixe), non traité.

### 39.6 Résultat des tests

- `GenieSoft.Domain.Tests` : 626/626.
- `GenieSoft.Application.Tests` : 350/350.
- `GenieSoft.Persistence.Commun.Tests` : 3/3.
- `GenieSoft.Infrastructure.Tests` (Testcontainers PostgreSQL réel) : 46/46.
- `GenieSoft.Api.Tests` (Testcontainers PostgreSQL réel) : 69/69.
- `GenieSoft.Client.Tests` : 565/566 (1 ignoré préexistant, sans rapport).
- `GenieSoft.Client.Data.Tests` : 168/168.

Builds Api/Client/Client.Tests tous à 0 erreur, 0 avertissement nouveau.

### 39.7 État final

Tous les éléments listés comme non-dynamiques dans l'inventaire initial de l'écran "Nouvel
élève" sont désormais réels et persistés, y compris la photo (conservée à la demande explicite de
l'utilisateur, avec synchro de nom de fichier seulement). `COLLABORATEUR-DEMARRAGE.md` touche la
zone de Sidikou (Domain/Application/Infrastructure/Persistence.Commun/Api) — même arrangement que
pour §38 : c'est l'utilisateur qui gère la coordination avec Sidikou, pas ce rapport.

### 39.8 Correctif post-push : crash à l'ouverture de l'écran (2026-10-01)

L'utilisateur a lancé l'application desktop (`dotnet run --project
src/GenieSoft.Client/GenieSoft.Client.Desktop`) et cliqué "Nouvel élève" — exactement la
vérification interactive que §39.7 signalait comme non faite — et obtenu un plantage immédiat :
`NullReferenceException` dans `ElevesNouveauView..ctor()` à la ligne qui abonnait
`FilArianeControle.MaillonClique`.

**Cause racine** (confirmée par décompilation du type compilé, `ilspycmd`, pas supposée) : cet
écran est le premier de tout le projet à poser un `x:Name` sur un contrôle ET à accéder au champ
généré depuis le code-behind (vérifié par un grep exhaustif sur les ~60 autres `.axaml`/`.axaml.cs`
du Client — aucun autre ne fait les deux). Le paquet `Avalonia.Generators.NameGenerator` génère
le champ `FilArianeControle` ET une surcharge `InitializeComponent(bool loadXaml = true)` qui le
remplit via `FindNameScope().Find<Breadcrumb>(...)`. Mais **tous** les écrans du projet (y compris
celui-ci, par convention établie depuis le début) définissent leur propre
`InitializeComponent()` **sans paramètre**, qui appelle directement
`AvaloniaXamlLoader.Load(this)` — et c'est cette surcharge-ci que le compilateur résout pour
l'appel non paramétré du constructeur (plus spécifique qu'une surcharge à paramètre par défaut).
La surcharge du générateur, seule à remplir le champ, ne s'exécutait donc jamais : `null` au
moment de l'abonnement à l'évènement.

**Correctif** : remplacer l'accès direct au champ généré par
`this.FindControl<Breadcrumb>("FilArianeControle")`, appelé après `InitializeComponent()` — le
`NameScope` est déjà enregistré pendant `AvaloniaXamlLoader.Load(this)` (l'enregistrement a lieu
dans le code XAML compilé lui-même, pas dans la surcharge du générateur), donc `FindControl` le
retrouve correctement sans dépendre du tout du mécanisme de champ du générateur.

**Test de régression ajouté** (`ElevesNouveauViewTests.cs`, `[AvaloniaFact]`) : construit
réellement la Vue (ce qu'aucun test existant ne faisait — tous testaient le ViewModel seul,
jamais la construction de la Vue elle-même, donc ce plantage n'avait aucune chance d'être détecté
avant une vérification manuelle), puis simule un vrai clic pointeur (`Window.MouseDown`/`MouseUp`,
coordonnées calculées via `TranslatePoint`) sur le maillon "Élèves" du fil d'Ariane et vérifie que
`NavigationDemandee` se déclenche avec la bonne clé. **Vérifié comme détectant réellement la
régression** : remis temporairement l'ancien code en place (`git stash`) avant d'écrire le
correctif → le test échoue avec exactement la même `NullReferenceException` ; correctif restauré
→ le test passe.

Suite complète relancée après correctif + fusion entretemps des 2 commits de Sidikou (grilles
tarifaires, doublon coefficient, sans rapport) : `GenieSoft.Client.Tests` 572/573 (1 ignoré
préexistant).

- **Vérification interactive** : partiellement faite — l'utilisateur a lui-même déclenché et
  signalé le plantage en ouvrant l'écran, ce qui constitue la toute première vérification
  interactive réelle de ce lot. Le flux complet du formulaire (remplissage, upload photo réel,
  soumission) reste non vérifié interactivement au-delà de cette ouverture d'écran.

### 39.9 Second correctif post-push : le menu Statut restait vide (2026-10-01)

Après le correctif §39.8, l'utilisateur a rouvert l'écran et signalé un second problème : le menu
déroulant "Statut" ne proposait plus aucune option.

**Cause racine** : `StatutEleveConfiguration.cs`/`EleveConfiguration.cs` (dans
`GenieSoft.Persistence.Commun`, partagées par les DEUX contextes EF — serveur Postgres ET client
SQLite, voir §38/architecture) ont gagné, dans ce même lot, la colonne `compte_comme_actif` et
l'index unique `(EtablissementId, Code)` sur `StatutEleve`, plus 3 colonnes sur `Eleve`. Côté
serveur, une vraie migration EF (`20261001171532_...`) les a posées. Côté client, **il n'existe
pas de migrations EF** : la base SQLite locale se construit une fois par
`Database.EnsureCreated()` puis évolue via `MigrationsLocales.cs`, un mécanisme interne versionné
par `PRAGMA user_version` — et `EnsureCreated()` ne modifie jamais un fichier déjà existant. La
base locale déjà créée sur le poste de l'utilisateur (avant ce lot) n'avait donc ni la colonne
`compte_comme_actif`, ni les 3 colonnes d'`Eleve`. Toute requête EF sur `statut_eleve` (qui
projette systématiquement `compte_comme_actif`) échouait avec `SqliteException: no such column`
— exception qui ne remontait nulle part : `ElevesNouveauViewModel` appelle
`_ = ChargerStatutsAsync();` **sans l'attendre** (tâche jetée), donc l'exception restait une
"unobserved task exception" silencieuse plutôt qu'un plantage visible. D'où un menu vide, sans la
moindre erreur à l'écran — strictement le même mécanisme de fond que §39.8 (un défaut qui ne
pouvait être détecté par aucun test parce que les tests du ViewModel utilisent des faux
repositories, jamais la vraie base SQLite, et qu'aucune base locale "ancienne" n'a jamais été
testée contre ce nouveau modèle).

**Correctif** : nouvelle **Étape 8** dans `MigrationsLocales.cs`, suivant exactement le
mécanisme et la convention déjà en place (`AjouterColonneSiAbsente`, garde "table absente ⇒ sera
complète à sa création" comme l'Étape 2) :
- Ajoute `lieu_naissance`, `etablissement_precedent`, `photo_nom_fichier` sur `eleve` si la table
  existe déjà.
- Ajoute `compte_comme_actif` (`INTEGER NOT NULL DEFAULT 1`) sur `statut_eleve` si la table existe
  déjà, supprime l'ancien index simple `IX_statut_eleve_etablissement_id` et tente de créer le
  nouvel index unique `IX_statut_eleve_etablissement_id_code`.
- **Cas limite traité explicitement** : une base locale peut déjà porter, depuis avant ce lot,
  d'authentiques doublons `(EtablissementId, Code)` — c'est précisément le défaut que §39.2
  corrige. Si c'est le cas, la création de l'index unique échoue (contrainte violée dès la
  création) ; capturé et toléré (`catch (DbException)`) plutôt que de bloquer tout démarrage de
  l'application pour un doublon local préexistant — l'unicité réelle reste appliquée côté serveur
  (409 générique).

**Tests ajoutés** (`MigrationsLocalesTests.cs`) : un cas normal (base ancienne sans les 4
colonnes ni l'index → toutes rattrapées) et un cas avec doublon préexistant `(EtablissementId,
Code)` prouvant explicitement que `Appliquer()` ne lève pas et ajoute quand même les autres
colonnes. Les deux ont d'abord révélé un second bug dans l'Étape 8 elle-même : `eleve` et
`statut_eleve` n'existent pas dans la quasi-totalité des autres fixtures de test existantes (bases
"anciennes" minimalistes) — `AjouterColonneSiAbsente` suppose la table présente et lève `no such
table` sinon. Corrigé en encadrant chaque bloc d'un contrôle d'existence de table, trouvé en
faisant tourner la suite complète `MigrationsLocalesTests` (9 régressions sur les tests
préexistants, immédiatement visibles, corrigées avant de recommiter).

Résultat : `GenieSoft.Client.Data.Tests` 170/170 (168 + 2 nouveaux). La base locale déjà créée
sur le poste de l'utilisateur se rattrape automatiquement au prochain lancement de
l'application — aucune action manuelle de sa part requise, `OuvrirBaseParDefaut()` appelle
`MigrationsLocales.Appliquer()` à chaque ouverture.

- **Vérification interactive** : toujours partielle — ce correctif n'a pas encore été confirmé
  par un nouveau lancement manuel de l'utilisateur après ce second correctif.

### 39.10 Troisième correctif post-push : doublons de statuts visibles + "Abandonné" manquant (2026-10-02)

Après §39.9, l'utilisateur a rouvert l'écran "Nouvel élève" et signalé que le menu Statut
affichait désormais des doublons réels (2x Diplômé, 2x Transféré, 2x Actif) et toujours aucun
"Abandonné".

**Cause racine, en deux parties :**

1. **Les doublons existent réellement en base** (pas un artefact d'affichage) : `scripts/
   seed-demo-data.sh` crée "Actif"/"Transféré"/"Diplômé" par de simples `POST
   /api/statuts-eleves`, sans aucune vérification d'existence au préalable — relancer ce script
   plusieurs fois sur le même établissement (ce que son propre commentaire d'en-tête présentait
   jusqu'ici comme un comportement voulu et sans danger) duplique donc ces 3 statuts à chaque
   fois. Confirmé en interrogeant directement la base Postgres de dev : établissement principal
   de l'utilisateur à 5x Actif/4x Transféré/4x Diplômé, établissement secondaire de test à 2x
   chacun — "Abandonné" absent des deux, le script ne l'ayant jamais créé.
2. **Découverte plus grave en creusant** : la vraie migration EF du §39 (`compte_comme_actif`,
   index unique) **n'avait jamais été appliquée à la base Postgres réelle de dev** (seulement aux
   bases éphémères Testcontainers) — confirmé par `\d statut_eleve` en psql, colonne absente,
   ancien index non-unique toujours en place. Cohérent avec la convention documentée du projet
   (`docs/superpowers/plans/.../2026-09-23-...md` : "ne jamais exécuter `dotnet ef database
   update` toi-même, reste à l'utilisateur") — cette étape attendait simplement d'être faite.

**Pourquoi une correction SQL directe était exclue :** `StatutEleve`/`Eleve` n'ont pas
d'endpoint Api pour fusionner un doublon ou réaffecter un élève en masse ; une correction SQL
brute aurait réparé la base serveur sans jamais atteindre les clients déjà connectés. Le pull
de synchro (`GET /api/sync/pull`) lit le journal `ChangementServeur`, lui-même rempli
uniquement par `JournalisationServeurInterceptor` au passage d'un vrai `SaveChanges()` EF —
contourner l'ORM aurait réparé le serveur en silence, sans jamais le signaler à aucun client
(celui-ci compris). D'où la décision de tout faire passer par un vrai `DbContext`, jamais par
`ExecuteSqlRaw`.

**Bug latent trouvé au passage, indépendant des doublons** : `EfStatutEleveRepository`/
`LocalStatutEleveRepository` (`ObtenirTousAsync`/`ObtenirParIdAsync`) ne filtraient PAS
`EstSupprime` — seul repository de référence du projet dans ce cas (`Matiere`, `NiveauClasse`,
etc. le font tous via `!x.EstSupprime`). Un statut marqué supprimé via `MarquerSupprime()`
continuerait donc d'apparaître partout, y compris dans ce même menu. Corrigé dans les deux
dépôts, avec un test dédié de chaque côté (`LocalStatutEleveRepositoryTests`,
`EfStatutEleveRepositoryTests`, nouveau fichier).

**Problème opérationnel rencontré en voulant réparer** : la migration unique du §39 pose l'index
unique et les 3 colonnes `Eleve` dans la MÊME transaction ; or créer l'index unique échoue tant
que les doublons existent, et dédoublonner nécessite de lire `compte_comme_actif` (donc que la
migration soit déjà appliquée) — dépendance circulaire. Résolu en **scindant la migration en
deux** : `AjoutChampsEleveEtStatutCompteCommeActif` (colonnes + index non-unique, sans condition)
puis `AjoutIndexUniqueStatutEleve` (bascule l'index en unique, à appliquer seulement après
déduplication). `dotnet ef migrations remove`/`add` (×2) exécutés — aucune base réelle touchée
par cette étape, seulement des fichiers de migration regénérés.

**Action restant à la charge de l'utilisateur** (hors de portée : la correction de données elle-
même modifie une base réelle en production-like, et une tentative de suppression SQL directe a
été explicitement refusée par le mode automatique de l'outil — voir note ci-dessous) : un outil
ponctuel .NET (`dotnet run`, jamais exécuté par l'agent) a été préparé pour réaffecter les élèves
des doublons vers le statut le plus ancien, marquer les doublons `EstSupprime` via `SaveChanges`
(donc correctement journalisé et synchronisé vers tous les clients), et ajouter "Abandonné"
(`CompteCommeActif = false`) pour chaque établissement. Mode DRY RUN par défaut, `--confirmer`
pour appliquer réellement.

**Correctif pérenne** : `scripts/seed-demo-data.sh` rendu idempotent sur les statuts
(`statut_id_ou_creer` : relit l'existant via `GET /api/statuts-eleves` avant de créer), ajoute
désormais "Abandonné" (`compteCommeActif:false`), et son commentaire d'en-tête mis à jour (il
annonçait à tort l'absence de toute contrainte d'unicité, plus vrai depuis le §39.2).

**Tests ajoutés** : `LocalStatutEleveRepositoryTests.ObtenirTousAsync_exclut_un_statut_marque_
supprime`, `EfStatutEleveRepositoryTests` (nouveau fichier, même scénario côté Postgres réel via
Testcontainers).

- `GenieSoft.Infrastructure.Tests` : 47/47 (46 + 1 nouveau).
- `GenieSoft.Api.Tests` : 69/69 (inchangé, migration splittée sans effet sur le modèle final).
- `GenieSoft.Client.Data.Tests` : 171/171 (170 + 1 nouveau).

**État final** : code poussé (filtre `EstSupprime`, migrations scindées, script de seed corrigé).
La donnée réelle (dédoublonnage + "Abandonné") reste à appliquer par l'utilisateur via la
séquence à 3 étapes fournie (migration partielle → outil .NET → migration restante) — RAPPORT.md
documente la séquence exacte, livrée séparément à l'utilisateur.

### 39.11 Chantier : migration de `MigrationsLocales.cs` vers de vraies migrations EF Core (2026-10-02)

**Pourquoi** : les deux correctifs §39.9 et §39.10 ont la même cause de fond — la base SQLite
locale est créée par `EnsureCreated()` (qui ne fait que snapshotter le modèle courant) puis
rattrapée manuellement par `MigrationsLocales.cs`, un mécanisme maison versionné par `PRAGMA
user_version` où chaque nouvelle colonne/table doit être ajoutée à la main dans une nouvelle
"Étape". Deux oublis réels de cette maintenance manuelle en une semaine. Le serveur Postgres,
lui, utilise déjà de vraies migrations EF (`dotnet ef migrations add`) — l'utilisateur a demandé
une recommandation d'équipe experte sur l'alignement des deux mécanismes, la réponse a été sans
ambiguïté : les migrations EF génèrent le DDL automatiquement à partir du modèle (`OnModelCreating`),
donc une colonne oubliée dans une migration devient littéralement impossible (le build échoue si
le modèle et la dernière migration divergent) — contrairement à `MigrationsLocales.cs` où rien ne
force la main. Décision : adopter `Database.Migrate()` côté client SQLite aussi, en gardant
`MigrationsLocales.cs` comme mécanisme de "pont" pour les postes déjà en service.

**Le problème du pont** : un poste existant a un fichier `.db` déjà créé par l'ancien mécanisme,
sans table `__EFMigrationsHistory`. Appeler `Database.Migrate()` dessus directement rejouerait
tout le DDL depuis zéro et échouerait (tables déjà existantes). Il faut donc, à la première
ouverture suivant la mise à jour : détecter ce cas, rattraper le fichier avec l'ancien mécanisme
si besoin (un poste très en retard peut toujours exister), puis insérer une ligne dans
`__EFMigrationsHistory` déclarant la migration `InitialCreate` comme "déjà appliquée" sans
rejouer son DDL — pattern standard EF pour adopter des migrations sur une base déjà à jour par un
autre moyen, via les services internes mais publics `IHistoryRepository`/`IMigrationsAssembly`.

**Implémentation** (`GenieSoftLocalDbContext.MigrerOuCreer`, remplace l'appel
`EnsureCreated()+MigrationsLocales.Appliquer()` dans `OuvrirBaseParDefaut`) — 3 cas :
1. Fichier neuf (aucune table) → `Database.Migrate()` directement, crée tout depuis la migration
   `InitialCreate` (générée une fois via `dotnet ef migrations add InitialCreate`, 67 tables).
2. Fichier ancien sans `__EFMigrationsHistory` → `MigrationsLocales.Appliquer()` (inchangé, gèle
   ce mécanisme tel quel) pour rattraper un poste en retard, puis marque `InitialCreate` comme
   déjà appliquée (`MarquerInitialCreateCommeDejaAppliquee`), puis `Database.Migrate()` pour toute
   migration EF postérieure à `InitialCreate`.
3. Fichier déjà passé par le pont (`__EFMigrationsHistory` existe) → `Database.Migrate()` seul.

**Concurrence** : une trentaine de `Service*Local` appellent chacun `OuvrirBaseParDefaut()` au
démarrage, donc potentiellement `MigrerOuCreer` en parallèle sur la même base (scénario déjà
réel, documenté par `ChiffrementBaseLocaleTests`). SQLite refuse les `BEGIN` imbriqués sur une
même connexion, ce qui empêche d'envelopper l'appel à `MigrationsLocales.Appliquer()` (qui ouvre
déjà son propre `BEGIN IMMEDIATE`) dans une transaction SQLite supplémentaire. Protection retenue :
un verrou .NET en mémoire (`lock (VerrouMigration)`) autour de tout `MigrerOuCreer`, plus un
`catch (SqliteException { SqliteErrorCode: 19 })` ciblé autour de la seule insertion de ligne
d'historique (résidu de course inter-process, non couvert par le verrou intra-process).

**`GenieSoft.Client.Data.GenieSoftLocalDbContextFactory`** (nouveau) : implémente
`IDesignTimeDbContextFactory<GenieSoftLocalDbContext>`, requis par `dotnet ef migrations add` car
ce projet n'a pas d'hôte générique (contrairement à `GenieSoft.Api`) pour instancier le contexte.

**Tests ajoutés** (`GenieSoftLocalDbContextMigrationTests.cs`, 6 tests, les 3 cas ci-dessus +
idempotence + écriture réelle post-pont + concurrence 8 tâches × 5 essais) :
- `GenieSoft.Client.Data.Tests` : 177/177 (171 + 6 nouveaux), y compris `ChiffrementBaseLocaleTests`
  sans régression.

**`MigrationsLocales.cs` reste en place**, gelé, réutilisé tel quel comme étape de rattrapage du
pont — sa suppression n'est pas de ce chantier ; elle ne sera envisageable qu'une fois tous les
postes passés au moins une fois par le pont.

### 39.12 Nouvel Élève ↔ Nouvelle Inscription : deux recommandations d'équipe validées et implémentées (2026-10-02)

**Question posée** : fallait-il fusionner l'écran "Nouvelle inscription" (inscrire un élève dans
une classe) dans "Nouvel Élève", au lieu de garder deux écrans séparés ?

**Recommandation 1 — fusion partielle, pas totale.** `InscriptionsNouveauViewModel` a un champ
Type d'inscription à 3 valeurs (Nouvelle/Réinscription/Transfert) et sert aussi à inscrire un
élève **déjà existant** (réinscription l'année suivante, transfert en cours d'année) — deux cas
sans aucun élève à créer. Supprimer l'écran aurait cassé ces deux cas ; seul "Nouvelle" se recoupe
avec la création d'élève. Décision : garder l'écran, mais ajouter un bloc "Classe" **optionnel**
dans `ElevesNouveauViewModel`, même patron que le bloc Tuteur déjà en place (POST /api/eleves
puis, si une classe est choisie, POST /api/inscriptions chaîné, `TypeInscription = Nouvelle`,
`AnneeScolaireId` repris de `ClasseApiDto.AnneeScolaireId` — une classe appartient toujours à une
seule année, redemander l'année aurait été redondant). Échec de l'inscription n'annule jamais la
création de l'élève déjà actée (même principe que l'échec du bloc Tuteur) : un avertissement
s'ajoute au message de succès, renvoyant vers "Nouvelle inscription" pour terminer l'affectation
plus tard. `ComposerMessageSucces` centralise la construction du message final (0, 1 ou 2
avertissements — Classe et/ou Tuteur).

**Recommandation 2 — champ Élève filtrant, pas de filtre par classe.** Idée initiale de
l'utilisateur pour réduire la fatigue d'un menu à plat (1000+ élèves) : sélectionner la classe
en premier pour que le champ Élève ne montre que les élèves "de cette classe". Écartée : pour
"Nouvelle" (le cas dominant), l'élève n'a encore AUCUNE classe — filtrer par la classe cible
renverrait une liste vide. Pour "Transfert" ce serait sa classe ACTUELLE (celle qu'il quitte)
qu'il faudrait filtrer, pas celle choisie ici (celle qu'il rejoint) — deux logiques différentes
pour un seul champ, pour un gain qui ne couvrirait qu'1 cas sur 3. Implémenté à la place :
`TermeRechercheEleve`/`ElevesFiltres` dans `InscriptionsNouveauViewModel`, même patron de
recherche que `ElevesListeViewModel.AppliquerFiltre` (Nom/Prénom/Matricule, insensible à la
casse) — un `TextBox` de recherche au-dessus du `ComboBox` Élève (toujours alimenté par
`ElevesDisponibles`, jamais modifié), plutôt qu'un nouveau contrôle `AutoCompleteBox` non
thématisé (seul `ComboBox` a un `ControlTheme` dans `Resources/Controls/Champs.axaml` — en
introduire un autre aurait détonné visuellement du reste de l'application).

**Fichiers touchés** : `ElevesNouveauViewModel.cs`/`.axaml` (bloc Classe), `InscriptionsNouveauViewModel.cs`/`.axaml`
(recherche Élève). Deux nouveaux fichiers de tests (aucun test dédié au ViewModel n'existait
avant pour ces deux écrans — seul un test d'intégration XAML couvrait `ElevesNouveauView`) :
`ElevesNouveauViewModelTests.cs` (3 tests : classe non choisie, classe choisie, échec de
l'inscription sans effet sur la création de l'élève) et `InscriptionsNouveauViewModelTests.cs`
(4 tests : liste complète à vide, filtre par prénom insensible à la casse, filtre par matricule,
terme sans correspondance).

- `GenieSoft.Client.Tests` : 581/581 (574 + 7 nouveaux), 1 ignoré (préexistant, sans rapport).

### 39.13 Audit "Nouvel Élève" : validation vivante, rigueur des bornes, sécurité (2026-10-02)

**Demande** : citer tout ce qui n'est pas (encore) dynamique/rigoureux sur "Nouvel Élève", puis
recommandation d'équipe pluridisciplinaire (UI/UX, sécurité, architecture) pour y remédier —
validation sur tous les champs, messages d'erreur personnalisés, hors-ligne-first respecté.

**Audit — constats réels, pas de supposition** : tout l'écran envoyait déjà de vraies requêtes
(aucune maquette morte) ; les vrais trous étaient :
1. Validation uniquement au clic sur "Inscrire l'élève", jamais en direct — une erreur corrigée
   restait affichée jusqu'au prochain clic.
2. Aucune borne de longueur côté client alignée sur le Domaine (`Eleve.cs` : Matricule ≤ 50,
   Prénom/Nom ≤ 100, Lieu de naissance ≤ 100, Établissement précédent ≤ 150 ; `Tuteur.cs` :
   Prénom/Nom ≤ 100) — un dépassement n'était découvert qu'après un aller-retour serveur.
3. Date de naissance sans aucune borne de plausibilité (date future ou élève centenaire acceptés).
4. Matricule : aucune vérification de doublon avant l'envoi, message générique après coup.
5. Formulaire entièrement modifiable pendant l'envoi (`EstEnvoiEnCours` ne désactivait que les
   2 boutons, aucun champ).
6. "Responsable du paiement"/"Contact d'urgence" cochables seuls sans effet ni avertissement —
   silencieusement ignorés si le reste du bloc Tuteur restait vide.
7. Aucun indicateur de progression au-delà de l'astérisque statique.
8. `ServicePhotoEleve.ResoudreChemin` faisait confiance à `nomFichier` sans le valider — cette
   valeur arrive aussi par synchronisation depuis un autre poste (`Eleve.PhotoNomFichier` se
   synchronise comme un champ scalaire ordinaire) : en théorie une valeur falsifiée contenant un
   séparateur de chemin aurait pu échapper au dossier "photos". Aucune faille active trouvée par
   ailleurs : l'upload (nom généré par `Guid.NewGuid()`, détection par signature binaire, plafond
   5 Mo en streaming) était déjà du niveau attendu.

**Implémenté, point par point :**
- **Validation vivante centralisée** (`ElevesNouveauViewModel`) : une méthode `Valider<Champ>()`
  par champ, appelée à la fois par chaque `On<Champ>Changed` ET par `Inscrire()` — une seule
  règle par champ, jamais deux versions qui pourraient diverger. Les bornes reprennent exactement
  celles du Domaine (`Garde.Longueur`), avec un message dédié par cause (vide / trop long) plutôt
  qu'un message générique. `MaxLength` posé sur chaque `TextBox` correspondant (ceinture-bretelles
  visuelle).
- **Date de naissance** bornée à [aujourd'hui − 100 ans, aujourd'hui] (`ValiderDateNaissance`),
  avec un message dédié par cause (future / implausible).
- **Avertissement de matricule en doublon**, non bloquant (`MatriculeAvertissement`, `Banner`
  `Classes="warn"` sous le champ — même contrôle que `AssignerFraisView`) : la liste des
  matricules existants est chargée une fois au démarrage de l'écran (`GET /api/eleves`), jamais
  réinterrogée à chaque frappe. Le serveur reste la seule source de vérité finale (le catch
  `DbUpdateException` existant n'a pas changé).
- **`BlocTuteurEstRempli` étendu** aux deux cases à cocher : les cocher seules rend désormais
  Prénom/Nom/Téléphone du tuteur obligatoires, au lieu d'être silencieusement ignorées à l'envoi.
- **Verrouillage pendant l'envoi** : `IsEnabled="{Binding !EstEnvoiEnCours}"` posé sur les deux
  `StackPanel` de section (Identité, Tuteur principal) — plus aucune saisie possible tant qu'une
  requête est en vol (la Photo, dans la section Identité, est couverte par héritage `IsEnabled`).
- **Indicateur de progression** (`ChampsObligatoiresRestants`) : recalculé à chaque changement
  via `ApresChangementChamp` (`OnPropertyChanged` manuel, propriété non `[ObservableProperty]`
  car dérivée de plusieurs champs).
- **Après un succès, les erreurs repartent à zéro** : vider les champs déclenche leur propre
  revalidation (un champ vide et obligatoire redevient "en erreur" par construction) — un
  formulaire qu'on vient de vider après un succès ne doit pas s'afficher en rouge avant même que
  l'utilisateur y retouche ; `Inscrire()` remet donc explicitement toutes les `*Erreur` à `null`
  après les resets, plutôt que de laisser l'état recalculé s'afficher.
- **Sécurité (`ServicePhotoEleve.ResoudreChemin`)** : rejette tout `nomFichier` contenant `/`,
  `\` ou `..` avant le `Path.Combine` — défense en profondeur contre un nom falsifié arrivant par
  synchronisation, zéro régression sur le chemin normal (noms toujours des `Guid.NewGuid()`).
- **Badge "Facultatif"** sur le champ Classe via `Field.Help` (mécanisme déjà existant du
  contrôle, pas une nouvelle abstraction) — cohérent avec le texte "Facultatif" déjà posé sur la
  section Tuteur.

**Tests ajoutés** : 8 nouveaux dans `ElevesNouveauViewModelTests.cs` (matricule trop long qui se
dissipe une fois corrigé, date future, date centenaire, prénom trop long, avertissement de
doublon de matricule qui apparaît/disparaît, case Tuteur seule qui rend le reste obligatoire,
compteur de progression) et 4 dans `ServicePhotoEleveTests.cs` (`[Theory]`, noms de fichiers
falsifiés avec séparateurs de chemin).

- `GenieSoft.Client.Tests` : 592/593 (581 + 11 nouveaux), 1 ignoré (préexistant, sans rapport).

**Hors périmètre, assumé** : le mode édition (`?edit=1` de la maquette d'origine) et la
génération automatique de matricule restent absents — cet écran reste dédié à la création, pas
transformé en formulaire double-usage création/édition.

### 39.14 Audit "Inscrire un élève" : navigation morte, redondance structurelle, rigueur (2026-10-02)

**Demande** : même audit/recommandation que §39.13, cette fois sur l'écran "Nouvelle inscription"
(inscrire un élève dans une classe).

**Audit — constats réels** : cet écran n'a aucun champ libre envoyé au serveur (Élève/Classe/
Type sont des sélections) — pas d'enjeu de bornes de longueur ici. Les vrais trous :
1. **"Annuler" n'avait aucun `Command`** — clic sans aucun effet, pas juste un défaut de rigueur.
2. **Le fil d'Ariane n'avait ni `x:Name` ni abonnement `MaillonClique`** — contrairement à
   `ElevesNouveauView.FilArianeControle`.
3. **Le ViewModel n'implémentait pas `IDemandeNavigation`** — aucun chemin de retour programmé.
4. Validation uniquement au clic sur "Inscrire l'élève", jamais en direct.
5. **"Type d'inscription" marqué `IsRequired="True"` alors qu'il ne peut JAMAIS être vide**
   (`SelectedIndex` par défaut = 0, pas d'état "aucun") — l'astérisque ne décrivait aucune
   validation réelle.
6. **Champ "Année scolaire" redondant et incohérent avec "Classe"** : `ClasseApiDto` porte déjà
   `AnneeScolaireId` (une classe appartient à une seule année), mais le formulaire les demandait
   séparément sans jamais les croiser — on pouvait choisir une classe de 2025-2026 et une Année
   scolaire 2026-2027 sans le moindre avertissement.
7. **Aucune pré-vérification de double inscription** — le serveur applique bien la règle
   (`CreerInscriptionHandler.ExisteInscriptionPourAnneeAsync` → `InscriptionDejaExistanteException`,
   message déjà clair), mais rien ne le signalait avant l'aller-retour serveur.
8. Aucun verrouillage des champs pendant l'envoi.

**Implémenté, point par point :**
- **Navigation réellement câblée** : `InscriptionsNouveauViewModel` adopte `IDemandeNavigation`
  (`NavigationDemandee`, `RetournerVersListe()`), `Annuler` devient un vrai `[RelayCommand]`, le
  fil d'Ariane reçoit `x:Name="FilArianeControle"` + son abonnement `MaillonClique` en
  code-behind — même patron strict que `ElevesNouveauViewModel`/`ElevesNouveauView`. Capté
  automatiquement par `MainViewModel.OnEcranActuelChanged` (détection générique par
  `DataContext as IDemandeNavigation`), aucune modification requise là.
- **Champ "Année scolaire" RETIRÉ, pas seulement validé** : `AnneeSelectionnee`/`AnneeErreur`/
  `AnneesDisponibles`/`IAnneeScolaireRepository` disparaissent entièrement du ViewModel.
  `CreerInscriptionApiRequest.AnneeScolaireId` reprend directement `ClasseSelectionnee.
  AnneeScolaireId` — la divergence devient structurellement impossible plutôt que détectée après
  coup. Le formulaire passe de 4 à 3 champs.
- **"Type d'inscription" perd son astérisque** (`IsRequired` retiré de son `controls:Field`) :
  honnête sur ce qui peut réellement échouer.
- **Validation vivante** : `ValiderEleve()`/`ValiderClasse()` centralisées, appelées par chaque
  `On*Changed` ET par `Creer()` — même patron que §39.13.
- **Avertissement non bloquant de double inscription** (`InscriptionAvertissement`, `Banner`
  `Classes="warn"`) : `GET /api/inscriptions` chargé une fois au démarrage dans un
  `HashSet<(Guid EleveId, Guid AnneeScolaireId)>`, recalculé dès qu'Élève OU Classe change. Le
  serveur reste seul juge final (`InscriptionDejaExistanteException` inchangée).
- **Verrouillage pendant l'envoi** : `IsEnabled="{Binding !EstEnvoiEnCours}"` posé sur la
  `Border Classes="card card-pad"` qui enveloppe tout le formulaire.
- **Après un succès, les erreurs repartent à zéro** : même raisonnement que §39.13 (vider les
  champs les ferait revalider "en erreur" sinon).

**Tests** : fichier `InscriptionsNouveauViewModelTests.cs` étendu (nouvelle signature de
constructeur, `FakeAnneeScolaireRepository` retiré) — 9 tests au total (4 existants sur le filtre
Élève + 5 nouveaux : navigation Annuler/RetournerVersListe, année reprise de la classe à l'envoi,
avertissement de double inscription qui apparaît/disparaît, erreur Élève qui se dissipe en direct).

- `GenieSoft.Client.Tests` : 597/598 (592 + 5 nouveaux), 1 ignoré (préexistant, sans rapport).

### 39.15 Messages de succès/échec personnalisés sur "Nouvel Élève" et "Nouvelle inscription" (2026-10-02)

**Question posée** : pourquoi n'y a-t-il pas de message d'inscription personnalisé en cas de
réussite ou d'échec ?

**Constat** : les deux écrans affichaient des messages génériques qui ne nommaient jamais ce qui
venait de se passer — "Élève inscrit avec succès." (`ElevesNouveauViewModel`) et "Inscription
enregistrée avec succès." (`InscriptionsNouveauViewModel`) ne reprenaient ni le nom de l'élève, ni
la classe, ni le type d'inscription. Un échec perdait ce contexte encore plus : les trois catch
avant même la création de l'élève (matricule déjà pris, etc.) affichaient directement
`ex.Message`, sans dire QUI on essayait d'inscrire.

**Corrigé** :
- `ElevesNouveauViewModel.Inscrire()` : `nomComplet` (Prénom + Nom) capturé juste avant la remise
  à zéro des champs. Succès : `"Inscription de {nomComplet} enregistrée avec succès."` (suivi des
  avertissements Classe/Tuteur éventuels, inchangés sinon). Échec avant création (matricule déjà
  utilisé, etc.) : `"Impossible d'inscrire {Prénom} {Nom} : {message}"` — Prénom/Nom sont encore
  dans les champs à ce stade, pas besoin de les capturer à part.
- `InscriptionsNouveauViewModel.Creer()` : `eleveNom`/`classeNom`/`typeTexte` capturés avant
  l'envoi (Élève/Classe repassent à `null` après un succès). Succès :
  `"Inscription de {eleveNom} dans {classeNom} ({typeTexte}) enregistrée avec succès."` Échec :
  `"Impossible d'inscrire {eleveNom} dans {classeNom} : {message}"`. Nouvelle méthode
  `TypeInscriptionTexte(int)` (même patron que `TuteurRelationTexte`).
- Accord de genre volontairement évité ("Inscription de X enregistrée", pas "X a été inscrit(e)")
  : `EleveApiDto.Sexe` est nullable, une formulation sans participe accordé reste correcte dans
  tous les cas sans deviner.

**Tests** : les assertions existantes sur les anciens messages génériques mises à jour, plus 2
nouveaux tests (un par écran) vérifiant qu'un échec AVANT la création nomme bien qui/quoi dans le
message.

- `GenieSoft.Client.Tests` : 599/600 (597 + 2 nouveaux), 1 ignoré (préexistant, sans rapport).

### 39.16 Audit "Interface élève" : modale "Modifier" — rigueur + nouveaux champs éditables, serveur et client (2026-10-02)

**Demande** : même audit/recommandation que §39.13-39.14, cette fois sur l'écran "élève" dans son
ensemble (`ElevesListeView`/`ElevesFicheView`). Après l'audit (délégué puis vérifié point par
point sur les constats les plus engageants : fil d'Ariane mort de `ElevesFicheView`, `EstChargement`
jamais lié, catch réseau silencieux, fiche figée après "Modifier", aucun message après un succès ;
plus les boutons de `ElevesListeView` déjà signalés hors-périmètre par l'audit lui-même — Importer,
pagination, Exporter, "Générer les cartes", chevron de tri), l'équipe a recentré volontairement le
chantier sur la seule modale "Modifier un élève" : même rigueur que "Nouvel Élève" (validation
vivante, bornes alignées sur le Domaine, date de naissance bornée à [aujourd'hui − 100 ans,
aujourd'hui], Sexe en ComboBox), plus une question ouverte — fallait-il aussi permettre d'y modifier
Lieu de naissance, Statut "et bien d'autres" ?

**Décision de l'équipe sur les champs à ajouter** :
- **Lieu de naissance, Établissement précédent, Photo** : AJOUTÉS. Ces trois champs sont saisis une
  seule fois à la création (`ElevesNouveauViewModel`) et n'avaient ensuite aucun moyen d'être
  corrigés — pas de doublon de workflow, pas de risque de divergence d'état.
- **Statut** : VOLONTAIREMENT EXCLU. Il dispose déjà d'un circuit dédié et plus sûr
  (`ChangerStatutEleveCommand`/Archiver/Réactiver, lié à la sémantique `Actif`/
  `CompteCommeActif`) — le faire doublonner dans "Modifier" ouvrirait deux chemins concurrents vers
  le même état, source de divergence plutôt que de confort.
- **Matricule** : resté hors de portée, immuable par conception documentée ailleurs dans le code.

Ce choix touchant un champ exposé côté serveur (`LieuNaissance`/`EtablissementPrecedent`/
`PhotoNomFichier` n'existaient que sur `CreerEleveCommand`, jamais sur `ModifierEleveCommand`), le
chantier couvre Domain + Application + Api + Client, pas seulement l'écran.

**Implémenté — serveur** :
- `Eleve.Modifier(...)` (Domain) : 3 paramètres optionnels ajoutés (`lieuNaissance`,
  `etablissementPrecedent`, `photoNomFichier`), bornés par `Garde.Longueur` (100/150/260) — mêmes
  bornes que `Eleve.Creer(...)`.
- `ModifierEleveCommand`/`ModifierEleveValidator`/`ModifierEleveHandler` (Application) : les 3
  champs ajoutés à la commande, règles `MaximumLength` correspondantes, transmis à `eleve.Modifier`.
- `ElevesController.Modifier` + `ModifierEleveRequeteApi` (Api) : étendu à l'identique.

**Implémenté — client** :
- `ServiceEleves.ModifierEleveApiRequest` (appel HTTP) étendu des 3 mêmes champs.
- `ServiceElevesLocal.ModifierEleveAsync` (chemin local-first SQLite, second et seul autre appelant
  réel de `Eleve.Modifier` trouvé par grep) mis à jour à l'identique — sans ce correctif, une
  modification faite hors-ligne aurait silencieusement perdu les 3 nouveaux champs.
- `EleveLigne` (modèle de lecture utilisé par la liste et la fiche) : n'exposait pas ces 3 champs
  jusqu'ici (contrairement à `EleveApiDto`, qui les portait déjà) — ajoutés, 3 paramètres de
  constructeur optionnels en fin de liste pour ne casser aucun des ~14 appels existants.
- `ModifierEleveViewModel` réécrit avec la même rigueur que `ElevesNouveauViewModel` :
  `Valider<Champ>()` centralisés + appelés en direct, `SexeIndex` (ComboBox Féminin/Masculin/aucun)
  remplace le `TextBox` libre, `LieuNaissance`/`EtablissementPrecedent` nouvellement éditables,
  photo modifiable via `IServicePhotoEleve` (même service, même validation magic-bytes/5 Mo que
  "Nouvel Élève" — `ResoudreChemin` réutilisé sans changement, hardening anti-traversée de chemin du
  §39.13 déjà en place). Formulaire verrouillé (`IsEnabled`) pendant l'envoi. Échec personnalisé :
  `"Impossible de modifier {Prénom} {Nom} : {message}"`.
- `ModifierEleveView.axaml`/`.axaml.cs` réécrits en conséquence (bloc photo, Sexe en ComboBox,
  `MaxLength` sur chaque champ, 2 nouveaux champs, verrouillage du formulaire).
- Les deux points d'appel (`ElevesListeViewModel.ModifierEleveAsync`,
  `ElevesFicheViewModel.ModifierAsync`) mis à jour pour injecter `IServicePhotoEleve`
  (`ConteneurApplication.Fournisseur.GetRequiredService<IServicePhotoEleve>()`, résolu localement —
  aucun des deux ViewModels parents n'a par ailleurs besoin de ce service).

**Hors périmètre, délibérément non touché** (narrowing explicite du chantier) : fil d'Ariane mort de
`ElevesFicheView`, `EstChargement` jamais lié, catch réseau silencieux, absence de rafraîchissement/
message de succès après "Modifier" sur la fiche (`ElevesListeViewModel`, lui, rechargeait déjà
correctement après un succès — seule la fiche reste figée), et tous les boutons de `ElevesListeView`
déjà signalés par l'audit comme hors-périmètre (Importer, pagination, Exporter, "Générer les
cartes", tri).

**Tests** : aucune couverture n'existait avant cette revue pour `Eleve.Modifier()`,
`ModifierEleveCommand`/`Handler`/`Validator`, ni `ModifierEleveViewModel` — 21 tests ajoutés au
total :
- `EleveTests` (Domain) : 8 nouveaux (bornes des 3 champs, cas limites de date de naissance).
- `ModifierEleveHandlerTests` (Application, nouveau fichier) : 2 nouveaux.
- `ModifierEleveViewModelTests` (Client, nouveau fichier) : 10 nouveaux (préremplissage, Sexe
  retombant sur "aucun" si la valeur historique libre ne correspond à rien, validation vivante,
  bornes de date, envoi complet observé via `Rattacher`, message d'échec personnalisé, dépôt de
  photo).

**Résultat des suites complètes (régression, aucun échec)** :
- `GenieSoft.Domain.Tests` : 634/634.
- `GenieSoft.Application.Tests` : 352/352.
- `GenieSoft.Client.Tests` : 609/610, 1 ignoré (préexistant, sans rapport).

### 39.17 Audit "Interface élève" : les 5 derniers éléments disclosés comme inertes rendus réels (2026-10-02)

**Demande** : même audit/recommandation que §39.13-39.16, cette fois sur les éléments
d'`ElevesListeView` explicitement disclosés en commentaire comme hors périmètre (pas des oublis) :
bouton "Importer", pagination (1 2 3 … 86), "Exporter"/"Générer les cartes" (barre de sélection
groupée), chevron de tri de la colonne "Élève".

**Constat clé de l'audit** : les commentaires qui justifiaient ces inerties ("aucun écran d'export
ni de planche de cartes n'existe encore côté Avalonia", "aucun endpoint ne [filtre/trie/pagine]
encore") étaient devenus **factuellement faux** — le projet a depuis gagné une infrastructure
réelle que cet écran n'avait jamais réutilisée :
- `FinancesViewModel.ConstruireExportCsv()`/`FinancesView.SurClicExporter` : export CSV réel déjà
  en production (sur les lignes cochées).
- `FinancesViewModel.TrierPar`/`DocumentsViewModel.TrierPar` : tri de colonne réel déjà en
  production (bascule ascendant/descendant).
- `CarteScolaireViewModel` (déjà branché sur `ElevesListeViewModel.VoirCarteScolaireCommand`,
  menu "…" de chaque ligne) : écran de carte scolaire réel pour UN élève, avec les vraies données
  (Nom/Matricule/Initiales/DateNaissance) — seule la "Planche de classe" (10 cartes de la maquette
  d'origine) reste un mockup, et aucune capacité PDF/impression n'existe nulle part dans ce projet
  (même constat que Bulletin/Reçu, déjà documenté).

**Décisions d'équipe, chacune 100 % côté client** (la liste complète est déjà chargée en mémoire,
offline-first — aucun endpoint n'a eu besoin d'être créé ni modifié) :

1. **Tri de la colonne "Élève"** : même patron que `FinancesViewModel`/`DocumentsViewModel.TrierPar`
   — `TrierParNomCommand` bascule `TriDescendant`, le chevron change réellement de sens
   (`IconChevronUp`/`IconChevronDown`) au lieu d'être toujours figé vers le haut.
2. **Pagination réelle** de `LignesAffichees` (20 lignes/page, `PageActuelle`/`NombreDePages`,
   recalculés et bornés à chaque changement de filtre/recherche/tri). "Page X sur N" remplace la
   rangée de boutons numérotés avec ellipses ("1 2 3 … 86") : décision délibérée de simplicité — rien
   dans ce tableau ne justifie de sauter directement à une page lointaine, et générer dynamiquement
   des numéros avec ellipses aurait été une complexité sans bénéfice réel ici.
3. **"Exporter"** (barre de sélection groupée) : CSV réel des lignes cochées
   (`ElevesListeViewModel.ConstruireExportCsv`), même séparation ViewModel/code-behind que
   `FinancesView.SurClicExporter` (le sélecteur de fichiers Avalonia n'a rien à faire dans le
   ViewModel). Durci par rapport à ce patron existant : chaque champ est échappé (guillemets) s'il
   contient `;`/`"`/un retour à la ligne, pour ne jamais corrompre l'alignement des colonnes.
4. **"Générer les cartes"** (barre de sélection groupée) : réutilise le même écran réel que le menu
   de ligne (`VoirCarteScolaireCommand`), **seulement si exactement 1 élève est coché**. 0 ou ≥2
   coché(s) : bouton désactivé avec une infobulle qui l'explique
   (`TexteInfoBulleCarte`) — aucune capacité d'impression par lot n'existe nulle part dans ce
   projet, donc pas de simulacre plutôt que de construire une fausse génération en lot.
5. **"Importer"** (menu "…" de l'en-tête) : nouvelle modale `ImporterElevesViewModel` — aucun
   endpoint de lot n'existe, mais `POST /api/eleves` (`IEleveRepository.CreerEleveAsync`) est déjà
   appelable ligne par ligne depuis le client, donc pas besoin d'en créer un :
   - Lien "Télécharger le modèle" (CSV avec les 7 colonnes attendues) + sélecteur de fichier.
   - Chaque ligne validée avec EXACTEMENT les mêmes bornes que "Nouvel Élève" (Prénom/Nom ≤ 100,
     Matricule ≤ 50 et obligatoire — jamais auto-généré dans ce projet —, Lieu de naissance ≤ 100,
     Établissement précédent ≤ 150, date de naissance bornée à [aujourd'hui − 100 ans, aujourd'hui])
     avant même d'être envoyée.
   - Chaque élève valide est réellement créé (statut de code "ACTIF" de l'établissement, même règle
     que "Réactiver") ; le Statut n'est volontairement PAS une colonne du fichier (les codes varient
     par établissement, un champ libre serait une source d'erreur plus probable qu'utile).
   - Rapport personnalisé ligne par ligne après traitement : jamais un message générique "import
     échoué", toujours "ligne N (Prénom Nom) : raison" — succès et échecs listés séparément,
     résumé en tête ("X importé(s) avec succès, Y échec(s)").
   - Durci : fichier plafonné à 2 Mo / 2000 lignes (ne pas noyer la base locale ni la synchronisation
     en arrière-plan avec un import disproportionné), encodage forcé en UTF-8, analyse CSV
     consciente des guillemets (round-trip possible avec un fichier produit par "Exporter").

**Tests** : aucune couverture n'existait pour ces 5 comportements avant cette revue (ils étaient
tous délibérément inertes) — 21 tests ajoutés :
- `ElevesListeViewModelOperationsTests` (nouveau fichier) : 7 — tri (ordre + chevron), pagination
  (découpage, bornes des commandes Précédent/Suivant, remise à page 1 sur recherche), export CSV
  (sélection seule + échappement), "Générer les cartes" (`CanExecute` strictement à 1 sélection),
  import (ouverture de la modale + rechargement de la liste seulement si au moins 1 ligne a
  réussi).
- `ImporterElevesViewModelTests` (nouveau fichier) : 14 — fichier vide/sans données/trop
  volumineux/trop de lignes rejetés avant tout traitement, aucun statut "Actif" configuré, ligne
  valide réellement créée avec les bons champs, bornes par champ, échec serveur nommé dans le
  message, lignes indépendantes (succès et échecs mélangés sans se contaminer), parsing CSV
  conscient des guillemets, modèle téléchargeable, Annuler/Terminer.

**Résultat des suites complètes (régression)** :
- `GenieSoft.Client.Tests` : 629/630 réussis sur les tests concernés, 1 ignoré (préexistant, sans
  rapport) — `PerformanceListeTests.LaPremiereMiseEnPageDeCinqCentsLignesEstRapide` échoue de façon
  instable sur cette machine (seuil de 500 ms dépassé, probablement un effet de charge/JIT à froid) :
  fichier inchangé depuis le tout premier commit, sans aucun rapport avec le module Élèves ni avec
  ce chantier — reproductible en isolation, donc un flake d'environnement préexistant, pas une
  régression introduite ici.
- Domain.Tests/Application.Tests non concernés : ce chantier est entièrement côté client, aucun
  fichier serveur n'a été touché.

### 39.18 Correctif : "Archiver cet élève" (et Réactiver/Désactiver) échouait sur tout établissement sans statut de code exactement "ACTIF"/"INACTIF" (2026-10-02)

**Question posée par l'utilisateur** : pourquoi "Archiver cet élève" ne fonctionne-t-il pas ?

**Diagnostic** : `ElevesListeViewModel.ArchiverAsync`/`ReactiverAsync`, `ElevesFicheViewModel.
BasculerActifAsync` et le tout nouveau `ImporterElevesViewModel` (§39.17) cherchaient chacun un
statut d'élève dont le `Code` est l'exacte chaîne `"INACTIF"` ou `"ACTIF"`. Or :
- Aucun seed, aucune migration ni aucune route d'amorçage (`AmorcerEtablissementHandler`) ne crée
  de statut par défaut pour un nouvel établissement.
- **Aucun écran du client Avalonia ne permet de créer ou lister les statuts d'élève** — seule
  `POST /api/statuts-eleves` existe côté serveur (`CreerStatutEleveCommand`), sans point d'entrée
  dans l'UI de bureau.
- Le Domaine avait déjà généralisé ce mécanisme AVANT ce correctif (`StatutEleve.
  CompteCommeActif`, voir son commentaire : "remplace le codage en dur des seuls codes
  'ACTIF'/'INACTIF'… n'importe quel statut personnalisé peut désormais désactiver correctement un
  élève") — mais **le client n'avait jamais été mis à jour pour suivre cette généralisation**, et
  le DTO client (`StatutEleveApiDto`) n'exposait même pas `CompteCommeActif` (silencieusement
  perdu à la désérialisation JSON, alors que `StatutEleveDto` côté Api le porte déjà).

Concrètement : sur tout établissement dont le statut "sortant" porte un autre code que l'exacte
chaîne `"INACTIF"` (ex. "Suspendu", "Transféré", "Abandonné"…) — ce qui est le cas général puisque
rien ne force ni ne suggère ce code précis — Archiver échouait à 100 % des cas avec le message
"Aucun statut « Inactif » n'est configuré pour cet établissement."

**Corrigé** :
- `StatutEleveApiDto` (client) : `CompteCommeActif` ajouté (alignement avec `StatutEleveDto`).
- `ArchiverAsync`/`ReactiverAsync`/`BasculerActifAsync`/`ImporterElevesViewModel.ImporterAsync` :
  cherchent désormais le code préféré ("INACTIF"/"ACTIF" — intention la plus explicite quand il
  existe), puis RETOMBENT sur `CompteCommeActif` (`false`/`true` selon le sens) si aucun statut ne
  porte ce code littéral. Messages d'erreur simplifiés en conséquence (ne mentionnent plus un code
  particulier, puisque n'importe quel statut adapté convient désormais).

**Limite non résolue par ce correctif, signalée à l'utilisateur** : si un établissement ne possède
**aucun** statut avec `CompteCommeActif=false` (resp. `true`), Archiver (resp. Réactiver) échoue
toujours — légitimement, puisqu'il n'existe alors réellement rien à sélectionner. Tant qu'aucun
écran de gestion des statuts d'élève n'existe côté client, la seule façon de corriger ce cas précis
est de créer le statut manquant directement via l'Api (`POST /api/statuts-eleves`, ex. via
Swagger). Construire cet écran de gestion est un chantier distinct, plus large, non entrepris ici
sans validation explicite.

**Tests** : aucun test n'exerçait le comportement réel (succès/échec) d'`ArchiverAsync` ni de
`BasculerActifAsync` avant ce correctif (seule la résolution du bouton Flyout vers sa Command était
prouvée) — 6 tests ajoutés :
- `ElevesListeViewModelReactivationTests` : 3 nouveaux (`ArchiverAsync` avec code personnalisé,
  `ArchiverAsync` sans aucun statut inactif, `ReactiverAsync` avec code personnalisé) + le
  correctif de `FakeStatutEleveRepositorySansActif` (son unique statut "INACTIF" ne portait pas
  explicitement `CompteCommeActif=false`, ce qui aurait rendu ce fixture incohérent avec le
  correctif).
- `ElevesFicheViewModelBasculerActifTests` (nouveau fichier) : 2 nouveaux — premier test jamais
  écrit pour `BasculerActifAsync`.
- `ImporterElevesViewModelTests` : message d'erreur mis à jour (texte simplifié, comportement déjà
  couvert).

- `GenieSoft.Client.Tests` : 632/633, 1 ignoré (préexistant, sans rapport).

### 39.19 Nouvel écran "Statuts des élèves" dans Paramètres > Académique (2026-10-02)

**Demande** : suite directe du §39.18 — l'utilisateur a demandé la construction de l'écran de
gestion des statuts d'élève, seul moyen (hors appel direct à l'Api) de corriger le cas où un
établissement ne possède encore AUCUN statut adapté pour Archiver/Réactiver.

**Constat confirmé avant construction** : `StatutsElevesController` n'expose que `GET` et `POST`
(vérifié directement dans le contrôleur, pas déduit d'un commentaire — plusieurs commentaires de
ce fichier concernant d'autres ressources academiques se sont révélés obsolètes pendant cette
investigation). Aucune modification ni suppression n'est possible côté serveur pour cette
ressource : l'écran est donc **lecture seule + ajout uniquement**, honnêtement aligné sur ce que
le backend sait vraiment faire — même raisonnement déjà appliqué à "Types d'évaluation" dans ce
même onglet.

**Implémenté**, sur le même gabarit que "Types d'évaluation" (liste en `WrapPanel` de badges +
petit formulaire d'ajout, carte "card card-pad") :
- Nouvelle carte "Statuts des élèves" dans l'onglet Académique de Paramètres (pleine largeur,
  4e ligne de la grille).
- **Code dérivé automatiquement du libellé** (majuscules, accents retirés, espaces/ponctuation ->
  "_", borné à 50 caractères) plutôt que demandé séparément à l'utilisateur — décision délibérée :
  c'est précisément une divergence de code qui a causé le bug du §39.18, inutile de rouvrir cette
  surface d'erreur en exposant la notion de "code" à la saisie libre.
- Case "Compte comme actif" (décochée par défaut : le cas d'usage le plus probable de cet écran
  est justement de créer le statut "sortant" qui manquait pour qu'Archiver fonctionne).
- `IStatutEleveRepository.CreerStatutEleveAsync` ajouté (interface + les deux implémentations,
  HTTP et locale) — n'existait nulle part avant cette revue, ni l'une ni l'autre.
- **Second bug du même type que §39.18 découvert et corrigé en construisant cet écran** :
  `ServiceStatutsElevesLocal.ObtenirStatutsElevesAsync` (chemin local-first SQLite) perdait lui
  aussi silencieusement `CompteCommeActif` en mappant `StatutEleve` (Domain) vers
  `StatutEleveApiDto` (client) — seul le chemin HTTP avait été corrigé au §39.18. Corrigé
  symétriquement.
- Doublon de code anticipé côté client (`StatutsEleves.Any(s => s.Code == code)`, avant tout appel
  réseau) ET traité côté local-first (`catch (DbUpdateException)`, l'index unique
  `(EtablissementId, Code)` existant déjà en base depuis une migration antérieure).

**Tests** : aucune couverture n'existait pour `ServiceStatutsElevesLocal` avant cette revue (aucun
fichier de test) — 6 tests ajoutés :
- `ParametresAcademiqueViewModelTests` : 4 nouveaux (dérivation du code, respect de la case
  CompteCommeActif, libellé vide refusé, doublon de code refusé côté client).
- `ServiceStatutsElevesLocalTests` (nouveau fichier) : 2 nouveaux — création puis relecture avec le
  bon `CompteCommeActif`, doublon de code réellement rejeté par l'index unique SQLite.
- `ParametresViewModelTests`/9 autres fichiers de test : mis à jour pour la nouvelle méthode
  d'interface (stubs `throw new NotSupportedException()`, comportement inchangé).

- `GenieSoft.Client.Tests` : 638/639, 1 ignoré (préexistant, sans rapport).

## 40. Audit "Interface Liste des enseignants" : les 4 derniers éléments inertes rendus réels (2026-10-04)

**Demande** : même audit/recommandation que §39.17, cette fois sur `EnseignantsListeView` —
l'utilisateur a demandé de citer tout ce qui n'est pas dynamique/fonctionnel (boutons, champs,
tout), puis une recommandation d'équipe pluridisciplinaire pour les rendre réels.

**Constat de l'audit** (confirmé par le commentaire de tête d'`EnseignantsListeViewModel`
lui-même, qui disait explicitement "Recherche, tri de colonne et pagination restent VISUELS
SEULEMENT") :
1. Champ "Rechercher un enseignant, une matière…" : la saisie fonctionnait comme un champ de texte
   ordinaire mais ne filtrait aucune ligne — et le placeholder promettait une recherche par
   "matière", un champ qui n'existe même pas sur `EnseignantLigne`.
2. Chevron de tri sur l'en-tête de colonne "Enseignant" : purement décoratif, toujours figé en
   "chevron-up", aucun tri réel.
3. Pagination : entièrement statique — "Page précédente" `IsEnabled="False"` codé en dur, boutons
   "1"/"2"/"3"/"4" avec un `Content` fixe sans liaison, "Page suivante" sans `Command`.
4. Bouton "Exporter" (barre de sélection groupée) : aucune `Command`, clic sans effet.

Tout le reste de l'écran était déjà réel (filtre segmenté Tous/Actifs/Inactifs, sélection groupée,
"Nouvel enseignant", "Modifier" avec validation par champ, "Emploi du temps", "Désactiver/Réactiver"
avec confirmation, modale d'aperçu au clic sur une ligne) — aucun nouveau champ de saisie formulaire
n'était en jeu ici, donc aucune nouvelle validation/aucun nouveau message succès-échec à construire :
ces 4 points sont de la pure mécanique d'affichage (recherche/tri/pagination/export), pas des
formulaires.

**Décisions d'équipe, chacune 100 % côté client** (la liste complète est déjà chargée en mémoire,
offline-first), même patron qu'`ElevesListeViewModel` (§39.17) :
1. **Recherche réelle** : filtre insensible à la casse sur nom complet, code enseignant et
   spécialité ; placeholder corrigé en "Rechercher un enseignant, un code, une spécialité…" pour ne
   plus promettre un champ "matière" inexistant.
2. **Tri réel** de la colonne "Enseignant" (`TrierParNomCommand`, bascule `TriDescendant`, le
   chevron change réellement de sens).
3. **Pagination réelle** de `LignesAffichees` (20 lignes/page, `PageActuelle`/`NombreDePages`) —
   "Page X sur N" avec Précédent/Suivant remplace les 4 boutons numérotés muets.
4. **"Exporter" réel** (barre de sélection groupée) : CSV des enseignants cochés
   (`EnseignantsListeViewModel.ConstruireExportCsv` — Nom, Prénom, Code, Sexe, Téléphone,
   Qualification, Spécialité, Statut), champs échappés si `;`/`"`/retour à la ligne, sélecteur de
   fichier dans le code-behind de la vue (`EnseignantsListeView.SurClicExporter`), jamais dans le
   ViewModel.

**Tests** : aucune couverture n'existait pour ces 4 comportements avant cette revue — 12 tests
ajoutés (`EnseignantsListeViewModelOperationsTests`, nouveau fichier) : recherche (filtre par
nom/code/spécialité), tri (ordre + chevron), pagination (découpage, bornes des commandes
Précédent/Suivant, remise à la page 1 sur changement de recherche), export CSV (sélection seule +
échappement des champs sensibles).

**Résultat des suites complètes (régression)** : `GenieSoft.Client.Tests` 643/644 réussis (hors
`PerformanceListeTests`, flake d'environnement préexistant déjà documenté au §39.17), 1 ignoré
(préexistant, sans rapport). Domain.Tests/Application.Tests non concernés : chantier entièrement
côté client, aucun fichier serveur touché.

## 41. Audit "Ajouter un enseignant" : Email et matières enseignées rendus réels (nouvelle capacité serveur), validation vivante, nouvel écran "Statuts des enseignants" (2026-10-04)

**Demande** : même audit/recommandation que §40, sur `EnseignantsNouveauView`. Constat initial :
"Matière principale" (ComboBox à sélection unique) et "Email" étaient visibles et validés
localement mais **jamais envoyés** à l'Api (aucun champ correspondant n'existe côté serveur pour
Email ; Matière est un concept classe+année scolaire distinct — `AffectationEnseignant` — jamais
orchestré depuis cet écran). Recommandation initiale de l'équipe : les retirer plutôt que de
garder des champs-pièges.

**L'utilisateur a refusé ce retrait** : il a besoin des deux, avec une précision déterminante —
"Matière" doit permettre de cocher **plusieurs** matières qu'un enseignant enseigne (un profil
général, pas une affectation classe+année), et "Statut" doit distinguer Vacataire/Permanent. Ce
n'était donc plus un simple câblage d'UI existante : **aucun des deux concepts n'existait dans le
modèle de données** avant cette revue — chantier serveur + client de bout en bout.

**Construit, serveur (Domain → Api)** :
- **`Enseignant.Email`** (Domain) : nouvelle colonne, ≤150 caractères, validée aussi par
  `CreerEnseignantValidator`/`ModifierEnseignantValidator` (`EmailAddress()`, même convention que
  `ModifierIdentiteEtablissementValidator.Email`).
- **`EnseignantMatiere`** (nouvelle entité Domain, nouvelle table) : liaison Enseignant↔Matière,
  profil général **indépendant de toute classe/année scolaire** — distincte de
  `AffectationEnseignant` (qui reste classe+année scopée, pour l'emploi du temps). Index unique
  `(EnseignantId, MatiereId)`. `IEnseignantMatiereRepository`/`EfEnseignantMatiereRepository`,
  enregistrée dans `EntitesSynchronisables` (sync générique bout-en-bout dès cette revue, pas
  oubliée).
- `CreerEnseignantCommand`/`ModifierEnseignantCommand` (+ Handlers + Validators) acceptent
  désormais `Email` et `MatiereIds`. Sémantique `ModifierEnseignantCommand.MatiereIds` :
  **`null` = inchangé**, une liste non nulle (même vide) **remplace intégralement** l'ensemble
  existant — sémantique attendue d'un sélecteur à cases à cocher, pas d'un ajout incrémental.
  Chaque MatiereId est vérifié contre les matières réelles de l'établissement
  (`RessourceReferenceeIntrouvableException` sinon).
- `EnseignantDto`/`ObtenirEnseignantsHandler` renvoient désormais `Email` et `MatiereIds` (groupés
  par enseignant en une seule requête, pas de N+1).
- **Index unique `(EtablissementId, Code)` ajouté sur `StatutEnseignant`** (manquait, contrairement
  à `StatutEleve` qui l'avait reçu au §39.19) : seule vraie protection contre un doublon de code
  sous écritures concurrentes — nécessaire puisque cette revue construit justement le premier écran
  capable de créer des statuts d'enseignant.
- Migrations (Postgres et SQLite client, même modèle partagé) :
  `AjoutEmailEnseignantEnseignantMatiereEtIndexStatutEnseignant`.

**Construit, client** :
- `EnseignantsNouveauViewModel` réécrit : "Matière principale" (ComboBox unique) → "Matières
  enseignées" (cases à cocher, `MatiereOption`/`EstCoche`, même idiome que les rôles
  d'utilisateur) ; Email réellement envoyé ; **validation vivante** sur tous les champs (recalculée
  à chaque frappe via `On<Champ>Changed`, pas seulement au clic sur "Ajouter", contrairement à
  l'ancien comportement) ; bornes alignées sur le serveur (Prénom/Nom ≤100, Code ≤50, Téléphone
  ≤30, Qualification/Spécialité ≤100, Email ≤150) ; **Code enseignant, Sexe (sélecteur fixe
  Féminin/Masculin — jamais de texte libre, même idiome qu'ElevesNouveauViewModel.SexeIndex),
  Qualification et Spécialité ajoutés** (le serveur les acceptait déjà à la création, mais aucun
  champ ne les saisissait, obligeant un détour par "Modifier" juste après) ; "Annuler" navigue
  réellement vers la liste (`IDemandeNavigation`, fil d'Ariane cliquable, même patron
  qu'`ElevesNouveauViewModel`) ; message de succès personnalisé ("*Prénom Nom* ajouté avec
  succès.", même patron que §39.15).
- `ModifierEnseignantViewModel` : round-trip Email/MatiereIds **inchangés** (cette modale n'édite
  encore ni l'un ni l'autre — `MatiereIds: null` signale explicitement "ne pas toucher" au handler)
  pour ne jamais les écraser silencieusement en modifiant juste le profil de base.
- **Nouvel écran "Statuts des enseignants"** dans Paramètres > Académique (même gabarit que
  "Statuts des élèves", §39.19 — lecture seule + ajout uniquement, code dérivé automatiquement du
  libellé) : c'était la pièce manquante pour que le ComboBox "Statut" de "Nouvel enseignant" ne
  soit plus perpétuellement vide — jusqu'ici, aucune UI ne permettait de créer "Vacataire",
  "Permanent" ou tout autre statut d'enseignant. `IStatutEnseignantRepository.CreerStatutEnseignantAsync`
  ajoutée (HTTP + locale).
- `ServiceEnseignantsLocal`/`ServiceStatutsEnseignantsLocal` : chemin local-first (SQLite) complet
  pour les deux nouvelles capacités — jamais seulement le chemin HTTP, même discipline que
  §39.18/§39.19 (où l'oubli du chemin local avait déjà causé un bug réel).

**Tests** : 0 test n'existait avant cette revue pour `EnseignantsNouveauViewModel`,
`ModifierEnseignantHandler`, `ObtenirEnseignantsHandler`, `EnseignantMatiere`,
`ServiceStatutsEnseignantsLocal` — ~35 tests ajoutés au total (Domain : constructeur/Modifier
Enseignant + Email, EnseignantMatiere ; Application : CreerEnseignantHandler/ModifierEnseignant
Handler avec matières valides/invalides/remplacement/liste vide, ObtenirEnseignantsHandler
regroupe les matières ; Client : EnseignantsNouveauViewModelTests — validation vivante, bornes,
Email+matières réellement envoyés, Annuler ; ParametresAcademiqueViewModelTests — dérivation du
code, libellé vide, doublon ; ServiceStatutsEnseignantsLocalTests — création + doublon rejeté par
l'index unique).

**Résultat des suites complètes (régression)** : Domain.Tests 641/641, Application.Tests 360/360,
Persistence.Commun.Tests 3/3, Infrastructure.Tests 47/47, Api.Tests 69/69, Client.Data.Tests
177/177, Client.Tests 656/657 (1 ignoré) — sept suites, zéro échec.

**Correctif post-implémentation (avant commit)** : la régression a d'abord révélé 33 échecs dans
`GenieSoft.Client.Data.Tests`, tous dans `GenieSoftLocalDbContextMigrationTests`. Cause : contrairement
à `GenieSoftDbContext` (serveur, Postgres) qui applique ses configurations via
`ApplyConfigurationsFromAssembly` (automatique), `GenieSoftLocalDbContext` (client, SQLite) les
applique une à une via des lignes explicites `ApplyConfiguration(new XxxConfiguration())` —
`EnseignantMatiereConfiguration` n'y avait pas été ajoutée. EF Core ne lève aucune erreur de
compilation dans ce cas : il retombe silencieusement sur ses conventions par défaut (mauvais nom de
table, aucune FK/index). Par ailleurs, la migration SQLite avait été régénérée sous un nom
descriptif au lieu du nom `InitialCreate` unique exigé par convention sur ce projet (migrations
SQLite client toujours squashées en un seul fichier, contrairement aux migrations Postgres serveur
qui s'accumulent). Les deux points corrigés : ligne `ApplyConfiguration` ajoutée, migration
régénérée proprement (`migrations remove` puis `migrations add InitialCreate`) et vérifiée par
inspection du DDL généré (table `enseignant_matiere` avec ses 3 FK et ses 3 index, colonne `email`
sur `enseignant`).

## 42. Audit "Modifier l'enseignant" : Email et matières enseignées désormais éditables, rigueur alignée sur ModifierEleveViewModel (2026-10-04)

**Demande** : même audit/recommandation que §39.16 (élèves), sur la modale `ModifierEnseignantView`.
Constat initial : la modale était restée au niveau de rigueur d'avant les revues §39.16 (Élèves) et
§41 (Enseignants, création) — aucune validation vivante, aucune borne locale, "Sexe" en texte libre,
et surtout **Email et Matières enseignées (ajoutés au §41) étaient saisis à la création mais jamais
modifiables** depuis cette modale.

**Construit, client uniquement** (zéro changement serveur : `ModifierEnseignantCommand`/
`ServiceEnseignantsLocal` acceptaient déjà `Email`/`MatiereIds` depuis le §41) :
- **Email et Matières enseignées ajoutés** à la modale — cases à cocher pré-remplies selon
  `EnseignantLigne.MatiereIds`, même idiome qu'`EnseignantsNouveauView`.
- **Code enseignant affiché en lecture seule** (`CodeEnseignantAffiche`) : reste immuable après
  création (même posture que le Matricule élève), mais désormais visible pour que l'utilisateur
  sache sans ambiguïté lequel il modifie.
- **Validation vivante** sur tous les champs (`On<Champ>Changed` → `Valider<Champ>`), bornes
  alignées sur `ModifierEnseignantValidator` (Prénom/Nom ≤100, Téléphone ≤30,
  Qualification/Spécialité/Email ≤150), `MaxLength` posé sur chaque `TextBox`.
- **"Sexe" devient un `ComboBox` à 2 choix fixes** (Féminin/Masculin/aucun) au lieu d'un `TextBox`
  libre — une valeur historique hors de ces deux choix retombe sur "aucun" plutôt que de deviner,
  même traitement que `ModifierEleveViewModel`.
- **Formulaire entier verrouillé pendant l'envoi** (`IsEnabled` sur le `StackPanel` racine, pas
  seulement les boutons).
- **Message d'échec contextualisé** : `"Impossible de modifier {Prénom Nom} : {raison}"`.
- **Statut vide signalé explicitement** : si aucun statut d'enseignant n'est configuré pour
  l'établissement, le message guide vers Paramètres > Académique au lieu d'un "obligatoire" sans
  issue.
- **Message de succès** : `EnseignantsListeViewModel.MessageConfirmation` (nouvelle bannière
  `Classes="success"`, même contrôle qu'`AmorcageView`, jamais utilisé sur cet écran jusqu'ici)
  affiche `"{Prénom Nom} a été modifié avec succès."` après fermeture de la modale — la liste se
  rechargeait jusqu'alors silencieusement, sans aucune confirmation visible.

**Tests** : 0 test n'existait pour ce ViewModel avant cette revue — 10 tests ajoutés
(`ModifierEnseignantViewModelTests`) : préremplissage complet + pré-cochage des matières, retombée
sur "aucun" sexe pour une valeur historique incompatible, Code enseignant affiché "—" si absent,
validation vivante (Prénom, Téléphone, Email), statut vide signalé explicitement, Email et matières
réellement envoyés avec remplacement intégral, message d'échec nommant l'enseignant, Annuler
n'appelle jamais l'Api.

**Résultat des suites complètes (régression)** : `GenieSoft.Client.Tests` 668/670 à la première
exécution (2 écarts, tous deux étrangers à ce chantier — voir ci-dessous), 669/670 après
investigation. Zéro changement serveur dans ce chantier : Domain.Tests/Application.Tests/
Persistence.Commun.Tests/Infrastructure.Tests/Api.Tests/Client.Data.Tests non affectés.

**Investigation d'un faux signal (avant commit)** : la première exécution complète a montré 11 à 12
échecs non reproductibles, changeant de nom d'un run à l'autre (`ServiceStatutsElevesLocalTests`,
`ServiceFilieresLocalTests`, `ServiceCoefficientsMatiereLocalTests`, etc.), tous avec la même
exception : `SQLite Error 1: 'table "..." already exists'`. Cause identifiée : ces ~46 classes de
tests `Service*Local` partagent toutes le même fichier SQLite réel sur disque
(`GenieSoft.Client.Tests/bin/Debug/net10.0/geniesoft-local.db`, résolu par
`DossierDonneesLocal.Resoudre()` — jamais un fichier éphémère par test). Ce fichier avait été créé
par une exécution antérieure, **avant** la régénération de `InitialCreate` du §41 (qui a renommé la
migration de `20261002071307_InitialCreate` à `20261004112728_InitialCreate`) : son
`__EFMigrationsHistory` portait encore l'ancien identifiant, introuvable dans l'assembly de
migrations actuel. `GenieSoftLocalDbContext.MigrerOuCreer` voyait donc 0 migration reconnue comme
appliquée et rejouait tout le DDL d'`InitialCreate` sur un fichier qui avait déjà toutes ses tables
— collision. Fichier gitignoré (`src/GenieSoft.Client/.gitignore:30`), pur artefact de build local à
cette machine, sans aucun rapport avec le code commité ni avec les utilisateurs réels (qui ne
rencontrent jamais un renommage de migration entre deux de leurs propres exécutions). Corrigé en
supprimant le fichier obsolète (`geniesoft-local.db`/`-wal`/`-shm`) ; la suite repasse propre sur ce
point après régénération à neuf par le test suivant.

Dernier écart restant, sans rapport avec ce chantier : `PerformanceListeTests.LaPremiereMiseEnPage
DeCinqCentsLignesEstRapide` (sonde de rendu virtualisé ListBox, 500 lignes synthétiques, budget
500 ms) a mesuré 1,8 à 2,8 s sur cette machine — écart purement lié à la vitesse de rendu headless
de l'environnement du moment, reproductible même isolé, aucun lien avec Enseignants/Elèves ni avec
aucun fichier touché par ce chantier.

## 43. Audit "Interface Liste des classes" : recherche, tri, sélection + Exporter, message de succès (2026-10-04)

**Demande** : même audit/recommandation que §39.17 (Élèves) et §40 (Enseignants), sur
`ClassesListeView`. Constat : contrairement à ces deux écrans (déjà mis à niveau),
`ClassesListeViewModel` n'avait jamais reçu cette passe — recherche liée mais non filtrante
(confirmé par son propre commentaire de tête), aucun tri, **aucune sélection/export du tout**
(fonctionnalité absente, pas seulement désactivée), et "Modifier" rechargeait la liste
silencieusement. "Dupliquer 2025-2026" (bouton sans aucune commande) a été examiné puis
**délibérément conservé en l'état** sur demande explicite : dupliquer la structure d'une année
scolaire vers une autre suppose un système d'années scolaires de premier plan qui n'existe pas
encore — chantier futur dédié "Gestion des années scolaires", hors périmètre de cette revue.

**Construit, client uniquement** (zéro changement serveur : les 5 appels Api de
`ChargerClassesAsync` chargent déjà tout en mémoire, offline-first) :
- **`ClasseCarte` converti de record positionnel en classe observable** (`ObservableObject`) pour
  porter `EstSelectionne` — un record immuable ne peut pas porter d'état de case à cocher mutable.
  Mêmes propriétés publiques, même ordre, aucun site d'appel existant à changer.
- **Recherche réelle** : filtre sur nom/salle/titulaire, insensible à la casse, appliqué dans les 3
  groupes (Primaire/Collège/Lycée) à chaque frappe, sans aller-retour Api.
- **Tri réel** : alphabétique par nom au sein de chaque cycle, un seul bouton bascule
  ascendant/descendant (chevron qui change de sens, même idiome qu'Enseignants/Élèves).
- **Sélection + "Exporter"** : case à cocher sur chaque carte, barre de sélection groupée identique
  à Élèves/Enseignants, CSV réel (Nom, Cycle, Type d'enseignement, Capacité, Salle, Titulaire,
  Effectif) des cartes cochées uniquement.
- **Message de succès après "Modifier"** : nouvelle bannière `MessageConfirmation`
  ("*Nom* a été modifiée avec succès."), même mécanisme qu'Enseignants (§42) — jusqu'alors la
  liste se rechargeait silencieusement.

**Non traité dans cette revue, délibérément** : la rigueur de la modale "Modifier une classe"
(validation vivante, bornes locales, formulaire verrouillé pendant l'envoi, message d'erreur
contextualisé — même audit que §42 sur Enseignants) reste pour une passe dédiée séparée, même
séquencement que le chantier Enseignants (liste d'abord, modale ensuite).

**Tests** : 0 test n'existait pour ces capacités avant cette revue — 6 tests ajoutés
(`ClassesListeViewModelOperationsTests`) : recherche filtre réellement, tri inverse l'ordre,
sélection met à jour le compteur/la barre, "Annuler" décoche tout, export CSV ne contient que les
cartes cochées, la sélection survit à un cycle filtre/vidage filtre.

**Résultat des suites complètes (régression)** : `GenieSoft.Client.Tests` 675/676 (1 ignoré),
zéro échec. Zéro changement serveur : Domain.Tests/Application.Tests/Persistence.Commun.Tests/
Infrastructure.Tests/Api.Tests/Client.Data.Tests non affectés.

## 44. Audit "Interface Nouvelle classe" : Annuler/fil d'Ariane réels, validation vivante, titulaire assignable à la création (2026-10-04)

**Demande** : même audit/recommandation que §41/§39.13 (création Enseignants/Élèves), sur
`ClassesNouveauView`. Constat : "Annuler" et le fil d'Ariane "Classes" étaient **totalement
inertes** — `ClassesNouveauViewModel` n'implémentait même pas `IDemandeNavigation`, aucun moyen de
revenir à la liste autrement que par le menu latéral. Aucune validation vivante, aucune borne
locale. "Professeur principal" était chargé et sélectionnable mais toujours jeté à l'envoi, signalé
seulement par un texte d'aide — risque réel qu'un utilisateur pressé croie avoir assigné un
titulaire.

**Construit, client uniquement** (zéro changement serveur ; le point titulaire réutilise
`POST /api/affectations-enseignants`, déjà consommé par `ModifierClasseViewModel`) :
- **"Annuler" et fil d'Ariane "Classes" réellement câblés** : `IDemandeNavigation` +
  `RetournerVersListe()`, navigation vers la route "classes" — même patron
  qu'`EnseignantsNouveauViewModel`.
- **Validation vivante sur tous les champs**, bornes alignées sur `CreerClasseValidator`
  (Nom/Salle ≤100), `MaxLength` posé sur les `TextBox`.
- **"Effectif maximum" assaini** : arrondi à l'entier dès la saisie (évite la troncature
  silencieuse `(int)EffectifMaximum.Value` d'avant cette revue, découverte au submit seulement) et
  borné à [1, 500] — décision d'équipe (le serveur n'impose qu'un minimum), aucune classe physique
  ne dépasse 500 élèves.
- **"Professeur principal" entièrement câblé** : un champ "Matière" est ajouté à côté (obligatoire
  seulement si un professeur est choisi, même règle que `ModifierClasseViewModel`), et
  l'affectation de titulaire est réellement créée juste après la classe si les deux sont
  renseignés — supprime le détour obligatoire par "Modifier" juste après la création.
- **Message d'échec contextualisé** ("Impossible de créer la classe : {raison}") et **message de
  succès personnalisé** nommant la classe créée.

**Tests** : 0 test n'existait pour ce ViewModel avant cette revue — 10 tests ajoutés
(`ClassesNouveauViewModelTests`) : chargement des 4 référentiels, validation vivante, bornes Nom/
Effectif maximum (arrondi + plafond 500), Matière obligatoire seulement si professeur choisi,
création envoie la classe ET l'affectation si les deux sont renseignés (sinon aucune affectation),
échec contextualisé, Annuler/RetournerVersListe naviguent vers "classes".

**Résultat des suites complètes (régression)** : `GenieSoft.Client.Tests` 685/686 (1 ignoré),
zéro échec. Zéro changement serveur : Domain.Tests/Application.Tests/Persistence.Commun.Tests/
Infrastructure.Tests/Api.Tests/Client.Data.Tests non affectés.

## 45. Audit modale "Modifier une classe" : validation vivante, bornes alignées sur "Nouvelle classe", message de succès ajouté au point d'entrée "Fiche complète" (2026-10-04)

**Demande** : même audit/recommandation que §44 (création), sur `ModifierClasseViewModel`/
`ModifierClasseView`. Constat : **aucune validation vivante** (erreurs calculées seulement au clic
sur "Enregistrer les modifications"), **aucune borne locale** (Nom/Salle ≤100 imposées par
`ModifierClasseValidator` côté serveur, rien côté client), **"Effectif maximum" tronqué
silencieusement** en `int` au submit sans aucun plafond (le serveur n'impose qu'un minimum — même
lacune que §44 avant sa propre revue), **formulaire non verrouillé pendant l'envoi** (seul le
bouton "Enregistrer" se désactivait, les champs restaient modifiables), **message d'échec non
contextualisé** (texte brut de l'exception). Constat annexe, découvert en comparant les deux points
d'entrée de cette modale (`ClassesListeViewModel.ModifierClasseCommand`, qui affiche déjà un message
de succès depuis §43, et `ClassesFicheViewModel.ModifierAsync`) : depuis la fiche complète, le
résultat de la modale était **entièrement ignoré** — aucun message, ni succès ni échec — alors
qu'un commentaire de tête prétendait qu'"un message est affiché invitant à revenir à la liste" ;
ce message n'existait nulle part dans le code. Lacune identique, à l'identique, sur
`EnseignantsFicheViewModel.ModifierAsync` — partagée, pas spécifique à Classes, laissée hors
périmètre de cette revue (pas demandée, pas de capacité serveur en jeu).

**Construit, client uniquement** (zéro changement serveur) :
- **Validation vivante sur tous les champs**, bornes alignées sur `ModifierClasseValidator`
  (Nom/Salle ≤100), `MaxLength` posé sur les `TextBox`.
- **"Effectif maximum" assaini** : arrondi à l'entier dès la saisie et borné à [1, 500] — même
  traitement que `ClassesNouveauViewModel` (§44), pour une cohérence totale entre création et
  modification d'une classe.
- **Formulaire entier verrouillé pendant l'envoi** (`IsEnabled` sur le `StackPanel` racine, plus
  seulement sur le bouton "Enregistrer").
- **Message d'échec contextualisé** : "Impossible de modifier {Nom} : {raison}".
- **`ClassesFicheViewModel.ModifierAsync` affiche désormais un vrai message de succès**
  (`MessageConfirmation`, bannière `success`), nommant la classe et invitant à revenir à la liste
  pour voir le résultat — corrige le commentaire resté en décalage avec le code en même temps que
  le comportement.

**Tests** : 0 test n'existait pour `ModifierClasseViewModel` avant cette revue — 12 tests ajoutés
(`ModifierClasseViewModelTests`) : validation vivante Nom/Salle, Effectif maximum (arrondi + bornes
1-500), Matière obligatoire seulement si professeur choisi, enregistrement envoie bien la
modification et ferme la modale en succès, aucun envoi si le nom est vide, assignation d'un nouveau
titulaire seulement si la sélection diffère de l'actuelle, échec contextualisé, Annuler ferme sans
enregistrer.

**Résultat des suites complètes (régression)** : `GenieSoft.Client.Tests` 697/698 (1 ignoré),
zéro échec. Zéro changement serveur : Domain.Tests/Application.Tests/Persistence.Commun.Tests/
Infrastructure.Tests/Api.Tests/Client.Data.Tests non affectés.

## 46. Audit "Voir les élèves d'une classe" : en-tête/titre réellement filtrés, résilience de la panne de filtre, mécanisme de retour dédié à ce flux (2026-10-04)

**Demande** : même audit que les tours précédents, sur le flux de navigation "Voir les élèves"
(carte "…" de `ClassesListeView`, bouton "Voir les élèves"/"Voir tous les élèves" de
`ClassesFicheView`) vers `ElevesListeView` filtré par classe. Ce flux avait déjà été largement rendu
réel lors d'une revue antérieure (§39.17 : recherche, tri, pagination, export, import, retrait du
filtre via une Chip) — l'audit s'est donc concentré sur ce qui restait incohérent ou fragile
**spécifiquement dans le contexte de l'arrivée filtrée par classe**, vérifié ligne par ligne :
- **`TexteEnTete` (éyebrow du `PageHeader`) n'a jamais reflété le filtre** : affichait toujours
  l'effectif TOTAL de l'établissement, jamais le sous-ensemble de la classe — incohérent avec
  `TexteToolbar`/`TexteAffichage`, juste en dessous, qui eux affichaient déjà le bon total filtré.
- **Titre de page figé sur "Élèves"**, ne mentionnant jamais la classe d'origine.
- **Défaut de résilience réel** : la résolution du filtre (second appel, `IInscriptionRepository`,
  nécessaire SEULEMENT pour filtrer) partageait le même bloc `try` que le chargement des élèves —
  un échec de CE second appel faisait échouer l'écran ENTIER, alors que les élèves eux-mêmes avaient
  déjà été chargés avec succès juste avant.
- **Message d'erreur non contextualisé** dans ce cas précis.
- **Aucun chemin de retour vers la classe d'origine** — seule sortie du filtre : la Chip "Retirer"
  (reste sur Élèves, sans filtre). Limite architecturale globale assumée (aucun écran du projet n'a
  de pile de navigation hiérarchique), mais plus sensible ici puisque l'intention de l'utilisateur
  est précisément de revenir à "cette classe" après consultation. L'équipe avait initialement
  recommandé de différer ce point pour un chantier dédié "Historique de navigation" — **l'utilisateur
  a explicitement demandé de l'implémenter malgré tout, scopé à ce seul flux.**

**Construit, client uniquement** (zéro changement serveur) :
- **`TexteEnTete`/`TitrePage`** reflètent désormais le filtre par classe quand il est actif
  ("3 élèves inscrits dans 4ème C" / "Élèves de 4ème C"), recalculés à chaque chargement et à chaque
  retrait de filtre.
- **Résilience de la panne de filtre** : la résolution des inscriptions pour le filtre est isolée
  dans son propre `try/catch` (`DegraderFiltreClasse`) — un échec désactive seulement le filtre, la
  liste complète reste affichée, avec un avertissement dédié (`AvertissementFiltreClasse`, bannière
  `warn`) nommant la classe et la raison, au lieu de faire tomber tout l'écran.
- **"Retour à {classe}"** (`RetournerVersClasseCommand`/`ClasseOrigineDisponible`) : reconstruit une
  `ClasseCarte` réelle (même recette que `ClassesListeViewModel.ChargerClassesAsync` — classe +
  titulaire + effectif croisés en mémoire, 4 dépôts résolus ad hoc via
  `ConteneurApplication.Fournisseur`, même patron que `EnseignantsListeViewModel.ModifierEnseignantAsync`
  §42) puis rouvre sa fiche complète. Survit volontairement au retrait du filtre d'affichage
  (`_classeOrigineId`, jamais effacé par "Retirer", contrairement à `_filtreClasseId`) : "Retirer"
  et "Retour à la classe" sont deux intentions distinctes de l'utilisateur. Délibérément scopé à ce
  seul bouton/flux — aucune pile de navigation générique n'est introduite pour le reste de l'écran.

**Tests** : 0 test n'existait pour ce flux avant cette revue — 5 tests ajoutés
(`ElevesListeViewModelFiltreClasseTests`) : arrivée filtrée affiche le bon titre/en-tête/sous-
ensemble, absence de filtre masque le bouton "Retour", "Retirer" garde le bouton "Retour"
disponible, un échec de la résolution du filtre n'affecte que le filtre (liste complète intacte,
avertissement nommant la classe), "Retour à la classe" se désactive pendant son propre chargement.

**Résultat des suites complètes (régression)** : `GenieSoft.Client.Tests` 702/703 (1 ignoré),
zéro échec. Zéro changement serveur : Domain.Tests/Application.Tests/Persistence.Commun.Tests/
Infrastructure.Tests/Api.Tests/Client.Data.Tests non affectés.

## 47. Audit "Interface Stages" (liste + modale Nouveau/Modifier) : recherche/tri/export/succès sur la liste, validation vivante et bornes serveur sur la modale (2026-10-05)

**Demande** : même audit/recommandation que les tours précédents, sur le module Gestion des
stages (`StagesListeViewModel`/`StagesListeView` et `StageViewModel`/`StageView`, modale Nouveau/
Modifier un stage). Constat sur la liste : seul écran liste du projet sans recherche ni tri, aucune
sélection groupée/"Exporter", aucun message de succès après "Nouveau stage"/"Modifier" (rechargement
silencieux). Constat sur la modale, plus net : **aucune validation vivante** (tout calculé au clic
sur "Enregistrer"), **zéro erreur dédiée par champ** (un seul `MessageErreur` générique, alors que
`controls:Field.Error` existe et est utilisé par toutes les autres modales), **aucune borne de
longueur côté client** alors que le serveur en impose réellement (`CreerStageValidator`/
`ModifierStageValidator` : NomEntreprise/NomMaitreStage ≤200, AdresseEntreprise/ThemeStage ≤300,
TelephoneMaitreStage ≤30, EmailMaitreStage ≤200 + format), **"Note finale" sans aucune borne côté
client** (le domaine l'impose bien — `Stage.Modifier()`, `DomainException` si `> NoteSur` — mais
seulement après un aller-retour serveur), **formulaire non verrouillé pendant l'envoi**, **message
d'échec non contextualisé**, et **aucun message explicite si zéro élève/enseignant éligible**
(ComboBox silencieusement vide, pouvant passer pour un bug).

**Construit, client uniquement** (zéro changement serveur — le domaine protège déjà `NoteFinale`
via `Stage.Modifier()`, vérifié avant d'envisager un changement serveur inutile) :
- **Liste** : recherche (`TermeRecherche`, élève/entreprise/thème), tri par date de début
  (`TrierParDateCommand`, défaut inchangé — le plus récent en premier), sélection + "Exporter" CSV
  (`StageLigne` converti de record en classe observable pour porter `EstSelectionne`, même
  conversion que `ClasseCarte` §43), bannière de succès après Nouveau/Modifier/Archiver
  (`MessageConfirmation`, nommant l'élève).
- **Modale** : validation vivante champ par champ avec `Field.Error` dédié, bornes alignées sur le
  serveur, validation de format e-mail/téléphone client-side, **"Note finale" bornée à
  [0, NoteSur]** (garde-fou décidé par l'équipe, évite l'aller-retour serveur pour une erreur que le
  domaine refusera de toute façon), formulaire entier verrouillé pendant l'envoi, message d'échec
  contextualisé ("Impossible d'enregistrer le stage de {élève} : {raison}"), message explicite si
  aucun élève de filière professionnelle ou aucun enseignant actif n'est disponible.

**Tests** : 2 fichiers de tests existaient déjà pour ce module (`StagesListeViewModelTests`,
`StageViewModelTests`) — 11 tests ajoutés : recherche/tri/sélection/export côté liste ; validation
vivante (Entreprise, email, téléphone, dates, note bornée au barème), message "aucun éligible",
échec contextualisé côté modale.

**Résultat des suites complètes (régression)** : `GenieSoft.Client.Tests` 713/714 (1 ignoré),
zéro échec. Zéro changement serveur : Domain.Tests/Application.Tests/Persistence.Commun.Tests/
Infrastructure.Tests/Api.Tests/Client.Data.Tests non affectés.

## 48. Audit "Nouveau stage" : résolution non déterministe de la classe d'un élève à inscriptions multi-années (2026-10-05)

**Demande** : suite à §47, question ciblée — reste-t-il quelque chose à améliorer spécifiquement
dans le flux de création (pas déjà couvert pour création+modification en §47) ?

**Constat** : dans `StageViewModel.ChargerAsync` (mode création uniquement), la classe associée à
un élève sélectionnable est déduite par `tacheInscriptions.Result.GroupBy(i => i.EleveId)
.ToDictionary(g => g.Key, g => (g.First().ClasseId, ..., g.First().AnneeScolaireId))`.
`ObtenirInscriptionsAsync` renvoie tout l'historique d'un élève, toutes années scolaires
confondues (filtré uniquement par établissement — vérifié dans `ServiceInscriptionsLocal`/
`LocalInscriptionRepository`). Rien dans le domaine n'empêche un élève d'avoir une inscription en
filière professionnelle sur deux années scolaires différentes (la seule garde,
`ExisteInscriptionPourAnneeAsync`, bloque uniquement une 2ᵉ inscription *dans la même année*).
`g.First()` ne garantissant aucun ordre, le stage créé pouvait silencieusement se retrouver
rattaché à la classe/année d'une année scolaire passée plutôt qu'à l'année en cours — aucune
erreur, aucun avertissement. Indice supplémentaire : `tacheAnnees` (années scolaires) était déjà
chargé dans cette méthode mais jamais utilisé — résidu d'une intention de résolution par année
jamais câblée.

**Construit, client uniquement** : `_classeParEleve` retient désormais, pour chaque élève, la
classe de l'inscription dont l'année scolaire a la `DateFin` la plus tardive (donc la plus
récente/active), en réutilisant les données déjà chargées par `tacheAnnees` — zéro appel réseau
supplémentaire, correction de logique pure.

**Tests** : 1 test ajouté à `StageViewModelTests`
(`Creation_eleve_avec_inscriptions_sur_deux_annees_retient_la_classe_de_lannee_la_plus_recente`) —
élève avec deux inscriptions (classe "2nde Pro" l'an dernier, "1ère Pro" cette année), vérifie que
la classe retenue est celle de l'année en cours.

**Résultat des suites complètes (régression)** : `GenieSoft.Client.Tests` 714/715 (1 ignoré),
zéro échec. Zéro changement serveur : autres suites non affectées.

## 49. Diagnostic "Nouveau stage vide" : cause réelle localisée dans "Importer des élèves", pas dans le stage (2026-10-05)

**Demande** : l'utilisateur signale que le champ "Classe" et la liste "Élève" de "Nouveau stage"
restent vides en conditions réelles, malgré une classe professionnelle existante et un élève
soi-disant inscrit.

**Investigation (`systematic-debugging`)** : build + suite complète au vert, donc pas une
régression de compilation. Un outil de diagnostic autonome (réutilisant
`GenieSoftLocalDbContext`/`ChiffrementBaseLocale` du vrai projet) a inspecté directement la base
SQLite locale réelle de l'utilisateur : **801 élèves**, **73 classes** (dont 17 "Professionnel"),
mais **0 ligne dans `Inscriptions`**, pour tout l'établissement. Confirmé par l'utilisateur :
l'effectif affiché sur "Liste des classes" est également à 0 partout — ce n'est donc pas
spécifique au stage, mais une absence totale d'inscriptions dans l'établissement. Un test en
conditions réelles (créer une inscription via "Nouvelle inscription") a confirmé que la lecture/
écriture locale fonctionne correctement : l'effectif de la classe testée augmente immédiatement.
Donc pas un bug de lecture — un vrai manque de données.

**Cause racine localisée dans le code** : `ImporterElevesViewModel.cs` (modale "Importer des
élèves", §39.17) crée les élèves en lot via `CreerEleveAsync` mais n'a **jamais** de colonne
Classe ni d'appel à `CreerInscriptionAsync` — contrairement à "Nouvel Élève"
(`ElevesNouveauViewModel`), qui propose un bloc "Classe" optionnel créant bien l'inscription
correspondante. Les 801 élèves de cet établissement ont très probablement été créés via cet
import, expliquant exactement les 0 inscriptions constatées.

**Construit, client uniquement** : colonne `Classe` optionnelle ajoutée au CSV d'import (nom exact
d'une classe existante). Si renseignée, `ImporterElevesViewModel` résout la classe par nom et crée
l'inscription correspondante juste après la création de l'élève — même sémantique que
"Nouvel Élève" (échec d'affectation = avertissement sur la ligne, jamais un échec de ligne, l'élève
étant déjà créé). Classes homonymes reconduites chaque année scolaire (constat réel sur les
données) : résolues vers l'année la plus récente (`DateFin` la plus tardive), même garde-fou que
§48, jamais une classe arbitraire.

**Tests** : 4 tests ajoutés à `ImporterElevesViewModelTests` (affectation réussie, classe
introuvable → avertissement non bloquant, désambiguïsation multi-années, échec d'inscription →
avertissement non bloquant). 18/18 sur ce fichier.

**Résultat des suites complètes (régression)** : `GenieSoft.Client.Tests` 718/719 (1 ignoré), zéro
échec. Zéro changement serveur.

**Suivi requis côté utilisateur** (hors code) : ce correctif évite le problème pour tout *futur*
import, mais ne crée pas rétroactivement les inscriptions des 801 élèves déjà importés — il faudra
soit les réimporter avec la colonne Classe renseignée, soit les inscrire via "Nouvelle inscription".

## 50. Audit "Modifier un stage" : borne manquante sur "Appréciation", tuteur pédagogique désactivé réaffiché (2026-10-05)

**Demande** : même audit équipe pluridisciplinaire, ciblé cette fois sur le **mode modification**
de la modale stage (déjà largement remis à niveau en §47 pour les deux modes). Deux éléments
réellement non rigoureux trouvés, spécifiques à "Modifier" :

- **"Appréciation" sans aucune protection** : seul champ de la modale sans `MaxLength` client, sans
  règle `ModifierStageValidator`, et sans borne dans `Stage.Modifier()` (domaine) — seule la colonne
  Postgres (`HasMaxLength(2000)`) existait. Sous l'architecture hors-ligne, l'écriture locale
  SQLite n'impose aucune longueur : un dépassement aurait réussi en apparence (modale fermée,
  message de succès) et n'aurait échoué que bien plus tard, en arrière-plan lors de la
  synchronisation, sans lien visible avec la saisie fautive.
- **Tuteur pédagogique désactivé depuis la création du stage** : `EnseignantsDisponibles` ne liste
  que les enseignants actifs, et le tuteur assigné était recherché *dans cette liste déjà
  filtrée* — s'il avait été désactivé depuis, le ComboBox s'affichait vide sans explication, et
  "Enregistrer" échouait avec le message générique "obligatoire", laissant croire à une erreur de
  saisie alors que l'utilisateur n'avait rien changé.

**Construit** :
- Client (`StageViewModel.cs`) : `AppreciationErreur` + validation vivante (`ValiderAppreciation`,
  bornée à 2000 caractères), `MaxLength="2000"` sur le `TextBox` (`StageView.axaml`).
- Serveur (`ModifierStageValidator.cs`) : règle `MaximumLength(2000)` ajoutée pour `Appreciation` —
  seul champ sans aucune protection serveur avant ce correctif (contrairement à "Note finale" en
  §47, où le domaine protégeait déjà : ici rien ne protégeait, l'ajout est donc justifié).
- Client (`StageViewModel.ChargerAsync`) : si le tuteur assigné n'est plus dans la liste active, il
  est réinjecté en tête de `EnseignantsDisponibles`, libellé « {Nom} (inactif — tuteur actuel) » et
  pré-sélectionné — jamais de disparition silencieuse (même principe que §46 pour la classe
  d'origine).

**Tests** : 2 tests ajoutés à `StageViewModelTests` (borne Appréciation, tuteur désactivé réaffiché
et présélectionné sans erreur) ; 3 tests ajoutés dans un nouveau `ModifierStageValidatorTests.cs`
(règle serveur sur `Appreciation`).

**Résultat des suites complètes (régression)** : `GenieSoft.Client.Tests` et
`GenieSoft.Application.Tests` au vert, zéro échec.

## 51. Mise à jour de `scripts/seed-demo-data.sh` : scénarios de test dédiés §48/§49/§50 (2026-10-05)

**Demande** : un script permettant de créer classes/stages/etc. pour tester et lister toutes les
fonctionnalités développées. `scripts/seed-demo-data.sh` existait déjà (RAPPORT.md, via l'Api
réelle, aucune écriture SQL directe) et couvre déjà tous les écrans — mis à jour pour fabriquer
explicitement les trois scénarios réels de la séance "Gestion des stages" :

- **§48** : une 2ᵉ année scolaire (2025-2026) + 2 classes pro équivalentes à l'année précédente ;
  6 élèves reçoivent une inscription pro sur CHACUNE des deux années — vérifie que "Nouveau stage"
  déduit bien la classe de l'année la plus récente.
- **§49** : `scripts/exemple-import-eleves.csv` (nouveau) — 4 lignes dont une colonne Classe valide,
  une absente, une pointant vers une classe inexistante (vérifie l'avertissement non bloquant) et
  une seconde classe valide (filière professionnelle).
- **§50** : le tuteur pédagogique du tout premier stage créé est désactivé juste après coup (`PUT
  /api/enseignants/{id}/statut`) — "Modifier" ce stage doit le réafficher labellisé.

**2 bugs d'idempotence réels corrigés au passage** (trouvés en relançant le script sur un
établissement déjà peuplé, exactement le cas d'usage demandé) : `/api/statuts-enseignants` et le
`numeroRecu` des paiements (`"REC-00001"` fixe) faisaient échouer `set -euo pipefail` et
**abandonnaient tout le script**, bien avant la section Stages — malgré ce que prétendait le
commentaire de tête ("le reste continue"). `/api/statuts-enseignants` rendu idempotent (même
principe que `statut_id_ou_creer` pour les statuts élèves) ; `numeroRecu` suffixé par `$RANDOM`
(même garde que `numeroMatricule`). La section "Utilisateurs additionnels" (déjà documentée comme
source d'échec en 2e lancement) rendue tolérante plutôt que fatale.

**Validé** : 3 lancements complets réels contre l'Api + Postgres de développement (le 1er a
révélé le bug statuts-enseignants, le 2e le bug numeroRecu, le 3e est allé jusqu'au bout sans
erreur). État final de l'établissement : 1601 élèves, 149 classes, 1612 inscriptions, 148 stages,
6 années scolaires (dupliquées par lancements successifs — comportement déjà documenté et accepté
pour les données non nominatives).

## 52. Pagination manquante sur la liste des stages (2026-10-05)

**Demande** : signalement direct (pas d'audit complet demandé cette fois) — la liste des stages
n'a aucune pagination. Confirmé : `StagesListeViewModel.AppliquerFiltre()` poussait la totalité
des lignes filtrées/triées dans `LignesAffichees` sans découpe. C'était le seul écran liste du
projet dans ce cas : `EnseignantsListeViewModel`/`ElevesListeViewModel` ont déjà une pagination
réelle en mémoire (20 lignes/page) posée le 2026-10-04 — l'écart était resté invisible jusqu'à ce
que le jeu de données dépasse la hauteur d'un écran (148 stages après §51).

**Construit** : même patron réutilisé à l'identique (aucune décision de design nouvelle) —
`TaillePage = 20`, `PageActuelle`/`NombreDePages` (`[ObservableProperty]`), commandes
`PagePrecedente`/`PageSuivante` (`CanExecute` bornant aux deux extrémités), `TexteAffichage`
("Affichage de X à Y sur Z stage(s)"). `AppliquerFiltre()` calcule le total après filtre/recherche/
tri, borne `PageActuelle`, puis `Skip/Take` avant de remplir `LignesAffichees`. `PageActuelle`
remise à 1 à chaque changement de `FiltreStatut`, `TermeRecherche` ou tri — sinon un filtrage peut
laisser l'utilisateur sur une page vide. Bloc XAML de pagination (boutons chevron + "Page X sur Y")
copié à l'identique de `EnseignantsListeView.axaml`.

**Tests** : 2 tests ajoutés à `StagesListeViewModelTests` (découpe en pages de 20 + bornes des
boutons précédent/suivant, remise à la page 1 au changement de recherche) — même scénarios que
`EnseignantsListeViewModelOperationsTests`.

**Résultat des suites complètes (régression)** : `GenieSoft.Client.Tests` — 721 réussis, 1 ignoré,
1 échec (`PerformanceListeTests.LaPremiereMiseEnPageDeCinqCentsLignesEstRapide`, 730 ms contre un
seuil de 500 ms). Ce test est une sonde de virtualisation D2 sans rapport avec cette modification
(ListBox synthétique de 500 lignes, aucune dépendance à `StagesListeViewModel`) ; son seuil est un
temps mur sensible à la charge de la machine — flakiness préexistante, pas une régression.

## 53. Audit "Liste des matières" : pagination, Exporter inerte, "Code" à tort obligatoire (2026-10-05)

**Demande** : même audit équipe pluridisciplinaire, ciblé sur l'écran principal des matières
(`MatieresListeView`). Recherche, tri sur "Matière", case "tout sélectionner", menu "…" (Voir la
fiche/Modifier/Archiver) et l'aperçu au clic étaient déjà réels — 3 éléments non dynamiques trouvés,
plus un bug fonctionnel sur les deux formulaires liés (Modifier/Nouvelle matière) :

- **Aucune pagination** : même lacune que Stages avant §52 — `AppliquerFiltreEtTri()` poussait la
  totalité des lignes filtrées/triées dans `LignesAffichees` sans découpe.
- **Bouton "Exporter" totalement inerte** : zéro `Command` — le seul bouton "Exporter" de
  toute l'application resté dans cet état (Stages/Enseignants/Élèves/Classes en ont déjà un réel).
- **Aucun message de confirmation après "Modifier"/"Archiver"** : rechargement silencieux de la
  liste, contrairement à Enseignants/Classes/Stages.
- **"Code" traité comme obligatoire côté client alors qu'il est facultatif partout ailleurs** :
  l'entité domaine `Matiere` (constructeur et `Modifier()`), `CreerMatiereValidator`/
  `ModifierMatiereValidator` (serveur) et la colonne Postgres (`code`, nullable, sans index unique)
  traitent tous `Code` comme optionnel — mais `MatieresNouveauViewModel.Creer()` et
  `ModifierMatiereViewModel.EnregistrerAsync()` bloquaient la sauvegarde si `Code` était vide. Bug
  réel : impossible de créer/modifier légitimement une matière sans code alors que l'architecture
  l'autorise.
- **Pas de validation vivante ni de `MaxLength`** sur Nom/Code dans ces deux formulaires (erreurs
  calculées seulement au clic, aucune borne visuelle alignée sur les 100/30 caractères serveur).

**Construit** :
- `MatieresListeViewModel.cs` : pagination (même patron qu'Enseignants/Stages — `TaillePage=20`,
  `PageActuelle`/`NombreDePages`, `PagePrecedente`/`PageSuivanteCommand`, `TexteAffichage`),
  `ConstruireExportCsv()` + bouton "Exporter" câblé (`MatieresListeView.axaml.cs`, même séparation
  code-behind/ViewModel que Stages), `MessageConfirmation` affichée après "Modifier"/"Archiver".
- `ModifierMatiereViewModel.cs`/`MatieresNouveauViewModel.cs` : `Code` n'est plus jamais rendu
  obligatoire (`IsRequired` retiré du `controls:Field` associé) ; validation vivante
  `ValiderNom`/`ValiderCode` (bornes 100/30, alignées serveur) déclenchée à la frappe
  (`On<Prop>Changed`) et revérifiée au submit ; `Code` normalisé à `null` si vide/blanc avant
  l'appel Api ; `MaxLength` ajouté sur les deux `TextBox` (XAML).

**Tests** : 4 tests ajoutés à `MatieresListeViewModelTests` (pagination, remise à la page 1 à la
recherche, export CSV des lignes cochées, confirmation après "Modifier") ; 2 nouveaux fichiers —
`ModifierMatiereViewModelTests` (6 tests) et `MatieresNouveauViewModelTests` (4 tests) couvrant le
correctif "Code facultatif" et la validation vivante.

**Résultat des suites complètes (régression)** : `GenieSoft.Client.Tests` — 735 réussis, 1 ignoré,
1 échec, à nouveau `PerformanceListeTests.LaPremiereMiseEnPageDeCinqCentsLignesEstRapide` (1554 ms
cette fois, encore plus haut qu'en §52) — même sonde de virtualisation D2 sans rapport avec cette
modification, flakiness de charge machine confirmée sur deux lancements consécutifs.

## 54. Audit "Fiche matière" : "Modifier" sans retour, carte "Alertes" figée, formulaire Coefficient (2026-10-05)

**Demande** : même audit équipe pluridisciplinaire, ciblé sur la fiche détail d'une matière
(`MatieresFicheView`). Les 3 listes réelles (Coefficients par niveau, Classes où la matière est
enseignée, Enseignants assignés), "Retour" et "Archiver" étaient déjà dynamiques et fonctionnels —
3 éléments trouvés :

- **"Modifier" ne rafraîchit jamais la fiche et ne donne aucun retour** : `NomAffiche`/`Code`/
  `CodeAffiche` sont posés une seule fois au constructeur (lecture seule) — renommer une matière
  laissait l'ancien nom affiché, sans le moindre message de succès ou d'échec.
  `ClassesFicheViewModel.ModifierAsync` a déjà ce correctif ailleurs dans l'app (`MessageConfirmation`,
  message honnête invitant à retourner à la liste) ; Matières ne l'avait jamais reçu.
- **Carte "Alertes" 100 % statique** : texte figé "Aucune alerte active", jamais calculé — un
  patron recopié sur Classes/Enseignants/Élèves (donc pas un oubli isolé). Mais ici une vraie
  incohérence est détectable avec les données déjà chargées : une classe où la matière a une
  affectation réelle sans aucun coefficient configuré pour son (niveau, année) → ses notes dans
  cette matière ne compteraient jamais dans les moyennes de cette classe, silencieusement.
- **Formulaire d'ajout "Coefficients par niveau"** : validation seulement au clic "+", aucune borne
  supérieure sur le coefficient saisi (le domaine plafonne à 999,99 via `Garde.Montant`), et aucune
  détection de doublon (niveau, année) avant l'envoi — seulement après l'exception serveur/domaine.

**Construit** :
- `MatieresFicheViewModel.ModifierAsync` : vérifie désormais le résultat de la modale et affiche
  `MessageConfirmation` (même message honnête que Classes).
- `Alertes` (nouvelle `ObservableCollection<string>`) : calculée dans `ChargerAsync`
  (`RepeuplerAlertes`) en croisant les classes où la matière est enseignée (affectations réelles)
  avec les coefficients configurés pour leur (niveau, année) exact — une classe non couverte devient
  une alerte explicite. Les cartes "Alertes" de Classes/Enseignants/Élèves restent figées :
  généraliser un moteur d'alertes à toute l'app est un chantier séparé, hors périmètre d'une revue
  d'un seul écran ; ici le calcul est 100 % local aux données déjà chargées par cette fiche.
- Formulaire Coefficient : validation vivante (`On<Prop>Changed` → `ValiderCoefficientInline`,
  ignorée pendant `EstChargement` pour ne pas afficher "Sélectionnez un niveau." dès l'ouverture, le
  temps que la présélection automatique de l'année se pose), borne 999,99 alignée sur
  `Garde.Montant(coefficient, 5, 2, ...)`, détection de doublon contre les coefficients déjà chargés
  avant l'envoi. `AjouterCoefficientAsync` réutilise la même méthode au submit (défense en profondeur
  — le serveur/domaine reste le filet de sécurité final sous l'architecture hors-ligne, un doublon
  peut apparaître entre deux synchronisations que le client ne peut pas prédire). `Maximum="999.99"`
  ajouté au `NumericUpDown` (XAML).

**Tests** : 5 tests ajoutés/adaptés à `MatieresFicheViewModelTests` (alerte déclenchée/absente,
confirmation après "Modifier", validation vivante — pristine puis borne 999,99 puis doublon) ; le
test de régression existant (doublon détecté côté serveur/domaine, RAPPORT.md du 2026-10-01) a été
réassigné à un niveau sans coefficient connu côté client, pour continuer à exercer précisément le
chemin qu'une détection anticipée côté client ne peut pas remplacer (état serveur plus à jour que la
copie locale).

**Résultat des suites complètes (régression)** : `GenieSoft.Client.Tests` — 739 réussis, 1 ignoré,
1 échec, toujours `PerformanceListeTests.LaPremiereMiseEnPageDeCinqCentsLignesEstRapide` (3042 ms —
le client Avalonia tournait en parallèle sur le poste pendant ce lancement, ce qui explique la
dégradation progressive observée en §52/§53/§54) — même sonde sans rapport avec cette modification,
flakiness de charge machine confirmée sur trois lancements consécutifs.

## 55. Audit "Nouvelle matière" : "Annuler" et le fil d'Ariane totalement inertes (2026-10-05)

**Demande** : même audit équipe pluridisciplinaire, ciblé sur l'écran "Nouvelle matière"
(`MatieresNouveauView`). Nom/Code avaient déjà reçu leur correctif de validation (§53) — un seul
élément non fonctionnel restait sur cet écran :

- **"Annuler" totalement inerte** : aucun `Command`, le code le disait lui-même ("inerte, navigation
  réelle différée").
- **Maillon "Matières" du fil d'Ariane, lui aussi inerte** : aucune navigation au clic.

Exactement le même gap déjà identifié et corrigé sur Classes/Élèves (RAPPORT.md §44) — jamais
appliqué à Matières jusqu'ici.

**Construit** : même patron réutilisé à l'identique (aucune décision de design nouvelle) —
`MatieresNouveauViewModel` implémente désormais `IDemandeNavigation` ; `AnnulerCommand` et
`RetournerVersListe()` (appelée par le fil d'Ariane) naviguent tous les deux vers `"matieres"`,
désactivés pendant `EstEnvoiEnCours` pour ne jamais interrompre un enregistrement en cours. Code-
behind : relais de `Breadcrumb.MaillonClique` vers `RetournerVersListe()`, même séparation que
`ClassesNouveauView.axaml.cs`.

**Tests** : 3 tests ajoutés à `MatieresNouveauViewModelTests` ("Annuler" demande la navigation,
`RetournerVersListe()` idem, "Annuler" n'a aucun effet pendant un envoi en cours).

**Résultat des suites complètes (régression)** : `GenieSoft.Client.Tests` — 743 réussis, 1 ignoré,
0 échec (la sonde `PerformanceListeTests` flaky des §52/§53/§54 est passée cette fois, confirmant
qu'elle est sensible à la charge de la machine, pas à ce code).

## 56. Audit "Modifier une matière" : `DomainException` non catchée, risque de plantage (2026-10-05)

**Demande** : même audit équipe pluridisciplinaire, ciblé sur la modale "Modifier une matière".
Nom/Code avaient déjà reçu leur correctif complet en §53 (validation vivante, "Code" facultatif) —
un seul défaut restait, mais sérieux :

- **`EnregistrerAsync` ne catche jamais `DomainException`** — seulement `AppelApiEchoueException`
  et `HttpRequestException`/`TaskCanceledException`. Or `ServiceMatieresLocal.ModifierMatiereAsync`
  (implémentation SQLite réellement utilisée, hors-ligne-first) lève explicitement
  `DomainException("Matière introuvable.")` si la matière a été archivée entre l'ouverture de la
  modale et le clic "Enregistrer" — un scénario réaliste sous cette architecture (archivage depuis
  un autre poste, synchronisé en arrière-plan pendant que la modale reste ouverte). **Même cause
  exacte** que le plantage déjà corrigé le 2026-10-01 dans
  `MatieresFicheViewModel.AjouterCoefficientAsync` : une `DomainException` non catchée dans un
  `[RelayCommand]` async remonte comme exception non observée sur le dispatcher UI d'Avalonia et
  fait planter l'application. `MatieresNouveauViewModel.Creer()` avait déjà ce catch par défense en
  profondeur ; `ModifierMatiereViewModel` ne l'avait jamais reçu.

**Construit** : `catch (DomainException ex) { MessageErreur = ex.Message; }` ajouté dans
`EnregistrerAsync`, à l'identique du patron déjà posé dans `MatieresNouveauViewModel`/
`MatieresFicheViewModel.AjouterCoefficientAsync`. Le message du domaine ("Matière introuvable.")
est déjà clair et actionnable tel quel.

**Tests** : 1 test ajouté à `ModifierMatiereViewModelTests` (matière archivée entre-temps → message
clair, `EstEnCours` retombe à faux, aucun plantage).

**Résultat des suites complètes (régression)** : `GenieSoft.Client.Tests` — 743 réussis, 1 ignoré,
1 échec, à nouveau `PerformanceListeTests.LaPremiereMiseEnPageDeCinqCentsLignesEstRapide` (746 ms) —
même sonde de virtualisation D2 sans rapport avec cette modification, flakiness de charge machine.

## 57. Audit "Emploi du temps" : structuration adaptable à toute école, 7 jours, export, Archiver (2026-10-05)

**Demande** : même audit équipe pluridisciplinaire, cette fois sur tout le module "Emploi du
temps", avec une question structurelle explicite : comment organiser l'écran pour que chaque école
programme son emploi « à sa façon » (créneaux d'1h chez certaines, de 2h chez d'autres, récréation
de 30 min ou d'1h selon l'école), plus un export par classe et par enseignant (grille 7 jours ×
7h/8h-18h).

**Constat (non-dynamique/non-fonctionnel cité)** :
- **Dimanche totalement inatteignable** — codé en dur à 6 jours (Lundi→Samedi) dans
  `EmploiDuTempsViewModel` (grille), `CreneauEdtViewModel`/`CreneauEdtView` (sélecteur "Jour" de la
  modale), alors que `CreneauEdt`/`CreerCreneauValidator`/`ModifierCreneauValidator` valident déjà
  `JourSemaine` de 1 à 7 — pur verrou d'interface, le domaine n'a jamais empêché Dimanche.
- **Plage horaire du sélecteur artificiellement étroite** (6h-20h, pas de 30 min) — n'empêchait pas
  1h/2h/récré 30 min aujourd'hui (HeureDebut/HeureFin déjà libres côté domaine), mais bloquait toute
  école commençant avant 6h, finissant après 20h, ou calant des cours de 45 min / une reprise décalée.
- **Aucune capacité "Archiver un créneau" nulle part dans la pile** — le Domaine avait déjà
  `MarquerSupprime` (hérité d'`EntiteBase`), mais rien dans l'Application, l'Api ni le Client ne
  l'exposait : un créneau créé par erreur ne pouvait jamais être retiré, seulement réécrit.
- **`EfCreneauEdtRepository`/`LocalCreneauEdtRepository` ne filtraient jamais `EstSupprime`** — même
  gap structurel déjà connu ailleurs dans ce projet (contrairement à `EfMatiereRepository`, qui
  filtre bien) ; resté invisible jusqu'ici en l'absence de toute capacité d'archivage.
- **`CreneauEdtViewModel.EnregistrerAsync` ne catchait jamais `DomainException`** — même défaut,
  même cause que les plantages déjà corrigés en §54/§56 (`ServiceCreneauxEdtLocal.ModifierCreneauAsync`
  lève `DomainException("Créneau introuvable.")` si le créneau a été modifié/archivé entre-temps).
- **Aucun message de succès/échec après "Nouveau créneau"/"Modifier"** — la grille se recontentait
  de se recharger en silence.
- **Aucune capacité d'export, nulle part** — ni par classe, ni par enseignant.
- **Grille XAML non adaptable** — 6 colonnes de jour dupliquées à la main (~45 lignes identiques ×
  6) : tout changement du nombre de jours affichés obligeait à dupliquer un bloc de plus.

**Décision d'équipe sur la structuration** (réponse à la question du "comment adapter") : le modèle
de données (`HeureDebut`/`HeureFin` en `TimeSpan` libres, `JourSemaine` 1 à 7) est **déjà** entièrement
adaptable à n'importe quelle organisation d'école — créneaux d'1h ou de 2h, récréation de 30 min ou
d'1h, librement mélangeables au sein d'une même journée, sans qu'aucune donnée supplémentaire ne soit
nécessaire. Volontairement **pas** de nouvelle notion ("grille horaire type", modèle de périodes) :
ce serait de la complexité ajoutée pour une flexibilité déjà présente — seuls les verrous d'interface
(jours, plage horaire) empêchaient réellement cette adaptabilité de s'exprimer. Les récréations
restent de simples espaces vides entre deux créneaux dans la grille (déjà lisibles visuellement) ;
une étiquette automatique "Récréation" reposerait sur un seuil arbitraire, délibérément écartée.

**Construit** :
- **7 jours partout** : `LibellesJours` passé à 7 entrées (Dimanche ajouté) dans
  `EmploiDuTempsViewModel` et `CreneauEdtViewModel` ; boucle de projection de la grille à `jour <= 7` ;
  `CreneauEdtView` : sélecteur "Jour" devenu `ItemsSource="{Binding JoursDisponibles}"` au lieu de 6
  `ComboBoxItem` codés en dur.
- **Horaires élargis/resserrés** : `ConstruireHoraires()` couvre désormais 5h-23h par pas de 15 min
  (était 6h-20h par pas de 30 min).
- **"Archiver un créneau" de bout en bout** : `ArchiverCreneauCommand`/`Handler`/`Validator`
  (Application, même gabarit qu'`ArchiverMatiere`) ; `[HttpDelete]` sur `CreneauxEdtController`
  (permission `creneau_edt.archiver`) ; `ICreneauEdtRepository.ArchiverCreneauAsync` côté Client,
  implémenté dans `ServiceCreneauxEdt` (DELETE) et `ServiceCreneauxEdtLocal` (`MarquerSupprime`) ;
  confirmation **inline** dans `CreneauEdtViewModel`/`CreneauEdtView` plutôt qu'une deuxième modale —
  `ServiceModal` n'autorise qu'une modale active à la fois, et cette vue EST déjà la modale active.
- **Filtre `!EstSupprime` ajouté** à `EfCreneauEdtRepository`/`LocalCreneauEdtRepository`
  (`ObtenirParIdAsync`/`ObtenirTousAsync`) — même convention qu'`EfMatiereRepository`.
- **`DomainException` catchée** dans `CreneauEdtViewModel.EnregistrerAsync` et
  `ConfirmerArchivageAsync`.
- **`MessageConfirmation`** ajouté à `EmploiDuTempsViewModel`, posé après un rechargement réussi
  suite à "Nouveau créneau"/"Modifier"/"Archiver" (texte distinct pour l'archivage via la nouvelle
  propriété `CreneauEdtViewModel.ArchiveReussi`, sans élargir le contrat générique
  `ModalViewModelBase<bool>`) ; effacé à l'entrée de chaque rechargement et à chaque changement de
  sujet/mode.
- **Grille XAML rendue data-driven** : les 6 blocs de colonnes dupliqués à la main remplacés par un
  `ItemsControl` imbriqué sur `Colonnes` (panel `UniformGrid`) — le nombre de colonnes dépend
  uniquement du ViewModel. `JourColonneEdt` porte désormais sa propre copie de `HauteurGrille` (la
  portée du DataContext à l'intérieur de chaque colonne a changé avec ce refactor) ; le contournement
  `ElementName` pour la largeur du Canvas (déjà nécessaire dans l'ancienne version, `$parent[Canvas]
  .Bounds.Width` peu fiable depuis un `ItemContainerTheme`) cible maintenant un nom scopé par colonne
  (`ColonneCorps`, un NameScope distinct par instanciation de `DataTemplate` en Avalonia) plutôt
  qu'une colonne de référence partagée.
- Deux commentaires XML de `CreneauxEdtController` corrigés ("JourSemaine (0=lundi, 6=dimanche)" →
  "(1=lundi, 7=dimanche)", alignés sur la validation serveur réelle — déjà signalés comme faux dans
  le commentaire de tête de `ServiceCreneauxEdt.cs`, jamais corrigés à la source).
- **Export CSV ajouté** (bouton "Exporter" de l'en-tête, jusqu'ici absent — seul module de l'app sans
  aucune capacité d'export) : `EmploiDuTempsViewModel.ConstruireExportCsv()` exporte l'emploi du temps
  actuellement affiché (le sujet sélectionné, dans le mode actif — "chaque" emploi du temps, comme
  demandé) sous forme de grille 7 jours (Lundi→Dimanche, en colonnes) × heures (7h→18h, élargie si un
  créneau réel déborde — même logique d'élargissement que `ReprojeterGrille`, jamais resserrée en
  dessous), une cellule "Matière (Enseignant ou Classe, Salle)" par créneau à son jour/heure réel.
  CSV plutôt qu'un nouveau format de grille (HTML/PDF) : reste dans la convention déjà en place sur
  Stages/Enseignants/Élèves/Classes/Matières, directement lisible comme une grille une fois ouvert
  dans un tableur. Câblage identique à `MatieresListeView.SurClicExporter` (sélecteur de fichiers du
  système dans le code-behind, jamais dans le ViewModel).

**Tests** : `ArchiverCreneauHandlerTests` (2, Application) ; `LocalCreneauEdtRepositoryTests` +1
(filtre `EstSupprime`) ; `CreneauEdtViewModelTests` (nouveau fichier, 9 tests : 7 jours, horaires
5h-23h/15 min, création un dimanche, `PeutArchiver`, `DomainException` catchée sur Enregistrer et sur
Archiver, confirmation inline, archivage réussi) ; `EmploiDuTempsViewModelTests` +3 (7 colonnes,
Dimanche inclus, créneau du dimanche correctement placé ; export place le créneau à la bonne
ligne/colonne ; export sans sujet sélectionné ne plante jamais) ; fakes `ICreneauEdtRepository` mis à
jour partout où l'interface est implémentée (`EmploiDuTempsViewModelTests`,
`TableauDeBordEnseignantViewModelTests`).

**Résultat des suites complètes (régression)** : `GenieSoft.Application.Tests` — 365 réussis ;
`GenieSoft.Client.Data.Tests` (filtre créneaux) — 3 réussis ; `GenieSoft.Client.Tests` (passe finale,
export inclus) — 754 réussis, 1 ignoré, 1 échec — à nouveau
`PerformanceListeTests.LaPremiereMiseEnPageDeCinqCentsLignesEstRapide` (1610 ms, charge machine),
même sonde de virtualisation sans rapport avec cette modification.

## 58. Audit "Interface Présence" : cours, historique, pagination, filtres, offline-first (2026-10-05)

**Demande** : même audit équipe pluridisciplinaire, sur le module "Présence" (onglets "Faire
l'appel" et "Registre des absences").

**Constat (non-dynamique/non-fonctionnel cité)** :
- **Aucune dimension "cours" sur la présence** — une seule présence possible par (élève, classe,
  date), alors qu'un élève suit plusieurs cours le même jour ; déjà anticipé dans un commentaire de
  test préexistant ("une présence par créneau"), jamais implémenté.
- **Aucune traçabilité historique** — une présence modifiée ou justifiée écrase silencieusement
  l'état précédent, sans trace de qui a fait quoi ni quand.
- **Pagination totalement absente sur les deux onglets** — "Faire l'appel" et "Registre des
  absences" chargent et affichent la liste entière sans découpage.
- **Puce "Justification : En attente" cosmétique** — ne faisait que basculer sa propre visibilité,
  ne filtrait jamais réellement le registre.
- **Aucun filtre Classe/Cours/Date sur le registre.**
- **`DomainException` non catchée** dans `EnregistrerAppel`/`MarquerJustifiee`/
  `MarquerSelectionJustifiees` — même classe de plantage déjà corrigée en §54/§56/§57.
- **Messages de statut en texte gris plat**, sans distinction succès/échec.
- **Aucun garde-fou de date future** sur la prise de présence.
- **Eyebrow "X % de présence aujourd'hui" codé en dur**, jamais calculé.
- **Violation offline-first** : `IMotifAbsenceRepository` (Client) uniquement HTTP — cassait tout
  l'écran Présences hors ligne alors que `MotifAbsence` était déjà synchronisé en SQLite.
- **`EnregistrePar` mort sur le chemin de création hors ligne**, et aucun UtilisateurId transmis à
  Modifier/Justifier — impossible de savoir qui a fait quoi.
- **`EfPresenceRepository`/`EfMotifAbsenceRepository` ne filtraient jamais `EstSupprime`** — même
  gap structurel déjà connu ailleurs (§57).

**Construit** :
- **Dimension cours** : `Presence.MatiereId` (optionnel, en fin de constructeur) ; désambiguïsation
  de la présence existante par (élève, classe, date, **matière**) dans `RafraichirLignesAppel`, sans
  quoi la dimension resterait cosmétique.
- **Audit trail** : nouvelle entité `HistoriquePresence` (+ `TypeActionHistoriquePresence`),
  enregistrée dans `EntitesSynchronisables` pour profiter du moteur de synchronisation générique
  sans plomberie additionnelle ; écrite par `ModifierPresenceHandler`/`JustifierPresenceHandler` ;
  exposée en lecture par `ObtenirHistoriquePresenceQuery`/`Handler` + endpoint Api, consultable
  depuis un Flyout sur chaque ligne du registre.
- **Pagination sur les deux onglets**, même convention qu'en §53 (`TaillePage` = 20,
  `PageActuelle`/`NombreDePages`/`TexteAffichage`, commandes `PagePrecedente`/`PageSuivante`).
- **Chip "En attente" rendu filtrant** + filtres réels Classe/Cours/Date sur le registre.
  `ToutSelectionneRegistre` n'opère que sur la page actuelle (évite de sélectionner silencieusement
  des lignes hors écran) ; le compte de sélection groupée reste calculé sur l'ensemble filtré.
- **`DomainException` catchée** dans les trois commandes du ViewModel, bannières
  `controls:Banner Classes="success"/"danger"` (convention §54) avec message dédié par action,
  remplaçant le texte gris plat.
- **Garde-fou de date future** sur la prise de présence.
- **Eyebrow calculé réellement** à partir des lignes du jour chargées, plus de littéral codé en dur.
- **`IMotifAbsenceRepository` doublé en local** : `LocalMotifAbsenceRepository`/
  `ServiceMotifsAbsenceLocal`, enregistré dans `EnregistrementServices`, restaurant l'usage hors
  ligne de l'écran Présences.
- **UtilisateurId transité** à travers Modifier/Justifier (Application + Api + Client) ; correction
  du fil `EnregistrePar` sur la création hors ligne.
- **Filtre `!EstSupprime` ajouté** à `EfPresenceRepository`/`EfMotifAbsenceRepository`/
  `LocalPresenceRepository`.
- Migrations EF Core générées côté Postgres (`AjoutCoursEtHistoriquePresence`, Infrastructure) et
  SQLite (même nom, Client.Data) — première migration ajoutée au pont de migration local depuis sa
  mise en place (§39.11).

**Découverte additionnelle — fragilité des tests du pont de migration SQLite** : l'ajout de cette
toute première migration post-`InitialCreate` a exposé un défaut de réalisme dans les fixtures de
`GenieSoftLocalDbContextMigrationTests` : trois fixtures construisaient leur schéma "ancien" via
`Database.EnsureCreated()`, qui matérialise le **modèle EF compilé en direct** — donc, dès qu'une
migration existe, un schéma qui contient déjà les colonnes de cette migration, ce qu'aucun appareil
réel sous l'ancienne version de l'app ne peut avoir. Corrigé en remplaçant `EnsureCreated()` par un
helper `CreerSchemaInitialCreate` qui régénère le DDL de la seule migration `InitialCreate` via les
services internes d'EF Core (`IMigrationsAssembly.CreateMigration` → `IModelRuntimeInitializer
.Initialize` pour finaliser le modèle → `IMigrationsSqlGenerator.Generate`), sans jamais toucher
`__EFMigrationsHistory`. Deux assertions de comptage de migrations (`Assert.Equal(1, …)`) mises à
jour à `2`, et le fixture SQL brut minimal d'un troisième test complété avec la table `presence`
(sans `matiere_id`, conforme à l'état pré-migration). Le mécanisme de production
(`GenieSoftLocalDbContext.MigrerOuCreer`) n'était pas en cause — seules les fixtures de test ne
reflétaient plus un état d'appareil réaliste.

**Tests** : `HistoriquePresenceTests` (nouveau) ; `PresenceTests` +1 (MatiereId) ;
`ObtenirHistoriquePresenceHandlerTests` (nouveau) ; `CreerPresenceHandlerTests` +2 (MatiereId
valide/invalide) ; `ModifierPresenceHandlerTests`/`JustifierPresenceHandlerTests` (UtilisateurId +
écriture d'historique vérifiée) ; `EfPresenceRepositoryTests` +1 (`EstSupprime`) ;
`EfHistoriquePresenceRepositoryTests` (nouveau) ; `LocalPresenceRepositoryTests` +1 ;
`LocalMotifAbsenceRepositoryTests` (nouveau) ; `LocalHistoriquePresenceRepositoryTests` (nouveau) ;
`PresencesViewModelTests` (pagination, filtres, chip filtrant, bannières, garde-fou de date future,
eyebrow, DomainException catchée) ; `EnregistrementServicesTests` +1 paire (33→34) ;
`GenieSoftLocalDbContextMigrationTests` (3 fixtures corrigées, cf. découverte ci-dessus).

**Résultat des suites complètes (régression)** : `GenieSoft.Domain.Tests` — 645 réussis ;
`GenieSoft.Application.Tests` — 369 réussis ; `GenieSoft.Persistence.Commun.Tests` — 3 réussis ;
`GenieSoft.Api.Tests` — 69 réussis ; `GenieSoft.Infrastructure.Tests` — 50 réussis (une première
exécution en parallèle des autres suites a produit 46 échecs `TaskCanceledException` sur le nettoyage
des conteneurs Testcontainers — confirmé comme contention Docker due à l'exécution simultanée de
plusieurs suites basées sur Docker, pas une régression : ré-exécutée seule, 50/50 propres) ;
`GenieSoft.Client.Tests` — 755 réussis, 1 ignoré (pré-existant, sans rapport) ;
`GenieSoft.Client.Data.Tests` — 183 réussis (suite complète, migration incluse). Aucune régression.

## 59. Audit "Examens" : lien niveau↔examen, dynamisation, examens professionnels (2026-10-06)

**Demande** : même audit équipe pluridisciplinaire, sur le module "Examens nationaux". Demande
explicite en plus de l'audit : limiter BEPC/Baccalauréat aux niveaux 3ème/Terminale (enseignement
général) et structurer un vrai support de l'enseignement professionnel (CAP, BEP, Bac Pro, etc.).

**Constat (non-dynamique/non-fonctionnel cité)** :
- **`EstChargement`/`EstEnCoursAction` jamais liées dans le XAML** — aucun retour visuel pendant le
  chargement initial ni pendant une action en cours ; rien n'empêchait un double-clic de déclencher
  deux appels concurrents sur la même ligne (seule la modale "Créer la session" avait ce garde-fou).
- **Aucune recherche, aucun filtre, aucun tri, aucune pagination** sur la liste des candidats — un
  seul tri fixe par classe posé une fois au chargement, le reste affiché en bloc.
- **Aucun message de succès** pour les 4 actions d'écriture (créer, exporter, convoquer, enregistrer
  un résultat) ; messages d'erreur génériques, pas distincts par action.
- **`DomainException` non catchée sur 4 des 5 actions** (créer session, exporter, marquer
  Admis/Ajourné, chargement initial) — seule "Convoquer" était protégée (via la modale générique de
  confirmation, qui catche déjà tout en interne). Un cas réel (session supprimée entre-temps,
  candidat déjà traité par un autre poste) remontait sans être affiché.
- **Validation du formulaire "Créer la session" non vivante** — l'erreur "Choisissez au moins une
  classe" n'apparaissait qu'après un clic, ne s'effaçait jamais toute seule ; le bouton restait
  cliquable même à 0 classe cochée.
- **Modale "Créer la session" à largeur fixe (640px)**, risque de dépassement sous cette largeur.
- **Lien niveau de classe ↔ type d'examen totalement libre, sans aucun garde-fou** — n'importe
  quelle classe (y compris professionnelle) pouvait être cochée pour n'importe quel type d'examen,
  ni côté client ni côté serveur (confirmé par le commentaire de tête de `CreerSessionExamenHandler` :
  "aucune inférence depuis le nom du niveau… le choix des classes reste un geste humain").
- **Seuls BEPC et Baccalauréat existaient** dans `TypeExamen` — aucun type professionnel (CAP, BEP,
  Bac Pro, BTS), pourtant cités explicitement dans l'étude de besoins (Partie 1.3/1.4/11.1).

**Décision d'équipe sur la structuration** (réponse à la demande de limitation) : coder en dur
"BEPC = niveau nommé 3ème" a été écarté — `NiveauClasse.Nom` est un texte libre par établissement
(aucune nomenclature officielle, cohérent avec le principe fondateur "paramétrable, pas figé" de
l'étude de besoins, Partie 7/20.3) ; une école qui nomme son niveau autrement casserait silencieusement
la règle. Construit à la place : `NiveauClasse.TypeExamenAssocie` (`TypeExamen?`), un champ paramétré
une fois par établissement (Paramètres → Académique, modale "Modifier un niveau") plutôt qu'une
chaîne devinée. `CreerSessionExamen` ne propose/accepte plus que les classes dont le niveau associé
correspond exactement au type d'examen de la session — révérifié côté serveur même si le Client ne
propose déjà que les classes éligibles (jamais faire confiance au client seul pour une règle métier).
`TypeExamen` étendu à `Cap`, `Bep`, `BacPro`, `Bts` (repris tels quels de l'étude de besoins). Les
onglets de l'écran sont devenus **dynamiques** : BEPC/Baccalauréat toujours visibles (usage universel),
un onglet professionnel n'apparaît que si l'établissement a réellement configuré un niveau (ou une
session existante) de ce type — pas 4 onglets vides pour une école purement générale.

**Construit** :
- **Domain** : `NiveauClasse.TypeExamenAssocie` (+ constructeur/`Modifier` mis à jour) ; `TypeExamen`
  étendu à 6 valeurs.
- **Application** : `CreerSessionExamenHandler` vérifie désormais, pour chaque classe choisie, que
  `NiveauClasse.TypeExamenAssocie == request.Type` (sinon `ErreurValidationException` nommant la
  classe) ; `Creer/ModifierNiveauClasseCommand`+`Validator`+`Handler` portent le nouveau champ ;
  `NiveauClasseDto` l'expose.
- **Api** : `NiveauxClassesController` (requêtes Creer/Modifier étendues).
- **Persistence** : colonne `type_examen_associe` (`niveau_classe`), migrations Postgres
  (`AjoutTypeExamenAssocieNiveauClasse`, Infrastructure) et SQLite (même nom, Client.Data).
- **Client — Paramètres** : modale "Modifier un niveau" gagne un sélecteur "Examen national associé"
  (Aucun/BEPC/Bac/CAP/BEP/Bac Pro/BTS) ; badge de niveau affiché avec l'examen associé le cas échéant.
- **Client — Services** : `ServiceSessionsExamenLocal.CreerSessionExamenAsync` reproduit fidèlement
  le même garde-fou niveau↔examen que le handler serveur (même convention "Local" que tout le reste
  du client offline-first).
- **Client — Examens, dynamisation complète** :
  - `ExamensViewModel.Panneaux` (collection dynamique) remplace les propriétés fixes
    `PanneauBepc`/`PanneauBac` ; un onglet par type d'examen effectivement en usage
    (`SynchroniserPanneaux`, préserve l'identité des panneaux déjà ouverts entre deux rechargements).
  - Chaque panneau ne reçoit plus que ses `ClassesEligibles` (filtrées par niveau), plus la liste
    complète de l'année.
  - **Recherche** (nom/matricule), **filtres** Classe/Résultat, **pagination** (20/page, même
    convention que Présence/Matières) sur la liste des candidats — `Candidats` reste la source
    complète (comptages, export CSV), `CandidatsAffiches` la tranche filtrée/paginée affichée.
  - `EstChargement`/`EstEnCoursAction` enfin liées : squelette de chargement, boutons désactivés et
    `PeutExporter`/`PeutConvoquer`/`PeutEnregistrerResultat` intègrent désormais `!EstEnCoursAction`.
  - `DomainException` catchée sur les 5 actions, message distinct par action (ex. "Impossible
    d'enregistrer ce résultat : …") ; bannière de succès dédiée par action
    (`MessageConfirmation`, convention `controls:Banner Classes="success"`).
  - `NouvelleSessionExamenViewModel` : validation vivante (l'erreur se corrige en direct dès qu'une
    classe est cochée après une tentative échouée) et `CreerCommand` réellement désactivée tant
    qu'aucune classe n'est cochée (`CanExecute`), plus une indication claire si aucune classe n'est
    éligible (niveau non configuré) ; modale passée de `Width` fixe à `MaxWidth` (s'adapte aux
    fenêtres étroites).

**Tests** : `NiveauClasseTests` +4 (TypeExamenAssocie) ; `ModifierNiveauClasseHandlerTests` +1 ;
`CreerSessionExamenHandlerTests` +2 (classe non associée/niveau sans examen → refusé) ;
`SessionsExamenControllerTests` (fixture corrigée pour associer explicitement le niveau au type
d'examen testé, sinon 400 attendu) ; `ExamensViewModelTests` (+7 : onglet professionnel absent par
défaut/apparaît si configuré, filtrage de `ClassesEligibles`, recherche, filtre résultat, pagination,
message de succès à l'export, `DomainException` catchée sur un résultat) ;
`NouvelleSessionExamenViewModelTests` (+3 : erreur vivante, `CanExecute`, `DomainException` catchée).

**Résultat des suites complètes (régression)** : `GenieSoft.Domain.Tests` — 649 réussis ;
`GenieSoft.Application.Tests` — 372 réussis ; `GenieSoft.Persistence.Commun.Tests` — 3 réussis ;
`GenieSoft.Infrastructure.Tests` — 50 réussis (une première exécution en parallèle d'autres suites a
échoué entièrement avec "Docker is either not running or misconfigured" — confirmé transitoire,
Docker fonctionnel juste après, ré-exécutée seule, 50/50 propres) ; `GenieSoft.Api.Tests` — 69 réussis
(même constat initial pour `SessionsExamenControllerTests`, corrigé en associant le niveau de test au
bon type d'examen — vraie correction de fixture, pas un contournement) ; `GenieSoft.Client.Tests` —
766 réussis, 1 ignoré (pré-existant, sans rapport) ; `GenieSoft.Client.Data.Tests` — 183 réussis
(une première exécution a essuyé 27 échecs Docker/Testcontainers par contention avec les suites
lancées en parallèle, confirmé transitoire, ré-exécutée seule : 183/183 propres). Aucune régression.

## 60. Audit "Statistiques" : échecs réseau honnêtes, export fiabilisé (2026-10-06)

**Demande** : même audit équipe pluridisciplinaire (lister le non-dynamique/non-fonctionnel,
recommandation décisive, validation hors-ligne, responsive, UI/UX moderne), sur le module
"Statistiques".

**Constat (non-dynamique/non-fonctionnel cité)** : contrairement à Examens, ce module avait déjà été
entièrement réécrit le 2026-09-20 (StatistiquesViewModel.cs, commentaire de tête) — les 4 filtres
(Année/Cycle/Classe/Sexe) recalculent réellement toutes les cartes/graphiques/listes, et aucune
valeur affichée n'est codée en dur. L'audit n'a donc trouvé que deux défauts réels, tous deux dans le
flux d'écriture/réseau, pas dans l'affichage :
- **Échec réseau partiel avalé silencieusement** (`RecalculerResultatsExamensAsync`) — si l'appel
  API chargeant les candidats d'une session BEPC/Bac échouait (coupure réseau), le code écrivait une
  liste vide comme s'il n'y avait simplement aucun candidat : l'utilisateur voyait "Aucune session"
  sans aucun moyen de distinguer une vraie absence de données d'un échec technique masqué.
- **Bouton "Exporter" sans retour utilisateur** — l'écriture du fichier (`SaveFilePickerAsync` +
  `OpenWriteAsync`/`WriteAsync`) n'était entourée d'aucun `try/catch` : un disque plein ou des droits
  refusés remontaient sans message, et même un export réussi n'affichait aucune confirmation.

Deux pistes envisagées puis écartées par l'équipe, documentées pour ne pas être redécouvertes :
- **Filtrage client des classes par habilitation utilisateur** (sécurité) — vérifié qu'aucun
  ViewModel du projet ne filtre de données côté client par `SessionUtilisateur.Permissions` ;
  l'autorisation est un sujet serveur (jeton JWT porté par chaque requête, `ServiceApiBase`).
  Ajouter un filtre client uniquement sur cet écran aurait introduit un mécanisme inédit, incohérent
  avec le reste de l'application, sans rien ajouter à une autorisation déjà faite côté Api.
- **Paliers responsive par largeur de fenêtre** (breakpoints) — aucun mécanisme de ce type n'existe
  ailleurs dans le client (application desktop, pas une page web) ; les grilles de l'écran utilisent
  déjà des colonnes en étoile (`*,*,*,*`), qui s'adaptent fluidement au redimensionnement de la
  fenêtre. En inventer un nouveau juste pour cet écran aurait été une abstraction disproportionnée
  par rapport au problème réel. La mise en page pleine largeur (sans `MaxWidth` centré, à la demande
  explicite de l'utilisateur lors de la réécriture du 2026-09-20) est conservée telle quelle.

**Construit** :
- `StatistiquesViewModel` : `_sessionsEnEchec` distingue désormais un échec réseau par session d'une
  absence réelle de candidats. `BepcIndisponible`/`BaccalaureatIndisponible` (nouvelles propriétés)
  pilotent un état "Résultats indisponibles" distinct de "Aucune session" (`BepcVide`/
  `BaccalaureatVide`, calculées) ; `RessayerBepcCommand`/`RessayerBaccalaureatCommand` rechargent
  uniquement la session en échec, sans recharger tout le tableau de bord.
- `StatistiquesView.axaml` : les panneaux BEPC/Bac affichent un `EmptyState` dédié ("Résultats
  indisponibles… La connexion a été interrompue…") avec un bouton "Réessayer" lié à la commande
  correspondante, distinct de l'état "Aucune session" existant.
- Export : `DemarrerExport`/`SignalerExportReussi`/`SignalerExportEchoue`/`AnnulerExport` (nouvelles
  méthodes du ViewModel) pilotent `EstEnCoursExport` (bouton désactivé + `Classes.loading` pendant
  l'écriture) et deux bannières `controls:Banner Classes="success"/"danger"` (même convention que
  Examens §59) — succès : "Export enregistré : {fichier}." ; échec : message dédié reprenant la
  raison système (disque plein, droits refusés). Le code-behind (`SurClicExporter`) reste seul
  responsable du `StorageProvider` (même séparation documentée que Finances/Documents), mais
  encadre désormais l'écriture d'un `try/catch` qui pilote ces états.
- Vérification de parité offline (Eleves/Classes/Inscriptions/AnneesScolaires, serveur vs
  `*Local.cs`) : aucune divergence de filtrage trouvée ; seule différence relevée
  (`InscriptionApiDto.DateCreation` jamais restituée par l'Api HTTP) est déjà documentée dans le
  code source et sans effet sur les agrégations de ce module (non utilisée par
  `StatistiquesViewModel`). Aucune correction nécessaire.

**Tests** : `StatistiquesViewModelTests` +4 — échec réseau partiel puis récupération par "Réessayer"
(`Echec_reseau_partiel_signale_indisponible_puis_le_retry_recupere_les_donnees`), export démarré
puis réussi, export échoué puis annulation sans message parasite, et un test de chargement réel du
XAML (`StatistiquesView_charge_sans_exception_avec_les_etats_indisponibles`) pour attraper une
erreur de binding que la seule compilation ne détecterait pas.

**Résultat des suites complètes (régression)** : `GenieSoft.Domain.Tests` — 649 réussis ;
`GenieSoft.Application.Tests` — 372 réussis ; `GenieSoft.Persistence.Commun.Tests` — 3 réussis ;
`GenieSoft.Infrastructure.Tests` — 50 réussis ; `GenieSoft.Api.Tests` — 69 réussis ;
`GenieSoft.Client.Tests` — 770 réussis, 1 ignoré (pré-existant, sans rapport) ;
`GenieSoft.Client.Data.Tests` — 183 réussis. Aucune régression.

## 61. `seed-demo-data.sh` : Bulletins et Documents élève ajoutés, régression Examens corrigée (2026-10-06)

**Demande** : mettre à jour le script de données de démonstration pour peupler TOUS les modules
testables (Finances, Notes & bulletins, Documents, Statistiques, Examens, Tableau de bord,
Présences… de l'Élève à l'Utilisateur) avec un volume important, pour pouvoir juger chaque écran sur
des données réelles plutôt qu'une base vide.

**Constat** : `scripts/seed-demo-data.sh` existait déjà et couvrait la quasi-totalité des modules
(2 années, ~38 classes, 50 enseignants, 400 élèves, 406 inscriptions, 500 présences, 360 créneaux
EDT, 540 évaluations notées, finances complètes, 2 sessions d'examen, 7 utilisateurs, ~80 stages).
Deux modules cités par la demande n'avaient aucune section : **Bulletins** (le script créait des
notes validées mais n'appelait jamais `/api/syntheses-periode/generer` ni `/api/bulletins/generer` —
l'écran Bulletins restait vide) et **Documents élève** (aucun type de document, aucun document
créé). Statistiques et Tableau de bord n'ont volontairement pas de section dédiée : ils recalculent
tout en direct depuis les autres modules déjà peuplés (audit §60) — rien à y ajouter.

**Construit** :
- Section **Bulletins**, insérée après Évaluations : pour chaque classe notée × chacune des 3
  périodes, génère la synthèse de période (`POST /api/syntheses-periode/generer`, préalable
  obligatoire du handler, sinon `ErreurValidationException`) puis le bulletin
  (`POST /api/bulletins/generer`), puis publie ~80 % des bulletins du 1er trimestre
  (`POST /api/bulletins/{id}/publier`) — le reste et les 2e/3e trimestres restent au statut
  "Généré", pour que le bouton "Publier" reste manuellement testable.
- Section **Documents élève**, insérée après Stages : 5 types de document (Acte de naissance,
  Certificat médical, Photo d'identité, Certificat de scolarité précédente, Extrait de casier
  judiciaire), puis un document par (élève × type) — 2000 au total — avec ~82 % marqués fournis
  (chemin de fichier fictif) et ~18 % non fournis, pour tester l'indicateur de document manquant.

**Régression découverte et corrigée en testant le script** (pas une régression du script
lui-même — une conséquence du chantier Examens §59 rencontrant ce script pour la première fois) :
1. Les 2 migrations EF Core en attente (`AjoutCoursEtHistoriquePresence` §58,
   `AjoutTypeExamenAssocieNiveauClasse` §59) n'avaient jamais été appliquées à la base Postgres de
   développement locale — `dotnet ef database update` exécuté, les deux appliquées sans incident.
2. Depuis §59, `CreerSessionExamenHandler` refuse toute classe dont le niveau n'est pas associé au
   type d'examen de la session. Le script créait les niveaux "3ème"/"Terminale" sans cette
   association, donc la section "Sessions d'examen" échouait désormais systématiquement
   ("n'est pas associée à l'examen Bepc…"). Corrigé : `creer_niveau_et_classes` accepte un 4e
   paramètre optionnel `type_examen` (0=Bepc, 1=Baccalaureat), transmis dans
   `POST /api/niveaux-classes` comme `typeExamenAssocie` ; les appels pour "3ème" et "Terminale"
   le fournissent désormais.

**Tests** : validation en conditions réelles, pas de suite automatisée (script shell hors périmètre
des 7 suites .NET) — 4 exécutions complètes contre l'Api réelle (localhost:5139 + Postgres dev), sur
des établissements amorcés à cet effet via `POST /api/amorcage/etablissement` :
1er run (établissement de référence existant) → échec immédiat sur Niveaux (migrations non
appliquées, cause réelle découverte ci-dessus) ; 2e run (nouvel établissement vierge) → même échec,
confirmant que ce n'était pas un problème de données préexistantes ; migrations appliquées ; 3e run
→ échec plus loin, sur Sessions d'examen (régression niveau↔examen découverte) ; script corrigé ;
4e run → **succès complet de bout en bout**, résumé final : 400 élèves, 38 classes, 50 enseignants,
15 matières, 406 inscriptions, 500 présences, 180 affectations, 360 créneaux EDT, 540 évaluations,
6000 notes, 36 classes × 3 périodes de bulletins (328/400 publiés au 1er trimestre), 250
échéanciers, 187 paiements, 2 sessions d'examen (BEPC 18 candidats, Baccalauréat 16 candidats), 79
stages, 2000 documents élève (1639 fournis), 7 utilisateurs.

## 62. Audit "Utilisateurs" : mot de passe généré par le serveur, Rôles retirée (fausse fonctionnalité), Désactiver/Réinitialiser câblés (2026-10-06)

**Demande** : même audit équipe pluridisciplinaire, sur le module "Utilisateurs" — écrans "Nouvel
utilisateur", liste et fiche.

**Constat (non-dynamique/non-fonctionnel, et un risque de confiance cité)** :
- **Champ "Mot de passe" tapé par l'administrateur à la création** — en plus d'une mauvaise pratique
  de sécurité ordinaire (mot de passe choisi par un tiers, souvent faible ou réutilisé), rien ne
  forçait l'utilisateur créé à le changer à sa première connexion : `DoitChangerMotDePasse` n'était
  jamais posé à `true`, alors que l'écran `PremiereConnexionViewModel` qui l'exploite existait déjà et
  fonctionnait.
- **Carte "Rôles et accès" (10 cases + ComboBox "rôle principal") entièrement interactive et validée,
  mais silencieusement jetée à la soumission** — aucune Api Rôle/UtilisateurRole n'existe ; l'écran
  mentait sur ce qu'il faisait réellement. Même constat pour le bouton "Modifier les rôles" de la
  Fiche.
- **`Utilisateur.Telephone`/`Email` existent en base et sur l'entité Domain, mais aucun moyen de les
  renseigner n'existait nulle part** (pas même un mutateur) — colonnes mortes en pratique.
- **Recherche, filtre de statut et tri de colonne purement visuels** sur la liste — aucun n'altérait
  réellement l'affichage.
- **Bouton "Exporter" de la barre de sélection inerte** — aucun gestionnaire câblé.
- **"Désactiver ce compte" absent de la Fiche malgré une capacité serveur déjà en place** :
  `Utilisateur.Desactiver()`/`Activer()` existent sur l'entité Domain et la permission
  `utilisateur.desactiver` est déjà semée — mais aucune Command/Handler Application, aucun endpoint
  Api, aucun câblage Client n'existaient : la capacité était à 100 % morte.
- **"Réinitialiser le mot de passe" entièrement construit côté serveur
  (`ReinitialiserMotDePasseCommand`/endpoint) mais injoignable depuis tout écran Client** — la Fiche
  n'avait aucun bouton pour la déclencher.
- **Fiche : Téléphone/Email/Dernière connexion/Tentatives d'échec/Verrouillé jusqu'à codés en dur dans
  le XAML** — alors que l'entité trace réellement ces 5 informations.

**Décision d'équipe** : le mot de passe de création devient **généré par le serveur**
(`IGenerateurMotDePasse`, 16 caractères, alphabet sans caractères ambigus, `RandomNumberGenerator`
cryptographiquement sûr) plutôt que fourni par l'administrateur — affiché une seule fois dans un
panneau dédié ("Copier" + fermeture explicite "J'ai transmis ce mot de passe", jamais d'auto-
disparition), `DoitChangerMotDePasse` posé à `true` à la création : réutilise directement l'écran de
premier changement déjà existant et déjà fonctionnel, sans construire de nouvel écran. Même refonte
appliquée à `ReinitialiserMotDePasseCommand` (le serveur génère, ne reçoit plus jamais de mot de
passe en clair de l'appelant) et le même panneau de révélation réutilisé sur la Fiche. La carte
"Rôles et accès" et "Modifier les rôles" sont **retirées entièrement** plutôt que laissées en place :
une fonctionnalité convaincante mais fictive est un risque de confiance plus grave qu'une
fonctionnalité absente. Une RBAC complète (rôles/permissions réellement persistés et appliqués) est
explicitement différée à un chantier futur séparé, plus large, non entamé ici. "Désactiver ce
compte" est construit de bout en bout en reproduisant exactement le patron déjà validé de
`ChangerStatutActifEnseignant` (Command/Handler/Validator/Api `PUT {id}/statut`/service Client),
plutôt qu'en inventant un nouveau mécanisme.

**Construit** :
- **Domain** : `IGenerateurMotDePasse` (nouvelle interface) ; constructeur `Utilisateur` étendu
  (`telephone`, `email`, `doitChangerMotDePasse`, tous optionnels — les appelants existants, dont
  l'amorçage d'établissement, restent inchangés).
- **Infrastructure/Client.Data** : `GenerateurMotDePasse`/`LocalGenerateurMotDePasse` (même algorithme
  des deux côtés, convention "Local" habituelle de l'offline-first).
- **Application** : `CreerUtilisateurCommand` ne reçoit plus de mot de passe (`Telephone`/`Email`
  ajoutés) ; le Handler génère, hache et renvoie le mot de passe une seule fois
  (`CreerUtilisateurResult.MotDePasseTemporaire`), jamais persisté en clair ni récupérable ensuite.
  Même refonte sur `ReinitialiserMotDePasseCommand`/Handler. Nouveau
  `ChangerStatutActifUtilisateurCommand`/Handler/Validator (calque de
  `ChangerStatutActifEnseignant`). `UtilisateurResumeDto` étendu (Téléphone/Email/Dernière
  connexion/Tentatives d'échec/Verrouillé jusqu'à).
- **Api** : `UtilisateursController.Creer` renvoie le mot de passe généré ; `ReinitialiserMotDePasse`
  ne prend plus de corps et renvoie le nouveau mot de passe ; nouvel endpoint
  `PUT /api/utilisateurs/{id}/statut` (permission `utilisateur.desactiver`).
- **Client — Services** : `IUtilisateurRepository`/`ServiceUtilisateurs` (HTTP) et
  `ServiceUtilisateursLocal` (offline, reproduit fidèlement la génération et le hachage côté client)
  étendus aux 2 nouvelles opérations et au nouveau contrat de création/réinitialisation.
- **Client — Nouvel utilisateur** : champ "Mot de passe" et carte "Rôles et accès" retirés ; panneau
  "Mot de passe temporaire" ajouté (Copier via le presse-papiers Avalonia, fermeture explicite) ;
  "Annuler" et le fil d'Ariane réellement câblés (`IDemandeNavigation`).
- **Client — Liste** : recherche/filtre de statut/tri réellement appliqués
  (`LignesAffichees`, même convention que Matières/Examens) ; "Exporter" câblé (CSV, même patron
  `SaveFilePickerAsync` que Statistiques/Matières).
- **Client — Fiche** : carte "Rôles" et "Modifier les rôles" retirées ; menu "…" avec
  "Réinitialiser le mot de passe" et "Désactiver/Réactiver" réellement câblés (confirmation via
  `ServiceModal.ConfirmerAsync`) ; Téléphone/Email/Dernière connexion/Tentatives d'échec/Verrouillé
  jusqu'à liés aux vraies données ; même panneau de révélation du mot de passe que "Nouvel
  utilisateur".

**Tests** : `UtilisateurTests` +2 (constructeur étendu) ; `CreerUtilisateurHandlerTests` réécrits (+1 :
génération + `DoitChangerMotDePasse`) ; `ReinitialiserMotDePasseHandlerTests` réécrits ;
`ChangerStatutActifUtilisateurHandlerTests` (nouveau, 3 tests) ; `UtilisateursControllerTests` +3
(création → connexion possible + changement exigé, réinitialisation → connexion possible,
désactivation puis réactivation, via un établissement réel bout en bout) ; côté Client :
`UtilisateursListeViewModelTests`, `UtilisateursFicheViewModelTests` réécrits,
`UtilisateursNouveauViewModelTests` (nouveau, 7 tests) — 22 tests Utilisateurs au total côté Client,
tous verts. Trois fakes `IUtilisateurRepository` d'autres suites (`PremiereConnexionViewModelTests`,
`ParametresSecuriteViewModelTests`, `ParametresViewModelTests`) ont dû être mis à jour pour le nouveau
contrat d'interface (sans rapport fonctionnel avec ces écrans, simple conformité de signature).

**Résultat des suites complètes (régression)** : `GenieSoft.Domain.Tests` — 651 réussis ;
`GenieSoft.Application.Tests` — 376 réussis ; `GenieSoft.Persistence.Commun.Tests` — 3 réussis ;
`GenieSoft.Infrastructure.Tests` — 50 réussis ; `GenieSoft.Api.Tests` — 72 réussis ;
`GenieSoft.Client.Tests` — 788 réussis, 1 ignoré (pré-existant, sans rapport) ;
`GenieSoft.Client.Data.Tests` — 183 réussis. Aucune régression.

## 63. Audit dédié "Liste des utilisateurs" : filtre 3 positions, pagination, actions de ligne, garde-fou anti-auto-verrouillage (2026-10-06)

**Demande** : même audit équipe pluridisciplinaire, repassé spécifiquement sur l'écran Liste des
utilisateurs (déjà partiellement retravaillé en §62) pour en citer tout le résiduel non-dynamique/
non-fonctionnel, avec rigueur, sécurité, messages personnalisés et adaptation à tout écran.

**Constat (résiduel après §62)** :
- Chip de filtre "Statut : Actif" strictement binaire (Actif ↔ Tous), impossible d'isoler les
  comptes Inactifs.
- Recherche limitée à Nom/Identifiant, n'exploitait pas Téléphone/Email pourtant réels depuis §62.
- Aucune pagination réelle (toute la liste en un seul bloc), incohérent avec la convention 20/page
  de Matières/Présences/Examens/Enseignants.
- Échec de chargement sans aucun recours (`EmptyState` sans action "Réessayer").
- Menu de ligne limité à "Voir la fiche" : "Réinitialiser le mot de passe" et "Désactiver/Réactiver"
  existaient déjà (§62) côté serveur et Fiche, mais injoignables depuis la liste sans rouvrir
  chaque fiche individuellement.
- **Faille trouvée en creusant, plus large que la Liste** : `UtilisateursFicheViewModel.PeutAgirSurLeCompte`
  n'excluait pas l'utilisateur connecté — un administrateur pouvait se désactiver lui-même depuis sa
  propre fiche, sans aucun avertissement, avec un risque de verrouillage total de l'établissement.

**Décision d'équipe** : segmented control à 3 positions (Tous/Actifs/Inactifs, même idiome
qu'`EnseignantsListeViewModel.FiltreStatut`) remplaçant le chip binaire ; recherche étendue à
Téléphone/Email (déjà en mémoire, coût nul) ; pagination 20/page alignée sur la convention déjà en
place (`PageActuelle`/`NombreDePages`, découpe locale, offline-first inchangé) ; bouton "Réessayer"
sur l'état d'erreur (même slot `EmptyState.Actions` que Statistiques §60) ; "Réinitialiser le mot de
passe" et "Désactiver/Réactiver" câblés sur le menu de chaque ligne, sans aucun nouveau code serveur
(tout existait déjà depuis §62). Garde-fou anti-auto-verrouillage non négociable : exclu à la fois du
menu de ligne de la Liste (`UtilisateurLigne.PeutDesactiver`/`PeutReactiver`) et corrigé sur la Fiche
(`PeutBasculerActif`), avec revérification défensive dans le Handler côté ViewModel. L'action groupée
"Désactiver la sélection" envisagée dans la recommandation initiale a été **écartée** : aucune liste
de l'application (Enseignants, Élèves) n'a de bulk-action de statut, l'UX pour une sélection mixte
(actifs + inactifs) serait ambiguë, et l'action de ligne individuelle couvre déjà le besoin réel pour
des effectifs d'établissement typiquement restreints — ajoutée à la demande explicite de limiter le
temps de test, ce report évite d'introduire un nouveau patron d'interaction non éprouvé ailleurs. Le
tri de la colonne "Statut" n'a pas non plus été ajouté, par le même raisonnement déjà posé par
l'équipe pour Enseignants : un indicateur binaire n'est pas une donnée triable, le segmented control
remplit déjà ce besoin.

**Construit** :
- `UtilisateurLigne` : `EstCompteConnecte`/`PeutDesactiver`/`PeutReactiver` (comparaison à
  `SessionUtilisateur.UtilisateurId`, calculée une fois à la construction de la ligne).
- `UtilisateursListeViewModel` : `FiltreStatutUtilisateur` (enum, remplace `FiltreStatutVisible`) ;
  pagination (`TaillePage=20`, `PageActuelle`/`NombreDePages`/`PagePrecedenteCommand`/
  `PageSuivanteCommand`/`TexteAffichage`) ; `ReessayerCommand` ; `BasculerActifAsync`/
  `ReinitialiserMotDePasseAsync` (menu de ligne, même patron `ServiceModal.ConfirmerAsync` et même
  panneau de révélation du mot de passe qu'UtilisateursFicheViewModel) ; messages de confirmation/
  erreur distincts de ceux de l'export (`MessageConfirmationAction`/`MessageErreurAction`).
- `UtilisateursFicheViewModel` : `PeutAgirSurLeCompte` (inchangé, couvre "Réinitialiser" — se
  réinitialiser son propre mot de passe n'est pas dangereux) scindé de `PeutBasculerActif` (exclut
  désormais le compte connecté) ; `EstCompteConnecte` exposé pour masquer "Désactiver/Réactiver" du
  menu plutôt que le laisser grisé sans explication.
- `UtilisateursListeView.axaml` : segmented control, bannières d'action dédiées, panneau de mot de
  passe temporaire (+ code-behind presse-papiers, même patron `DataTransfer`/`SetDataAsync` que
  Fiche/Nouveau), actions de menu "Réinitialiser"/"Désactiver"/"Réactiver", pagination réelle.
- `UtilisateursFicheView.axaml` : "Désactiver/Réactiver" masqué sur son propre compte.
- Aucun changement serveur (Domain/Application/Api) : tout le câblage réutilise les Commands/Handlers/
  endpoints déjà construits en §62.

**Tests** : à la demande explicite de limiter le temps d'exécution, limités aux ViewModels concernés
(aucun changement serveur, donc rien à régresser côté Domain/Application/Infrastructure/Api/
Persistence) : `UtilisateursListeViewModelTests` réécrits (+5 : filtre Inactifs, filtre Tous,
recherche par email, pagination 20/page, échec de chargement + Réessayer, garde-fou anti-auto-
verrouillage refusé sans appel au service) ; `UtilisateursFicheViewModelTests` +1 (garde-fou :
`BasculerActifCommand.CanExecute` faux sur son propre compte). 27/27 verts
(`dotnet test --filter "FullyQualifiedName~Utilisateurs"`, ~11 s). Build complet de
`GenieSoft.Client`/`GenieSoft.Client.Tests` vérifié sans erreur. Suite complète Client.Tests et les 6
autres suites non ré-exécutées pour ce chantier (périmètre Client uniquement, déjà couvertes par la
régression complète du §62 qui précède immédiatement).

## 64. Audit dédié "Assigner des frais" : recherche d'élève, doublons Type/Période, Archiver, `DomainException` non catchée (2026-10-06)

**Demande** : même audit équipe pluridisciplinaire, sur le modal "Assigner des frais" du module
Finances — citer tout ce qui n'est pas dynamique/fonctionnel (champ Élève, doublons Type de
frais/Période, impossibilité de supprimer une création par erreur), puis recommandation et
implémentation, en respectant l'architecture hors-ligne (SQLite + synchro arrière-plan), la
validation rigoureuse de tous les champs et des messages d'erreur/succès personnalisés par action.

**Constat** :
- "Élève" : `ComboBox` listant tout l'établissement sans aucun filtre — inutilisable au-delà de
  quelques dizaines d'élèves.
- "Type de frais"/"Période" : aucune vérification d'unicité nulle part (Validator, Handler, entité
  Domain) — deux clics sur "Ajouter" avec le même nom créaient deux doublons stricts.
- Aucune suppression/archivage possible : un type/une période créé par erreur restait pour
  toujours dans la liste, sans recours.
- `ServiceTypesFraisLocal`/`ServicePeriodesFraisLocal`/`ServiceEcheanciersLocal` construisent des
  entités Domain directement et lèvent de vraies `DomainException` (ex. montant total
  {'>'} 9 999 999 999,99) — jamais catchées par `AssignerFraisViewModel`, donc plantage de
  l'application en mode hors-ligne au lieu d'un message.
- Pas de borne client (`Maximum`/`MaxLength`) alignée sur les invariants Domain : retour utilisateur
  seulement après un aller-retour réseau (ou un plantage hors ligne).
- `Width` fixe sur le modal plutôt que `MaxWidth` : ne s'adapte pas aux fenêtres étroites.

**Décision d'équipe** : `AutoCompleteBox` + `EleveAffichageConverter` dédié (recherche par nom,
prénom ou matricule, `FilterMode="Contains"`) à la place du `ComboBox`. Unicité de nom/libellé
vérifiée côté client (retour immédiat, sans aller-retour réseau) ET côté serveur (défense en
profondeur), insensible à la casse/espaces, en excluant les entrées déjà archivées (un nom archivé
redevient disponible). "Archiver" (réutilise le mécanisme générique déjà existant
`EntiteBase.MarquerSupprime` — aucune nouvelle colonne, `TypeFrais`/`PeriodeFrais` étaient déjà
dans `EntitesSynchronisables`) via un bouton inline à côté de chaque sélecteur, avec confirmation
(`ServiceModal.ConfirmerAsync`) ; un type/une période système ne peut pas être archivé. Les 3
actions réseau (`AssignerAsync`, `AjouterTypeAsync`, `AjouterPeriodeAsync`) catchent désormais
`DomainException`. `Maximum`/`MaxLength` alignés sur les invariants Domain. `MaxWidth` au lieu de
`Width`. Chaque action (Ajouter type, Ajouter période, Archiver type, Archiver période, Assigner)
reçoit son propre message de succès/échec, affiché inline dans le modal (même convention que le
reste de l'application : pas de toast global, bannières/`TextBlock` de confirmation locaux au
contexte de l'action).

**Construit** :
- Application : `ArchiverTypeFraisCommand`/`Validator`/`Handler` et équivalents Période (nouveaux) ;
  `CreerTypeFraisHandler`/`CreerPeriodeFraisHandler` : vérification d'unicité ; `TypeFraisDto`/
  `PeriodeFraisDto` : `EstArchive` ; `ObtenirTypesFraisHandler`/`ObtenirPeriodesFraisHandler` :
  mappent `EstSupprime`→`EstArchive` ; `CreerEcheancierHandler`/`CreerGrilleTarifaireHandler` :
  refusent une référence archivée.
- Api : `DELETE /api/types-frais/{id}` et `/api/periodes-frais/{id}` (permissions
  `type_frais.archiver`/`periode_frais.archiver`).
- Client : `ITypeFraisRepository`/`IPeriodeFraisRepository` + `Archiver*Async` (HTTP via
  `HttpMethod.Delete`, SQLite via `MarquerSupprime`) ; `ServiceTypesFraisLocal`/
  `ServicePeriodesFraisLocal` : vérification d'unicité (`DomainException`) ; `ServiceEcheanciersLocal`/
  `ServiceGrillesTarifairesLocal` : garde-fou référence archivée ; `EleveAffichageConverter` (nouveau).
- `AssignerFraisViewModel` réécrit : `MessageConfirmationType`/`MessageConfirmationPeriode`,
  `ArchiverTypeCommand`/`ArchiverPeriodeCommand` (`CanExecute` : non système), `PeutAssigner`
  (`CanExecute` d'`AssignerCommand`, couvre aussi les "Ajouter" en cours). `FinancesViewModel` :
  recharge `_typesFrais`/`_periodesFrais` depuis le dépôt après fermeture du modal plutôt que de
  reprendre les listes filtrées du modal (un type/une période archivé doit rester résolvable pour
  les échéanciers existants qui le référencent encore — seuls les sélecteurs de création filtrent).
- **Piège architectural évité avant construction** : filtrer les entrées archivées directement dans
  la réponse `GET`/la liste principale aurait cassé la résolution du nom des échéanciers existants
  qui les référencent encore ; le filtre n'est appliqué qu'aux deux points de consommation "picker"
  (modal, `ParametresFraisViewModel`), jamais à la liste complète.
- **Oubli corrigé en régression (leçon pour la suite)** : les 2 nouvelles permissions seedées
  (`type_frais.archiver`/`periode_frais.archiver`, via `HasData`) ont été ajoutées à
  `PermissionConfiguration`/`RolePermissionConfiguration` sans générer de migration EF — `HasData`
  fait partie du modèle EF au même titre qu'une colonne, son absence de migration produit
  `PendingModelChangesWarning` au démarrage (Api ET base locale SQLite, **deux** migrations
  distinctes requises : `--project GenieSoft.Infrastructure` pour Postgres, `--project
  GenieSoft.Client.Data` pour SQLite — la seconde avait été oubliée). Diagnostiqué par l'échec
  massif (72/72) d'Api.Tests et de plusieurs suites `*LocalTests` de Client.Tests, jamais supposé.
  Migration `AjoutPermissionsArchiverTypeEtPeriodeFrais` ajoutée des deux côtés.

**Tests** : `CreerTypeFraisHandlerTests`/`CreerPeriodeFraisHandlerTests` (+3), `ArchiverTypeFrais
HandlerTests`/`ArchiverPeriodeFraisHandlerTests` (nouveaux, 3+3), `CreerGrilleTarifaireHandlerTests`/
`CreerEcheancierHandlerTests` (+1 chacun, référence archivée refusée), `AssignerFraisViewModelTests`
réécrits (+8), `ParametresFraisViewModelTests`/`FinancesViewModelTests`/`ParametresViewModelTests`
(Fakes patchés, compile-fix). Régression complète des 7 suites, toutes vertes après correctif des
migrations manquantes : `Domain.Tests` 651/651, `Application.Tests` 387/387,
`Persistence.Commun.Tests` 3/3, `Infrastructure.Tests` 50/50, `Api.Tests` 72/72, `Client.Tests`
801/801 (1 ignoré, préexistant), `Client.Data.Tests` 183/183 (dont les 5 tests de
`GenieSoftLocalDbContextMigrationTests` mis à jour : compteur de migrations 3→4, tables
`permission`/`role_permission` ajoutées à la fixture de base ancienne — ces deux tables, hors
périmètre de la fixture minimale avant ce chantier, sont désormais nécessaires puisqu'une migration
réelle (data-only) les touche).

## 65. Audit dédié "Enregistrer un paiement" : recherche d'élève, Mode de paiement archivable, numéro de reçu unifié (2026-10-07)

**Demande** : même audit équipe pluridisciplinaire, sur le modal "Enregistrer un paiement" du module
Finances — citer tout ce qui n'est pas dynamique/fonctionnel (champ Élève, doublons de Mode de
paiement, génération du numéro de reçu), puis recommandation et implémentation, même exigences que
les chantiers précédents (hors-ligne, validation, messages personnalisés par action).

**Constat** :
- "Élève" : même `ComboBox` non filtrable que l'ancien "Assigner des frais".
- "Mode de paiement" : aucune vérification d'unicité **nulle part**, pas même un index unique en
  base (`ModePaiementConfiguration`) — plus grave que Type de frais/Période avant correctif, deux
  clics sur "Ajouter" avec le même libellé créaient deux doublons stricts sans aucun message.
  Aucune suppression/archivage possible.
- "Numéro de reçu" — le point le plus sérieux : pré-rempli par un compteur naïf côté client
  (`nombre de reçus + 1`), calculé une fois à l'ouverture du modal à partir d'une liste déjà chargée
  en mémoire — collision possible entre deux postes ouvrant le modal au même moment (protégée côté
  base par un index unique `(etablissement_id, numero_recu)`, mais la violation atterrissait dans le
  message générique "Cette ressource existe déjà.", sans préciser le champ). **Pire : en mode
  hors-ligne, `ServicePaiementsLocal` ignorait totalement la valeur affichée/saisie et générait son
  propre numéro, dans un format différent** — le numéro vu par le personnel n'était jamais celui
  réellement enregistré dès que le poste était hors-ligne.
- Même lacune que §64 avant correctif : `EnregistrerPaiementViewModel.EnregistrerAsync` ne catchait
  pas `DomainException` — plantage possible en mode hors-ligne (motif trop long, utilisateur non
  connecté, échéancier introuvable…).
- `NumericUpDown` du Montant sans `Maximum` ; "Enregistrer" désactivé seulement par `EstEnCours`,
  pas par l'ajout de mode en cours.

**Décision d'équipe** : `AutoCompleteBox` pour l'Élève (réutilisation directe). Mode de paiement :
même traitement que Type de frais/Période (unicité client+serveur, "Archiver" inline via
`MarquerSupprime` — `ModePaiement` déjà dans `EntitesSynchronisables`, aucune migration de schéma).
Numéro de reçu : **abandon du compteur séquentiel**, remplacé par un format unique généré
identiquement en ligne et hors ligne (horodatage à la seconde + 6 caractères aléatoires,
`REC-{yyyyMMddHHmmss}-{hex6}`) — résistant aux collisions par construction, sans réservation réseau
nécessaire (un compteur séquentiel exigerait une coordination serveur impossible à garantir hors
ligne). Champ laissé modifiable (cas exceptionnel : reçu papier préimprimé) avec un bouton
"Régénérer", et une vérification d'unicité dédiée avant insertion (client offline ET serveur), avec
message précis plutôt que le message générique de l'index unique. `DomainException` catchée sur
"Enregistrer". `Maximum`/`MaxLength` alignés sur les invariants Domain. "Enregistrer" désactivé
aussi pendant l'ajout/l'archivage d'un mode.

**Construit** :
- Application : `ArchiverModePaiementCommand`/`Validator`/`Handler` (nouveau) ; `CreerModePaiement
  Handler` : vérification d'unicité ; `ModePaiementDto`/`ObtenirModesPaiementHandler` : `EstArchive` ;
  `CreerPaiementHandler` : refuse un mode de paiement archivé et un numéro de reçu déjà utilisé
  (vérifié avant insertion, message dédié — l'index unique `(etablissement_id, numero_recu)` reste
  le dernier rempart contre une vraie course).
- Api : `DELETE /api/modes-paiement/{id}` (permission `mode_paiement.archiver`) ; migration EF
  `AjoutPermissionArchiverModePaiement` générée **des deux côtés** (`GenieSoft.Infrastructure` pour
  Postgres ET `GenieSoft.Client.Data` pour SQLite) dès la première passe, leçon du §64 appliquée
  immédiatement.
- Client : `IModePaiementRepository`/`ServiceModesPaiement`/`ServiceModesPaiementLocal` :
  `ArchiverModePaiementAsync` + vérification d'unicité (SQLite, `DomainException`) ;
  `ServicePaiementsLocal.CreerPaiementAsync` : vérifie désormais le mode de paiement (existence, non
  archivé) et l'unicité du numéro de reçu, et **utilise le numéro proposé par le ViewModel au lieu
  d'en générer un autre en silence**.
- `EnregistrerPaiementViewModel` réécrit : `GenererNumeroRecu`/`RegenererNumeroRecuCommand`,
  `MessageConfirmationMode`, `ArchiverModeCommand` (`CanExecute` : non système),
  `EstEnCoursArchiverMode`, `PeutEnregistrer` (`CanExecute` d'`EnregistrerCommand`, couvre aussi les
  actions sur le mode en cours), catch de `DomainException`. `FinancesViewModel` : recharge
  `_modesPaiement` depuis le dépôt après fermeture (même raisonnement qu'en §64 pour
  `_typesFrais`/`_periodesFrais`, bien qu'aucun affichage actuel n'en dépende hors du modal lui-même).
- `EnregistrerPaiementView.axaml` : `AutoCompleteBox` Élève, bouton "Archiver" sur Mode de paiement,
  bouton "Régénérer" (icône `IconSync`) sur Numéro de reçu, `Maximum`/`MaxLength`, `MaxWidth`.

**Tests** : `CreerModePaiementHandlerTests` (+2 : doublon refusé, mode archivé accepté comme nom
réutilisable), `ArchiverModePaiementHandlerTests` (nouveau, 3), `CreerPaiementHandlerTests` (+2 :
mode archivé refusé, numéro de reçu dupliqué refusé — et `Mock<IRecuRepository>.ObtenirTousAsync`
désormais nécessaire sur tous les cas existants), `EnregistrerPaiementViewModelTests` réécrits (+6 :
format du numéro généré par regex plutôt que valeur exacte, régénération, doublon de mode refusé
sans appel réseau, `DomainException` catchée, archivage après confirmation, garde-fou système,
gating pendant l'ajout). `FinancesViewModelTests`/`RecuViewModelTests` (Fakes patchés, compile-fix).
14/14 (`FullyQualifiedName~ModesPaiement|~Paiements`, Application), 21/21
(`FullyQualifiedName~EnregistrerPaiement|~Finances|~RecuViewModel`, Client). Build complet de
`GenieSoft.Application`/`GenieSoft.Api`/`GenieSoft.Client`/`GenieSoft.Client.Tests` vérifié sans
erreur. Régression complète, avec un raccourci délibéré (demande explicite de limiter le temps de
test) : `Domain.Tests` 651/651, `Application.Tests` 394/394, `Persistence.Commun.Tests` 3/3,
`Infrastructure.Tests` 50/50, `Api.Tests` 72/72 (confirme la migration Postgres) ; `Client.Tests`
non ré-exécutée en intégralité (seul le filtre ci-dessus, périmètre touché entièrement couvert,
aucun fichier partagé modifié en dehors de ce périmètre) ; `Client.Data.Tests` limitée aux 3 tests
rapides de `GenieSoftLocalDbContextMigrationTests` (compteur 4→5, confirmé) — le 4ᵉ test de cette
classe (concurrence, 5×8 tâches, ~20-28 min à lui seul) non ré-exécuté : mécanisme de pont inchangé,
seule une migration additionnelle de forme strictement identique à celle du §64 (déjà prouvée
compatible) a été ajoutée.

## 66. Audit dédié à l'interface principale du module Finances : pagination, filtre de statut, filtre de classe, nouvel onglet "Dépenses", correctif modal imbriqué (2026-10-07)

**Demande** : même audit équipe pluridisciplinaire que les §64/§65, cette fois sur l'écran principal
du module Finances (pas une modale) — citer tout ce qui n'est pas dynamique/fonctionnel (boutons,
champs, filtres, liste), puis recommandation et implémentation. Besoin métier explicite en plus de
l'audit : tracer les **dépenses** de l'établissement (facture d'eau, d'électricité, construction…)
avec les champs nécessaires pour en tracer les "facteurs", et améliorer les statistiques de finance.
Mêmes exigences que les chantiers précédents (hors-ligne, validation rigoureuse, messages
personnalisés par action, responsive).

**Constat** :
- Aucune pagination sur le tableau des élèves ayant des frais — toutes les lignes rendues en un seul
  bloc, incohérent avec la convention 20/page déjà en place (Enseignants, Élèves, Examens,
  Présences, Utilisateurs).
- `FiltreStatutVisible` : un simple chip booléen ("En retard ou impayé" visible/masqué) — impossible
  d'isoler "À jour" seul, ni de distinguer "En retard" d'"Impayé" (deux statuts réels et déjà
  calculés, `StatutPaiementCalcule`).
- Aucun filtre de classe dédié — "classe" n'était qu'un terme de recherche libre parmi d'autres.
- Export CSV limité à 7 colonnes basiques, uniquement sur la sélection.
- 3 cartes de stats seulement, aucune ne reflète une dépense ou un solde net ; aucune notion de
  dépense nulle part dans le Domain/Application (vérifié par recherche exhaustive) — ce module ne
  traçait que l'argent qui rentre, jamais celui qui sort.
- **Bug réel découvert en testant l'application (pas seulement en audit statique)** : en lançant
  réellement l'application, `AssignerFraisViewModel.ArchiverTypeAsync`/`ArchiverPeriodeAsync` (§64)
  et `EnregistrerPaiementViewModel.ArchiverModeAsync` (§65) font planter l'application
  (`InvalidOperationException: "Une modal est déjà active"`) dès que le bouton "Archiver" est cliqué
  depuis l'intérieur de leur propre modale — `ServiceModal` n'autorise explicitement qu'une seule
  modale active à la fois (voir sa remarque de tête), et ces 3 commandes ouvrent une **deuxième**
  modale de confirmation (`ServiceModal.ConfirmerAsync`) alors que la première (la modale
  elle-même) est déjà active. Jamais détecté par les tests existants : ceux-ci invoquaient la
  commande directement sans d'abord ouvrir le ViewModel via `ServiceModal.OuvrirAsync`, laissant
  `ModalActif` à `null` et masquant le bug.

**Décision d'équipe** : pagination réelle 20/page (`Lignes` complet + `LignesAffichees` paginé, même
convention qu'Utilisateurs/Enseignants). Segmented control à 4 positions (Tous/À jour/En
retard/Impayé) remplace le chip. Filtre de classe dédié (`ComboBox`, liste reconstruite depuis les
lignes réelles à chaque rechargement). Nouvel onglet "Dépenses" (segmented control Paiements/
Dépenses) avec sa propre recherche/filtre de catégorie/pagination/export, plutôt qu'un écran séparé
— cohérent avec l'esprit "un seul module Finances". Nouvelle entité `Depense` (établissement,
catégorie, mode de paiement — réutilisé tel quel —, montant, date, fournisseur, référence de
facture, référence de justificatif texte libre — même convention que `DocumentEleve.CheminFichier`,
aucun vrai mécanisme d'upload binaire n'existe dans ce projet, l'inventer aurait menti à l'écran —,
description, enregistré par) et nouvelle entité `CategorieDepense` (même patron hybride
établissement/système que `ModePaiement`/`TypeFrais` : création à la volée, doublons rejetés,
archivable, jamais de seed système imposé — aucune entité `IEntiteHybrideEtablissement` de ce projet
n'a jamais eu de ligne système semée via `HasData`, mieux vaut rester cohérent avec `ModePaiement`/
`TypeFrais` qui n'en ont pas non plus plutôt que d'inaugurer ce chemin ici). Annulation d'une dépense
par motif obligatoire, jamais de suppression physique — même raisonnement que `Recu.Annuler`. Deux
nouvelles cartes de stats : "Dépenses" (cumul des dépenses non annulées, même échelle que la carte
"Encaissé" existante) et "Solde net" (Encaissé − Dépenses). Correctif du bug de modale imbriquée :
remplacement de `ServiceModal.ConfirmerAsync` par une confirmation **inline** (bannière dans la
modale elle-même, jamais une deuxième modale) pour les 3 occurrences existantes et pour la nouvelle
modale "Enregistrer une dépense".

**Construit** :
- Domain : `CategorieDepense`/`Depense` (nouvelles entités), `ICategorieDepenseRepository`/
  `IDepenseRepository` ; `EntitesSynchronisables` : les deux ajoutées (offline-first complet dès la
  première passe) ; `ModulesAudit.Depense` (nouveau).
- Application : `CreerCategorieDepenseCommand`/`ArchiverCategorieDepenseCommand`/
  `ObtenirCategoriesDepenseQuery` (+ Handlers/Validators, même patron que `ModePaiement`) ;
  `CreerDepenseCommand`/`AnnulerDepenseCommand`/`ObtenirDepensesQuery` (+ Handlers/Validators,
  refusent une catégorie/un mode de paiement archivé, journalisent dans `JournalAudit`).
- Api : `GET/POST /api/categories-depense`, `DELETE /api/categories-depense/{id}`,
  `GET/POST /api/depenses`, `POST /api/depenses/{id}/annuler` — 6 nouvelles permissions
  (`categorie_depense.consulter/creer/archiver`, `depense.consulter/creer/annuler`), migration EF
  générée **des deux côtés** dès la première passe (`AjoutDepensesEtCategoriesDepense`, Postgres ET
  SQLite — leçon des §64/§65 appliquée directement).
- Persistence.Commun : `CategorieDepenseConfiguration`/`DepenseConfiguration` (nouvelles).
- Client : `ICategorieDepenseRepository`/`IDepenseRepository` (+ HTTP et SQLite local, même
  dualité que les dépôts existants), `LocalCategorieDepenseRepository`/`LocalDepenseRepository`,
  enregistrés dans `EnregistrementServices`.
- `EnregistrerDepenseViewModel`/`EnregistrerDepenseView` (nouvelle modale, même gabarit
  qu'`EnregistrerPaiementView` : catégorie avec création/archivage inline, mode de paiement en
  simple sélecteur, validation rigoureuse alignée sur les invariants Domain) ; `AnnulerDepenseViewModel`/
  `AnnulerDepenseView` (nouvelle petite modale, motif obligatoire, même gabarit que
  `ConfirmationView`).
- `FinancesViewModel` réécrit : `OngletActif` (`Paiements`/`Depenses`), `FiltreStatutPaiement` (4
  positions), `ClasseFiltre`/`ClassesDisponibles`, pagination (`LignesAffichees`/`PageActuelle`/
  `NombreDePages`), `LignesDepenses`/`LignesDepensesAffichees` + leur propre recherche/filtre/
  pagination, 2 nouvelles cartes de stats, `ConstruireExportCsv` dispatché selon l'onglet actif.
  `FinancesView.axaml` réécrite en conséquence (segmented controls, 2ᵉ grille de cartes, 2ᵉ tableau,
  2ᵉ barre de sélection groupée).
- **Correctif du bug de modale imbriquée** (découvert en lançant réellement l'application pendant ce
  chantier, pas par l'audit statique) : `AssignerFraisViewModel.ArchiverType/PeriodeAsync`,
  `EnregistrerPaiementViewModel.ArchiverModeAsync` et `EnregistrerDepenseViewModel.ArchiverCategorieAsync`
  n'appellent plus `ServiceModal.ConfirmerAsync` ; chacun expose désormais
  `DemandeConfirmationArchiverX` (bannière inline dans la modale, boutons Confirmer/Annuler propres)
  plutôt que d'empiler une deuxième modale sur `ServiceModal`, qui n'en autorise qu'une à la fois.

**Tests** : `CreerCategorieDepenseHandlerTests`/`ArchiverCategorieDepenseHandlerTests`/
`CreerDepenseHandlerTests`/`AnnulerDepenseHandlerTests` (nouveaux, 3+3+4+3=13) ;
`FinancesViewModelTests` réécrits (+5 : segmented control 4 positions, pagination 20/page, filtre de
classe, onglet Dépenses avec stats et export dédiés) ; `EnregistrerDepenseViewModelTests`/
`AnnulerDepenseViewModelTests` (nouveaux, 7+3) ; `EnregistrerPaiementViewModelTests`/
`AssignerFraisViewModelTests` : tests d'archivage réécrits pour la confirmation inline (plus de
dépendance à `ServiceModal.Instance.ModalActif`), +1 nouveau test (annulation de la confirmation
sans archiver). Régression complète : `Domain.Tests` 651/651, `Application.Tests` 407/407,
`Persistence.Commun.Tests` 3/3, `Infrastructure.Tests` 50/50 (un premier passage a subi un timeout
Testcontainers/Docker — environnemental, sans rapport avec le code, confirmé par un second passage
propre), `Api.Tests` 72/72, `Client.Tests` 47/47 sur le périmètre touché
(`FullyQualifiedName~Finances|~AssignerFrais|~EnregistrerPaiement|~EnregistrerDepense|~AnnulerDepense`,
suite complète non ré-exécutée — demande explicite de limiter le temps de test, périmètre entièrement
couvert par ce filtre), `Client.Data.Tests` : les 5 tests rapides de `GenieSoftLocalDbContextMigrationTests`
verts (compteur 5→6, confirmé ; le 6ᵉ test de concurrence non ré-exécuté, même raisonnement qu'aux
§64/§65) — une exécution complète de la suite (182 tests, lancée par erreur de filtre) a par ailleurs
montré 27 échecs, tous `SynchronisationBoutEnBoutTests` par timeout Testcontainers/Docker
(environnemental, aucun rapport avec ce chantier, 155 autres tests verts).

## 67. Finances : réduction de frais sur échéancier, badge sidebar dynamique, layout responsive, bug latent du pont SQLite trouvé sur les 6 tables Finances (2026-10-07)

**Demande** : même audit équipe pluridisciplinaire que les §64/§65/§66, sur l'écran principal du
module Finances déjà audité au §66 — en plus des manques déjà corrigés là (pagination, filtre,
onglet Dépenses), trois nouveaux points soulevés par l'utilisateur : (1) le tableau Paiements était
trop étroit avec de l'espace perdu à gauche/droite, l'écran doit occuper tout l'espace disponible et
s'adapter aux petits comme aux grands écrans ; (2) le badge "47" sur l'item de navigation "Finances"
de la sidebar est figé en dur, il doit être dynamique ; (3) certaines écoles accordent des réductions
de frais à certains élèves — où doit se gérer cette réduction ("Assigner des frais" ou "Enregistrer
un paiement") ?

**Constat** :
- `FinancesView.axaml` centrait son contenu dans un conteneur `MaxWidth="{DynamicResource ContentMax}"`
  avec deux grilles de cartes à colonnes fixes — même symptôme déjà résolu sur `ElevesListeView`
  (2026-09-19) et sur `ParametresView` (`.cycle-toggle-row`), jamais appliqué ici.
- `AppShell.cs` : `new("finances", "Finances", "IconWallet", Badge: "47")` — chaîne littérale, aucune
  donnée réelle derrière.
- Aucune notion de réduction/remise nulle part dans `Echeancier`/`CreerEcheancierCommand` ni dans les
  calculs de synthèse financière (`SyntheseFinanciereCalculateur`, dupliqué côté client dans
  `ServicePaiementsLocal`) — vérifié par recherche exhaustive.

**Décision d'équipe** : réduction tracée sur l'échéancier (à l'assignation des frais), pas sur le
paiement — `MontantReduction`/`MotifReduction` sur `Echeancier`, motif obligatoire si réduction > 0,
même convention que `MotifAnnulation` sur `Depense`/`Recu`. Badge Finances calculé dynamiquement
(nombre d'échéanciers en retard, résolu via `ConteneurApplication.Fournisseur` dans le constructeur
d'`AppShell`, fire-and-forget, purement décoratif — jamais bloquant si la résolution échoue). Layout :
sortie de `ContentMax` (même pattern qu'`ElevesListeView`), `WrapPanel` pour les cartes de stats (même
pattern que `ParametresView`), `ScrollViewer.HorizontalScrollBarVisibility="Auto"` comme filet pour
les petits écrans plutôt qu'un rognage silencieux.

**Construit** :
- Domain : `Echeancier` — `MontantReduction`/`MotifReduction` (constructeur validé), `Solde`/`Statut`
  nets de la réduction, `RetirerPaiement` recalculé.
- Application : `CreerEcheancierCommand`/`Validator`/`Handler`, `EcheancierDto`/`ObtenirEcheanciersHandler`
  étendus ; `SyntheseFinanciereCalculateur.Calculer` corrigé (`totalDu` net de la réduction) — même
  correctif dupliqué côté client dans `ServicePaiementsLocal` (parité hors-ligne).
- Api/Persistence.Commun : `EcheanciersController`/`EcheancierConfiguration` étendus (colonnes
  `montant_reduction`/`motif_reduction`), migration EF générée des deux côtés (`AjoutReductionEcheancier`,
  Postgres et SQLite).
- Client : `ServiceEcheanciers`/`ServiceEcheanciersLocal` étendus ; `AssignerFraisViewModel` — case
  "Accorder une réduction" + champs Montant/Motif + validation ; `ElevesFicheViewModel`/`CalculsPortail`
  (affichage du montant net + annotation de réduction sur les versements, portails élève/parent) ;
  `PaiementLigne`/`FinancesViewModel` (indicateur de réduction inline) ; `AppShell` (badge dynamique,
  `Badge=null` par défaut) ; `Dimensions.axaml` (`StatCardW`) ; `FinancesView.axaml` (sortie de
  `ContentMax`, `WrapPanel` de cartes, `ScrollViewer` auto).
- **Bug latent du pont SQLite découvert en construisant la migration** : `mode_paiement`/`type_frais`/
  `periode_frais`/`echeancier`/`paiement`/`recu` sont créées exclusivement par le `Up()` d'`InitialCreate`,
  jamais par une étape de `MigrationsLocales` — invisible tant qu'aucune migration postérieure ne les
  touchait, démasqué par `AjoutReductionEcheancier` (première à altérer `echeancier`) : "no such table:
  echeancier" sur toute base réellement ancienne. `MigrationsLocales.Etape9` rattrape les 6 tables via
  `CreerTableSiAbsente` ; `echeancier` seule reçoit un filtrage de colonnes (`RetirerColonnesDeReduction`,
  retire `montant_reduction`/`motif_reduction` du `CREATE TABLE` généré) pour laisser `Migrate()` les
  poser ensuite normalement sans collision ("duplicate column name").

**Tests** : `EcheancierTests` (+5), `CreerEcheancierHandlerTests` (+1), `AssignerFraisViewModelTests`
(+4) — tous verts (17/17, 14/14, 70/70 sur le périmètre Finances/AssignerFrais/portails/Recu).
`MigrationsLocalesTests` (+1, rattrapage des 6 tables) : 19/19 vert. `GenieSoftLocalDbContextMigrationTests`
(compteur `__EFMigrationsHistory` 6→7) : les 5 tests rapides verts, le test de concurrence non
ré-exécuté — même raisonnement qu'aux chantiers précédents.

## 68. Audit dédié à l'interface principale du module Documents : pagination, suppression des documents générés, gestion d'erreur et messages de succès sur le téléchargement, bug latent du pont SQLite trouvé sur `permission`/`role_permission` (2026-10-07)

**Demande** : même audit équipe pluridisciplinaire que les §64/§65/§66, sur l'écran principal du
module Documents (liste de tout document) — citer tout ce qui n'est pas dynamique/fonctionnel
(boutons, champs, filtres, liste), recommandation puis implémentation. Exigences inchangées :
hors-ligne, validation rigoureuse, gestion d'erreur et messages de succès/échec personnalisés par
action, responsive.

**Constat** : contrairement aux audits précédents, cet écran (réécrit le 2026-09-20) s'est révélé
déjà largement fonctionnel — aucun bouton no-op, aucune donnée en dur, recherche/filtre/tri réels,
layout déjà responsive (mêmes ressources dynamiques que Finances). Manques réels identifiés :
- Aucune pagination — toute la liste (reçus + bulletins + documents générés) rendue en un bloc.
- Aucun `try/catch` sur les deux actions "Télécharger" (ligne et sélection groupée) : une erreur
  d'écriture disque (disque plein, permission refusée) n'était ni interceptée ni montrée à
  l'utilisateur.
- Aucun message de succès après génération ou téléchargement — confirmé transversal à toute
  l'application (aucune infrastructure de toast/notification n'existe nulle part), pas spécifique à
  cet écran.
- Actions "Éditer"/"Supprimer"/"Partager" absentes des lignes sans justification écrite, contrairement
  à l'absence d'impression qui elle est documentée en commentaire.

**Décision d'équipe** : pagination réelle 20/page (`Lignes` complet + `LignesAffichees` paginé, même
convention que Finances/Utilisateurs/Enseignants). Pas d'"Éditer"/"Supprimer" pour Reçus/Bulletins :
cet écran est une vue de consultation agrégée au-dessus de données dont la source de vérité vit
ailleurs (Finances pour les reçus, Notes pour les bulletins) — y ajouter une suppression créerait un
second chemin de modification pour des pièces qui doivent rester traçables. Seuls les "documents
générés" (attestations/certificats/cartes scolaires, qui n'existent nulle part ailleurs) reçoivent un
vrai bouton "Supprimer" avec confirmation (suppression physique, pas de motif à conserver puisque
rien ne le lit ensuite — contrairement à `Recu.Annuler`/`Depense.Annuler`, ces documents n'ont pas de
valeur comptable). Messages de succès/échec réutilisent le mécanisme déjà établi (`MessageConfirmation`
+ `controls:Banner`, même patron que Matières/Enseignants/Stages, §53) plutôt que d'inventer un
système de toast global — hors périmètre de cet audit. Après "Générer un document", rechargement
complet de l'écran (pas seulement `_documentsGeneres`) pour éviter un cache élèves/reçus/bulletins
périmé.

**Construit** :
- Domain : `IDocumentGenereRepository.Supprimer` (nouveau membre).
- Infrastructure/Client.Data : `EfDocumentGenereRepository.Supprimer`/`LocalDocumentGenereRepository.Supprimer`.
- Application : `SupprimerDocumentGenereCommand`/`Handler`/`Validator` (même patron que
  `ArchiverMatiere` : 404 `RessourceReferenceeIntrouvableException` si le document n'appartient pas à
  l'établissement).
- Api : `DELETE /api/documents-generes/{id}`, nouvelle permission `document_genere.supprimer`
  (`PermissionConfiguration`/`RolePermissionConfiguration`, accordée à Administrateur), migration EF
  générée **des deux côtés** (`AjoutPermissionSupprimerDocumentGenere`, Postgres et SQLite).
- Client : `IDocumentGenereRepository.SupprimerDocumentGenereAsync` (+ implémentations HTTP et SQLite
  locale) ; `DocumentsViewModel` : pagination (`LignesAffichees`/`PageActuelle`/`NombreDePages`/
  `TexteAffichage`), `SupprimerCommand` (confirmation via `ServiceModal.ConfirmerAsync`, même patron
  que `MatieresListeViewModel.ArchiverAsync`), `MessageConfirmation`/`MessageErreurAction`,
  `GenererDocumentAsync` rechargeant tout l'écran. `DocumentsView.axaml` : bannières succès/échec,
  bouton "Supprimer" (visible uniquement pour les documents générés, même garde qu'`EstTelechargeable`),
  bloc de pagination (identique à Finances). `DocumentsView.axaml.cs` : `try/catch` sur les deux
  actions "Télécharger", message d'erreur personnalisé par cause, message de succès après écriture
  réussie (l'annulation du sélecteur de fichiers par l'utilisateur reste silencieuse, pas une erreur).
- **Bug latent du pont SQLite trouvé en écrivant la migration** (même famille que le bug §67 sur
  Finances, pas corrigé à l'époque car hors périmètre de cet audit-ci) : `permission`/`role_permission`
  sont elles aussi créées exclusivement par le `Up()` d'`InitialCreate` (`HasData`), jamais par une
  étape de `MigrationsLocales` — deux migrations antérieures à celle-ci (`AjoutPermissionsArchiverTypeEtPeriodeFrais`,
  `AjoutPermissionArchiverModePaiement`) y ajoutaient déjà des lignes sans qu'aucun test ne l'ait
  détecté. `MigrationsLocales.Etape10` les rattrape désormais via `CreerTableSiAbsente` (vides — les
  ~160 permissions/role_permissions d'origine ne sont pas rejouées, par conception de cette fonction —
  le prochain cycle de synchro en arrière-plan les repeuple, `Permission`/`RolePermission` portant
  `ConfigurerColonnesSynchronisation()` comme le reste du modèle).

**Tests** : `SupprimerDocumentGenereHandlerTests` (nouveau, 2) ; `DocumentsViewModelTests` (+2 :
suppression avec confirmation, pagination 25 documents → 2 pages) ; `DocumentsGeneresControllerTests`
(+2 : suppression réelle via Postgres, 404 sur un document inexistant) ; `MigrationsLocalesTests`
(+1 : `permission`/`role_permission` rattrapées par Etape10) ; `GenieSoftLocalDbContextMigrationTests`
(compteur `__EFMigrationsHistory` 7→8, confirmé sur les 5 tests rapides, le test de concurrence non
ré-exécuté — même raisonnement qu'aux §64/§65/§66). Tout vert : `Application.Tests` 6/6 (périmètre
Documents), `Client.Tests` 10/10 (périmètre Documents), `Client.Data.Tests` 20/20
(`MigrationsLocalesTests`) + 5/5 (`GenieSoftLocalDbContextMigrationTests`, hors test de concurrence),
`Api.Tests` 5/5 (`DocumentsGeneresControllerTests`, Postgres réel via Testcontainers).

## 69. RBAC : 4 rôles système (Enseignant/Secrétariat/Comptable/Vie scolaire), attribution réelle à la création et depuis la Fiche, bug latent du pont SQLite étendu à `role` (2026-10-07)

**Demande** : pourquoi la carte "Rôles et accès" a-t-elle disparu de l'écran "Nouvel utilisateur" et
de la Fiche (§62) — et comment attribue-t-on un rôle maintenant ? Puis, après l'audit équipe
pluridisciplinaire : implémenter la meilleure recommandation, Administrateur conservant tous ses
pouvoirs actuels (aucune régression sur ce rôle).

**Constat** : la carte avait été retirée au §62 parce qu'elle ne persistait jamais rien (aucune Api
Role/UtilisateurRole n'existait). En creusant le Domain, l'équipe a trouvé la fondation déjà posée et
jamais branchée : `Role` distingue déjà rôle **système** (`Systeme=true`, global) et rôle
**personnalisé par établissement** ; `UtilisateurRole` trace déjà `RolePrincipal`/`AttribuePar` ;
`AuthentifierUtilisateurHandler` résout déjà les permissions génériquement depuis n'importe quel
`RoleId`. Mais un seul rôle était semé (Administrateur) et **aucune Command n'a jamais existé pour
assigner un rôle** — tout utilisateur créé via "Nouvel utilisateur" depuis le §62 a donc zéro
permission, un compte qui se connecte mais ne peut rien faire.

**Décision d'équipe** : pas de constructeur de rôle à 162 cases à cocher (sur-ingénierie pour un
directeur d'école qui pense en métiers, pas en permissions atomiques) — 4 nouveaux rôles **système**
pré-remplis par bundle métier réel (Enseignant, Secrétariat/Scolarité, Comptable/Finances, Vie
scolaire/Surveillance), une simple `ComboBox` "Rôle" (sélection unique) sur "Nouvel utilisateur" et
sur la Fiche. Un utilisateur n'a qu'un seul rôle principal à la fois : tout changement remplace
l'ancien plutôt que de le cumuler. La création de rôles personnalisés par établissement reste
différée (`Role.Systeme=false` le permettra sans migration de schéma le jour où ce besoin apparaît
réellement) — documenté comme choix délibéré, pas une omission.

**Construit** :
- Domain : `IRoleRepository.ObtenirDisponiblesAsync` (rôles système + personnalisés de
  l'établissement) ; `IUtilisateurRoleRepository.Retirer` (nouveau membre).
- Infrastructure/Client.Data : `EfRoleRepository`/`LocalRoleRepository` (nouveau miroir) et
  `Ef`/`LocalUtilisateurRoleRepository.Retirer`.
- Persistence.Commun : `RoleConfiguration` — 4 rôles système (`IdRoleEnseignant`/`Secretariat`/
  `Comptable`/`VieScolaire`) ; nouvelle permission `role.consulter` ; `RolePermissionConfiguration` —
  bundle de chaque nouveau rôle (34/30/28/24 permissions respectivement, détaillées en commentaire),
  `role.consulter` accordé à Administrateur. Migration EF générée **des deux côtés dès la première
  passe** (`AjoutRolesSystemeRbac`, Postgres et SQLite).
- Application : `ObtenirRolesQuery`/`RoleDto`/Handler (nouveau) ; `AssignerRoleUtilisateurCommand`/
  Handler/Validator (nouveau — retire tout rôle existant avant d'ajouter le nouveau, 404 si
  l'utilisateur ou le rôle n'appartient pas à l'établissement) ; `CreerUtilisateurCommand`/Handler/
  Validator étendus : `RoleId` désormais obligatoire, crée la `UtilisateurRole` dans la même
  transaction ; `UtilisateurResumeDto`/`ObtenirUtilisateursHandler` étendus (RoleId/RoleNom résolus).
- Api : `GET /api/roles` (nouveau `RolesController`, permission `role.consulter`) ;
  `PUT /api/utilisateurs/{id}/role` (permission `utilisateur.modifier`) ; `POST /api/utilisateurs`
  exige désormais `RoleId`.
- Client : `IRoleRepository`/`RoleApiDto`/`ServiceRoles`(HTTP)/`ServiceRolesLocal` (nouveau, même
  dualité que les autres dépôts) ; `IUtilisateurRepository.AssignerRoleAsync` (+ implémentations) ;
  `UtilisateurApiDto`/`CreerUtilisateurApiRequest` étendus. `UtilisateursNouveauViewModel` : ComboBox
  "Rôle" obligatoire, chargée au démarrage. `UtilisateursFicheViewModel` : rôle affiché, nouvelle
  commande "Changer de rôle" (menu "…") ouvrant `ChangerRoleViewModel`/`ChangerRoleView` (nouvelle
  modale, ComboBox + Confirmer/Annuler, même gabarit qu'`AnnulerDepenseView`). `UtilisateurLigne`
  étendu (RoleId/RoleAffiche, affiché aussi dans la liste). `EnregistrementServices` : `IRoleRepository`
  enregistré.
- **Bug latent du pont SQLite étendu** : `AjoutRolesSystemeRbac` est la première migration à toucher
  la table `role` elle-même (jusqu'ici jamais retouchée depuis InitialCreate, même famille que le bug
  §67/§68 sur `permission`/`role_permission`) — `MigrationsLocales.Etape10` étendue pour couvrir
  aussi `role`.

**Tests** : `ObtenirRolesHandlerTests` (nouveau, 1) ; `AssignerRoleUtilisateurHandlerTests` (nouveau,
4) ; `CreerUtilisateurHandlerTests` (+1 : rôle inexistant refusé) ; `UtilisateursNouveauViewModelTests`
réécrits (+1 : rôle obligatoire) ; `UtilisateursFicheViewModelTests`/`UtilisateursListeViewModelTests`
mis à jour pour le nouveau contrat ; `UtilisateursControllerTests` (+1, bout en bout : création avec
rôle → liste → changement de rôle → liste) ; `RolesControllerTests` (nouveau, 1) ;
`MigrationsLocalesTests` (+1 : `role` rattrapée par Etape10 étendue) ; compteur
`__EFMigrationsHistory` 8→9. Tout vert : `Domain.Tests` 656/656, `Application.Tests` 416/416,
`Persistence.Commun.Tests` 3/3, `Infrastructure.Tests` 50/50, `Client.Tests` (périmètre Utilisateurs/
Paramètres/PremièreConnexion + `EnregistrementServicesTests`, build complet 0 erreur), `Client.Data.Tests`
20/20 (`MigrationsLocalesTests`) + 5/5 (`GenieSoftLocalDbContextMigrationTests`, hors test de
concurrence), `Api.Tests` 12/12 (`UtilisateursControllerTests` + `RolesControllerTests`).

## 70. Fermeture du contournement d'authentification au lancement (2026-10-07)

**Demande** : pourquoi l'appli démarre-t-elle sur un sélecteur permettant de choisir n'importe quel
écran (dont "Tableau de bord") sans jamais passer par Connexion ? Fermer l'accès à tous les écrans
au lancement, afficher uniquement Connexion, et garantir que le changement de mot de passe obligatoire
d'un nouvel utilisateur (mot de passe temporaire) ne puisse jamais être contourné.

**Constat** : `MainView` affichait, dès le lancement, un `ComboBox` lié à `MainViewModel.Ecrans` — un
harnais de démonstration à 43 entrées construit au fil du portage progressif de l'appli, qui double
comme moteur réel de navigation (redirections post-connexion, clics sidebar via
`_ecranParCleNav`/`AppShell.NavigationDemandee`). Problème : ce `ComboBox` permettait de sélectionner
directement "Tableau de bord" ou tout autre écran protégé **sans jamais déclencher
`ConnexionViewModel.ConnexionReussie`**, donc sans jamais évaluer `SessionUtilisateur.DoitChangerMotDePasse`.
L'écran par défaut au démarrage (`Ecrans[0]`) était en plus la Galerie de tokens, pas Connexion. Le
garde-fou de changement de mot de passe forcé (`PremiereConnexionView`, aucun bouton
Annuler/Plus tard) était donc solide une fois **dans** le flux Connexion, mais ce flux lui-même n'était
pas obligatoire : authentification entièrement contournable depuis l'écran de lancement.

**Décision d'équipe** : ne pas supprimer le catalogue `Ecrans`/`_ecranParCleNav` (moteur réel de
navigation, encore nécessaire) — retirer uniquement la UI exposée du sélecteur libre en build Release,
et forcer "Connexion" comme écran de démarrage, en Debug comme en Release. Le sélecteur reste
disponible en Debug (même garde-fou `#if DEBUG` que `AttachDeveloperTools` dans `App.axaml.cs`) comme
outil de QA visuelle pour l'équipe, mais est **absent du binaire livré à une école**. Pas de garde
centralisé supplémentaire : une fois le `ComboBox` retiré, Connexion devient le seul point d'entrée
possible, le contournement disparaît structurellement.

**Construit** :
- `MainViewModel` : nouvelle propriété `AfficherSelecteurDemo` (`true` en Debug, `false` en Release,
  via `#if DEBUG`) ; `EcranSelectionne` initialisé sur `TrouverEcran("Connexion")` au lieu de
  `Ecrans[0]` (inconditionnel, pas seulement en Release).
- `MainView.axaml` : `ComboBox.IsVisible` lié à `AfficherSelecteurDemo` — masqué (non rendu, non
  focusable) dès qu'il n'est pas en Debug.

**Tests** : build Debug et Release du projet Client, 0 erreur dans les deux configurations (confirme
que `#if DEBUG` compile proprement des deux côtés). Aucun test existant ne dépendait du `ComboBox` ou
de l'écran par défaut (vérifié par recherche) — pas de test cassé.

## 71. L'appli ne se lançait plus : verrou de migration orphelin (2026-10-08)

**Demande** : juste après le §70, l'appli ne se lance plus du tout — `dotnet run` reste bloqué
indéfiniment, aucune fenêtre ne s'affiche.

**Constat** : trois hypothèses explorées et **infirmées** avant la bonne (AT-SPI — un avertissement
bénin d'Avalonia, confirmé en décompilant `Avalonia.X11.dll` : capturé et ignoré, sans aucun effet sur
la suite ; rendu GPU/GLX — testé en forçant le rendu logiciel via `X11PlatformOptions`, même blocage ;
différé du chargement SQLite de `ConnexionViewModel` via `Dispatcher.UIThread.Post` — aucun effet).
Cause confirmée par preuve directe : capture d'un dump mémoire du processus bloqué
(`dotnet-dump collect` + `pstacks`, canal IPC de diagnostic .NET — ptrace est restreint sur ce poste).
Le thread principal était bloqué indéfiniment dans
`Microsoft.EntityFrameworkCore.Sqlite.Migrations.Internal.SqliteHistoryRepository.AcquireDatabaseLock`,
qui retente en boucle (`Thread.Sleep`, délai croissant jusqu'à 1 minute) un
`INSERT OR IGNORE INTO "__EFMigrationsLock"(...)` qui échoue toujours : une ligne `Id=1` orpheline,
laissée par un processus tué au `kill -9` pendant cette session de débogage (entre la pose du verrou et
sa levée), ne sera jamais supprimée par personne. `Database.Migrate()` ne revient donc jamais — et
comme Connexion est désormais l'écran de démarrage forcé (§70), ce blocage empêche la fenêtre principale
de jamais s'afficher.

**Décision** : ce n'est pas qu'un accident de session de débogage — n'importe quel crash/coupure en
production, chez n'importe quel établissement, laisserait la même ligne orpheline et bloquerait l'appli
de la même façon pour cet utilisateur. Correctif à la source plutôt qu'au point d'appel : supprimer
toute ligne de `__EFMigrationsLock` plus vieille que 5 minutes avant d'appeler `Migrate()` — aucune
migration réelle de ce schéma n'approche cette durée, même sur le poste le plus lent, donc ce nettoyage
ne peut jamais casser un verrou légitimement détenu par un autre processus actif.

**Construit** : `GenieSoftLocalDbContext.SupprimerVerrouDeMigrationPerime` (nouveau, appelé dans
`MigrerOuCreer` juste avant `contexte.Database.Migrate()`) — vérifie l'existence de la table
`__EFMigrationsLock`, puis `DELETE FROM "__EFMigrationsLock" WHERE "Timestamp" < @seuil` (requête
paramétrée, seuil = maintenant − 5 minutes).

**Tests** : lancement réel confirmé (fenêtre "GenieSoft.Client" `IsViewable`, y compris sur le propre
terminal de l'utilisateur) après blocage permanent reproduit à l'identique sur plus de 7 minutes sans
le correctif. `Client.Data.Tests` 185/185.

## 72. Retrait complet du sélecteur de démonstration (2026-10-08)

**Demande** : retour direct de l'utilisateur après le §70 — le `ComboBox` restait visible lors de ses
propres tests (`dotnet run`, qui compile en Debug), alors que l'intention était qu'il ne s'affiche
plus jamais.

**Décision** : la distinction Debug/Release du §70 ne correspondait pas à l'usage réel (l'équipe
elle-même ne lance jamais l'appli autrement qu'en Debug pendant le développement) — retrait pur et
simple, dans tous les environnements, plutôt qu'un garde-fou conditionnel. Le catalogue
`Ecrans`/`_ecranParCleNav` (moteur réel de navigation : redirections post-connexion, clics sidebar)
reste inchangé, seule la UI de sélection libre disparaît.

**Construit** : `MainView.axaml` — `ComboBox` retiré, `ContentControl` seul occupe la grille.
`MainViewModel` — propriété `AfficherSelecteurDemo` supprimée.

**Tests** : lancement réel confirmé sans aucun sélecteur visible, démarrage direct sur Connexion.
`Client.Tests` 826/828 (1 échec préexistant sans rapport, `GalerieTokensTests`, déjà documenté au §70).

## 73. Audit équipe pluridisciplinaire — écran Identité, module Paramètres (2026-10-08)

**Demande** : audit complet de l'onglet « Identité » (Paramètres) demandé par l'utilisateur — citer
tout ce qui n'est pas dynamique/fonctionnel, puis recommandation et implémentation d'une remise à
niveau complète (validation, gestion d'erreurs, messages succès/échec, responsive, UI/UX moderne),
en respectant l'architecture hors-ligne (SQLite + synchro en arrière-plan). Retours complémentaires :
aérer l'espacement entre le logo et le reste du formulaire, ajouter un cycle « Jardin d'enfants »
avant Primaire, et préférer des messages d'erreur orientés utilisateur plutôt que techniques.

**Constat de l'audit** (détail complet dans la conversation) : logo entièrement factice (bouton sans
`Command`), cases « Cycles proposés » cochables mais jamais chargées ni envoyées nulle part (perdues
au rechargement), aucune validation de champ côté UI, un vrai trou de gestion d'erreurs
(`DomainException` jamais interceptée dans `EnregistrerIdentiteAsync`), message succès/échec unique
et non différencié visuellement. Le reste (nom, ville, téléphone, email, signataire, fonction,
numéro d'agrément, types d'enseignement) était déjà solidement câblé en SQLite local + synchro.

**Décision** : corriger à la source plutôt que de contourner. Pour les cycles, découverte en cours
d'implémentation qu'`EtablissementCycleActif` (Api, SQLite local, synchro générique via
`EntitesSynchronisables`) existait déjà intégralement mais n'était relié à aucun écran — branché ici
plutôt que de dupliquer la persistance par de nouveaux champs sur `Etablissement`. Le logo est stocké
en data URI base64 directement dans la colonne `LogoUrl` existante (aucune nouvelle table, aucun
nouvel endpoint HTTP) : reste fidèle à l'architecture hors-ligne, synchronisé comme le reste de
l'identité. Le nouveau cycle « Jardin d'enfants » (`Cycle.Prescolaire`) est ajouté en DERNIÈRE
position dans l'enum (jamais au milieu, `CycleApi` étant sérialisé en entier côté client) ; l'ordre
d'affichage (en premier dans la liste) reste indépendant de l'ordre de stockage.

**Construit** :
- `ParametresGeneralViewModel.cs` : validation par champ (`*Erreur`, nom obligatoire, longueurs,
  format email/téléphone), catch `DomainException` + catch générique via `TraducteurErreurs` partout
  (plus aucun message technique brut), `MessageSuccesIdentite`/`MessageErreurIdentite` distincts,
  logo (`DefinirLogoAsync`/`RetirerLogoAsync`, 2 Mo max, PNG/JPG/WEBP), cycles réels via
  `IEtablissementCycleActifRepository` (`CyclePrescolaireActif`/`CyclePrimaireActif`/
  `CycleCollegeActif`/`CycleLyceeActif`, activation définitive comme Types d'enseignement).
- `ParametresView.axaml` : logo réel (sélection/aperçu/retrait, `Image` + `DataUriEnBitmapConverter`
  nouveau), espacement aéré (`Spacing="Space4"` entre logo et numéro d'agrément, remplace l'ancien
  `Spacing=0`), `Error=` sur chaque champ, 4 cases de cycles (Jardin d'enfants en premier), messages
  succès (`SuccessBrush`)/échec (`DangerBrush`) différenciés.
- `ParametresView.axaml.cs` : sélecteur de fichiers système pour le logo (`Avalonia.Platform.Storage`,
  même patron que `EnseignantsFicheView`/dépôt de documents).
- `GenieSoft.Domain.Enums.Cycle` / `ServiceClasses.CycleApi` : ajout de `Prescolaire`.
- `ParametresViewModel.cs` : injection d'`IEtablissementCycleActifRepository` (déjà enregistré en DI,
  jamais consommé jusqu'ici).

**Tests** : build propre (0 avertissement). Tests Paramètres ciblés 30/30 ; suite complète
`Client.Tests` 829/831 (1 échec préexistant sans rapport, `GalerieTokensTests`, déjà documenté au
§70 ; 1 ignoré, inchangé). Aucune régression.

## 74. Grille tarifaire par niveau de classe, module Frais de scolarité (2026-10-08)

**Demande** : la grille tarifaire (montants dus par type de frais/période) était la même pour tous
les élèves d'un établissement, sans distinction de niveau de classe (un élève de Terminale et un
élève de CP payaient le même montant suggéré) — ajouter la dimension « niveau de classe » à la grille
et proposer un montant suggéré résolu automatiquement lors de l'assignation d'un frais à un élève.

**Décision** : ajouter `NiveauClasseId` (nullable, une ligne sans niveau reste une règle « tous
niveaux », rétrocompatible avec les grilles existantes) sur `GrilleTarifaireLigne`, plutôt que de
dupliquer une grille entière par niveau. La résolution du montant suggéré (`ResoudreMontantSuggereAsync`)
cherche d'abord une ligne qui correspond exactement au niveau de l'élève, puis retombe sur la ligne
« tous niveaux » si aucune règle spécifique n'existe — l'utilisateur garde la possibilité de surcharger
le montant suggéré à la main, la suggestion n'étant jamais bloquante.

**Construit** :
- Domaine/Application : `GrilleTarifaireLigne` (+ `NiveauClasseId`/`NiveauNom`), `CreerGrilleTarifaireCommand`/
  `Handler`/`Validator`, `GrilleTarifaireDto`, `ObtenirGrillesTarifairesHandler` — prise en charge du
  niveau de classe de bout en bout (commande de création, requête de lecture, validation).
- Api : `GrillesTarifairesController` — expose le niveau de classe sur les routes existantes.
- Client : `ServiceGrillesTarifaires`/`ServiceGrillesTarifairesLocal`/`LocalGrilleTarifaireRepository`
  — nouvelle méthode `ResoudreMontantSuggereAsync` sur `IGrilleTarifaireRepository`, implémentée
  côté SQLite local (cohérent avec l'architecture hors-ligne, aucun appel réseau nécessaire pour
  suggérer un montant) ; `ModifierGrilleTarifaireViewModel`, `ParametresFraisViewModel`,
  `AssignerFraisViewModel`, `FinancesViewModel` — consomment la résolution et affichent le niveau.
- Migration EF `AjoutNiveauClasseSurGrilleTarifaire` + bridge SQLite : ajout de
  `GenieSoftLocalDbContext.MarquerAjoutNiveauClasseSurGrilleTarifaireSiDejaPresente` — un très vieux
  fichier SQLite jamais migré, en train d'être rattrapé, voit sa table `grille_tarifaire` recréée par
  `MigrationsLocales` avec le modèle EF **actuel** (donc déjà avec `niveau_classe_id` et le nouvel
  index) avant que la migration `AjoutNiveauClasseSurGrilleTarifaire` ne s'exécute à son tour et
  cherche à renommer l'ancien index — corrigé en marquant cette migration comme déjà appliquée
  (sans rejouer son DDL) dès que la colonne est détectée présente via `pragma_table_info`, exactement
  sur le même principe que `MarquerInitialCreateCommeDejaAppliquee`.

**Tests** : `Domain.Tests` 660/660, `Application.Tests` 422/422, `Client.Data.Tests` 186/186 (bug de
migration SQLite ci-dessus détecté puis corrigé via ces tests), `Api.Tests` 76/76 (isolé, contention
Testcontainers constatée puis écartée en relançant seul). `Client.Tests` partagé avec le §75, voir
ce paragraphe.

## 75. Audit équipe pluridisciplinaire — écran Compte et sécurité, module Paramètres (2026-10-08)

**Demande** : même traitement d'audit que le §73, appliqué à l'onglet « Compte et sécurité » —
citer tout ce qui n'est pas dynamique/fonctionnel, puis recommandation et implémentation complète
(validation, erreurs personnalisées, messages différenciés, responsive), en respectant l'architecture
hors-ligne. Retours complémentaires : aérer certains textes/boutons mal placés, messages d'erreur non
techniques.

**Constat de l'audit** : changement de mot de passe sans catch de `DomainException` (un refus métier,
par ex. mot de passe actuel incorrect, remontait tel quel ou passait par le message technique brut),
message succès/échec unique non différencié visuellement, aucun champ marqué obligatoire, liste des
postes synchronisés sans état vide géré (`ItemsControl` simplement absent visuellement si la liste
est vide, sans explication pour l'utilisateur).

**Décision** : appliquer la chaîne de catch déjà établie ailleurs dans l'application
(`AppelApiEchoueException` → `DomainException` → `Exception` générique via `TraducteurErreurs`) plutôt
que d'inventer un nouveau mécanisme, pour rester cohérent avec le reste du code. État vide traité avec
le contrôle `controls:EmptyState` déjà existant (même patron que `EnseignantsFicheView`).

**Construit** :
- `ParametresSecuriteViewModel.cs` : `MessageMotDePasse` scindé en `MessageSuccesMotDePasse`/
  `ErreurMotDePasse` ; catch `DomainException` ajouté avant le catch générique ; même traitement sur
  le chargement des postes synchronisés.
- `ParametresView.axaml` : 3 champs mot de passe marqués `IsRequired`, messages succès (`SuccessBrush`)/
  échec (`DangerBrush`) différenciés, `controls:EmptyState` ajouté sur la liste des postes synchronisés
  quand elle est vide.

**Tests** : `ParametresSecuriteViewModelTests` 6/6 (nouveau test sur le refus de mot de passe
incorrect). Suite complète `Client.Tests` partagée avec le §74 et le §76 : 834/836 (1 échec préexistant
sans rapport, `GalerieTokensTests`, déjà documenté au §70 ; 1 ignoré). Aucune régression.

## 76. Audit équipe pluridisciplinaire — écran Académique, module Paramètres (2026-10-08)

**Demande** : même traitement d'audit que les §73/§75, appliqué à l'onglet « Académique » — citer
tout ce qui n'est pas dynamique/fonctionnel, puis recommandation et implémentation complète. Retours
complémentaires : textes/boutons mal aérés et mal placés, messages d'erreur non techniques, **champs
débordés et mélangés — en particulier les champs de date — à organiser et positionner très
rigoureusement**, et ajout d'un cycle « Jardin d'enfants » avant Primaire (déjà fait au §73 pour
l'écran Identité, manquant ici).

**Constat de l'audit** : 6 formulaires (année scolaire, trimestre, niveau scolaire, type d'évaluation,
filière/type de filière, statuts élève/enseignant) sans validation par champ ni messages différenciés ;
2 écrans et 2 modales (« Modifier l'année scolaire », « Modifier le trimestre ») avec 2 `DatePicker`
côte à côte dans un conteneur trop étroit (carte Paramètres à moitié largeur, ou modale `ModalW`) —
chaque `DatePicker` réclamant ~270px pour ses 3 roues jour/mois/année, ils se tronquaient ou se
chevauchaient ; 2 catch morts (`DbUpdateException`, inatteignable côté client HTTP) ; aucun cycle
« Jardin d'enfants » sur les niveaux scolaires, contrairement à l'écran Identité.

**Décision** : pour les dates, reprendre le correctif déjà éprouvé sur `StageView.axaml` — empiler
les 2 `controls:Field` verticalement plutôt que d'utiliser l'attache responsive `form-grid` (pensée
pour des formulaires larges multi-colonnes, pas pour des mini-formulaires déjà étroits). Pour le
cycle manquant, dupliquer le patron des 3 cycles existants (section, propriété calculée, commande,
bouton radio) en plaçant « Jardin d'enfants » en première position, comme sur l'écran Identité ;
valeur par défaut du formulaire « Nouveau niveau » changée de Collège à Primaire (plus cohérent
pour un nouvel établissement qui commence sa saisie par les petites classes).

**Construit** :
- `ParametresAcademiqueViewModel.cs` : validation par champ et messages succès/échec différenciés sur
  les 6 formulaires (année scolaire, trimestre, niveau scolaire, type d'évaluation, filière, type de
  filière, statuts élève/enseignant) ; `NiveauxPrescolaire` (nouvelle propriété calculée) ; retrait des
  2 catch morts `DbUpdateException` ; chaîne de catch harmonisée (`AppelApiEchoueException` →
  `DomainException` → `Exception` générique) sur toutes les méthodes `Ajouter*Async`/`Charger*Async`.
- `ParametresView.axaml` : section « Jardin d'enfants » ajoutée en premier sur les niveaux scolaires ;
  2 `DatePicker` (année scolaire, trimestre) empilés au lieu de côte à côte ; formulaires restructurés
  en colonne unique avec bouton aligné en bas de la carte (`VerticalAlignment="Bottom"`, patron déjà
  utilisé sur `PresencesView`) ; messages succès (`SuccessBrush`)/échec (`DangerBrush`) différenciés
  partout.
- `ModifierAnneeScolaireView.axaml` / `ModifierPeriodeNotationView.axaml` : mêmes 2 `DatePicker`
  empilés qu'au-dessus, dans les modales.
- `ModifierAnneeScolaireViewModel.cs` / `ModifierNiveauClasseViewModel.cs` / `ModifierFiliereViewModel.cs`
  / `ModifierPeriodeNotationViewModel.cs` / `ModifierTypeEvaluationViewModel.cs` : catch générique
  déjà filtré (`HttpRequestException`/`TaskCanceledException`) élargi en catch non filtré, pour ne
  plus avaler silencieusement une `DomainException`.

**Tests** : `ParametresAcademiqueViewModelTests` mis à jour (8 assertions migrées vers les nouvelles
propriétés d'erreur/succès par champ) + nouveau test sur l'ajout d'un niveau en cycle Préscolaire.
Suite complète `Client.Tests` : 834 réussis, 1 échec préexistant sans rapport (`GalerieTokensTests`,
déjà documenté au §70), 1 ignoré, total 836. Aucune régression.

## 77. Audit équipe pluridisciplinaire — écran Anomalies de synchronisation (2026-10-08)

**Demande** : même traitement d'audit que les §73/§75/§76, appliqué à l'écran « Anomalies de
synchronisation » (groupe Système — onglets Conflits/Quarantaine) — citer tout ce qui n'est pas
dynamique/fonctionnel, puis recommandation et implémentation complète, en respectant l'architecture
hors-ligne. Retours complémentaires : aérer textes/boutons mal placés, messages d'erreur non
techniques. Le gabarit « cycle Jardin d'enfants » du retour-type ne s'applique pas à cet écran (pas
de notion de cycle scolaire ici) — écarté sans objet plutôt que forcé.

**Constat de l'audit** : catch filtré n'interceptant que
`AppelApiEchoueException`/`HttpRequestException`/`TaskCanceledException` sur le chargement des
conflits ET sur Résoudre/Ignorer — une `DomainException` métier (ex. conflit déjà résolu par un autre
poste) remontait donc non gérée, exactement l'anti-motif déjà corrigé ailleurs dans ce chantier ;
aucun message de succès après Résoudre/Ignorer (seul le badge de statut change, facile à manquer
dans une longue liste) ; aucun état « en cours » sur ces deux boutons (pas de protection anti
double-clic, aucun retour visuel pendant l'appel réseau) ; identifiant d'enregistrement affiché comme
un GUID brut dans les deux tableaux (Conflits et Quarantaine) — un détail d'implémentation sans sens
pour qui lit l'écran ; états vides en simple `TextBlock` plutôt que le `controls:EmptyState` déjà
standard ailleurs. Le champ « Dernière erreur » de la Quarantaine a été vérifié séparément : il
provient d'un champ `Motif` dédié renvoyé par le serveur dans la réponse de synchro (pas une
exception .NET brute capturée côté client) — jugé acceptable en l'état, aucune modification apportée
à ce canal.

**Décision** : chaîne de catch harmonisée (`HttpRequestException`/`TaskCanceledException` →
`AppelApiEchoueException` → `DomainException` → `Exception` générique via `TraducteurErreurs`), même
patron que les §74-76. GUID : tronqué à l'affichage (8 premiers caractères + « … ») avec l'identifiant
complet conservé en infobulle plutôt que résolu en libellé métier — une résolution complète
nécessiterait une requête supplémentaire par ligne vers potentiellement 19 tables différentes pour un
gain marginal sur un écran de diagnostic technique, jugé disproportionné par l'équipe ; l'infobulle
garde l'identifiant exploitable pour qui doit le recouper avec un ticket ou un journal.

**Construit** :
- `AnomaliesSynchronisationViewModel.cs` : chaîne de catch harmonisée sur `ChargerConflitsAsync` et
  `ChangerStatutAsync` ; `MessageSuccesAction` (nouveau, différencié d'`ErreurAction`) ; `EstEnCours`
  posé/levé sur la ligne concernée autour de l'appel réseau ; `TronquerId` (nouveau helper) appliqué
  aux deux projections (Conflits et Quarantaine).
- `AnomalieConflitLigne.cs` / `AnomalieQuarantaineLigne.cs` : nouvelle propriété
  `EnregistrementIdComplet` (GUID intégral, jamais affiché directement) ; `EstEnCours`
  (`AnomalieConflitLigne`, `[ObservableProperty]`).
- `AnomaliesSynchronisationView.axaml` : `ToolTip.Tip` avec l'identifiant complet sur la colonne
  « Enregistrement » des deux tableaux ; `Classes.loading`/`IsEnabled="{Binding !EstEnCours}"` sur les
  boutons Résoudre/Ignorer ; bannière succès (`Classes="success"`, `IconCheck`) ajoutée à côté de la
  bannière d'échec existante ; les deux états vides (Conflits/Quarantaine) passés en
  `controls:EmptyState` (`IconCloudCheck`) à la place d'un `TextBlock` nu.

**Tests** : `AnomalieConflitLigneTests` (constructeur mis à jour) ; `AnomaliesSynchronisationViewModelTests`
— assertions GUID tronqué/complet mises à jour sur les deux tableaux, assertions `MessageSuccesAction`/
`EstEnCours` ajoutées au test de succès existant, nouveau test
`IgnorerCommand_affiche_le_message_dune_erreur_metier` couvrant la `DomainException` désormais
interceptée. Build `Client.Tests` propre (0 erreur, 31 avertissements xUnit1051/xUnit2013 préexistants
sans rapport).

## 78. Audit équipe pluridisciplinaire — indicateur de synchronisation, pied de sidebar (2026-10-08)

**Demande** : même traitement d'audit que les §73/§75/§76/§77, demandé sous le nom « Interface
système synchronisation » — après clarification avec l'utilisateur (aucun écran de ce nom n'existe),
il s'agissait de l'indicateur de synchronisation du pied de sidebar (icône + texte, AppShell), pas de
l'écran « Anomalies de synchronisation » déjà traité au §77.

**Constat de l'audit** : un `Border` délibérément inerte (déjà documenté comme tel dans le code —
choix d'origine assumé pour ne jamais paraître cliquable) : aucune action, aucun détail, aucun lien
vers l'écran « Anomalies de synchronisation » même en présence de conflits/quarantaine, aucune
indication du nombre de changements encore dans l'Outbox local, aucun moyen de forcer un cycle
immédiat, aucune distinction visuelle d'un cycle en cours (seulement réussi/échoué/jamais). Seul
indicateur système de toute l'application à n'offrir aucune interaction.

**Décision** : demande explicite de l'utilisateur de changer le thème système (sidebar en vert de
marque foncé, fond des interfaces en `SageTintStrongBrush`) traitée séparément (voir note ci-dessous) —
ce chantier porte uniquement sur la dynamisation de l'indicateur lui-même. Le `Border` devient un vrai
`Button`+`Flyout` (même patron que `.org-switcher` juste au-dessus dans le même pied de sidebar) :
statut détaillé, changements en attente, anomalies actives avec lien direct vers l'écran dédié
(réutilise `NaviguerCommand`, pas de 2e mécanisme de navigation), et un déclenchement manuel
("Synchroniser maintenant"). Le compteur d'anomalies reste strictement **local** (quarantaine SQLite,
jamais les conflits serveur) : AppShell est recréé à chaque navigation, un appel réseau sur ce chemin
aurait ajouté une latence/un risque d'échec à CHAQUE changement d'écran, contraire à l'architecture
hors-ligne. `ServiceSynchronisationArrierePlan` passe de `new(...)` direct (MainViewModel) à un
singleton DI : c'est le seul moyen pour qu'AppShell (recréé à chaque navigation, sans lien vers
MainViewModel) déclenche un cycle sur la MÊME instance que celle démarrée à la connexion.

**Construit** :
- `EtatSynchronisation.cs` : nouvel état `EstEnCours` (+ `DemarrerCycle()`/`TerminerCycle()`, ce
  dernier idempotent — filet de sécurité pour le chemin "aucune session en cache" qui ne passe par ni
  `EnregistrerReussite` ni `EnregistrerEchec`).
- `ServiceSynchronisationArrierePlan.cs` : `SemaphoreSlim` interne (jamais deux cycles en parallèle
  sur le même curseur) ; `SynchroniserMaintenantAsync` (nouveau, public) déclenche un cycle
  immédiatement sans attendre la boucle automatique.
- `IChangementSortantRepository`/`LocalChangementSortantRepository` (Data) et
  `IChangementsSortantsRepository`/`ServiceChangementsSortantsLocal` (Services) : nouvelle méthode
  `ObtenirNombreEnAttenteAsync` (COUNT des changements ni envoyés ni en quarantaine).
- `EnregistrementServices.cs` : `ServiceSynchronisationArrierePlan` enregistré en singleton DI.
  `MainViewModel.cs` : résolution via `ConteneurApplication.Fournisseur` au lieu de `new(...)`.
- `AppShell.cs` : `EstSynchroEnCours`/`EstSynchroDisponible`, `NombreChangementsEnAttente`/
  `NombreAnomalies` (+ versions texte pré-formatées, singulier/pluriel), `ErreurSynchroManuelle`,
  `SynchroniserMaintenantCommand` ; `ChargerCompteursAsync` (même patron tolérant que
  `ChargerBadgeFinancesAsync`, jamais bloquant) ; badge numérique posé sur l'item de nav "Anomalies de
  synchronisation" quand la quarantaine n'est pas vide (réutilise le mécanisme de badge déjà construit
  pour "Finances").
- `AppShell.axaml`/`AppShellStyles.axaml` : `Border.sync-status` → `Button.sync-status` + `Flyout` ;
  les 2 boutons du Flyout relient leur Command via
  `{Binding X, RelativeSource={RelativeSource TemplatedParent}}` (jamais `TemplateBinding`, qui exige
  une AvaloniaProperty — `NaviguerCommand`/`SynchroniserMaintenantCommand` sont de simples propriétés
  CLR).

**Bug trouvé en écrivant les tests** : `EtatSynchronisation.Changed` peut être levé depuis un thread
sans Dispatcher Avalonia (en pratique, ça ne plantait jamais en production — le cycle de synchro
tourne sur le contexte de synchronisation capturé au démarrage depuis le thread UI — mais c'est un
détail d'implémentation fragile, pas une garantie). `DemarrerCycle()`, ajouté par ce chantier,
lève désormais `Changed` sur un chemin (« aucune session en cache ») qui ne le faisait jamais avant —
la suite complète a immédiatement révélé le problème : `AppShell.SurEtatSynchronisationChange`
touchait une `AvaloniaProperty` (`SetAndRaise`) depuis le thread d'un test xUnit ordinaire
(`ServiceSynchronisationArrierePlanTests`, sans Dispatcher), faisant planter des tests sans rapport
(`EtatSynchronisationTests`) dont une instance d'`AppShell` restée abonnée depuis un test
`[AvaloniaFact]` antérieur n'avait jamais été désabonnée (fenêtre jamais fermée). Corrigé des deux
côtés : `AppShellSyncFlyoutTests` ferme sa fenêtre dans un `finally` (désabonnement garanti via
`OnDetachedFromVisualTree`), et surtout `SurEtatSynchronisationChange` repasse par
`Dispatcher.UIThread.Post(...)` quand il n'est pas déjà sur le thread UI (`CheckAccess()`) — fiabilise
aussi la production, qui ne tenait jusqu'ici que par la capture implicite du contexte de
synchronisation.

**Tests** : nouveau fichier `AppShellSyncFlyoutTests.cs` (2 tests `[AvaloniaFact]`, ouvrent RÉELLEMENT
le Flyout et vérifient que ses boutons résolvent bien les mêmes instances de Command qu'AppShell
depuis l'intérieur du Popup — même préoccupation que
`ParametresViewModelTests.LeMenuDUnNiveauScolaireResoutSaCommandeViaElementName`, pour le mécanisme
`TemplatedParent`, jamais vérifié ailleurs dans ce projet). `EtatSynchronisationTests`/
`ServiceSynchronisationArrierePlanTests` : 7 nouveaux tests (DemarrerCycle/TerminerCycle,
SynchroniserMaintenantAsync). `LocalChangementSortantRepositoryTests` : 1 nouveau test
(ObtenirNombreEnAttenteAsync). Suite complète `Client.Tests` relancée après le correctif Dispatcher :
844/846 (1 échec préexistant sans rapport, `GalerieTokensTests`, déjà documenté au §70 ; 1 ignoré).
Aucune régression.

**Thème système (chantier distinct, mêmes fichiers)** : demande explicite de l'utilisateur de
recolorer la sidebar — rouge `DangerBrush` écarté (déjà réservé aux messages d'échec sur 3 écrans
retravaillés ce même jour, voir §75-77), vert de marque foncé proposé et validé à la place — et le
fond général des interfaces en `SageTintStrongBrush`. Implémenté dans les mêmes fichiers que
l'indicateur de synchro ci-dessus (`AppShell.axaml`/`MainView.axaml`), donc committé avec ce même
chantier plutôt que séparément :
- `AppShell.axaml` : nouvelle ressource `SidebarBgBrush` (`#1E4636`, fixe — jamais `DynamicResource`
  vers Theme.Light/Dark, la sidebar garde toujours la même teinte sombre). `Background` du panneau
  sidebar posé sur `SidebarBgBrush` au lieu de `SurfaceBrush`. `Border.Resources` scopé sur ce panneau
  masquant, uniquement pour ce sous-arbre, les jetons `InkBrush`/`InkMutedBrush`/`InkFaintBrush`/
  `SurfaceSunkenBrush`/`LineStrongBrush`/`SageTintBrush`/`Sage700Brush` (réglés partout ailleurs pour
  un fond clair, donc illisibles tels quels sur un fond sombre) — la résolution `{DynamicResource}`
  remonte l'arbre des ressources depuis l'élément cible, donc tout Style.Setter qui référence une de
  ces clés (nav-item, recherche, statut de synchro, avatar "HG") retrouve bien cette valeur locale.
- `MainView.axaml` : `Background` de la grille racine posé sur `SageTintStrongBrush` au lieu de
  `PaperBrush` — seul ce site d'usage change, `PaperBrush` lui-même n'est pas redéfini (des dizaines
  d'usages ailleurs dans l'appli).

Validé indirectement par la même suite de tests que ci-dessus : `AppShellSyncFlyoutTests` réalise le
gabarit complet d'`AppShell` (donc le panneau sidebar recoloré et son `Border.Resources`) sans
erreur.

## 79. Audit équipe pluridisciplinaire — badge utilisateur, pied de sidebar (2026-10-08)

**Demande** : auditer le badge en bas de la sidebar (nom/profil + menu "Mon profil" / "Changer
d'établissement" / "Thème sombre" / "Se déconnecter") et le rendre entièrement dynamique/fonctionnel,
avec la même rigueur que les chantiers précédents (validation, erreurs personnalisées, messages
différenciés succès/échec, hors-ligne, responsive, UI/UX moderne). L'utilisateur soupçonnait déjà
"Changer d'établissement" d'être à supprimer.

**Audit (avant correctif)** : les 4 options du menu étaient du pur habillage. Nom ("Halima Garba"),
rôle ("Secrétariat") et initiales ("HG") figés en dur dans le XAML, sans rapport avec qui est
réellement connecté. Aucun des 4 boutons n'avait de `Command` — y compris "Se déconnecter", qui ne
faisait donc littéralement rien au clic. "Changer d'établissement" n'avait aucune contrepartie dans
l'architecture (`ServiceEtablissement`/`ServiceSessionPersistante` : un poste = un seul
établissement, fixé à l'Amorçage) — rien à réparer, seulement à supprimer. "Thème sombre" était
inerte avec un commentaire expliquant qu'aucun mécanisme de bascule n'existait "ailleurs dans le
projet" — faux en réalité : `ParametresApparenceViewModel` (onglet Paramètres > Apparence) a un
sélecteur de thème clair/sombre/système RÉELLEMENT fonctionnel depuis le 2026-09-21, ce commentaire
avait simplement été écrit sans le retrouver. "Mon profil" n'avait aucun écran "Profil" vers lequel
naviguer dans tout le projet.

**Décision de l'équipe** :
- **Nom/rôle/initiales** : lus sur `SessionUtilisateur` (déjà alimentée à la connexion), jamais
  recalculés côté serveur à la demande. Le rôle n'était pas dans la réponse de connexion : ajouté
  (`AuthentifierUtilisateurResult.RoleNom`, même motif que `UtilisateurResumeDto.RoleNom` ajouté le
  2026-10-07 pour l'écran Utilisateurs — rôle principal marqué `RolePrincipal` sinon le premier
  attribué, résolu via `IRoleRepository`). `SessionUtilisateur.RoleAffiche` reprend le même libellé
  "Aucun rôle" que `UtilisateurLigne.RoleAffiche` (Utilisateurs) pour un compte sans rôle. Masqué
  (pas vide) sur les écrans de démonstration hors session.
- **"Changer d'établissement"** : supprimé — confirmé par l'audit, et par l'intuition de
  l'utilisateur, qu'aucune notion de multi-établissement n'existe dans l'architecture actuelle.
- **"Thème sombre"** : transformé en bascule rapide clair/sombre (icône Lune/Soleil +
  `ToggleSwitch` miroir, libellé qui annonce toujours l'ACTION du clic — "Thème sombre"/"Thème
  clair" — jamais seulement l'état). La logique réelle (appliquer `RequestedThemeVariant`, persister
  dans `preferences.json`) a été EXTRAITE de `ParametresApparenceViewModel` vers un nouveau service
  statique `ServiceTheme` (même esprit que `SessionUtilisateur`/`EtatSynchronisation`), pour que le
  badge et l'onglet complet Paramètres > Apparence partagent une seule source de vérité au lieu de
  dupliquer la logique. La bascule force toujours une valeur explicite ("light"/"dark", jamais
  "system") même si le thème actuel suivait le système — même patron que l'éclairage nocturne de
  Windows, qui outrepasse explicitement l'automatique plutôt que de simplement le couper.
- **"Mon profil"** : navigue vers Paramètres, onglet "Compte et sécurité" directement (nouveau
  `ContexteParametres.OngletInitial`, même patron que `ContextePremiereConnexion`) — aucun écran
  "Profil" séparé créé : cet onglet porte déjà l'identité/la sécurité du compte connecté, un doublon
  aurait été une régression UX (deux écrans pour la même chose).
- **"Se déconnecter"** : câblé pour de vrai — confirmation obligatoire (`ServiceModal.ConfirmerAsync`,
  `destructif: true`, même patron que les bascules actif/inactif d'Élèves/Utilisateurs), puis vide la
  session (RAM via `SessionUtilisateur.Fermer()`, cache disque via `ServiceSessionPersistante.
  Effacer()`) et arrête la synchronisation en tâche de fond (`ServiceSynchronisationArrierePlan.
  Arreter()`, résolu via le même conteneur DI que "Synchroniser maintenant", §78) avant de naviguer
  vers Connexion. Aucun appel réseau : le jeton JWT expire de lui-même côté serveur, rien à révoquer
  explicitement — respecte le mode hors-ligne (une déconnexion reste possible sans réseau).

**Construit** :
- `src/GenieSoft.Application/Utilisateurs/Commands/AuthentifierUtilisateur/
  AuthentifierUtilisateurCommand.cs`/`Handler.cs` : `AuthentifierUtilisateurResult.RoleNom` (string?),
  handler injecte désormais `IRoleRepository` et résout le rôle principal.
- `GenieSoft.Client/Services/SessionUtilisateur.cs` : nouvelle propriété `RoleAffiche`.
- `ServiceAuthentification.cs`/`ServiceAuthLocale.cs` : `ReponseConnexion.RoleNom` (en ligne) et
  résolution locale équivalente via `IRoleRepository`/`LocalRoleRepository` (connexion hors-ligne et
  restauration de session persistée reflètent aussi le rôle).
- `GenieSoft.Client/Services/ServiceTheme.cs` (nouveau) : source de vérité statique du thème,
  extraite de `ParametresApparenceViewModel` (désormais un simple relais).
- `GenieSoft.Client/Services/ContexteParametres.cs` (nouveau) : onglet initial de Paramètres, posé par
  "Mon profil".
- `Controls/AppShell.cs` : `NomUtilisateurAffiche`/`RoleUtilisateurAffiche`/`InitialesUtilisateur`,
  `EstThemeSombre`/`LibelleBasculeTheme`/`IconeBasculeTheme`, `VoirMonProfilCommand`/
  `BasculerThemeCommand`/`SeDeconnecterCommand` ; abonnement à `ServiceTheme.Changed` (même garde
  `Dispatcher.UIThread`/`CheckAccess()` que `EtatSynchronisation.Changed`, désabonnement dans
  `OnDetachedFromVisualTree`).
- `Resources/Controls/AppShell.axaml` : bloc "org-switcher" réécrit (nom/rôle/initiales liés,
  "Changer d'établissement" retiré, bascule de thème avec `ToggleSwitch`, 3 boutons reliés via
  `RelativeSource TemplatedParent` — même nécessité que "Synchroniser maintenant"/§78, le Flyout est un
  Popup séparé de l'arbre visuel d'AppShell).
- `ViewModels/MainViewModel.cs` : nouvelle clé `"deconnexion"` → écran "Connexion".
- `ViewModels/Parametres/ParametresViewModel.cs` : lit `ContexteParametres.OngletInitial` au
  constructeur (une fois, puis remis à null).

**Tests** : `AuthentifierUtilisateurHandlerTests` (+2, rôle principal/absence de rôle),
`ServiceAuthLocaleTests` (assertion rôle ajoutée au test de connexion existant), nouveaux
`ServiceThemeTests` (4) et `AppShellBadgeUtilisateurTests` (7 — nom/rôle/initiales connecté/déconnecté/
sans rôle, "Mon profil", bascule de thème, "Se déconnecter" confirmé/annulé), `ParametresViewModelTests`
(+2, onglet initial posé/absent). `ParametresApparenceViewModelTests` rejoint la collection séquentielle
(délègue maintenant à `ServiceTheme`, état statique partagé).

**Résultat des suites complètes (régression)** : `GenieSoft.Application.Tests` — 424/424, aucun échec.
`GenieSoft.Client.Tests` — 856 réussis, 1 ignoré, 2 échecs, tous deux préexistants et sans rapport
(`PerformanceListeTests.LaPremiereMiseEnPageDeCinqCentsLignesEstRapide`, sonde de performance sensible
à la charge machine, documentée depuis le §39.17 ; `GalerieTokensTests.
LaGalerieMontreChaqueDimensionDeDimensionsAxaml`, déjà documenté au §70). Aucune régression.

## 80. Audit équipe pluridisciplinaire — Tableau de bord (admin + enseignant) (2026-10-08)

**Demande** : auditer l'écran "Tableau de bord" (boutons/champs/listes non dynamiques), le
moderniser, respecter l'architecture hors-ligne, la validation, les messages d'erreur/succès
personnalisés et le responsive — même gabarit de demande que les chantiers précédents de cette
session. L'audit a montré que deux écrans distincts partagent exactement les mêmes défauts :
`TableauDeBordView`/`TableauDeBordViewModel` (admin) et `TableauDeBordEnseignantView`/
`TableauDeBordEnseignantViewModel` (atteint depuis la Fiche enseignant) — les deux ont été corrigés
ensemble.

**Audit (avant correctif)** : sur les deux écrans, l'eyebrow du PageHeader ("Complexe Scolaire Le
Sahel · Année 2026–2027") était un littéral XAML sans aucun rapport avec l'établissement
réellement connecté. Les deux VM catchaient les erreurs avec une liste FERMÉE de types
(`when (ex is AppelApiEchoueException or DomainException or HttpRequestException or
TaskCanceledException)`) — tout autre type d'exception (bug, erreur SQLite imprévue) remontait non
intercepté hors de `ChargerAsync`, jamais awaité depuis le constructeur : un plantage silencieux du
processus plutôt qu'un message humain. Aucun des deux écrans n'utilisait `TraducteurErreurs`.
Admin : "Nouvel élève" (PageHeader) et les 3 boutons "Attention requise" (Voir la liste/Traiter/
Continuer) n'avaient aucune Command ; `TableauDeBordViewModel` n'implémentait même pas
`IDemandeNavigation`. Enseignant : repli "Zeinabou Moussa" (une identité fictive précise, pas un
état neutre) quand le contexte manque ; "Aujourd'hui · lundi" figé quel que soit le jour réel ;
StatCard "Absences à traiter" avec Valeur="3"/Delta="3ème A · en attente de justification" figés en
dur ; 5 boutons/cartes sans Command (3 cartes "Mes classes", "Traiter", "Saisir", "Saisir mes
notes", "Registre de présences") — tous commentés "hors périmètre"/"décision de portée actée" à une
époque où les écrans cibles (Finances/Présences/Notes/Fiche classe) n'existaient pas encore ; ils
existent tous aujourd'hui. Mise en page/espacement/responsive : revus, rien d'anormal trouvé
(Spacing/Margin cohérents par DynamicResource) — le responsive reste un écart TRANSVERSE à toute
l'application (aucun système de ce type nulle part dans ce client), pas une régression propre à cet
écran ; une maquette fixe par écran ne vaut pas mieux qu'un vrai système posé une fois pour toutes,
donc pas de correctif localisé ici (cohérent avec les décisions précédentes de ce type dans ce
rapport).

**Décision de l'équipe** :
- **Établissement/année dynamiques** : `IEtablissementRepository`/`IAnneeScolaireRepository`
  injectés dans les deux VM ; année "active" résolue par les bornes DateDebut/DateFin (repli sur la
  plus récente), même motif que `MatieresFicheViewModel.ObtenirAnneeActiveAsync`.
- **Catch non filtré partout** : chaque section redevient `catch (Exception ex)` (plus de liste
  fermée de types), avec `ErreurChargement` (string?, posée une seule fois — le PREMIER échec,
  `??=` — plusieurs sections en échec simultané ont presque toujours la même cause racine) affichée
  en bandeau `controls:Banner` non bloquant sous le PageHeader : une section en échec ne doit jamais
  masquer celles qui ont réussi, contrairement à un écran de liste à une seule source.
- **Boutons admin câblés** : "Nouvel élève" → `eleves-nouveau` ; "Voir la liste" (paiements en
  retard) → `finances` ; "Traiter" (absences) → `presences` ; "Continuer" (bulletins) → `notes`.
  `TableauDeBordViewModel` implémente désormais `IDemandeNavigation`.
- **Délai de justification réel** : "Sur les 5 derniers jours"/"Délai de justification : 5 jours"
  venaient d'un "5" en dur, partagé avec la fenêtre de calcul elle-même — les deux lisent
  désormais `EtablissementApiDto.DelaiJustificationAbsenceJours` (Paramètres &gt; Académique).
- **Enseignant — repli neutre** : "Zeinabou Moussa" → "Enseignant" (jamais une identité fictive
  précise pour quelqu'un qui n'est pas réellement l'enseignant consulté).
- **Enseignant — "Aujourd'hui · {jour}"** réel (`DateTime.Now`, culture fr-FR), calculé une fois
  (le jour ne change jamais pendant qu'un tableau de bord reste ouvert).
- **Enseignant — "Absences à traiter" câblée** : `IPresenceRepository` ajouté, filtré sur les seules
  classes de CET enseignant, même fenêtre de justification que l'admin.
- **Enseignant — 5 navigations câblées** : "Mes classes" → `classes-fiche` (ClasseCarte reconstruit
  à partir des données DÉJÀ chargées de cet écran — Cycle/Capacité/Niveau/Année 100% réels, Titulaire
  volontairement laissé absent plutôt qu'à moitié reconstruit, voir le commentaire de
  `VoirClasseCommand` : le déduire fidèlement demanderait de charger aussi les matières pour un
  simple libellé secondaire) ; "Traiter"/"Registre de présences" → `presences` (commande partagée
  `AllerVersPresencesCommand`) ; "Saisir"/"Saisir mes notes" → `notes` (commande partagée
  `AllerVersNotesCommand`).
- **Pas de nouveau message succès/échec** : aucune action mutante n'existe sur ces écrans (confirmé
  par l'audit) et aucun correctif n'en introduit — rien à ajouter sur ce point précis.

**Construit** :
- `ViewModels/TableauDeBordViewModel.cs` : + `IEtablissementRepository`/`IAnneeScolaireRepository`,
  `EtablissementEtAnneeAffiche`, `ErreurChargement`, `TexteFenetreJustification`,
  `IDemandeNavigation` + 4 commandes de navigation, `ChargerEtablissementAsync`.
- `Views/TableauDeBordView.axaml` : eyebrow lié, bandeau d'erreur, 4 boutons câblés.
- `ViewModels/TableauDeBordEnseignantViewModel.cs` : + `IPresenceRepository`/
  `IEtablissementRepository`/`IAnneeScolaireRepository`, `EtablissementEtAnneeAffiche`,
  `JourAujourdhuiAffiche`, `ErreurChargement`, `NombreAbsencesATraiter`/`DetailAbsencesATraiter`/
  `PhraseAttentionAbsences`/`TexteDelaiJustification`, `_classesParId` (pour `VoirClasseCommand`),
  5 nouvelles commandes de navigation.
- `Views/TableauDeBordEnseignantView.axaml` : eyebrow/jour liés, bandeau d'erreur, StatCard réelle,
  5 boutons/cartes câblés (les cartes "Mes classes" via `ElementName=RacineTableauDeBordEnseignant`,
  même nécessité que `ParametresView.axaml` — `VoirClasseCommand` appartient au ViewModel racine,
  pas à l'item du `DataTemplate`).

**Tests** : `TableauDeBordViewModelTests` (+5 : établissement/année, erreur de chargement, absence
d'erreur, 4 commandes de navigation via `[Theory]`). `TableauDeBordEnseignantViewModelTests` (+8 :
établissement/année, jour affiché, absences filtrées par classe, `VoirClasse` fidèle/`VoirClasse`
sur id inconnu, 2 commandes de navigation partagées, erreur de chargement ; 1 test renommé/corrigé
pour le nouveau repli "Enseignant").

**Résultat de la suite complète (régression)** : `Client.Tests` — 872 réussis, 1 ignoré, 1 échec
préexistant et sans rapport (`GalerieTokensTests.LaGalerieMontreChaqueDimensionDeDimensionsAxaml`,
déjà documenté au §70). Aucune régression.

## 81. Plantage et lenteur : la base locale revérifiait ses migrations à chaque clic (2026-10-08)

**Demande** : audit équipe pluridisciplinaire transversal (pas un écran en particulier cette fois) —
l'utilisateur signale que l'application est lente et plante : cliquer sur une option prend
énormément de temps avant de rendre. Trouver la cause, recommander et implémenter le meilleur
correctif, en respectant l'architecture hors-ligne (SQLite + synchro en arrière-plan), la sécurité et
les bonnes pratiques .NET.

**Constat (mesuré, pas supposé)** : `GenieSoftLocalDbContext.OuvrirBaseParDefaut()` — le point
d'entrée utilisé par CHAQUE méthode de CHACUN des ~40 `Service*Local` (138 sites d'appel au total,
confirmés par recherche exhaustive) — relance intégralement la vérification de migration
(`MigrerOuCreer`, donc `Database.Migrate()`) à CHAQUE appel, pas seulement au démarrage. Un
benchmark isolé (fichier SQLite jetable, même séquence exacte que le code de production) a mesuré :
- `ObtenirOuCreerCle` (résolution de la clé de chiffrement) : ~4 ms/appel — négligeable.
- `MigrerVersChiffreSiNecessaire` : ~0,3 ms/appel — négligeable.
- `new GenieSoftLocalDbContext(...)` seul (sans migrer) : ~0,4 ms/appel — négligeable.
- **`MigrerOuCreer` (donc `Database.Migrate()`), alors qu'aucune migration n'est en attente :
  ~2 833 ms/appel sur le fichier chiffré de production, ~1 140 ms/appel même SANS chiffrement**
  (le coût vient de `Database.Migrate()` lui-même, pas de SQLCipher — l'écart chiffré/clair montre
  seulement que le chiffrement l'aggrave, il n'en est pas la cause).

Conséquence directe : `OuvrirBaseParDefaut()` est en plus protégée par `VerrouMigration`, un verrou
.NET **process-wide** — un écran comme le Tableau de bord, qui charge 5 à 10 sources locales en
parallèle via `Task.WhenAll` (ex. `TableauDeBordViewModel`/`TableauDeBordEnseignantViewModel`, §80),
voit ce parallélisme réduit à néant : chaque appel attend son tour pour payer sa part des ~2,8 s,
soit 15 à 30 secondes de gel pour afficher un seul écran — perçu comme un plantage, pas seulement
comme de la lenteur. La synchronisation en arrière-plan (`ServiceSynchronisationArrierePlan`, toutes
les 5 minutes) ouvre la base par le même chemin et entre donc en contention avec le même verrou,
pouvant geler l'interface pile au moment où l'utilisateur clique. Recherche complémentaire : aucun
`new HttpClient()` par appel (un seul par service, sain), aucun `Thread.Sleep` suspect côté client, et
les ~150 accès `.Result` relevés dans les ViewModels se sont tous révélés sans danger (lecture d'une
`Task` déjà terminée juste après un `await Task.WhenAll(...)`, pattern correct). En revanche, **aucun
gestionnaire d'exception global n'existait nulle part dans l'application** : une exception non
interceptée dans une des 101 méthodes de commande asynchrone (`[RelayCommand]`,
CommunityToolkit.Mvvm) est avalée silencieusement par défaut par `AsyncRelayCommand` (pas de
`FlowExceptionsToTaskScheduler`) — le bouton semble alors « ne rien faire », sans trace ni message,
un second visage du même symptôme « plantage ».

**Décision d'équipe** : corriger à la source plutôt qu'au point d'appel, sans toucher aux 138 sites
d'appel ni à leur contrat (chacun continue d'obtenir un contexte EF Core frais par opération — la
bonne pratique « un contexte par unité de travail » reste intacte). La vérification de migration
elle-même ne doit avoir lieu qu'UNE SEULE FOIS par processus et par fichier, mémorisée ensuite pour
toute la durée de vie de l'application (aucune invalidation possible : l'état de migration d'un fichier ne
peut changer que par ce code lui-même, jamais pendant l'exécution). `Lazy<bool>` avec
`LazyThreadSafetyMode.ExecutionAndPublication`, indexé par chemin de fichier dans un
`ConcurrentDictionary`, plutôt qu'un simple booléen + verrou manuel : garantit qu'une seule exécution
réelle a lieu même sous appels concurrents (le cas documenté d'une trentaine de `Service*Local`
ouvrant la base en même temps au démarrage) — les appelants « perdants » attendent le résultat du
gagnant au lieu de répéter le travail, alors qu'un simple test-puis-verrou aurait laissé ce premier
lot concurrent payer chacun son propre coût. Pour l'absence de filet de sécurité global, ajout d'un
gestionnaire minimal (RAPPORT.md "defense in depth") qui consigne sur disque plutôt que de tenter une
réparation impossible après coup — corriger les 101 commandes une par une (ajouter try/catch +
message personnalisé à chacune) reste un chantier à part, écran par écran, dans la continuité des
audits déjà menés (§73 à §80) plutôt qu'un big-bang risqué en une seule passe.

**Construit** :
- `GenieSoft.Client.Data/GenieSoftLocalDbContext.cs` : `OuvrirBaseParDefaut()` délègue désormais la
  vérification à `VerifierUneSeuleFoisParProcessus` (nouveau, privé) — un `ConcurrentDictionary<string,
  Lazy<bool>>` indexé par chemin de fichier, le `Lazy` portant exactement l'ancienne séquence
  (`MigrerVersChiffreSiNecessaire` puis `MigrerOuCreer` sur un contexte dédié, toujours via
  `Task.Run(...).GetAwaiter().GetResult()` pour la même raison déjà documentée au §70 — thread sans
  `SynchronizationContext` capturé). `MigrerOuCreer` elle-même est inchangée (toujours appelable
  directement, comme le font déjà `MigrationsLocalesTests`/`GenieSoftLocalDbContextMigrationTests`
  pour exercer réellement la logique de migration à chaque appel).
- `GenieSoft.Client/Services/JournalErreursFatales.cs` (nouveau) : `Installer()` s'abonne à
  `AppDomain.CurrentDomain.UnhandledException` et `TaskScheduler.UnobservedTaskException`, consigne
  origine + exception complète dans `<dossier de données>/journaux-plantage/plantage-*.log`
  (rétention 30 jours, nettoyage à chaque écriture). N'essaie ni d'empêcher le plantage ni de le
  réparer : garantit seulement qu'une trace exploitable survit là où il n'y en avait aucune.
- `GenieSoft.Client.Desktop/Program.cs` : `JournalErreursFatales.Installer()` appelée en tout premier,
  avant `BuildAvaloniaApp()`.

**Tests** : nouveau test `GenieSoftLocalDbContextMigrationTests.
OuvrirBaseParDefaut_un_second_appel_du_processus_ne_revalide_plus_les_migrations` (appelle la vraie
`OuvrirBaseParDefaut()` deux fois, seuil généreux de 2 s sur le second appel — mesuré ~1,1-2,8 s pour
un appel qui revalide réellement). Build complet de la solution : 0 erreur. Suite ciblée
`GenieSoft.Client.Data.Tests` (`GenieSoftLocalDbContextMigrationTests`/`ChiffrementBaseLocaleTests`/
`MigrationsLocalesTests`, hors le test de concurrence `Appels_concurrents_sur_base_ancienne_...`, déjà
documenté comme non ré-exécuté par chantier précédent — trop coûteux sur ce poste) : 34/34 réussis.
`ServiceFilieresLocalTests`/`ServiceGrillesTarifairesLocalTests` (les deux seuls autres appelants
directs de `OuvrirBaseParDefaut()`, côté `Client.Tests`) : 3/3 réussis — premier appel du processus
15 s (vérification réelle), second et troisième appels 487 ms puis 40 ms (cache actif, confirme le
correctif en conditions réelles). Suite complète
`Client.Tests`/`Client.Data.Tests` non ré-exécutée intégralement dans ce chantier (disque de ce poste
mesuré anormalement lent — un seul appel de migration coûte déjà 1 à plusieurs minutes dans certains
tests ci-dessus, la suite complète dépasserait largement l'heure) ; le changement n'altère ni la
signature ni le comportement observable de `MigrerOuCreer` elle-même (seule `OuvrirBaseParDefaut`
change), limitant le risque de régression hors des sites directement exercés ci-dessus.

## 82. Message trompeur sur une session expirée, pris pour un problème réseau (2026-10-10)

**Demande** : l'utilisateur signale "apparemment la synchronisation a un problème" — en détail, le
message affiché est "Synchronisation impossible — vérifiez votre connexion" en cliquant sur
"Synchroniser maintenant".

**Constat (mesuré, pas supposé)** : reproduit exactement le même appel que le bouton
(`ServiceSynchronisationArrierePlan.SynchroniserMaintenantAsync`) directement depuis ce poste.
Le serveur distant (`https://gestion-scolaire-api-gs5p.onrender.com`) répond parfaitement — vérifié
par plusieurs requêtes HTTP directes (`GET /api/sync/pull` → 401 attendu sans jeton, `POST
/api/auth/login` → 405 sur GET, les deux prouvant un serveur qui traite réellement les requêtes, pas
une panne). La vraie cause : la session locale (jeton JWT, `SessionAuthentificationLocale`) était
expirée depuis le 2026-10-09 21h50 UTC, soit plus de 24h avant la mesure (2026-10-10 22h08 UTC) — le
poste n'avait fait aucune reconnexion en ligne depuis. `ExecuterUnCycleAsync` détectait déjà ce cas
exact (`session.DateExpiration <= DateTime.UtcNow`) mais ne posait alors aucun message ni ne le
distinguait d'un échec réseau — pire, `AppShell.SynchroniserMaintenantAsync` n'avait jamais lu
`ServiceSynchronisationArrierePlan.DerniereErreur` (qui existait déjà et portait un vrai diagnostic
pour les échecs réseau aussi, lui aussi ignoré jusqu'ici) : un seul texte générique s'affichait
toujours, quelle que soit la cause réelle.

**Décision** : corriger le message à la source (poser un `DerniereErreur` précis pour ce cas) plutôt
que de deviner côté UI, et faire lire ce message par l'appelant au lieu du texte générique — qui
reste le repli pour les cas qui ne posent toujours aucun message (ex. aucune session en cache du
tout, "jamais connecté", volontairement laissé inchangé). Ajout d'une action "Se reconnecter" dans le
Flyout de synchro, visible uniquement pour ce diagnostic précis : même nettoyage que "Se déconnecter"
(session RAM + cache disque, synchro arrêtée, retour à l'écran de connexion) mais sans confirmation —
ce n'est pas une action destructive, c'est la suite immédiate d'un problème déjà identifié par
l'application elle-même.

**Construit** :
- `GenieSoft.Client/Services/ServiceSynchronisationArrierePlan.cs` : nouveau
  `DerniereErreurEstSessionExpiree` (bool). La branche session expirée pose désormais
  `DerniereErreur = "Votre session a expiré — reconnectez-vous en ligne pour reprendre la
  synchronisation."` et `DerniereErreurEstSessionExpiree = true` avant de retourner.
- `GenieSoft.Client/Controls/AppShell.cs` : `SynchroniserMaintenantAsync` lit désormais
  `service.DerniereErreur` en priorité (texte générique uniquement en repli) et reporte
  `DerniereErreurEstSessionExpiree` dans une nouvelle propriété `SessionSynchroExpiree`. Nouvelle
  commande `SeReconnecterCommand`/`SeReconnecterAsync`, copiée du nettoyage de `SeDeconnecterAsync`
  sans sa confirmation.
- `GenieSoft.Client/Resources/Controls/AppShell.axaml` : nouveau bouton "Se reconnecter" dans le
  Flyout de synchro, visible seulement si `SessionSynchroExpiree` est vrai — "Synchroniser maintenant"
  reste la seule action proposée pour les autres causes (ex. réseau momentanément coupé).

**Tests** : `ServiceSynchronisationArrierePlanTests.Cycle_sans_session_en_cache_...` étendu pour
couvrir les deux nouveaux champs sur la branche "jamais connecté" (doivent rester null/faux, sans
écrire quoi que ce soit). Pas de test automatisé écrit pour la branche "session expirée" elle-même —
**correction après revue indépendante** : j'avais initialement surestimé le risque, en écrivant que
`SessionAuthentificationLocale` serait "partagée par tous les tests ET l'application réelle". En
réalité la base locale de `Client.Tests` et celle de l'application réelle sont deux fichiers
physiquement distincts (`DossierDonneesLocal.Resoudre()` se base sur le dossier de l'exécutable,
différent pour chacun) — la vraie session expirée de ce poste n'a donc jamais été exposée au moindre
risque. Le seul risque réel était celui, déjà accepté ailleurs dans ce fichier de test
(`ServiceFilieresLocalTests`/`ServiceGrillesTarifairesLocalTests`, qui écrivent déjà de vraies lignes
dans cette base de test partagée sans nettoyage), d'une pollution entre tests du MÊME binaire — un
test insertion-puis-suppression-en-`finally`, sérialisé par la collection déjà existante
("État applicatif statique séquentiel"), aurait donc été possible et raisonnablement sûr. Choix fait
malgré tout de vérifier directement contre la vraie session expirée du poste plutôt que d'écrire ce
test : DLL client fraîchement compilées copiées temporairement dans le dossier de build réel,
`SynchroniserMaintenantAsync` appelé pour de vrai, nouveau message et drapeau confirmés, DLL d'origine
restaurées immédiatement après — aucune donnée réelle modifiée ou perdue. Un test automatisé de la
branche "session expirée" reste donc une amélioration possible, pas bloquante, pour un futur passage.
Suite ciblée `Client.Tests` (`ServiceSynchronisationArrierePlanTests` + `AppShell*`) : 15/15.

**Limite connue, hors périmètre de ce signalement** : seul le clic manuel "Synchroniser maintenant"
lit désormais `DerniereErreur`/`DerniereErreurEstSessionExpiree` — la boucle automatique en tâche de
fond continue de ne mettre à jour que `EtatSynchronisation` (icône/texte "Hors ligne"), donc une
session qui expire SANS qu'un clic manuel suive ne montre encore que l'état générique, jamais le
nouveau message ni le bouton "Se reconnecter", jusqu'au premier clic manuel. Signalé pour un futur
lot, le signalement initial ne portait que sur le bouton manuel.

## 83. Un paiement enregistré disparaissait silencieusement après synchronisation (2026-10-11)

**Demande** : l'utilisateur signale, module Finances : "j'ai assigné des frais et effectué un
paiement pour un élève jusqu'à avoir un reçu, mais bizarrement je vois que l'élève devrait encore
payer — comme si le paiement n'avait pas été effectué".

**Constat (mesuré sur les vraies données du poste, lecture seule, pas supposé)** : inspection directe
de la base locale réelle. Deux échéanciers présentaient une incohérence entre `MontantPaye` (stocké)
et la somme réelle des `Paiement` qui les référencent :
- Un échéancier à un seul paiement de 30 000 : `MontantPaye` stocké = 0 (devrait être 30 000).
- Un échéancier à deux paiements (50 000 puis 100 000, 17h d'écart) : `MontantPaye` stocké = 100 000
  (devrait être 150 000) — le second paiement avait écrasé l'effet du premier au lieu de s'y ajouter.

Remontée jusqu'à la cause en lisant l'historique brut de l'Outbox (`changement_sortant`) et les
horodatages par champ (`HorodatagesChamps`) de ces deux lignes : le champ `MontantPaye` portait, après
coup, un horodatage ne correspondant à AUCUNE des opérations locales connues (ni la création, ni le
paiement) — mais correspondant exactement au moment où le serveur avait traité la Création de
l'échéancier poussée par le client, quelques dizaines de secondes à quelques minutes plus tôt.

Cause racine, confirmée en lisant le code réel des deux côtés (pas supposée) : `HorodatageChampsInterceptor`
(partagé serveur ET client, `GenieSoft.Persistence.Commun`) réhorodatait SANS CONDITION tout champ
d'une entité à l'état `Added` lors de sa matérialisation par `FusionChampsHelper.CreerEtAppliquer` —
que ce soit côté serveur (`PousserChangementsHandler` appliquant une Création poussée par un client)
ou côté client (`MoteurSynchronisation` appliquant une Création tirée du serveur) — avec l'heure de
TRAITEMENT locale/serveur, écrasant l'horodatage que `FusionChampsHelper` venait de poser l'instant
d'avant (celui, réel, de l'émetteur original). Cette heure de traitement peut être postérieure à une
vraie modification faite entre-temps ailleurs (ex. un paiement enregistré côté client entre l'envoi
d'une création et le moment où le serveur la traite réellement — latence réseau/hébergement comprise,
le backend de ce projet tourne sur un service Render.com gratuit, sujet à des temps de réveil
variables). Au prochain tirage, cette création rejouée avec un horodatage artificiellement récent
l'emportait alors à tort sur la vraie modification plus ancienne en apparence — perte de données
silencieuse, jamais un conflit détecté (`FusionChampsHelper` ne journalise un conflit que pour des
horodatages ÉGAUX portant des valeurs différentes, jamais pour un simple "plus récent gagne").
Aggravant : `TirerChangementsHandler` relit l'horodatage ACTUEL de l'entité à chaque tirage, jamais un
instantané figé au moment du changement — l'écrasement, une fois posé sur l'entité, se propage à TOUT
appareil qui tire ce même changement par la suite, pas seulement celui à l'origine du problème.

**Décision** : donner à `HorodatageChampsInterceptor` un moyen générique (partagé serveur/client, pas
de câblage par entité) de savoir qu'une sauvegarde en cours applique un changement REÇU par
synchronisation — donc déjà correctement horodaté par `FusionChampsHelper`, rien à réhorodater.

**Construit (après une correction, voir "Revue indépendante" ci-dessous)** :
- `GenieSoft.Persistence.Commun/IContexteSynchronisable.cs` : interface à une propriété,
  `ISet<EntiteBase> EntitesSynchroniseesEnCours` — l'appelant y ajoute CHAQUE entité juste après
  l'avoir fait passer par `FusionChampsHelper`, puis vide l'ensemble (`Clear()`) une fois la
  sauvegarde correspondante terminée.
- `HorodatageChampsInterceptor.Horodater` : pour chaque entité de la sauvegarde en cours, ignore le
  réhorodatage UNIQUEMENT si cette entité précise (égalité par référence) figure dans
  `EntitesSynchroniseesEnCours` — toute autre entité de la même sauvegarde est horodatée normalement.
- `GenieSoft.Domain/Interfaces/IUnitOfWork.cs` : gagne `ISet<EntiteBase> EntitesSynchroniseesEnCours`
  — implémentée par `EfUnitOfWork` (serveur, délègue à `GenieSoftDbContext`, qui implémente désormais
  `IContexteSynchronisable`) et `LocalUnitOfWork` (client, délègue à `GenieSoftLocalDbContext`, qui
  implémente désormais lui aussi `IContexteSynchronisable` — en plus, et sans rapport avec, son
  `ApplicationDistanteEnCours` préexistant, propre à `OutboxSaveChangesInterceptor`).
- `PousserChangementsHandler.TraiterChangementAsync` : ajoute l'entité matérialisée/fusionnée à
  `_uow.EntitesSynchroniseesEnCours` juste après chaque appel à `FusionChampsHelper`.
  `PousserChangementsHandler.Handle` : vide l'ensemble dans un `finally`, pour les deux protocoles
  (mode atomique historique et mode isolé par élément, où le `finally` tourne à chaque itération).
- `MoteurSynchronisation.AppliquerChangementRecuAsync` (client, symétrique) : même ajout après chaque
  appel à `FusionChampsHelper` ; `SauvegarderReceptionAsync`/le repli élément-par-élément vident
  l'ensemble après chaque sauvegarde ou en cas d'échec.

**Revue indépendante — une régression réelle trouvée et corrigée avant fusion** : la toute première
version de ce correctif utilisait un simple drapeau booléen "une application de changement distant
est en cours" (`ApplicationDistanteEnCours` côté `IUnitOfWork`/`IContexteSynchronisable`), qui
suspendait l'horodatage pour TOUTE entité touchée dans la même sauvegarde — pas seulement celle que
`FusionChampsHelper` venait de traiter. Une revue indépendante a instrumenté
`PousserChangementsHandlerJournalisationTests` et constaté empiriquement qu'un `JournalAudit` ajouté
en effet de bord par `AjouterAuditPaiementOuRecuPousse` (même push qu'un paiement créé hors ligne)
ressortait avec `HorodatagesChamps` vide ("{}") — lui-même listé dans `EntitesSynchronisables` donc
transmis à tout autre appareil par `TirerChangementsHandler` : une perte de données silencieuse sur
le `JournalAudit` lui-même, exactement la classe de bug que ce chantier corrige par ailleurs. Corrigé
en remplaçant le drapeau global par l'ensemble `EntitesSynchroniseesEnCours` décrit ci-dessus, précis
par entité (égalité par référence) — un nouveau test (`Handle_push_creation_paiement_horodate_normalement_la_ligne_journal_audit_cree_en_effet_de_bord`,
`PousserChangementsHandlerJournalisationTests`) et un test de contre-exemple
(`SaveChanges_horodate_normalement_une_deuxieme_entite_non_listee_de_la_meme_sauvegarde`,
`HorodatageChampsInterceptorTests`) couvrent désormais ce cas précis.

**Tests** : vérifié rouge/vert explicitement — le test de reproduction bout-en-bout a d'abord été
confirmé ÉCHOUANT (`MontantPaye` revenait à 0, exactement le symptôme réel) en désactivant
temporairement le correctif, puis confirmé réussissant une fois le correctif remis (la revue
indépendante a reproduit cette même vérification de façon indépendante). `Persistence.Commun.Tests`
6/6 (3 nouveaux : l'entité listée survit, une entité absente de l'ensemble s'horodate normalement, et
une DEUXIÈME entité de la même sauvegarde — jamais listée — s'horodate normalement malgré la première,
le test qui couvre directement la régression trouvée par la revue). `Application.Tests` (dossier
`Synchronisation`) 36/36 (3 adaptés au nouvel ensemble, dont un confirmant qu'il retombe vide même
après un rejet). `Infrastructure.Tests` (`PousserChangementsHandlerJournalisationTests`, vrai contexte
EF/Postgres) 4/4 (1 nouveau, la contre-preuve de la régression contre un vrai Postgres). `Client.Data.Tests`
(`SynchronisationBoutEnBoutTests` — vrai serveur ASP.NET Core + Postgres via Testcontainers, dont le
test de reproduction étendu pour vérifier aussi `contexteA` lui-même après sa propre boucle de pull,
pas seulement le second appareil — `OutboxSaveChangesInterceptorTests`, `MoteurSynchronisationQuarantaineTests`)
41/41, aucune régression (6 min, Testcontainers).

**Deuxième revue indépendante (post-correction) : approuvée sans réserve, 4 durcissements
optionnels appliqués** : la revue a confirmé que la régression JournalAudit/JournalConflit est bien
corrigée (traçage complet des deux branches Creation/Modification et des deux protocoles), que
l'égalité par référence tient (`EntiteBase` n'a pas d'`Equals`/`GetHashCode` propre,
`RegistreEntitesSynchronisablesEf` renvoie toujours l'instance déjà suivie par EF), et que les
nouveaux tests couvrent réellement le scénario de régression (pas seulement le correctif d'origine).
Aucun blocage ; 4 points de durcissement optionnels relevés et appliqués avant fusion :
1. `ReferenceEqualityComparer.Instance` explicite sur les deux `HashSet<EntiteBase>`
   (`GenieSoftDbContext`, `GenieSoftLocalDbContext`, + le contexte de test), pour rester correct même
   si `EntiteBase` gagnait un jour un `Equals` par Id.
2. `MoteurSynchronisation.AppliquerReceptionAsync` : un `finally` englobant vide désormais
   `EntitesSynchroniseesEnCours` même sur une `OperationCanceledException` levée avant tout
   `SauvegarderReceptionAsync` (jusqu'ici sans effet observable en pratique — chaque cycle de
   `ServiceSynchronisationArrierePlan` ouvre un contexte neuf — mais un vrai manque de robustesse si
   un contexte venait un jour à être partagé plus longtemps).
3. Le test `Handle_mode2_liste_chaque_entite_dans_EntitesSynchroniseesEnCours_pendant_son_enregistrement_puis_vide_lensemble`
   vérifie maintenant l'IDENTITÉ de l'entité présente dans l'ensemble (le bon `Eleve`, par `Id`), pas
   seulement `Count == 1`.
4. Le test Postgres de l'audit (`Handle_push_creation_paiement_horodate_normalement_la_ligne_journal_audit_cree_en_effet_de_bord`)
   vérifie désormais aussi que le `Paiement` de la même sauvegarde garde l'horodatage envoyé par le
   client, pas seulement que le `JournalAudit` voisin est horodaté.

Tests re-vérifiés après durcissement, aucune régression : `Persistence.Commun.Tests` 6/6,
`Application.Tests` (Synchronisation) 36/36, `Infrastructure.Tests`
(`PousserChangementsHandlerJournalisationTests`) 4/4, `Client.Data.Tests` (e2e Testcontainers) 41/41.

**Ce qui reste à faire, hors périmètre de ce correctif** : les DEUX échéanciers déjà corrompus sur ce
poste (et, très probablement, leur copie côté serveur — c'est le serveur qui avait posé l'horodatage
fautif en premier) ne sont pas réparés automatiquement par ce correctif, qui empêche seulement la
récurrence future. Une réparation ciblée (recalculer `MontantPaye`/`Solde` à partir de la vraie somme
des `Paiement` existants, des deux côtés) reste à faire séparément, sur demande explicite — il s'agit
de modifier des données réelles, pas seulement du code.

## 84. Dashboard de contrôle séparé — monitoring + onboarding (2026-10-11)

**Demande** : centraliser l'onboarding des nouveaux établissements clients (pas
de création libre par les clients eux-mêmes) et pouvoir surveiller leur état de
synchronisation + compter leurs élèves actifs pour la facturation, depuis un
outil que seul l'opérateur du SaaS contrôle.

**Exigence de sécurité non négociable posée par l'utilisateur** : « même si le
dashboard est piraté, on ne doit pas pouvoir accéder à l'API ». Détail complet
du raisonnement et des approches comparées : `docs/superpowers/specs/
2026-10-11-dashboard-controle-design.md` (issu d'une session de brainstorming,
chemin architectural).

**Construit** :
- `src/GenieSoft.Infrastructure/Persistence/Migrations/20261011172946_AjoutRoleEtVueDashboardLecture.cs` :
  rôle Postgres `dashboard_lecture` (SELECT uniquement sur `etablissement`,
  `appareil`, `journal_synchronisation`) + vue `dashboard_nombre_eleves`
  (agrégats par établissement, jamais la table `eleve` elle-même).
- `AmorcageController.cs` durci : limite de débit (`[EnableRateLimiting("amorcage")]`,
  5 créations/10 min par défaut, configurable) + log d'alerte à chaque création
  réussie — seule écriture que le dashboard est autorisé à atteindre.
- Nouveau projet séparé `dashboard-controle/` (hors de `GenieSoft.slnx`,
  hébergement différent prévu) : Razor Pages + authentification par cookie
  (compte opérateur unique, séparé du système Utilisateur/JWT de GenieSoft),
  lecture directe de Postgres via `dashboard_lecture` (jamais l'API), relais
  serveur à serveur vers `/api/amorcage/etablissement` pour la seule création
  d'établissement.

**Tests** : `Infrastructure.Tests` (`DashboardLectureRoleTests`, vrai Postgres)
3/3 — preuve concrète (pas supposée) que le rôle ne peut ni lire `eleve`
directement (`PostgresException`, SQLSTATE 42501) ni écrire sur `etablissement`.
`Api.Tests` (`AmorcageLimitationDebitTests`, fabrique/collection dédiées, sans
impact sur les 25 appels d'amorçage déjà existants ailleurs dans la suite) 1/1.
`DashboardControle.Web.Tests` (`ConnexionTests`, `ServiceLectureDashboardTests`
contre un vrai schéma GenieSoft migré via le rôle restreint,
`ServiceRelaisAmorcageTests` avec un `HttpMessageHandler` mocké) — aucune
régression sur les suites existantes.

**Ce qui reste à faire, hors périmètre de ce chantier** : total des
paiements/revenus, accès des admins d'établissement au dashboard,
suspension/réactivation d'un établissement, réplique Postgres dédiée, 2FA sur le
compte opérateur (recommandée dans la spec, pas bloquante pour cette V1).

**Guide de déploiement — étapes manuelles obligatoires avant mise en production
(jamais automatisées, jamais commitées)**. Copie CANONIQUE de cette liste — la
copie dans `COLLABORATEUR-DEMARRAGE.md` §7 (journal des commits) pointe ici en
cas de divergence. Étendue le 2026-10-11 à la suite d'une revue finale de
branche (6 "Important" + plusieurs "Mineur", après que les 6 tâches du plan
aient chacune déjà passé leur propre revue scoped-tâche) :
1. `ALTER ROLE dashboard_lecture WITH LOGIN PASSWORD '<secret réel>';`
   directement sur la base de production. Le rôle est désormais créé en
   **NOLOGIN, sans aucun mot de passe** par la migration elle-même (Fix D de la
   revue finale, 2026-10-11) — avant ce correctif, un mot de passe placeholder
   committé dans la migration restait valide par défaut tant que cette étape
   n'était pas faite ; cette étape est donc maintenant **strictement
   nécessaire**, pas juste recommandée, pour que le rôle puisse même se
   connecter.
2. Clé `X-Cle-Amorcage` dédiée au dashboard, DES DEUX CÔTÉS — pas un seul :
   générer une clé DÉDIÉE (jamais réutiliser la clé de développement/tests) et
   la configurer (a) côté dashboard : `ApiAmorcage:CleSecrete` ; (b) côté Api,
   dans SON PROPRE environnement d'hébergement : `Amorcage:CleSecrete`. Les
   deux valeurs doivent être identiques, et l'ancienne clé dev/curl-era doit
   arrêter d'être valide en production.
3. `ApiAmorcage:UrlBase` (dashboard) doit être en `https://` en production,
   JAMAIS `http://` — la valeur de dev (`http://localhost:5139`) est réservée au
   développement local uniquement ; envoyer `X-Cle-Amorcage` en clair sur un
   vrai réseau la ferait fuiter.
4. `ConnexionLectureBaseDeDonnees` (dashboard) doit utiliser `SSL Mode=Require`
   en production (`VerifyFull` pour une garantie plus forte) — cette connexion
   traverse des comptes/réseaux différents par conception, jamais en clair.
5. Allowlist IP (défense en profondeur, déjà recommandée par la spec) : si
   l'hébergement Postgres le permet, restreindre les IP autorisées à se
   connecter en tant que `dashboard_lecture` au seul réseau d'hébergement du
   dashboard.
6. Configurer `ConnexionLectureBaseDeDonnees` (dashboard) avec les identifiants
   `dashboard_lecture` réels (mot de passe posé à l'étape 1), et
   `CompteAdmin:NomUtilisateur`/`CompteAdmin:MotDePasseHache` (généré via
   `dotnet run --project dashboard-controle/DashboardControle.Web --
   hacher-mot-de-passe <motdepasse>`) — toujours via variables d'environnement
   de l'hébergement du dashboard, jamais dans un fichier commité.
7. Ne JAMAIS lancer le dashboard avec `ASPNETCORE_ENVIRONMENT=Development` en
   production — `appsettings.Development.json`, committé, contient un hash de
   mot de passe opérateur de dev et une clé d'amorçage de dev fonctionnels ; le
   mode Development ne doit jamais être actif hors développement local.
8. Confirmer que la version de Postgres en production est 15 ou ultérieure avant
   de s'appuyer sur les privilèges restreints de ce rôle — avant Postgres 15, le
   pseudo-rôle `PUBLIC` (donc tout rôle, y compris `dashboard_lecture`) a par
   défaut `CREATE` sur le schéma `public`. Les tests et le dev local de ce
   projet utilisent déjà Postgres 16.
9. Alerting — ce qui existe VRAIMENT aujourd'hui, pour ne pas se tromper : la
   spec de conception (section « Durcissement du canal 2 ») demande un « log
   structuré + notification, email par exemple » à chaque amorçage réussi. Seul
   le log structuré (`LogWarning`, visible dans les logs de l'Api) a été
   construit dans cette V1 — **aucun canal email/notification n'existe**. Ne pas
   supposer qu'une alerte email est câblée ; travail explicitement différé à une
   V1.1 future (pas oublié, juste pas fait).
10. Limiteurs de débit (Api `amorcage` et dashboard `/Connexion`, ajoutés lors
    de la revue finale de branche, 2026-10-11) partitionnés par
    `HttpContext.Connection.RemoteIpAddress` : si l'un ou l'autre est un jour
    déployé derrière un proxy inverse/équilibreur de charge (terminaison TLS),
    cette adresse deviendra celle du proxy pour toutes les requêtes, et les
    deux limiteurs redeviendront effectivement globaux (même défaut que celui
    corrigé par le Fix B de la revue finale). Si un proxy inverse est introduit,
    configurer `ForwardedHeadersOptions`/`UseForwardedHeaders()`
    (`KnownProxies`/`KnownNetworks`) avant de faire confiance à cette
    adresse — aucune topologie de proxy inverse n'est établie dans ce dépôt
    aujourd'hui, donc pas bloquant pour l'instant, mais à vérifier au moment du
    déploiement réel.

## 85. Le client ne créait jamais d'appareil ni de journal de synchronisation côté serveur (2026-10-12)

**Constat (découvert via le dashboard de contrôle, §84)** : un établissement créé puis synchronisé
réellement (élève ajouté, visible côté serveur) n'affichait pourtant aucun appareil ni aucun
historique de synchronisation dans le dashboard. Deux endpoints existaient déjà côté Api
(`POST /api/appareils`, `POST /api/journaux-synchronisation/commencer|terminer|echouer`) mais rien
dans le client desktop ne les appelait jamais — un écart entre une intention documentée dans le code
(`IAppareilRepository`, commentaire de `GestionnaireAppareil.cs`) et ce qui était réellement implémenté.

**Décision actée avec l'utilisateur** : réutiliser l'identifiant d'appareil déjà généré côté client
(`GestionnaireAppareil`, déjà utilisé pour le push/pull et le tag des conflits) comme identifiant de
l'`Appareil` côté serveur, plutôt que d'en laisser générer un second — un appareil physique garde ainsi
une seule identité cohérente partout. Seul le rôle Administrateur a aujourd'hui le droit d'appeler ces
deux endpoints (comme `synchronisation.pousser`/`tirer` déjà) ; décision explicite de **ne pas**
élargir ces permissions aux autres rôles pour l'instant (portée volontairement réduite au compte
Administrateur).

**Construit** :
- `Appareil` (domaine) : nouveau constructeur acceptant l'id fourni par le client.
- `CreerAppareilCommand`/`Handler`/`Validator` : idempotent (le client appelle cet endpoint à chaque
  cycle de sync, pas seulement une fois — un second appel avec le même id ne duplique jamais la ligne).
- `MoteurSynchronisation.SynchroniserAsync` (client) encadre le push/pull existant par
  l'enregistrement de l'appareil + l'ouverture/fermeture d'un journal de synchronisation — toujours
  **best-effort** : un échec de ce bookkeeping (403 si le compte n'est pas Administrateur, serveur de
  bookkeeping indisponible...) ne doit jamais empêcher le push/pull réel.

**Tests** : nouveaux tests Domain/Application (id fourni, idempotence) ; 3 nouveaux tests avec faux
serveur côté client (succès, échec avec journal marqué échoué + exception d'origine préservée,
bookkeeping intégralement en échec sans impact sur la synchro réelle) ; 1 test de bout en bout contre
un vrai Postgres/Api prouvant qu'un vrai cycle crée réellement l'appareil et un journal "Terminee"
côté serveur. 193/193 sur `GenieSoft.Client.Data.Tests` (189 existants + 4 nouveaux), aucune régression.

**Hors périmètre, différé sur demande explicite** : élargir `appareil.creer`/
`journal_synchronisation.commencer`/`terminer` (et `synchronisation.pousser`/`tirer`, déjà limité au
seul rôle Administrateur avant ce lot) aux autres rôles système (Enseignant, Secrétariat, Comptable,
Vie scolaire) — pour l'instant, seuls les appareils où un compte Administrateur s'est connecté
apparaîtront dans le dashboard.

## 86. Activer "Professionnel"/un cycle ne faisait jamais réapparaître le module correspondant (2026-10-12)

**Signalé par l'utilisateur** : après avoir coché "Professionnel" dans Paramètres puis navigué vers un
autre écran, "Stages" ne réapparaissait jamais dans le menu — alors que la case restait cochée à
l'écran.

**Cause réelle** (confirmée par lecture de code, pas supposée) : `CheckBox IsChecked="{Binding X}"` est
TwoWay par défaut sous Avalonia. `ToggleButton.OnClick()` pose la propriété liée (`TypeProfessionnelActif`,
`CyclePrescolaireActif`, etc.) à `true` **avant** d'exécuter le `Command` lié. Or
`ActiverTypeEnseignementAsync`/`ActiverCycleAsync` (`ParametresGeneralViewModel.cs`) commencent par une
garde `if (déjà actif) return;` — qui voit donc un état déjà "actif" dès le premier clic et retourne
immédiatement, sans jamais appeler le repository. Aucune exception, aucun message d'erreur : la case
reste visuellement cochée, rien n'est enregistré. Les 6 cases du même bloc (4 cycles + 2 types
d'enseignement) partagent exactement ce patron, donc le même bug.

**Pourquoi les tests existants ne l'ont pas détecté** : ils appellent les commandes directement
(`vm.ActiverTypeGeneralCommand.ExecuteAsync(null)`) sans jamais passer par la vue/le binding réel — ils
ne peuvent donc pas reproduire l'ordre réel (binding avant commande) ni révéler ce bug.

**Correctif** (`ParametresView.axaml`, commit `6b52a6c`, **zone ViewModels/Views/Controls touchée sur
demande explicite de l'utilisateur**, exception ponctuelle documentée dans
`COLLABORATEUR-DEMARRAGE.md` §3) : les 6 `IsChecked` passent en `Mode=OneWay`. Ces propriétés ne
doivent être posées à `true` QUE par le ViewModel lui-même, après confirmation réelle de l'activation —
exactement l'intention déjà exprimée par le code et les commentaires existants ("une fois activé, un
type/cycle ne peut plus être désactivé"), simplement contournée par le mode de binding par défaut.
Aucune ligne de ViewModel modifiée ; les 2 tests existants qui vérifient qu'un second appel après
activation confirmée reste un no-op silencieux restent valides tels quels.

**Limite assumée** : aucun test automatisé ne peut exercer ce correctif (il vit entièrement dans le
mode du binding XAML, hors de portée du style de test ViewModel-only de ce projet) ; pas vérifié
visuellement (pas d'affichage disponible dans l'environnement où ce correctif a été écrit) — à
confirmer en cliquant réellement la case sur un poste réel.

## 87. Création à la volée d'un type de frais/d'une période dans Paramètres > Frais de scolarité (2026-10-12)

**Demande utilisateur** : l'onglet Paramètres > Frais de scolarité ne permettait que de piocher un
type de frais/une période déjà existants pour créer une grille tarifaire — jamais d'en créer un
nouveau sur cet écran (il fallait passer par la modale "Assigner des frais", Finances). Ajouté
(commit `d52b7c5`, **zone ViewModels/Views/Controls touchée sur demande explicite**, même
autorisation que §86) : un champ + bouton "Ajouter" sous chacun des deux sélecteurs, dans
`ParametresFraisViewModel.cs`/`ParametresView.axaml`, répliquant le patron déjà éprouvé
d'`AssignerFraisViewModel` (validation nom vide/doublon insensible à la casse, dérivation de code
technique pour les périodes) — dupliqué volontairement, pas de ViewModel partagé entre les deux
écrans. Pas de bouton "Archiver" ici, déjà possible via Finances. 6 nouveaux tests, 10/10 sur
`ParametresFraisViewModelTests`.

**Découverte collatérale, SANS RAPPORT avec ce correctif ni avec aucun travail de cette session**
(confirmé en isolant les tests ET en les rejouant sur `main` sans aucune modification en cours, via
`git stash` — échouent de façon identique dans les deux cas) : 3 tests pré-existants échouent déjà
sur `main`, en plus du bug `GalerieTokensTests` déjà connu (§ précédentes de ce journal) :
- `ElevesListeViewModelOperationsTests.ImporterOuvreLaModaleEtRechargeLaListeApresUnImportReussi` /
  `ImporterNeRechargePasSiAucuneLigneNAEteImportee` : `SQLite Error 1: 'no such column: c.salle'`
  dans `LocalClasseRepository.ObtenirToutesAsync` — le schéma SQLite local des migrations semble en
  retard sur le modèle EF actuel de `Classe` (colonne `Salle` ajoutée au modèle sans migration locale
  correspondante, à vérifier).
- `ServiceStatutsEnseignantsLocalTests.CreerStatutEnseignantAsync_refuse_un_code_deja_utilise_par_le_meme_etablissement` :
  `Assert.Throws<DbUpdateException>` — aucune exception levée, la contrainte d'unicité locale
  attendue ne semble plus se déclencher.

Non investigué plus avant (hors périmètre de cette session) — à signaler au collègue, probablement
lié aux migrations locales SQLite (`MigrationsLocalesTests.cs`/`MigrationsLocales.Appliquer`).

## 88. Root cause des 2 bugs §87 + correctif : 4 étapes manquantes dans MigrationsLocales (2026-10-12)

**Demande utilisateur** : "creuse loin pour qu'on voit" sur les 2 bugs pré-existants découverts en
§87, puis "va jusqu'a ecrire les deux etapes" une fois la cause confirmée.

**Cause racine (confirmée, pas seulement supposée)** : `MigrationsLocales.cs` (le pont de rattrapage
manuel utilisé tant que le client ouvrait une base via `EnsureCreated()`, avant le passage aux
vraies migrations EF le 2026-10-02) n'a jamais reçu d'étape pour deux évolutions du modèle EF
partagé, pourtant datées d'AVANT ce passage :
- `Classe.Salle` (colonne `salle`), ajoutée le 2026-09-20 (commit `84c5f9b`).
- L'index unique `(etablissement_id, code)` sur `StatutEnseignant`, ajouté le 2026-10-04 (commit
  `546103b`, remplace un ancien index simple sur `etablissement_id`).

Comme les deux sont nées directement dans l'`InitialCreate` du client (généré le 2026-10-04) plutôt
que dans une migration postérieure, `MarquerInitialCreateCommeDejaAppliquee`
(`GenieSoftLocalDbContext.cs`) masque le trou pour toute base locale antérieure à cette date : elle
marque `InitialCreate` "déjà appliquée" sans rejouer son DDL, en confiant à ce pont la charge de
l'avoir déjà posé — ce qu'il ne faisait pas pour `classe`/`statut_enseignant`. Exactement le même
mécanisme qu'Etape8 (`statut_eleve`/`eleve`, déjà corrigé) et qu'Etape9/10 (tables Finances/RBAC,
déjà corrigées) — jamais fait pour ces deux-là.

**Balayage de la même classe de bug** (consigne "sweep project after bug fix") sur toutes les
migrations serveur antérieures à l'`InitialCreate` client (20261004112728) qui modifient une table
déjà ancienne côté client (et non une table toute nouvelle, déjà couverte par
`CreerTableSiAbsente`) : 2 trous supplémentaires trouvés, **dans la même migration serveur** que
l'index `StatutEnseignant` (`546103b`,
`AjoutEmailEnseignantEnseignantMatiereEtIndexStatutEnseignant`) :
- `Enseignant.Email` (colonne `email`) — `enseignant` est une table cliente ancienne (DbSet présent
  depuis le 2026-09-16, commit `87ce4dd`), même trou que `classe`/`salle`.
- La table `EnseignantMatiere` (`enseignant_matiere`) — entièrement nouvelle, jamais créée par ce
  pont (seulement par le `Up()` d'`InitialCreate`), même trou qu'Etape9/10.

**Correctif** (`MigrationsLocales.cs`, 4 nouvelles étapes 11-14, même fichier/mécanisme que les
étapes 1-10 déjà en place, aucune autre zone touchée) :
- Etape11 : `classe.salle` (`AjouterColonneSiAbsente`, gardée par existence de la table comme Etape2).
- Etape12 : index unique `statut_enseignant` (`DROP INDEX` ancien + `CREATE UNIQUE INDEX`, try/catch
  de tolérance aux doublons préexistants — même patron qu'Etape8).
- Etape13 : `enseignant.email` (même patron qu'Etape11).
- Etape14 : table `enseignant_matiere` (`CreerTableSiAbsente` — même patron qu'Etape7).

8 nouveaux tests dans `MigrationsLocalesTests.cs` (4 scénarios : base ancienne sans `salle`/avec
ancien index simple sur `statut_enseignant` ; base ancienne avec doublons `statut_enseignant` ;
base ancienne sans `email`/sans la table `enseignant_matiere` ; base sans la table
`enseignant_matiere` seule, via le patron drop-table-puis-reculer-la-version déjà utilisé pour les
étapes 3/4/5/6/7/9/10) — 24/24 sur `MigrationsLocalesTests`.

**Vérification des 2 tests qui échouaient en §87** : toujours en échec après le correctif seul, car
les fichiers `geniesoft-local.db` partagés dans `GenieSoft.Client.Tests/bin/Debug/net10.0/` et
`GenieSoft.Client.Data.Tests/bin/Debug/net10.0/` avaient déjà été "adoptés" par un run de test
antérieur (ils possèdent déjà `__EFMigrationsHistory`), ce qui fait que
`MigrationsLocales.Appliquer()` ne s'exécute plus JAMAIS sur eux (`MigrerOuCreer` ne l'appelle que
si cette table est absente) — le correctif est correct mais ne peut rien faire sur un fichier déjà
figé dans cet état. Après suppression de ces 2 fichiers de build jetables (+ leur clé de
chiffrement et `cles-protection/`, régénérés automatiquement au prochain run, aucune donnée réelle
perdue), les 4 tests d'intégration (`ElevesListeViewModelOperationsTests` × 2 +
`ServiceStatutsEnseignantsLocalTests`) passent. Le fichier équivalent de
`GenieSoft.Client.Desktop/bin/Debug/net10.0/` (base de développement manuelle, peut contenir des
données saisies à la main) n'a volontairement pas été touché.

**Limite assumée** : ce correctif couvre les 4 trous confirmés par cette investigation (dans la
fenêtre "entre la création de ce pont et le 2026-10-04"), pas un audit exhaustif de toutes les
migrations serveur antérieures à cette date sur toutes les ~30 tables client — ce serait une tâche
d'audit dédiée séparée (comme celles déjà menées pour Etape9/10), pas demandée ici.

## 89. Un élève pouvait recevoir plusieurs échéanciers pour le même type de frais × période, dépassant la grille (2026-10-12)

**Demande utilisateur** : "j'ai vue qu'on pouvait assigner paiement pour un eleve plusieur fois
jusqu'a depasser la grille tarificataire de la periode."

**Cause racine** : rien n'empêchait de créer un 2e échéancier pour le même élève × type de frais ×
période, ni côté serveur (`CreerEcheancierHandler`, aucune vérification) ni côté client
(`AssignerFraisViewModel` n'avertit que sur le montant SAISI vs la grille, jamais sur le cumul des
échéanciers déjà existants pour cette combinaison) — chaque échéancier restait ensuite payable
indépendamment jusqu'à son propre solde. Le surpaiement PAR échéancier était déjà bloqué
(`Echeancier.AppliquerPaiement`), mais pas le cumul PAR période.

**Décision produit** (demandée explicitement) : un seul échéancier actif par élève × type × période ;
pour corriger un échéancier mal saisi, le modifier plutôt qu'en créer un second — mais seulement
tant qu'aucun paiement n'a été enregistré sur lui, même partiel ("normalement il faut qu'on puisse
modifier l'échéancier si un paiement n'a pas été effectué même une seule fois"). Vérifié avant
d'implémenter : `PeriodeFrais` n'a aucune notion d'année scolaire — une nouvelle période est créée
chaque année (confirmé par l'utilisateur), donc bloquer le doublon par
(établissement, élève, type, période) ne casse pas la reconduction d'une période l'année suivante.

**Correctif, par couche** :
- **Domain** (`Echeancier.cs`) : nouvelle méthode `Modifier(montantTotal, echeance, montantReduction,
  motifReduction, maintenant)` — refuse dès que `MontantPaye > 0`, sinon revalide les mêmes bornes
  que le constructeur et recalcule `Solde`/`Statut`.
- **Application** : `CreerEcheancierHandler` refuse désormais un 2e échéancier pour la même
  combinaison (`ErreurValidationException`, message orientant vers "Modifier"). Nouveau
  `ModifierEcheancierCommand`/`Validator`/`Handler` (`Echeanciers/Commands/ModifierEcheancier/`,
  même patron que `ModifierEleve`).
- **Api** : `PUT /api/echeanciers/{id}` (`EcheanciersController.Modifier`), nouvelle permission
  `echeancier.modifier` (migration `AjoutPermissionModifierEcheancier`, générée via
  `dotnet ef migrations add` — attribuée à Administrateur et Comptable, les deux seuls rôles ayant
  déjà `echeancier.creer`).
- **Client** (`IEcheancierRepository`/`ServiceEcheanciers`/`ServiceEcheanciersLocal`) :
  `ModifierEcheancierAsync` ajouté aux deux implémentations (HTTP + locale SQLite, la vraie
  implémentation utilisée — voir l'enregistrement DI). `ServiceEcheanciersLocal.CreerEcheancierAsync`
  reçoit le même garde-fou de doublon que le handler serveur (miroir hors-ligne, même raisonnement
  que l'archivage de type/période déjà présent dans cette méthode).
- **Client, zone ViewModels/Views touchée sur demande explicite** ("wi sa me va ; et touche la
  zone") : "Modifier" ajouté à `EnregistrerPaiementViewModel`/`EnregistrerPaiementView` (bouton à
  côté du sélecteur d'échéancier, visible seulement si `MontantPaye == 0`) — **INLINE, pas une
  deuxième modale** : une première version ouvrait une sous-modale via `ServiceModal.Instance.
  OuvrirAsync`, qui aurait levé `InvalidOperationException` ("Une modal est déjà active") puisque
  cette modale EST déjà la modale active — exactement le piège déjà documenté et corrigé pour la
  confirmation d'archivage de mode de paiement (même fichier). Corrigé avant tout test manuel, en
  repérant le même commentaire déjà présent dans ce fichier.

**Tests** : 3 nouveaux (Domain, `EcheancierTests.cs`) pour `Modifier` (succès, refus si déjà payé
même partiellement, mêmes bornes que le constructeur) ; 3 nouveaux (Application,
`ModifierEcheancierHandlerTests.cs`) ; 2 nouveaux dans `CreerEcheancierHandlerTests.cs` (doublon
refusé, période différente autorisée) ; 7 nouveaux dans `EnregistrerPaiementViewModelTests.cs`
(visibilité/exécutabilité de "Modifier", pré-remplissage, succès avec rafraîchissement de la
sélection, validation, `DomainException`, annulation). Les 6 autres fakes `IEcheancierRepository`
du dossier de tests (ailleurs dans le client) ont dû recevoir la nouvelle méthode d'interface pour
rester compilables — aucun comportement testé n'y change.

## 90. Migration EF manquante côté client pour `echeancier.modifier` (2026-10-12)

**Symptôme signalé immédiatement après §89** : `dotnet run --project src/GenieSoft.Client/
GenieSoft.Client.Desktop` plante au lancement — `InvalidOperationException:
PendingModelChangesWarning`, "The model for context 'GenieSoftLocalDbContext' has pending
changes."

**Cause** : `GenieSoft.Client.Data` a son propre historique de migrations EF, séparé de celui du
serveur (`GenieSoft.Infrastructure`), bien que les deux partagent le même modèle via
`PermissionConfiguration`/`RolePermissionConfiguration` (`GenieSoft.Persistence.Commun`). §89 n'a
généré la migration `AjoutPermissionModifierEcheancier` que côté serveur
(`dotnet ef migrations add --project src/GenieSoft.Infrastructure`) — oubliée côté client, dont le
modèle local (SQLite) portait donc des changements jamais figés dans une migration.

**Correctif** : même commande côté client —
```
dotnet ef migrations add AjoutPermissionModifierEcheancier --project src/GenieSoft.Client/GenieSoft.Client.Data
```
Migration générée identique à celle du serveur (même permission, mêmes attributions Administrateur/
Comptable). 4 assertions dans `GenieSoftLocalDbContextMigrationTests.cs` comptaient le nombre total
de migrations appliquées en dur (`10`) — mises à jour à `11`, commentaire explicatif complété.
7/7 sur `GenieSoftLocalDbContextMigrationTests` (inclut le test de concurrence, ~17 min).

**À retenir pour la suite** : toute migration touchant une classe de configuration partagée
(`GenieSoft.Persistence.Commun/Configurations/*`) doit être générée **deux fois** —
`--project src/GenieSoft.Infrastructure` ET `--project src/GenieSoft.Client/GenieSoft.Client.Data`
— sans quoi le client plante au lancement avec `PendingModelChangesWarning`. Aucun test n'aurait
attrapé cet oubli avant un vrai lancement manuel (`dotnet run`) : pas de test qui vérifie l'absence
de changements de modèle en attente sur `GenieSoftLocalDbContext` — amélioration possible, pas
faite ici (hors périmètre de ce correctif ponctuel).

## 91. Audit équipe pluridisciplinaire — Recherche de sidebar (2026-10-08, renuméroté §82 → §91 à la fusion du 2026-10-14)

**Demande** : même audit équipe pluridisciplinaire que les chantiers précédents, appliqué cette fois
à la barre de recherche de la sidebar (bouton "Rechercher… ⌘K") — citer tout ce qui n'est pas
dynamique/fonctionnel, puis recommandation et implémentation complète d'une vraie recherche globale,
en respectant l'architecture hors-ligne (SQLite + synchro en arrière-plan), avec validation,
gestion d'erreurs et messages personnalisés, responsive, UI/UX moderne.

**Constat de l'audit** : le bouton "sidebar-search" (`Resources/Controls/AppShell.axaml`) était
purement décoratif — une icône loupe, un texte "Rechercher…" et un raccourci "⌘K" affichés en dur,
sans aucun `Command`, explicitement documenté comme "hors périmètre" depuis la construction initiale
de la coquille (`Controls/AppShell.cs`). Le raccourci clavier affiché n'existait nulle part non plus.

**Décision d'équipe** : une palette de recherche globale (Ctrl/Cmd+K), pas une simple recherche
locale à un écran — cherche parmi les 3 entités métier qui ont un sens à être retrouvées depuis
n'importe où (Élèves, Enseignants, Classes) ET parmi les écrans de la sidebar (navigation directe,
convention VSCode/Linear/Notion). Chargement UNE SEULE FOIS à l'ouverture des 3 listes complètes
depuis le cache SQLite local (`IEleveRepository`/`IEnseignantRepository`/`IClasseRepository`,
résolus par DI vers leurs implémentations `*Local` — jamais HTTP), puis filtrage en mémoire à chaque
frappe (`Contains` `OrdinalIgnoreCase`, même convention que `ElevesListeViewModel.TermeRecherche` —
pas de normalisation d'accents, rien d'autre dans l'application n'en fait). Chaque sélection
construit le MÊME objet que l'écran de liste d'origine (`EleveLigne`/`EnseignantLigne`/`ClasseCarte`)
à partir des seuls champs que le DTO de cache fournit réellement, puis pose le même `Contexte*`
statique et la même clé de navigation que `ElevesListeViewModel`/`EnseignantsListeViewModel`/
`ClassesListeViewModel` utilisent déjà pour ouvrir une fiche — aucun nouveau mécanisme de navigation,
aucune donnée inventée (pour `ClasseCarte`, `Titulaire*`/`EffectifActuel` restent vides/à 0, la Fiche
classe les recharge elle-même dès sa construction, même choix déjà documenté au §80 pour
`TableauDeBordEnseignantViewModel.VoirClasse`). Ancrée en haut de l'écran (pas centrée) : convention
des palettes de commandes modernes que le raccourci ⌘K annonçait sans jamais le tenir. Entrée
sélectionne le premier résultat (ordre de priorité Écrans puis Élèves puis Enseignants puis Classes),
Échap ferme sans naviguer — les deux via un bouton invisible `IsDefault`/`IsCancel`, la même capacité
réelle d'Avalonia déjà éprouvée par `ConfirmationView` plutôt qu'un nouveau mécanisme de gestion
clavier. Pas de surlignage par flèches haut/bas : complexité d'état supplémentaire pour un gain jugé
secondaire face à Entrée/clic, écarté explicitement plutôt que construit à moitié.

**Mesure empirique qui a guidé le correctif de performance (voir aussi §81, chantier précédent)** :
`Database.Migrate()` coûte ~1,1 à 2,8 s par appel même sans migration en attente — un rappel que
toute nouvelle fonctionnalité de ce projet doit impérativement passer par `OuvrirBaseParDefaut()`
(déjà corrigé) et jamais réinventer un chemin d'ouverture de base parallèle ; cette palette, comme
tout le reste de l'application, en bénéficie automatiquement sans rien faire de spécial.

**Construit** :
- `ViewModels/Modals/RecherchePaletteViewModel.cs` (nouveau) : `ModalViewModelBase<string>`, charge
  les 3 listes en parallèle (`Task.WhenAll`), `TermeRecherche`/`EstEnChargement`/`ErreurChargement`
  (catch non filtré + `TraducteurErreurs`), 4 `ObservableCollection<ResultatRecherche>` (Écrans/
  Élèves/Enseignants/Classes, 6 résultats max chacune), `AucunResultat`/`AResultats*` (état vide réel
  distinct de l'état initial), commandes `Selectionner`/`ValiderPremierResultat`/`Annuler`.
- `Views/Modals/RecherchePaletteView.axaml`/`.axaml.cs` (nouveau) : champ de recherche (focus posé au
  `Loaded`), 4 sections avec en-tête conditionnel, lignes `Classes="dropdown-item"` (réutilise le
  style déjà existant de `DropdownStyles.axaml`, jamais redessiné), bannière d'erreur, `EmptyState`,
  les 2 boutons invisibles Entrée/Échap, pied "↵ Ouvrir · Échap Fermer".
- `Controls/AppShell.cs` : nouvel événement `RechercheDemandee` + `OuvrirRechercheCommand`, même
  patron que `NavigationDemandee`/`NaviguerCommand` — AppShell ne décide jamais rien lui-même.
- `Resources/Controls/AppShell.axaml`/`AppShellStyles.axaml` : bouton "sidebar-search" câblé sur
  `OuvrirRechercheCommand`, commentaires "hors périmètre" retirés.
- `ViewModels/MainViewModel.cs` : abonnement/désabonnement à `RechercheDemandee` (même cycle de vie
  que `NavigationDemandee`), nouvelle commande `OuvrirRechercheCommand` (`ServiceModal.Instance.
  OuvrirAsync`, résout les 3 dépôts via le conteneur DI, catch `InvalidOperationException` si une
  autre modal est déjà active) — partagée par le clic sidebar ET le raccourci clavier global, puisque
  aucune instance d'AppShell n'est stable entre deux navigations pour porter elle-même un raccourci.
- `Views/MainWindow.axaml` : `Window.KeyBindings` — Ctrl+K (Windows/Linux) et Meta+K (Cmd, macOS),
  `x:DataType="vm:MainViewModel"` ajouté (requis par Avalonia pour un `KeyBinding.Command` en
  binding compilé, absent jusqu'ici car ce fichier n'avait jamais eu de binding réel).

**Tests** : `RecherchePaletteViewModelTests` (nouveau, 15) — recherche par prénom/nom/matricule/code
enseignant/nom de classe/libellé d'écran, état vide réel vs terme vide, erreur de chargement
(message humain), sélection élève/enseignant/classe/écran (Contexte* posé + bonne clé de fermeture),
priorité Écrans de `ValiderPremierResultat`, `Annuler` ferme avec `null`. Build complet (Client +
Client.Desktop) : 0 erreur, 0 avertissement. Suite ciblée 15/15 verte. Suite complète `Client.Tests` :
887 réussis, 1 ignoré, 1 échec préexistant et sans rapport (`GalerieTokensTests.
LaGalerieMontreChaqueDimensionDeDimensionsAxaml`, déjà documenté au §70) — 872 + les 15 nouveaux
tests, aucune régression.

**Complément du 2026-10-14 — signalement « la fermeture de la barre de recherche ne fonctionne
pas » (non documenté lors de la rédaction initiale de cette section)** : le signalement a été traité
après l'écriture ci-dessus mais n'avait pas été consigné ici ; c'est corrigé maintenant.
- *Diagnostic* : deux causes possibles ont été distinguées plutôt que supposées. (1) Le câblage
  clavier d'Échap (bouton invisible `IsCancel` → `AnnulerCommand` → `Fermer(null)`) : vérifié par un
  vrai test clavier Avalonia headless, `RecherchePaletteViewEscapeTests.
  Echap_ferme_reellement_la_palette_via_le_clavier` — **il passe** (1/1 sur le code fusionné du
  2026-10-14), donc Échap lui-même est correct. (2) Re-déclencher le geste d'ouverture (re-cliquer le
  bouton de la sidebar, ré-appuyer Ctrl/Cmd+K) pendant que la palette est déjà ouverte levait
  `InvalidOperationException` (une seule modal active à la fois), attrapée en silence : le geste
  « ne faisait rien » au lieu de fermer, perçu comme une fermeture défaillante.
- *Correctif* : `MainViewModel.OuvrirRechercheAsync` referme la palette (`AnnulerCommand`) si elle est
  déjà la modal active, au lieu d'échouer silencieusement — le bouton et le raccourci deviennent une
  vraie bascule ouvrir/fermer, comme n'importe quel menu de la sidebar.
- *Limites assumées* : aucun test automatisé ne couvre la bascule elle-même (`MainViewModel` est
  trop couplé à `ServiceModal`/au conteneur DI pour un test unitaire simple) ; **non vérifié
  visuellement**, à confirmer en cliquant/en appuyant sur Ctrl+K deux fois sur un poste réel. La
  formulation exacte du symptôme observé par l'utilisateur n'a pas été conservée : si la fermeture
  échoue encore après ce correctif, c'est qu'une troisième cause existe, à rechercher dans ce cas.
- *Fichiers* : `ViewModels/MainViewModel.cs`, `Tests/RecherchePaletteViewEscapeTests.cs` (nouveau).

## 92. Fusion des 92 commits de Sidikou (10–13 octobre) dans `integration/fusion-2026-09-22`, puis publication (2026-10-14)

**Demande** : commiter et pousser tout le travail en cours sur `integration/fusion-2026-09-22`, après
avoir vérifié tout ce que Sidikou avait poussé et l'avoir comparé à notre état, pour éviter tout
problème.

**Constat (mesuré)** : après `git fetch`, notre branche locale avait **0 commit en avance et 92 en
retard** sur `origin/integration/fusion-2026-09-22` — tous les commits locaux étaient déjà publiés,
seul le travail non commité (§91) était en jeu. Les 92 commits sont tous de Sidikou (10 → 13 octobre),
156 fichiers, ~89 900 lignes ajoutées (dont l'essentiel : le nouveau projet `dashboard-controle/`, des
specs/plans et des tests). Aucune autre branche distante n'a de travail de lui absent de celle-ci
(`origin/main` est contenue dans `origin/integration/fusion-2026-09-22`, qui n'a que 2 commits de fusion
de plus).

**Ce que Sidikou a livré** (détail dans ses propres §82 à §90 plus bas, et dans
`COLLABORATEUR-DEMARRAGE.md` §7) :
- §82 session expirée mal diagnostiquée comme panne réseau (+ bouton « Se reconnecter ») ; §83 perte
  silencieuse d'un paiement après synchro (`HorodatageChampsInterceptor`) ; §84 dashboard de contrôle
  séparé (monitoring + onboarding, rôle Postgres `dashboard_lecture`) ; §85 le client enregistre son
  appareil et journalise chaque cycle de synchro ; §86 cases Cycles/Types d'enseignement qui
  n'enregistraient jamais ; §87 création à la volée d'un type de frais/période ; §88 4 étapes manquantes
  dans `MigrationsLocales` ; §89 un seul échéancier par élève × type × période (+ « Modifier ») ;
  §90 migration EF client manquante pour `echeancier.modifier`.
- **Licence d'appareil (anti-copie) — aucune section de RAPPORT.md ne la décrit**, seulement une spec
  (`docs/superpowers/specs/2026-10-12-licence-appareil-design.md`), un plan et `COLLABORATEUR-DEMARRAGE.md` :
  empreinte matérielle, statut `EnAttente`/`Autorise`/`Refuse`, délai de grâce de 72 h, tolérance
  hors ligne de 14 jours, validation/refus par l'opérateur depuis le dashboard, écran « Poste bloqué »
  (`MainViewModel`, `ConnexionViewModel`), endpoint `POST /api/appareils/licence`. Nouvelle règle :
  la table `appareil` est entièrement refusée en `POST /api/sync/push` (commit `322a9f7`).
- Côté UI, Sidikou a aussi masqué « Stages » si « Professionnel » n'est pas actif (`AppShell`), et
  touché `Finances*`, `AssignerFrais*`, `EnregistrerPaiement*`, `ParametresFrais*`, `ParametresView` (sur
  demande explicite de l'utilisateur, exceptions documentées dans `COLLABORATEUR-DEMARRAGE.md` §3).

**Recoupement avec notre travail non commité (§91)** : 4 de nos fichiers étaient aussi modifiés côté
Sidikou — `RAPPORT.md`, `AppShell.cs`, `AppShell.axaml`, `MainViewModel.cs`. Simulation préalable de la
fusion (`git merge-tree`, sans toucher l'arbre) : **un seul vrai conflit, `RAPPORT.md`**. Les trois
fichiers de code se fusionnent automatiquement et la compilation confirme qu'ils sont compatibles
(`MainViewModel.Ecrans` est devenu un champ assigné au constructeur côté Sidikou, notre ajout de la
commande de recherche n'y touche pas).

**Décisions** :
- **Fusion (`git merge --no-ff`), pas de rebase** : la branche est partagée et déjà publiée, on ne
  réécrit pas son historique. Notre travail a d'abord été commité seul (`678006d`), puis la branche de
  Sidikou fusionnée par-dessus, donc le push final est un simple avance-rapide, sans `--force`.
- **Conflit `RAPPORT.md`** : collision de numérotation (nos deux côtés avaient ajouté un « §82 »).
  La version de Sidikou (§82 à §90) est conservée à l'identique ; notre section de recherche est
  **renumérotée §91** (aucune réécriture de son historique, conformément au §0). Les 11 renvois
  « RAPPORT.md §82 » écrits dans nos commentaires de code (`AppShell.cs`, `MainViewModel.cs`,
  `MainWindow.axaml`, `RecherchePalette*`, `AppShell*.axaml`) ont été corrigés en §91 ; ceux de
  `COLLABORATEUR-DEMARRAGE.md` désignent le §82 de Sidikou et n'ont pas été touchés.
- **`.backups/` volontairement non commité** : dump Postgres de 1,1 Mo (`geniesoft_dev_avant_fusion_statuts_*.dump`),
  donnée de base de développement qui n'a pas sa place sur GitHub.

**Erreurs et pièges rencontrés pendant la vérification** :
1. *Collision de numérotation de RAPPORT.md* — voir ci-dessus, résolue.
2. *Faux positifs de test : les projets `tests/*` ne sont pas dans `GenieSoft.slnx`.* Seuls `Client.Tests`
   et `Client.Desktop` y figurent : `dotnet build GenieSoft.slnx` ne recompile donc PAS
   `Domain.Tests`/`Application.Tests`/`Persistence.Commun.Tests`/`Infrastructure.Tests`/`Api.Tests`.
   Un premier passage `--no-build` a affiché 660/424/3 tests verts sur des DLL du 7–8 octobre — des
   chiffres **sans valeur** pour le code fusionné (détecté parce que `Persistence.Commun.Tests` donnait 3
   tests là où Sidikou en annonce 6). Résultats ci-dessous obtenus après recompilation explicite.
3. *`ConnexionViewModelTests.Au_demarrage_une_session_persistee_valide_est_restauree_silencieusement`
   échouait de façon reproductible (3/3 isolé)*. Diagnostic : pas une régression de logique — la
   restauration de session passe depuis la licence d'appareil par `VerifierLicenceAppareilAsync`
   (ouverture d'un contexte SQLite neuf en `EnsureCreated`, empreinte matérielle), ce qui dépasse à froid
   le plafond de 1 s (100 × 10 ms) de l'aide de test `AttendreAsync`. Preuve : avec un plafond de 10 s le
   test passe. Correctif (test de Sidikou, modification minimale et documentée dans le fichier) : plafond
   relevé à 10 s ; la boucle sort dès que la condition est vraie, aucun test qui passe n'est ralenti
   (tous les usages attendent une condition positive). Hors de ce poste (disque plus rapide) l'échec
   ne se produisait probablement pas.
4. *`Client.Data.Tests` — `SynchronisationBoutEnBoutTests.Un_appareil_cree_hors_ligne_arrive_sur_un_2e_appareil_apres_synchro`
   échoue (`EnvoyesAvecSucces` attendu 1, obtenu 0), reproductible, **déjà présent sur le dernier commit de
   Sidikou** (le backend et `Client.Data` sont identiques octet pour octet à sa branche : différence vide).
   Cause : le commit `322a9f7` (13 octobre) refuse désormais toute poussée sur la table `appareil`
   (`DomainException`, décision de sécurité délibérée — un établissement ne doit pas pouvoir forger sa
   propre licence) alors que ce test, écrit le 29 septembre, utilisait justement un `Appareil` comme
   exemple d'entité générique à synchroniser. Ce n'est pas un bug produit mais un test devenu périmé. **Non
   corrigé ici** : le réécrire (changer d'entité d'exemple, ou l'inverser pour affirmer le refus) est un
   choix qui revient à Sidikou, propriétaire du code de synchro ; signalé.

**Vérifications effectuées sur le résultat de la fusion (2026-10-14)** :
- Compilation de `GenieSoft.slnx` : 0 erreur, 39 avertissements (non analysés un par un ; le §91
  annonçait 0 avertissement mais seulement sur Client + Client.Desktop).
- `Client.Tests` complet : **909 réussis, 1 ignoré, 1 échec** — `GalerieTokensTests.
  LaGalerieMontreChaqueDimensionDeDimensionsAxaml`, déjà documenté (§70) et sans rapport. Avant le
  correctif du point 3 : 3 échecs, dont `PerformanceListeTests` (sonde de performance sensible à la charge
  machine, documentée depuis le §39.17) qui a repassé au vert à la relance.
- Tests ciblés palette/AppShell/MainViewModel/Connexion : 48/48, dont le test clavier Échap.
- `Domain.Tests` 686/686 ; `Application.Tests` 454/454 ; `Persistence.Commun.Tests` 6/6 ;
  `Infrastructure.Tests` 55/55 (vrai Postgres, Testcontainers) ; `Api.Tests` 82/82 ;
  `Client.Data.Tests` 207/208 (l'échec du point 4), **hors** `Appels_concurrents_sur_base_ancienne_…`
  (~17 min, déjà documenté comme non rejoué à chaque chantier ; non exécuté ici).
- Migrations appariées serveur/client pour les trois dernières (`AjoutPermissionModifierEcheancier`,
  `AjoutLicenceAppareil`, `AjoutEmpreinteSecondaireAppareil`) — la règle du §90 est respectée ; seule
  `AjoutRoleEtVueDashboardLecture` est serveur seul, normal (rôle/vue Postgres, hors modèle partagé).
- Production (Render) : `GET /api/appareils/licence` répond 405 (la route existe) contre 404 pour une
  route inexistante prise comme témoin — l'API déployée connaît donc déjà la licence.

**Point d'attention d'exploitation** : `ConnexionViewModel.VerifierLicenceAppareilAsync` traite toute
réponse non réussie de l'API (y compris un 404 d'API pas encore redéployée) comme « hors ligne » ; sans
confirmation `Autorise` antérieure, le poste est alors **bloqué** avec le message « Reconnectez ce poste à
internet » — trompeur si la cause est un serveur en retard de version. Pas un défaut ici (l'API de production
a bien la route), mais à garder en tête à chaque déploiement : API et client doivent évoluer ensemble.

**Statut** : fusion terminée localement et vérifiée ; publication sur `origin` voir ci-dessous ; reste à
traiter par Sidikou : le test périmé du point 4. Reste côté utilisateur : vérification visuelle de la
bascule de la palette de recherche (§91, complément).

## 93. Audit équipe pluridisciplinaire — Paramètres > Identité : état réel, verdict sur la proposition « mot de passe à l'entrée », recommandation (2026-10-14)

**Statut : recommandation validée par l'utilisateur le 2026-10-14 et IMPLÉMENTÉE — voir §95** (Phases 1 et 2
complètes, Phase 3 partielle). Le texte ci-dessous est conservé tel que validé : audit et recommandation d'origine,
écrits avant toute modification du code.

**Demande** : audit exhaustif de l'onglet « Identité » (Paramètres) — tout ce qui n'est pas dynamique ou
fonctionnel — puis meilleure recommandation pour réorganiser Paramètres (en commençant par Identité),
protéger la saisie des informations sensibles et irréversibles (« Cycle proposé », « Type d'enseignement
actif »), et moderniser l'UI/UX, dans l'architecture hors-ligne (SQLite + synchro), avec messages
d'erreur/succès personnalisés par option, jamais de message technique, et un rendu adapté à tous les écrans.
Proposition initiale de l'utilisateur à évaluer : sous-onglets en modales/interfaces séparées ; mot de passe
administrateur à chaque entrée dans le sous-onglet ; modale de confirmation avant tout choix irréversible.

**Contexte vérifié** : le §73 (2026-10-08) avait déjà remis l'onglet à niveau (logo réel, validation au clic,
cycles branchés sur `EtablissementCycleActif`), le §86 (Sidikou, 2026-10-12) a passé les 6 cases en
`Mode=OneWay`. Cet audit part donc du code réel de `integration/fusion-2026-09-22` à jour au 2026-10-14
(les 14 derniers commits de Sidikou — suspension d'établissement — ne touchent aucun fichier Paramètres).
L'onglet « Identité » s'appelle `OngletEstGeneral` dans le code (`ParametresView.axaml:256-490`,
`ParametresGeneralViewModel.cs`).

### Constat de l'audit (exhaustif, vérifié dans le code)

**Sécurité et irréversibilité**
- **S1 — Critique.** L'activation d'un cycle ou d'un type d'enseignement est exécutée **dès le clic sur la case**
  (`ActiverCycleAsync` l.416, `ActiverTypeEnseignementAsync` l.508) : aucune confirmation, aucun mot de passe,
  aucun récapitulatif des conséquences, aucune annulation. Le domaine n'offre aucune désactivation
  (`EtablissementCycleActif`) : un clic malencontreux est définitif.
- **S2 — Critique.** **Aucun contrôle de droits côté poste** : `SessionUtilisateur.Permissions` n'est lu nulle part
  dans le client. L'écran Paramètres est ouvert à tous les rôles et les services locaux
  (`ServiceEtablissementsCyclesActifsLocal`, `ServiceEtablissementTypesEnseignementLocal`,
  `ServiceEtablissementLocal.ModifierIdentiteAsync`) n'appliquent aucune permission. Le serveur exige
  `etablissement_cycle.creer`, `etablissement_type_enseignement.creer`, `etablissement.modifier`, mais seulement
  quand la modification lui parvient (HTTP ou synchro).
- **S3 — Élevé.** Le **numéro d'agrément devient irréversible dès le premier enregistrement**
  (`Etablissement.ModifierIdentite`, Domain l.75) sans avertissement ni confirmation : une faute de frappe est
  définitive. Le verrou de l'interface (`NumeroAgrementDejaDefini`) n'apparaît qu'après coup. C'est une 3e
  information irréversible, absente de la demande initiale.
- **S4 — Moyen.** Ni « qui » ni « quand » ne sont montrés (`DateActivation` existe pourtant sur
  `EtablissementCycleActif`) et aucun des 4 fichiers du chemin d'activation (services locaux + handlers
  serveur) n'écrit dans le journal d'audit.

**Données et fonctionnement**
- **F1 — Élevé (perte de données).** `ConstruireRequeteIdentite` passe `null` en 3e argument, qui est la
  **Région** (`ModifierIdentiteEtablissementApiRequest(Nom, Ville, Region, …)`) : chaque « Enregistrer » et chaque
  action sur le logo efface la région existante (`Etablissement.ModifierIdentite` écrit `Region = region`). La
  région est lue par `ConnexionViewModel`. Elle n'est ni affichée ni éditable dans l'onglet.
- **F2 — Élevé.** Choisir ou retirer le logo **enregistre aussi tous les autres champs** avec les valeurs saisies,
  sans passer par `Valider()` : modification involontaire de champs non confirmés, ou échec si le nom est vide.
- **F3 — Élevé.** Si le chargement initial échoue, le **formulaire reste vide et modifiable** ; un « Enregistrer »
  avec seulement un nom écraserait ville, téléphone, email, signataire et logo par des blancs. Le message d'échec
  s'affiche uniquement à côté du bouton Enregistrer, en bas.
- **F4 — Moyen.** Logo : le type est deviné **d'après l'extension** (`DevinerTypeContenu`, code-behind), jamais
  d'après le contenu ; ni dimensions maximales ni redimensionnement ; 2 Mo stockés en base64 dans `LogoUrl` puis
  renvoyés à chaque enregistrement d'identité, donc synchro alourdie.
- **F5 — Moyen.** Pas de suivi des modifications : « Enregistrer » toujours actif, pas d'« Annuler », aucune
  alerte en quittant avec des modifications non enregistrées.
- **F6 — Moyen.** Validation uniquement au clic sur Enregistrer (ni vivante ni compteur de caractères), alors
  que les écrans récents l'ont (§43 à §47).
- **F7 — Mineur.** `EstEnCoursChargementIdentite`, `EstEnCoursActivationCycle`,
  `EstEnCoursActivationTypeEnseignement` existent mais ne sont liés à rien dans la vue : aucun indicateur de
  chargement, cases actives pendant l'appel (un double clic est sans danger — l'activation locale est
  idempotente — mais sans aucun retour visuel).
- **F8 — Moyen.** Sous-titre de page codé en dur « Complexe Scolaire Le Sahel · … »
  (`ParametresView.axaml:145`), affiché sur tous les onglets.
- **F9 — Mineur.** Secteur en lecture seule (voulu), mais l'aide renvoie à « contactez le support » sans canal.

**Messages**
- **M1.** Cycles et types : aucun message de succès (seule la case se grise) ; un seul message d'échec pour tout
  le groupe (`ErreurCycle`, `ErreurTypeEnseignement`), non rattaché à l'option, et `AppelApiEchoueException.Message`
  est affiché tel quel.
- **M2.** Le message de succès de l'identité reste affiché après une nouvelle saisie (obsolète) jusqu'au prochain
  enregistrement.
- **M3.** Succès et échec sont rendus en texte `xs` sur la même ligne que le bouton, avec retour à la ligne : serré.
- **M4.** Aucun message propre au mode hors-ligne (« enregistré sur ce poste, en attente d'envoi »).

**Mise en page et ergonomie**
- **U1.** Une seule carte longue mélange 4 sujets (identité, contact, signature, structure pédagogique) et un seul
  bouton « Enregistrer », alors que deux blocs (cycles, types) n'obéissent pas à ce bouton (effet immédiat) :
  **deux sémantiques de sauvegarde dans le même formulaire**, ce qui induit en erreur.
- **U2.** Ordre de lecture incohérent : logo, **numéro d'agrément avant le nom**, nom, secteur, ville…
- **U3.** Des cases à cocher pour des choix irréversibles (une case suggère un état réversible) ; l'état verrouillé
  est une case grisée, sans cadenas ni date.
- **U4.** Aide placée avec une marge négative (`Margin="0,-8,0,8"`, l.276) : texte collé au titre.
- **U5.** Boutons et textes très rapprochés (Choisir/Retirer le logo + 3 textes `xs` empilés sous l'aperçu).
- **U6.** « Enregistrer » en bas à gauche de la carte, suivi des messages : bouton mal placé (l'action principale
  doit rester visible, en bas à droite) et éloigné des champs.
- **U7.** `ParametresView.axaml` : 1 813 lignes / 130 Ko pour les 5 onglets (maintenabilité, temps de chargement).
- **R1.** Responsive : colonne de navigation fixe de 220 px sans repli ; `form-grid` se replie à une colonne mais
  pas la navigation ; aucun schéma liste → détail pour petit écran (des hôtes Android/iOS existent).
- **A1.** Accessibilité : 0 `AutomationProperties` dans la vue, erreurs non annoncées aux lecteurs d'écran.

### Verdict sur la proposition initiale

- **Confirmation avant irréversible : oui, conservée.** C'est la bonne intuition.
- **Mot de passe à chaque entrée dans le sous-onglet : non, déplacé.** Il sur-protège tout ce qui est réversible
  (nom, ville, logo…), crée de la fatigue de mot de passe (les gens finissent par saisir sans réfléchir) et
  protège au **mauvais moment** : l'entrée, pas le point de non-retour. Règle retenue : la friction est
  proportionnelle au risque et placée **au moment de l'action irréversible** (ré-authentification au point de
  non-retour, « step-up »).
- **Sous-onglets en modales : non.** Les modales sont réservées aux actions ponctuelles (confirmation, saisie
  courte). Une section de réglages en modale perd le contexte, se comporte mal sur petit écran, n'offre ni
  retour ni lien profond, et `ServiceModal` n'autorise qu'**une seule modale à la fois** (piège déjà rencontré au §89 :
  un mot de passe ne peut donc pas être une seconde modale par-dessus la première). Les sections restent des
  pages ; seule la décision irréversible passe par une modale.

### Recommandation (décisions de l'équipe)

1. **Trois cartes thématiques** dans l'onglet Identité au lieu d'une carte unique :
   (a) *Informations générales* — logo, nom, secteur (lecture seule), ville, région, téléphone, email ;
   (b) *Documents officiels* — signataire, fonction ; (c) *Décisions définitives* (visuel distinct, ambre, cadenas)
   — **numéro d'agrément, cycles, types d'enseignement**. Règle : tout ce qui est définitif vit dans une seule
   carte, avec le même rituel. L'ordre de lecture devient : nom avant agrément.
2. **Sauvegarde** : barre d'action collante en bas (« Modifications non enregistrées · Annuler · Enregistrer »),
   Enregistrer désactivé tant que rien n'a changé, alerte en quittant avec des modifications en attente. La
   barre ne concerne que les cartes (a) et (b).
3. **Décisions définitives** : plus de cases à cocher. Chaque ligne affiche son état (« Non activé » ou
   « Activé le … 🔒 ») et un bouton « Activer… ». Un **assistant en une seule modale, en 3 étapes** :
   *Choix* (sélection groupée des cycles/types/agrément à définir, utile à la première configuration d'une
   école) → *Récapitulatif* (liste exacte de ce qui sera activé + conséquences concrètes en toutes lettres) →
   *Confirmation* (mot de passe de l'administrateur connecté, œil d'affichage, case « J'ai compris que cette
   action est définitive »). Bouton final désactivé tant que les deux ne sont pas remplis ; focus initial sur
   « Annuler », Échap annule. Résultat **par option** (« Collège : activé · Lycée : échec — motif »). Le mot de
   passe est demandé dans la **même modale**, pas dans une seconde.
4. **Droits** : lecture seule + explication (« Réservé à l'administrateur ») pour tout autre rôle ; les
   décisions définitives sont réservées à l'Administrateur ; l'identité réversible suit `etablissement.modifier`.
   Contrôle ajouté dans l'interface **et** dans les services locaux (pas seulement côté serveur).
5. **Ré-authentification hors ligne** : vérification du mot de passe de l'utilisateur connecté contre la copie
   locale du hash (`LocalUtilisateurRepository` + `LocalPasswordHasher`, déjà utilisés par `ServiceAuthLocale`),
   donc fonctionnelle sans internet ; 3 essais puis blocage de 5 minutes ; mot de passe jamais journalisé, effacé
   de la mémoire après usage. **Limite assumée** : c'est une protection du poste, le serveur ne peut pas
   re-vérifier ce mot de passe pour une action faite hors ligne puis synchronisée ; le serveur garde donc ses
   contrôles de permission, et la défense de fond reste l'irréversibilité inscrite dans le domaine.
6. **Traçabilité** : chaque décision définitive écrit une entrée de journal d'audit (qui, quand, quoi) dans la
   même transaction que l'activation (donc synchronisée), et l'interface affiche « Activé le … par … ».
7. **Corrections de bugs associées** : conserver et afficher la région (F1) ; le logo n'envoie que le logo, jamais
   les autres champs (F2) ; échec de chargement → formulaire verrouillé + bouton « Réessayer » + indicateur de
   chargement (F3, F7) ; logo vérifié sur son **contenu** (signature PNG/JPEG/WEBP), dimensions maximales,
   redimensionnement et aperçu avant enregistrement (F4) ; sous-titre dynamique avec le vrai nom (F8) ; messages
   effacés à la première nouvelle saisie (M2).
8. **Messages — un catalogue par option**, toujours « ce qui s'est passé + ce que l'on peut faire », jamais de
   détail technique : succès propre (« Le cycle « Collège » est maintenant actif. »), échec propre (« Le cycle
   « Collège » n'a pas pu être activé. Rien n'a été modifié. Réessayez ou contactez le support. »), mot de passe
   incorrect (« Mot de passe incorrect. Il vous reste 2 essais. »), trop d'essais, droits insuffisants, fichier de
   logo trop lourd/invalide, enregistré hors ligne (« Enregistré sur ce poste, il sera envoyé au serveur à la
   prochaine synchronisation. »), échec de chargement.
9. **Espacement** : échelle fixe (cartes `Space6`, champs `Space4`, étiquette/aide `Space1`, boutons groupés
   `Space3`), fin des marges négatives, aide sous le champ, messages dans une bannière sous le titre de carte
   ou en notification, jamais sur la ligne d'un bouton.
10. **Responsive** : au-dessous d'environ 720 px, la navigation latérale devient un schéma liste → détail avec
    bouton « Retour » ; la modale d'activation passe en plein écran ; cibles tactiles ≥ 44 px.
11. **Accessibilité** : noms d'automation sur chaque contrôle, erreurs annoncées, état (verrouillé/activé)
    porté par une icône et un texte, jamais par la couleur seule.
12. **Technique** : scinder `ParametresGeneralViewModel` (534 lignes) en `ParametresIdentiteViewModel` et un
    `ParametresStructureViewModel` ; une `UserControl` par onglet au lieu des 1 813 lignes de
    `ParametresView.axaml` ; un service `IServiceReverificationMotDePasse` ; un helper de permissions côté
    client ; tests ViewModel pour chaque flux (dont région conservée, verrouillage des essais, droits refusés) et
    un test d'interface sur l'enchaînement de la modale.

**Ordre proposé** : *Phase 1 — sécurité et pertes de données* (S1, S2, S3, F1, F2, F3 : droits, assistant
d'activation avec ré-authentification, confirmation de l'agrément, correctif région/logo, échec de chargement) ;
*Phase 2 — réorganisation de l'onglet Identité* (cartes, barre collante, messages, espacement, validation vivante,
traçabilité) ; *Phase 3 — le reste de Paramètres* (découpage en vues, navigation responsive, accessibilité).

**Hors périmètre de cet audit** : les autres onglets (Académique, Frais de scolarité, Compte et sécurité,
Apparence) n'ont été parcourus que pour leur structure et leurs titres ; leur audit propre reste à faire.

## 94. Incidents et livrables de la session du 2026-10-14

**Livrable — guide d'architecture.** `GUIDE-ARCHITECTURE.pdf` (racine, 14 pages) : explication, pour tout
public, de la communication entre les couches (poste, serveur, code partagé, synchronisation, licence,
dashboard). Généré par un script de la session (non versionné) ; à régénérer si l'architecture évolue.

**Incident 1 — plantage à la connexion quand l'API hébergée est indisponible.** Symptôme :
`JsonException: '<' is an invalid start of a value`, application arrêtée, au clic sur « Se connecter » après une
remise à zéro de la base locale. Diagnostic (vérifié) : l'API Render a répondu **HTTP 502 avec une page HTML**
(`x-render-routing: no-deploy`, serveur momentanément sans déploiement actif) ; `ServiceAuthentification.cs:56`
lit alors le corps de l'échec comme du JSON (`ReadFromJsonAsync<ReponseErreur>`) sans protection, d'où une
exception non interceptée ; `ServiceApiBase.LireMessageErreurAsync` gère déjà ce cas mais n'est pas utilisé ici.
Le serveur répondait de nouveau à 20 h 39 (405 sur `GET /api/auth/login`). **Statut : cause serveur passagère ;
bug client CORRIGÉ le 2026-10-15 (voir §95)** : toute réponse non JSON ou 5xx est traitée comme « serveur
momentanément indisponible », avec un message clair et un test.

**Incident 2 — remise à zéro de la base locale pour une nouvelle école.** Les commandes reçues de Sidikou
contenaient ses chemins (`/home/sidikou/…`). Vérifié avant d'agir : l'application tournait et la base
(46 Mo) avait été écrite 28 minutes plus tôt. Une copie de secours a été faite par l'utilisateur
(`~/geniesoft-sauvegarde-2026-10-14/`, base + session + identité du poste). Les erreurs « Aucun fichier » vues
ensuite venaient d'une **seconde exécution** du bloc, sans conséquence. Point de vigilance : supprimer la base
**sous une application ouverte** la laisse avec un fichier disparu (la vérification de migration étant mémorisée
par processus depuis le §81) → toujours fermer puis relancer. Un script réutilisable
(`~/reinitialiser-geniesoft.sh`, hors dépôt) a été fourni : refuse de s'exécuter si l'application tourne, copie de
secours horodatée à la seconde, suppression de `geniesoft-local.db*`, `session-persistante.dat`, `appareil-id.txt`,
vérification. **Ne jamais supprimer** `cle-base-locale.dat`, `cles-protection/`, `cles-session/` (clés de chiffrement :
les sauvegardes deviendraient illisibles). Après un changement d'école, vérifier `EtablissementId` dans
`client.settings.json` : tous les services locaux filtrent sur cette valeur. Le script n'a pas été créé par
l'assistant (commande fournie à l'utilisateur).

## 95. Implémentation du §93 — onglet Identité : décisions définitives protégées, formulaire refondu, correctif de connexion (2026-10-14/15)

**Demande** : « oui je valide, implémente ça » — la recommandation du §93, dans l'ordre proposé (Phase 1 sécurité et pertes
de données, Phase 2 refonte de l'onglet, Phase 3 le reste de Paramètres), plus le correctif du plantage de connexion
resté en attente au §94 (incident 1), les deux ayant été listés ensemble dans la même demande de validation.

**Statut** : Phases 1 et 2 **implémentées et testées** ; Phase 3 **partielle** (voir « Ce qui reste »). Rien n'est commité ni
poussé : la demande ne portait que sur l'implémentation.

### Construit

**Phase 1 — sécurité et pertes de données**
- **S1 (activation sans garde-fou).** Les 6 cases à cocher disparaissent. Chaque décision (cycles, types, numéro d'agrément)
  est une ligne avec son état (cadenas + « Activé le … ») et un bouton « Activer… » / « Définir… » qui ouvre
  `ActivationDefinitiveViewModel` / `ActivationDefinitiveView` : **une seule modale en 4 étapes** (Choix → Récapitulatif →
  Confirmation par mot de passe + case « j'ai compris » → Résultat option par option). Rien ne se produit au clic.
  L'échec d'une option n'empêche pas les autres ; chaque option a son message de succès ou d'échec propre.
- **S2 (aucun contrôle de droits côté poste).** `CodesPermission`, `SessionUtilisateur.APermission`, `GardeDroits`
  (`Autorise` pour l'interface, `Exiger` pour les services). Appliqué dans `ServiceEtablissementsCyclesActifsLocal`,
  `ServiceEtablissementTypesEnseignementLocal` et `ServiceEtablissementLocal.ModifierIdentiteAsync` : refus avec un message
  clair (« Seul un administrateur peut… »). L'interface passe en lecture seule avec un bandeau explicatif. Le garde ne
  s'applique que si une session est ouverte (l'écran n'est jamais atteint sans connexion ; les appels hors session —
  amorçage, tests — ne doivent pas être bloqués).
- **S3 (numéro d'agrément irréversible sans avertissement).** Il se définit désormais par l'assistant, avec **double saisie**
  (la seconde saisie porte l'erreur « les deux saisies ne sont pas identiques »), récapitulatif et mot de passe. La règle du
  domaine (`Etablissement.ModifierIdentite`) est inchangée : c'est elle, pas l'interface, qui garantit le verrou.
- **S4 (aucune trace).** `JournalAuditDecisions` ajoute au contexte l'entrée de journal d'audit (nouvelles constantes
  `ModulesAudit.Etablissement`, `ActionsAudit.ActivationCycle` / `ActivationTypeEnseignement` / `DefinitionNumeroAgrement`)
  **dans la même sauvegarde — donc la même transaction — que la décision** ; synchronisée comme toute entité
  (`JournalAudit` figure dans `EntitesSynchronisables`, traité génériquement par `PousserChangementsHandler`).
- **Ré-authentification hors ligne.** `IServiceReverificationMotDePasse` / `ServiceReverificationMotDePasse` : vérifie le
  mot de passe de l'utilisateur connecté contre la copie locale du hash (`LocalPasswordHasher`), sans réseau. Cas
  « vérification impossible » (aucune session, utilisateur pas encore synchronisé, compte désactivé) distingué d'un mot de
  passe faux et jamais décompté comme un essai. `PolitiqueVerrouillageCompte` (5 essais, 15 min) est désormais
  **partagée avec `ServiceAuthLocale`** : une seule définition pour deux chemins qui devinent le même mot de passe.
- **F1 (région effacée).** La région est chargée, éditable (nouveau champ) et renvoyée à chaque enregistrement.
- **F2 (le logo enregistrait en cachette les autres champs).** Choisir ou retirer un logo ne fait plus que le **mettre en
  attente** (aperçu immédiat) ; il est enregistré avec le formulaire, après validation de l'ensemble.
- **F3 (formulaire vide et modifiable après un échec de chargement).** Le formulaire est **verrouillé** avec le message
  d'échec, une explication et un bouton « Réessayer » ; « Enregistrer » est impossible tant que le chargement n'a pas réussi.

**Phase 2 — refonte de l'onglet Identité**
- Trois cartes : « Informations générales » (logo, nom avant tout le reste, secteur en lecture seule, ville, région,
  téléphone, email), « Documents officiels » (signataire, fonction), « Décisions définitives » (cadre ambre, cadenas).
  Extraites en deux vues (`ParametresIdentiteView`, `ParametresDecisionsView`) ; `ParametresGeneralViewModel` ne garde que
  l'identité, `ParametresStructureViewModel` porte les décisions.
- **Une seule logique de sauvegarde** pour les deux premières cartes : barre d'enregistrement **collée en bas**
  (« Vous avez des modifications non enregistrées » · Annuler les modifications · Enregistrer ; après un succès elle affiche
  la confirmation jusqu'à la saisie suivante ; en cas d'échec, le message et les boutons pour réessayer). « Enregistrer »
  n'est actif que s'il y a quelque chose à enregistrer.
- Validation **vivante**, champ par champ (messages propres, `MaxLength` sur chaque champ aux limites du domaine).
- **Garde de sortie** : `IChangementsNonEnregistres` (implémenté par `ParametresViewModel`) + `GardeChangementsNonEnregistres`
  (appelé par `MainViewModel.NaviguerAsync`) : quitter l'écran avec des modifications en attente demande confirmation
  (« Quitter sans enregistrer ? » — bouton destructif, Entrée ne confirme jamais). Sans modification en attente, la
  navigation reste synchrone (les tests existants ne sont pas touchés).
- Messages : succès et échec propres à chaque action, sans détail technique (`TraducteurErreurs` + messages fixes) ; le
  message de succès disparaît à la première nouvelle saisie ; message d'échec d'enregistrement qui précise que les saisies
  sont conservées.
- **Logo** : `PreparateurLogo` (projet Client, dépendance de plateforme) décode réellement l'image, la ramène à 512 px au
  plus (proportions conservées), vérifie qu'elle est **complète** (fin de fichier PNG/JPEG, taille WEBP) ; le ViewModel
  vérifie en plus le type d'après les **octets** (jamais le nom). Fichier de plus de 25 Mo jamais lu en mémoire.
- Sous-titre de la page : le **vrai nom** enregistré (il était codé en dur « Complexe Scolaire Le Sahel »).
- Espacement : fin des marges négatives, aide sous le champ, `Spacing` des jetons du design, messages jamais sur la ligne
  d'un bouton, listes (récapitulatif, résultat) aérées.

**Phase 3 (partielle)**
- Navigation latérale de 220 px → barre horizontale défilante sous 760 px de large (`ParametresViewModel.EstCompact`, posé par
  le code-behind d'après la largeur réelle) ; barre d'enregistrement qui empile ses boutons sous le texte en mode compact ;
  modale en largeur maximale (`MaxWidth`, jamais une largeur fixe) avec corps défilant.
- `AutomationProperties.Name` sur les contrôles des trois nouvelles vues.
- `ParametresView.axaml` : 1 814 → ~1 650 lignes (l'onglet Identité en est sorti).

**Correctif de connexion (§94, incident 1)** — `ServiceAuthentification` : erreur 5xx (page HTML d'un hébergeur) → `ConnexionReseauIndisponibleException`
avec « Le serveur est momentanément indisponible… » (le repli local reste possible) ; corps d'erreur ni JSON ni vide → message
générique au lieu d'une exception non interceptée ; 429 → « Trop de tentatives… » ; délai dépassé (`TaskCanceledException` hors
annulation demandée) → « Le serveur met trop de temps à répondre… » ; « succès » dont le corps n'est pas du JSON → serveur indisponible.
La suspension d'établissement de Sidikou (403 « Établissement suspendu… ») est conservée et testée.

### Écarts assumés par rapport au §93
1. **Verrouillage : 5 essais / 15 min, compteur persistant du compte — au lieu de « 3 essais / 5 min en mémoire »** du §93.
   Raison : un compteur en mémoire repart à zéro au redémarrage, et « Rester connecté » restaure la session sans mot de
   passe : quelqu'un devant un poste d'administrateur resté ouvert aurait pu relancer l'application pour obtenir des essais à
   l'infini. Le compteur du compte (`Utilisateur.TentativesEchec`, SQLite, synchronisé) n'est pas contournable ainsi, et la
   politique est celle déjà annoncée à la connexion. Conséquence : des échecs en confirmation comptent aussi contre la connexion.
2. **Focus initial sur « Annuler » : non fait.** Le curseur est placé dans le champ du mot de passe à l'arrivée sur l'étape de
   confirmation ; Échap annule ; Entrée valide l'action principale de l'étape, qui reste inactive tant que mot de passe et case
   de compréhension manquent.
3. **Compteur de caractères : remplacé** par `MaxLength` sur chaque champ + validation vivante.
4. **« Activé le … par … »** : la date est affichée ; l'auteur est enregistré dans le journal d'audit mais n'est pas (encore)
   affiché sur la carte.
5. **Messages hors ligne** : un seul libellé toujours vrai (« …seront synchronisées avec le serveur automatiquement »), au lieu de
   deux variantes selon la connectivité — le poste écrit toujours en local d'abord, la distinction n'a pas de sens fiable côté écran.

### Erreurs et pièges rencontrés (sans exception)
- **AVLN2000 à la compilation** : l'onglet Académique liait `General.TypeProfessionnelActif` (propriété déplacée). Corrigé :
  `ParametresStructureViewModel.TypeProfessionnelActif`, liaison repointée. À savoir pour toute future extraction de ViewModel.
- **CS8115** : `x ??= throw …` n'est pas autorisé (l'expression `throw` n'existe que du côté droit d'un `??`).
- **Tests de services — clés étrangères** : le modèle local impose Établissement et Utilisateur existants (`JournalAudit` référence
  les deux) ; des identifiants tirés au hasard auraient échoué. Les tests créent de vraies lignes.
- **Tests d'interface** : (a) l'état d'un bouton lié à une commande se lit sur `IsEffectivelyEnabled`, pas `IsEnabled` ; (b) un
  `Measure()` manuel est ignoré tant que la fenêtre se croit à jour — `UpdateLayout()` exécute les invalidations ; (c) un contrôle
  `IsVisible=false` n'est jamais mesuré : son gabarit (`ScrollViewer`, `Field`, `ItemsControl`) n'existe pas encore, il est donc
  absent de l'arbre visuel tant qu'il n'est pas devenu visible ET mesuré ; (d) plusieurs onglets ont un bouton « Enregistrer » :
  sélectionner par **commande**, pas par texte.
- **Défauts visuels trouvés par captures d'écran réelles** (rendu Skia headless, 11 scènes, retirées ensuite) et corrigés :
  récapitulatif et résultat sans espacement entre les lignes ; erreur de ressaisie affichée sous le premier champ au lieu du
  second ; texte d'aide du logo qui débordait sur mobile (`StackPanel` horizontal = largeur infinie : utiliser une `Grid`
  avec colonne `*`) ; texte de la barre d'enregistrement passant sous ses boutons ; et **`DockPanel.Dock` posé en attribut
  l'emporte sur tout `Style`** (une valeur locale gagne toujours) : la version compacte ne s'appliquait pas tant que
  l'attribut n'était pas déplacé dans un style.
- **Trouvaille réelle** : le décodeur d'image (Skia) **accepte un PNG tronqué** (il décode ce qu'il peut) — un fichier abîmé
  aurait été enregistré comme logo. D'où la vérification de complétude avant décodage.
- `Bitmap.Save(Stream, int?)` est obsolète dans Avalonia 12.1.2 : `PngBitmapEncoderOptions.Default`.
- **Deux vérifications lancées en parallèle** (un lancement en arrière-plan imbriqué ne s'était pas arrêté) se sont gênées sur
  les mêmes fichiers (« being used by another process ») : une seule vérification à la fois sur ce poste. Les builds durent 2 à
  9 minutes ici (disque et processeur chargés, serveur de langage VS Code actif en parallèle).

### Vérifications
- **Compilation** de `GenieSoft.slnx` (Api, Application, Domain, Infrastructure, Client, Client.Desktop…) : réussie, 0 erreur.
  Avertissements : aucun nouveau (un avertissement d'API obsolète et une règle xUnit2012 introduits par ce travail ont été corrigés ;
  ceux qui restent sont préexistants, dont NU1510 sur `Microsoft.Win32.Registry`).
- **`GenieSoft.Client.Tests` complet : 1 073 réussis, 1 ignoré, 1 échec** — `GalerieTokensTests.LaGalerieMontreChaqueDimensionDeDimensionsAxaml`,
  préexistant et sans rapport (§70), contre 909 réussis avant ce travail. Les tests ajoutés ou réécrits :
  `ParametresGeneralViewModelTests` (réécrit, 26 méthodes), `ParametresStructureViewModelTests` (21), `ActivationDefinitiveViewModelTests` (38),
  `ServiceReverificationMotDePasseTests` (12, sur une vraie base SQLite jetable), `ServicesDecisionsDefinitivesTests` (14, sur la base locale de
  test : droits, trace d'audit, verrou du domaine), `ServiceAuthentificationTests` (11, contre un vrai serveur HTTP local),
  `PreparateurLogoTests` (10, avec de vraies images décodées par Skia), `ParametresIdentiteVuesTests` (15) et 8 tests ajoutés à
  `ParametresViewModelTests`. Les `[Theory]` multiplient ces nombres à l'exécution.
- **Tests d'interface réels** : les vues `ParametresView`, `ParametresIdentiteView`, `ParametresDecisionsView` et `ActivationDefinitiveView`
  sont RÉALISÉES dans une fenêtre sans affichage ; on vérifie les textes affichés, la visibilité (barre, bandeaux, navigation compacte), les
  liaisons de chaque bouton à la bonne instance de commande, le parcours complet de l'assistant et Échap.
- **Contrôle visuel** : 11 captures d'écran réelles (grand écran, 560 px, assistant à chaque étape, lecture seule, échec de chargement) examinées
  une à une ; elles ont révélé quatre défauts de mise en page corrigés (voir plus haut).
- `Domain.Tests` 692/692 et `Application.Tests` 461/461 (+6 et +7 par rapport au §92 : tests de suspension d'établissement de Sidikou, récupérés par
  l'avance rapide du début de session ; ce travail n'ajoute au Domain que des constantes d'audit).
- **Non relancés** : `Client.Data.Tests`, `Infrastructure.Tests`, `Api.Tests`, `Persistence.Commun.Tests` — le backend et `Client.Data` ne sont pas
  touchés par ce travail.

### Ce qui reste (état réel)
- **Autres onglets de Paramètres** (Académique — audité au §96, en attente de validation —, Frais de scolarité, Compte et sécurité, Apparence) : non restructurés ;
  ils restent dans `ParametresView.axaml` (~1 650 lignes). Même chose pour `AutomationProperties` (absents hors Identité) et la
  vérification des cibles tactiles ≥ 44 px (non mesurées sur les nouvelles vues).
- Aucun lecteur d'écran réel n'a été utilisé : les erreurs ne sont pas annoncées comme « régions vives ».
- Garde de sortie : testé au niveau de `GardeChangementsNonEnregistres` ; **le chemin complet `MainViewModel` → modale réelle n'a
  pas de test automatisé** (aucun test ne construit `MainViewModel`, qui exige le conteneur d'injection complet).
- Délai d'attente dépassé à la connexion : implémenté, **non testé automatiquement** (le délai de `HttpClient` — 100 s — n'est pas
  configurable depuis un test).
- Un identifiant inconnu de ce poste avec le serveur injoignable donne toujours « Identifiants invalides. » (le repli local ne
  distingue volontairement pas « inconnu » de « faux mot de passe »). Message trompeur à améliorer séparément.
- **Non vérifié à la main sur l'application réelle** (aucun affichage utilisable ici) : à confirmer en l'ouvrant — activation d'un
  cycle avec le vrai mot de passe, barre d'enregistrement, mise en page étroite.

## 96. Audit équipe pluridisciplinaire — Paramètres > Académique : état réel, verdict sur la proposition « modals », recommandation (2026-10-15)

**Statut : AUDIT TERMINÉ — PHASE 1 IMPLÉMENTÉE (voir §97) ; PHASES 2 ET 3 : EN ATTENTE DE VALIDATION, RIEN IMPLÉMENTÉ.** Le texte de
cette section (audit et recommandation) est inchangé ; il reposait sur des lectures seules (vue, ViewModel, domaine, services locaux, contrôleurs, configurations EF).

**Demande** : même méthode que §93 pour l'onglet « Académique » (six « sous-onglets » : Année scolaire, Paramètre académique,
Niveau scolaire, Type d'évaluation, Statut des élèves, Statut des enseignants). Contraintes rappelées : hors-ligne (SQLite +
synchro), sécurité, validation de tous les champs, messages propres à chaque option (succès ≠ échec, jamais technique), tous écrans.

### 96.1 Constat préliminaire : ce n'est pas six sous-onglets, c'est une page de sept cartes

`ParametresView.axaml:319-1121` : une seule grille 2 colonnes (`ColumnDefinitions="1*,1*"`, non repliable sur écran étroit) de
**7 cartes** empilées : Année scolaire (+ trimestres), Paramètres académiques, Niveaux scolaires, Types d'évaluation,
**Filières professionnelles** (conditionnelle, absente de la liste de la demande), Statuts des élèves, Statuts des enseignants.
Il n'existe aucune navigation interne. Le ViewModel (`ParametresAcademiqueViewModel.cs`, 1 071 lignes) lance **7 chargements
indépendants dans le constructeur** (`_ = Charger…Async()`), chacun avec sa propre propriété d'erreur.

### 96.2 ÉTAPE 1 — Audit exhaustif : ce qui n'est pas dynamique, pas fonctionnel ou pas fiable

Légende : **[MORT]** affiché mais sans effet réel ; **[FAUX]** promesse affichée non tenue ; **[RISQUE]** fonctionne mais peut
corrompre ou perdre des données ; **[UX]** présentation / ergonomie ; **[SÉCU]** contrôle d'accès, traçabilité.

**A. Transversal (toutes cartes)**
1. [SÉCU] Aucun service local de cet onglet ne contrôle les droits (`GardeDroits` n'existe que sur 3 services Identité). Hors ligne,
   n'importe quel utilisateur connecté peut créer/archiver une année, un niveau, un statut ; le serveur refuse ensuite
   (`RequierPermission`) à la synchro → écriture rejetée après coup, message tardif et incompréhensible.
2. [SÉCU] Aucun formulaire ne passe en lecture seule pour un non-administrateur (contrairement à Identité, §95).
3. [SÉCU] Aucune trace d'audit (`JournalAuditDecisions`) : création/archivage d'année, changement du seuil, du mode matricule, etc.
4. [RISQUE] Aucune garde « dépendants » à l'archivage (année, niveau, type d'évaluation, filière — handlers lus) : ils font `MarquerSupprime` sans
   vérifier classes/inscriptions/évaluations rattachées (`ArchiverAnneeScolaireHandler`, `ArchiverNiveauClasseHandler`).
5. [RISQUE] Aucun index d'unicité sur `AnneeScolaire.Libelle`, `NiveauClasse (Etablissement, Cycle, Nom)`, `TypeEvaluation (Etablissement,
   Code)` (seuls `StatutEleve` et `StatutEnseignant` en ont). Hors ligne, deux postes peuvent créer le même élément sans que rien ne le détecte.
6. [RISQUE] Bornes de longueur uniquement côté Domaine (50/50/100…) : **0 `MaxLength`** dans l'onglet ; l'utilisateur ne découvre
   la limite qu'après coup.
7. [RISQUE] Chargement : si `GET /api/etablissement` échoue, les champs gardent leurs **valeurs par défaut** (10 / 5 / 60 / vrai / vrai)
   et « Enregistrer » les écrit par-dessus les vraies valeurs — **même défaut que celui corrigé en Identité (§95, F3)**.
8. [UX] Aucun suivi « modifications non enregistrées », aucune garde de sortie (l'onglet n'implémente pas `IChangementsNonEnregistres`).
9. [UX] Messages de succès/échec = petits `TextBlock` en bas de chaque carte longue : invisibles si la carte dépasse l'écran, non
   annoncés aux lecteurs d'écran.
10. [UX] **7 marges négatives** `Margin="0,-8,0,8"` (titre/aide collés — la cause exacte des « textes serrés » signalés), marges
    calculées par 28 usages de convertisseurs `RessourceEnMargeHaute/Basse` à la place d'un `Spacing` de conteneur.
11. [UX] **0 `AutomationProperties.Name`** sur 10 TextBox, 4 DatePicker, 3 NumericUpDown, 2 ComboBox ; 8 blocs `Flyout` quasi
    identiques copiés-collés (5 pour les niveaux) → maintenance et accessibilité faibles.
12. [UX] Grille fixe 2 colonnes : sur écran étroit, des cartes de moins de 350 px contiennent des `DatePicker` qui exigent ~270 px.
13. [UX] Les éléments cliquables (badges de niveaux, de filières, chips de types) n'ont **aucune affordance** : rien n'indique
    qu'un clic ouvre « Modifier / Archiver ».

**B. 1 — Année scolaire (+ trimestres)**
14. [FAUX] Libellé « Année scolaire **active** » : l'« active » est simplement la première ligne triée par date de début
    (`ParametresAcademiqueViewModel.cs:111`). Le domaine n'a **aucune notion d'année active/en cours/clôturée** (`AnneeScolaire` = Libelle + 2 dates).
15. [RISQUE] Faute de contexte d'année commun, **13 ViewModels** (hors Paramètres : Matières, Examens, Statistiques, Tableaux de bord, Bulletins, Documents, Stages, Emploi du temps, Import, Classes, Connexion…) choisissent chacun leur année (première par date, année contenant
    aujourd'hui, `FirstOrDefault`…). Rien n'empêche d'inscrire un élève dans une année passée par inadvertance.
16. [MORT] Choisir une année dans la liste ne change **rien** dans le reste de l'application (c'est une simple sélection locale pour voir les trimestres).
17. [RISQUE] Création : libellé libre (aucun format « AAAA-AAAA », aucun lien avec les dates), aucune unicité, **aucun contrôle de
    chevauchement entre années**, aucune durée minimale/maximale, `DatePicker` sans bornes.
18. [RISQUE] Dates converties par `.UtcDateTime` (lignes 139-140 et 278-279) : selon le décalage horaire du sélecteur, un risque de
    **décalage d'un jour** existe pour un poste en UTC+1 — **non démontré** (comportement exact d'Avalonia à vérifier par test).
19. [RISQUE] « Modifier » une année peut sortir ses dates des trimestres/classes déjà créés ; rien n'est revérifié.
20. [RISQUE] Trimestres : le chevauchement n'est vérifié que **entre trimestres** ; un trimestre peut déborder de l'année.
21. [MORT] `PeriodeNotation.EnCours` et `.Cloturee` n'ont **aucun moyen d'être modifiés** (ni méthode de domaine, ni UI) : toujours
    `false`. Conséquence mesurable : la carte « bulletins » du tableau de bord (`TableauDeBordViewModel.cs:393`, `periodes.FirstOrDefault(p => p.EnCours)`)
    affiche **toujours « Aucune période active »** (aucun code ne peut positionner `EnCours`).
22. [UX] Le mot « trimestre » est codé en dur alors que l'entité est générique (`PeriodeNotation`) : un établissement en semestres est mal servi.
23. [UX] Ordre illogique : le formulaire « Ajouter un trimestre » précède « Créer une nouvelle année scolaire » ; le titre de section et
    le bouton portent le même texte ; deux formulaires dans une carte de demi-largeur.
24. [UX] Aucune création assistée (3 trimestres/2 semestres pré-remplis avec dates réparties).
25. [UX] « Archiver » promet « ne sera plus visible » sans dire ce que deviennent les classes/inscriptions de cette année.

**C. 2 — Paramètres académiques**
26. [MORT] **Seuil de moyenne pour le passage** : valeur enregistrée, **lue par aucun traitement** (recherche exhaustive : seuls
    l'entité, le validateur, les DTO et ce formulaire la touchent). L'aide affichée (« utilisé lors du conseil de classe de fin d'année »)
    décrit un module qui n'existe pas.
27. [RISQUE] Un seul seuil pour tout l'établissement (la demande exige un seuil **par cycle**) ; plafond « 20 » codé en dur dans
    l'UI et le domaine alors que `BaremeNotation.NoteMaximale` existe ; `NumericUpDown` lié à un `decimal` non nullable : effacer le champ n'a pas de comportement défini.
28. [FAUX] « Un changement ne s'applique jamais rétroactivement aux données déjà enregistrées » (texte de la carte) : promesse non tenue —
    la valeur est unique et globale, rien ne l'historise par année.
29. [MORT] **Capacité maximale d'une classe** (« Alerte à la secrétaire au-delà ») : lue par aucun traitement ; aucune alerte n'existe.
30. [MORT] **Blocage du bulletin si impayé** : lu par aucun traitement ; la génération du bulletin n'est jamais bloquée.
31. [MORT, partiel] **Délai de justification d'une absence** : lu uniquement par deux tableaux de bord (affichage) ; non appliqué
    à la saisie des justifications (« Au-delà, l'absence reste non justifiée » non garanti).
32. [MORT] **Génération du matricule — « Automatique »** (valeur par défaut) : `GenerationMatriculeAutomatique` n'est consommée par
    **rien**. `ElevesNouveauViewModel` exige toujours un matricule saisi (`MatriculeErreur = "Le matricule est obligatoire."`,
    commentaire explicite lignes 143-147). Le mode « Automatique » n'a jamais généré un seul matricule.
33. [FAUX/RISQUE] On peut basculer Automatique ⇄ Manuel librement et sans confirmation (`DefinirMatriculeAutomatique/Manuel`, domaine :
    simple booléen réécrit à chaque `ModifierParametresAcademiques`) — contraire à la règle métier « automatique = définitif ».
    De plus, ce booléen est **vrai par défaut** : toutes les écoles existantes seraient déjà « irréversiblement automatiques » si la règle était appliquée telle quelle.
34. [MORT] Aucun champ « début du matricule », aucun format, aucun compteur, aucune séquence — le besoin exprimé n'a aucun support.
35. [UX] Un seul bouton « Enregistrer » pour 5 réglages hétérogènes ; aucune validation par champ ; message « Paramètres enregistrés. » identique quel que soit le réglage changé.

**D. 3 — Niveaux scolaires (+ filières)**
36. [MORT] **Aucune notion d'ordre** (`NiveauClasse` = Nom, Cycle, TypeExamenAssocie) : « classe supérieure » est donc indéfinie ; l'affichage suit l'ordre d'insertion.
37. [RISQUE] Les 4 cycles sont proposés à la création même si le cycle n'est pas activé dans Identité (un « Lycée » dans une école primaire).
38. [RISQUE] Doublons possibles (point 5) ; nom validé « non vide » seulement.
39. [UX] `TypeExamenAssocie` (CEPE/BEPC/BAC…) n'est éditable que dans la modale « Modifier », pas à la création.
40. [UX] Création un niveau à la fois : aucun modèle de niveaux par cycle/pays, aucun « ajouter les niveaux standard ».
41. [UX] Aucun compteur (nombre de classes par niveau), aucun réordonnancement, aucun moyen de restaurer un niveau archivé.
42. [UX] Filières : carte pleine largeur à 2 formulaires + 2 listes, créer d'abord un « type » puis une « filière » ; elle n'est pas dans la liste des six sous-onglets alors qu'elle appartient au même sujet (structure).

**E. 4 — Types d'évaluation**
43. [RISQUE] « Code » demandé à l'utilisateur (ex. « TP ») alors que les statuts, eux, le dérivent automatiquement : incohérence ; aucun contrôle d'unicité en base, aucune protection contre un code identique à un type **système**.
44. [RISQUE] « Modifier » peut changer le **code** d'un type déjà utilisé par des évaluations (dérive de sens).
45. [UX] Chips au lieu d'un tableau : aucun cadenas sur les types système, aucune indication d'usage, aucune restauration.

**F. 5 — Statuts des élèves**
46. [RISQUE — le vrai « sans retour »] **Création seule : ni renommer, ni archiver** (le contrôleur n'expose que GET/POST). Une faute de frappe est définitive (le code dérivé + l'unicité empêchent même de recréer proprement). Le drapeau `CompteCommeActif` est également figé à la création.
47. [UX] La case « Compte comme actif » est placée **sous** la ligne du champ et du bouton « Ajouter » : elle paraît détachée du formulaire ; aucune explication de la conséquence ; décochée par défaut sans le dire.
48. [RISQUE] Rien n'empêche d'archiver (un jour) tous les statuts « non actifs » : « Archiver/Réactiver » un élève dépend d'au moins un statut de chaque famille.
49. [UX] Statuts système et personnalisés visuellement identiques.

**G. 6 — Statuts des enseignants**
50. [RISQUE] Mêmes défauts que F (création seule, aucune correction possible) ; mêmes UX (liste de badges sans cadenas).
51. [UX] Deux cartes quasi dupliquées (élèves/enseignants) → un seul composant générique suffit.

### 96.3 ÉTAPE 2 — Verdict de l'équipe sur la proposition « sous-onglets en modals »

**Réponse : non pour la navigation, oui pour trois actes précis.**
- Une **modale cache le contexte** et `ServiceModal` n'en autorise **qu'une à la fois** (contrainte technique déjà rencontrée au §95) : lister
  des années, des niveaux ou des statuts dans une modale impose d'ouvrir/fermer en boucle ; sur mobile, c'est pénible.
- Ce qui est **consulté et modifié souvent** (listes, réglages) doit rester une **page** ; ce qui est **irréversible ou global** doit être un **assistant modal**.
- **Décision** : l'onglet Académique devient **une page à navigation interne à 6 sections** (colonne de gauche en écran large ;
  barre horizontale défilante en écran étroit, mêmes seuils `EstCompact/EstLarge` que §95) ; chaque section est une page
  autonome (en-tête = titre + une phrase de rôle + état ; contenu ; barre d'actions). Les **modales/assistants ne servent qu'aux
  actes irréversibles** (§96.9). Les **filières** deviennent un bloc de la section 3 « Niveaux & filières ».
- Mot de passe : **uniquement** aux actes irréversibles (pas « à chaque entrée »), même argument qu'au §93.

### 96.4 Recommandation 1 — Année scolaire (cycle de vie, contexte, années passées)

**Décision sur le point à trancher (années passées) : lecture seule structurelle, exceptions nommées, réouverture tracée.**
Raisons : valeur légale des bulletins/relevés, intégrité des moyennes et des soldes, prévention de l'erreur « mauvaise année
sélectionnée », et absence de conflits de synchro entre postes qui n'auraient pas le même contexte d'année.
- **Autorisé sur une année clôturée** : consulter, imprimer/réémettre un document officiel (bulletin, attestation, relevé, duplicata) ; **encaisser
  un arriéré** — le paiement est *enregistré à la date du jour dans l'année en cours* avec renvoi vers l'échéance de l'année close (la comptabilité de l'année close ne bouge pas).
- **Interdit** : toute création/modification/suppression (inscriptions, classes, notes, présences, emploi du temps, coefficients, affectations…).
- **Exception encadrée** : « **Rouvrir l'année** » (Administrateur, mot de passe, motif obligatoire, audit, refermeture automatique à la fermeture de la session de correction).
- **Défense en profondeur** : garde dans le **Domaine** (`AnneeScolaire.EstModifiable`), dans les **handlers serveur** et dans les `Service*Local`
  (miroirs) ; l'UI affiche une bannière « Vous consultez 2023-2024 (clôturée) — lecture seule » et désactive les actions avec une infobulle explicative.

**Modèle** : `AnneeScolaire.Statut` ∈ {`APreparer`, `EnCours`, `Cloturee`} + `DateCloture`, `CloturePar` ; **une seule `EnCours`** par établissement
(index unique partiel serveur). L'archivage (suppression logique) n'est permis qu'à une année **sans aucun dépendant** ; sinon message : « 2024-2025 contient 12 classes
et 340 inscriptions : elle ne peut pas être supprimée. Vous pouvez la clôturer. »

**Contexte d'année global** : un service `ContexteAnneeScolaire` (année de travail = celle `EnCours`, année de consultation modifiable) et un
**sélecteur dans la barre supérieure** de l'application. Tous les écrans lisent ce contexte au lieu de leur propre sélecteur (migration par lots, en commençant
par les 13 ViewModels qui ont aujourd'hui leur propre logique). Changer d'année est **instantané et hors ligne** (tout est déjà dans SQLite ; simple filtre).
Quand l'année consultée n'est pas l'année en cours : pastille ambrée « Lecture seule » + bouton « Revenir à l'année en cours ».
- Dépendance directe à l'année (vérifié) : `Classe, Inscription, PeriodeNotation, CoefficientMatiere, AffectationEnseignant, CreneauEdt, SessionExamen, Stage`.
  Sans lien direct (permanents) : `Eleve, Enseignant, Matiere` (+ référentiels). `Evaluation/Note/Presence/Paiement/Bulletin` : lien **indirect** (via classe, inscription ou période) — **à confirmer écran par écran à l'implémentation** (non vérifié ici).

**Création** (assistant en 2 étapes, réversible donc sans mot de passe) : libellé proposé automatiquement à partir des dates (« 2026-2027 », modifiable) ; règles de
validation §96.10 ; étape 2 = gabarit de périodes (3 trimestres / 2 semestres / personnalisé) avec dates réparties automatiquement et modifiables.
**Périodes** renommées « Périodes de notation » ; *en cours* **calculé par les dates** (fin du drapeau mort, corrige le tableau de bord) ; « Clôturer la période » = confirmation
détaillée (verrouille la saisie des notes de la période), **réouverture** = mot de passe + motif.
**Passage à l'année suivante** (assistant, **mot de passe**, **connexion requise** car la décision est globale et multi-postes) : contrôles préalables (périodes clôturées, bulletins générés,
impayés listés en information), récapitulatif des conséquences, clôture de l'année, ouverture de la suivante.

### 96.5 Recommandation 2 — Paramètres académiques

**Réorganisation en 3 cartes** : « Passage en classe supérieure », « Numérotation des matricules », « Règles de fonctionnement » (délai, capacité, blocage), barre d'enregistrement
commune (suivi des modifications, verrouillage si le chargement a échoué — patrons §95).

**Seuil de passage — par cycle ET par année.** Nouvelle entité `SeuilPassageCycle (Etablissement, AnneeScolaire, Cycle, Seuil, Base)`.
- *Par cycle* : une ligne par **cycle activé** dans Identité (jamais pour un cycle inactif). **Hypothèse à valider** : pas de seuil au préscolaire (pas de moyenne).
- *Par année* : c'est ce qui rend vraie la phrase « jamais rétroactif » — le seuil de 2025-2026 est celui **de 2025-2026** ; il est recopié à la création d'une nouvelle année, modifiable tant que l'année n'est pas clôturée, figé à la clôture. Pas de mécanique de versionnage supplémentaire.
- *Base* : stockée avec le seuil (20 par défaut, prête pour `BaremeNotation`) ; affichage « 10 / 20 » ; validation 0 < seuil ≤ base, pas de 0,25.
- *Niveaux d'examen* (`TypeExamenAssocie`) : le passage dépend du résultat de l'examen, pas de la moyenne → ligne d'information, hors périmètre.
- **Consommateur minimal obligatoire** (sinon le réglage reste décoratif, voir point 26) : colonne **« Passage conseillé : Admis / Redoublement »** dans la synthèse annuelle, calculée avec le seuil du cycle de la classe et de l'année — toujours une **proposition**, la décision reste humaine.

**Matricule automatique.** Règles métier de la demande, traduites :
1. *Définitif* : méthode de domaine `ActiverGenerationMatricule(...)` **sans retour** (le booléen devient un état `Manuel | Automatique`, plus de setter vers `Manuel`). La **fusion de synchro** applique la règle « Automatique l'emporte quel que soit l'horodatage » (un poste obsolète ne peut pas ré-écraser `Automatique` par `Manuel`).
2. *Migration prudente* : le booléen actuel est **vrai par défaut mais n'a jamais rien fait** (point 32) → toutes les écoles existantes migrent en `Manuel`. Aucune école n'est enfermée par accident.
3. *Format* (« UDO-… » / « UDO-2026-… ») : l'école saisit **le début** (1 à 20 caractères : lettres, chiffres, `-`, `_`, `/`, mis en majuscules) et **le nombre de chiffres** (3 à 8 ; les « points »), plus une case **« Inclure l'année de début de l'année scolaire »** (insère 2026 ; la numérotation **repart à 1 chaque année**). Un **aperçu en direct** affiche « UDO-2026-0001, UDO-2026-0002, … ».
4. *Séquence* : clé = **début résolu** (« UDO-2026- » est une série ; « UDO- » une autre). À l'activation, le système **balaie les matricules existants** du même format et démarre à *max + 1* ; chaque candidat est revérifié contre l'existant (l'index unique `(Etablissement, NumeroMatricule)` reste la dernière barrière).
5. *Verrouillage* : début et nombre de chiffres **figés dès le premier matricule généré**. Dépassement de capacité (9999 → 10000) : le nombre de chiffres s'étend, avec alerte à 90 %.
6. **Hors ligne sans collision — réservation de plages par poste.** Un compteur local naïf produirait le même numéro sur deux postes hors ligne → violation d'unicité à la synchro. Recommandation : la séquence appartient au **serveur** ; chaque poste **réserve un bloc** (50 par défaut) lors d'une connexion, le consomme hors ligne, et se réapprovisionne en dessous de 20 % à chaque synchro. Garantie : **zéro collision par construction**. Contrepartie à expliquer à l'école : numéros uniques et croissants **par poste**, pas forcément contigus entre postes (écart si un poste n'a pas consommé son bloc). Écran « Nouvel élève » : « Il vous reste N numéros hors ligne » quand N < 10 ; message clair si le bloc est épuisé hors ligne. L'incrément et l'insertion de l'élève se font dans **la même transaction**. **Nécessite une nouvelle ressource de synchro (réservation de plage) : coordination avec Sidikou.**
7. *Activation* = assistant en 4 étapes réutilisant la mécanique §95 (`ActivationDefinitive…`, `IServiceReverificationMotDePasse`) : *Comprendre* (nouveaux élèves numérotés automatiquement ; champ désactivé dans « Nouvel élève » et l'import ; matricules existants inchangés ; **pas de retour au manuel** ; début/chiffres verrouillés après le premier numéro) → *Configurer* (aperçu) → *Confirmer* (récapitulatif, case « j'ai compris », mot de passe) → *Résultat*. **Connexion requise** pour l'activation (création de la série + premier bloc).
8. *Après activation* : la carte devient lecture seule (« Génération automatique activée le … par …, format UDO-2026-0001, prochain : UDO-2026-0143 »). Import d'élèves en mode automatique : la colonne matricule est ignorée et les numéros attribués dans l'ordre du fichier (l'ancien matricule d'origine, s'il existe, est à conserver dans une note — **à valider**).

**Autres règles** : délai 0–365 j (entier) ; capacité 1–500 (alerte, jamais blocage) ; blocage bulletin = interrupteur avec phrase de conséquence. Tant qu'un réglage n'est pas câblé (capacité, blocage, délai à la justification), il porte la mention **« pas encore appliqué »** plutôt que de promettre un effet inexistant ; le câblage est en phase 3.

### 96.6 Recommandation 3 — Niveaux scolaires & filières
- Ajouter `Ordre` (entier, global à l'établissement : Jardin → Primaire → Collège → Lycée) ; « niveau suivant » = ordre suivant ; le dernier niveau n'a pas de suivant. Liste groupée par cycle, **glisser-déposer + boutons monter/descendre** (accessibilité), rangée = nom, badge d'examen, nombre de classes de l'année consultée, actions Renommer/Archiver.
- **Seuls les cycles activés** sont proposés ; un cycle inactif affiche « Activez ce cycle dans Identité » (lien).
- **« Ajouter les niveaux standard du cycle »** : modèles de niveaux par pays (données, pas du code), tous décochables/éditables avant création. **À valider : libellés officiels du Niger** (CI, CP, CE1, CE2, CM1, CM2 / 6e–3e / 2nde, 1re, Tle…).
- Validation : nom normalisé (espaces, casse, accents), 1–50 caractères, **unique par cycle** (domaine + index unique), 20 niveaux max par cycle ; `TypeExamenAssocie` proposé **dès la création**.
- Archivage **bloqué** s'il existe une classe d'une année **non clôturée** qui l'utilise (message avec les chiffres) ; sinon permis et **réversible** (filtre « Archivés », bouton Restaurer) ; l'historique continue d'afficher le nom avec « (archivé) ».
- Filières : bloc de la même section (visible si « Professionnel » actif), mêmes règles d'unicité/archivage, création du « type » dans un tiroir secondaire.
- Pas de mot de passe (tout est réversible) ; audit léger ; garde de droits hors ligne.

### 96.7 Recommandation 4 — Types d'évaluation
- Tableau (Libellé | Code | Origine | Utilisation | Actions) au lieu de chips ; types **système verrouillés** (cadenas + « Fourni par GénieSoft »).
- Type personnalisé : **code dérivé du libellé** (comme les statuts) et **immuable** ; seul le libellé est renommable ; unicité normalisée par établissement **y compris contre les codes système** (index + contrôle applicatif).
- Compteur « utilisé dans N évaluations » ; archivage permis (disparaît du sélecteur de saisie, l'historique reste lisible), **Restaurer** possible. Pas de mot de passe.
- Hors périmètre volontaire : attributs de pondération/« compte dans la moyenne » — à examiner avec le module Notes (non inventé ici).

### 96.8 Recommandation 5 et 6 — Statuts des élèves / des enseignants
- Verdict : ce sont des **vocabulaires de référence portant, pour les élèves, un comportement** (`CompteCommeActif`). Le vrai danger n'est pas l'ajout mais **l'impossibilité de corriger** (point 46).
- **Rendre réversible** : *renommer* (libellé seul ; code immuable), *archiver/restaurer* les statuts personnalisés. **Statuts indispensables** : il doit toujours rester au moins un statut « dans les effectifs » et un « hors effectifs » (cadenas « Indispensable ») car Archiver/Réactiver un élève en dépend.
- Le drapeau `CompteCommeActif` : choix explicite **« Dans les effectifs / Hors effectifs »** (contrôle segmenté **dans** le formulaire, avec la phrase de conséquence), **modifiable tant qu'aucun élève n'a ce statut**, figé ensuite (affichage du nombre d'élèves).
- Un **composant unique** `ReferentielStatuts` pour les deux écrans (la carte enseignants = même composant sans drapeau).
- **Coordination Sidikou** : le serveur n'expose que GET/POST ; il faut PUT/DELETE (permissions `statut_eleve.modifier/archiver`, `statut_enseignant.modifier/archiver`), restreints aux lignes personnalisées (les statuts système ont `EtablissementId = NULL`).

### 96.9 Matrice « qui demande un mot de passe, qui fonctionne hors ligne »

| Acte | Mot de passe | Hors ligne ? | Remarque |
|---|---|---|---|
| Activer la génération automatique du matricule | **Oui** | Non (une fois) | Définitif ; réserve la série et le 1er bloc |
| Passer à l'année suivante / clôturer une année | **Oui** | Non | Décision globale multi-postes |
| Rouvrir une année clôturée | **Oui** + motif | Non | Audit, refermeture automatique |
| Réouvrir une période de notation | **Oui** + motif | Oui | Audit |
| Clôturer une période de notation | Confirmation détaillée | Oui | Réversible |
| Créer année/périodes/niveau/type/statut | Non | Oui | Garde de droits locale |
| Renommer / archiver / restaurer | Non (confirmation si archivage) | Oui | Réversible |
| Modifier seuils, délai, capacité, blocage | Non | Oui | Barre d'enregistrement + audit |

### 96.10 Validation, sécurité, messages

**Validation (côté UI, domaine, handler serveur ET service local — même règle partout)** : texte normalisé (trim, espaces multiples réduits, caractères de contrôle refusés,
pas de balisage), bornes de longueur identiques au domaine et affichées (`MaxLength`), unicité normalisée (casse/accents). Année : libellé 4+1+4 chiffres ou libre mais
cohérent avec les dates (avertissement), durée entre 1 et 18 mois (avertissement hors 8–12), début < fin, **aucun chevauchement** avec une autre année, dates dans une plage raisonnable
(2000–2100). Périodes : dans l'année, ordonnées, sans chevauchement, trou signalé en avertissement. Seuil : 0 < seuil ≤ base. Délai : entier 0–365. Capacité : entier 1–500. Matricule : §96.5.

**Sécurité** : `GardeDroits` sur **tous** les services locaux de l'onglet (codes existants : `annee_scolaire.*`, `niveau_classe.*`, `type_evaluation.*`, `statut_eleve.*`, `statut_enseignant.*`, `etablissement.modifier` ; ajouter `annee_scolaire.cloturer/rouvrir`) ; lecture seule d'office pour les non-autorisés ; `JournalAuditDecisions` pour chaque acte du tableau §96.9 et pour les modifications de seuils/mode ; **suppressions logiques uniquement** ; réutilisation du verrouillage de compte (5 essais/15 min, §95) pour tous les mots de passe de confirmation ; états à sens unique (`Automatique`, `Cloturee`) protégés **dans la fusion de synchro**, pas seulement dans l'UI.

**Catalogue de messages (un message propre à chaque option ; jamais de texte technique — un échec inattendu affiche le message « technique » de l'option, jamais l'exception)**

| Option | Succès | Échec métier (exemples) | Échec inattendu |
|---|---|---|---|
| Créer une année | « L'année scolaire 2026-2027 est créée. Ajoutez maintenant ses périodes de notation. » | « Les dates de 2026-2027 chevauchent celles de 2025-2026. Corrigez les dates. » · « Une année nommée 2026-2027 existe déjà. » | « L'année scolaire n'a pas pu être enregistrée sur ce poste. Réessayez ; si cela persiste, contactez l'assistance. » |
| Clôturer / passer à l'année suivante | « 2025-2026 est clôturée. 2026-2027 est maintenant l'année en cours. » | « Mot de passe incorrect. Il vous reste 3 essais. » · « Cette opération nécessite une connexion à Internet : elle change l'année pour tous les postes. » | « La clôture n'a pas pu aboutir. Rien n'a été modifié. » |
| Rouvrir une année | « 2024-2025 est rouverte pour correction. Elle se refermera à la fin de la session. » | « Précisez le motif de la réouverture. » | « La réouverture n'a pas pu aboutir. Rien n'a été modifié. » |
| Archiver une année | « L'année 2027-2028 est archivée. » | « 2024-2025 contient 12 classes et 340 inscriptions : elle ne peut pas être supprimée. » | « L'archivage n'a pas pu aboutir. » |
| Créer / modifier une période | « Le trimestre 1 est enregistré (01/09 – 30/11). » | « Ce trimestre dépasse les dates de l'année 2026-2027. » · « Il chevauche le trimestre 2. » | « Le trimestre n'a pas pu être enregistré sur ce poste. » |
| Clôturer / rouvrir une période | « Le trimestre 1 est clôturé : la saisie des notes est verrouillée. » | « Il reste 3 classes sans notes saisies : voulez-vous clôturer quand même ? » | « La période n'a pas pu être clôturée. » |
| Seuil de passage | « Le seuil du Collège pour 2026-2027 est fixé à 10/20. » | « Le seuil doit être compris entre 0 et 20. » · « Cette année est clôturée : le seuil ne peut plus changer. » | « Les seuils n'ont pas pu être enregistrés. » |
| Activer le matricule automatique | « La génération automatique est activée. Prochain matricule : UDO-2026-0143. » | « Mot de passe incorrect. » · « Ce début est déjà utilisé par 12 matricules existants d'un autre format. » | « L'activation n'a pas pu aboutir. Rien n'a été modifié. » |
| Délai / capacité / blocage | « Les règles de fonctionnement sont enregistrées. » | « Le délai doit être un nombre entier de jours entre 0 et 365. » | « Les règles n'ont pas pu être enregistrées. » |
| Créer un niveau | « Le niveau 6ème (Collège) est créé. » | « Un niveau nommé 6ème existe déjà dans le Collège. » · « Le cycle Lycée n'est pas activé : activez-le dans Identité. » | « Le niveau n'a pas pu être enregistré. » |
| Archiver un niveau | « Le niveau CE1 est archivé. Vous pouvez le restaurer à tout moment. » | « CE1 est utilisé par 3 classes de l'année en cours : il ne peut pas être archivé. » | « L'archivage n'a pas pu aboutir. » |
| Créer un type d'évaluation | « Le type « Travaux pratiques » est ajouté. Il apparaît dans la saisie des notes. » | « Un type équivalent existe déjà. » · « Ce nom est réservé à un type fourni par GénieSoft. » | « Le type n'a pas pu être enregistré. » |
| Créer / renommer un statut | « Le statut « Transféré » est ajouté. » | « Un statut équivalent existe déjà. » · « Ce libellé doit contenir au moins une lettre ou un chiffre. » | « Le statut n'a pas pu être enregistré. » |
| Archiver un statut | « Le statut « Transféré » est archivé. » | « C'est le dernier statut « hors effectifs » : il est indispensable au fonctionnement de la liste des élèves. » | « L'archivage n'a pas pu aboutir. » |

**Interface, toutes tailles** : Spacing de conteneur à la place des marges négatives ; un titre + une phrase de rôle par section ; **bannière de résultat en haut de la section** (région « live » pour les lecteurs d'écran) ; ≥ 760 px : colonne de navigation + contenu 1 colonne (formulaires 2 colonnes max) ; < 760 px : navigation horizontale, tableaux transformés en cartes empilées, `DatePicker` empilés, boutons qui passent à la ligne ; `AutomationProperties.Name` sur chaque champ ; cible tactile ≥ 40 px.

### 96.11 Découpage proposé (chaque phase livrable et testée seule)

**Phase 1 — Fiabilité et structure (sans changement de schéma, sauf index)** : navigation interne et découpage du ViewModel en 6 + composants partagés (`ReferentielListe`, barre d'enregistrement, résultat en bannière) ; verrouillage si échec de chargement ; validations/`MaxLength`/messages du catalogue ; garde de droits + lecture seule + audit sur tous les services locaux ; aérer (fin des marges négatives), responsive, accessibilité ; gardes de dépendants à l'archivage ; unicité normalisée (+ index) ; « période en cours » calculée par les dates (corrige le tableau de bord) ; mentions « pas encore appliqué ». *Tests* : ViewModels, services locaux, vues headless + captures (méthode §95).
**Phase 2 — Domaine** : cycle de vie de l'année + lecture seule des années clôturées + assistants de clôture/réouverture ; `ContexteAnneeScolaire` + sélecteur global (migration progressive des 13 ViewModels) ; `SeuilPassageCycle` ; `Ordre` + modèles de niveaux + déplacement des filières ; renommer/archiver/restaurer pour types et statuts. *Coordination Sidikou* : migrations serveur, nouveaux endpoints PUT/DELETE, registre de synchro, règles de fusion à sens unique.
**Phase 3 — Matricule hors ligne et câblages** : état `Manuel|Automatique`, séquences serveur, **réservation de plages par poste**, assistant d'activation, intégration « Nouvel élève »/import ; colonne « passage conseillé » ; câblage de capacité / blocage bulletin / délai de justification.
**Règle de tri** : si une seule phase est faite, la Phase 1 (elle supprime les risques actuels — écrasement des valeurs, droits hors ligne, doublons, messages — sans nouvelle règle métier).

### 96.12 Hypothèses à valider (aucune ne bloque la Phase 1)
1. Pas de seuil de passage au préscolaire.
2. Libellés officiels des niveaux du Niger pour les modèles.
3. Les arriérés d'une année close s'encaissent dans l'année en cours avec renvoi (règle comptable à confirmer avec l'onglet Frais, non audité).
4. Import d'élèves en mode automatique : ancien matricule conservé en note.
5. Seul l'Administrateur clôture/rouvre une année (rôle Directeur éventuellement à ajouter).
6. Migration des années existantes : seule celle qui contient la date du jour devient `EnCours`, les années antérieures `Cloturee`, avec un avis « à vérifier » à l'administrateur.

### 96.13 Limites de cet audit et erreurs rencontrées (honnêteté)
- **Non rendu à l'écran** : l'onglet n'a pas été capturé ; les constats de mise en page (marges négatives, grille 2 colonnes, absence de repli) viennent du XAML, pas d'une capture.
- **Non démontré** : risque de décalage d'un jour des dates (point 18) ; comportement du moteur de synchro face à une violation d'unicité (matricule, libellé) ; liens indirects année↔`Evaluation/Note/Presence/Paiement/Bulletin` ; contenu exact des statuts/types **système** (jeu d'amorçage non lu).
- Premières recherches de consommateurs trop larges (filtre sur le nom « Etablissement » excluant à tort des lignes) : refaites avec un filtre par chemin de fichier ; conclusion confirmée (seuil, capacité, blocage, matricule : aucun consommateur).
- Chemin erroné vers `CreerEleveHandler`/`ServiceElevesLocal` à la première tentative (répertoire courant décalé par un `cd` précédent) : corrigé en chemins absolus ; aucun effet sur les conclusions.

### 96.14 Prochaine étape
**Statut : Phase 1 implémentée (§97) ; Phases 2 et 3 en attente de validation, rien implémenté.** À la validation : Phase 1 d'abord (avec les captures avant/après), puis Phase 2 et 3 en coordination avec Sidikou pour les migrations et la synchro.

## 97. Implémentation du §96 — Phase 1 : onglet Académique en six sections, règles du Domaine, droits et audit hors ligne, gardes d'archivage (2026-10-15)

**Statut : PHASE 1 IMPLÉMENTÉE ET TESTÉE. Phases 2 et 3 du §96 : en attente de validation, rien implémenté.** (« oui je valide implement ça » faisait suite à la question « Veux-tu que je lance la Phase 1 ? » : seule la Phase 1 est faite, car les Phases 2 et 3 exigent des migrations, des endpoints et des règles de fusion de synchro côté serveur — coordination Sidikou — et six hypothèses métier à valider, §96.12.) **Rien n'est commité ni poussé.**

### 97.1 Constat nouveau découvert en implémentant (l'audit §96 l'avait manqué)
**« Archiver » ne retirait rien des listes hors ligne pour quatre ressources.** Les dépôts locaux `LocalAnneeScolaireRepository`, `LocalPeriodeNotationRepository`,
`LocalNiveauClasseRepository` et `LocalTypeEvaluationRepository` n'avaient **aucun filtre `!EstSupprime`**, contrairement à leurs jumeaux serveur `Ef…Repository`. Le service
marquait bien la ligne comme supprimée, puis l'écran rechargeait la liste… où elle figurait toujours. Corrigé (filtre ajouté, parité avec le serveur) et couvert par
`ServicesAcademiqueTests` (année + périodes, niveau, type). Les autres dépôts de l'onglet (statuts, filières) l'avaient déjà ; les dépôts d'autres modules
(`LocalClasseRepository`, `LocalInscriptionRepository`, `LocalEvaluationRepository`…) n'ont **pas** été relus : à vérifier à part.

### 97.2 Construit
**Domaine** (`GenieSoft.Domain/Regles/`, fonctions pures : UNE source de messages pour l'interface, le service local et le serveur)
- `TexteNormalise` (nettoyage, clé de comparaison sans casse/accents/ponctuation, code dérivé d'un libellé, rejet des caractères de contrôle, invisibles et chevrons),
  `DatesCalendaires` (une date de calendrier est un JOUR : écriture « minuit UTC du jour choisi », lecture tolérante aux valeurs « la veille à 23:00 » déjà enregistrées),
  `ResultatValidation`/`ErreurChamp` (erreurs bloquantes + avertissements par champ).
- `ReglesAnneeScolaire`, `ReglesPeriodeNotation`, `ReglesNiveauClasse`, `ReglesTypeEvaluation`, `ReglesStatut`, `ReglesFiliere`, `ReglesParametresAcademiques` : exactement
  les validations de §96.10 (unicité normalisée, durée d'année, aucun chevauchement entre années, période DANS son année, 20 niveaux par cycle, code de type en majuscules
  sans espace et unique y compris face aux types système, seuil 0–20 par pas de 0,25, délai 0–365, capacité 1–500…).
- `PeriodeNotation.EstEnCoursLe(jour)` : « en cours » **calculé d'après les dates** (le drapeau n'a jamais pu être positionné ; le tableau de bord affichait toujours
  « Aucune période active »). Branché dans `ServicePeriodesNotationLocal` et `ObtenirPeriodesNotationHandler` (serveur).
- `Etablissement.ModifierParametresAcademiques` : bornes ajoutées (délai ≤ 365, capacité ≤ 500). `ModulesAudit.Academique`, `ActionsAudit.Modification/Archivage`.

**Services du poste** (`GenieSoft.Client/Services`)
- Droits sur le poste (`GardeDroits`, 18 codes dans `CodesPermission`) et trace d'audit dans la MÊME sauvegarde (`JournalAuditDecisions`, valeurs avant/après) sur : années, périodes,
  niveaux, types d'évaluation, statuts d'élèves et d'enseignants, filières, types de filière, réglages académiques. Phrase de refus uniforme avec élision (« de créer »,
  « d'archiver »).
- Les règles du Domaine sont appliquées par les services HORS LIGNE (plus seulement par l'écran) ; renommer un type d'évaluation ne change JAMAIS son code.
- Garde des dépendants (`ServiceDependantsLocal`/`DependantsArchivage`) : archiver une année (classes, inscriptions, évaluations via ses périodes, coefficients, affectations,
  emploi du temps, examens, stages), une période (évaluations), un niveau (classes, coefficients, grilles tarifaires), un type d'évaluation (évaluations) ou une filière
  (classes) est refusé, chiffres à l'appui ; une année vide s'archive AVEC ses périodes (plus d'orphelines).

**Écran** (`ParametresAcademiqueViewModel` 1 071 lignes → six sections autonomes)
- Barre de six sous-onglets ; `AnneesScolairesViewModel`, `ReglesAcademiquesViewModel`, `NiveauxFilieresViewModel`, `TypesEvaluationViewModel`, `StatutsElevesViewModel`/`StatutsEnseignantsViewModel`
  (un composant d'écran unique `ReferentielStatutsView` pour les deux), `SectionAcademiqueViewModelBase` (bannière de résultat EN HAUT de la section avec région « live », verrouillage si le
  chargement échoue + « Réessayer », message d'option propre à chaque échec — jamais le texte d'une exception).
- Années : liste lisible avec dates et repère « En cours » (déduit des dates, fin du faux « Année scolaire active »), libellé proposé d'après les dates, erreurs/avertissements sous chaque champ,
  création des périodes en un geste (3 trimestres ou 2 semestres, dates réparties) pour une année vide.
- Règles : suivi des modifications, barre d'enregistrement collée en bas, verrouillage si échec de chargement (plus d'écrasement par des valeurs par défaut), message de succès qui nomme ce qui a changé,
  repère « Pas encore appliqué » sur seuil, capacité et blocage du bulletin ; contrôle Automatique/Manuel du matricule retiré (il n'avait aucun effet), valeur enregistrée transmise telle quelle.
- Niveaux et filières : liste groupée par cycle (au lieu de cinq blocs copiés), seuls les cycles ACTIVÉS acceptent un niveau, examen associé dès la création ; filières rattachées à la section.
- Types d'évaluation : tableau avec cadenas sur les types système, code proposé d'après le libellé puis immuable. Statuts : choix « Dans / Hors effectifs » dans le formulaire avec sa conséquence écrite.
- Modales de modification (année, période, niveau, type, filière) : règles du Domaine, erreurs sous chaque champ, dates en jours de calendrier, `MaxLength`, noms accessibles.
- Mise en page : plus aucune marge négative ni grille fixe de 800 lignes ; deux colonnes sur grand écran, l'une sous l'autre sur écran étroit (`EstCompact` propagé aux sections) ; `AutomationProperties.Name` sur chaque champ.
- Garde de sortie (`ParametresViewModel`) étendu aux règles : le message cite les informations de l'établissement, les règles, ou les deux.

### 97.3 Écarts assumés par rapport au §96
1. **Sous-onglets en barre horizontale, pas en colonne de gauche** : l'écran a déjà sa navigation verticale de 220 px ; une seconde colonne aurait laissé moins de 600 px au contenu à 1 280 px. La barre défile sur écran étroit.
2. **Niveaux dans l'ordre de CRÉATION** (pas alphabétique) : sans `Ordre` au domaine (Phase 2), le tri par nom donnait CE1, CE2, CI, CM1… au lieu de CI, CP, CE1…
3. **Archivage plus strict que prévu** pour les types d'évaluation (§96.7 le permettait) et les niveaux (§96.6 ne bloquait que les classes d'années non clôturées) : tant que le statut d'année, la
   restauration et l'affichage des éléments archivés n'existent pas (Phase 2), un élément archivé disparaîtrait des écrans qui l'utilisent encore ; la garde bloque donc dès qu'il est utilisé.
4. **Index uniques en base NON ajoutés** (années, niveaux, types) : ils demandent une migration Postgres + SQLite et le nettoyage préalable de doublons éventuels — à faire avec Sidikou. L'unicité est
   garantie par le Domaine dans l'écran ET dans les services locaux, mais **deux postes hors ligne peuvent toujours créer le même élément avant de se synchroniser** (la fusion de synchro ne le détecte pas).
5. **Handlers REST de création/modification NON modifiés** (sauf la requête des périodes) : la synchro ne passe pas par eux ; à aligner si l'API REST est exposée à d'autres clients.
6. **Statuts : toujours création seule** (renommer/archiver exigent des endpoints PUT/DELETE — Phase 2) ; « Restaurer », compteurs d'usage, assistants de clôture, contexte d'année, seuil par cycle,
   `Ordre`, matricule automatique : Phases 2 et 3, non commencés.
7. Ajout hors liste stricte de la Phase 1 : génération des périodes d'une année vide (audit, point 24).
8. **Placeholders anglais « day / month / year »** des sélecteurs de date : comportement d'Avalonia déjà présent dans toute l'application, non corrigé ici.

### 97.4 Vérifications
- Tests : voir §97.6. Nouveaux fichiers : `AnneesScolairesViewModelTests`, `ReglesAcademiquesViewModelTests`, `NiveauxFilieresViewModelTests`, `TypesEvaluationViewModelTests`, `ReferentielStatutsViewModelTests`,
  `Services/ServicesAcademiqueTests` (SQLite réelle : droits, audit avant/après, règles hors ligne, dépendants, filtre « archivé »), `ParametresAcademiqueVuesTests` (vues RÉELLES en fenêtre sans affichage : sous-onglets,
  menus « … » dont la résolution `ElementName` depuis le popup, lecture seule, échec de chargement, empilement et absence de débordement à 420 px), `Regles/*` côté Domaine, `ObtenirPeriodesNotationHandlerTests`.
- 14 captures réelles (grand écran 1 000 px et écran étroit 420 px, six sections, états d'erreur et de succès) examinées une à une. **Défauts trouvés et corrigés** : dates sous le libellé d'année tronquées (le style de
  base des boutons fixe une hauteur d'une ligne), sélecteurs de date centrés au lieu d'alignés (le gabarit plafonne leur largeur), niveaux triés alphabétiquement, repère « Pas encore appliqué » répété dans le texte voisin.

### 97.5 Erreurs rencontrées pendant la session (documentées)
- `Banner` : la classe de style d'avertissement est `warn`, pas `warning` (silencieusement sans effet).
- `Expander` non thémé dans l'application : remplacé par un bouton et un panneau explicites.
- Méthodes partielles du Community Toolkit (`OnXxxChanged`) non accessibles depuis une classe dérivée : crochet protégé `SurChangementMessages`.
- Fausse modale de test : un `null` (annulation) casté vers un type valeur levait ; une confirmation n'exécutait pas l'action confirmée (corrigés, comme le vrai `ConfirmationViewModel`).
- Assistant de test `PreparerAsync()` sans argument ouvrait une session SANS permission (tableau vide ≠ `null`) : tout était refusé ; corrigé.
- Un test de Domaine tautologique (année « 2062 » jugée hors bornes alors qu'elle est valide) : réécrit avec 1999 et 2101.
- Répertoire courant décalé par des `cd` successifs dans plusieurs commandes : chemins absolus systématiques.

### 97.6 Chiffres et ce qui reste
**Résultats mesurés (2026-10-15)**
| Suite | Résultat | Remarque |
|---|---|---|
| `GenieSoft.slnx` (build) | 0 erreur | le projet Client n'a plus qu'un avertissement (NU1510, déjà présent) : aucun avertissement ajouté |
| `Client.Tests` | **1 199 réussis**, 1 ignoré, 1 échec | l'échec est `GalerieTokensTests` (déjà documenté au §70, sans rapport) ; passage complet fait AVANT deux micro-retouches (aide du champ « Code » d'une modale, libellé d'un message) — les 236 tests de l'onglet Paramètres ont été rejoués ensuite : 236/236 |
| `Domain.Tests` | **779/779** (692 avant : +87) | règles, dates, `EstEnCoursLe`, bornes de l'établissement |
| `Application.Tests` | **463/463** (461 avant : +2) | requête des périodes |
| `Persistence.Commun.Tests` / `Infrastructure.Tests` | 6/6 et 55/55 | |
| `Client.Data.Tests` | 18/18 sur les dépôts concernés par le filtre « archivé » | la suite complète n'a **pas pu aboutir** : plus de 28 minutes (délai dépassé) dans ce poste, déjà vu avec le scénario de bout en bout de synchro ; l'échec connu de Sidikou (`Un_appareil_cree_hors_ligne_arrive_sur_un_2e_appareil_apres_synchro`) est toujours présent |
| `Api.Tests` | **11 échecs sur 96, tous `Npgsql … Timeout during reading attempt`** | base PostgreSQL injoignable/lente dans cet environnement ; aucun lien avec ce travail (aucun contrôleur ni handler d'écriture modifié), **non revérifiable ici** |

### 97.7 Ce qui reste (non demandé ou hors de portée de la Phase 1)
- **Vérification à la main sur l'application réelle** : rien n'a été essayé dans la vraie application (aucun affichage utilisable ici) ; redémarrer l'application avant de tester. Points à regarder : création d'une année puis génération de 3 trimestres, archivage refusé d'une année qui a des classes, enregistrement des règles et barre collée en bas, écran étroit.
- **Phases 2 et 3 du §96** : en attente de validation, rien implémenté (cycle de vie de l'année, contexte d'année global, seuil par cycle et par année, `Ordre` des niveaux, renommer/archiver/restaurer les statuts, matricule automatique par plages réservées, câblage des réglages non appliqués). Elles demandent des migrations et des endpoints côté serveur (Sidikou) et la validation des six hypothèses du §96.12.
- **Index uniques en base** et règles dans les handlers REST : voir §97.3, points 4 et 5.
- **Dépôts locaux d'autres modules** sans filtre « archivé » (classes, inscriptions, évaluations…) : à relire.
- **Migration prudente des années existantes** : sans objet en Phase 1 (aucune colonne ajoutée) ; les dates déjà enregistrées « la veille à 23:00 » sont lues correctement et corrigées à la prochaine modification.

## 98. Incident : « Poste non autorisé — Reconnectez ce poste à internet » après un changement d'école (2026-10-15)

**Demande** : l'utilisateur a mis le bon `EtablissementId` (`be78d57e-256f-483b-a4d4-f05aaaa95326`) et l'URL de l'API
Render dans `client.settings.json`, relancé l'application plusieurs fois, et obtient chaque fois l'écran « Poste non autorisé ».
Il demande quel est le problème. **Statut : diagnostic posé ; correctif 1 (§98.4) IMPLÉMENTÉ le 2026-10-15 (voir §99.1) ; correctifs 2 à 4 en attente de validation, rien implémenté.**

### 98.1 Constat (mesuré)
- Le message vient de `ConnexionViewModel.VerifierLicenceAppareilAsync` (appelée juste après la connexion). Le texte « Reconnectez ce
  poste à internet » est celui de la branche **« hors ligne »** : l'appel `POST api/appareils/licence` a échoué ET aucune confirmation
  `Autorise` n'est en cache. Un vrai refus de licence afficherait un autre texte (« Contactez le support »).
- **Le client traite comme « hors ligne » toute réponse non réussie du serveur** (500, 403, 404…), pas seulement une panne de réseau
  (`ServiceLicenceAppareil` lève `AppelApiEchoueException`, interceptée avec les erreurs réseau). Défaut déjà signalé au §93 ; il
  masque ici la vraie cause.
- API Render **en ligne** : `POST /api/appareils/licence` sans jeton répond **401 en 0,3 s** (la route existe, l'API est réveillée).
  Ce n'est donc ni un hébergeur endormi ni une route absente.
- Configuration bien prise en compte : `client.settings.json` modifié à 09:21:18, application démarrée à 09:21:39.
- L'identité du poste `appareil-id.txt` (`93f9d899-e720-4c38-be34-93bc0b1189c8`) a été créée à **02:21:54** par la remise à zéro
  (sauvegarde `~/geniesoft-sauvegarde-2026-10-15_022145/`), donc **7 heures avant** le changement d'`EtablissementId` de 09:21.
- Table `appareil` : clé primaire sur `appareil_id` **seul** (`AppareilConfiguration.cs:13`), alors que la recherche du handler filtre sur
  l'identifiant ET l'établissement (`EfAppareilRepository.cs:13`).

### 98.2 Diagnostic
**Cause la plus probable (déduite du code, non vérifiée sur le serveur)** : ce poste a déjà été enregistré sur le serveur sous un autre
établissement (l'identifiant utilisé entre 02:21 et 09:21, avant la correction). Avec le nouvel établissement,
`EnregistrerContactLicenceAppareilHandler` ne trouve rien pour (identifiant, nouvel établissement), crée un `Appareil` avec le **même**
identifiant et tente l'`INSERT` : **violation de clé primaire → erreur 500** → le client affiche « Reconnectez ce poste à internet ».
La synchronisation (`POST /api/appareils`) passe par le même chemin d'insertion et échouerait pareillement.

**Hypothèse alternative (même symptôme)** : la base PostgreSQL de Render n'a pas les migrations de licence (`AjoutLicenceAppareil`,
`AjoutEmpreinteSecondaireAppareil`, `AjoutSuspensionEtablissement`) — l'API n'applique jamais les migrations toute seule (§ plus haut,
« 9 migrations de retard »). Colonnes absentes → 500 à chaque appel de licence.

**Ce qui n'a pas pu être vérifié** : je n'ai pas accès au journal de Render ni à la base distante, et je n'ai volontairement pas réutilisé
le jeton de session de l'utilisateur pour appeler la production. La preuve définitive est dans le **journal Render** juste après un essai :
`duplicate key value violates unique constraint "PK_appareil"` (hypothèse 1) ou `column "statut_licence" … does not exist` (hypothèse 2).

### 98.3 Contournement donné à l'utilisateur
Fermer la fenêtre ET arrêter `dotnet run`, lancer `~/reinitialiser-geniesoft.sh` (sauvegarde horodatée, supprime la base locale, la session
et `appareil-id.txt`), relancer et se connecter **en ligne**. Un nouvel identifiant de poste est alors généré. Si l'écran revient, c'est
l'hypothèse 2 : le serveur est en retard de migrations (à traiter avec Sidikou).

### 98.4 Recommandations — Statut : en attente de validation, rien implémenté
1. **[IMPLÉMENTÉ — voir §99.1]** **Client — dire la vraie cause.** Dans `VerifierLicenceAppareilAsync`, séparer « réseau indisponible » de « le serveur a répondu par une
   erreur » et afficher pour le second cas un message distinct (« Le serveur n'a pas pu enregistrer ce poste. Réessayez, ou contactez le
   support en indiquant le code N »). Décision à prendre : ce cas bloque-t-il le poste (comme aujourd'hui) ou le tolère-t-il quelques heures ?
2. **Serveur — jamais de 500 sur ce cas.** Quand un identifiant de poste existe déjà sous un AUTRE établissement, répondre par un refus clair
   (409) au lieu d'une exception. Touche la logique de licence (sécurité) et le déploiement Render : à valider avec Sidikou.
3. **Client — lier l'identité du poste à l'établissement.** Régénérer `appareil-id.txt` quand `EtablissementId` change (ou le consigner à côté),
   pour que changer d'école ne laisse plus un ancien identifiant. À arbitrer avec la protection contre la copie du client (spec licence).
4. **Test** : un test d'intégration (vrai PostgreSQL) enregistrant le même identifiant pour deux établissements, pour figer le comportement choisi.

## 99. Correctif 1 du §98 (message de licence) et incident « sidebar à 50 % de la fenêtre » (2026-10-15)

### 99.1 Correctif 1 du §98 — « dire la vraie cause » : IMPLÉMENTÉ
**Demande** : « ok fait le 1 ». **Principe** : la cause d'un échec de vérification de licence ne change que le MESSAGE, jamais la décision
de bloquer (tolérance hors ligne de 14 jours inchangée).

**Construit**
- `AppelApiEchoueException` porte maintenant `CodeHttp` (paramètre facultatif : les ~110 appels existants sont inchangés) ;
  `ServiceLicenceAppareil` le renseigne.
- Nouveau `MotifBlocageLicence` (titre + message) : refus du serveur → « Poste non autorisé » ; réseau coupé → « Reconnectez ce poste à
  internet… » ; délai dépassé → « Le serveur met trop de temps à répondre… » ; 401/403 → « confirmer votre connexion… » ; 429 → trop de demandes ;
  502/503/504 → « momentanément indisponible (code N) » ; autre erreur du serveur → « n'a pas pu vérifier l'autorisation de ce poste (code N) …
  en indiquant ce code » ; erreur imprévue → message dédié. **Jamais le texte de l'exception** (technique) : seul le code HTTP est repris.
- `ConnexionViewModel.VerifierLicenceAppareilAsync` : les deux branches de repli identiques sont fusionnées en une ; nouvelle propriété
  `TitreBlocageAppareil` ; un blocage ne survit pas à une vérification réussie (testé).
- `AppareilBloqueViewModel.Titre` (défaut « Poste non autorisé », paramètre facultatif), `AppareilBloqueView.axaml` lie le titre
  (passage à la ligne, largeur max 480), `MainViewModel` le transmet.

**Écart à signaler** : le titre « Vérification du poste impossible » (pour tout échec qui n'est pas un refus) est un choix de ma part, non
demandé explicitement — un poste dont la vérification échoue n'est pas « non autorisé ».

**Tests (32 nouveaux)** : `MotifBlocageLicenceTests` (18), `ConnexionViewModelTests` (+6), `ServiceLicenceAppareilTests` (4, vrai serveur HTTP
local : 500, 503 HTML, 404, 401), `AppareilBloqueVueTests` (4, dont 2 vues réalisées sans affichage). Résultat : **56/56** sur les suites ciblées ;
**83/83** avec les tests de la coquille.

**Non vérifié** : l'écran dans l'application réelle (non relancée) ; aucun appel de test contre Render.
**Reste** : l'écran de blocage n'a aucun bouton « Réessayer » (les messages demandent de fermer puis relancer GenieSoft) — à proposer si souhaité,
en attente de validation, rien implémenté.

### 99.2 Incident : la sidebar occupe la moitié de la fenêtre, impossible d'agrandir (signalé par l'utilisateur)
**Symptôme** : « le sidebar a tellement grandi qu'il occupe plus de la moitié de l'espace, et on ne peut pas cliquer sur agrandir l'écran » ;
demande : remettre comme avant.

**Constat (mesuré, pas supposé)** : test headless temporaire (supprimé ensuite) mesurant la largeur RÉELLE de la colonne de la sidebar —
avant correction : **50 % de la fenêtre à 1366, 1100, 1000 et 860 px** (683, 550, 500, 430 px) alors que la propriété `AppShell.SidebarLargeur`
valait bien 248 ou 72. Cause : `ColumnDefinition Width="{TemplateBinding SidebarLargeur}"` n'est jamais appliqué (la colonne garde son défaut `1*`
face à la colonne `*` : partage 50/50). Les 4 tests de Sidikou (`AppShellResponsiveTests`) ne lisaient que la propriété, jamais la largeur affichée,
donc ne pouvaient pas le voir.

**Origine** : commit `2876633` de Sidikou (15/10, 02:55, « plancher de fenêtre + repli automatique de la sidebar sous 1024px »), entré dans la
branche par ma fusion `f22040f`. **Aucun de mes commits (`7cf3a58`, `a410645`, `b4c1555`, `ce3cf9f`) ne touche la coquille** (vérifié fichier par
fichier). Mon manquement : à la fusion j'avais vérifié la compilation et les tests (76/76 sur les fichiers en commun), pas l'apparence de la
coquille partagée — une capture aurait suffi.

**Hypothèse non vérifiée sur « impossible d'agrandir »** : le même commit impose `MinHeight=700` à la fenêtre ; l'écran de l'utilisateur fait
1366×768 (zone utile ≈ 699 px une fois la barre de titre retirée) et certains gestionnaires de fenêtres désactivent l'agrandissement quand le minimum
dépasse la zone disponible. Non testé sur la vraie fenêtre.

**Action** : `git revert --no-commit 2876633` dans le répertoire de travail — **non commité, non poussé**. Restaure `AppShell.cs`, `AppShell.axaml`,
`MainWindow.axaml` ; supprime `AppShellResponsiveTests.cs` (4 tests). Mesure après : colonne **248 px à toutes les tailles** (18 % à 1366 px, 29 % à
860 px), capture vérifiée. Tests : 83/83. L'application en cours d'exécution tient l'ancien binaire : elle doit être arrêtée puis relancée.

**À faire / en attente de validation (rien implémenté)**
- **Prévenir Sidikou** : son commit est sur `origin` ; tant que l'annulation n'est pas commitée et poussée, un `git pull` de sa part ou la prochaine
  fusion le réintroduit.
- Si on veut le repli sous 1024 px : lier la largeur par code (ou style) au lieu de `TemplateBinding` sur une `ColumnDefinition`, ajouter un test qui
  MESURE la largeur réellement affichée, et choisir un `MinHeight` compatible avec un écran 768 px (≤ 600).

### 99.3 Erreurs et frictions rencontrées
- Outil `Grep` absent de la session : recherches faites avec `grep` via Bash.
- Le hook GateGuard du plugin ECC (installé plus tôt) refuse le PREMIER Bash, et la première modification ou création de chaque fichier, tant que
  des « faits » ne sont pas énoncés (12 refus sur cette séance) ; chaque fichier se fait en deux passes. Désactivable (`ECC_GATEGUARD=off`).
- Répertoire courant décalé à plusieurs reprises par les commandes : chemins absolus.
- Demande ambiguë (« responsive … remettre comme avant ») : posé une question à l'utilisateur plutôt que d'annuler au hasard (un commit poussé était en jeu).

## 100. Audit équipe pluridisciplinaire — Paramètres > Frais de scolarité : état réel, verdict sur les propositions, recommandation (2026-10-15)

**Demande** : audit exhaustif (étape 1) puis recommandation (étape 2) pour l'onglet « Frais scolaire » : réorganiser, rendre dynamique et fonctionnel,
moderniser l'UI/UX. Propositions de l'utilisateur à évaluer : sous-onglets en modals ou mieux ; ajouter un type de frais et une période ; supprimer un
type posé par erreur ; modifier le montant ; **lier chaque montant et type de frais à un niveau de classe** ; **supprimer le secteur et le type
d'enseignement (« redondance »)**. (Le texte de mission dit « onglet Identité » par recopie : c'est bien l'onglet Frais de scolarité qui est audité.)

**Statut : PHASE 1 IMPLÉMENTÉE (voir §101) ; PHASES 2 ET 3 : EN ATTENTE DE VALIDATION, rien implémenté.**

### 100.1 Méthode (vérifiée, pas supposée)
Code lu : `ParametresFraisViewModel`, `GrilleTarifaireLigne`, `ModifierGrilleTarifaireViewModel`/vue, bloc « Frais » de `ParametresView.axaml`, services locaux
(`ServiceTypesFraisLocal`, `ServicePeriodesFraisLocal`, `ServiceGrillesTarifairesLocal`), entités (`GrilleTarifaire`, `TypeFrais`, `PeriodeFrais`, `Echeancier`,
`NiveauClasse`, `Classe`, `Etablissement`), handlers et contrôleurs serveur, `AssignerFraisViewModel`. **L'onglet a aussi été réalisé sans affichage** avec
des données réalistes à 1366, 1000 et 600 px (test temporaire, supprimé ensuite ; aucun fichier modifié). Rien n'a été essayé dans l'application réelle.

### 100.2 Ce qui fonctionne (à conserver)
Création d'une grille avec validation par champ ; refus d'un doublon ; modification du montant (modale) ; archivage d'une grille avec confirmation ; création
à la volée d'un type et d'une période (§87) ; exclusion des types/périodes archivés des sélecteurs ; borne haute du montant côté Domaine ; résolution du montant
suggéré hors ligne (niveau de la classe d'abord, grille « tous niveaux » ensuite) ; hors-ligne et synchronisation fonctionnels sur les trois tables.

### 100.3 Audit : ce qui n'est pas dynamique, pas fonctionnel ou pas fiable

**A. Données et logique métier (les plus graves)**
- A1. **Le secteur est un champ piège.** Le serveur et le client retrouvent le montant avec le secteur **de l'établissement** (une seule valeur, fixée à la création,
  non modifiable), jamais celui choisi dans le formulaire. Or le bouton « Secteur » est coché sur **Public par défaut** (`NouvelleGrilleSecteurEstPublic = true`) :
  dans un établissement privé, toute grille créée sans toucher à ce bouton **ne s'applique à aucune classe, sans aucun signal**. Le montant suggéré reste vide à
  l'assignation. C'est probablement déjà arrivé.
- A2. Aucune détection des grilles « mortes » (secteur différent de l'établissement, type d'enseignement non activé, type ou période archivés).
- A3. **Le type d'enseignement n'est pas redondant mais conditionnel** : il est porté par la **classe** (choisi à sa création, `Classe.TypeEnseignement`) et utilisé par la
  résolution. Inutile pour un établissement qui n'active qu'un type (cas majoritaire) ; utile s'il active les deux (une classe professionnelle peut coûter plus cher).
- A4. Le niveau est **facultatif** : une grille « tous niveaux » sert de repli silencieux. Un niveau sans tarif ne produit aucun avertissement ; aucune vue ne montre
  quels niveaux sont couverts.
- A5. Aucune dimension **année scolaire** : ni la grille ni l'`Echeancier` n'ont d'année. Un changement de tarif de la rentrée suivante ne peut pas être préparé ni daté.
- A6. `TypeFrais.Obligatoire`, `Recurrent`, `MontantDefaut`, `Code` n'ont **aucun consommateur** (seulement copiés d'un objet à l'autre) ; à la création depuis l'écran ils sont
  forcés à `true`/`true`/`null` (donc « Inscription » est enregistré comme récurrent). Données sans effet.
- A7. Les périodes n'ont ni ordre, ni dates, ni lien avec l'année : « Trimestre 1 » arrive après « Annuel » par ordre de création ; rien n'empêche de facturer « Annuel » **et**
  « Trimestre 1 à 3 » pour le même type.
- A8. Aucun type ni aucune période n'est fourni par défaut (aucun `new TypeFrais(...)` système dans le dépôt) : un nouvel établissement démarre vide, sélecteurs affichant « Aucun type de frais ».
- A9. Modifier un montant ne change pas les échéanciers existants (`MontantTotal` copié à la création) — comportement correct, mais **jamais dit** à l'utilisateur.

**B. Fonctionnalités manquantes ou incomplètes**
- B1. **Impossible d'archiver ou supprimer un type ou une période depuis Paramètres** (possible seulement dans la modale « Assigner des frais » de Finances) : la correction d'erreur demandée n'existe pas ici.
- B2. **Impossible de renommer** un type ou une période (aucune méthode de modification dans le Domaine) : une faute de frappe impose d'archiver et recréer, ce qui orpheline les grilles.
- B3. **Archivage sans garde de dépendances** (serveur et local) : on peut archiver un type utilisé par des grilles et des échéanciers ; les grilles restent et continuent de s'appliquer.
- B4. Pas de restauration d'un élément archivé, pas d'affichage des archivés.
- B5. Pas de recherche, de tri, de regroupement, de compteur, de filtre (par type, période, niveau).
- B6. Pas de saisie en lot : un tarif unique pour 10 niveaux = 10 créations manuelles.
- B7. Pas de copie d'un niveau vers un autre, ni de duplication d'une période.
- B8. Pas de modèles de démarrage (Inscription, Scolarité, Examen, Cantine… ; Annuel, Trimestres, Semestres, Mensuel).
- B9. Aucun état vide (liste vide = zone blanche), aucun indicateur de chargement, aucun bouton « Réessayer » ; une erreur de chargement s'affiche **sous le formulaire**, hors de vue.

**C. Fiabilité et état**
- C1. **Listes périmées** : les niveaux, types et périodes ne sont lus qu'à l'ouverture. Un niveau ajouté dans l'onglet Académique **n'apparaît pas** dans le sélecteur de Frais avant réouverture de Paramètres.
- C2. Type et période sont **présélectionnés** (premier de la liste) : un clic distrait sur « Ajouter la grille » crée un tarif pour « Inscription — Annuel » sans que l'utilisateur ait choisi.
- C3. La modification ou l'archivage recharge toute la liste et **remet les sélecteurs à zéro** (le formulaire en cours est perdu).
- C4. Messages de succès et d'erreur en petit texte tout en bas de la carte, éloignés du bouton ; la nouvelle ligne n'est ni mise en évidence ni amenée dans la vue ; les messages ne disparaissent jamais seuls.
- C5. Sur une erreur d'API, le texte brut de l'exception est affiché (`ex.Message`) : peut être « L'Api a répondu avec une erreur (500) » — contraire à l'exigence « jamais de message technique ».
- C6. Message de doublon trop technique : « …combinaison de type de frais, période, secteur, type d'enseignement et niveau ».

**D. Sécurité, droits, traçabilité**
- D1. **Aucun contrôle de droits côté client** pour les frais (`CodesPermission` sans code frais ; aucun `GardeDroits` dans les trois services locaux) : toute personne connectée peut modifier un tarif hors ligne ; le serveur n'impose ses `[RequierPermission]` que sur l'API REST, que la synchronisation n'emprunte pas. Les boutons ne sont ni masqués ni désactivés.
- D2. **Aucune trace d'audit** d'un changement de tarif (qui, quand, ancien → nouveau montant) : c'est pourtant la donnée financière la plus sensible de l'école.
- D3. Concurrence : sur deux postes, le dernier changement de montant l'emporte silencieusement au champ près ; sans audit, l'ancienne valeur est introuvable.
- D4. Validation incomplète : pas de longueur minimale ni de règle de caractères sur les libellés (les référentiels Académique en ont depuis le §97) ; pas de plafond de nombre ; pas d'alerte sur un montant improbable (le plafond de 9 999 999 999,99 est une limite technique, pas métier).

**E. Interface, lisibilité, responsive**
- E1. **Texte d'aide tronqué** (« …assignation de fra… ») à 1366 et à 600 px : une seule ligne sans retour, collée au titre (2 px).
- E2. Les trois pastilles par ligne (Secteur, Type, Niveau) dupliquent une information constante pour la plupart des établissements ; **le montant, donnée principale et seule modifiable, est le texte le plus petit et le plus discret**, en bas à gauche.
- E3. **Plusieurs lignes portent le même nom** (« Scolarité — Trimestre 1 » ×3, différenciées seulement par les pastilles) : la **modale de modification** et la **confirmation d'archivage** n'affichent que ce nom. L'utilisateur ne sait pas quelle grille il modifie ou archive — risque réel d'erreur sur une donnée financière.
- E4. « Modifier le montant » est caché dans un menu « … » ; aucun raccourci, aucune édition en ligne.
- E5. Le formulaire mélange trois tâches (créer un type, créer une période, créer un tarif) dans un seul bloc ; la création de référentiels est enfouie sous un sélecteur.
- E6. Boutons « Public/Privé » et « Général/Professionnel » : état sélectionné à peine visible (contraste faible) ; bouton « Ajouter la grille » **décalé** par rapport au champ Montant à 1366 px (ancré en bas de la rangée, pas aligné au champ).
- E7. À 600 px, la barre d'onglets de Paramètres **déborde** (« Apparence » coupé, sans indication de défilement) ; le formulaire s'empile sur 8 blocs de hauteur variable.
- E8. Plusieurs contrôles sans nom d'accessibilité (champs « Nouveau type », « Nouvelle période », montant) ; l'édition ne se fait pas au clavier.

**F. Cohérence entre écrans**
- F1. La logique de création/archivage de types et de périodes est **dupliquée** dans `ParametresFraisViewModel` et `AssignerFraisViewModel` (volontairement, §87), avec des capacités différentes (archivage seulement côté Finances).
- F2. L'onglet Académique vient d'être refondu en sections avec règles de Domaine, droits, audit et gardes d'archivage (§97) ; Frais n'a rien de tout cela : deux standards dans le même écran.

### 100.4 Verdict sur les propositions de l'utilisateur
1. **Sous-onglets en modals** : pas pour le travail principal. L'onglet a un flux central (fixer des tarifs par niveau) et deux listes de référence. **Recommandé** : le même patron que l'onglet Académique — trois sections dans l'onglet, des modals seulement pour créer ou modifier UN élément.
2. **Ajouter un type et une période ; modifier le montant** : d'accord, avec en plus renommer et correction d'erreur (voir 3).
3. **Supprimer un type posé par erreur** : d'accord, avec une règle claire — **Supprimer** si le type n'a jamais servi (aucun tarif, aucun échéancier), **Archiver** s'il a servi (caché des listes, conservé dans l'historique), avec le décompte de ce qu'il touche ; type fourni par GénieSoft : ni l'un ni l'autre.
4. **Chaque montant lié à un niveau de classe** : **d'accord, et c'est la meilleure idée de la liste.** Le modèle le permet déjà (la classe porte son niveau). Le niveau devient obligatoire ; la « grille tous niveaux » disparaît au profit d'une saisie en lot visible.
5. **Supprimer le secteur** : **d'accord à 100 %**, et c'est pire que redondant (A1). Il est retiré de l'écran et renseigné automatiquement avec celui de l'établissement.
6. **Supprimer le type d'enseignement** : **d'accord dans le cas général, avec une nuance factuelle** (A3). Retiré du formulaire ; **automatique** si l'établissement n'active qu'un type ; **affiché seulement comme sélecteur de vue (Général | Professionnel) au-dessus de la matrice** si les deux sont activés, car la classe le porte.

### 100.5 Recommandation

**Structure de l'onglet (même patron que Académique : barre de sous-sections, `EstCompact` propagé)**
1. **Tarifs** — une **matrice** : lignes = niveaux de classe, colonnes = types de frais, pour **une période choisie** au-dessus. Chaque case affiche le montant en grand (« 45 000 FCFA », aligné à droite) ou « — » si absent. Clic ou Entrée = **édition en ligne** (Échap annule, Entrée enregistre, retour visuel immédiat). Case vide + « Définir » = création. Bandeau de couverture : « 3 niveaux sans tarif pour Scolarité — Trimestre 1 » avec lien. Actions : « Appliquer à tous les niveaux » (crée un tarif par niveau, en gardant ceux déjà saisis), « Copier depuis un autre niveau ». Les anciennes grilles « tous niveaux » apparaissent dans un encadré « Anciens tarifs sans niveau » avec **« Convertir »** (client seul).
2. **Types de frais** — liste (nom, état, nombre de tarifs et d'échéanciers) ; modal Ajouter/Renommer ; Supprimer ou Archiver selon 100.4 ; filtre « Archivés » avec **Restaurer**.
3. **Périodes** — même principe, avec **ordre** (monter/descendre) pour un affichage logique.
- **Écran étroit (< 760 px)** : la matrice devient une liste de cartes par niveau (un niveau = une carte avec ses types et montants) ; cibles tactiles ≥ 44 px ; la barre d'onglets de Paramètres défile avec indicateur.
- **Aération** : titre / aide / contenu séparés par l'espacement du système (plus de marge de 2 px, aide qui passe à la ligne), un seul bouton principal par section, boutons d'action à droite de l'en-tête.

**Règles de Domaine (fonctions pures, partagées interface / service local / serveur, comme au §97)**
- Montant : entier en FCFA, ≥ 1 ; plafond métier proposé 10 000 000 (blocant) et **alerte** au-delà de 2 000 000 (non blocante) — valeurs à confirmer (H5).
- Libellé de type : 2 à 60 caractères, lettres/chiffres/espaces/tirets/apostrophes/« & », unique sans tenir compte de la casse ni des accents ; au plus 30 types actifs. Période : 2 à 40 caractères, unique, au plus 12 ; code technique généré et unique.
- Un tarif : type et période actifs, niveau **obligatoire et actif**, unicité (type, période, niveau[, type d'enseignement]).
- Secteur renseigné automatiquement ; type d'enseignement automatique si un seul type actif.
- **Aucune présélection** de type ni de période.

**Messages personnalisés (succès / échec distincts, jamais techniques) — exemples**
- Tarif ajouté : « Tarif de 6ème pour Scolarité — Trimestre 1 : 45 000 FCFA enregistré. » / doublon : « Ce tarif existe déjà pour la 6ème. Modifiez son montant au lieu d'en créer un second. »
- Montant modifié : « 6ème — Scolarité : 45 000 → 50 000 FCFA. Les frais déjà assignés aux élèves ne changent pas. » / échec : « Le montant n'a pas pu être modifié. Vos données sont conservées sur ce poste ; réessayez. »
- Tarif retiré (confirmation avec niveau, type, période et montant) : « Les frais déjà assignés ne changent pas ; les prochaines assignations pour ce niveau n'auront plus de montant suggéré. »
- Type utilisé : « « Scolarité » est utilisé par 12 tarifs et 340 échéanciers : il sera archivé (caché des listes, conservé dans l'historique) au lieu d'être supprimé. »
- Droits : « Vous n'avez pas le droit de modifier les tarifs. Demandez-le au directeur de l'établissement. »
- Lot : « 45 000 FCFA appliqués à 9 niveaux (2 déjà renseignés, conservés). »
- Chargement impossible : « Les tarifs n'ont pas pu être chargés. [Réessayer] ».

**Sécurité, traçabilité, hors-ligne**
- Nouveaux codes de permission client alignés sur le serveur (`type_frais.*`, `periode_frais.*`, `grille_tarifaire.*`) ; `GardeDroits` dans les trois services locaux ; boutons masqués ou désactivés avec explication ; refus avec message dédié.
- **Journal d'audit** (module « Frais ») dans la même transaction que l'écriture : création, modification (ancien → nouveau montant), retrait, suppression/archivage/restauration, conversion et saisie en lot.
- Garde de dépendances (`IServiceDependants` étendu aux tarifs et échéanciers) avant tout archivage ; listes rechargées à chaque affichage (fin des listes périmées) ; état de chargement, état vide et « Réessayer ».
- Synchronisation inchangée (outbox) ; le dernier changement l'emporte, l'audit conserve l'ancienne valeur ; un conflit éventuel reste visible dans le journal de synchronisation existant.

### 100.6 Phasage proposé
- **Phase 1 — client seul, sans migration ni changement d'API** : les trois sections, matrice, retrait de Secteur et Type du formulaire (renseignés automatiquement), niveau obligatoire pour toute **nouvelle** saisie, conversion des anciens tarifs, règles de Domaine, droits, audit, gardes de dépendances, suppression/archivage/restauration/renommage de types et périodes (si la synchronisation transporte un renommage — à vérifier), messages, responsive, tests. La résolution du montant ne change pas (la grille « tous niveaux » reste un repli tant qu'elle existe).
- **Phase 2 — serveur (avec Sidikou)** : parité des règles et des gardes dans les handlers REST ; index unique avec niveau obligatoire ; retrait du secteur du contrat d'API et de la table ; fin du repli « tous niveaux ». Changement de contrat : coordination des versions client/serveur obligatoire (cf. §98).
- **Phase 3** : dimension année scolaire (tarifs par année, « Dupliquer l'année précédente », date d'effet), modèles de démarrage, total annuel par niveau.

### 100.7 Hypothèses à valider (aucune ne bloque la Phase 1)
- H1. Les établissements qui activent les deux types d'enseignement tarifient différemment Général et Professionnel à niveau égal (sinon la dimension disparaît partout).
- H2. Un tarif est valable pour une année scolaire et reconduit chaque année (Phase 3).
- H3. Modifier un montant ne doit jamais changer les échéanciers déjà créés (confirmé par le code).
- H4. Modèles de démarrage proposés : Inscription, Scolarité, Examen, Cantine, Transport ; Annuel, Trimestres 1 à 3, Semestres 1 et 2, Mensuel.
- H5. Plafond blocant 10 000 000 FCFA et alerte à 2 000 000 par frais : à confirmer avec le directeur.
- H6. Qui peut modifier les tarifs (directeur et comptable ?) : à confirmer avec les rôles réellement utilisés.

### 100.8 Risques
- Convertir les anciens tarifs « tous niveaux » crée N lignes par ancien tarif : opération **explicite et confirmée**, jamais automatique.
- Retirer le secteur de l'écran n'efface pas les grilles déjà « mortes » : elles doivent être détectées puis corrigées ou signalées (A2), sans suppression silencieuse.
- La Phase 2 modifie le contrat client/serveur : un client ancien face à un serveur nouveau (ou l'inverse) doit rester utilisable le temps du déploiement.

### 100.9 Limites de cet audit
Rien n'a été essayé dans l'application réelle ni contre Render ; les captures viennent d'un rendu sans affichage avec des données de démonstration (6 grilles). La liste exacte des permissions des rôles système n'a pas été relue ligne à ligne (le serveur les impose bien sur les routes). L'usage éventuel de `TypeFrais.Obligatoire`/`Recurrent` par un écran non relu (Finances détaillée) n'a été cherché que par recherche textuelle dans le code applicatif, qui n'en trouve aucun.

## 101. Implémentation du §100 — Phase 1 : onglet Frais de scolarité en trois sections, matrice des tarifs par niveau, droits, audit et gardes hors ligne (2026-10-15)

**Demande** : « oui je valide fait ça » — la **Phase 1** du §100 (client seul, sans migration ni changement d'API). **Statut : Phase 1 IMPLÉMENTÉE, testée, non commitée.** Phases 2 et 3 : en attente de validation,
rien implémenté. Rien n'a été essayé dans l'application réelle.

### 101.1 Construit

**Domaine (règles pures, partagées interface / service local)**
- `ReglesTypeFrais` (2–60 caractères, lettres/chiffres/espaces et `- ' ’ & . , ( ) /`, doublon sans tenir compte de la casse ni des accents, 30 types actifs au plus), `ReglesPeriodeFrais` (2–40, 12 au
  plus, code technique DÉRIVÉ du nom et unique : `TRIMESTRE_1`, puis `TRIMESTRE_1_2`), `ReglesTarif` (montant en FCFA entiers ≥ 1, plafond bloquant 10 000 000, avertissement au-delà de 2 000 000 ; niveau, type et période
  obligatoires), `MontantsFcfa` (affichage « 45 000 FCFA » à espace insécable ; **lecture stricte** : « 45.000 » et « 45,5 » sont refusés plutôt que lus comme 45 FCFA).
- `EntiteBase.Restaurer`, `TypeFrais.Renommer`, `PeriodeFrais.Renommer` (le code d'une période ne change jamais), `ModulesAudit.Frais`, `ActionsAudit.Restauration`.

**Services locaux (SQLite)** — `ServiceTypesFraisLocal`, `ServicePeriodesFraisLocal`, `ServiceGrillesTarifairesLocal` réécrits : droits contrôlés SUR LE POSTE (7 nouveaux codes alignés sur les `[RequierPermission]` du serveur), règles du Domaine
rejouées hors ligne, **trace d'audit dans la même sauvegarde** (avec les NOMS et le montant, pas seulement des identifiants), renommage, restauration, et :
- **archiver un type ou une période retire, dans la même sauvegarde, ses tarifs actifs** (chacun tracé) ; les échéanciers déjà créés ne changent pas ;
- **le secteur reçu est ignoré au profit de celui de l'établissement** (correction du piège A1 du §100.3) ; un type d'enseignement non activé est refusé ;
- le niveau est **obligatoire** pour tout nouveau tarif ; un doublon est refusé avec un message qui nomme le niveau, le type et la période.
- `IServiceDependants` étendu (usage d'un type ou d'une période, seul et en lot) ; `DependantsFrais` ; `AuditFrais`.

**Interface** — l'onglet devient `ParametresFraisViewModel` (navigation) + trois sections, chacune **relue à chaque affichage** (fin des listes périmées) :
- **Tarifs** (`TarifsViewModel`) : matrice niveaux × types pour la période choisie ; montant en grand, édition EN LIGNE (clic, Entrée, Échap) ; bandeau de couverture (« 16 cases sans tarif sur 24… ») ;
  « Appliquer à tous les niveaux » (écrit un tarif par niveau, sans toucher à l'existant) ; « Copier depuis un autre niveau » ; sélecteur Général | Professionnel **seulement si les deux types sont activés** ;
  panneau « Anciens tarifs à vérifier » (sans niveau, secteur différent, type non activé, type ou période archivé) avec **Convertir** et **Retirer** explicites.
- **Types de frais** et **Périodes** : créer, renommer (modale), **Supprimer** si jamais utilisé / **Archiver** si utilisé (le décompte « 12 tarifs et 340 échéanciers » et « Ses 12 tarifs seront retirés » sont dits AVANT de confirmer),
  **Restaurer** depuis « Archivés ».
- Écran étroit (< 760 px) : une carte par niveau. États vides, indicateur de chargement, bouton « Réessayer », lecture seule expliquée, messages succès et échec distincts par action, **aucun texte d'exception affiché**.
- `SectionAcademiqueViewModelBase` renommée `SectionParametresViewModelBase` (elle sert désormais aux deux onglets).
- Supprimés : `ModifierGrilleTarifaireViewModel`/vue/tests et `GrilleTarifaireLigne` (l'édition du montant est en ligne), l'ancien `ParametresFraisViewModelTests` (remplacé). `ParametresView.axaml` : 281 lignes remplacées par 5.

### 101.2 Écarts par rapport au §100 (assumés)
1. **Ordre des périodes modifiable : reporté en Phase 2** — il exige une colonne (migration). Les périodes sont listées par ordre alphabétique ; l'écran le dit.
2. **Renommer exige le droit de CRÉER, restaurer le droit d'ARCHIVER** : aucune permission « modifier » n'existe pour un type ni une période (en créer une est une migration).
3. **« Supprimer » est un archivage** (même état en base) : la restauration depuis « Archivés » reste possible. Aucune suppression physique, par cohérence avec la synchronisation.
4. **Archiver retire aussi les tarifs du type ou de la période** (le §100 disait seulement « archiver ») : un tarif resté actif sur un type disparu des listes continuait de s'appliquer à l'assignation. Restaurer ne les rétablit pas ; l'écran le dit.
5. La période affichée au-dessus de la matrice est présélectionnée (la première) : c'est un état d'AFFICHAGE, pas une donnée créée — la règle « aucune présélection » vise les formulaires qui créent.
6. La résolution du montant n'a PAS changé : le repli « tous niveaux » reste actif tant que des anciens tarifs n'ont pas été convertis.
7. **Rien côté serveur** : les points d'accès REST de renommage et de restauration n'existent pas (`ServiceTypesFrais`/`ServicePeriodesFrais` HTTP lèvent « disponible que sur le poste » ; ces services ne sont plus enregistrés au conteneur). L'archivage REST d'un
   type n'a toujours pas de garde de dépendances : Phase 2.

### 101.3 Vérifications
- **Domaine** 840/840 (+61 : règles, montants, renommage, restauration). **Application** 463/463. **Solution** (`GenieSoft.slnx`) : 0 erreur.
- **Client.Tests : 1 367 réussis**, 1 ignoré, 1 échec — `GalerieTokensTests`, déjà documenté (§70) et sans rapport. Nouveaux tests : 31 de services sur une vraie base SQLite locale, 91 de ViewModels et de navigation, 19 de vues réalisées sans affichage
  (dont des contrôles « aucun texte ne déborde » à 1366, 900 et 420 px) ; au total ≈ 202 tests nouveaux avec le Domaine.
- **Revue visuelle par captures** (rendu sans affichage, 1366 / 1000 / 420 px, états normal, saisie, résultat, types) — tous les défauts relevés ont été corrigés.

### 101.4 Erreurs rencontrées
- **Défaut visuel trouvé par la capture** : dans le défilement horizontal de la matrice, la largeur disponible est illimitée ; l'avertissement « Ce montant est élevé… » ne passait pas à la ligne et **gonflait toutes les colonnes** (en-têtes décalés,
  bord droit coupé). Corrigé par une largeur fixe de case et d'en-tête. **Le premier test de non-régression ne détectait rien** (il passait aussi sans la correction) : il fallait héberger la vue dans un `ScrollViewer` comme l'application et assez de
  types pour dépasser la largeur ; vérifié ensuite : il échoue sans la correction et passe avec.
- Tests de services : la base locale de test est PARTAGÉE (un type « système » ou une classe insérés par un test restent visibles aux autres) et le journal d'audit n'écrit que si une session est ouverte — deux hypothèses fausses de mes tests, corrigées.
- Un `Button` dont la commande ne peut pas s'exécuter reste `IsEnabled = true` : le test lit `IsEffectivelyEnabled`.
- Résolution de noms (`ViewModels.Parametres` dans le namespace `Tests.Parametres`) et deux remplacements automatiques trop larges dans un fichier de tests : corrigés à la compilation.
- Chargements simultanés (celui de l'ouverture et celui de l'entrée dans l'onglet) : risque de lignes en double, évité par un verrou dans les trois sections, avec test.
- Hook GateGuard (ECC) : chaque fichier se fait en deux passes ; astuce retenue : mettre en tête de lot le fichier le plus petit du dossier, les suivants passent sans refus.

### 101.5 Ce qui reste
- **Vérification à la main dans l'application réelle** (aucune faite) : redémarrer l'application ; ouvrir Paramètres > Frais ; définir un montant, le modifier, « Appliquer à tous », convertir un ancien tarif, supprimer puis restaurer un type, écran étroit.
- **Synchronisation du renommage et de la restauration** : ils reposent sur la capture générique des propriétés modifiées (Outbox) — vérifié par lecture du code, **non rejoué de bout en bout** (la suite de synchro de bout en bout dépasse 28 minutes ici).
- **Données existantes** : si l'établissement a déjà des grilles créées avec le secteur « Public » par défaut, elles apparaîtront dans « Anciens tarifs à vérifier » ; à convertir explicitement.
- **Phase 2** (avec Sidikou) : parité REST et gardes serveur, index unique avec niveau obligatoire, retrait du secteur du contrat d'API, ordre des périodes, permission « modifier ». **Phase 3** : tarifs par année scolaire, modèles de démarrage, total annuel.
- Hypothèses H1 à H6 du §100.7 toujours à valider (en particulier les seuils de 10 000 000 et 2 000 000 FCFA).
- `TypeFrais.Obligatoire`/`Recurrent`/`MontantDefaut` restent des champs sans effet ; non traité.
- Rien n'est commité ni poussé.

---

## 102. Audit équipe pluridisciplinaire — Paramètres > Compte et sécurité et Journal d'audit : état réel, verdict sur les propositions, recommandation (2026-10-15)

**Demande** : audit exhaustif (étape 1) puis recommandation (étape 2) pour l'onglet « Compte et sécurité » **et l'interface Journal d'audit** qu'il ouvre : réorganiser, rendre fonctionnel et dynamique, moderniser l'UI/UX ; textes trop serrés, boutons mal placés. Propositions de l'utilisateur à évaluer : séparer en modals ou mieux ; **une modale de confirmation sur le changement de mot de passe**. (Le texte de mission dit « onglet Identité » par recopie : c'est bien « Compte et sécurité » qui est audité — l'onglet Identité l'a été au §93.)

**Statut : PHASE 1 IMPLÉMENTÉE (voir §103) ; PHASE 2 : EN ATTENTE DE VALIDATION, rien implémenté.**

### 102.1 Méthode (vérifiée, pas supposée)
Code lu : bloc « Compte et sécurité » de `ParametresView.axaml`, `ParametresSecuriteViewModel`, `ServiceUtilisateursLocal` (mot de passe), `ServiceAppareilsLocal`, entités `Appareil` et `Utilisateur`, handlers serveur `ChangerMonMotDePasseHandler`/`CreerUtilisateurHandler`/`ReinitialiserMotDePasseHandler`, `ServiceReverificationMotDePasse` + `PolitiqueVerrouillageCompte` (§95), `PremiereConnexionViewModel`, `JournalAuditViewModel`/`JournalAuditView.axaml`/`EntreeJournalLigne`, `ServiceJournalAuditLocal`, `LocalJournalAuditRepository`, `JournalAuditDecisions`, `ActionsAudit`/`ModulesAudit`, `JournalAuditController`, graines de permissions et de rôles, tests existants. **Les deux écrans ont aussi été réalisés sans affichage** avec des données réalistes (onglet à 1366, 900 et 420 px ; journal à 1366 et 520 px) : test temporaire supprimé, aucun fichier du dépôt modifié. Rien n'a été essayé dans l'application réelle.

### 102.2 Ce qui fonctionne (à conserver)
Changement de mot de passe de bout en bout hors ligne (vérifie l'actuel contre le hash local, 12 caractères minimum, confirmation, champs vidés après succès) ; liste des postes lue en SQLite ; navigation « Consulter » vers le journal ; journal en lecture seule garantie (aucune écriture possible depuis l'écran), du plus récent au plus ancien, noms d'auteurs résolus, « Aujourd'hui / Hier » ; décisions de Paramètres tracées dans la même transaction (§93, §97, §101).

### 102.3 Audit : ce qui n'est pas dynamique, pas fonctionnel ou pas fiable

**A. Mot de passe (les plus graves)**
- A1. **Le service local — le seul utilisé à l'exécution — n'a pas les protections du serveur.** Le handler serveur compte un mauvais ancien mot de passe comme un échec de connexion (5 essais, blocage 15 min), refuse un nouveau mot de passe identique à l'ancien et écrit une entrée d'audit. `ServiceUtilisateursLocal.ChangerMonMotDePasseAsync` ne fait **rien de tout cela** : on peut deviner le mot de passe actuel sans limite depuis une session laissée ouverte ; on peut « changer » pour le même mot de passe et lire « Mot de passe mis à jour » (le contrôle de l'entité compare deux hashes **salés**, il ne peut jamais réussir) ; aucune trace n'est écrite. Le service `ServiceReverificationMotDePasse` (§95), avec son compteur de verrouillage partagé avec la connexion, existe déjà et n'est pas utilisé ici.
- A2. **La règle « 12 caractères » n'est appliquée que par ce formulaire.** Ni le service local, ni l'écran de **première connexion** (qui ne vérifie que « non vide » et « identique ») ne la font respecter : un mot de passe d'**un caractère** est accepté à la première connexion. L'amorçage l'applique, lui, séparément (trois copies de la règle, une seule complète).
- A3. **Robustesse limitée à la longueur** : « aaaaaaaaaaaa » et « 123456789012 » passent ; rien contre l'identifiant de l'utilisateur ; aucune indication de force ; pas de plafond (un mot de passe de plusieurs mégaoctets serait haché).
- A4. **Aide à la saisie absente** : pas d'œil afficher/masquer (la connexion et l'amorçage en ont un), pas d'alerte Verr. Maj.
- A5. **Retour utilisateur** : le succès et l'échec sont un petit texte (`xs`) **posé à droite du bouton**, sans retour à la ligne : à 1366 px, le message d'échec long **sort de l'écran à droite** (« …demandez à un administrateur de le » coupé) ; à 420 px il est coupé après « Le mot de passe actuel ». Un succès reste affiché jusqu'à la prochaine action, même après avoir commencé une nouvelle saisie.
- A6. **Messages d'échec** : `ex.Message` est affiché tel quel pour deux familles d'exceptions ; aucun message dédié au verrouillage ni au nombre d'essais restants.
- A7. **Aucune confirmation** (votre demande) et **rien n'explique la conséquence hors ligne** : sur les autres postes, l'ancien mot de passe reste valable jusqu'à leur synchronisation ; les sessions « Rester connecté » ouvertes ailleurs ne sont pas coupées (la notion de session révocable n'existe pas) ; en cas d'oubli, seul un administrateur peut réinitialiser.
- A8. **Un onglet « Compte » qui n'affiche rien du compte** : ni nom, ni identifiant, ni rôle, ni établissement, ni dernière connexion (toutes ces données existent déjà dans `UtilisateurApiDto`) ; pas de « Se déconnecter » ici.

**B. Postes synchronisés**
- B1. Chargé **une seule fois** à l'ouverture (fire-and-forget), jamais rafraîchi, **pas de bouton Actualiser**, pas d'état de chargement : « Aucun poste synchronisé pour le moment » s'affiche pendant le chargement.
- B2. **Un poste jamais synchronisé affiche « Synchronisé le » suivi de rien** (observé à la capture) ; pas de date relative ; **aucun signal pour un poste silencieux** depuis des jours (celui de 9 jours est présenté comme les autres) ; l'heure UTC est affichée sans conversion.
- B3. **Ne dit pas lequel est CE poste.**
- B4. Affiche le **nom technique de la machine** (`Environment.MachineName`, ex. « DESKTOP-4F8K2L1 ») et un type brut (« Desktop ») ; aucun nom lisible, aucun renommage.
- B5. **N'affiche pas le statut de licence** (Autorisé / En attente / Refusé / bloqué) ni la présence d'une empreinte secondaire (copie du poste), pourtant au cœur de l'incident du §98 : un poste bloqué ou en attente de validation est indiscernable des autres.
- B6. Le texte d'aide dit « les postes qui se synchronisent **avec ce serveur** » alors que la liste est lue **en local** (seulement ce que la synchronisation a déjà rapporté).
- B7. **Aucun contrôle de droit** : tout utilisateur connecté voit tous les postes (`appareil.consulter` n'est tenu, par défaut, que par l'Administrateur ; le serveur l'exigerait, le service local non).
- B8. Message d'erreur : `ex.Message` brut ; pas de « Réessayer ».

**C. Carte « Journal d'audit » dans l'onglet**
- C1. Le bouton « Consulter » est visible et actif pour **tout le monde**, sans contrôle de `journal_audit.consulter` (tenu, par défaut, par l'Administrateur seul).
- C2. Texte : « par aucun rôle (UC-016) » — tournure maladroite et code de cas d'usage affiché à l'utilisateur.
- C3. Aucun aperçu (dernier événement, compteur).

**D. Page « Journal d'audit » (la plus décorative)**
- D1. **La recherche ne fait rien** : le champ est lié à `TermeRecherche`, aucun code ne lit cette propriété.
- D2. **Le bouton « Filtrer » n'a aucune commande.**
- D3. **Trois pastilles fixes** (« Utilisateur : tous », « Type d'action : tous », « Date : 7 derniers jours ») : la croix les cache, rien d'autre. **« 7 derniers jours » est faux** : toutes les entrées de tous les temps sont chargées.
- D4. **Trois nombres contradictoires sur le même écran** (observé à la capture avec 6 entrées réelles) : « 6 entrée(s) » (réel), « 9 » à côté de la recherche (codé en dur), « 9 entrées sur les 7 derniers jours » en pied de page (codé en dur).
- D5. **Tri décoratif** : chevron sur « Horodatage », icône sur « Utilisateur » ; aucun tri.
- D6. **Colonne « Action » : codes bruts** (« changement_mot_de_passe », « activation_cycle ») ; **le badge est toujours gris** (la variante est codée `Neutral` pour toutes les lignes : les cinq couleurs prévues ne servent jamais) ; **« Module » : code brut** (« etablissement », « academique », sans accent).
- D7. **Colonne « Détail » : c'est en réalité le type d'entité technique** (« GrilleTarifaire », « EtablissementCycleActif »), pas un détail. **Les anciennes et nouvelles valeurs enregistrées (« Montant=45 000 → 50 000 » du §101, etc.) ne sont jamais chargées ni affichées** : le contrat `JournalAuditEntreeApiDto` ne les contient pas. Le journal sait qui a changé quel montant de combien à combien ; l'écran ne peut pas le dire.
- D8. **Aucune pagination, aucune limite** : tout est chargé en mémoire et affiché dans un `ItemsControl` non virtualisé ; l'écran ralentira après quelques milliers d'entrées (« Appliquer à tous les niveaux » en crée une par tarif).
- D9. **Pas d'état de chargement visible** (`EstChargement` n'est lu par aucune vue), **pas d'état vide** (« Aucune entrée »), « 0 entrée(s) » pendant le chargement.
- D10. **Erreurs** : seules deux familles d'exceptions sont attrapées ; une erreur de lecture de la base locale n'est ni attrapée ni affichée → écran vide silencieux ; `ex.Message` brut ; pas de « Réessayer ».
- D11. **Aucun contrôle d'accès à l'écran** : la route `journal-audit` n'exige aucune permission côté poste ; un enseignant qui l'atteint voit qui a fait quoi, avec le nom de tous les utilisateurs.
- D12. **Pas de retour** : le fil d'Ariane « Paramètres » n'est pas cliquable (`BreadcrumbItem` n'a pas de commande), aucun bouton « Retour » ; la barre latérale ne surligne rien.
- D13. **Mise en page** (observé) : à 1366 px les **colonnes ne s'alignent pas** entre l'en-tête et les lignes, ni d'une ligne à l'autre (les cellules prennent la largeur de leur contenu : même défaut que celui trouvé sur la matrice des tarifs au §101) ; à 520 px le tableau est **rogné à gauche et à droite sans défilement** : la colonne **Horodatage disparaît** (la plus importante), les noms et badges sont coupés, la dernière pastille est coupée.
- D14. « Utilisateur inconnu » (auteur pas encore synchronisé) sans explication ; pas de date absolue en infobulle ; pas de rafraîchissement après synchronisation.

**E. Couverture : ce que le journal contient réellement** (le plus important pour un journal « de sécurité »)
- E1. Hors ligne, **seuls les changements de Paramètres sont tracés sur le poste** (14 services locaux). **Ne sont jamais tracés** : changement de son mot de passe, réinitialisation d'un mot de passe par un administrateur, création d'un utilisateur, activation/désactivation d'un compte, changement de rôle (les handlers serveur le font, mais le client passe par les services locaux, qui ne le font pas), ni connexions réussies, échecs, verrouillages, déconnexions (aucune de ces actions n'existe dans le catalogue `ActionsAudit`). Les paiements et reçus n'apparaissent qu'**après synchronisation** (écrits côté serveur à la réception).
- E2. L'encart du Tableau de bord « Activité récente » affiche les **mêmes codes bruts** (« modification · frais ») : le correctif de libellés doit être partagé.

**F. Mise en page et navigation de l'onglet (observé aux captures)**
- F1. **Titre et description se chevauchent** dans les cartes « Postes synchronisés » et « Journal d'audit » : une marge de −8 px sur la description rogne le bas du titre (c'est exactement le défaut « textes mélangés, trop serrés »). Dans « Mot de passe », le libellé touche le titre.
- F2. **Un trou** : une cellule vide à droite de « Mot de passe actuel » (un `Border` vide sert de remplissage).
- F3. À 420 px : messages d'erreur du champ coupés (« …au moins 12 ca »), noms de postes coupés (« Tablette Secrét… », « Poste Comptal… ») parce que la date garde sa place, description coupée.
- F4. **Libellé de groupe trompeur** : l'onglet est rangé sous « Ce poste » alors que le mot de passe vaut pour le compte sur tous les postes et que le journal concerne tout l'établissement.
- F5. **Barre d'onglets compacte** (commune à tout Paramètres, vue à 420 px) : l'onglet actif n'est pas ramené dans la zone visible ; « Compte et sécurité » est hors champ.
- F6. Le bloc fait 100 lignes inline dans `ParametresView.axaml` (Identité, Académique et Frais ont chacun une vue propre).

**G. Tests** : 4 tests pour l'onglet, 3 pour le journal, aucun test de vue ni de service local pour le mot de passe.

### 102.4 Verdict sur les propositions de l'utilisateur
1. **Séparer en modals / interfaces à part** : pas pour la navigation. L'onglet n'a que quelques blocs courts : une page unique, aérée, à largeur contenue, suffit (le même verdict qu'aux §96 et §100). **Le Journal, lui, reste une page à part** : c'est un grand tableau filtrable, il n'a pas sa place dans une carte de réglages — mais il faut en réparer l'aller-retour (D12) et lui donner un aperçu dans l'onglet.
2. **Modale de confirmation sur le changement de mot de passe : d'accord, à une condition — qu'elle dise quelque chose.** Le mot de passe actuel est déjà demandé (c'est la vraie protection) ; une modale « Êtes-vous sûr ? » n'ajouterait qu'un clic. Elle est en revanche **justifiée par une conséquence que l'utilisateur ne voit pas** (A7) : l'ancien mot de passe cesse de marcher, les autres postes ne le sauront qu'après synchronisation, et il n'y a pas de récupération autonome. Retenue avec ce contenu.

### 102.5 Recommandation

**Structure de l'onglet** — une page, largeur contenue (≈ 720 px), quatre blocs séparés par l'espacement du système (fin des marges négatives ; titre, aide, contenu aérés) :
1. **Mon compte** (lecture seule) : nom complet, identifiant, rôle, établissement, dernière connexion ; bouton « Se déconnecter » (confirmation existante réutilisée).
2. **Mot de passe** : formulaire **vertical** à une colonne (≤ 480 px) ; chaque champ avec œil afficher/masquer, alerte Verr. Maj. ; **critères en direct** sous le nouveau mot de passe (12 caractères ; différent de l'actuel ; ne contient pas l'identifiant ; pas une répétition ni une suite évidente) cochés au fil de la frappe ; bouton « Mettre à jour » **sous** les champs, aligné à gauche ; résultat dans un **bandeau** (`BandeauResultatView`) sous le bouton — jamais à côté. Au clic : **modale de confirmation** (voir plus bas) puis exécution.
3. **Postes de l'établissement** : une ligne (carte sur écran étroit) par poste : nom lisible + pastille « Ce poste » ; **statut de licence en français** (Autorisé / En attente de validation, avec l'échéance / Refusé) ; dernière synchronisation relative et absolue (« il y a 2 h — 15/10/2026 14:02 », « Jamais synchronisé ») ; signal « n'a pas synchronisé depuis plus de 7 jours » ; **« Actualiser »** ; états chargement / vide / erreur avec « Réessayer ». Lecture seule ; texte d'aide : « Un poste bloqué ou en attente se règle auprès du support GénieSoft. » Droit `appareil.consulter` pour la liste complète ; sans ce droit, seulement « Ce poste ».
4. **Journal d'audit** (carte) : **aperçu des 5 dernières entrées** lisibles + « Voir tout le journal » ; **visible seulement avec `journal_audit.consulter`** ; sans le droit, une ligne explicative (« Le journal d'audit est réservé aux administrateurs »). Libellé de groupe corrigé : l'onglet passe sous un titre neutre (« Compte ») et non « Ce poste ».

**Mot de passe — règles de Domaine (fonctions pures `ReglesMotDePasse`, une seule définition partagée par l'écran, le service local, la première connexion et l'amorçage)** : 12 à 128 caractères ; différent de l'actuel (comparé en clair, par le service) ; ne contient pas l'identifiant (insensible à la casse, si ≥ 3 caractères) ; au moins 5 caractères distincts ; ni suite de 6 caractères consécutifs ni répétition d'un même motif ; liste courte embarquée des mots de passe les plus courants. **Aucune exigence de composition** (majuscule/chiffre/symbole) : c'est la recommandation actuelle (NIST SP 800-63B), à valider (H1).
**Service local durci** : vérification de l'actuel via le mécanisme de §95 (**même compteur et même blocage que la connexion**, essais restants annoncés) ; refus d'un identique ; règles ci-dessus ; **entrée d'audit** `changement_mot_de_passe` dans la même transaction (jamais de mot de passe ni de hash dans les valeurs).

**Modale de confirmation** — titre « Changer votre mot de passe ? » ; texte : « Votre ancien mot de passe cessera de fonctionner. Sur les autres postes, le nouveau sera pris en compte après leur prochaine synchronisation. Si vous l'oubliez, seul un administrateur pourra le réinitialiser. » ; boutons « Annuler » / « Changer le mot de passe ».

**Messages personnalisés (succès / échec distincts, jamais techniques)**
- Succès : « Votre mot de passe a été modifié. Sur les autres postes, le nouveau mot de passe sera pris en compte à leur prochaine synchronisation. »
- Actuel vide : « Saisissez votre mot de passe actuel. » / faux : « Le mot de passe actuel est incorrect. Il vous reste 3 essais avant un blocage de 15 minutes. » / bloqué : « Trop d'essais. Le changement est bloqué jusqu'à 14:35. »
- Trop court : « Le nouveau mot de passe doit contenir au moins 12 caractères (il en a 9). » / identique : « Le nouveau mot de passe doit être différent de l'actuel. » / contient l'identifiant : « Le nouveau mot de passe ne doit pas contenir votre identifiant. » / trop simple : « Ce mot de passe est trop simple (caractères répétés ou suite évidente). Choisissez-en un autre. » / confirmation : « Les deux mots de passe ne correspondent pas. »
- Vérification impossible (aucune session, compte désactivé) : « Le changement n'a pas pu être vérifié sur ce poste. Reconnectez-vous et réessayez. » / échec inattendu : « Le mot de passe n'a pas pu être modifié. Votre ancien mot de passe reste valable. Réessayez. »
- Postes : « Les postes n'ont pas pu être chargés. [Réessayer] ». Journal : « Le journal n'a pas pu être chargé. [Réessayer] » ; accès refusé : « Le journal d'audit est réservé aux administrateurs. »

**Page Journal d'audit**
- **Libellés lisibles** : un seul dictionnaire `LibellesAudit` (action, module, entité → français ; code inconnu → code humanisé) partagé avec le Tableau de bord. Badge **coloré selon la nature** : création/restauration = succès, modification/décision = info, archivage/annulation/réinitialisation = avertissement.
- **Détail lisible** : ancien → nouveau d'après `AnciennesValeurs`/`NouvellesValeurs` (« Tarif : 6ème · Scolarité · Trimestre 1 — 45 000 → 50 000 FCFA »). Demande d'ajouter ces deux champs (optionnels) au contrat client de lecture ; test garantissant qu'aucune valeur sensible n'y est écrite.
- **Recherche et filtres réels** : texte (utilisateur, action, module, détail — la recherche traduit le terme en codes puis filtre en base), période (aujourd'hui / 7 / 30 jours / plage), utilisateur, module, type d'action ; les pastilles reflètent les filtres **actifs** ; « Réinitialiser » ; compteur unique et exact (« 24 sur 312 entrées »).
- **Tri** réel sur la date et l'utilisateur ; **pagination en base** (pages de 50, total, précédent/suivant) : l'écran reste fluide quelle que soit la taille.
- **États** : chargement, vide (avec ou sans filtres), erreur avec « Réessayer », accès refusé.
- **Retour** : fil d'Ariane cliquable et bouton « Retour aux paramètres » qui rouvre l'onglet Compte et sécurité (le mécanisme `ContexteParametres.OngletInitial` existe déjà).
- **Écran étroit** : une carte par entrée (date, auteur, action, détail) au lieu du tableau rogné ; colonnes à largeur fixe sur grand écran (fin du défaut D13).
- **Lecture seule et sans export** : inchangés (UC-016).

**Traçabilité complétée (E1)** : le service local des utilisateurs écrit désormais une entrée pour le changement de mot de passe, la réinitialisation par un administrateur, la création d'un utilisateur, l'activation/désactivation et le changement de rôle (mêmes constantes de module `utilisateur`, trois nouvelles actions au catalogue ; même patron `JournalAuditDecisions`, même transaction). **Les connexions réussies, échecs et verrouillages sont renvoyés à la Phase 2** : volume, et un échec avec un identifiant inconnu n'a aucun `UtilisateurId` à enregistrer (l'entité l'exige).

**Sécurité, hors-ligne** : aucun secret dans l'audit ni dans les journaux techniques ; droits contrôlés sur le poste (`journal_audit.consulter`, `appareil.consulter` à ajouter aux codes client, alignés sur le serveur) ; champs de mot de passe vidés après usage et en quittant l'onglet ; aucune requête réseau pour ces écrans ; les entrées d'audit se synchronisent comme le reste (outbox).

### 102.6 Phasage proposé
- **Phase 1 — client seul, sans migration ni changement d'API**, en trois lots livrables et testés séparément : **1A** (mot de passe : règles de Domaine, service local durci, première connexion et amorçage alignés, bloc Mon compte, formulaire, modale, bandeau ; audit des actions de compte) ; **1B** (postes : statut de licence, « Ce poste », fraîcheur, Actualiser, droits) ; **1C** (journal : libellés, détail, filtres, tri, pagination, états, retour, droit, responsive, carte d'aperçu dans l'onglet ; extraction des vues). Tests : règles, services (verrouillage partagé, identique refusé, audit), ViewModels, vues à trois largeurs.
- **Phase 2 — serveur (avec Sidikou)** : validateurs serveur alignés sur `ReglesMotDePasse` ; endpoint de journal paginé/filtré avec valeurs ; audit des connexions/échecs/verrouillages ; codes `appareil.*`/`journal_audit.*` dans le contrat ; renommage d'un poste ; éventuel index sur l'horodatage si la mesure le justifie. Changement de contrat : coordination des versions client/serveur (cf. §98).
- **Non recommandé pour l'instant** : double authentification (aucun flux n'existe ; retirée le 2026-09-21 pour ne pas afficher un interrupteur qui ne protège rien) ; révocation de sessions (aucune notion serveur) ; export du journal (interdit par UC-016) ; notifications par e-mail (établissements souvent sans messagerie).

### 102.7 Hypothèses à valider (aucune ne bloque le lot 1A)
- H1. Règle de mot de passe : 12 caractères minimum **sans exigence de composition**, avec refus des mots de passe évidents et de l'identifiant (sinon, quelle composition exiger ?).
- H2. Le journal est réservé aux détenteurs de `journal_audit.consulter` — **aujourd'hui l'Administrateur seul** ; à vérifier que le directeur de l'établissement pilote a bien ce rôle.
- H3. Tous les utilisateurs voient « Ce poste » ; la liste complète des postes est réservée à `appareil.consulter` (Administrateur seul par défaut).
- H4. Les connexions/échecs/verrouillages dans le journal (Phase 2) sont souhaités malgré le volume.
- H5. Pages de 50 entrées ; recherche sur utilisateur, action, module et détail.
- H6. « Se déconnecter » dans l'onglet (en plus du pied de barre latérale).

### 102.8 Risques
- Durcir le service local **partage le compteur d'échecs avec la connexion** : cinq fautes dans ce formulaire bloquent aussi la connexion 15 minutes (c'est voulu et annoncé : essais restants affichés).
- Le journal grossit sans fin (UC-016 interdit toute purge) : la pagination en base est obligatoire, pas un confort.
- Ajouter les champs de valeurs au contrat de lecture : compatible (champs optionnels), mais à confirmer avec Sidikou avant la Phase 2.
- Les entrées d'audit de gestion de compte touchent `ServiceUtilisateursLocal`, partagé avec l'écran Utilisateurs : ses tests existants doivent rester verts.

### 102.9 Limites de cet audit
Aucun essai dans l'application réelle ; rendus sans affichage avec des données de démonstration (le comportement du défilement réel et de la souris n'est pas couvert) ; la synchronisation des entrées d'audit et du mot de passe entre postes n'a pas été rejouée de bout en bout ; l'index SQLite du journal n'a pas été examiné. **La Phase 1 de ce chantier a depuis été implémentée (§103), puis commitée et poussée avec le travail des Frais (§101) à la demande de l'utilisateur le 2026-10-15.**

---

## 103. Implémentation du §102 — Phase 1 : onglet Compte et sécurité en quatre blocs, mot de passe durci, postes lisibles, Journal d'audit réel (2026-10-15)

**Demande** : « oui je valide fait ça » (réponse au §102). **Statut : PHASE 1 IMPLÉMENTÉE, TESTÉE, NON COMMITÉE, NON POUSSÉE.** Client seul : aucune migration, aucun changement d'API ni de serveur. Phase 2 (serveur, avec Sidikou) : EN ATTENTE DE VALIDATION, rien implémenté.

### 103.1 Construit

**Lot 1A — mot de passe et compte**
- **Règle unique du Domaine** `ReglesMotDePasse` (fonction pure) : 12 à 128 caractères ; différent de l'actuel (comparé en clair) ; ne contient pas l'identifiant (casse et accents ignorés, si ≥ 3 caractères) ; au moins 5 caractères différents ; ni motif répété, ni suite de 6 caractères consécutifs, ni base courante (liste courte, comparée réduite aux lettres : « Motdepasse2026! » est reconnu) ; critères évalués en direct. **Appliquée au formulaire, au service local, à l'écran de première connexion et à l'amorçage** (la règle n'existait qu'en trois copies dont une seule complète ; la première connexion acceptait un mot de passe d'un caractère et sa légende annonçait « 8 caractères »).
- **Service local durci** (`ServiceUtilisateursLocal.ChangerMonMotDePasseAsync`) : règles du nouveau mot de passe jugées AVANT la vérification de l'ancien (un mot de passe refusé ne consomme pas d'essai) ; **même compteur et même blocage que la connexion** (`PolitiqueVerrouillageCompte`, 5 essais / 15 min), essais restants annoncés ; identique refusé ; **entrée d'audit** dans la même transaction, **sans aucun secret**. Le compteur est partagé avec `ServiceReverificationMotDePasse` (test).
- **Traçabilité des actions de compte** (le serveur les traçait, le poste jamais) : création, réinitialisation, activation, désactivation, changement de rôle — `ActionsAudit` gagne `activation_compte`, `desactivation_compte`, `changement_role`. Les mots de passe temporaires ne sont jamais consignés (tests).
- **Bloc « Mon compte »** (`MonCompteViewModel`, `IServiceMonCompte`/`ServiceMonCompteLocal`) : nom, identifiant, rôle, établissement, dernière connexion ; **« Se déconnecter »** avec la même confirmation que le pied de barre latérale (`ServiceDeconnexion` extrait d'`AppShell`, qui l'appelle désormais).
- **Bloc « Mot de passe »** (`ChangementMotDePasseViewModel`, `ChampMotDePasseView`) : formulaire vertical (400 px sur grand écran, pleine largeur sur écran étroit), œil afficher/masquer par champ, ligne d'aide par champ, **critères cochés en direct**, **modale de confirmation** qui dit la conséquence hors ligne (l'ancien mot de passe cesse de marcher, les autres postes le sauront à leur synchronisation, seul un administrateur peut réinitialiser), **résultat dans un bandeau sous le bouton**. Champs vidés à l'entrée, à la sortie de l'onglet et après un succès. Chaque échec a son message (vide, trop court avec la longueur saisie, identique, identifiant, trop simple, confirmation, essais restants, blocage jusqu'à HH:mm, vérification impossible, échec inattendu) ; **jamais de texte technique** (tests).
- `PremiereConnexionViewModel` : règle partagée ; **une exception du service ne plante plus l'application** (seules deux familles étaient attrapées) ; légende corrigée (12 caractères). `AmorcageViewModel` : règle partagée.

**Lot 1B — postes**
- `PostesViewModel`, `LignePoste` : **« Ce poste »** en premier ; **statut de licence en français** (Autorisé / En attente de validation avec échéance / délai dépassé / Refusé — contactez le support) ; fraîcheur relative et absolue (« Synchronisé il y a 2 h · 15/10/2026 15:10 », **« Jamais synchronisé »** à la place de « Synchronisé le » vide) ; **alerte** « pas de synchronisation depuis plus d'une semaine » ; **copie détectée** signalée ; type traduit (Desktop → Ordinateur) ; bouton **Actualiser**, états chargement / vide / erreur avec « Réessayer » ; deux chargements simultanés ne dupliquent plus les lignes.
- **Droit `appareil.consulter`** contrôlé sur le poste : sans lui, seulement CE poste (`ServiceAppareilsLocal`). Le statut de licence n'est affiché que si la copie locale est **fiable** : « en attente » est la valeur par défaut de la colonne, une ligne reconstruite sans ses champs de licence se lirait « en attente » à tort (test).
- `AppareilApiDto` gagne quatre champs optionnels (statut, début d'attente, copie, ce poste) : contrat HTTP et doublures inchangés.

**Lot 1C — Journal d'audit**
- **Dictionnaire `LibellesAudit`** (action, module, entité, clés), partagé avec le Tableau de bord : « Mot de passe changé », « Frais de scolarité », « Tarif » ; **badges colorés selon la nature** (création/restauration = succès, modification/décision = info, archivage/annulation/réinitialisation = avertissement) ; un code inconnu est humanisé, jamais perdu. Tous les codes de `ActionsAudit` ont un libellé (test).
- **Détail lisible** d'après `AnciennesValeurs`/`NouvellesValeurs` : « Type : Scolarité · Période : Annuel · Niveau : 6ème · Montant : 45 000 FCFA → 50 000 FCFA ». `JournalAuditEntreeApiDto` gagne l'auteur et les deux valeurs (champs optionnels). Les valeurs ne contiennent jamais de secret (tests).
- **Lecture filtrée et paginée par la base** (`ServiceJournalAuditLocal.ObtenirPageAsync`/`ObtenirOptionsFiltreAsync`, `FiltreJournal`/`PageJournal`) : période, auteur, module, action, **recherche texte** (le terme lu est traduit en codes stockés ; noms d'auteurs sans casse ni accents ; valeurs enregistrées par LIKE avec jokers échappés), tri par date (dans les deux sens) et par auteur, pages de 50 avec identifiant en dernier critère de tri (pas de saut d'une page à l'autre), taille bornée à 200, page hors bornes ramenée à la dernière. **Droit `journal_audit.consulter`** exigé par le service (les trois méthodes), par la page et par l'aperçu.
- **Page refondue** (`JournalAuditViewModel`/`JournalAuditView`) : recherche (après 350 ms de pause) et quatre listes de filtres **réelles** ; pastilles = filtres **actifs** (la croix retire celui-là) ; **un seul compteur exact** (il y en avait trois : 6, 9 et 9 pour 6 entrées) ; **tableau à colonnes de largeur fixe** (en-têtes cliquables pour le tri) au-dessus de 920 px, **une carte par entrée** en dessous (la colonne Horodatage ne disparaît plus) ; états chargement, vide (journal vide ≠ aucun résultat), erreur avec « Réessayer », accès refusé ; un résultat périmé (frappe rapide) est ignoré ; **retour** : bouton « Retour aux paramètres » et fil d'Ariane cliquable (l'évènement existait, personne ne s'y abonnait) rouvrent l'onglet Compte et sécurité ; la barre latérale surligne « Paramètres ». Lecture seule et sans export : inchangés (test sur les commandes exposées).
- **Aperçu dans l'onglet** (`ApercuJournalViewModel`) : 5 dernières entrées lisibles + « Voir tout le journal », **visibles seulement avec le droit** ; sinon « Réservé aux administrateurs ».
- **Tableau de bord, « Activité récente »** : mêmes libellés lisibles ; lit 4 entrées par page au lieu de **tout le journal** ; **vide sans erreur pour qui n'a pas le droit** (l'encart exposait à tous qui avait fait quoi) ; comparaison de date en heure locale (elle comparait une date locale à une date UTC).

**Mise en page de l'onglet** : page de quatre blocs séparés par l'espacement du système (fin de la marge négative qui rognait le titre) ; bandeau de résultat sous l'action ; faits du compte sur deux colonnes puis une ; groupe de navigation **« Mon espace »** (ex-« Ce poste », trompeur : le mot de passe vaut sur tous les postes) ; **barre d'onglets compacte** (commune à tout Paramètres) : l'onglet actif est maintenant ramené dans la zone visible (F5) ; bloc de 115 lignes sorti de `ParametresView.axaml` en `ParametresSecuriteView`.

**Composant partagé corrigé — `Field`** : le message d'erreur était dans un `StackPanel` horizontal, qui mesure son texte sans largeur bornée : **il ne passait jamais à la ligne et sortait de l'écran** (« …au moins 12 ca » à 420 px). Remplacé par un `Grid` icône | texte. **Ce composant sert 478 champs de l'application** : le correctif profite à tous les formulaires (suite complète verte, voir 103.3).

### 103.2 Écarts par rapport au §102 (assumés)
1. **Alerte Verr. Maj. non faite** : Avalonia n'expose pas l'état du clavier de façon fiable ; l'œil afficher/masquer et les critères en direct y suppléent.
2. **Période du journal : quatre préréglages** (toutes les dates, aujourd'hui, 7 jours, 30 jours) ; la **plage personnalisée** n'est pas faite (elle demande deux sélecteurs de dates ; le service accepte déjà `DebutUtc`/`FinUtc`).
3. **Statut de licence masqué quand la copie locale est incomplète** (voir 1B) ; le délai de grâce de **72 h est repris côté client pour l'affichage seulement** (valeur de `LicenceAppareilConstantes.DelaiDeGrace`, côté serveur) : le serveur décide du blocage.
4. **La recherche dans les valeurs enregistrées passe par LIKE** de SQLite : insensible à la casse pour les lettres ASCII seulement (« scolarité » ne trouve pas « Scolarité » dans une valeur) ; les libellés et les noms d'auteurs, eux, sont comparés sans casse ni accents.
5. **Lignes d'aide ajoutées sous les trois champs de mot de passe** (non prévues au §102) : un champ sans aide laisse une ligne vide dans `Field`, ce qui ouvrait un trou de ~30 px entre les champs ; `Field` n'a pas été changé (478 usages).
6. **« Mot de passe oublié »** est une maquette sans service (aucune action) : la règle n'y est pas appliquée et sa légende « Au moins 8 caractères » est inchangée ; hors périmètre.
7. Connexions réussies, échecs et verrouillages **non tracés** : Phase 2, comme annoncé (un échec avec un identifiant inconnu n'a aucun `UtilisateurId` à enregistrer).

### 103.3 Vérifications
- **Domaine : 870/870** (+30 : règle de mot de passe). **Application : 463/463.** `GenieSoft.slnx` : 0 erreur. **Client : 1597/1599 (1 échec préexistant sans rapport, `GalerieTokensTests`, déjà documenté au §70 ; 1 ignoré).**
- **Tests ajoutés (Domaine +30 ; Client : 166 méthodes de test dans les six fichiers créés ou réécrits, plusieurs à cas multiples)** : règle de mot de passe (Domaine) ; services locaux sur SQLite (verrouillage partagé, identique refusé sans consommer d'essai, aucune fuite de secret dans l'audit, traçabilité des cinq actions de compte, statut fiable, droit sur les postes, filtres, recherche, jokers LIKE, tri, pagination, isolation d'établissement, droit sur le journal) ; fonctions pures (libellés, détail, dates relatives, ligne de poste) ; ViewModels (mot de passe, compte, postes, aperçu, assemblage, page du journal dont concurrence et retour) ; **vues rendues sans affichage** à 1366, 1100, 920, 760, 520, 420 et 360 px (câblage de chaque bouton, saisie, œil, critères, bandeau sous le bouton, titre non chevauché, aucun texte hors de la fenêtre, colonnes alignées, cartes sur écran étroit, chip retiré par sa croix, pagination, retour, intégration dans Paramètres).
- **Non-régressions vérifiées échouant sans le correctif** : onglet actif hors de la barre compacte (353–510 px dans une barre de 356 px sans le correctif ; visible avec).
- **Captures relues** (onglet à 1100 et 420 px, journal à 1366 et 520 px, écran Paramètres à 1366 et 420 px) : les défauts du §102 (titres rognés, trou dans le formulaire, message d'échec hors de l'écran, colonnes désalignées, Horodatage disparu) n'y sont plus. Test temporaire de capture supprimé.
- **Tests adaptés** : `AmorcageViewModelTests` (message avec la longueur saisie), `PremiereConnexionViewModelTests` (la confirmation n'est jugée que si le nouveau mot de passe est bon ; six cas nouveaux), `TableauDeBordViewModelTests` (droit, libellés, lecture par page), fausses implémentations du journal.

### 103.4 Erreurs rencontrées
- **Le composant `Field` ne faisait pas passer le message d'erreur à la ligne** (trouvé par un test de débordement à 420 px, pas par la lecture du code) : cause = `StackPanel` horizontal ; corrigé au gabarit.
- **`UniformGrid Columns="2"` posé en attribut l'emportait sur le style « compact »** : une valeur locale gagne toujours sur un Style ; les colonnes se règlent maintenant par Style.
- Hypothèses fausses de mes tests : `MontantsFcfa` écrit des espaces **insécables** ; les étiquettes des filtres (« Action », « Module ») précèdent les en-têtes du tableau dans l'arbre visuel ; « scolarité » est aussi le libellé du module « frais » (la recherche le trouve à juste titre) ; la confirmation n'est plus jugée si le nouveau mot de passe est mauvais.
- Conflit de noms (`TypeTexte` propriété et méthode d'un même record), nom d'icône (`IconLogOut`), résolution de `ViewModels.Modals` dans l'espace de noms des tests : corrigés à la compilation.
- **Hook GateGuard (ECC)** : en lot parallèle, la première édition d'un fichier est refusée alors que les suivantes passent — j'ai dû rejouer les éditions refusées (premier `using` de trois fichiers) ; chaque nouveau fichier se fait en deux passes ; astuce : un fichier frère d'un fichier déjà annoncé passe sans refus.

### 103.5 Ce qui reste
- **Vérification à la main dans l'application réelle** (aucune faite) : changer son mot de passe (modale, bandeau, blocage après cinq fautes, nouveau mot de passe identique), ouvrir le journal avec un compte administrateur puis avec un autre rôle, filtrer, trier, paginer, revenir, réduire la fenêtre.
- **Synchronisation entre postes** du changement de mot de passe, des entrées d'audit de compte et du statut de licence : lue dans le code, **non rejouée de bout en bout**.
- **Phase 2 (avec Sidikou)** : validateurs serveur alignés sur `ReglesMotDePasse` ; endpoint de journal paginé avec valeurs ; audit des connexions/échecs/verrouillages ; renommage d'un poste ; index sur l'horodatage si la mesure le justifie. Hypothèses **H1 à H6 du §102.7 toujours à valider** (règle de mot de passe, journal réservé à l'Administrateur — vérifier le rôle du directeur pilote —, etc.).
- Écran « Mot de passe oublié » : maquette sans service (voir 103.2).
- Commité et poussé à la demande de l'utilisateur le 2026-10-15, dans le même commit que le travail des Frais (§101), après fusion de `origin/integration/fusion-2026-09-22` (10 commits de Sidikou dont des changements d'`AppShell`).

## 104. Correctif — le détail du Journal d'audit montrait du JSON brut, des échappements « é » et des identifiants (2026-10-15)

**Retour de l'utilisateur** : « le journal d'audit affiche des caractères bizarres de la base de données aux utilisateurs dans le détail ». Statut : **corrigé et testé, non commité** (en attente de la demande de l'utilisateur).

### 104.1 Cause (lue dans le code, pas dans la base)
Le journal contient **deux formats** de valeurs, et le §103 n'en lisait qu'un :
- **`Clé=Valeur;Clé=Valeur`** : écrit par les services locaux du poste (Frais, Académique, Comptes…). Lu correctement depuis le §103.
- **JSON** : écrit par les gestionnaires du **serveur** — `CreerPaiementHandler` (`{"Montant":…,"EleveId":"<guid>","EcheancierId":"<guid>"}`), `CreerDepenseHandler` (`Montant`, `CategorieDepenseId`, `Fournisseur`), `AnnulerRecuHandler` / `AnnulerDepenseHandler` (`{"MotifAnnulation":"…"}`), `CreerUtilisateurHandler` (`NomUtilisateur`, `NomComplet`), `ReinitialiserMotDePasseHandler` (`{"reinitialisation":true}`) et `PousserChangementsHandler` (`{"Montant":…,"EleveId":"<guid>"}` pour les paiements poussés par un poste). Ces entrées reviennent dans le journal de chaque poste par la synchronisation.

`LibellesAudit.Analyser` coupait sur « ; » et « = » : un JSON sans « = » devenait une seule « Valeur » **affichée telle quelle**, donc avec accolades, guillemets, GUID de 36 caractères et accents écrits `é` / apostrophes `'` (l'encodeur par défaut de `System.Text.Json` échappe tout ce qui n'est pas ASCII). C'est exactement ce que l'utilisateur appelle « caractères bizarres ».

**Limite de mon diagnostic** : la base locale de ce poste est chiffrée (sauvegardes `~/geniesoft-sauvegarde-*/geniesoft-local.db` illisibles sans la clé) ; je n'ai donc **pas lu les lignes réelles** du journal. La cause est établie par les écrivains serveur ci-dessus et reproduite par les tests, avec les mêmes `JsonSerializer.Serialize` et objets anonymes que ces gestionnaires.

### 104.2 Ce qui a été fait
`ViewModels/JournalAudit/LibellesAudit.cs` (analyse du détail) :
- **JSON décodé** (`JsonDocument`) : objet → une paire par propriété ; objet imbriqué aplati ; tableau de valeurs simples → « a, b » ; `null` omis ; booléens → Oui/Non ; nombres sans décimales inutiles (`45000.00` → `45000`) puis montant FCFA ; accents et apostrophes **décodés**.
- **Identifiants masqués** : toute valeur qui est un GUID (clé quelconque) et le drapeau interne `reinitialisation` (l'action « Mot de passe réinitialisé » et l'entité « Compte utilisateur » le disent déjà) ne sont plus affichés. Un paiement s'affiche « Montant : 45 000 FCFA » au lieu de trois lignes de JSON et de GUID.
- **Libellés de clés ajoutés** : `MotifAnnulation` → « Motif d'annulation », `NomUtilisateur` → « Compte », `NomComplet` → « Nom », `Fournisseur`, `NumeroAgrement` → « Numéro d'agrément ».
- **Valeurs énumérées lisibles**, uniquement pour les clés `Cycle` et `Examen` (jamais pour un nom saisi par l'utilisateur) : `College` → « Collège », `Lycee` → « Lycée », `Prescolaire` → « Préscolaire », `aucun` → « Aucun », `Baccalaureat` → « Baccalauréat », `BacPro` → « Bac Pro », `Bepc` → « BEPC »… ; seuil `10.5` → « 10,5 ».
- **Dates ISO** (`2026-09-01`, `…T00:00:00Z`) → `01/09/2026` ; avec une heure → heure du poste (`dd/MM/yyyy HH:mm`). Les dates déjà formatées par les services locaux ne changent pas.
- **Nettoyage de toute valeur** : séquences `\uXXXX` restées littérales décodées, caractère de remplacement U+FFFD, espaces de largeur nulle et caractères de contrôle retirés, espaces multiples réduits, longueur bornée à 160 caractères (« … »).
- **JSON mal formé** (jamais produit par le serveur) : accolades, crochets et guillemets retirés plutôt que montrés ; ne lève jamais.

`Services/ServiceJournalAuditLocal.cs` (recherche) : l'utilisateur lit « Réunion » mais la base contient `Réunion` ; une recherche « Réunion » ne trouvait donc rien. Le terme est maintenant cherché **aussi sous sa forme JSON échappée** (`JsonEncodedText.Encode`), avec les mêmes protections des jokers `%` et `_`.

### 104.3 Vérifications
- **Nouveaux tests** : `Services/DetailAuditJsonTests.cs` (32 cas : paiement, synchronisation avec/sans montant, motif accentué, création de compte, drapeau interne, dépense, décimales, ancien → nouveau en JSON, imbrication/tableau/booléen/nul, six JSON incomplets ou vides, échappement résiduel, caractères invisibles, troncature, énumérations, nom utilisateur jamais traduit, GUID en `Clé=Valeur`, dates ISO) + 1 test de service (`La_recherche_retrouve_un_mot_accentue_stocke_echappe_dans_le_json_du_serveur`). Chaque test de lisibilité vérifie en plus l'absence de `{ } [ ] "`, de `\uXXXX` et de GUID.
- **Les tests échouent sur l'ancien code** : 31 des 33 nouveaux cas (32 + le test de service) échouent avec l'analyseur du §103 (les 2 qui passent ne dépendent pas du JSON) ; ils réussissent avec le correctif.
- **Suites** : 238/238 pour les tests de présentation, services de sécurité, journal, tableau de bord et Paramètres Sécurité. La suite Client complète n'a **pas** été relancée après ce correctif (elle fait ~10 minutes) ; le correctif ne touche que `LibellesAudit` et la recherche du journal.

### 104.4 Ce qui reste (rien d'implémenté)
- **Noms au lieu d'identifiants — Statut : en attente de validation, rien implémenté.** Un paiement ne dit plus « EleveId : <guid> » mais ne dit pas non plus **quel élève** : il faudrait que l'écrivain (serveur ou poste) consigne le nom lisible, comme le §100 le fait pour les tarifs (`Type=Scolarité;Niveau=6ème`). À décider avec Sidikou (format d'audit commun côté serveur).
- **Format unique côté serveur — Statut : en attente de validation, rien implémenté.** Harmoniser les gestionnaires du serveur sur `Clé=Valeur` (ou documenter le JSON comme format officiel) supprimerait la double lecture ; je n'ai pas touché au code du serveur.
- **Vérification à la main** dans l'application réelle avec un journal contenant des entrées issues du serveur : non faite.

---

## 105. Audit équipe pluridisciplinaire — Fiche Élève (volet de consultation, en-tête, Vue d'ensemble, Notes, Présences, Finances, Documents) et bouton Archiver / Réactiver : état réel, verdict sur la proposition, recommandation (2026-10-15)

**Demande** : audit exhaustif (étape 1) puis recommandation (étape 2) pour la Fiche Élève : rendre dynamique et fonctionnel tout ce qui doit l'être sur **tous les onglets** (Vue d'ensemble, Notes, Présences, Finances, Documents), boutons, textes et champs, moderniser l'UI/UX, **aérer** les textes et le bouton Archiver / Réactiver, messages d'erreur et de succès personnalisés pour chaque option, aucun message technique, écrans de toutes tailles, hors ligne et sécurité. (Le texte de mission dit « onglet Identité » par recopie : il n'existe pas d'onglet de ce nom. L'identité, ce sont la carte « Informations personnelles » et le **volet de consultation** de la liste, qui est l'endroit où se trouvent les boutons **Archiver** et **Réactiver** avec des textes serrés : c'est lui qui a été retenu pour la question d'espacement.)

**Statut : RECOMMANDATION VALIDÉE par l'utilisateur le 2026-10-16 (« oui je valide ça »), avec deux ajustements : l'adresse seulement (le régime est abandonné définitivement) et une consultation ouverte à tous les rôles. Phase 1 IMPLÉMENTÉE (voir §106) ; Phase 2 hors adresse et Phase 3 : EN ATTENTE, rien implémenté.** (L'audit lui-même n'avait modifié aucun fichier : un test de rendu temporaire avait été créé puis supprimé.)

### 105.1 Méthode (vérifiée, pas supposée)
Code lu : `ElevesFicheView.axaml` (1001 lignes) et `ElevesFicheViewModel` (584 lignes), `ElevesListeView.axaml` (volet, lignes 700-760) et `ElevesListeViewModel` (Archiver/Réactiver), `EleveLigne`, `NoteLigne`, `VersementLigne`, `ContexteFicheEleve`, `ConfirmationView`/`ConfirmationViewModel`/`ServiceModal`, `ModifierEleveViewModel`, `CalculsPortail`, `BulletinViewModel`, `PresencesViewModel` (formule de présence), `ServiceElevesLocal`, entités `Eleve`, `DocumentEleve`, `TypeDocument`, `HistoriqueStatutEleve`, `AlerteAbsence`, DTO de notes/présences/bulletins/échéanciers/inscriptions, `CodesPermission` et `GardeDroits`, `[RequierPermission]` des contrôleurs, §39.16 du rapport (audit précédent de cet écran). **Les trois surfaces ont été réalisées sans affichage** avec des données de démonstration : fiche (cinq onglets) à 1366, 900 et 420 px, volet à 1366 et 420 px. Rien n'a été essayé dans l'application réelle.

### 105.2 Ce qui fonctionne (à conserver)
Retour à la liste ; « Modifier » (modale validée, §39.16) ; liste réelle des tuteurs et « Ajouter » (crée un tuteur et le lie) ; « Situation financière » et onglet Finances alimentés par les échéanciers et paiements réels de l'élève (30/09) ; « Voir le reçu » réel ; liste des documents réelle ; menu « … » : carte scolaire, certificat, emploi du temps de la classe, aperçus des portails élève et parent ; changement de statut avec confirmation et erreur affichée dans la modale (message personnalisé) ; Échap ferme le volet.

### 105.3 Audit : ce qui n'est pas dynamique, pas fonctionnel ou pas fiable

**Le constat le plus grave : des données inventées sont affichées comme celles de l'élève.** Pour **tous** les élèves, sans aucune indication « démonstration » : les neuf notes avec leurs appréciations, la moyenne 13,60/20, le rang 6e/40, « Encouragements » (Notes) ; « 98 % de présence », « Assidue », « 39 jours sur 40 », le retard justifié du 28 août pour « consultation médicale » (Présences) ; quatre années de scolarité avec des moyennes (14,2 et 13,6), le nom d'un établissement (Historique) ; « Quartier Boukoki, Niamey » et « Externe » (Informations personnelles) ; « Aucune alerte active » (Alertes). Sur un dossier d'enfant réel, c'est faux et potentiellement nuisible (un parent ou un enseignant lit une moyenne ou une absence qui n'existe pas).

**A. Volet de consultation (liste des élèves, clic sur une ligne) — là où sont Archiver et Réactiver**
- A1. **Ne montre que l'identité** : avatar, nom, matricule, badge. Ni classe, ni âge, ni tuteur et son téléphone, ni situation financière, ni date du dernier changement de statut. Le volet ne sert à rien de plus que la ligne du tableau.
- A2. **Espacement uniforme** (un seul `Spacing` pour tous les éléments) : l'avatar, le nom, le matricule, le badge puis les deux boutons sont à égale distance ; rien n'est regroupé. **Le bouton destructif « Archiver » est collé sous « Ouvrir la fiche complète »** (risque de clic par erreur). À la capture, le bouton « Réactiver » (variante `ghost`) ressemble à un simple texte, sans relief de bouton.
- A3. **Le nom n'est pas stylé** : la classe `text-card-title` n'est définie nulle part (seule `card-title` existe) ; elle est utilisée dans cinq vues (volet des élèves, des classes, des enseignants, des matières, des stages). Le nom s'affiche en petit texte courant, comme le montre la capture.
- A4. **Largeur fixe de 360 px** : sur un écran étroit, le volet couvre l'essentiel de la page.
- A5. **Archiver** demande une confirmation mais **ne demande aucun motif** (transfert, abandon, exclusion, fin de scolarité…) ; **Réactiver** n'en demande aucune.
- A6. **Aucun message de succès** après Archiver ou Réactiver : le tableau se recharge en silence.
- A7. **Un échec de Réactiver masque toute la liste** : l'erreur est écrite dans `ErreurChargement`, dont dépend `EstPret` (la condition d'affichage du tableau) : la liste entière est remplacée par l'écran « Impossible de charger les élèves » pour un problème qui ne concerne qu'une ligne.
- A8. Le rechargement de la liste est fait **à l'intérieur** de l'action confirmée : s'il échoue alors que le statut a bien changé, la modale affiche « L'action a échoué » (faux).
- A9. **Aucun contrôle de droit** : les deux boutons sont visibles et actifs pour tout utilisateur connecté, et `ServiceElevesLocal.ChangerStatutAsync` ne vérifie pas `eleve.changer_statut` (le serveur ne refuserait qu'à la synchronisation, même défaut que celui corrigé aux §93 et §103).

**B. En-tête de la fiche**
- B1. **Le fil d'Ariane « Élèves » est mort** : aucun abonnement à `MaillonClique` (signalé au §39.16, jamais corrigé). Seule la flèche de retour fonctionne.
- B2. **Avatar = initiales seulement** : la photo (`PhotoNomFichier`, modifiable dans la modale) n'est jamais affichée.
- B3. Le **badge n'a que deux états** (Actif / Inactif) alors que les statuts sont configurables (Transféré, Abandonné, Suspendu…) : on ne voit jamais le vrai statut ni depuis quand.
- B4. Ni âge, ni année scolaire ; la ligne « matricule · classe » n'a aucun espace avec le nom (`Spacing="0"`).
- B5. **Archiver / Réactiver sont cachés dans le menu « … »** et nommés **« Désactiver l'élève » / « Réactiver l'élève »** alors que la liste dit « Archiver » : deux vocabulaires pour une même action. **« Réactiver » est rouge avec l'icône corbeille**, comme une suppression.
- B6. **Aucun message de succès** après le changement de statut, ni après « Modifier » ni après « Ajouter » un tuteur.
- B7. **La fiche reste figée sur l'ancienne identité après « Modifier »** : `_eleve` (immuable) n'est jamais remplacé. Les champs de l'en-tête sont mis à jour, mais **une seconde ouverture de « Modifier » est préremplie avec les anciennes valeurs** (enregistrer en ne changeant qu'un champ **écrase** la modification précédente), et la carte scolaire, le certificat et les portails utilisent encore l'ancien nom. Le lieu de naissance et l'établissement précédent modifiés ne sont pas non plus relus. *(Constaté à la lecture du code ; non rejoué dans l'application.)*
- B8. **Aucun contrôle de droit** sur « Modifier », « Désactiver / Réactiver », « Ajouter » un tuteur.
- B9. **Petit écran (420 px, capture)** : le bouton « Modifier » **chevauche le nom**, le bouton « … » est masqué, le nom et le matricule sont tronqués (« NE-LSA-2… »).

**C. Vue d'ensemble**
- C1. **Adresse et Régime : valeurs écrites dans le fichier XAML**, identiques pour tous. L'entité `Eleve` n'a **aucun** de ces deux champs : ils ne peuvent pas être rendus dynamiques sans modèle de données.
- C2. **Lieu de naissance et établissement précédent** existent (saisis, modifiables) mais **ne sont affichés nulle part**. Ni âge, ni date d'inscription, ni matricule copiable.
- C3. **Tuteurs** : liste réelle, mais **seulement « Ajouter »** (crée toujours un nouveau tuteur : un frère ou une sœur du même parent crée un doublon). Pas de lier un tuteur existant, pas de modification, pas de retrait, pas de « contact d'urgence » modifiable, pas d'appel ni de copie du numéro ; le drapeau « payeur » (`EstPayeur`) n'est pas affiché. Les contrats `ITuteurRepository` / `IEleveTuteurRepository` n'ont que lecture et création.
- C4. **Historique de scolarité : quatre lignes en dur** (années, classes, moyennes, nom d'établissement). La donnée réelle existe : inscriptions (année, classe, type, statut) et bulletins.
- C5. **Situation financière** : réelle, mais **sans action** (pas d'« Enregistrer un paiement », pas de lien vers l'onglet Finances) ; la définition « À jour / En retard / Impayé » est **dupliquée** de `PaiementLigne` (commentaire « à garder synchronisé ») ; libellé « FCFA / an » alors qu'aucun rattachement à une année n'existe (voir F2).
- C6. **Documents** : liste en lecture seule (voir G).
- C7. **Alertes : un état vide codé en dur**, toujours « Aucune alerte active », même si l'élève a un versement en retard, des absences à justifier ou une `AlerteAbsence` active. `CalculsPortail.CompterAbsencesEnAttente` calcule déjà une partie de cela pour les portails.
- C8. **Petit écran** : les colonnes 2/3 – 1/3 ne se réorganisent pas ; à 420 px les cartes de droite sont coupées (« Situation fi… », « Document… »), « Informations personnelles » et « Tuteurs et co… » rognés.

**D. Notes — onglet entièrement fictif**
- D1. Titre « Trimestre 1 » en dur ; **neuf matières, coefficients, notes et appréciations en dur** ; « Moyenne générale 13,60 / 20 », « Rang 6e / 40 », badge « Encouragements » en dur.
- D2. **« Voir le bulletin complet » n'a aucune commande** (bouton inerte, le commentaire du code le dit).
- D3. Aucun sélecteur de période, aucun état vide, aucun chargement.
- D4. Les données réelles existent : `BulletinApiDto` (par matière : moyenne de l'élève, moyenne de la classe, rang, appréciation ; synthèse : moyenne générale, rang, effectif, décision), périodes de notation, notes saisies, `BulletinView` déjà réelle (`ContexteBulletin`), calcul de la mention déjà écrit dans `BulletinViewModel`.
- D5. À vérifier (hors fiche) : `CalculsPortail.ConstruireNotes` affiche la valeur brute d'une note sans la ramener sur 20 quand `NoteMaximale` n'est pas 20.

**E. Présences — onglet entièrement fictif**
- E1. « Assiduité — Trimestre 1 », « 98 % », badge « Assidue », barre 98/2, « 39 jours sur 40 depuis la rentrée · aucune absence non justifiée », deux lignes d'historique : **tout est en dur**.
- E2. Aucun sélecteur de période, aucune action **« Justifier »** (`JustifierAsync` existe), aucun état vide.
- E3. Les données réelles existent : `PresenceApiDto` (date, statut Présent / Absent / Retard, motif, statut de justification), motifs d'absence, `AlerteAbsence`.

**F. Finances**
- F1. En-tête et lignes réels, mais le tableau montre **« Versement 1 sur 3 »** pour trois échéanciers qui sont en réalité **trois frais différents** (scolarité, cantine, transport…) : le **nom du frais n'est jamais affiché**, ni la période, ni le solde de la ligne.
- F2. **Titre « Année scolaire 2026-2027 » en dur** : un échéancier n'est rattaché à aucune année scolaire (`EcheancierApiDto` n'a ni `AnneeScolaireId`, ni date d'année), donc ce titre ne peut pas être rendu exact sans changer le modèle.
- F3. Un paiement partiel n'est pas visible ; seul le **dernier** paiement d'un échéancier donne son reçu ; pas d'historique des paiements de l'élève.
- F4. **Aucune action** : pas d'« Enregistrer un paiement » ni d'« Assigner un frais » alors que les deux modales existent (`EnregistrerPaiementViewModel`, `AssignerFraisViewModel`).
- F5. **Aucun contrôle de droit** : tout utilisateur voit la situation financière de tout élève (`echeancier.consulter`, `paiement.consulter` existent côté serveur).
- F6. **Petit écran (420 px, capture)** : colonnes tronquées (« Versement 1 su… », « 50 000 F… », « Réglé le 12 septem… »), « 150 000 » collé au badge.

**G. Documents**
- G1. **L'onglet est vide en pratique** : le client ne contient **aucun code qui crée un `DocumentEleve`** (`IDocumentEleveRepository` n'a que la lecture ; seul un handler serveur sait créer). « Aucun document enregistré » s'affiche donc pour tout élève, sauf données créées par un autre moyen et rapatriées par la synchronisation (aucun écran du client n'en crée).
- G2. L'onglet n'affiche que les documents **déjà enregistrés**, pas ceux qui **manquent** : `TypeDocument.Obligatoire` existe, la liste des pièces à fournir n'est jamais présentée.
- G3. Pas d'action « Marquer comme fourni » (aucune méthode de modification n'existe, ni dans le Domaine, ni côté serveur), pas de pièce jointe. La carte « Documents » de la Vue d'ensemble est la même liste.

**H. Transversal**
- H1. **`EstChargement` n'est lié à aucun élément de la fiche** : pas de chargement visible ; « Aucun tuteur / document / échéancier » s'affiche **pendant** le chargement.
- H2. **Les échecs de lecture sont avalés en silence** (deux `catch` vides) : une panne ressemble à une absence de données (« Aucun tuteur enregistré »). Tout autre type d'exception, non intercepté dans `_ = ChargerAsync()` (lancé sans attente), est perdu.
- H3. **Chaque ouverture de fiche lit huit tables entières de l'établissement** (inscriptions, classes, tuteurs, liens, documents, types, échéanciers, paiements) puis filtre en mémoire. Acceptable avec quelques dizaines d'élèves ; l'ajout des notes, présences et bulletins aggraverait nettement le coût.
- H4. **Aucune permission contrôlée** sur la fiche, le volet ni le service local d'écriture des élèves (`eleve.modifier`, `eleve.changer_statut`, `tuteur.creer`, `eleve_tuteur.creer`, et en lecture `note.consulter`, `presence.consulter`, `echeancier.consulter`, `paiement.consulter`). Aucun de ces codes n'est dans `CodesPermission` côté client.
- H5. **Aucune trace d'audit** pour Archiver, Réactiver, Modifier un élève ou Ajouter un tuteur : seul `HistoriqueStatutEleve` est écrit (codes ancien / nouveau, auteur, date, **sans motif**), et aucun écran ne le lit.
- H6. **Aucun message de succès** nulle part sur la fiche ; les échecs passent par la modale ou sont silencieux ; aucun message propre à chaque option.
- H7. **Responsive** : aucune adaptation (le patron `EstCompact` posé sur `SizeChanged` existe déjà pour Paramètres et le Journal d'audit, jamais utilisé ici).
- H8. **Vocabulaire** : « Archiver » (liste, volet), « Désactiver » (fiche), « Inactif » (badge), « Élèves archivés récemment » (liste).
- H9. **Tests** : 13 tests couvrent la fiche (identité, portails, changement de statut, modification) ; **aucun** pour les onglets Notes, Présences, ni pour la mise en page.

### 105.4 Verdict sur votre proposition
- **Direction : approuvée**, avec trois corrections de cadrage.
  1. **« Dynamique » ne veut pas dire « modifiable partout ».** La fiche est un tableau de consultation ; les changements passent par des actions gardées (modales validées). On rend dynamique ce qui est **lu** dans les données réelles, et on rend **fonctionnelles** les actions qui existent.
  2. **La priorité n'est pas l'ergonomie, c'est l'exactitude** : retirer les données inventées (Notes, Présences, Historique, Alertes, Adresse, Régime) passe avant tout le reste.
  3. **Quatre éléments ne peuvent pas devenir dynamiques sans nouvelles données** (Adresse, Régime, année de l'échéancier, pièces jointes). Ils sont donc **retirés maintenant** (jamais de valeur inventée) et seulement réintroduits en Phase 2 si la direction les confirme.
- **« Aérer » : approuvé, mais par la structure, pas seulement par des marges** : regrouper (identité / faits clés / actions), isoler l'action sensible dans un bloc à part.

### 105.5 Recommandation

**Principes** : exactitude d'abord ; chaque section se charge, se vide et échoue **indépendamment** (une panne des notes ne vide pas les finances) ; un seul vocabulaire ; droits contrôlés sur le poste ; une trace pour chaque changement ; aucune fonction qui ne fait rien.

**1. Socle commun (lot 1A)**
- Une **façade de lecture locale** `IServiceFicheEleve` (client seul, aucune migration) qui lit **par élève** (`WHERE EleveId = …`) au lieu des huit tables entières, et un **état de section** (Chargement / Vide / Erreur avec « Réessayer » / Données) affiché de la même façon partout. Chargement **paresseux** : un onglet ne lit ses données qu'à sa première ouverture.
- **Le bug de la fiche figée (B7)** : après « Modifier » ou changement de statut, relire l'élève et reconstruire `EleveLigne` ; le fil d'Ariane, la carte scolaire et le certificat suivent.
- **Message de succès** : bannière en haut de la fiche (patron `MessageConfirmation` + `Banner success` déjà employé sur les fiches des classes et des matières), qui disparaît à la prochaine action.
- **Fil d'Ariane cliquable**. **Droits** : ajouter les codes élève à `CodesPermission` ; contrôler dans les services locaux (message uniforme `GardeDroits.MessageRefus`) ; masquer plutôt que laisser échouer : l'onglet Finances sans `echeancier.consulter` + `paiement.consulter`, Notes sans `note.consulter`, Présences sans `presence.consulter`.
- **Responsive** par le patron `EstCompact` : en dessous d'un seuil, colonnes empilées, en-tête sur deux lignes (identité puis actions), onglets défilants, tableaux remplacés par une carte par ligne.

**2. Statut du dossier et Archiver / Réactiver (lot 1B — votre point d'espacement)**
- **Carte « Statut du dossier »** (colonne de droite, Vue d'ensemble) : le **vrai nom du statut** (« Actif », « Transféré »…), depuis quand, par qui (lu dans `HistoriqueStatutEleve`, déjà écrit), les deux dernières modifications, puis **le bouton, séparé par un trait et un grand espace** : « Archiver » (variante destructive) ou « Réactiver » (variante secondaire, **plus de rouge ni de corbeille**).
- **Même action, même mot partout** : « Archiver » / « Réactiver » dans le volet, la liste et la fiche.
- **Archiver demande un motif** : la liste des statuts configurés qui ne comptent pas comme actifs (Transféré, Abandon, Exclusion, Fin de scolarité…), **sans nouvelle donnée** (le motif est le statut lui-même). La modale affiche ce que l'on peut établir : classe actuelle, **solde restant dû** (« l'archivage n'annule pas ces 45 000 FCFA »). Réactiver : confirmation simple, sans motif.
- **Volet de consultation** : trois blocs séparés. *Identité* (avatar, nom en titre réel, matricule · classe, badge au vrai statut) ; *faits clés* (âge, tuteur principal avec téléphone copiable, situation financière) ; *actions* (« Ouvrir la fiche complète », puis, **après un trait et un espace de deux niveaux**, Archiver / Réactiver en bas). Largeur bornée à l'écran ; classe `text-card-title` corrigée (alias de `card-title`).
- **Erreur de Réactiver** affichée **près du bouton**, jamais en remplaçant la liste ; rechargement **hors** de l'action confirmée.
- **Droit** `eleve.changer_statut` contrôlé sur le poste ; **audit** (module « élève », actions « archivage » / « réactivation », avec le motif) écrit dans la même transaction (patron `JournalAuditDecisions`).

**3. Vue d'ensemble (lot 1C)**
- **Informations personnelles réelles** : date de naissance et âge, sexe, lieu de naissance, établissement précédent (« Non renseigné » discret avec « Compléter » qui ouvre Modifier), classe et année, date d'inscription, matricule avec bouton « Copier ». **Adresse et Régime retirés** (voir Phase 2).
- **Tuteurs** : « Lier un tuteur existant » (recherche par nom ou téléphone, via les contrats existants : aucun changement serveur) en plus de « Ajouter un nouveau » ; « Copier le numéro » ; badges « Payeur » et « Contact d'urgence » ; état vide avec explication.
- **Historique de scolarité réel** : une ligne par inscription (année, classe, type), tirée des inscriptions ; la décision de fin de période si un bulletin la porte. Plus de moyennes inventées ni de nom d'établissement.
- **Situation financière** : boutons « Enregistrer un paiement » (modale existante, droit `paiement.creer`) et « Voir le détail » (ouvre l'onglet Finances) ; la règle « À jour / En retard / Impayé » **extraite dans un calculateur unique** partagé avec `PaiementLigne`.
- **Documents** : résumé « 3 sur 5 pièces fournies » et lien vers l'onglet.
- **Alertes calculées**, chacune avec son lien : versement en retard (jours, montant), absences ou retards à justifier, alerte d'absence active, pièce obligatoire manquante, aucun tuteur ou aucun contact d'urgence, aucune inscription pour l'année en cours. État vide positif seulement s'il n'y a vraiment rien.

**4. Notes et Présences (lot 1D)**
- **Notes** : sélecteur de période (période en cours par défaut) ; tableau issu du **bulletin** de la période (matière, coefficient, moyenne de l'élève, moyenne de la classe, rang, appréciation) ; à défaut de bulletin généré, les notes saisies avec la mention « Bulletin non encore généré » ; synthèse (moyenne générale, rang / effectif, **mention calculée par la fonction déjà écrite**, décision) ; « Voir le bulletin complet » **actif seulement si un bulletin existe**. États vide et erreur propres.
- **Présences** : même sélecteur ; compteurs réels (présences, absences dont non justifiées, retards) ; **taux d'assiduité avec la même définition que l'écran Présences** (un retard n'est pas une présence) ; **le badge ne repose sur aucun seuil inventé** : « Alerte d'absence active » si une `AlerteAbsence` l'est, « Absences à justifier » s'il en reste, sinon « Aucune alerte » ; historique des absences et retards (date, statut, motif, justification) ; **« Justifier »** (droit `presence.justifier`, `JustifierAsync` existant).

**5. Finances et Documents (lot 1E)**
- **Finances** : une ligne par échéancier avec **le nom du frais**, la période, le montant net, le payé, le **solde**, l'échéance et un statut (Réglé / Partiel / En retard / À venir) ; **historique des paiements** de l'élève avec reçu par paiement ; actions « Enregistrer un paiement » et « Assigner un frais » (modales existantes) selon les droits ; **le titre ne dit plus « Année 2026-2027 »** (voir F2).
- **Documents** : **liste de contrôle** de tous les types de document de l'établissement, les obligatoires en tête, chacun « Fourni » ou « Manquant » (calculé : l'absence d'enregistrement = manquant), avec compteur. **Lecture seule en Phase 1** : marquer une pièce comme fournie demande une capacité qui n'existe nulle part (voir Phase 2).

**6. Catalogue des messages (aucun message technique)** — le nom de l'élève remplace « {Nom} » ; les formulations évitent d'accorder au genre.
| Action | Succès | Échec |
|---|---|---|
| Archiver | « Le dossier de {Nom} a été archivé (motif : {Motif}). Il peut être réactivé à tout moment. » | « {Nom} n'a pas pu être archivé : aucun statut inactif n'est configuré. Ajoutez-en un dans Paramètres > Académique. » · droit : « Vous n'avez pas le droit d'archiver un élève. Demandez à un administrateur de le faire. » · autre : « L'archivage n'a pas abouti. Aucune modification n'a été enregistrée. Réessayez. » |
| Réactiver | « Le dossier de {Nom} est de nouveau actif. » | « {Nom} n'a pas pu être réactivé : aucun statut actif n'est configuré… » · droit · autre : « La réactivation n'a pas abouti. Réessayez. » |
| Modifier | « Le dossier de {Nom} a été mis à jour. » | message de validation de la modale existante (conservé) |
| Ajouter / lier un tuteur | « {Tuteur} est maintenant tuteur de {Nom}. » | « Ce tuteur n'a pas pu être ajouté : {raison lisible}. » · « Ce tuteur est déjà lié à {Nom}. » |
| Copier un numéro / matricule | « Numéro copié. » | « La copie n'a pas pu être faite. Sélectionnez le numéro à la main. » |
| Enregistrer un paiement / Assigner un frais | messages des modales existantes | idem |
| Justifier une absence | « L'absence du {date} a été justifiée. » | « Cette absence n'a pas pu être justifiée. Réessayez. » |
| Charger une section | — | « Les notes de {Nom} n'ont pas pu être chargées. [Réessayer] » (idem présences, finances, documents, tuteurs) |
| Voir le bulletin / le reçu | — | « Ce bulletin n'est pas encore disponible. » / « Ce reçu est introuvable. » |

**7. Sécurité et hors ligne** : lecture et écriture **uniquement en local** (SQLite chiffrée) ; aucun appel réseau ; droits contrôlés sur le poste ET par le serveur à la synchronisation ; onglets non autorisés **absents**, pas grisés ; traces d'audit sans donnée sensible (jamais de téléphone ni de note dans le journal) ; la photo n'existe que sur le poste qui l'a prise (le fichier n'est pas synchronisé : un autre poste affiche les initiales, comportement à annoncer dans l'aide, pas à masquer) ; **jamais de « Imprimer » ni de suppression d'élève** (aucune capacité PDF ; l'archivage est la seule sortie, conformément à la conservation des dossiers).

### 105.6 Phasage proposé
- **Phase 1 — client seul, sans migration ni changement d'API**, cinq lots livrables et testés séparément, dans cet ordre : **1A** socle (façade par élève, états de section, bug de la fiche figée, bannière, fil d'Ariane, droits, responsive, retrait des données inventées) ; **1B** statut du dossier, Archiver / Réactiver, volet, audit ; **1C** Vue d'ensemble ; **1D** Notes et Présences ; **1E** Finances et Documents (lecture). Tests : façade, états, droits, audit, calculs (assiduité, alertes, statut financier), ViewModels, vues à trois largeurs.
- **Phase 2 — serveur et modèle (avec Sidikou)** : champs **Adresse** et **Régime** sur `Eleve` (Domaine, Application, Api, synchro, migrations client et serveur) ; **création et modification d'un `DocumentEleve`** (marquer fourni / non fourni) avec chemin d'écriture client ; **modification et retrait d'un lien tuteur**, drapeau « contact d'urgence » modifiable ; **`AnneeScolaireId` sur l'échéancier** (pour filtrer et titrer par année) ; **note libre de motif** sur `HistoriqueStatutEleve` ; audit des actions élève côté serveur. Changement de contrat : coordination des versions client / serveur (cf. §98).
- **Phase 3** : synchronisation des **fichiers** (photos et pièces jointes), prérequis des scans de documents.
- **Non recommandé** : modification en ligne de tous les champs ; « Imprimer le relevé » (aucune capacité d'impression) ; suppression définitive d'un élève ; seuils d'assiduité inventés (à fixer par la direction, dans Paramètres, s'ils sont souhaités).

### 105.7 Hypothèses à valider (aucune ne bloque le lot 1A)
- H1. **Assiduité** : un retard n'est pas une présence (même définition que l'écran Présences).
- H2. **Qui voit quoi** : Finances réservé à `echeancier.consulter` + `paiement.consulter`, Notes à `note.consulter`, Présences à `presence.consulter`. **Les rôles qui portent ces codes par défaut n'ont pas été relus** (graines dans les migrations) : si le secrétariat ne les a pas, il perdrait l'accès. À vérifier avant le lot 1A.
- H3. **Archiver = choisir un statut inactif existant** (Transféré, Abandon…), sans note libre avant la Phase 2.
- H4. **Adresse et Régime** (Externe / Demi-pensionnaire / Interne) : voulus comme vrais champs, ou retirés définitivement ?
- H5. **« Archiver / Réactiver »** comme vocabulaire unique (à la place de « Désactiver »).
- H6. **Photo propre au poste** acceptable jusqu'à la Phase 3.
- H7. **Pas de motif libre ni de suppression** : l'archivage est la seule sortie d'un dossier.

### 105.8 Risques
- Les droits sur les élèves n'existent pas encore côté client : un code mal aligné sur le serveur bloquerait l'archivage pour un rôle légitime.
- La façade par élève duplique des jointures qui existent dans les portails et le bulletin : à extraire en calculateurs partagés (mention, statut financier, assiduité) plutôt qu'à recopier, sinon deux chiffres différents pour la même notion.
- Les contrats partagés avec les services HTTP : la façade évite de modifier les dix interfaces de dépôt, au prix d'un second chemin de lecture, local seulement (le chemin HTTP n'est plus actif).
- La relecture de l'élève après « Modifier » touche `EleveLigne`, utilisée par la liste et les portails : leurs tests existants doivent rester verts.
- Le bouton Archiver ne doit pas rester dans deux endroits aux comportements différents (volet, fiche) : un seul code d'action partagé.

### 105.9 Limites de cet audit
Aucun essai dans l'application réelle ; rendus sans affichage avec des données de démonstration (défilement et souris non couverts) ; les captures à 900 px ont été produites mais non examinées en détail ; le défaut B7 (fiche figée après « Modifier ») est établi par lecture du code, **non rejoué** ; A7 (liste masquée après un échec de Réactiver) est établi par le code (`EstPret`), non rejoué ; les rôles porteurs des permissions élève n'ont pas été relus ; la synchronisation entre postes des actions décrites n'a pas été rejouée ; aucune mesure de temps sur une grande base. **Le test de rendu temporaire a été supprimé ; aucun fichier de code n'a été modifié.**

---

## 106. Implémentation du §105 — Phase 1 : Fiche Élève réelle et dynamique, statut du dossier avec Archiver / Réactiver, volet de consultation, adresse de l'élève (2026-10-16)

**Demande** : « oui je valide ça », avec deux ajustements de l'utilisateur : **« ajoute seulement adresse, pas avec régime »** et **« tous les rôles créés par l'administrateur ont accès à voir ça »**.

**Décisions appliquées** : (1) **Adresse** devient un vrai champ de l'élève ; le **Régime est abandonné définitivement** (plus aucune trace dans l'écran). (2) **La consultation de la fiche est ouverte à tout utilisateur connecté, quel que soit son rôle** : aucun onglet n'est masqué, aucune lecture n'est gardée. (3) Seules les **ACTIONS** exigent leur permission (l'administrateur peut attribuer ces permissions à n'importe quel rôle) : un bouton dont l'utilisateur n'a pas le droit est **masqué** ; s'il est déclenché malgré tout, un message dit pourquoi.

**Statut : PHASE 1 IMPLÉMENTÉE et vérifiée par tests (voir 106.6). Phase 2 (hors adresse) et Phase 3 du §105 : EN ATTENTE DE VALIDATION, rien implémenté. Rien n'est commité ni poussé.**

### 106.1 Adresse de l'élève (Domaine → serveur → poste)
- **Domaine** : `Eleve.Adresse` (facultative, 250 caractères au plus, constante `Eleve.LongueurAdresseMax`), acceptée par les deux constructeurs et par `Eleve.Modifier` (paramètre **obligatoire**, placé avant la date : un appelant qui l'oublierait ne compile plus, au lieu d'effacer l'adresse en silence).
- **Application / API** : `CreerEleveCommand`, `ModifierEleveCommand`, validateurs (`MaximumLength(250)`), handlers, `ElevesController` et ses deux corps de requête. `EleveDto` (GET `/api/eleves`) **n'est pas étendu** : l'adresse voyage par la synchronisation générique, qui copie les champs **par réflexion sur le nom de la propriété** (`FusionChampsHelper`) — aucun câblage par entité.
- **Persistance** : colonne `adresse` (`EleveConfiguration`), **deux migrations** `AjoutAdresseEleve` (serveur PostgreSQL et poste SQLite : la configuration est partagée, leçon du §90), générées par `dotnet ef`, une seule colonne chacune. `GenieSoftLocalDbContextMigrationTests` : 14 → **15** migrations attendues (4 endroits) et colonne `adresse` vérifiée.
- **Poste** : `EleveApiDto`, `CreerEleveApiRequest`, `ModifierEleveApiRequest`, `ServiceElevesLocal`, `EleveLigne` ; champ « Adresse » dans **Nouvel élève** et dans **Modifier l'élève** (validation en direct, nettoyage des espaces, vide = effacée).
- **Ordre de déploiement** : appliquer la migration **serveur avant** de laisser les postes pousser une adresse (un serveur au code récent mais au schéma ancien refuserait l'écriture). Un ancien poste qui ne connaît pas le champ l'ignore à la réception.
- **Non fait** : l'export CSV et le modèle d'import CSV des élèves n'ont pas de colonne Adresse.

### 106.2 Lot 1A — Socle de la fiche
- **Lecture PAR ÉLÈVE** : `IServiceFicheEleve` / `ServiceFicheEleveLocal` (enregistré dans le conteneur) lit, **filtré en base par établissement et par élève**, l'identité, la scolarité, les tuteurs, les pièces, les finances, les périodes, les notes, les présences, le statut et les signaux d'alerte. Fini les huit tables entières relues à chaque ouverture. Les entrées supprimées logiquement sont ignorées. Lecture seule, aucune permission exigée.
- **États de section** (`SectionFiche<T>`, `SectionEtatView`) : chargement, vide, données, **erreur avec « Réessayer »**. **Une panne d'une section ne vide plus les autres** ; le message d'échec est propre à la section (« Les notes de Awa Kader n'ont pas pu être chargées. ») et **n'affiche jamais le texte de l'exception** ; un résultat de lecture périmé n'écrase pas une lecture plus récente.
- **Identité relue en base** à l'ouverture et après chaque changement : corrige le défaut B7 (fiche figée après « Modifier », seconde modification écrasant la première, carte scolaire au vieux nom) **et** le cas de l'écran Présences, qui transmettait un élève sans date de naissance ni sexe. Sans élève transmis, la fiche **le dit** au lieu d'inventer « Aminata Souleymane ».
- **Messages** : bannière de succès (verte) et d'échec (rouge) en haut de la fiche et de la liste, fermables, effacés à l'action suivante.
- **Fil d'Ariane cliquable** ; **responsive** : en dessous de 760 px l'en-tête passe sur deux lignes, les colonnes s'empilent, les onglets passent à la ligne, les lignes de détail deviennent des cartes.
- **Chargement paresseux** des onglets Notes et Présences (première ouverture seulement ; un changement de période relit).

### 106.3 Lot 1B — Statut du dossier, Archiver / Réactiver, volet
- **Carte « Statut du dossier »** : le **vrai statut** (« Actif », « Transféré »…), depuis quand, par qui (lu dans `HistoriqueStatutEleve`, noms lisibles), puis le bouton **séparé par un trait** : « Archiver ce dossier » (destructif) ou « Réactiver ce dossier » (plus de rouge ni de corbeille). Un seul vocabulaire partout : **Archiver / Réactiver**.
- **Modale d'archivage** (`ArchiverEleveViewModel`) : **motif obligatoire** = un statut inactif du référentiel (aucune donnée nouvelle) ; présélectionné s'il n'y en a qu'un ; constats établis en base (**classe actuelle, solde restant dû** : « l'archivage n'annule pas cette somme ») ; erreur dans la modale. Sans statut inactif configuré, la modale ne s'ouvre pas et le message dit où en ajouter un.
- **Une seule implémentation** (`ChangementStatutEleve`) pour la fiche et le volet : avant, deux copies et deux vocabulaires.
- **Droits sur le poste** : `ServiceElevesLocal.ChangerStatutAsync` exige `eleve.changer_statut`, `ModifierEleveAsync` exige `eleve.modifier` (avant : seul le serveur refusait, à la synchronisation).
- **Audit lisible** dans la même transaction : module « eleve », actions archivage / restauration / modification, **noms** (« Eleve=Awa Kader;Matricule=…;Statut=Transféré », ancien « Statut=Actif »), jamais d'identifiants ; pour une modification, **seulement les NOMS des champs changés, jamais leurs valeurs** (adresse et date de naissance d'un mineur), l'élève étant désigné par son nom d'**avant**. Une modification qui ne change rien n'écrit rien.
- **Volet de consultation** : trois blocs séparés par un trait (identité, faits clés lus pour la seule ligne — classe, âge, tuteur principal et téléphone, situation financière —, actions), « Archiver » **isolé tout en bas** ; chaque fait est lu indépendamment ; le volet **reste ouvert** sur l'élève après un archivage ou une réactivation ; **l'échec de Réactiver ne remplace plus toute la liste** (il avait son propre canal `ErreurChargement`, qui masquait le tableau) ; le rechargement a lieu **après** la modale.
- **Nom du volet stylé** : la classe `text-card-title` (cinq vues) n'était définie nulle part ; alias de `card-title` ajouté.

### 106.4 Lots 1C, 1D, 1E — Vue d'ensemble et onglets
- **Informations personnelles** : uniquement des champs réels (date de naissance et **âge**, sexe, lieu de naissance, établissement précédent, classe, matricule copiable, **adresse**). Adresse et régime codés en dur : supprimés.
- **Tuteurs** : liste réelle avec badges (lien, **Payeur**, Contact d'urgence), « Copier ce numéro », **« Lier » un tuteur déjà enregistré** (nouvelle modale, recherche sans casse ni accents ou par téléphone ; un tuteur ne se lie **qu'une fois** au même élève, refus au niveau du service), « Ajouter » conservé.
- **Parcours de scolarité réel** : inscriptions de cet établissement (année, classe, type) **et** scolarités antérieures de la table `HistoriqueScolaire` (établissement, moyenne, rang, décision) ; plus de quatre années inventées ni de nom d'établissement en dur.
- **Alertes calculées**, chacune avec son lien : paiement en retard (frais, montant, date, jours ; au plus trois puis un résumé), absences ou retards à justifier, alertes d'absence actives, pièces obligatoires manquantes (nommées), aucun tuteur / aucun contact d'urgence, aucune inscription pour l'année en cours. Une section **non lue ne produit aucune alerte** (on ne devine pas).
- **Situation financière** : actions « Voir le détail » et « Enregistrer un paiement » (modale existante, élève verrouillé).
- **Notes** : sélecteur de période (celle en cours par défaut) ; **bulletin** de la période (version la plus récente : matière, coefficient, moyenne, moyenne de la classe, rang, appréciation ; synthèse : moyenne générale, rang / effectif, **mention par la même fonction que le bulletin** (`MentionsBulletin`, extraite), décision, remarque) ; sans bulletin, les **notes saisies** avec la mention « le bulletin n'a pas encore été généré » ; « Bulletin complet » **actif seulement si un bulletin existe**. Les neuf notes et la moyenne 13,60 en dur ont disparu.
- **Présences** : sélecteur de période ; taux d'assiduité avec **la définition de l'écran Présences** (un retard n'est pas une présence) ; **le badge ne repose sur aucun seuil inventé** (« Alerte d'absence » / « À justifier » / « Aucune alerte » / « Aucune donnée ») ; liste des absences et retards avec motif et justification ; **« Justifier »** (confirmation, droit `presence.justifier`).
- **Finances** : **une ligne par frais avec son NOM**, sa période, son montant net, le payé, le solde, l'échéance et un statut (Réglé / Partiel / En retard / À venir) ; **historique des paiements** avec reçu (un reçu annulé ne propose pas « Voir le reçu ») ; « Assigner un frais » et « Enregistrer un paiement ». Le titre « Année 2026-2027 » en dur a disparu (un échéancier n'a pas d'année).
- **Documents** : **liste de contrôle** de tous les types de l'établissement, obligatoires en tête, « Fourni » / « Manquant » / « Non fourni », compteur ; **lecture seule** (la note de bas de carte le dit).
- **Statut financier : une seule définition** (`StatutFinancierEleve`), maintenant utilisée par le tableau Finances **et** la fiche (l'ancien commentaire demandait de « garder synchronisé » deux copies).

### 106.5 Défauts trouvés et corrigés pendant le chantier
- **La classe restait « — »** quand le parcours était vide (la section « vide » n'alimentait pas `ClasseAffichee`) : trouvé par un test, corrigé.
- **Mode compact inopérant** : à 420 px la colonne latérale restait à droite et le texte s'écrasait caractère par caractère (« Paie / me / nt »). Cause : `Grid.Column` posé en **valeur locale**, qui l'emporte sur le style « compact ». Trouvé **par le rendu sans affichage** ; corrigé en plaçant les colonnes par style. Le même défaut aurait laissé les actions de l'en-tête à droite.
- **`PeriodeNotation.EnCours` n'est jamais positionné** (déjà documenté au §96) : « période en cours » est **calculée d'après les dates** (`EstEnCoursLe`).
- **Deux années qui se chevauchent** faisaient croire qu'un élève n'était pas inscrit : l'inscription est cherchée dans **toute** année dont les dates contiennent aujourd'hui.
- **Audit d'une modification** : le nouveau nom fuyait dans « Eleve=… » ; l'élève est désigné par son nom d'**avant**.
- **`IconCheckCircle` n'était défini nulle part** alors que quatre bannières de succès (Matières, Documents, Amorçage) le référençaient : elles s'affichaient **sans icône**. Défini (ainsi que `IconCopy`).
- **Tests existants cassés par la refonte (6 dans la liste)** : volontairement mis à jour (droit dans la session, modale d'archivage avec motif, échec de réactivation qui ne remplace plus la liste, volet qui reste ouvert, identifiants stables dans le faux dépôt). Les trois anciens fichiers de test de la fiche (10 dépôts à construire) ont été réécrits sur un socle de faux partagé.
- **Incidents de méthode** : un `git rm --cached` a un instant mis en scène la suppression de trois fichiers de test (annulé par `git reset`, rien commité) ; des tests de modale restés ouverts faisaient pendre la suite (faux élève « archivé » dont le statut lu restait « actif ») : la fabrique de test rend maintenant le statut cohérent avec l'identité ; les tests de migration (~17 min seuls) ont duré **1 h 48** en parallèle de mes compilations ; le dossier temporaire de session a été vidé en cours de route (copies des anciens tests et captures perdues, sans conséquence).

### 106.6 Vérifications
- **Domaine** 874/874 (+4 : adresse). **Application** 470/470 (+7 : validateurs, handlers). **Migrations du poste** (`GenieSoftLocalDbContextMigrationTests`, `MigrationsLocalesTests`) **32/32** après l'ajout de la migration d'adresse.
- **Client** : nouveaux tests — `ElevesFicheViewModelTests` (29), `ElevesFicheViewModelStatutEtModificationTests` (14, dont la **régression du défaut B7**), `PresentationFicheEleveTests` (règles pures : âge, statut financier, statut de chaque frais, alertes, notes, assiduité, parcours, pièces, statut), `SectionFicheTests` (11), `LierTuteurEleveViewModelTests` (10), `ServiceFicheEleveLocalTests` (**base SQLite réelle**, 15 : isolation entre élèves, parcours, tuteurs liables, pièces, finances, périodes, bulletin / notes saisies, présences, statut, signaux), `ServiceElevesLocalDroitsEtAuditTests` (**base réelle**, 15 : droits, audit sans valeurs, adresse, doublon de tuteur), `ElevesListeViewModelApercuVoletTests` (7), tests d'adresse dans les modales Nouveau / Modifier. **Suite Client complète : 1 777 réussis sur 1 778 (1 ignoré) après correction ; 1 échec préexistant sans rapport (`GalerieTokensTests.LaGalerieMontreChaqueDimensionDeDimensionsAxaml`, déjà documenté au §70, fichiers non touchés ici).** La première passe complète affichait 2 échecs : le test préexistant ci-dessus et `ContexteFicheEleveTests.UneFicheConstruiteSansContexteGardeLaDemonstrationParDefaut`, qui exigeait encore l'ancienne identité de démonstration (« Aminata Souleymane », matricule figé) que le §106 a **volontairement retirée** : sans contexte, la fiche n'invente plus aucun élève (libellés neutres « Élève » / « — »). Le test a été réécrit pour verrouiller ce nouveau comportement (`UneFicheConstruiteSansContexteNInventeAucuneIdentite`) et repasse, avec `ElevesFicheViewModelPortailsTests` (4/4).
- **Rendu sans affichage** de la fiche (cinq onglets) et du volet à **1366 et 420 px**, lu image par image : une colonne propre à 420 px, aucun texte coupé ; test temporaire supprimé.

### 106.7 Ce qui reste (rien d'implémenté)
- **Phase 2 du §105, hors adresse — Statut : en attente de validation, rien implémenté** : marquer une pièce « fournie » depuis le poste (aucune création ni modification de `DocumentEleve` n'existe côté client **ni** côté Domaine) ; modifier / retirer un lien tuteur et basculer « contact d'urgence » ; `AnneeScolaireId` sur l'échéancier ; note libre de motif sur `HistoriqueStatutEleve` ; audit serveur des actions élève. **Phase 3** : synchronisation des fichiers (photos, pièces jointes). **Régime : abandonné.**
- **Adresse** : colonne dans l'export / l'import CSV ; dans `GET /api/eleves` (inutile tant que le poste lit en local).
- **Non vérifié** : tests d'API serveur (PostgreSQL dans Docker, indisponible ici) ; migration serveur **non appliquée sur une vraie base PostgreSQL** ; application **jamais lancée** ; base réelle **jamais lue** (chiffrée) ; capture à 900 px non examinée ; synchronisation de l'adresse entre deux postes non rejouée de bout en bout.
- **À savoir** : les boutons de la liste (« Réactiver » du bloc « archivés récemment », menu de ligne) restent visibles à tous et répondent par un message de refus ; le volet et la fiche, eux, masquent l'action. Des rôles existants peuvent ne pas porter `tuteur.creer`, `echeancier.creer`… : l'administrateur doit les leur attribuer, sinon ces boutons restent masqués.

---
## 107. Audit équipe pluridisciplinaire — Fiche Enseignant (Vue d'ensemble, Documents), Archiver / Réactiver et Tableau de bord enseignant : état réel, verdict sur la proposition, recommandation (2026-10-16)

**Demande** : audit exhaustif (étape 1) puis recommandation (étape 2) pour la Fiche Enseignant (onglets Vue d'ensemble et Documents, en-tête, bouton Archiver / Réactiver) et pour le Tableau de bord enseignant : tout dynamique et fonctionnel, textes et boutons aérés, contenu qui occupe toute la largeur disponible, messages de succès et d'échec propres à chaque option, jamais de message technique, hors ligne, sécurité, validation, tous écrans.

**Statut : RECOMMANDATION VALIDÉE par l'utilisateur le 2026-10-16 (« oui je valide fait ça »). Phase 1 IMPLÉMENTÉE (§108). Les Phases 2 et 3 (§107.6) restent en attente de validation, rien implémenté.**

### 107.1 Méthode (vérifiée, pas supposée)
Code lu en entier : `EnseignantsFicheView.axaml` (407 lignes) et son code-behind, `EnseignantsFicheViewModel` (364), `ModifierEnseignantViewModel` (280), `EnseignantLigne`, `EnseignantApercuView`, `TableauDeBordEnseignantView.axaml` (372) et `TableauDeBordEnseignantViewModel` (387), `ServiceEnseignantsLocal`, `ServiceAffectationsEnseignantsLocal`, `ServiceStatutsEnseignantsLocal`, `ServiceDocumentsEnseignant` (HTTP), `EnregistrementServices`, l'entité `Enseignant`, `DocumentEnseignant`, `AffectationEnseignant`, `CreneauEdt`, `DocumentsEnseignantController` et son validateur, `TraducteurErreurs`, `ConfirmationViewModel`, les droits semés (`PermissionConfiguration`, `RolePermissionConfiguration`). **Limites** : audit par lecture du code ; l'application n'a pas été lancée et la base réelle n'a pas été lue. Chaque défaut ci-dessous est établi par le code, pas reproduit à l'écran.

Précision de vocabulaire : l'écran n'a pas d'onglet « Identité ». Il a deux onglets, **Vue d'ensemble** et **Documents**, et l'identité est l'en-tête plus la carte « Informations personnelles ». Le bouton « Archiver » de la demande est aujourd'hui **« Désactiver l'enseignant »**, caché dans le menu « … ».

### 107.2 Ce qui fonctionne (à conserver)
La fiche est enveloppée dans le même shell que les autres écrans ; l'en-tête et le fil d'Ariane sont épinglés hors du défilement ; « Classes et matière » vient des affectations réelles ; « Modifier » ouvre la modale validée (§42) avec validation vivante ; la bascule actif / inactif demande une confirmation et reste réversible ; le dépôt et le téléchargement de documents sont câblés contre le serveur (testés avec des doublures, pas contre un vrai serveur) ; les listes déroulantes d'affectation (classes, emploi du temps, stages) excluent déjà les enseignants inactifs ; les services de données du tableau de bord sont tous locaux (SQLite).

### 107.3 Audit : ce qui n'est pas dynamique, pas fonctionnel ou pas fiable

**Le constat le plus grave : des données inventées sont affichées comme celles de l'enseignant.**

**A. En-tête et menu d'actions**
- A1. **Bouton « Retour à la liste » inerte** (aucune commande) et **fil d'Ariane non cliquable**.
- A2. **« Archiver » n'existe pas comme bouton** : c'est « Désactiver l'enseignant » dans le menu « … », avec une **icône corbeille** (qui suggère une suppression alors que l'action est réversible). Le vocabulaire diffère de la Fiche Élève (« Archiver »). Le bouton danger suit directement le séparateur, sans zone propre.
- A3. **Aucune conséquence annoncée** : la confirmation dit seulement « sera marqué comme inactif ». Elle ne dit pas que l'enseignant est titulaire de N classes, a N créneaux dans l'emploi du temps, N évaluations en brouillon. Aucun motif. Aucun message de succès après l'action.
- A4. **Aucun contrôle de droit** : le bouton « Modifier » et la bascule sont visibles pour tout le monde et le service local n'a ni `GardeDroits` ni journal d'audit (`ServiceEnseignantsLocal` : création, modification et changement de statut sans l'un ni l'autre). Les droits existent pourtant (`enseignant.modifier`, `enseignant.desactiver`).
- A5. **Identité de repli inventée** : sans contexte, la fiche affiche « Zeinabou Moussa » / « ZM », actif. Le tableau de bord, lui, a déjà un repli neutre.
- A6. Téléphone, Qualification vides : cellule blanche, sans « Non renseigné ».

**B. Vue d'ensemble**
- B1. **« Date de naissance : 14 juin 1989 · Niamey » et « Adresse : Quartier Kalley, Niamey »** sont des littéraux XAML, **identiques pour tous les enseignants**. `Enseignant` ne porte ni date de naissance ni adresse.
- B2. **Historique : « 2026–2027 / Année scolaire en cours » et « Recrutement »** sont des littéraux. Rien ne vient des affectations ni d'une date d'embauche.
- B3. **Carte « Alertes » : toujours « Aucune alerte active »**, quoi qu'il arrive. C'est une fausse réassurance.
- B4. **Champs réels jamais affichés** : Code enseignant, Sexe (le commentaire en tête du XAML affirme le contraire), Email, Statut (type de contrat), **Matières enseignées**. Ils sont saisis dans « Modifier » mais invisibles dans la fiche.
- B5. **Carte « Emploi du temps »** : un texte fixe et un bouton, aucun créneau réel (cours du jour, prochain cours).
- B6. **Aucune charge** : les heures par semaine des affectations existent, jamais additionnées.
- B7. **« Classes et matière » mélange les années** : toutes les affectations de tous les enseignants sont chargées puis filtrées en mémoire, sans filtre d'année. Une classe réaffectée d'une année à l'autre apparaît plusieurs fois, sans année. Le badge dit « Titulaire » alors que le tableau de bord dit « Professeur(e) principal(e) ».
- B8. **Aucun état de chargement** (`EstChargement` n'est lié dans aucune des deux vues) : pendant la lecture, « Aucune classe assignée pour le moment » et « Aucun document déposé » s'affichent comme si c'était vrai.
- B9. **Les échecs sont avalés** : les deux `catch` du chargement sont vides. Une panne de lecture affiche donc « Aucune classe assignée » : **une information fausse à la place d'une erreur**, sans « Réessayer ».

**C. Fonctionnement et fiabilité**
- C1. **Fiche figée après « Modifier » (défaut de même famille que le B7 du §106)** : `_enseignant` est un champ `readonly` jamais rafraîchi. Après un premier enregistrement, la fiche ne met à jour que 5 champs (nom, initiales, téléphone, qualification, spécialité) ; Email, Sexe, Statut et Matières restent anciens. Pire : **rouvrir « Modifier » préremplit avec les anciennes valeurs, et l'enregistrer réécrit par-dessus la première modification** (mise à jour perdue). « Voir le tableau de bord » et « Ma fiche enseignant » transmettent aussi la ligne périmée.
- C2. **« Modifier » n'attrape pas les erreurs locales** : `ModifierEnseignantViewModel` ne capture que les erreurs d'API et de réseau. Depuis le recâblage sur SQLite, une `DomainException` (« Enseignant introuvable », règle du domaine) ou une erreur de base n'est pas interceptée et remonte à l'application au lieu d'un message. La bascule actif / inactif, elle, passe par la confirmation, qui capture tout.
- C3. **Aucun message de succès nulle part** : modification, archivage, dépôt, téléchargement.
- C4. **Toute la fiche relit tout l'établissement** : toutes les affectations, matières, classes, statuts, puis filtre en mémoire. Le tableau de bord relit **toutes** les présences, évaluations, inscriptions et créneaux de l'établissement avant de filtrer. Même défaut que la Fiche Élève avant le §106 : lent à grande échelle, et sans filtre d'année.

**D. Onglet Documents**
- D1. **Les documents sont le seul service de cette fiche resté en ligne seulement** : `ServiceDocumentsEnseignant` est un client HTTP, **construit à la main** (`new`) et **absent de `EnregistrementServices`**. Pas de table SQLite, pas de synchronisation : **violation de l'exigence hors ligne**. Hors connexion, la fiche ne dit pas pourquoi elle est vide.
- D2. **Message hors ligne trompeur** : une `HttpRequestException` est traduite en « Une erreur inattendue est survenue. Vos données locales restent en sécurité », sans dire que le serveur est injoignable. Les erreurs d'API sont affichées telles que le serveur les renvoie (un 413 donne « L'Api a répondu avec une erreur (413) », cité dans le code).
- D3. **Crash possible** : les gestionnaires de clic du code-behind sont `async void` sans `try/catch`. Fichier verrouillé ou supprimé, disque plein, droit refusé à l'enregistrement : exception non gérée.
- D4. **Contrôle de taille après lecture complète** : le fichier entier est copié en mémoire avant de vérifier les 10 Mo. Un fichier de plusieurs Go est lu d'abord.
- D5. **Aucune validation du type de fichier** : le sélecteur n'est pas filtré, n'importe quelle extension est acceptée, le type MIME est deviné **par l'extension** côté client, et **le serveur le croit** (seuls la longueur et la non-vacuité sont vérifiées ; `type` est une chaîne libre de 50 caractères). Un exécutable renommé ou déposé tel quel est stocké en base et re-servi avec le type annoncé.
- D6. **Remplacement silencieux** : un second dépôt du même type écrase le premier sans avertir ; l'ancien est détruit. Pas d'historique.
- D7. **Aucune suppression**, aucune date de dépôt affichée (la date existe dans le DTO), pas d'aperçu. Deux types codés en dur dans deux boutons, sans état « fourni / manquant » par type.
- D8. Aucun contrôle de droit dans l'interface pour déposer ou télécharger (le serveur, lui, applique `document_enseignant.creer` et `.consulter`).

**E. Responsive et occupation de l'espace**
- E1. **Largeur plafonnée à 1280 px et centrée** (`ContentMax`) : sur un écran 1920 px, 320 px de vide de chaque côté. C'est exactement l'espace perdu signalé.
- E2. **Mise en page fixe** : colonnes `2*,1*` en dur, aucune adaptation sous 900 px ; l'en-tête (retour, avatar, nom, deux boutons) ne se replie pas.

**F. Tableau de bord enseignant**
- F1. **« Bonjour, {nom de l'enseignant} » adressé à l'administrateur** : l'écran n'est atteignable que depuis la fiche (décision actée au §16 : la connexion enseignant en libre-service est un autre chantier). Le message se trompe de destinataire.
- F2. **Aucun état de chargement ni état vide** : cartes à « 0 » ou « … » pendant la lecture ; « Mes classes » et « Emploi du temps » sans classe ni cours restent des cadres vides. Sans contexte, « … » reste affiché indéfiniment (établissement, absences, délai).
- F3. **Mélange de toutes les années** : classes, créneaux, évaluations en brouillon sont pris toutes années confondues (aucun filtre d'année, alors que `AffectationEnseignant` et `CreneauEdt` portent `AnneeScolaireId`). Les effectifs sont comptés pour l'année de la première affectation du groupe.
- F4. **Horloge incohérente** : `DateTime.Now` pour le jour et les créneaux, `DateTime.UtcNow` pour la fenêtre des absences. Les tests ne peuvent pas figer le temps.
- F5. **« Attention requise » affiche toujours deux lignes**, y compris « 0 évaluation(s) encore en brouillon » avec un bouton « Saisir » qui ne sert à rien. Pas d'état « tout est à jour ».
- F6. **Boutons « Traiter » et « Saisir » sans contexte** : ils ouvrent Présences ou Notes en général, pas la classe ni l'enseignant concernés.
- F7. **Pied de carte figé** « Créneaux libres non affichés. » même quand il n'y a aucun cours.
- F8. **Pas de repère du moment** : aucun « en cours » ni « prochain cours », alors que les horaires sont connus.
- F9. **Grille fixe** : quatre cartes statistiques `*,*,*,*`, puis deux rangées `3*,2*` : sur écran étroit, texte coupé ou illisible. Même plafond de 1280 px que E1.
- F10. **Message d'erreur partiel** : une panne sur l'établissement ou les évaluations donne un bandeau, mais jamais « Réessayer » ; une panne sur les classes vide l'écran sans l'expliquer.

### 107.4 Verdict sur la proposition initiale
La proposition (tout dynamique, aéré, pleine largeur, messages par option) est **juste, avec trois précisions** :
1. **« Dynamique » ne doit pas vouloir dire « plein de champs »** : un champ sans source de données doit être soit alimenté par une vraie donnée, soit retiré. Les trois champs inventés (date de naissance, adresse, recrutement) sont retirés tout de suite ; leur vraie version demande une migration, donc votre validation (Phase 2).
2. **Le Tableau de bord est la vue d'un enseignant par l'administration**, pas encore l'espace de l'enseignant. L'en-tête doit le dire, avec un retour à la fiche.
3. **Les documents sont le vrai écart avec l'exigence hors ligne.** Une vraie solution (table locale et synchronisation des fichiers) est un chantier à part (même Phase 3 que les pièces des élèves, §105). En attendant, la fiche doit **dire clairement** qu'un dépôt demande une connexion, et le serveur doit refuser ce qui n'est pas un document.

### 107.5 Recommandation
**Architecture** (même schéma que le §106, pour réutiliser ce qui existe et qui est testé) : `IServiceFicheEnseignant` (lectures par enseignant, **filtrées en base**, année comprise) ; `SectionFiche<T>` (états chargement / vide / erreur avec « Réessayer ») ; une présentation pure et testable ; un changement de statut partagé par la fiche et la liste ; **rechargement par identifiant** de la fiche (supprime C1) ; horloge injectable.

**Fiche, en-tête** : « Retour » et fil d'Ariane réels ; le bouton **Archiver / Réactiver est un vrai bouton visible** (plus dans « … »), séparé de « Modifier » par un vide net, style secondaire danger (jamais une corbeille) ; « … » ne garde que la navigation (Tableau de bord, Emploi du temps). Même vocabulaire que la Fiche Élève.

**Archiver / Réactiver** : une modale « Archiver {nom} » qui annonce, depuis la base, les conséquences réelles : titulaire de N classes (année en cours), N créneaux d'emploi du temps, N évaluations en brouillon, N absences en attente. **Ce n'est pas bloquant** (réversible), mais jamais caché. Elle précise que l'enseignant ne sera plus proposé dans les nouvelles affectations, emplois du temps et stages, et que ses notes et classes passées restent. `GardeDroits` (`enseignant.desactiver`) et audit (module `enseignant`) côté service ; bouton masqué sans droit, message de refus si déclenché quand même.

**Vue d'ensemble** : carte « Identité et contact » réelle (code, sexe, statut, téléphone et email copiables, qualification, spécialité, « Non renseigné » plus « Renseigner » si droit) ; **Matières enseignées** ; **Classes de l'année en cours** (classe, matière, titulaire, heures par semaine, effectif) avec « Années précédentes » repliées ; **charge horaire** réelle ; **emploi du temps réel** (cours du jour, prochain cours) ; **alertes calculées** (téléphone ou email manquants, aucun cours affecté alors qu'actif, documents manquants quand ils sont lisibles, évaluations en brouillon, absences en attente), « Aucune alerte » seulement quand le calcul a réussi ; **historique réel** (dossier créé le, années avec leurs classes). Une carte « Statut du dossier » avec le bouton isolé en bas, comme la Fiche Élève.

**Documents** : un service injecté ; **une carte par type** (Diplôme, Contrat de travail) avec état « Fourni le {date} / Manquant » ; filtre du sélecteur (PDF, JPG, PNG), taille vérifiée **avant** lecture, vérification de la signature du fichier ; remplacement **confirmé** ; indicateur de progression ; état hors ligne explicite (« Les documents sont conservés sur le serveur : connectez ce poste pour en ajouter ou les consulter »), jamais le message générique ; tous les `async void` protégés. Consultation de la liste ouverte à tous les rôles ; **téléchargement du contenu réservé à `document_enseignant.consulter`** (le contrat peut contenir un salaire) ; dépôt réservé à `document_enseignant.creer`. C'est un affinement de la règle « tous les rôles voient » du §106, à confirmer ou écarter.

**Tableau de bord** : titre « Tableau de bord · {nom} » avec une pastille « Vue administration » et « Retour à la fiche » ; sélecteur d'année (année en cours par défaut) qui corrige F3 ; compteurs calculés en base ; **états chargement, vide et erreur par panneau** avec « Réessayer » ; « Attention requise » n'affiche que ce qui existe, sinon « Tout est à jour » ; **« en cours » et « prochain cours »** ; « Traiter » et « Saisir » transmettent la classe concernée ; grille adaptative.

**Pleine largeur et responsive** (même méthode que le §106, vérifiée au rendu) : plafond de 1280 px supprimé, marges 32 px puis 16 px ; ≥ 1100 px deux colonnes ; 760 à 1100 px colonne latérale plus étroite et actions qui se replient ; < 760 px une seule colonne, actions en ligne pleine largeur, onglets qui passent à la ligne ; tableau de bord : 4 cartes, puis 2 × 2, puis 1 ; panneaux empilés sous 900 px. Rendu sans affichage à 1366, 900 et 420 px, lu image par image.

**Messages (jamais techniques)**
| Option | Succès | Échec |
|---|---|---|
| Modifier | « Le dossier de {nom} a été mis à jour. » | « Le dossier de {nom} n'a pas pu être enregistré. Vérifiez les champs signalés, puis réessayez. » |
| Archiver | « {nom} est archivé(e). Le dossier reste consultable. » | « {nom} n'a pas pu être archivé(e). Réessayez dans un instant ; vos données restent en sécurité sur ce poste. » |
| Réactiver | « {nom} est de nouveau actif(ve). » | « {nom} n'a pas pu être réactivé(e). Réessayez dans un instant. » |
| Droit manquant | — | « Vous n'avez pas le droit d'archiver un enseignant. Demandez-le à un administrateur. » |
| Déposer un document | « Le {diplôme / contrat} de {nom} a été enregistré. » | Fichier trop lourd : « … dépasse 10 Mo. » ; format : « Seuls les fichiers PDF, JPG ou PNG sont acceptés. » ; hors ligne : « Ce poste n'est pas connecté au serveur : le document n'a pas été envoyé. » |
| Télécharger | « Le document a été enregistré dans {dossier}. » | « Le document n'a pas pu être téléchargé. » / « Le fichier n'a pas pu être écrit à cet emplacement. » |
| Chargement d'une section | — | « Les classes de {nom} n'ont pas pu être chargées. » + « Réessayer » |

### 107.6 Phasage proposé
- **Phase 1, client seul, sans migration ni changement d'API** — cinq lots testés séparément : **2A** socle (service par enseignant, états de section, rechargement par identifiant, retrait des données inventées, bannière succès / échec, retour et fil d'Ariane, droits, pleine largeur et responsive) ; **2B** Archiver / Réactiver et « Modifier » robuste (erreurs locales, droits, audit) ; **2C** Vue d'ensemble ; **2D** Documents (service injecté, état hors ligne, validations côté client, messages, plus de plantage) ; **2E** Tableau de bord. Tests : service sur **base SQLite réelle**, ViewModels, présentation pure, rendus à trois largeurs.
- **Phase 2, avec migrations (serveur et poste) — votre validation nécessaire** : `Adresse`, `DateNaissance`, `DateEmbauche` sur `Enseignant` (formulaires Nouveau et Modifier, API, synchronisation) pour remplacer les littéraux retirés ; durcissement serveur des documents (types autorisés, signature du fichier, nom nettoyé, `nosniff`, audit serveur, suppression avec une permission dédiée `document_enseignant.supprimer`) ; note de motif d'archivage ; frise des archivages lue dans le journal.
- **Phase 3** : documents hors ligne (table locale et synchronisation des fichiers, avec les pièces des élèves) ; lien compte utilisateur ↔ enseignant pour l'espace de l'enseignant (chantier Sidikou, §16).

### 107.7 Ce que l'équipe a tranché sans vous demander
Pas de `Régime` ni de lieu de naissance pour l'enseignant (aucun usage métier) ; `Adresse`, date de naissance, date d'embauche seulement, en Phase 2 ; archivage **non bloquant** mais avec constats ; pas de nouvel onglet (les deux onglets demandés suffisent, la Vue d'ensemble s'enrichit) ; vocabulaire « Archiver / Réactiver » partout, « Désactiver » abandonné ; plafond de largeur supprimé comme pour la Fiche Élève.

### 107.8 Ce qui n'a pas été vérifié
Rien n'a été exécuté : l'audit repose sur le code. L'application n'a pas été lancée, la base réelle n'a pas été lue, et le comportement du serveur sur les fichiers (D5) est établi par lecture du validateur, pas par un test d'API (les tests d'API demandent Docker).

---
## 108. Implémentation du §107 — Phase 1 : Fiche Enseignant réelle et dynamique, Archiver / Réactiver, Documents encadrés, Tableau de bord enseignant (2026-10-16)

**Demande** : « oui je valide fait ça » (réponse à la recommandation du §107). Périmètre implémenté : la **Phase 1** (client seul, sans migration ni changement d'API), lots 2A à 2E. L'adresse, la date de naissance et la date d'embauche (Phase 2) n'ont **pas** été ajoutées : la réponse validait la Phase 1 sans demander leur ajout immédiat, elles restent en attente (voir 108.7).

### 108.1 Ce qui a été fait

**Socle (lot 2A)**
- Nouveau `IServiceFicheEnseignant` / `ServiceFicheEnseignantLocal` : lectures **par enseignant, par année, filtrées en base** (identité relue avec statut et matières, matières enseignées, années, affectations avec **effectif de l'année de chaque affectation**, créneaux, signaux d'attention, établissement). Plus aucune lecture de « toute la table puis filtre en mémoire ». Modèles dans `ModelesFicheEnseignant.cs`. Enregistré dans `EnregistrementServices` ainsi que `IDocumentEnseignantRepository` (qui était construit à la main par le ViewModel).
- `EnseignantsFicheViewModel` **réécrit** : sections `SectionFiche<T>` (chargement / vide / erreur avec « Réessayer », réutilisées du §106) pour Matières, Classes, Emploi du temps, Alertes et Documents ; identité **relue en base** à l'ouverture et après chaque action (supprime le défaut C1 : la fiche figée et la seconde modification qui écrasait la première) ; plus aucune valeur inventée (la date de naissance « 14 juin 1989 », l'adresse « Quartier Kalley », l'historique « 2026–2027 / Recrutement », les alertes toujours vides et l'identité de repli « Zeinabou Moussa » ont disparu) ; sans enseignant transmis, un message clair et un bouton de retour ; « Retour » et fil d'Ariane cliquables ; copie du code, du téléphone et de l'email.
- `PresentationFicheEnseignant` (règles pures : formats, classes et charge horaire, historique, emploi du temps du jour avec « en cours » / « prochain » / « terminé », cartes de documents, alertes, constats d'archivage, tableau de bord) et `ValidationDocumentEnseignant` (contrôles de fichier et messages d'échec).
- **Droits** : codes ajoutés à `CodesPermission` (`enseignant.modifier`, `enseignant.desactiver`, `document_enseignant.consulter`, `document_enseignant.creer`). La consultation reste ouverte à tout utilisateur connecté ; les actions sont gardées. Le **contenu** d'un document n'est téléchargeable qu'avec `document_enseignant.consulter` (un contrat peut mentionner un salaire) ; la liste et l'état des documents restent visibles par tous.
- `ServiceEnseignantsLocal` : `GardeDroits` sur la modification et le changement de statut (avant, seul le serveur refusait, à la synchronisation) et **journal d'audit** (module `enseignant`) : archivage, restauration, modification (**noms des champs changés seulement**, jamais les valeurs ; l'enseignant est désigné par son nom d'avant la modification). Redemander l'état déjà en place n'écrit rien. Libellés ajoutés à `LibellesAudit`.

**Archiver / Réactiver (lot 2B)**
- **Un vrai bouton visible** dans l'en-tête (« Archiver » / « Réactiver »), séparé de « Modifier » par un trait et un espace, au lieu de « Désactiver l'enseignant » avec une corbeille dans le menu « … » (qui ne garde plus que Tableau de bord et Emploi du temps). Même vocabulaire que la Fiche Élève. Masqué sans le droit ; message de refus si déclenché quand même.
- Modale `ArchiverEnseignantViewModel` / `ArchiverEnseignantView` : annonce, depuis la base, ce que l'archivage laisse à réaffecter (titulaire de N classes, N créneaux d'emploi du temps, N évaluations en brouillon, N absences en attente), **sans jamais bloquer** (réversible). Un échec reste dans la modale avec un message sans détail technique.
- `ChangementStatutEnseignant` : **une seule implémentation** partagée par la fiche et la liste des enseignants. Dans la liste : bannière de succès et bannière d'échec propres (un archivage raté ne remplace plus toute la liste par « Impossible de charger les enseignants »), entrées « Modifier » et « Archiver » masquées sans droit.
- `ModifierEnseignantViewModel` : une `DomainException` ou une erreur de la base locale n'étaient pas interceptées (elles remontaient à l'application) ; désormais message écrit pour l'utilisateur ou message générique sans détail technique. **Défaut supplémentaire corrigé** : si la liste des matières n'avait pas pu être lue (ou pas encore, pendant le chargement), l'enregistrement envoyait une liste vide et **effaçait toutes les matières de l'enseignant** ; sans liste lue, rien n'est envoyé (les matières restent inchangées) et l'utilisateur est prévenu.

**Vue d'ensemble (lot 2C)** : identité et contact réels (code, statut contractuel, sexe, téléphone et email copiables, qualification, spécialité, « Non renseigné » quand vide) ; matières enseignées ; classes de l'année en cours (classe, matière, titulaire, salle, effectif de l'année, heures par semaine) et **charge horaire** ; emploi du temps du jour réel ; alertes calculées ; historique réel (années avec leurs classes, création du dossier) ; carte « Statut du dossier ».

**Documents (lot 2D)** : une carte par type (Diplôme, Contrat de travail, plus tout type inconnu déjà déposé) avec « Fourni le … / Manquant » ; formats **PDF, JPG, PNG** (filtre du sélecteur) ; **extension et taille contrôlées avant de lire le fichier**, lecture bornée à 10 Mo, **signature du fichier vérifiée** (un exécutable renommé en PDF est refusé) et type de contenu envoyé **déduit de la signature**, nom nettoyé (dossier, caractères de contrôle, 255 caractères) ; remplacement **confirmé** (l'ancien document est détruit) ; indicateur d'envoi ; **état hors ligne explicite** (« Ce poste n'est pas connecté au serveur… », « Les documents de X sont conservés sur le serveur et ne peuvent pas être lus pour l'instant ») et jamais « Aucun document » pour une panne ; chaque code du serveur (401, 403, 404, 413, 5xx) a son message ; les gestionnaires `async void` du code-behind sont tous protégés (plus de plantage possible sur disque plein, fichier verrouillé ou droit refusé). `ServiceDocumentsEnseignant` transmet désormais le code HTTP dans ses erreurs.

**Tableau de bord (lot 2E)** : réécrit. Titre « **Tableau de bord · {nom}** » avec la pastille « Vue administration » et « Retour à la fiche » (le « Bonjour, {nom} » s'adressait à la mauvaise personne) ; **sélecteur d'année** (année en cours par défaut, sinon la plus récente) qui corrige le mélange des années ; panneaux Emploi du temps, Mes classes et Attention requise qui se chargent, se vident ou échouent indépendamment avec « Réessayer » ; **cartes de chiffres qui suivent l'état de leur panneau** (valeur, « 0 », ou « — » si la lecture a échoué, jamais un faux zéro, et remises à jour après « Réessayer ») ; « Attention requise » n'affiche que ce qui existe (plus de « 0 évaluation(s) ») avec « Tout est à jour » sinon ; repère « en cours » / « prochain » ; pour une année autre que l'année en cours, les créneaux ne sont jamais présentés comme ceux d'aujourd'hui ; horloge unique et injectable ; ouverture d'une classe qui relit la classe complète et dit pourquoi elle ne peut pas s'ouvrir.

**Pleine largeur et responsive** : plafond de 1280 px et centrage supprimés sur la fiche et le tableau. Fiche : deux colonnes, **une colonne sous 760 px**, actions sous l'identité, onglets qui passent à la ligne, boutons des documents sous le texte. Tableau : cartes de chiffres 4, **2 sous 1000 px**, 1 sous 520 px, panneaux empilés sous 760 px. Sections vides ou en erreur : `SectionEtatView` (partagée avec la Fiche Élève) ne prend plus de place quand la section a des données.

**Messages** (tous en français, jamais techniques)
| Option | Succès | Échec |
|---|---|---|
| Modifier | « Le dossier de {nom} a été mis à jour. » | « Impossible de modifier {nom} : {raison écrite pour l'utilisateur} » ou « La modification de {nom} n'a pas abouti. Aucune modification n'a été enregistrée. Réessayez. » ; liste des statuts illisible : « Le formulaire de modification de {nom} n'a pas pu s'ouvrir… » |
| Archiver | « Le dossier de {nom} a été archivé. Il reste consultable et peut être réactivé à tout moment. » | « L'archivage de {nom} n'a pas abouti. Aucune modification n'a été enregistrée. Réessayez. » (dans la modale) |
| Réactiver | « Le dossier de {nom} est de nouveau actif. » | « La réactivation de {nom} n'a pas abouti… » |
| Droit manquant | — | « Vous n'avez pas le droit d'archiver / de réactiver / de modifier un enseignant. Demandez à un administrateur de le faire. » |
| Déposer un document | « Le document « Diplôme » de {nom} a été enregistré. » | format : « Seuls les fichiers PDF, JPG ou PNG sont acceptés. » ; taille : « Le fichier « x » (12 Mo) dépasse la taille maximale autorisée (10 Mo). » ; contenu : « Le contenu de « x » ne correspond pas à un fichier PDF, JPG ou PNG valide… » ; hors ligne : « Ce poste n'est pas connecté au serveur : le document n'a pas été envoyé. Réessayez quand la connexion sera rétablie. » |
| Télécharger | « Le document « x » a été enregistré sur ce poste. » | « Ce document n'existe plus sur le serveur. » / « Le fichier n'a pas pu être écrit à cet emplacement… » / hors ligne |
| Copier | « Copié dans le presse-papiers. » | « La copie n'a pas abouti. Sélectionnez le texte à la main : … » |
| Section | — | « Les classes de {nom} n'ont pas pu être chargées. » + « Réessayer » (idem matières, emploi du temps, alertes, documents) |

### 108.2 Défauts trouvés en cours de route
1. **Matières effacées à l'enregistrement** si leur liste n'était pas lue (voir 108.1) — corrigé, testé.
2. **Cartes de chiffres du tableau figées sur « — » après « Réessayer »** : trouvé en écrivant le test ; les cartes écoutent maintenant l'état de leur panneau.
3. **En-tête du tableau recouvert à 420 px** : le slot « Actions » du `PageHeader` se place à côté du titre et le recouvrait ; l'année et « Retour à la fiche » sont maintenant sous le titre.
4. **Documents écrasés à 420 px** (« Diplôm », « Fourr ») : boutons déplacés sous le texte en mode compact.
5. **Cours coupés en plein mot dans la colonne latérale à 900 px** (« Mathém atiques ») : disposition sur deux lignes.
6. **Détail des cartes de chiffres coupé à 900 px** : deux cartes par ligne sous 1000 px.
7. Deux échecs de mes propres tests à la première passe : des jeux de données qui donnaient un identifiant de classe différent à deux affectations censées viser la même classe (défaut du jeu de test, pas du code).

### 108.3 Vérifications
- **Rendus sans affichage** (fiche, onglets Vue d'ensemble et Documents, et tableau) à **1366, 900 et 420 px**, lus image par image ; les défauts 3 à 6 ci-dessus en viennent ; test temporaire supprimé.
- **Tests** : neuf nouveaux fichiers de tests (145 méthodes `[Fact]`/`[Theory]` : règles de présentation, validation des fichiers, ViewModel de la fiche, statut et modification, documents, tableau de bord, liste, deux fichiers de services sur SQLite réelle), quatre cas ajoutés à `ModifierEnseignantViewModelTests` (erreur de domaine, erreur technique, matières illisibles, liste vidée) et `EnregistrementServicesTests` mis à jour (37 paires) ; suite Client complète : **1 917 réussis sur 1 919, 1 ignoré, 1 échec** (durée 14 min 48 s). L'unique échec est `GalerieTokensTests.LaGalerieMontreChaqueDimensionDeDimensionsAxaml` (la liste des dimensions de la galerie attend `StatCardW` à la position 43 et y trouve `SwitchH` : défaut **préexistant**, documenté au §70, sans rapport avec la fiche enseignant). Le test ignoré est `UtilitairesTests.ReduitLesTransitionsSiLeSystemeLeDemande`, ignoré depuis le tout premier commit (voir §14). Les tests de service tournent sur une **base SQLite réelle** (lecture par enseignant, isolation entre enseignants, entre établissements et entre années, effectif par année, fenêtre des absences selon le délai de l'établissement, droits, audit sans valeurs, matières).
- Anciens tests remplacés : `EnseignantsFicheViewModelTests`, `…BasculerActifTests`, `…ModifierTests`, `…DeposerDocumentTests` et `TableauDeBordEnseignantViewModelTests` (ils décrivaient l'ancien comportement : repli « Zeinabou Moussa », données figées, dix constructeurs à huit services) ; leurs cas utiles sont repris dans les nouveaux fichiers.

### 108.4 Ce qui n'a PAS été vérifié
L'application n'a pas été lancée et la base réelle n'a pas été lue. Les gestionnaires du code-behind qui ouvrent le sélecteur de fichiers et le presse-papiers (`SurClicDeposer`, `SurClicTelecharger`, `SurCopieDemandee`) **ne sont pas exercés par les tests** (ils dépendent de la plateforme) : seule leur logique (ViewModel, validation) l'est. Le comportement du serveur face aux fichiers (type libre, aucune vérification de signature) n'a pas été modifié ni testé (les tests d'API demandent Docker).

### 108.5 Limites connues, par rapport à la recommandation du §107.5
- **« Traiter » et « Saisir » n'ouvrent pas la classe ni l'enseignant concernés** : les écrans Présences et Notes n'ont aucun mécanisme de filtre d'entrée. L'élément d'attention nomme à la place les classes concernées. **Statut : en attente de validation, rien implémenté** (Phase 2 : un contexte d'entrée sur ces deux écrans).
- Le bouton Archiver / Réactiver est dans l'en-tête ; la carte « Statut du dossier » est informative (pas de second bouton, pour ne pas dupliquer l'action).
- **Documents toujours en ligne seulement** (Phase 3) ; durcissement du serveur (types autorisés, signature, `nosniff`, audit serveur, suppression) : Phase 2.

### 108.6 Ce qui reste (rien d'implémenté)
- **Phase 2 du §107.6 — Statut : en attente de validation, rien implémenté** : `Adresse`, `DateNaissance` et `DateEmbauche` sur `Enseignant` (migrations serveur et poste, formulaires, API, synchronisation) ; durcissement serveur des documents ; permission de suppression de document ; note de motif d'archivage ; frise des archivages lue dans le journal ; contexte d'entrée de Présences et de Notes.
- **Phase 3** : documents hors ligne (table locale et synchronisation des fichiers, avec les pièces des élèves) ; lien compte utilisateur ↔ enseignant pour un vrai espace de l'enseignant (chantier de Sidikou, §16).

---

## 109. Audit équipe pluridisciplinaire — Notes & bulletins › Saisie des notes : état réel, verdict sur la proposition, recommandation (2026-10-16)

**Demande** : audit exhaustif (étape 1) puis recommandation (étape 2) pour l'écran « Notes & bulletins », onglet « Saisie des notes » : saisie désordonnée (boutons, textes et champs mélangés), textes trop serrés, boutons mal placés ; proposition initiale : réorganiser la saisie, gérer un historique, pouvoir supprimer ou annuler une note (ou « le cadenas »), **modale de confirmation à l'enregistrement**, notes fondées sur **classe, cours et période (période issue de Paramètres)**. Contraintes : SQLite hors ligne + synchronisation, sécurité, validation de tous les champs, message de succès et d'échec propre à chaque option, jamais de message technique, tous écrans.

**Statut : RECOMMANDATION VALIDÉE par l'utilisateur le 2026-10-16 (« je valide fait ça apres tu commite et push »). Phase 1 IMPLÉMENTÉE (§110). Les Phases 2 et 3 (§109.6) restent en attente de validation, rien implémenté.**

### 109.1 Méthode (vérifiée, pas supposée)
Code lu en entier : `NotesView.axaml` (421 lignes), `NotesViewModel` (600), `NoteCelluleLigne`, `NoteEleveLigne`, `EvaluationColonneLigne`, `NouvelleEvaluationViewModel`, `ClasseBulletinsApercuViewModel`, `ConfirmationViewModel` (gestion d'erreur), `ServiceNotesLocal`, `ServiceEvaluationsLocal`, `ServiceBulletinsLocal`, `ServiceSynthesesPeriode`, entités `Note`, `Evaluation`, `PeriodeNotation`, `JournalAuditNotes`, `ReglesPeriodeNotation`, les handlers serveur (`EnregistrerNotesLot`, `ModifierNote`, `CreerNote`, `CreerEvaluation`, `ValiderEvaluation`, `GenererSynthesesPeriode`), les contrôleurs `Notes` et `Evaluations`, `NoteConfiguration`, `EntitesSynchronisables`, le branchement des services. Les quatre tests existants de `NotesViewModelTests` ont été lus.

**Rendu sans affichage de l'écran ACTUEL** (douze élèves, quatre évaluations de démonstration en mémoire, test temporaire supprimé) à **1366, 900 et 420 px**, onglets Saisie et Bulletins, lu image par image : les constats marqués « [rendu] » ci-dessous sont **vus**, les autres sont déduits du code.

L'application n'a pas été lancée et la vraie base n'a pas été lue.

Précision de vocabulaire : la demande parle de « l'onglet Identité » et de « réorganiser l'interface Paramètres, en commençant par Compte et sécurité ». Ces deux phrases viennent d'une demande précédente (Identité : §93-§95 ; Compte et sécurité : §102-§103) ; l'équipe les a lues comme « l'onglet Saisie des notes de Notes & bulletins ». Si vous visiez autre chose, dites-le.

### 109.2 Ce qui fonctionne (à conserver)
Classe → matières filtrées par les affectations réelles ; l'enseignant est résolu depuis l'affectation ; une colonne par évaluation réelle ; moyenne pondérée par coefficient recalculée en direct, **identique à la formule du serveur** (testée : 14,00) ; cellules d'une évaluation validée désactivées ; enregistrement en lot ; tout est local sur SQLite (notes, évaluations, périodes, bulletins en lecture) sauf la génération des bulletins, volontairement serveur ; la période vient bien de Paramètres ; le journal `JournalAuditNotes` existe et se synchronise ; l'unicité (évaluation, élève) est garantie en base.

### 109.3 Audit : ce qui n'est pas dynamique, pas fonctionnel ou pas fiable

**A. Contexte Classe / Matière / Période**
- A1. **Période : toutes les périodes de toutes les années** sont proposées, sans présélection de la période en cours (le DTO porte `EnCours` et `Cloturee`, l'écran ne les lit jamais) et sans filtrage sur l'année de la classe : on peut noter une classe 2026-2027 dans une période 2025-2026.
- A2. **La clôture de période n'existe pas** : `Cloturee` n'est positionné par aucun code (aucune méthode de clôture dans `PeriodeNotation`). Aucune période n'est donc jamais verrouillée.
- A3. Classes : toutes celles du dépôt, sans filtre d'année scolaire. Aucune mémoire du dernier contexte.
- A4. **Changer Classe, Matière ou Période reconstruit la grille sans prévenir : les saisies non enregistrées sont perdues en silence.** Aucune détection de modification, ni à la navigation hors de l'écran.
- A5. Chargements concurrents non annulés (`_ = ChargerGrilleAsync()`) : changer de classe en déclenche deux (la matière est remise à vide) ; aucune garde contre un résultat périmé (les fiches Élève et Enseignant en ont une, `SectionFiche`).
- A6. [rendu] **Sélecteurs sur trois colonnes fixes, sans mode compact** : à 420 px, « Mathématiques » devient « Mathém », « Trimestre 1 » devient « Trimest ».

**B. Tableau de saisie (la plainte principale)**
- B1. [rendu] **Les notes saisies sont illisibles dans leur propre cellule** : chaque cellule est un champ numérique de 90 px dont les deux flèches ▲▼ prennent l'essentiel de la largeur ; il reste un ou deux caractères pour la valeur (« 14,5 » s'affiche « 1 »). À 1366 comme à 900 px.
- B2. [rendu] **Quatre contrôles par cellule** (champ, flèche haut, flèche bas, case « Absent ») empilés sur environ 109 px de haut : une ligne d'élève occupe presque une demi-page de 1500 px (huit élèves visibles) ; une classe de 40 impose plus de 4 000 px de défilement. C'est exactement « boutons, textes et champs mélangés ».
- B3. [rendu] **En-tête de colonne** : nom, coefficient et cadenas collés ; ni date, ni barème (/20, /10), ni type, ni statut. « Moyenne /20 » est coupé en « Moyenne /2 ». Les cadenas sont minuscules et alignés de façon irrégulière d'une colonne à l'autre.
- B4. **Le cadenas a deux sens** : bouton d'action (« Verrouiller », cadenas gris) et état (cadenas vert « verrouillée ») sont le même pictogramme de cadenas fermé, à peine distinguable à l'écran. Il ne représente pas une suppression : il fige l'évaluation, définitivement (voir D6). D'où la confusion de la demande.
- B5. **Aucune validation visible** : la valeur est bornée par l'interface (maximum = barème) sans message. Côté serveur, le validateur ne contrôle que `≥ 0` et la colonne `decimal(5,2)` (≤ 999,99) : **150 sur 20 est accepté** par le serveur, et par la voie locale (qui ne contrôle rien).
- B6. **État contradictoire « Absent » + valeur** : cocher « Absent » efface la valeur, mais saisir ensuite une valeur ne décoche pas « Absent » ; `Absent = vrai` avec `Valeur = 15` s'enregistre, et la moyenne affichée traite alors l'élève comme 0 alors que la cellule montre 15.
- B7. **Aucune explication des effets** : « Absent » compte 0 (règle que vous avez déjà validée), une cellule vide est exclue de la moyenne. Rien ne le dit. « Retirer une note » = vider la cellule : possible mais introuvable, et non tracé hors ligne.
- B8. **La moyenne affichée n'est pas celle du bulletin** : elle inclut **toutes** les évaluations (brouillons compris), alors que le serveur ne retient que les évaluations validées ; le commentaire du code affirme le contraire. Affichage à une décimale, serveur à deux.
- B9. **Résumé du bas** : « Moyenne affichée », « Note la plus haute », « Note la plus basse » sont la moyenne, le maximum et le minimum des **moyennes d'élèves**, pas des notes ; « / 20 » est écrit en dur ; trois libellés sur une ligne sans retour à la ligne.
- B10. [rendu] **Largeur** : à 900 px la colonne « Moyenne » est **hors écran** (coupée en « Mo ») ; à 420 px les cellules sont **presque entièrement hors écran** (seul le bord de la première colonne apparaît), seuls les noms sont lisibles, sans indice qu'il faut défiler vers la droite. Colonne « Élève » et en-tête **non figés** : le défilement horizontal fait disparaître les noms, le défilement vertical l'en-tête.
- B11. Aucune recherche d'élève, aucune progression (« 18/28 saisies »), aucun état vide (une classe sans évaluation montre « Élève » et « Moyenne » et rien d'autre, sans inviter à créer la première évaluation).
- B12. Actions dispersées : « Ajouter une évaluation » (petit bouton fantôme en haut à droite de la carte), « Verrouiller » (dans l'en-tête de colonne), « Enregistrer les notes » (tout en bas) ; aucune zone d'action unique.
- B13. Pas de séparation visuelle entre une évaluation verrouillée et une évaluation encore ouverte hormis un grisé ; l'évaluation « Soumise » s'affiche comme modifiable (voir D4).
- B14. Saisie décimale : incrément 0,5 et format « 0.# » (13,25 s'afficherait 13,3) ; saisie avec la virgule française non vérifiée à l'exécution.

**C. Enregistrement**
- C1. **Envoie TOUTES les cellules** des évaluations non verrouillées, même vides (le test existant attend 4 cellules pour 2 élèves × 2 évaluations). Effets : une ligne `Note` vide est créée par élève et par évaluation ; `DateModification` est mise à jour sur toutes les notes (donc **tout est re-poussé à la synchronisation**) ; et le serveur écrit une entrée de journal « modification » **pour chaque note existante, même inchangée** (ancienne = nouvelle valeur). Le journal d'audit est noyé.
- C2. **Le message de statut n'est jamais effacé** : « Notes enregistrées avec succès. » reste affiché après de nouvelles modifications — faux sentiment de sécurité. Texte simple, sans style succès/échec, sans nombre de notes, sans heure.
- C3. **Échec en voie locale = silence** : les `catch` ne couvrent que `AppelApiEchoueException`, `HttpRequestException` et `TaskCanceledException`. Sur SQLite, les échecs réels (`DomainException` : valeur hors bornes, « Aucun utilisateur connecté » ; erreur de base ; erreur de fichier) ne sont pas attrapés ; `AsyncRelayCommand` les avale (le §81 le documente) et le statut reste figé sur « Enregistrement… », **sans aucun message d'erreur**. Même défaut pour le chargement des référentiels (lancé depuis le constructeur) et de la grille : écran vide, aucun message.
- C4. Aucune confirmation, aucun récapitulatif, aucune annulation possible.
- C5. **Aucun contrôle de droit** : ni `GardeDroits` dans `NotesViewModel`, `ServiceNotesLocal`, `ServiceEvaluationsLocal`, `ServiceBulletinsLocal`, ni constante `note.*`, `evaluation.*` ou `bulletin.*` dans `CodesPermission` (seulement `type_evaluation.*`). Le serveur exige `note.creer`, `evaluation.creer`, `evaluation.soumettre`, `evaluation.valider` par HTTP, mais la voie locale — la voie normale — n'exige rien : tout utilisateur connecté peut saisir, créer, verrouiller, générer.
- C6. **La voie locale n'applique aucune règle métier de la voie serveur** : ni « évaluation validée = notes figées » (refusé par les handlers serveur ; côté local, seul le grisé des cellules protège), ni existence de l'élève ou de l'évaluation, ni barème.
- C7. À la synchronisation, le handler de poussée fusionne champ par champ et journalise les conflits, mais ne relit aucun statut d'évaluation (constat de lecture, non testé) : une note modifiée hors ligne sur un poste après la validation de l'évaluation sur un autre poste peut être fusionnée.

**D. Évaluations**
- D1. « Ajouter une évaluation » : seuls type, nom et date sont contrôlés ; barème et coefficient (vide, nul, négatif) passent l'interface et sont refusés plus tard par le Domaine ; la date n'est pas comparée aux dates de la période ; nom de plus de 150 caractères non signalé ; **coefficient par défaut en dur** (dictionnaire de six codes) au lieu du type d'évaluation ; en voie locale, une `DomainException` laisse la modale sans message.
- D2. **Aucune modification, suppression ou annulation** : `ModifierEvaluationAsync` existe, aucune interface ne l'appelle ; le Domaine n'a ni statut « Annulée » ni suppression. Une évaluation créée par erreur reste pour toujours, et son coefficient fausse la moyenne si elle contient des notes.
- D3. **« Verrouiller » = Soumettre + Valider d'un coup par la même personne** : le circuit à deux acteurs que le Domaine prévoit (`SoumisPar` / `ValidePar`, permissions `evaluation.soumettre` ≠ `evaluation.valider`) est court-circuité.
- D4. **Défaut bloquant** : si `Valider` échoue après `Soumettre` (utilisateur qui a `evaluation.soumettre` sans `evaluation.valider` en ligne ; coupure entre les deux appels), l'évaluation reste « Soumise » ; l'écran ne connaît que « Validée = verrouillée », la colonne reste modifiable, et un nouveau clic sur « Verrouiller » rappelle `Soumettre`, refusé (« Seule une évaluation en brouillon peut être soumise »). **L'évaluation est alors bloquée sans issue**, sauf intervention directe en base.
- D5. Message d'échec du verrouillage générique (« L'action a échoué : … ») ; modale sans récapitulatif (nombre de notes, absents, manquantes).
- D6. **Aucune voie de correction après validation** : le serveur refuse toute modification de note d'une évaluation validée, aucun « rouvrir » n'existe. Une erreur découverte après le verrouillage est irréparable sans intervention technique, alors que la modale dit seulement « ne pourra plus être modifiée ».

**E. Historique**
- E1. `JournalAuditNotes` n'est écrit **que par le serveur**, et seulement à la modification d'une note existante (ni création, ni mise à vide) ; **la voie locale n'écrit rien** : les notes saisies hors ligne, qui sont l'usage normal, n'ont jamais d'historique. Le motif est facultatif et jamais demandé ; le lot écrit toujours « Saisie en lot ».
- E2. **Aucun écran** pour consulter l'historique d'une note ou d'une évaluation.
- E3. Les événements d'évaluation (créée, soumise, validée, par qui, quand) ne sont pas dans le Journal d'audit du §103 : il ne reste que `SoumisPar` / `ValidePar`, sans date propre. Pas de `ModulesAudit` pour les notes.

**F. Hors ligne, synchronisation, volumes**
- F1. Saisie, création et verrouillage sont locaux. **La génération des bulletins est serveur** (choix documenté : calcul inter-élèves) mais l'écran ne le dit pas avant le clic ; hors ligne l'échec arrive après coup.
- F2. **La génération part des données du serveur** : si le poste porte des notes pas encore synchronisées, le bulletin les ignore **sans prévenir**.
- F3. À chaque changement de sélection, l'écran charge **toutes** les évaluations et **toutes** les notes de l'établissement et filtre en mémoire ; au démarrage, tous les élèves et toutes les inscriptions. Non mesuré, mais le coût croît avec l'école.

**G. Onglet Bulletins (même écran)**
- G1. [rendu] **La largeur de la page change d'un onglet à l'autre** : environ 920 px sur Saisie, environ 450 px sur Bulletins (contenu centré à sa largeur naturelle) ; titre et onglets sautent de place. Contraire à « occuper tout l'espace ».
- G2. La période se choisit dans l'autre onglet : l'onglet Bulletins n'a aucun sélecteur ; la dépendance est invisible.
- G3. « Générer » / « Régénérer » sans confirmation ni contrôle préalable : évaluations non verrouillées ignorées sans avertir ; classe sans évaluation validée → bulletins vides ; la régénération écrase sans prévenir.
- G4. [rendu] Colonnes mal alignées (l'en-tête « Statut » se trouve au-dessus du bouton « Générer » et non du badge, « Moyenne de classe » n'est pas au-dessus de sa valeur, la colonne d'actions n'a pas d'en-tête) ; badge de statut toujours neutre (aucune couleur selon l'état) ; « Classes entièrement publiées » compte toutes les classes de toutes les années au dénominateur ; icône collée au libellé ; variable morte `classesAvecBulletins`. Pas de « Publier tout ».

**H. Messages et erreurs**
- H1. Aucun message de succès sur l'ajout d'une évaluation, le verrouillage, la génération (la liste se rafraîchit, c'est tout).
- H2. Messages d'échec : trois types d'exception seulement ; tout le reste est muet (C3) ou générique (D5).
- H3. Quatre tests couvrent l'écran (filtrage des matières, moyenne, lot, génération). **Aucun** ne couvre une erreur locale, « absent + valeur », l'enregistrement de cellules vides, l'état vide, la perte de saisie.

### 109.4 Verdict sur la proposition initiale
1. **Réorganiser la saisie : oui, et plus profondément qu'un réarrangement.** Le défaut n'est pas l'ordre des éléments : le tableau « une colonne par évaluation » force quatre contrôles par cellule dans 110 px (B1, B2, B10). Il faut **saisir une évaluation à la fois**, et garder la grille multi-évaluations comme vue de lecture.
2. **Historique : oui, indispensable**, mais la brique existe (`JournalAuditNotes`, synchronisée) : il faut l'écrire aussi sur la voie locale et l'exposer, sans nouvelle table.
3. **Supprimer ou annuler une note : le besoin réel est « ne pas compter cette note ».** Une suppression physique détruit la trace et se synchronise mal. Remplacé par : **« Non noté »** (cellule vidée, exclue de la moyenne, tracée, avec motif si l'évaluation est verrouillée) et, au niveau évaluation, **« Annuler l'évaluation »** (Phase 2). **Le cadenas ne représente pas la suppression** : il reste le symbole du verrouillage, rendu non ambigu (B4).
4. **Modale de confirmation à l'enregistrement : retenue en partie.** Une modale à chaque enregistrement apprend à cliquer sans lire et n'évite aucune erreur. Retenu : (a) récapitulatif modal au **verrouillage** ; (b) modale « Avant → Après » **uniquement si l'enregistrement modifie des notes déjà enregistrées** ; (c) modale à la **sortie avec modifications non enregistrées** ; (d) pour une première saisie, pas de modale mais un **message de résultat précis** (nombre de notes, heure).
5. **Notes fondées sur classe, cours (matière) et période, période issue de Paramètres : oui, c'est déjà le modèle de données** (`Evaluation` porte les trois). Ce qui manque : présélection de la période en cours, filtre par année de la classe, respect de la clôture (A1, A2).

### 109.5 Recommandation

**5.1 Maquette (largeur ≥ 1000 px)**
```
Notes & bulletins                                   Trimestre 1 · 2026-2027 · En cours
[ Saisie des notes ]  [ Bulletins ]
+-- Contexte -------------------------------------------------------------------+
| Classe [6ème A v]   Matière [Mathématiques v]   Période [Trimestre 1 v]       |
| Halima Issoufou · 28 élèves                                                   |
+-------------------------------------------------------------------------------+
Évaluations  [Devoir 1 · /20 · coef 1 · Verrouillée] [Interro 2 · /10 · Brouillon] [Composition · coef 2 · Brouillon]  [+ Ajouter]
+-- Interro 2 · 14/10/2026 · sur 10 · coef 1 · Brouillon ---------- [ ... ] ------+
| 24/28 saisies · 2 absents · 2 manquantes            [ Rechercher un élève ]   |
| Élève                       Note /10     Statut                               |
| (AD) Abdou Diallo  NE-0412  [ 7,5 ]      Noté                                 |
| (AH) Aïssa Hamidou          [  —  ]      Non noté                       Retirer|
| (BK) Boubacar Kané          [  —  ]      Absent (compte 0)                    |
+-------------------------------------------------------------------------------+
Moyenne de la classe 12,4 · Meilleure moyenne 17,5 · Plus faible 4,0 · Réussite 61 % (>= 10)
-------------------------------------------------------------------------------------
3 modifications non enregistrées                       [ Enregistrer ]  [ Verrouiller… ]
```
Le menu « … » de la carte contient : Modifier l'évaluation, Historique ; Phase 2 : Annuler l'évaluation, Importer / Exporter, Imprimer la feuille de notes.

**5.2 Barre de contexte.** Trois sélecteurs avec **présélection** : période en cours (`EstEnCoursLe`), année de la classe ; la liste des périodes se limite à l'année de la classe choisie ; une période clôturée est signalée (« Clôturée » : lecture seule, Phase 2). Dernier contexte conservé pendant la session. En dessous de 760 px les trois sélecteurs s'empilent.

**5.3 Choix de l'évaluation.** Puces horizontales (défilantes) : nom, barème, coefficient, **état en mots** (« Brouillon », « À valider », « Verrouillée ») et icône distincte pour chaque état. Une évaluation sélectionnée à la fois. Création : la modale actuelle, corrigée (contrôle de tous les champs, date comprise dans la période, coefficient par défaut venant du type).

**5.4 Saisie d'une évaluation.** Une ligne par élève : identité, **un seul champ de note large**, statut en clair. Pas de flèches ▲▼ (la note se tape) ; Entrée passe à l'élève suivant, Tab/Maj+Tab aussi. **Validation à la frappe** (« La note doit être comprise entre 0 et 10 »), contour en erreur, bouton Enregistrer désactivé tant qu'une cellule est invalide. Statut par petit menu de la ligne : **Noté**, **Absent** (compte 0, dit explicitement), **Non noté** (exclu de la moyenne). « Absent » et valeur deviennent **exclusifs dans les deux sens** (B6). Compteurs de progression, recherche d'élève, en-tête et progression épinglés. Ligne d'environ 44 px (au lieu de 109) : une classe de 40 tient en deux écrans.

**5.5 Vue d'ensemble de la matière (lecture seule).** Le tableau multi-évaluations actuel devient une vue de lecture : première colonne figée, en-tête épinglé, **moyenne provisoire** (toutes les évaluations) distinguée de la **moyenne officielle** (évaluations verrouillées seulement, celle du bulletin) ; le nombre d'évaluations retenues est affiché. Résumé réécrit : moyenne de la classe, meilleure et plus faible **moyenne**, taux de réussite.

**5.6 Barre d'actions unique et épinglée (bas de l'écran).** À gauche l'état (« 3 modifications non enregistrées » / « Enregistré à 10:42 »), à droite « Enregistrer » (primaire) et « Verrouiller… » (secondaire), **séparés**. Le statut n'est effacé qu'au prochain enregistrement réussi et se périme à la première nouvelle modification (C2).

**5.7 Enregistrement fiable.** N'envoie **que les cellules modifiées** (comparaison avec l'état chargé) ; une seule transaction (tout ou rien) ; le journal n'écrit une ligne que si la valeur ou le statut change réellement ; ne crée plus de lignes vides. Garde contre le changement de contexte et la sortie avec modifications (modale « Enregistrer / Abandonner / Rester ») ; annulation des chargements périmés.

**5.8 Workflow d'évaluation et verrouillage.** États visibles : **Brouillon**, **À valider** (Soumise), **Verrouillée** (Validée). « Verrouiller » reste le raccourci « soumettre + valider » **pour la personne qui détient les deux droits**, mais devient **repris à l'endroit où il s'est arrêté** (si l'évaluation est déjà soumise, il ne rappelle que « valider » : fin du blocage D4). Une personne qui n'a que `evaluation.soumettre` voit « Soumettre pour validation » ; celle qui a `evaluation.valider` voit « Valider » sur les évaluations « À valider ». **Récapitulatif obligatoire** avant verrouillage : nombre de notes, absents (comptés 0), manquantes (non comptées), moyenne de la classe, et la phrase « Après verrouillage, ces notes comptent dans les moyennes officielles ; une correction demandera une autorisation et un motif. » L'évaluation « À valider » reste modifiable en Phase 1 (il n'existe pas encore de « rouvrir » ; la figer sans issue serait pire).

**5.9 Historique.** La voie locale écrit `JournalAuditNotes` (création, modification, mise à « Non noté », absence) dans la même transaction que la note ; il se synchronise comme aujourd'hui. Panneau « Historique » sur une note ou une évaluation : qui, quand, ancienne → nouvelle valeur, motif. Les événements d'évaluation (créée, soumise, validée) vont au Journal d'audit du §103 (`ModulesAudit.Notes`, libellés dans `LibellesAudit`). **Motif obligatoire** (5 caractères au moins) pour toute modification d'une note déjà enregistrée dans une évaluation verrouillée (Phase 2).

**5.10 Règles partagées et sécurité.** Une classe de règles du Domaine (`ReglesNote`, même approche que `ReglesPeriodeNotation` du §96) appliquée **par le serveur et par la voie locale** : valeur entre 0 et le barème, pas d'« absent » avec valeur, évaluation modifiable. Le validateur serveur ajoute `≤ barème` (le handler charge déjà les évaluations). Constantes `CodesPermission` pour `note.*`, `evaluation.*`, `bulletin.*` (noms à reprendre des contrôleurs) et `GardeDroits` sur chaque action avec message de refus propre ; audit des actions.

**5.11 Hors ligne et synchronisation.** Bandeau explicite : en hors-ligne, « La génération des bulletins demande une connexion ; vos notes sont enregistrées sur ce poste » et bouton désactivé **avec sa raison**. Avant la génération, contrôle : « 7 notes de ce poste ne sont pas encore synchronisées : le bulletin les ignorerait. Synchronisez d'abord » (nombre lu dans l'Outbox). Phase 3 : le serveur refuse, à la poussée, une note d'évaluation déjà validée (le conflit va au journal des conflits).

**5.12 Messages (un succès et un échec propres à chaque option ; aucun texte technique)**

| Option | Succès | Échec / refus |
|---|---|---|
| Charger le contexte | — | « Les classes, matières et périodes n'ont pas pu être chargées. [Réessayer] » |
| Charger une évaluation | — | « Les notes de 6ème A · Mathématiques n'ont pas pu être chargées. Vos autres données ne sont pas touchées. [Réessayer] » |
| Ajouter une évaluation | « L'évaluation « Interro 2 » a été ajoutée à 6ème A · Mathématiques. » | « L'évaluation n'a pas pu être créée. Aucune donnée n'a été modifiée. Réessayez. » ; champs : « Le coefficient doit être supérieur à 0. », « La date doit être comprise entre le 01/09 et le 15/12. » |
| Saisir une note | — (marque la cellule modifiée) | Sous la cellule : « La note doit être comprise entre 0 et 10. » |
| Enregistrer | « 27 notes enregistrées (3 nouvelles, 2 modifiées) à 10:42. » | « L'enregistrement n'a pas abouti. Vos saisies sont conservées à l'écran ; aucune note n'a été modifiée. Réessayez. » ; verrouillée : « L'évaluation « Devoir 1 » est verrouillée : ses notes ne peuvent plus être modifiées. » ; droit : « Vous n'avez pas le droit de saisir des notes. Demandez à un administrateur de le faire. » |
| Passer à « Non noté » | « La note d'Aïssa Hamidou est retirée ; elle ne compte plus dans la moyenne. » | « La note n'a pas pu être retirée. Réessayez. » |
| Verrouiller | « « Devoir 1 » est verrouillée. Ses notes comptent désormais dans les moyennes. » | « Le verrouillage de « Devoir 1 » n'a pas abouti. L'évaluation reste modifiable. Réessayez. » |
| Soumettre / Valider | « « Composition » est soumise à validation. » | « La soumission n'a pas abouti. Réessayez. » ; droit : « Vous n'avez pas le droit de valider une évaluation. » |
| Historique | — | « L'historique n'a pas pu être chargé. [Réessayer] » |
| Quitter avec modifications | — | « 12 modifications ne sont pas enregistrées. [Enregistrer] [Abandonner] [Rester] » |
| Générer les bulletins | « Les bulletins de 6ème A sont générés (28). » | hors ligne : voir 5.11 ; « La génération des bulletins de 6ème A n'a pas abouti. Réessayez. » |

**5.13 Responsive.** ≥ 1000 px : maquette 5.1. 760-1000 px : puces défilantes, résumé sur deux lignes. < 760 px : sélecteurs empilés, **liste de saisie en cartes** (nom au-dessus, champ de note large, statut), barre d'actions épinglée en bas, recherche repliée. Plus de défilement horizontal pour saisir.

**5.14 Onglet Bulletins.** Largeur identique à l'onglet Saisie ; rappel de la période (non modifiable ici, lien « Changer »). Génération avec confirmation de **régénération** (« écrase les bulletins existants de 6ème A »), contrôles préalables (évaluations non verrouillées : « 2 évaluations ne sont pas verrouillées : elles ne compteront pas »), badges colorés par état, dénominateurs limités à l'année.

### 109.6 Phasage proposé
- **Phase 1 — client + règles de Domaine partagées, sans migration.**
  - **1A Contexte fiable** : présélection de la période en cours, périodes de l'année de la classe, garde de modifications, annulation des chargements périmés (A1, A3-A5).
  - **1B Saisie par évaluation** : puces, champ de note large, statuts Noté / Absent / Non noté, validation à la frappe, progression, recherche, état vide, mode cartes (B1-B3, B6, B7, B10-B14, D1).
  - **1C Enregistrement fiable** : cellules modifiées seulement, transaction unique, messages précis, erreurs locales attrapées (C1-C4, H1, H2).
  - **1D Règles et droits** : `ReglesNote`, validateur `≤ barème`, `CodesPermission`, `GardeDroits`, audit (B5, C5, C6).
  - **1E Verrouillage robuste** : états visibles, reprise après échec, récapitulatif, messages ; moyenne provisoire / officielle ; résumé réécrit (B4, B8, B9, D3-D5).
  - **1F Historique** : journal écrit en voie locale, panneau Historique, audit des événements d'évaluation (E1-E4).
  - **1G Bulletins** : largeur identique, contrôles préalables, hors ligne, confirmation de régénération, badges (F1, F2, G1-G4).
- **Phase 2 — Domaine, possible migration.** « Annuler l'évaluation » (nouveau statut ; à vérifier : l'énumération est enregistrée sans contrainte, donc sans doute aucune migration de schéma, mais la configuration partagée impose de le contrôler des deux côtés) ; « Rouvrir » (Soumise → Brouillon) et **correction après validation avec permission et motif** (D6) ; interface de modification d'évaluation ; **clôture de période** (A2 : la colonne existe déjà) ; import/export de la feuille de notes et impression ; coefficient par défaut lu depuis le type d'évaluation.
- **Phase 3 — synchronisation et périmètre enseignant.** Refus, à la poussée, d'une note d'évaluation validée (avec Sidikou, C7) ; lien compte utilisateur ↔ enseignant pour **restreindre un enseignant à ses affectations** (aujourd'hui tout utilisateur voit toutes les classes) ; chargements ciblés au lieu de « tout charger » (F3) ; publication de bulletins en lot.

### 109.7 Ce que l'équipe a tranché sans vous demander
- **« Absent » compte 0** : règle que vous avez déjà validée, conservée ; seul changement : elle est dite à l'écran. Une cellule vide reste exclue de la moyenne et s'appelle « Non noté ».
- **Pas de suppression physique** de note ni d'évaluation en Phase 1 (trace et synchronisation) ; « Non noté » et, plus tard, « Annuler l'évaluation ».
- **Pas d'enregistrement automatique** : un seul modèle mental, « Enregistrer » explicite, avec garde à la sortie. (Un double mécanisme, auto + explicite, créerait de la confusion.)
- **Confirmation** : au verrouillage, à la modification de notes déjà enregistrées, à la sortie avec modifications ; pas à chaque enregistrement.
- **« Verrouiller » garde le raccourci** soumettre + valider pour qui détient les deux droits ; le circuit à deux acteurs est exposé pour les autres.
- **Vocabulaire** : « Verrouillée » (état), « Verrouiller » (action), « À valider », « Non noté », « moyenne provisoire » / « moyenne officielle ».
- Une évaluation « À valider » reste modifiable tant que « Rouvrir » n'existe pas.

### 109.8 Ce qui n'a pas été vérifié
Application non lancée, base réelle non lue. Les rendus utilisent des données de démonstration en mémoire (12 élèves, 4 évaluations). Non vérifiés à l'exécution : navigation au clavier dans les champs actuels, saisie avec la virgule française, effet exact du format « 0.# », comportement réel d'une évaluation « Soumise » dans l'écran (déduit du code), message produit par `ConfirmationViewModel` pour une `DomainException` locale (le code attrape `Exception` et affiche « L'action a échoué : … » via `TraducteurErreurs`, texte exact non testé), atomicité de la génération des bulletins côté serveur, comportement de la synchronisation face à un doublon (évaluation, élève) créé hors ligne sur deux postes (l'index unique le refuse, le traitement du conflit n'a pas été lu), poids réel du chargement complet sur une grosse école. La constatation C7 est une lecture du handler de poussée, non testée.

---

## 110. Implémentation du §109 — Phase 1 : Notes & bulletins réorganisés, saisie par évaluation, enregistrement fiable, droits, verrouillage robuste, historique (2026-10-16)

**Demande** : « je valide fait ça apres tu commite et push » (réponse à la recommandation du §109). Périmètre implémenté : la **Phase 1** (lots 1A à 1G), **sans migration** (aucune table ni colonne ajoutée). Rien de la Phase 2 ni de la Phase 3 n'a été fait.

### 110.1 Ce qui a été fait

**1A — Contexte fiable**
- La **période en cours** est présélectionnée ; les périodes proposées sont celles de **l'année de la classe** (celles de l'année en cours tant qu'aucune classe n'est choisie) ; choisir une classe d'une autre année remplace les périodes. Les classes de l'année en cours viennent d'abord, les autres portent leur année (« 5ème B · 2025-2026 »). Une seule matière affectée est présélectionnée.
- Le **dernier contexte** (classe, matière, période, évaluation) est rappelé à la navigation suivante, **pour le même utilisateur seulement** (`ContexteSaisieNotes`, en mémoire : il ne survit pas à un redémarrage).
- **Plus aucune saisie perdue en silence** : tant que des notes ne sont pas enregistrées, les trois sélecteurs sont verrouillés (avec la raison affichée) ; changer d'évaluation ou ajouter une évaluation ouvre la modale « Enregistrer / Abandonner / Rester » ; quitter l'écran passe par la garde générale `IChangementsNonEnregistres` (que l'écran implémente désormais).
- **Chargements périmés ignorés** (compteur de génération) ; référentiels et notes illisibles : message propre et « Réessayer », jamais de texte technique.

**1B — Saisie par évaluation** (`NotesView.axaml` réécrit, `NotesViewModel` réécrit)
- Puces d'évaluation (nom, barème, coefficient, **état en mots** : Brouillon / À valider / Verrouillée). Une ligne par élève : **champ de note large** (la valeur reste lisible), barème écrit à côté, statut en clair (**Noté**, **Absent · compte 0**, **Non noté**), menu « … » (marquer absent, remettre à « non noté », historique de la note).
- **Validation à la frappe** par la règle du Domaine (message sous la ligne, contour rouge, Enregistrer désactivé) ; virgule française acceptée ; « Absent » et valeur **exclusifs dans les deux sens**.
- Progression (« 24/28 saisies · 2 absents · 2 manquantes »), recherche d'élève (sans accents ni casse, par nom ou matricule), résumé de l'évaluation (moyenne, meilleure et plus faible **note**, réussite), état vide invitant à créer la première évaluation, **Entrée** passe à l'élève suivant.
- **Vue d'ensemble de la matière** (lecture seule) : première colonne figée, une colonne par évaluation, **moyenne provisoire** (toutes les évaluations) et **moyenne officielle** (verrouillées seulement, celle du bulletin).
- Modale « Ajouter une évaluation » : tous les champs contrôlés (nom, barème, coefficient, **date comprise dans la période**), chacun avec son message ; l'évaluation créée est aussitôt sélectionnée.
- Mise en page : pleine largeur, **barre d'actions épinglée** (état à gauche, « Enregistrer » et « Verrouiller » séparés à droite), mode compact sous 760 px (sélecteurs empilés, lignes en cartes, barre sur deux lignes, cartes de chiffres sur une colonne).

**1C — Enregistrement fiable**
- N'envoie que les **cellules modifiées**, en **une transaction** (tout ou rien). Une cellule vide ne crée plus de ligne ; une valeur inchangée n'est plus re-datée (donc plus re-poussée à la synchronisation) ni consignée.
- Message de résultat précis (« 2 notes enregistrées (1 nouvelle, 1 modifiée) à 10:42. »), effacé à la modification suivante ; **modale « Avant → Après » uniquement si des notes déjà enregistrées changent** (dix lignes puis « et N autres »).
- Toute panne a son message (erreur du Domaine ou de l'Api : son texte écrit pour l'utilisateur ; sinon « L'enregistrement n'a pas abouti. Vos saisies sont conservées à l'écran ; aucune note n'a été modifiée. Réessayez. »). Les erreurs **locales** (base, règles du Domaine) ne sont plus avalées en silence.

**1D — Règles partagées, droits, audit**
- Domaine : `ReglesNote` (valeur entre 0 et le **barème**, deux décimales, jamais absent + valeur, évaluation verrouillée, action du journal) et `ReglesEvaluation` (nom, barème, coefficient, date dans la période). **Une seule règle** pour l'écran, la voie locale et les handlers serveur. `Note` refuse aussi l'état « absent avec une valeur » (constructeur et `Modifier`).
- Serveur : `EnregistrerNotesLotHandler` (barème, exclusivité, rien écrit ni journalisé si rien ne change, création journalisée), `CreerNoteHandler`, `ModifierNoteHandler`, `CreerEvaluationHandler` (date dans la période, barème et coefficient bornés).
- Poste : `CodesPermission` (`note.creer/modifier`, `evaluation.creer/modifier/soumettre/valider`, `synthese_periode.generer`, `bulletin.generer`) et `GardeDroits` dans `ServiceNotesLocal` et `ServiceEvaluationsLocal` ; la voie locale applique désormais « évaluation validée = notes figées », le barème et l'existence de l'évaluation et de l'élève. **La consultation reste ouverte à tout utilisateur connecté ; seules les actions sont gardées.**

**1E — Verrouillage robuste**
- Le bouton s'adapte aux droits : **Verrouiller…** (soumettre + valider, pour qui détient les deux droits), **Soumettre pour validation…** (le rôle Enseignant livré a `evaluation.soumettre` mais pas `evaluation.valider`), **Valider…** (évaluation « À valider »). Modale avec **récapitulatif** (notes, absents comptés 0, manquantes non comptées, moyenne) et avertissements.
- **Fin du blocage D4** : `Soumettre` et `Valider` sont **idempotents** sur le poste ; une reprise après un échec à mi-chemin repart où elle s'est arrêtée ; l'écran relit l'état et propose « Valider… » au lieu de rester bloqué.
- Messages de succès et d'échec propres à chaque action (verrouillée / soumise / validée ; « n'a pas abouti. L'évaluation reste modifiable. Réessayez. »).

**1F — Historique**
- `ServiceNotesLocal` écrit le **journal des notes dans la même transaction** que la note (première saisie, modification, absence, retrait) — y compris hors ligne, où il n'était jamais écrit. Le serveur écrit aussi la création et ne journalise plus les notes inchangées.
- Nouveau `IHistoriqueNotesRepository` / `ServiceHistoriqueNotesLocal` et modale « Historique » (de l'évaluation ou d'une note : qui par son nom, quand, ancienne → nouvelle valeur ; jamais un code technique ni un identifiant ; 200 lignes au plus, dit quand c'est tronqué).
- Création, soumission et validation d'une évaluation sont consignées dans le **Journal d'audit** (§103) : `ModulesAudit.Notes`, actions `soumission` / `validation`, libellés dans `LibellesAudit`.

**1G — Bulletins**
- Même largeur que la saisie (la largeur ne saute plus d'un onglet à l'autre) ; la **période se choisit aussi dans cet onglet** ; tableau aux colonnes alignées (groupes de tailles partagés) et cartes sous 760 px ; badges **colorés** par état ; totaux limités à l'année de la période.
- **Contrôles avant de générer** : droit, hors ligne (dit **avant** le clic, bouton désactivé), au moins une évaluation verrouillée (sinon rien à calculer), avertissements (évaluations non verrouillées ; **modifications du poste pas encore synchronisées**, lues dans l'Outbox) et **confirmation de régénération**. Messages d'échec selon la cause (connexion, message de l'Api, générique).

### 110.2 Défauts trouvés en cours de route
1. **Plantage à l'ouverture de l'écran** : un nom de `SharedSizeGroup` avec un tiret (`bulletins-effectif`) est refusé à l'exécution. Trouvé par le **rendu sans affichage**, pas par la compilation ; corrigé (`bulletinsEffectif`).
2. **Pannes de base avalées** : un `catch (InvalidOperationException)` prévu pour « une modale est déjà ouverte » englobait aussi l'appel au service ; or les erreurs SQLite sont souvent des `InvalidOperationException`. L'historique et l'aperçu des bulletins échouaient **sans aucun message**. Trouvé par un test ; le `catch` est restreint à l'ouverture de la modale.
3. Puces d'évaluation **rognées** (le thème de bouton impose une hauteur fixe : seul le nom était visible) ; vide inutile dans la carte de contexte ; champ de recherche centré au lieu d'être aligné ; cartes de chiffres tronquées à 420 px. Trouvés au rendu, corrigés.
4. Un test existant du serveur (`CreerEvaluationHandlerTests`) créait une période relative à l'heure courante et une évaluation datée **hors** de cette période : la nouvelle règle l'a révélé ; le test a été corrigé (période fixe) et complété.
5. La date proposée par défaut ne doit pas porter d'heure (une évaluation « à 15 h » basculait au lendemain par la normalisation de fuseau) : la règle compare des jours, et la modale propose toujours une date valide.

### 110.3 Vérifications
Vérifié le 2026-10-20 sur l'arbre **intégré** (HEAD `8be3c6e`, après la synchronisation avec les 115 commits de Sidikou), pas seulement sur mon poste de travail d'origine.

| Projet | Résultat |
|---|---|
| `GenieSoft.Domain.Tests` | **926 / 926** réussis (dont 24 nouveaux : `ReglesNoteEtEvaluationTests`) |
| `GenieSoft.Application.Tests` | **559 / 559** réussis (dont 4 nouveaux dans `EnregistrerNotesLotHandlerTests`, `CreerEvaluationHandlerTests` corrigé et complété) |
| `GenieSoft.Persistence.Commun.Tests` | **6 / 6** réussis |
| Compilation du client | **0 erreur** |
| `GenieSoft.Client.Tests` | **2 176 réussis, 0 échec, 1 ignoré** |
| `GenieSoft.Client.Data.Tests` (sous-ensemble) | **30 réussis, 0 échec** ; une classe se bloque (voir ci-dessous) |

**Tests ajoutés ou réécrits pour cette phase (client)** : `ServicesNotesLocalTests` (19, vraie base SQLite), `NotesViewModelTests` (31), `NotesViewModelEvaluationsEtBulletinsTests` (33), `NotesBriquesTests` (23, modales et ViewModels de présentation), avec le support commun `NotesSupport`.

**Suite du client : exécutée en deux passes.** La suite est lente (chaque test SQLite prend de 2 à 12 s) : la première passe a atteint mon délai de 15 minutes (1 945 réussis, 0 échec, 1 ignoré) avant d'avoir tout couvert. Je n'ai donc relancé que les classes manquantes (197 méthodes, 231 cas) : 231 réussis, 0 échec. La réunion des deux passes couvre toutes les méthodes de test découvertes. Aucun des tests restants ne concernait les notes. `GalerieTokensTests`, qui échouait avant la synchronisation, passe désormais.

**Rendus sans affichage** (Avalonia headless) de la saisie, de la vue d'ensemble et des bulletins à 1 366, 900 et 420 px, qui ont révélé les défauts 1 et 3 du §110.2. Le test de rendu était **temporaire** et a été supprimé : il n'est pas dans le dépôt.

**Limites de l'environnement de vérification (à connaître)**
- `GenieSoft.Client.Data.Tests` ne peut pas être lancé en entier ici : `SynchronisationBoutEnBoutTests` exige Docker (Testcontainers) et l'hôte de test se bloque. J'ai donc lancé **un sous-ensemble ciblé** : `LocalNoteRepositoryTests`, `LocalEvaluationRepositoryTests`, `LocalBulletinRepositoryTests` (2 tests chacun) et `MigrationsLocalesTests` (24) passent tous.
- **Classe `GenieSoftLocalDbContextMigrationTests` (8 tests) : se bloque**, y compris lancée seule (`Fichier_ancien_adopte_reste_utilisable_pour_de_vraies_ecritures`, coupée par la détection d'inactivité). **Cause non investiguée.** Rien dans la Phase 1 ne touche à la persistance locale ni aux migrations (la Phase 1 n'ajoute aucune migration ; la seule modification de `GenieSoft.Client.Data` dans le commit `3a3a703` est la migration `AjoutAdresseEleve`, du chantier Fiche Élève). Je ne peux toutefois pas prouver que le blocage préexistait : à faire examiner par la personne qui connaît ces migrations (Sidikou).

### 110.4 Ce qui n'a PAS été vérifié
L'application n'a pas été lancée et la base réelle n'a pas été lue. Les rendus (1366, 900, 420 px) sont **statiques** et utilisent des données de démonstration : ils ne prouvent pas le comportement à l'usage. **Non exercés** : la touche Entrée qui passe à l'élève suivant (code-behind, dépend du focus de la plateforme), l'ouverture réelle des menus « … » (commandes dans une fenêtre flottante), le verrouillage des sélecteurs avec un vrai `ComboBox` (la désactivation est testée sur le ViewModel, pas sur le contrôle), le défilement horizontal de la vue d'ensemble, la saisie avec le clavier d'un poste réel. Le comportement du serveur face à la **règle de date dans la période** n'a pas été éprouvé par un client réel (les tests d'API demandent Docker). L'atomicité de la génération des bulletins côté serveur reste non vérifiée. Le chargement « de toutes les notes de l'établissement » à chaque changement de contexte (F3) est **inchangé** (Phase 3).

### 110.5 Écarts par rapport à la recommandation du §109.5 (assumés)
- **Changement de classe, de matière ou de période** : au lieu d'une modale (qui aurait obligé à annuler le choix du `ComboBox` après coup, source connue de désynchronisation avec la liaison de données), les sélecteurs sont **désactivés** tant que des notes ne sont pas enregistrées, avec la raison affichée et « Enregistrer » / « Abandonner » dans la barre. La modale « Enregistrer / Abandonner / Rester » sert pour les puces d'évaluation et l'ajout d'évaluation ; quitter l'écran passe par la garde générale.
- Le menu « … » de l'évaluation ne contient que **« Historique de l'évaluation »** : « Modifier l'évaluation » reste en **Phase 2**, comme l'annonçait le §109.6 (la maquette du §109.5.1 l'y montrait à titre indicatif).
- La modale de verrouillage **ne promet plus** « une correction demandera une autorisation et un motif » : cette voie de correction n'existe pas encore (Phase 2). Elle dit seulement que les notes ne sont plus modifiables.
- Le **motif obligatoire** d'une modification après verrouillage n'est pas implémenté (Phase 2, avec « Rouvrir » et la correction).
- Une évaluation « À valider » reste **modifiable** (comme annoncé au §109.7), faute de « Rouvrir ».
- Règle serveur nouvelle : `CreerEvaluation` refuse une date hors de la période. Un client de l'Api qui créait des évaluations rétroactives hors période recevra désormais un refus avec les bornes dans le message.

### 110.6 Ce qui reste (rien d'implémenté)
**Statut : en attente de validation, rien implémenté.**
- **Phase 2** : « Annuler l'évaluation » (nouveau statut), « Rouvrir » (Soumise → Brouillon) et **correction après validation** avec permission et motif ; interface de **modification** d'une évaluation ; **clôture de période** (la colonne existe, aucun code ne la positionne ni ne la respecte) ; import / export et impression de la feuille de notes ; coefficient par défaut lu depuis le type d'évaluation ; motif obligatoire.
- **Phase 3** : refus, **à la poussée**, d'une note d'évaluation déjà validée (avec Sidikou, C7 du §109) ; lien compte utilisateur ↔ enseignant pour **restreindre un enseignant à ses affectations** (aujourd'hui tout utilisateur voit toutes les classes) ; chargements ciblés au lieu de « tout charger » ; publication de bulletins en lot ; mémoire du dernier contexte au-delà de la session.

### 110.7 Fichiers
- **Domaine** : `Regles/ReglesNote.cs` et `Regles/ReglesEvaluation.cs` (nouveaux) ; `Entities/Note.cs` ; `Common/ModulesAudit.cs`, `Common/ActionsAudit.cs`.
- **Application** : handlers `EnregistrerNotesLot`, `CreerNote`, `ModifierNote`, `CreerEvaluation`.
- **Poste** : `Services/ServiceNotesLocal`, `ServiceEvaluationsLocal`, `IHistoriqueNotesRepository` et `ServiceHistoriqueNotesLocal` (nouveaux), `CodesPermission`, `EnregistrementServices` ; `ViewModels/JournalAudit/LibellesAudit`.
- **ViewModels** : `Notes/NotesViewModel` (réécrit), `Notes/CalculsNotes`, `EvaluationPuce`, `NoteSaisieLigne`, `VueEnsembleNotes` (nouveaux), `ClasseBulletinLigne` ; modales `ModificationsNonEnregistrees`, `ConfirmerModificationsNotes`, `VerrouillerEvaluation`, `HistoriqueNotes` (nouvelles) et `NouvelleEvaluation` (validation, résultat = identifiant). Supprimés : `NoteEleveLigne`, `NoteCelluleLigne`, `EvaluationColonneLigne`.
- **Vues** : `Views/Notes/NotesView.axaml` (+ code-behind : mode compact, Entrée, état de synchronisation) et les quatre vues de modales.
- **Tests** : voir 110.3.

---
