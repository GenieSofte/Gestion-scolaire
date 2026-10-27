# Carte scolaire — lot 3 : les cartes d'une classe ou d'une sélection

> Exécution en ligne, tâche par tâche, test d'abord. Cases à cocher = suivi réel.

**But :** sortir en une fois les cartes de toute une classe ou des élèves cochés dans la liste : PDF une carte par page (CR80), planche A4 de
10 cartes avec traits de coupe, images PNG dans un ZIP, impression ; avec la préparation (qui est prête, qui ne l'est pas et pourquoi) et
l'avancement. Le registre des cartes devient visible dans Documents (filtre « Cartes scolaires »).

**Spec :** RAPPORT.md §127.6-C, §127.6-F, §127.7 lot 3 ; carte du lot 2 (§129), inchangée.

## Contraintes
- La carte de chaque élève est exactement celle du lot 2 (même constructeur, même vue).
- Un élève dont la carte est refusée (donnée manquante, nom trop long) n'est jamais exporté ; le message le dit.
- Chaque élève exporté sans carte valable pour l'année reçoit sa carte (établie avant l'écriture du fichier) ; un élève qui en a déjà une
  garde son numéro, et sa sortie est consignée comme réimpression après un export réussi.
- Hors ligne d'abord, messages sans texte technique, un succès et un échec par action, écrans 420, 900 et 1 366 px.

## Tâches
- [x] **T1 Préparation** — registre de tout l'établissement (`ObtenirCartesAsync`), `PreparationCartesScolaires` (fonction pure) :
  pour chaque élève, état « Prête », « Sans photo », « Refusée : motif », « Non inscrit », numéro (valable ou à venir), document. Tests.
- [x] **T2 Planche A4 et ZIP** — `PlancheCartesView` (A4, 2 × 5 cartes CR80 jointives, traits de coupe dans les marges), PDF
  multipage CR80, PDF planche, ZIP de PNG à 300 ppp, avancement « Création des cartes : 12 sur 38… ». Tests de rendu.
- [x] **T3 Écran « Cartes de la classe »** — année, classe, élèves cochables avec recherche et pastille d'état, résumé de préparation,
  aperçu de l'élève choisi, Exporter ▾ (cartes PDF, planche A4, images ZIP), Imprimer ▾ (planche A4, cartes CR80), messages ;
  accès depuis la liste des élèves (« Générer les cartes (n) », 1 élève ou plus) et le menu Élèves. Tests VM et vues.
- [x] **T4 Registre dans Documents** — filtre « Cartes scolaires » : numéro, élève, classe, émise le, par, statut ; « Voir » ouvre la carte
  de l'élève (remplacer, déclarer perdue, imprimer à nouveau s'y trouvent). Tests.
- [ ] **T5 Vérification et rapport** — builds, suites de tests, captures, RAPPORT §130.
