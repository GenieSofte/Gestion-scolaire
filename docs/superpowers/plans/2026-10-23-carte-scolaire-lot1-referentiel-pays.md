# Carte scolaire — lot 1 : référentiel des pays et mentions officielles

> Exécution en ligne (executing-plans), tâche par tâche, test d'abord. Cases à cocher = suivi réel.

**But :** plus aucune donnée propre à un pays dans le code. Un pays est une fiche de données gérée dans le dashboard de
contrôle ; l'établissement en reçoit une copie (synchronisée vers les postes, donc hors ligne) ; l'école saisit et corrige
ses mentions officielles (État, devise, ministères, direction régionale) dans Paramètres › Identité.

**Spec :** RAPPORT.md §127 (en particulier §127.4, §127.6-D et la révision §127.10), validée le 2026-10-23.

## Contraintes globales
- Hors ligne d'abord : le poste lit et écrit sa base SQLite ; la synchronisation transporte les champs de `Etablissement`.
- Les données du pays copiées dans l'établissement (`NomPays`, `CouleursDrapeau`, `RegionsPays`) sont **faisant autorité côté
  serveur** : jamais poussables par un poste (`ChampsServeurAuthoritatifsParTable`).
- Les mentions de l'école (`IntituleEtat`, `DeviseNationale`, `MinistereGeneral`, `MinistereProfessionnel`,
  `DirectionRegionale`) sont modifiables par `etablissement.modifier`, validées dans le Domaine (`Garde.Longueur`) et à l'écran.
- Bornes : nom du pays 100 ; intitulé de l'État 100 (obligatoire) ; devise nationale 100 ; ministère 250 ; libellé de direction
  régionale 30 ; direction régionale 100 ; une région 100, 60 régions au plus ; couleurs : 1 à 3 couleurs `#RRGGBB`.
- Les écritures du dashboard passent par l'API, clé `X-Cle-Dashboard-Etablissements` (comparaison à temps constant), jamais
  par le rôle de lecture.
- Messages : propres à chaque action, aucun texte technique.
- Toute configuration partagée (`Persistence.Commun`) → **deux** migrations (serveur et poste).

## Tâches
- [x] **T1 Domaine** — `Pays` : intitulé de l'État, devise nationale, couleurs du drapeau, libellé de direction régionale,
  régions ; création et modification validées. `Etablissement` : 8 champs, `AppliquerPays(pays, initialiserMentions)`,
  `ModifierMentionsOfficielles(...)`, `DirectionRegionaleProposee(region)`. Tests `PaysTests`, `EtablissementTests`.
- [x] **T2 Persistance et migrations** — colonnes (Persistence.Commun pour l'établissement, Infrastructure pour le pays), fiche
  du Niger complétée, données existantes remplies, droit de lecture du dashboard sur `pays` ; migrations serveur et poste.
- [x] **T3 Application** — amorçage : copie du pays et mentions initiales ; `CreerPays`, `ModifierPays` (propage aux
  établissements du pays), `ObtenirPays` ; identité étendue aux mentions ; champs du pays protégés au push. Tests.
- [x] **T4 Api** — `PaysController` (clé du dashboard), DTO et requête d'identité étendus. Tests.
- [x] **T5 Dashboard** — pages « Pays » (liste, fiche), relais d'écriture, lecture ; « Nouvel établissement » : liste des pays
  au lieu d'un code tapé. Tests.
- [x] **T6 Poste — Paramètres › Identité** — pays en lecture seule, région saisie avec suggestions, carte « Mentions
  officielles » (avec aperçu), validation vivante, enregistrement/annulation communs. Tests VM et vues.
- [x] **T7 Poste — documents** — en-tête : intitulé de l'État et ligne de tutelle (ministère selon le type d'enseignement,
  direction régionale) sur bulletin, reçu, certificat (écran, PDF, Word) ; fin de `LignePays`. Amorçage du poste : pays
  choisi dans la liste renvoyée par l'API. Tests.
- [x] **T8 Vérification et rapport** — builds, suites de tests concernées, captures réelles, RAPPORT §128.
