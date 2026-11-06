# Note de conduite par défaut — design

Date : 2026-11-06. Demandé par Sidikou. Décisions prises avec lui :

- une **seule** note de conduite par défaut pour toute l'école (Paramètres › Académique › Règles), vide = rien ne change ;
- quand elle est remplie, les évaluations de conduite saisies **ne comptent plus** : la conduite vaut le défaut, ou la note fixée
  au conseil de classe ;
- le conseil de classe peut seulement **baisser** la note (de 0 au défaut), avec un motif obligatoire, tracé au journal d'audit ;
- absences non justifiées et sanctions de la période affichées à côté, en lecture seule ; **aucune baisse automatique**.

Hors périmètre : barème automatique (points retirés par absence ou sanction), défaut différent par cycle ou par modèle de bulletin,
note de conduite au-dessus du défaut, suggestion de l'appréciation (« Bien », « Passable »…) d'après la note.

> **Révision du 2026-11-06 (après essai de Sidikou)** : la conduite ne passe plus par une matière. Avec une note par défaut, le moteur
> donne à chaque élève une conduite automatique hors des matières (`ResultatEleveCalcul.Conduite`), comptée dans le total avec un
> nouveau réglage `Etablissement.CoefficientConduite` (vide = 1, de 0 exclu à 20). Une matière Conduite et ses évaluations sont alors
> écartées. Un élève sans aucune note dans les matières n'a pas de moyenne. Sur le bulletin, la conduite est une ligne grisée
> « CONDUITE » juste au-dessus de « TOTAL ». Les sections 2 (« un niveau sans matière Conduite n'a pas de conduite ») et 3.3 ci-dessous
> sont remplacées par cette révision.

## 1. Données

### 1.1 Réglage de l'école

`Etablissement.NoteConduiteParDefaut` : `decimal(4,2)?`, vide par défaut, de 0 à 20, deux décimales au plus.
Modifié par `ModifierParametresAcademiques(...)` (nouveau paramètre facultatif en fin de liste), avec le même droit qu'aujourd'hui.

### 1.2 Décision du conseil de classe

`DecisionConseilClasse` reçoit deux champs facultatifs :

| Champ | Type | Règle |
|---|---|---|
| `NoteConduite` | decimal(4,2)? | de 0 au défaut de l'école, deux décimales au plus ; vide = l'élève garde le défaut |
| `MotifConduite` | string? (200) | obligatoire quand `NoteConduite` est renseignée |

Une note égale au défaut est enregistrée **vide** (ce n'est pas une baisse) ; son motif est alors effacé.

Règles du domaine, dans une fonction pure `ReglesConseilClasse.ValiderNoteConduite(note, motif, defaut)` partagée par le constructeur,
`Enregistrer(...)` et le serveur à la poussée :

- note renseignée sans défaut d'école → refusée (« L'école n'a pas de note de conduite par défaut ») ;
- note < 0 ou > défaut → refusée (« La note de conduite doit être comprise entre 0 et 18 ») ;
- note renseignée sans motif → refusée (« Indiquez le motif de la baisse de conduite ») ;
- plus de deux décimales → refusée.

## 2. Calcul (moteur des bulletins)

`EntreeCalculBulletin` reçoit deux paramètres facultatifs en fin de liste :
`NoteConduiteParDefaut` (`decimal?`) et `NotesConduiteConseil` (`IReadOnlyDictionary<Guid, decimal>?`, par élève).

Quand `NoteConduiteParDefaut` est renseignée, pour la matière de nature `Conduite` :

- moyenne de l'élève = `min(note du conseil, défaut)` si le conseil en a fixé une, sinon le défaut ;
  le `min` couvre une école qui baisse son défaut après coup : une ancienne note du conseil ne dépasse jamais le nouveau défaut ;
- les évaluations de la matière Conduite sont ignorées (elles ne figurent pas non plus dans le détail du calcul) ;
- le détail du calcul devient « 18,00 (note par défaut) » ou « 14,00 (fixée au conseil de classe) » ; le motif reste dans la décision et le
  journal d'audit ;
- la conduite entre dans la moyenne générale avec son coefficient et sert aux distinctions à conduite minimale, comme aujourd'hui ;
- un niveau sans matière Conduite avec coefficient n'a pas de conduite : le réglage ne crée rien.

Quand le réglage est vide, le calcul est **identique à aujourd'hui** (les notes du conseil éventuelles sont ignorées, pas effacées).

Mêmes entrées des deux côtés, donc même résultat :

- poste : `ServiceApercuBulletin` lit le réglage (établissement local) et les décisions du conseil de la classe et de la période ;
- serveur : `GenererSynthesesPeriodeHandler` lit le réglage et les décisions du conseil (nouveau dépôt en lecture
  `IDecisionConseilClasseRepository.ObtenirParClassePeriodeAsync`).

## 3. Écrans

### 3.1 Paramètres › Académique › Règles

Ligne « Note de conduite par défaut (sur 20) » dans la carte « Règles de fonctionnement » : champ numérique vide ou de 0 à 20, enregistré
avec les autres règles (même bouton, même droit). Texte d'aide : « Laissez vide pour noter la conduite par des évaluations. Si vous la
remplissez, chaque élève reçoit cette note, que le conseil de classe peut baisser. Chaque niveau doit avoir une matière Conduite avec un
coefficient. »

### 3.2 Fenêtre du conseil de classe

Seulement quand l'école a une note de conduite par défaut, chaque ligne d'élève reçoit :

- « Conduite /20 », préremplie avec la note retenue (celle du conseil, sinon le défaut) ;
- en lecture seule : « N absence(s) non justifiée(s) · N sanction(s) » sur les dates de la période ;
- « Motif de la baisse », visible et obligatoire dès que la note est sous le défaut ;
- messages sous le champ pour une note hors bornes ou un motif manquant ; « Enregistrer le conseil de classe » reste refusé tant
  qu'une ligne est invalide (même règle que le motif d'écart existant).

L'appréciation de conduite en texte reste inchangée.

### 3.3 Bulletin

Rien à dessiner : la ligne Conduite affiche la note retenue. Régénérer un bulletin publié après le conseil le passe « Corrigé », comme
aujourd'hui.

## 4. Journal d'audit, droits, synchronisation

- **Audit** : chaque enregistrement du conseil qui change la note de conduite d'un élève écrit une ligne (module Bulletin) : élève,
  ancienne et nouvelle note, motif, auteur. Le changement du réglage de l'école est journalisé comme les autres règles.
- **Droits** : aucun nouveau code. Note et motif suivent les autres décisions du conseil : décider = `bulletin.generer`, lire =
  `bulletin.consulter` ; le réglage suit les paramètres académiques.
- **Synchronisation** : pas de nouvelle table. Colonnes ajoutées à `decisionconseilclasse` (2) et `etablissement` (1). Migrations
  serveur et poste `NoteConduiteParDefaut` (**38 migrations locales attendues**). `PousserChangementsHandler.VerifierReglesMetier`
  rejoue `ValiderNoteConduite` (avec le défaut de l'école lu côté serveur) et les bornes du réglage, la fusion par réflexion contournant
  les constructeurs.

## 5. Tests

- Domaine : `ValiderNoteConduite` (bornes, motif, décimales, sans défaut, note égale au défaut enregistrée vide) ; réglage de 0 à 20.
- Moteur : réglage vide = résultat inchangé ; défaut seul ; note du conseil ; évaluations de conduite ignorées ; `min` après une baisse
  du défaut ; distinction à conduite minimale ; niveau sans matière Conduite.
- Serveur : synthèses avec note du conseil ; poussée refusée (au-dessus du défaut, sans motif, sans défaut d'école).
- Poste : aperçu du bulletin = même chiffre que les synthèses du serveur pour les mêmes données ; fenêtre du conseil (préremplissage,
  motif obligatoire, refus au-dessus du défaut, compteurs d'absences et de sanctions) ; écran des règles (enregistrement, bornes).

## 6. Zone du collègue

`ConseilClasseView`, `ConseilClasseViewModel`, `LignesConseil`, `ReglesAcademiquesView`, `ReglesAcademiquesViewModel` et leurs tests
sont dans la zone de Saino Kader : exception ponctuelle écrite dans la section 3 de `COLLABORATEUR-DEMARRAGE.md` avant d'y toucher.
