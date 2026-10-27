# Carte scolaire — lot 6 : QR de vérification

> Exécution en ligne, tâche par tâche, test d'abord. Cases à cocher = suivi réel.

**But :** une carte fausse ou remplacée se repère, sur n'importe quel poste de l'école, même hors ligne.

**Spec :** RAPPORT.md §127.7 lot 6. **Décisions de l'utilisateur (2026-10-26)** : code de contrôle HMAC avec une clé secrète de l'école ;
pas de vérification publique par téléphone ; lecture par douchette USB (clavier) ou saisie manuelle, pas de webcam.

## Contraintes
- Le QR ne contient **aucune donnée personnelle** : `GSC1|<numéro de carte>|<code>`.
- Code de contrôle : HMAC-SHA256(clé de l'école, numéro), 8 caractères d'un alphabet sans ambiguïté (ni 0/O ni 1/I), imprimé sous le QR
  (« ABCD-EFGH ») pour la saisie à la main.
- Clé : 32 octets aléatoires par établissement, créée par le serveur (nouvel établissement : à la création ; existants : par la migration),
  synchronisée vers les postes (base chiffrée), **jamais modifiable depuis un poste** (champ serveur-autoritaire), jamais affichée.
- Écran « Vérifier une carte » : un seul champ (la douchette tape le contenu du QR puis Entrée) ou numéro + code ; verdicts : fausse, valable
  (photo, nom, classe, année enregistrés, pour comparer avec l'élève), remplacée (par quelle carte), perdue, d'une autre année, inconnue sur ce
  poste (synchroniser), clé absente (synchroniser).

## Tâches
- [x] **T1 Domaine** — `Etablissement.CleVerificationCarte` ; `CodeVerificationCarte` (calcul, contenu du QR, lecture d'une saisie). Tests.
- [x] **T2 Persistance et synchro** — colonne, migrations (serveur : clé tirée pour chaque établissement existant), champ serveur-autoritaire,
  DTO du poste. Tests.
- [x] **T3 Sur la carte** — QR et code dans la zone réservée (aperçu, PDF, planche, images) ; sans clé, zone vide. Tests.
- [x] **T4 Vérifier une carte** — verdict (fonction pure), écran, route, accès depuis Élèves. Tests.
- [ ] **T5 Vérification et rapport** — builds, suites, captures, RAPPORT.
