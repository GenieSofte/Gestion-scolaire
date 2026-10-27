# Carte scolaire — lot 5 : photo de l'élève synchronisée entre les postes

> Exécution en ligne, tâche par tâche, test d'abord. Cases à cocher = suivi réel.

**But :** la photo d'identité d'un élève, prise sur un poste, apparaît sur la carte imprimée depuis n'importe quel autre poste ; les photos ne
sont plus en clair sur le disque (RAPPORT.md §127, constats E5 et E6).

**Spec :** RAPPORT.md §127.6 (« Photo sur tous les postes »), §127.7 lot 5.

## Contraintes
- Photo **normalisée** sur le poste : 3:4, 600 × 800 px, JPEG, 120 Ko au plus, orientation EXIF appliquée, métadonnées éliminées
  (réencodage). Type reconnu d'après les octets (JPEG, PNG), 5 Mo au plus en entrée.
- Rangée dans la **base chiffrée** (table `photo_eleve`, une photo active par élève), synchronisée ; le serveur revérifie (JPEG, dimensions
  lues dans l'en-tête, poids, empreinte) et l'unicité par élève.
- Droit : modifier une photo existante exige `eleve.modifier` (comme la fiche) ; la création suit l'élève (aucune permission de création
  d'élève n'existe, même raisonnement que la table `eleve`).
- Les photos déjà présentes dans le dossier `photos` du poste sont **reprises** dans la base au démarrage, puis le fichier est supprimé.
- **Import en lot** : un dossier de photos nommées par matricule ; un rapport par fichier (importée, matricule inconnu, image refusée).

## Tâches
- [x] **T1 Domaine** — `PhotoEleve` (élève, contenu JPEG, dimensions, empreinte SHA-256, déposée le/par) ; JPEG et dimensions lus dans
  les octets ; remplacer, retirer. Tests.
- [x] **T2 Persistance et synchro** — configuration, DbSets, registre synchronisable, permissions du push, revalidation serveur
  (cohérence, unicité), migrations serveur et poste. Tests.
- [x] **T3 Normalisation** — `TraitementPhotoEleve` : contrôle des octets, orientation, recadrage 3:4 (centré, légèrement vers le haut),
  600 × 800, JPEG ≤ 120 Ko. Tests.
- [x] **T4 Service photo** — `ServicePhotoEleve` lit et écrit la base ; reprise des fichiers existants ; les écrans (fiche, nouvel élève,
  modification, liste, carte, cartes de classe) utilisent la photo de la base. Tests.
- [x] **T5 Import en lot** — écran « Importer des photos » : dossier, correspondance par matricule, aperçu, rapport. Tests VM.
- [ ] **T6 Vérification et rapport** — builds, suites de tests, captures, RAPPORT §132.
