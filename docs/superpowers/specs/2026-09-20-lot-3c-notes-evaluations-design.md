# Lot 3c du sous-projet 3 : reconstruire l'écran Notes sur le local — conception

**Statut** : conception validée en dialogue avec l'utilisateur (2026-09-20).

## Contexte

Sous-projet 3 (branchement des ViewModels sur des repositories locaux), après les lots 3a (Fondation + Élèves) et 3b (Classes, Enseignants, Matières, Présences, Tableau de bord, Utilisateurs, Inscriptions + 4 entités de référence), tous terminés et fusionnés. Ce lot devait initialement être "Emploi du temps" (2 ViewModels) — **retiré du périmètre** : `EmploiDuTempsViewModel`/`EmploiDuTempsEnseignantViewModel` ont le même défaut que les écrans "Fiche" déjà exclus (aucun constructeur paramétré, contenu figé sur un enregistrement fixe, grille Avalonia non liée à des données) — voir la correction apportée à `docs/superpowers/specs/2026-09-19-branchement-viewmodels-repositories-locaux-design.md`.

**"Notes" a été choisi à la place, et s'est révélé être un cas différent des lots précédents.** Vérifié directement dans le code avant conception : `NotesViewModel` (`src/GenieSoft.Client/GenieSoft.Client/ViewModels/Notes/NotesViewModel.cs`) n'a qu'un constructeur sans paramètre, et ses deux collections (`LignesNotes`, `LignesBulletins`) sont entièrement des données inventées, générées par des méthodes `private static`. Trois `ComboBox` (Classe/Matière/Période) existent dans l'écran mais sont des `ComboBoxItem` littéraux dans le XAML, sans lien avec `LignesNotes` — les changer n'a aucun effet.

**Différence clé avec Emploi du temps, qui a permis de ne PAS l'exclure** : les `ComboBox` Classe/Matière/Période sont des contrôles **internes à cet écran** (pas une navigation externe depuis un autre écran) — le problème n'est donc pas l'absence de mécanisme de navigation avec passage de paramètre (celui qui exclut les écrans Fiche), mais simplement que ces contrôles ne pilotent aucune vraie requête. Ce problème est résoluble sans toucher au gap de navigation inter-écrans.

**Ce qui existe déjà côté serveur/domaine, vérifié directement, rien à construire de ce côté** : les entités `Note`, `Evaluation`, `TypeEvaluation`, `BaremeNotation`, `PeriodeNotation`, `SynthesePeriodeEleve` existent toutes avec leurs interfaces domaine (`I<Entité>Repository`), leurs implémentations EF (`Ef<Entité>Repository`), leurs contrôleurs Api (`api/notes`, `api/evaluations`, `api/types-evaluation`, `api/periodes-notation`, `api/baremes-notation`, `api/syntheses-periode`), leurs `DbSet<T>` dans `GenieSoftLocalDbContext`, et sont déjà enregistrées dans `EntitesSynchronisables` (fait par un lot antérieur du sous-projet 2, `docs/superpowers/plans/2026-09-17-generalisation-synchro-lot-notes-evaluations.md` — aucune migration ni changement de registre nécessaire ici).

**Ce qui manque entièrement côté client** : aucune interface `Client.Services` (`INoteRepository`, `IEvaluationRepository`, etc.), aucun DTO, aucune classe `Service*` (HTTP ou locale) n'existe pour ce domaine — contrairement aux lots 3a/3b qui recâblaient un chemin HTTP déjà existant, ce lot part de zéro côté `Client.Services`, mais avec un contrat serveur déjà stable à mirroriser (les DTO Api existants, quotés ci-dessous, donnent la forme exacte à reproduire côté client).

**Décalage structurel à résoudre, pas seulement un branchement** : l'ancien écran suppose exactement 3 évaluations fixes par matière ("Devoir 1", "Devoir 2", "Composition"). Le modèle réel (`Evaluation`) autorise un nombre arbitraire d'évaluations par classe/matière/période, chacune avec son propre nom/coefficient/note max. Une simple substitution de service ne suffit donc pas ici — l'écran doit être reconstruit pour refléter le vrai modèle.

## Architecture

### 1. Couche repositories/services (nouvelle)

Quatre entités, chacune suivant le patron déjà posé aux lots 3a/3b (`Local<Entité>Repository` dans `GenieSoft.Client.Data`, implémentant `GenieSoft.Domain.Interfaces.I<Entité>Repository` en miroir exact de l'`Ef<Entité>Repository` serveur ; `Service<Entité>Local` dans `GenieSoft.Client/Services/`, implémentant une nouvelle interface `Client.Services.I<Entité>Repository` à créer, composant le repository local) :

- **`Evaluation`** — écran principal (liste + création). Interface `Client.Services.IEvaluationRepository` à créer :
  ```csharp
  public interface IEvaluationRepository
  {
      Task<IReadOnlyList<EvaluationApiDto>> ObtenirEvaluationsAsync(CancellationToken ct);
      Task<Guid> CreerEvaluationAsync(CreerEvaluationApiRequest requete, CancellationToken ct);
  }
  ```
  DTO, en miroir du serveur (`EvaluationDto`/`CreerEvaluationRequeteApi`, `GenieSoft.Api.Controllers`) :
  ```csharp
  public sealed record EvaluationApiDto(
      Guid Id, Guid PeriodeId, Guid ClasseId, Guid MatiereId, Guid EnseignantId, Guid TypeEvaluationId,
      string Nom, DateTime DateEvaluation, decimal? NoteMaximale, decimal? Coefficient, StatutEvaluationApi Statut);
  public sealed record CreerEvaluationApiRequest(
      Guid PeriodeId, Guid ClasseId, Guid MatiereId, Guid EnseignantId, Guid TypeEvaluationId,
      string Nom, DateTime DateEvaluation, decimal? NoteMaximale, decimal? Coefficient);
  public enum StatutEvaluationApi { Brouillon, Soumise, Validee }
  ```
  Vérifié : `GenieSoft.Domain.Enums.StatutEvaluation` déclare exactement `Brouillon, Soumise, Validee` dans cet ordre — le cast direct `(StatutEvaluationApi)` est donc sûr, même patron que les enums des lots 3a/3b.

  `EnseignantId` : vérifié que `Utilisateur` (compte de connexion) et `Enseignant` (profil enseignant) sont deux entités **sans lien** entre elles (aucune FK dans un sens ou l'autre) — `SessionUtilisateur.UtilisateurId` ne peut donc pas servir à déduire un `EnseignantId`. Le formulaire de création d'évaluation doit donc inclure son propre menu déroulant "Enseignant", peuplé via `ServiceEnseignantsLocal` (déjà local depuis le lot 3b) — même patron que le menu "Enseignant" déjà présent sur `ClassesNouveauViewModel`.

- **`Note`** — saisie/modification. Interface :
  ```csharp
  public interface INoteRepository
  {
      Task<IReadOnlyList<NoteApiDto>> ObtenirNotesAsync(CancellationToken ct);
      Task<Guid> CreerNoteAsync(CreerNoteApiRequest requete, CancellationToken ct);
      Task ModifierNoteAsync(Guid id, ModifierNoteApiRequest requete, CancellationToken ct);
  }
  public sealed record NoteApiDto(Guid Id, Guid EvaluationId, Guid EleveId, decimal? Valeur, bool Absent);
  public sealed record CreerNoteApiRequest(Guid EvaluationId, Guid EleveId, decimal? Valeur, bool Absent);
  public sealed record ModifierNoteApiRequest(decimal? NouvelleValeur, bool Absent, string? Motif);
  ```
  `ObtenirNotesAsync` retourne **toutes** les notes de l'établissement (comme le fait `GET api/notes` côté serveur, aucun filtre par évaluation n'existe côté Api) — le filtrage par `EvaluationId` se fait côté client, même patron que `PresencesViewModel` filtre déjà ses inscriptions aujourd'hui.

- **`TypeEvaluation`** — entité de référence hybride (système/établissement, même patron que `StatutEnseignant` du lot 3b : `ObtenirTousAsync(Guid? etablissementId)`, filtre `t.EtablissementId == null || t.EtablissementId == etablissementId`). Pas d'écran propre — sert uniquement le menu déroulant "Type" du formulaire de création d'évaluation. Interface lecture seule :
  ```csharp
  public interface ITypeEvaluationRepository
  {
      Task<IReadOnlyList<TypeEvaluationApiDto>> ObtenirTypesEvaluationAsync(CancellationToken ct);
  }
  public sealed record TypeEvaluationApiDto(Guid Id, string Code, string Libelle, bool Systeme);
  ```

- **`PeriodeNotation`** — entité de référence, établissement simple (pas hybride). Pas de création dans ce lot (lecture seule, même traitement que `NiveauClasse`/`AnneeScolaire` au lot 3b) :
  ```csharp
  public interface IPeriodeNotationRepository
  {
      Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct);
  }
  public sealed record PeriodeNotationApiDto(Guid Id, Guid AnneeScolaireId, string Nom, DateTime DateDebut, DateTime DateFin, bool Cloturee, bool EnCours);
  ```

**Réutilisé tel quel, déjà local depuis les lots 3a/3b** : `ServiceClassesLocal` (Classe), `ServiceMatieresLocal` (Matière), `ServiceElevesLocal` (Élève), `ServiceInscriptionsLocal` (résoudre les élèves d'une classe pour une année scolaire donnée), `ServiceEnseignantsLocal` (menu déroulant "Enseignant" du formulaire de création d'évaluation).

**Hors périmètre de cette couche** : `BaremeNotation` (non consommé par cet écran — chaque `Evaluation` porte sa propre `NoteMaximale`) et `JournalAuditNotes` (piste d'audit dormante, comme `JournalAudit` déjà noté dormant au sous-projet 2).

### 2. Flux de l'écran (reconstruit)

Remplace entièrement le contenu actuel de l'onglet principal de `NotesViewModel` (l'onglet "Bulletins" reste inchangé, voir section 3) :

1. Trois `ComboBox` réellement liées à des données : Classe (`ServiceClassesLocal`), Matière (`ServiceMatieresLocal`), Période (`ServiceNotationPeriodesLocal` — nouveau). Sélection interne à l'écran, aucune navigation externe.
2. Une liste des `Evaluation` existantes pour la combinaison classe/matière/période sélectionnée (nom, date, coefficient, note max) — mini-écran "Liste", même patron que les écrans Liste déjà construits.
3. Un bouton "Nouvelle évaluation" ouvre un formulaire (nom, type, coefficient, note maximale, date) et crée l'évaluation via `ServiceEvaluationsLocal.CreerEvaluationAsync`.
4. Cliquer sur une évaluation de la liste bascule l'écran en mode saisie : une ligne par élève de la classe (résolus via `Inscription` + `Eleve`, filtrés sur la classe et l'année scolaire de la période sélectionnée), avec un champ note éditable. Une note déjà saisie s'affiche pré-remplie (lue via `ObtenirNotesAsync`, filtrée côté client par `EvaluationId`) ; enregistrer une valeur pour un élève sans note existante appelle `CreerNoteAsync`, modifier une note existante appelle `ModifierNoteAsync`.
5. Un bouton "Retour à la liste" revient à l'étape 2.

**Changement de fichiers `.axaml` nécessaire** — à la différence de tous les lots 3a/3b (qui ne touchaient jamais les vues, seulement les ViewModels), ce lot modifie substantiellement `NotesView.axaml` : les 3 `ComboBox` doivent devenir liées à de vraies collections (au lieu de `ComboBoxItem` littéraux), et l'ancien tableau à 3 colonnes fixes est remplacé par les deux sous-vues décrites ci-dessus (liste d'évaluations, puis saisie). C'est un changement d'UI réel, pas une simple substitution de service — à traiter comme tel dans le plan (captures d'écran ou description précise de chaque état avant de coder, tests manuels de l'écran en plus des tests automatisés).

### 3. Hors périmètre explicite de ce lot

- **Onglet "Bulletins"** (moyennes/rang par classe via `SynthesePeriodeEleve`) — reste tel quel, données figées, aucun bouton câblé. Sa génération vit entièrement côté serveur (`GenererSynthesesPeriodeCommand`), jamais appelée par le client aujourd'hui ; le construire pour de vrai est un chantier à part, cohérent avec le fait que "Bulletins" est déjà identifié comme un domaine fonctionnel séparé dans le découpage des lots restants.
- **`BaremeNotation`** — non consommé par cet écran.
- **Création/modification de `PeriodeNotation`** — lecture seule dans ce lot ; une période doit déjà exister (créée via l'Api directement en attendant, ou dans un lot futur admin).
- **`JournalAuditNotes`** — dormant, hors périmètre.
- **Marquer un élève absent à une évaluation** (`Note.Absent` existe dans le domaine, l'Api le supporte) — l'écran de saisie de ce lot ne propose que la valeur numérique ; ajout futur simple une fois le mécanisme de base posé.
- **Modification/soumission/validation d'une évaluation** (`Evaluation.Soumettre`/`Valider` existent) — création uniquement dans ce lot.
- **Écrans "Fiche" et Emploi du temps** — toujours hors périmètre de tout le sous-projet 3 (rappel, aucun changement par rapport à la décision déjà prise).

### 4. Tests

Même patron que les lots 3a/3b : tests unitaires TDD sur chaque nouveau `Local*Repository` (`LocalEvaluationRepositoryTests`, `LocalNoteRepositoryTests`, `LocalTypeEvaluationRepositoryTests`, `LocalPeriodeNotationRepositoryTests`), une preuve bout-en-bout dans `SynchronisationBoutEnBoutTests.cs` couvrant le cycle complet : créer une `Evaluation` localement (après avoir semé `TypeEvaluation`/`PeriodeNotation`/`Classe`/`Matiere` via HTTP), synchroniser, créer une `Note` dessus sur un second appareil simulé après une synchro croisée, vérifier la lecture croisée. Pas de preuve dédiée pour `TypeEvaluation`/`PeriodeNotation` seules (entités de référence sans écran propre, même traitement qu'au lot 3b). Tests manuels de l'écran reconstruit (les 5 étapes du flux, section 2) avant de considérer la tâche UI terminée, en plus des tests automatisés — nécessaire puisque ce lot touche l'AXAML, contrairement aux lots précédents.

## Hors périmètre de ce sous-projet (rappel, hérité)

Voir `docs/superpowers/specs/2026-09-19-branchement-viewmodels-repositories-locaux-design.md` pour la liste complète des exclusions du sous-projet 3 dans son ensemble (rafraîchissement JWT, écran Conflits, flux de premier lancement, écrans Fiche, Emploi du temps).
