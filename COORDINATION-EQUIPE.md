# Coordination de travail — Sidikou & Kader

> **But de ce document** : que les deux personnes qui travaillent en parallèle
> sur ce dépôt ne touchent jamais aux mêmes fichiers pour le même résultat en
> même temps. Il complète `COLLABORATEUR-DEMARRAGE.md` (mise en route) et
> `docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md`
> (état détaillé du code) — lis les deux si ce n'est pas déjà fait.
>
> **Ce document est à double sens** : chacun le met à jour dès qu'il démarre
> ou termine un lot de travail. Ce n'est pas un panneau que l'un pose et que
> l'autre lit passivement.

Dernière mise à jour : 2026-09-16.

---

## 1. Le problème qu'on résout

L'étape 6 de la feuille de route de synchronisation (voir spec
`docs/superpowers/specs/2026-09-11-synchronisation-offline-first-design.md`)
couvre à elle seule : généraliser le registre de synchro à ~44 entités,
câbler les 37 ViewModels sur des repositories locaux, **et** journaliser les
écritures serveur dans `ChangementServeur`. C'est large, et deux personnes qui
attaquent cette étape sans découpage clair finissent par éditer les mêmes
ViewModels ou les mêmes fichiers de configuration EF pour deux résultats
différents — collision quasi garantie.

**Le découpage retenu** sépare le travail par nature de fichiers touchés, pas
par créativité de répartition : Sidikou reste sur le cœur du mécanisme
générique (registre + repositories locaux + câblage ViewModel), Kader prend
en charge un manque documenté et structurellement isolé : la journalisation
des écritures serveur.

**Recommandation explicitement rejetée** : câbler des écrans supplémentaires
en HTTP (`Service*.cs`) pour les 29 écrans encore statiques. Ce travail
serait directement écrasé par le câblage sur repositories locaux que Sidikou
va faire sur ces mêmes ViewModels dans l'étape 6 — double travail garanti sur
les mêmes fichiers, pas une option sûre malgré ce que suggérait la première
version de `COLLABORATEUR-DEMARRAGE.md`.

> **Mise à jour 2026-09-16** : Sidikou a démarré la tâche 6b
> (journalisation des écritures serveur) avant que le contrat de la
> section 3 n'ait été formellement validé entre les deux. **Kader
> n'attaque plus 6b** — c'est exactement le type de collision que ce
> document doit prévenir, donc on la corrige tout de suite plutôt que de
> laisser deux personnes avancer dessus. Kader se concentre sur les tâches
> 3 et 4 (section 2.2), qui restent 100% indépendantes du reste. Voir le
> journal en fin de document.

---

## 2. Qui fait quoi

### 2.1 Sidikou — Étape 6a : généralisation du mécanisme + câblage ViewModels

**Objectif** : étendre à toutes les entités restantes ce qui a été prouvé sur
`Eleve` et les 5 entités d'authentification, puis câbler les 37 ViewModels
sur des repositories locaux.

**Fichiers/zones concernés** (zone à ne PAS toucher sans coordination) :
- `src/GenieSoft.Domain/Common/` (`EntitesSynchronisables.cs`, `FusionChampsHelper.cs`)
- `src/GenieSoft.Persistence.Commun/` (configurations EF, `RegistreEntitesSynchronisablesEf.cs`)
- `src/GenieSoft.Infrastructure/Persistence/` (`GenieSoftDbContext.cs`, migrations)
- `src/GenieSoft.Client/GenieSoft.Client.Data/` (repositories locaux, `GenieSoftLocalDbContext.cs`, `MoteurSynchronisation.cs`)
- `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceAuthLocale.cs`
- Les 37 ViewModels (`src/GenieSoft.Client/GenieSoft.Client/ViewModels/**`) au moment de leur câblage sur repository local

### 2.2 Kader — Étape 6b : journalisation des écritures serveur

**Objectif** : faire en sorte que **toute** écriture serveur sur une entité
synchronisée produise une ligne dans `ChangementServeur` — aujourd'hui seul
`PousserChangementsHandler` (le chemin de push venant d'un client) le fait.
Sans ça, une entité créée directement côté serveur (amorçage, création
manuelle) n'est jamais visible d'un pull client — c'est la cause racine qui
empêche `ServiceAuthLocale` d'être utilisable en production (section 6bis du
document d'état).

**Fichiers concernés** — tous les Handlers de commande hors du dossier
`Synchronisation/` (liste établie le 2026-09-16 par recherche exhaustive,
58 fichiers, ~44 modules) :

```
AffectationsEnseignants/Commands/CreerAffectationEnseignant/CreerAffectationEnseignantHandler.cs
AlertesAbsence/Commands/ChangerStatutAlerteAbsence/ChangerStatutAlerteAbsenceHandler.cs
AlertesAbsence/Commands/CreerAlerteAbsence/CreerAlerteAbsenceHandler.cs
Amorcage/Commands/AmorcerEtablissement/AmorcerEtablissementHandler.cs
AnneesScolaires/Commands/CreerAnneeScolaire/CreerAnneeScolaireHandler.cs
Appareils/Commands/CreerAppareil/CreerAppareilHandler.cs
AutorisationsSortie/Commands/ChangerStatutAutorisationSortie/ChangerStatutAutorisationSortieHandler.cs
AutorisationsSortie/Commands/CreerAutorisationSortie/CreerAutorisationSortieHandler.cs
BaremesNotation/Commands/CreerBaremeNotation/CreerBaremeNotationHandler.cs
Bulletins/Commands/GenererBulletins/GenererBulletinsHandler.cs
Bulletins/Commands/PublierBulletin/PublierBulletinHandler.cs
Classes/Commands/CreerClasse/CreerClasseHandler.cs
CoefficientsMatiere/Commands/CreerCoefficientMatiere/CreerCoefficientMatiereHandler.cs
CreneauxEdt/Commands/CreerCreneau/CreerCreneauHandler.cs
CreneauxEdt/Commands/ModifierCreneau/ModifierCreneauHandler.cs
DocumentsEleve/Commands/CreerDocumentEleve/CreerDocumentEleveHandler.cs
DocumentsGeneres/Commands/CreerDocumentGenere/CreerDocumentGenereHandler.cs
Echeanciers/Commands/CreerEcheancier/CreerEcheancierHandler.cs
Eleves/Commands/ChangerStatutEleve/ChangerStatutEleveHandler.cs
Eleves/Commands/CreerEleve/CreerEleveHandler.cs
ElevesTuteurs/Commands/CreerEleveTuteur/CreerEleveTuteurHandler.cs
Enseignants/Commands/CreerEnseignant/CreerEnseignantHandler.cs
EtablissementCycles/Commands/ActiverCycle/ActiverCycleHandler.cs
Evaluations/Commands/CreerEvaluation/CreerEvaluationHandler.cs
Evaluations/Commands/SoumettreEvaluation/SoumettreEvaluationHandler.cs
Evaluations/Commands/ValiderEvaluation/ValiderEvaluationHandler.cs
Filieres/Commands/CreerFiliere/CreerFiliereHandler.cs
GabaritsBulletin/Commands/CreerGabaritBulletin/CreerGabaritBulletinHandler.cs
HistoriqueScolaire/Commands/CreerHistoriqueScolaire/CreerHistoriqueScolaireHandler.cs
IncidentsDisciplinaires/Commands/ChangerStatutIncidentDisciplinaire/ChangerStatutIncidentDisciplinaireHandler.cs
IncidentsDisciplinaires/Commands/CreerIncidentDisciplinaire/CreerIncidentDisciplinaireHandler.cs
Inscriptions/Commands/CreerInscription/CreerInscriptionHandler.cs
JournauxConflit/Commands/ChangerStatutJournalConflit/ChangerStatutJournalConflitHandler.cs
JournauxConflit/Commands/CreerJournalConflit/CreerJournalConflitHandler.cs
Matieres/Commands/CreerMatiere/CreerMatiereHandler.cs
ModesPaiement/Commands/CreerModePaiement/CreerModePaiementHandler.cs
MotifsAbsence/Commands/CreerMotifAbsence/CreerMotifAbsenceHandler.cs
NiveauxClasses/Commands/CreerNiveauClasse/CreerNiveauClasseHandler.cs
Notes/Commands/CreerNote/CreerNoteHandler.cs
Notes/Commands/ModifierNote/ModifierNoteHandler.cs
Paiements/Commands/CreerPaiement/CreerPaiementHandler.cs
PeriodesFrais/Commands/CreerPeriodeFrais/CreerPeriodeFraisHandler.cs
PeriodesNotation/Commands/CreerPeriodeNotation/CreerPeriodeNotationHandler.cs
Presences/Commands/CreerPresence/CreerPresenceHandler.cs
Presences/Commands/JustifierPresence/JustifierPresenceHandler.cs
Recus/Commands/AnnulerRecu/AnnulerRecuHandler.cs
Sanctions/Commands/ChangerStatutSanction/ChangerStatutSanctionHandler.cs
Sanctions/Commands/CreerSanction/CreerSanctionHandler.cs
StatutsEleves/Commands/CreerStatutEleve/CreerStatutEleveHandler.cs
StatutsEnseignants/Commands/CreerStatutEnseignant/CreerStatutEnseignantHandler.cs
SynthesesPeriodeEleve/Commands/GenererSynthesesPeriode/GenererSynthesesPeriodeHandler.cs
Tuteurs/Commands/CreerTuteur/CreerTuteurHandler.cs
TypesDocument/Commands/CreerTypeDocument/CreerTypeDocumentHandler.cs
TypesEvaluation/Commands/CreerTypeEvaluation/CreerTypeEvaluationHandler.cs
TypesFilieres/Commands/CreerTypeFiliere/CreerTypeFiliereHandler.cs
TypesFrais/Commands/CreerTypeFrais/CreerTypeFraisHandler.cs
TypesIncident/Commands/CreerTypeIncident/CreerTypeIncidentHandler.cs
TypesSanction/Commands/CreerTypeSanction/CreerTypeSanctionHandler.cs
Utilisateurs/Commands/CreerUtilisateur/CreerUtilisateurHandler.cs
```

(Base : `src/GenieSoft.Application/`. `AuthentifierUtilisateurHandler` est
exclu — il ne fait qu'authentifier, il n'écrit rien. Les tables append-only
listées dans la spec — `Paiement`, `Note`, `Presence`,
`IncidentDisciplinaire`, `JournalAudit` — restent dans la liste ci-dessus
car une insertion append-only doit quand même être journalisée pour qu'un
pull client la reçoive ; seule la fusion par champ ne s'applique pas à elles.
À revérifier un par un avec la spec au moment de l'implémentation, pas à
prendre pour argent comptant.)

**Note pour Kader** : cette liste a été établie le 2026-09-16 par recherche
exhaustive des Handlers de commande hors `Synchronisation/`. Si de nouveaux
modules sont ajoutés après cette date, relance la recherche avant de
considérer le travail terminé :
```bash
find src/GenieSoft.Application -path "*/Commands/*Handler.cs" -not -path "*Synchronisation*"
```

**Autres tâches indépendantes que Kader peut faire sans attendre le contrat
d'interface (section 3)** :
- Trancher la question .NET 8 vs .NET 10 côté backend (jamais décidée
  explicitement — voir section 4 du document d'état). Zéro collision.
- Brainstorming + spec de l'étape 7 (écran « Conflits à résoudre »).
  Uniquement des fichiers sous `docs/superpowers/`. Zéro collision.

---

## 3. Le seul point de coordination obligatoire

Le travail de Kader (6b) dépend d'UNE chose que Sidikou construit dans 6a :
un moyen générique d'écrire une ligne `ChangementServeur` depuis n'importe
quel Handler, sans dupliquer la logique de mapping déjà présente dans
`PousserChangementsHandler`.

**Avant que Kader ne commence à modifier un seul Handler**, les deux se
mettent d'accord sur :
1. Le nom et la signature exacts de ce point d'entrée — proposition de
   départ, à valider ou changer avec Sidikou :
   ```csharp
   // GenieSoft.Domain.Interfaces (ou GenieSoft.Application.Common.Interfaces)
   public interface IJournalChangementServeur
   {
       Task EnregistrerAsync(string nomTable, Guid enregistrementId,
                              TypeOperationSynchro typeOperation,
                              CancellationToken cancellationToken = default);
   }
   ```
2. Où vit l'implémentation (probablement `GenieSoft.Infrastructure`, aux
   côtés de `RegistreEntitesSynchronisablesEf`) et comment elle est injectée
   dans les Handlers (constructeur, comme n'importe quelle autre dépendance
   MediatR).
3. Est-ce que l'écriture se fait automatiquement via un intercepteur
   `SaveChanges` côté serveur (symétrique à l'Outbox côté client, section
   "Le mécanisme de suivi des changements" de la spec) — **auquel cas Kader
   n'a rien à faire dans les 58 Handlers**, tout est automatique — ou
   manuellement Handler par Handler. **Cette question doit être tranchée
   avant de commencer 6b** : un intercepteur générique est plus proche de
   l'esprit "mécanisme unique" de la spec et évite d'éditer 58 fichiers un
   par un.

**Tant que ce point n'est pas tranché avec Sidikou, Kader travaille sur les
deux tâches indépendantes de la section 2.2 (décision .NET, spec étape 7).**

---

## 4. Feuille de route complète (A → Z)

| # | Phase | Contenu | Qui | Dépend de |
|---|---|---|---|---|
| 0 | Maintenant | Accord sur le contrat `IJournalChangementServeur` (ou décision "intercepteur automatique") | Sidikou + Kader | — |
| 1 | 6a | Généralisation registre + repositories locaux + câblage ViewModels (~44 entités, 37 écrans) | Sidikou | Phase 0 |
| 2 | 6b | ~~Journalisation des écritures serveur~~ — **reprise par Sidikou le 2026-09-16**, retirée du plan de Kader | Sidikou | Phase 0 |
| 3 | Parallèle | Décision .NET 8 vs .NET 10 | Kader | — |
| 4 | Parallèle | Spec étape 7 : écran « Conflits à résoudre » (brainstorming + doc) | Kader | — |
| 5 | 7 | Câblage des 29 écrans restants **sur repositories locaux** (pas HTTP) | Sidikou + Kader, répartis par lot d'écrans | Phases 1, 2 fusionnées et testées |
| 6 | 8 | Implémentation de l'écran « Conflits à résoudre » | À définir | Phase 4 (spec validée) + Phase 1 |
| 7 | 9 | Flux de premier lancement d'un poste (base vide → pull initial forcé → écran d'attente) | À définir | Phase 5 bien avancée |
| 8 | 10 | Activer `ServiceAuthLocale` par défaut dans `ConnexionViewModel` | À définir | Phase 7 |
| 9 | 11 | Re-câbler les 8 écrans Phase I (HTTP → repositories locaux) — dette technique déjà connue | À définir | Phases 5, 8 |
| 10 | 12 | Durcissement : retry/backoff réseau du moteur, chiffrement SQLite (SQLCipher) si retenu | À définir | Tout ce qui précède |
| 11 | 13 | Tests de charge / pilote réel dans un établissement | Les deux | Phase 10 |

---

## 5. Comment fusionner sans problème (recommandation git)

**Constat de départ (vérifié le 2026-09-16)** : tout le travail se fait
aujourd'hui directement sur `main`, sans branche ni worktree. C'est la
vraie source de risque de mélange — pas seulement le choix des tâches.
Voici les règles à appliquer à partir de maintenant.

### 5.1 Une branche par lot de travail, jamais de commit direct sur `main`

```bash
git checkout main
git pull
git checkout -b etape6b-journalisation-ecritures-serveur   # Kader
git checkout -b etape6a-generalisation-registre             # Sidikou
```

Nomme la branche par le **lot de travail**, pas par personne — ça rend
l'objet du travail visible dans `git branch -a` pour l'autre. Utilise le
skill `using-git-worktrees` déjà présent dans ce dépôt
(`.claude/skills/using-git-worktrees/`) pour isoler chaque branche dans son
propre dossier de travail — ça évite d'avoir à stasher/switcher en
permanence et protège le travail en cours de l'un pendant que l'autre teste
son propre code sur la même machine.

### 5.2 Se resynchroniser avant chaque session, pas de temps en temps

```bash
git fetch origin
git pull origin main   # ou rebase sur main si ta branche a déjà des commits
```

À faire **au début de chaque session de travail**, sans exception — pas
seulement le matin.

### 5.3 Pousser souvent, même sans Pull Request formelle

```bash
git push -u origin etape6b-journalisation-ecritures-serveur
```

Pousser régulièrement permet à l'autre de voir où tu en es
(`git log origin/<ta-branche>`) sans avoir à te le demander. Ne garde pas
une semaine de travail non poussée sur ta machine.

### 5.4 Prévenir AVANT de toucher un fichier à fort risque, jamais après

Fichiers qui, par construction, sont modifiés par plusieurs lots de travail
à la fois — coordination obligatoire avant d'y toucher, même en dehors des
zones listées en section 2 :
- `src/GenieSoft.Infrastructure/Persistence/GenieSoftDbContext.cs`
- `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`
- `src/GenieSoft.Persistence.Commun/RegistreEntitesSynchronisablesEf.cs`
- Tout fichier sous `Migrations/`
- `src/GenieSoft.Client/Directory.Packages.props` et tout autre
  `Directory.Packages.props` du dépôt

### 5.5 Migrations EF Core — la règle la plus importante

**Une migration EF ne se fusionne pas proprement avec un merge Git
classique.** Deux migrations générées en parallèle depuis des états de base
divergents cassent l'historique de migration (`ModelSnapshot.cs` en
conflit, ordre d'application ambigu).

Règle : **une seule personne génère une migration à la fois**. Si les deux
ont besoin d'ajouter des colonnes/tables la même semaine :
1. Décider qui génère en premier (en général celui dont le travail est prêt
   en premier).
2. Cette personne merge sa migration dans `main`.
3. L'autre personne **rebase sa branche sur `main` à jour** et **régénère**
   sa migration depuis cette base — ne jamais essayer de fusionner deux
   fichiers de migration à la main.

### 5.6 Merger par petits incréments fréquents

Ne garde pas tout un lot de travail (ex. les 58 Handlers de 6b) pour un seul
gros merge en fin de lot. Découpe en sous-lots testables et merge chacun dès
qu'il est vert — ça réduit la taille de chaque conflit potentiel et donne à
l'autre une visibilité continue sur `main`.

### 5.7 À la fin de chaque lot : le skill `finishing-a-development-branch`

Utilise le skill déjà présent dans ce dépôt
(`.claude/skills/finishing-a-development-branch/`) : il vérifie que la
suite de tests concernée est verte, propose le choix merge local / Pull
Request / garder la branche, et nettoie le worktree — plutôt que de merger
à la main et oublier une étape.

### 5.8 Ce document se met à jour à deux

Dès que tu démarres ou termines un lot de la section 4, mets à jour la
colonne "Qui" / ajoute une ligne dans le journal ci-dessous. Ce n'est pas
à Sidikou seul de tenir ce fichier à jour.

---

## 6. Journal de coordination

> Ajoute une ligne à chaque démarrage/fin de lot, avec la date. Ne supprime
> jamais une ligne existante — barre-la (`~~texte~~`) si elle est obsolète.

| Date | Qui | Événement |
|---|---|---|
| 2026-09-16 | Kader | Document créé, répartition initiale proposée |
| 2026-09-16 | Kader | Collision détectée : Sidikou a démarré 6b sans attendre le contrat de la section 3. 6b retirée du plan de Kader, laissée entièrement à Sidikou. Kader se concentre sur les tâches 3 (.NET 8/10) et 4 (spec étape 7). |
