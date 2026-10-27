# Carte scolaire — lot 4 : signature et cachet numériques

> Exécution en ligne, tâche par tâche, test d'abord. Cases à cocher = suivi réel.

**But :** la signature et le cachet du directeur ou du proviseur apparaissent sur les cartes sans intervention, à leur place (le cachet
chevauche le début du trait de signature, jamais les données ni la photo), avec la zone vide en solution de repli.

**Spec :** RAPPORT.md §127.5 (validée), §127.6-D/E/F.

## Contraintes
- Deux images distinctes et facultatives, « Signature » et « Cachet ».
- Fond blanc retiré (transparent), recadrage au contenu, 600 px au plus ; type reconnu d'après les octets (PNG, JPEG), 5 Mo au plus,
  image réencodée en PNG (métadonnées et contenu caché éliminés). Image vide après retrait du fond : refusée.
- Droit dédié `etablissement.signature_gerer` (rôle de direction) et ré-authentification par mot de passe à chaque dépôt, remplacement
  ou retrait ; journal d'audit (qui, quand, empreinte ; jamais l'image).
- Stockage dans la base chiffrée du poste (`VisuelOfficiel`), synchronisé, revalidé par le serveur (droit, format, taille).
- Choix « Signature et cachet numériques » ou « Zone vide, signée et tamponnée à la main » ; sans image, la zone vide s'impose.
- Le cachet est posé comme une encre (mode produit) et légèrement tourné.

## Tâches
- [x] **T1 Domaine** — `VisuelOfficiel` (établissement, type, contenu PNG, empreinte SHA-256, déposé le/par) ; règles (PNG, taille) ;
  `Etablissement.SignatureNumeriqueCarte`. Tests.
- [x] **T2 Persistance, droit, synchro** — configuration, migrations serveur et poste, permission `etablissement.signature_gerer`
  (direction), push revalidé (droit, PNG, taille), commande serveur du choix. Tests.
- [x] **T3 Traitement de l'image** — `TraitementVisuelOfficiel` : contrôle des octets, décodage, retrait du fond, recadrage, réduction,
  réencodage PNG ; chaque refus a son message. Tests.
- [ ] **T4 Paramètres › Identité** — carte « Signature et cachet » : aperçu sur une carte d'exemple, déposer, remplacer, retirer, choix
  numérique ou manuel ; mot de passe redemandé ; audit. Tests VM et vue.
- [ ] **T5 Sur la carte** — signature et cachet dessinés dans la zone (cachet en mode produit, tourné), dans l'aperçu, le PDF, la planche
  et l'image ; zone vide sinon. Tests de rendu.
- [ ] **T6 Vérification et rapport** — builds, suites de tests, captures, RAPPORT §131.
