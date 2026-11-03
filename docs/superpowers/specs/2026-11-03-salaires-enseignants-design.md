# Salaires des enseignants — design

Date : 2026-11-03. Demandé par Sidikou. Décisions prises avec lui :

- salaire prévu sur l'enseignant, mensuel **ou** horaire ;
- paiement enregistré comme une **dépense** (Finances > Dépenses) ;
- salaires visibles et gérés par l'**administrateur et le comptable** seulement, jamais par l'enseignant ni par les autres rôles, ni à
  l'écran ni dans les données synchronisées sur leur poste.

Hors périmètre : retenues, primes, avances distinctes, bulletin de paie imprimable, salaires du personnel non enseignant.

## 1. Données

### 1.1 Salaire prévu : nouvelle table `remunerationenseignant`

Entité `RemunerationEnseignant` (`EntiteEtablissement`, synchronisée) :

| Champ | Type | Règle |
|---|---|---|
| `EnseignantId` | Guid | obligatoire ; un seul salaire prévu actif par enseignant |
| `Mode` | `ModeRemuneration` (`Mensuel` = 1, `Horaire` = 2) | obligatoire |
| `Montant` | decimal(12,2) | > 0 : salaire du mois (`Mensuel`) ou prix d'une heure (`Horaire`) |

`Modifier(mode, montant, maintenant)` change le salaire prévu. Pas d'archivage : un enseignant archivé garde son salaire prévu.

Table à part plutôt qu'un champ de la fiche : la fiche enseignant descend sur tous les postes qui consultent les enseignants ; une table
entière se filtre par un seul droit de lecture, sans risque d'oublier un écran.

### 1.2 Paiement : la dépense reçoit trois champs facultatifs

| Champ | Type | Règle |
|---|---|---|
| `EnseignantId` | Guid? | l'enseignant payé |
| `MoisPaye` | DateTime? | premier jour du mois payé, en UTC |
| `NombreHeures` | decimal(6,2)? | heures payées, pour un salaire horaire ; de 0 à 400 |

Règles du domaine (`Depense`) :

- `EnseignantId` renseigné ⇔ catégorie « Salaires des enseignants » ; `MoisPaye` est alors obligatoire ;
- `NombreHeures` seulement avec `EnseignantId` ;
- `Fournisseur` reçoit le nom de l'enseignant (champ obligatoire existant, affiché tel quel dans l'onglet Dépenses).

Plusieurs dépenses pour le même enseignant et le même mois sont permises (avance puis solde). Une dépense annulée ne compte plus.

### 1.3 Catégorie système « Salaires des enseignants »

Aucune catégorie de dépense n'est fournie d'office aujourd'hui. Celle-ci l'est : `CategorieDepense` système (`Systeme = true`,
`EtablissementId = null`) avec un identifiant fixe, posée par `HasData` dans `CategorieDepenseConfiguration`, donc par une migration du
serveur **et** une du poste (aucun aller-retour de synchronisation). Constante `CategorieDepense.IdSalairesEnseignants`.

Elle est retirée de la liste du formulaire « Enregistrer une dépense » : un salaire ne passe que par le paiement dédié (section 3.3),
qui garantit l'enseignant et le mois.

## 2. Droits et synchronisation

| Action | Droit |
|---|---|
| Voir les salaires prévus et l'onglet Salaires | `depense.consulter` |
| Définir ou modifier un salaire prévu | `depense.creer` |
| Payer un salaire | `depense.creer` |
| Annuler un paiement | `depense.annuler` (existant) |

Aucun nouveau code de permission : ce sont les droits des dépenses, déjà accordés à l'administrateur et au comptable.

- **Téléchargement** (`TirerChangementsHandler.PermissionsLectureParTable`) : `remunerationenseignant` → `depense.consulter`. Les
  dépenses descendent déjà sous `depense.consulter`.
- **Envoi** (`DroitsPoussee`) : `remunerationenseignant`, création et modification → `depense.creer`. Décision écrite, sinon
  `DroitsPousseeTests.Chaque_table_synchronisee_a_une_decision_ecrite` échoue.
- **Revérification au serveur** (`PousserChangementsHandler.VerifierReglesMetier`) : la fusion par réflexion contourne le constructeur,
  donc le serveur rejoue les règles des sections 1.1 et 1.2 (montant > 0, mode connu — déjà vérifié pour les énumérations —, cohérence
  catégorie / enseignant / mois, heures bornées, un seul salaire prévu par enseignant). L'enseignant référencé doit être de l'école
  (contrôle des liens existant).
- **Services locaux** : `GardeDroits.Exiger` en tête de chaque méthode mutante, comme les autres services.
- **Journal d'audit** : définir ou modifier un salaire prévu est tracé (module Finances), avec l'ancien et le nouveau montant. Le journal
  n'est lisible que par `journal_audit.consulter` (administrateur).

Pas de route REST pour le salaire prévu : comme les autres écritures du poste, il passe par la base locale et la synchronisation. La route
`POST api/depenses` accepte les trois nouveaux champs, avec les mêmes règles.

## 3. Écrans (zone de Saino Kader : section 3 de `COLLABORATEUR-DEMARRAGE.md` mise à jour avant de commencer)

### 3.1 Fiche enseignant : carte « Rémunération »

Visible seulement avec `depense.consulter`. Affiche « 150 000 FCFA par mois » ou « 2 000 FCFA de l'heure », ou « Aucun salaire prévu ».
Bouton « Définir » / « Modifier » avec `depense.creer`, qui ouvre la modale `DefinirRemunerationView` (mode, montant).

### 3.2 Finances : quatrième onglet « Salaires »

Visible seulement avec `depense.consulter`. Un sélecteur de mois (mois en cours par défaut). Une ligne par enseignant actif, plus les
enseignants archivés payés ce mois-là :

| Colonne | Contenu |
|---|---|
| Enseignant | nom |
| Prévu | mensuel : le montant ; horaire : « 2 000 FCFA/h » ; sinon « Aucun salaire prévu » |
| Payé ce mois | somme des paiements non annulés de ce mois |
| Reste | mensuel : prévu − payé (« Trop payé : X » si négatif) ; horaire : vide |
| État | Payé, Partiel, Non payé, Sans salaire prévu |
| Action | « Payer » (avec `depense.creer`) |

Totaux du mois en tête : prévu (mensuels seulement), payé, reste.

### 3.3 Modale « Payer le salaire »

Enseignant et mois fixés par la ligne. Champs : nombre d'heures (salaire horaire seulement ; le montant se recalcule), montant (proposé :
le reste du mois pour un mensuel, taux × heures pour un horaire ; toujours modifiable), date, mode de paiement, référence, description.

Si l'enseignant a déjà reçu un paiement ce mois-ci, la modale le dit (« Déjà payé ce mois : 100 000 FCFA ») ; si le mois est déjà
entièrement payé, l'enregistrement demande une confirmation explicite. Deux postes hors ligne peuvent quand même payer deux fois : la
vue le montre (« Trop payé ») et l'annulation d'une dépense corrige.

## 4. Tests

- Domaine : règles de `RemunerationEnseignant` et des trois champs de `Depense`.
- Application : revérification au push (montant, cohérence, heures, unicité), décisions de `DroitsPoussee`, lecture refusée sans
  `depense.consulter`.
- Poste : un test « rôle sans droit → refus » par méthode mutante ; calcul de l'onglet Salaires (payé, partiel, trop payé, annulé ignoré,
  horaire) ; proposition du montant ; confirmation d'un double paiement ; carte et onglet masqués sans le droit ; catégorie retirée du
  formulaire générique.
- Migrations : serveur et poste ; rattrapage des vieilles bases (`MigrationsLocales`, colonnes postérieures retirées).

## 5. Découpage

1. Domaine, configuration, migrations, catégorie système.
2. Synchronisation : lecture, envoi, revérification.
3. Services locaux et onglet Salaires (calcul).
4. Écrans : carte de la fiche, onglet, deux modales.
