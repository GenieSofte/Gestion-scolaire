# Carte scolaire — lot 2 : la carte d'un élève

> Exécution en ligne (executing-plans), tâche par tâche, test d'abord. Cases à cocher = suivi réel.

**But :** la vraie carte d'identité scolaire d'un élève, une face, au format CR80, **dessinée exactement comme
`PLAN/carte-scolaire/maquette-carte-recommandee.png`**. Elle est exportée en PDF et en PNG, imprimée, et inscrite dans un
registre (numéro, rang d'émission, remplacement). Plus aucune donnée inventée à l'écran.

**Spec :** RAPPORT.md §127.6 (A à G), §127.7 lot 2, validée le 2026-10-23 ; mentions officielles du §128 (lot 1).

## Ce que la carte montre (maquette)
- Filet aux couleurs du drapeau (copie du pays dans l'établissement).
- En-tête centré :
  - logo à gauche (sinon pastille ronde aux initiales de l'école, à la couleur de la carte) ;
  - intitulé de l'État en majuscules, devise ;
  - ministère **selon la classe** : général ou professionnel ;
  - direction régionale ;
  - nom de l'école en majuscules ;
  - ville · téléphone.
- Bandeau à la couleur de la carte : « CARTE D'IDENTITÉ SCOLAIRE », année « 2026 – 2027 ».
- Corps :
  - photo 3:4, ou silhouette pour une photo à coller, avec le numéro de carte dessous ;
  - Nom (MAJUSCULES) ;
  - Prénoms ;
  - « Né le / Née le / Né(e) le » date « à » lieu ;
  - « Classe » (général) ou « Section » (professionnel) ;
  - Matricule ;
  - Contact d'urgence (tuteur marqué contact d'urgence, facultatif).
- Bas droite : fonction du signataire (« Le Directeur »), zone de signature et de cachet, nom du signataire.
- Hors de ce lot, emplacements gardés à leur place exacte :
  - QR de vérification (lot 6) : zone réservée vide ;
  - images de signature et de cachet (lot 4) : zone vide, à signer et tamponner à la main ;
  - photo synchronisée (lot 5) : la photo du poste est utilisée si elle existe.

## Contraintes globales
- Hors ligne d'abord : l'émission d'une carte s'écrit dans la base du poste et se synchronise ; le serveur revalide.
- Numéro = matricule · année sur deux chiffres · rang (« CSB-0142 · 26 · 1 ») : unique sans compteur partagé.
- Une seule carte valable par élève et par année ; « Valable » → « Remplacée » ou « Perdue », jamais l'inverse.
- Couleur de la carte : une des six teintes (vert, bleu nuit, bordeaux, terre, ardoise, indigo), choisie par l'école.
- Ligne vide = ligne absente ; aucun texte technique ; un nom trop long est refusé, jamais tronqué.
- Messages : un succès et un échec propres à chaque action (§127.6-F).
- Écran : 1 366, 900 et 420 px ; aperçu aux proportions exactes (Viewbox), jamais une largeur en pixels.

## Tâches
- [x] **T1 Domaine** — `CarteScolaire` (EntiteEtablissement) : élève, inscription, année, rang, numéro, statut, émise le/par,
  motif ; `Emettre`, `Remplacer(motif)`, `DeclarerPerdue(motif)` ; `Etablissement.CouleurCarte` (six valeurs). Tests.
- [x] **T2 Persistance, droits, synchro** — configuration commune, migrations serveur et poste, permissions
  `carte_scolaire.emettre` et `carte_scolaire.remplacer` (semis, rôles), push revalidé (droit, unicité). Tests.
- [x] **T3 Constructeur** — `ConstructeurCarteScolaire` (fonction pure) → `DocumentCarteScolaire` : accords, Classe/Section,
  ministère, initiales, numéro, lignes absentes, nom long réduit puis refusé. Tests.
- [x] **T4 Page CR80** — `DocumentCarteScolaireView` (85,6 × 54 mm, grille en mm) ; moteur d'export paramétré par le format
  de page ; PDF au format carte ; PNG 300 dpi (1 011 × 638 px). Tests de rendu et capture comparée à la maquette.
- [x] **T5 Écran et registre** — `CarteScolaireViewModel` refondu : chargement réel, aperçu, « Taille réelle », exporter PDF,
  image, imprimer, émission au premier export, réimpression (même numéro), remplacer (motif), déclarer perdue ;
  B3 (« Retour à la fiche » de la carte et du certificat) et B5 (plus d'élève inventé). Couleur de la carte dans
  Paramètres › Identité. Tests VM et vues (420, 900, 1 366 px).
- [x] **T6 Vérification et rapport** — builds, suites de tests, captures réelles, RAPPORT §129.
