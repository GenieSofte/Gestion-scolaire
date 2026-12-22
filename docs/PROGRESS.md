# PROGRESS.md

> Document vivant — mis à jour par Claude Code à la fin de chaque tâche terminée. Ne jamais laisser ce fichier désynchronisé de l'état réel du code.
> Créé le 2026-11-04 à partir de `PLAN/PROGRESSION.md`, `RAPPORT.md` (§1 à §150) et `AUDIT.md`. Le détail de chaque ligne y est.

## État global
Phase : **pré-pilote**. Les 14 points du cahier des charges (`PROMPT_Gestion_Scolaire.md`) sont implémentés ; l'audit de sécurité est en grande partie corrigé ; l'installateur Windows est écrit mais pas encore essayé sous Windows.
Avancement chiffré : non mesuré (aucun découpage pondéré n'existe ; à fixer dans `ROADMAP.md` si besoin).

## Fonctionnalités terminées ✅
**Socle**
- 2026-09 : architecture Clean (Domaine, Application, Infrastructure, Api) + poste Avalonia, tout sur .NET 10 (2026-10-01).
- 2026-09-28 : base locale chiffrée SQLCipher ; injection de dépendances sur tous les écrans.
- 2026-09/10 : synchronisation hors ligne généralisée à toutes les tables (push/pull, fusion par champ, conflits, quarantaine corrigée le 2026-10-27).
- 2026-10-11 : dashboard de contrôle (écoles, licences des postes, suspension), double authentification TOTP (2026-10-24).
- 2026-10-28 : rattachement d'un poste à son école par code ; Api fermée par défaut (2026-10-25).

**Modules (points du cahier des charges)**
- Point 1 : deux types de période (notation / frais) clarifiés.
- Point 2 : Notes & bulletins — saisie par évaluation, Brouillon → Soumise → Validée, moteur de calcul unique, modèles « Collège / lycée » et « Formation professionnelle », modèle par niveau, neutraliser une note, annuler une évaluation, conseil de classe, export PDF/Word, impression d'une classe (2026-10-16 → 10-23).
- Point 3 : connexion d'un compte créé corrigée ; rôles système (Administrateur, Enseignant, Secrétariat, Comptable, Vie scolaire) ; matrice des droits vérifiée côté serveur ; rôle Enseignant limité à son périmètre, rôle Comptable (2026-10-28/29).
- Point 4 : anomalies de synchronisation — cause corrigée, écran Conflits + Quarantaine.
- Point 5 : Élèves — archiver / réactiver, import tolérant (séparateurs, décimales), fiche élève dynamique, photo, adresse.
- Point 6 : Enseignants — modale adaptée, fiche dynamique, tableau de bord enseignant, carte d'identité et expérience (2026-11-02).
- Point 7 : Classes — plusieurs matières, modification fiable, « Dupliquer l'année » dynamique, archivage, fiche classe réelle.
- Point 8 : Emploi du temps — période de validité, disponibilités, duplication de jour, export corrigé, historique.
- 2026-11-15 : Emploi du temps — couleur par matière, exports PDF A4/A3, Excel et Word, périodes de validité (année entière ou semaine) avec navigation de semaine en semaine, recopie de la semaine précédente, export des 4 prochaines semaines (RAPPORT.md §151).
- Point 9 : Stages — archives, réactivation, statut (jamais « Évalué » sans note).
- Point 10 : Matières — archiver / réactiver, fiche dynamique.
- Point 11 : Présences — motif de justification à l'appel et dans le registre, délai de justification.
- Point 12 : Examens — retour à une étape, ajout de classe, détection des nouveaux inscrits, historique.
- Point 13 : Finances — assignation par période avec échéances propres, paiement d'une, plusieurs ou toutes les échéances, historique des assignations, dépenses, réduction, blocage du bulletin en cas d'impayé.
- Point 14 : Documents — « Attestation » supprimée, reçu et certificat de scolarité en PDF et Word avec logo.

**Ajouts hors cahier des charges**
- Carte scolaire (lots 1 à 6) : référentiel des pays, carte d'un élève et d'une classe, signature et cachet numériques, QR de vérification (2026-10-23 → 10-29).
- Règles académiques appliquées (capacité, matricule automatique par plages, impayés, justification) (2026-10-27/28).
- Mot de passe oublié : codes de secours, récupération assistée par le support (2026-10-24/25).
- Conditions d'utilisation et politique de confidentialité (écrans) (2026-10-26).
- Marque GénieSchool et logo (2026-10-21/23).
- Guide d'utilisation PDF (2026-10-28).
- Salaires des enseignants : salaire prévu, onglet Salaires, paiement (2026-11-03).
- Verrouillage de la session après 2 heures d'inactivité (15 min le 2026-10-31, porté à 2 h le 2026-11-15).

**Sécurité (audit `AUDIT.md`, 2026-10-30 → 11-01)** : 27 constats corrigés en entier, dont isolement des écoles à la synchronisation (Y1), données filtrées par rôle et par périmètre (Y4, Y5), saisies liées à leur auteur (Y11), anti-force-brute (Z1, Z2), une clé par usage pour le dashboard (Z6), suspension immédiate (Z7), connexions tracées (Z5), session courte (Z9), refus des clés de développement en production (S1).

## En cours 🔄
- **Installateur Windows** : `installeur/GenieSchool.iss` et `construire-installeur.ps1` écrits ; la publication win-x64 est vérifiée ; **reste à compiler et essayer sous Windows**.
- **Audit de sécurité** : 13 constats corrigés en partie et 11 différés (détail dans `AUDIT.md` › « Suivi des corrections »).
- **Déploiement Render** des derniers lots : poser les 3 clés du dashboard par usage, vérifier l'absence de clés de développement, appliquer les migrations serveur.

## Restant à faire 📋
Voir `ROADMAP.md` pour l'ordre. En bref :
- Migrations serveur à appliquer en production : `RestreindreLectureEtablissementDashboard`, `InformationsEnseignant`, `SalairesEnseignants`, `CodeCourtCarteScolaire`.
- Page de vérification des cartes : DNS `verification.geniesofte.com` vers l'Api avec TLS, `AllowedHosts`, `Relais:Nombre` (RAPPORT §232) ; essai du QR sur de vrais téléphones et de la planche sur une vraie imprimante.
- Photos et fichiers des élèves : à chiffrer et à synchroniser (aujourd'hui fichiers en clair, sur un seul poste).
- Sécurité : fin de Y8 (auteur = compte connecté), fin de Z11 (changement de mot de passe imposé côté serveur), Z12 (re-hachage), Z8 (déconnexion serveur, jeton renouvelable).
- Textes juridiques : compléter les crochets et faire relire par un juriste nigérien.
- Mises à jour automatiques du poste ; certificat de signature de code.
- Portails Élève et Parent (maquettes seulement).

## Bugs rencontrés 🐛
| Bug | Statut |
|---|---|
| Un compte créé obtenait « identifiants incorrects » (Point 3.1) | Résolu |
| Anomalies de synchronisation qui s'accumulaient en quarantaine à chaque action (Point 4, §77, 2026-10-27) | Résolu |
| Un paiement disparaissait après synchronisation (§83) | Résolu |
| Le poste ne créait jamais d'appareil ni de journal de synchro côté serveur (§85) | Résolu |
| Base locale qui revérifiait ses migrations à chaque clic, lenteur et plantages (§81) | Résolu |
| Verrou de migration orphelin : l'application ne se lançait plus (§71) | Résolu |
| Le conteneur Postgres de développement s'arrêtait et ne revenait pas (§29) | Contourné (le relancer à la main) |
| Export de l'emploi du temps aux données mélangées (Point 8.6) | Résolu |
| Justification d'absence non enregistrée (Point 11.2) | Résolu |
| Élève avec plusieurs échéanciers pour le même frais × période (§89) | Résolu |
| Build du poste : DLL d'environ 6 Mo ou erreurs AVLN2000 en cascade | Contourné (toucher `App.axaml` puis recompiler) |
| Tests Api en échec à 1 ms quand toutes les classes tournent ensemble (machine lente) | Contourné (lancer classe par classe) |
| Tests du poste bloqués par un hôte de test orphelin (2026-10-31) | Contourné (tuer l'orphelin) |
| Deux postes hors ligne peuvent payer deux fois le même mois de salaire (affiché « Trop payé ») | Ouvert (limite connue) |

## Décisions prises en cours de route
- 2026-10-21 : marque visible « GénieSchool » ; identifiants techniques `GenieSoft.*` conservés (les changer rendrait illisibles les bases chiffrées existantes).
- 2026-10-28 : un seul OS cible pour le pilote, Windows (clé de base protégée par DPAPI) ; Linux et Mac non protégés (Z15 différé).
- 2026-10-31 : sauvegarde de base commitée par erreur (W1) — données fictives, dépôt privé : historique Git conservé tel quel.
- 2026-10-31 : mot de passe d'amorçage d'une école valable 72 h, à changer à la première connexion (Z4).
- 2026-10-31 : tolérance hors ligne laissée à **14 jours** (Z10), pour les écoles mal connectées.
- 2026-10-31 : session « Rester connecté » décochée par défaut, 12 h (Z9).
- Toujours : archivage doux, jamais de suppression physique ; `PLAN/carte-scolaire/` jamais commité ; commit seulement sur demande explicite.

## Historique des sessions
- 2026-09-14 → 09-30 : socle, synchronisation généralisée, chiffrement local, recâblage de tous les écrans (RAPPORT §1 à §38).
- 2026-10-01 → 10-14 : passage à .NET 10, audits et corrections écran par écran, rôles système, dashboard de contrôle, fusion du travail de Sidikou (§38 à §94).
- 2026-10-14 → 10-29 : Paramètres, fiches Élève et Enseignant, Notes & bulletins, Finances, Documents, carte scolaire, règles, rôles Enseignant et Comptable (§95 à §150).
- 2026-10-30 → 11-01 : audit de sécurité en 4 étapes (`AUDIT.md`) et trois lots de corrections (`8efcc4b`, `cbd7a47`, `ed77f75`).
- 2026-10-31 → 11-03 (Sidikou) : Y11, verrouillage d'inactivité, informations et salaires des enseignants.
- 2026-11-04 : mise en place du cadre `project-foundation` (9 documents dans `docs/`). Arrêt : documents écrits, à relire et valider.
- 2026-11-15 : mise à jour des paquets (patch/mineur : Avalonia 12.1.6, EF/Microsoft 10.0.15, OpenXml 3.5.1, QRCoder 1.8.1…), suppression de Microsoft.Win32.Registry et de la PackageVersion inutilisée Avalonia.Headless, audit NuGet bloquant (`Directory.Build.props` racine).
- 2026-11-16 : types de frais « payé à chaque période » / « une seule fois par an » (Tarifs, assignation, RAPPORT §152).
- 2026-11-16 : échéanciers rattachés à une année scolaire (doublons par année, migrations serveur et poste, RAPPORT §153).
- 2026-11-16 : 7 défauts d'écran vus aux captures du manuel (colonnes Documents alignées, email/salle fiche enseignant, texte présence fiche classe, registre des absences : dates lisibles, compteur libellé, justification « Tous » par défaut ; statistiques d'évaluation avec l'absent à 0 partout ; bulletins générés = élèves distincts ; sous-onglets Paramètres › Académique à la ligne).
- 2026-11-18 : changement de rôle sans perte de données (re-tirage quand les droits s'élargissent) et administrateur principal protégé, transmissible (RAPPORT §154).
- 2026-11-19 : export des statistiques en rapport PDF en couleurs et classeur Excel à formules (RAPPORT §155).
- 2026-11-19 : tableau de bord, élèves en retard comptés comme dans Finances (RAPPORT §156).
- 2026-11-19 : tableaux de Finances alignés colonne par colonne, montants à droite, colonne Payé avec barre (RAPPORT §157).
- 2026-12-02 : Finances, Travail 2 — facturation automatique des frais obligatoires, droit `frais.parametrer`, grille « + », types obligatoire/facultatif, classes exclues, dates limites, retard/impayé à 30 jours (RAPPORT §167, non commité).
- 2026-12-03 : Finances, Travail 3 — rattrapage après synchronisation, ajout d'un frais facultatif par le moteur avec aperçu, « Assigner des frais » supprimé (RAPPORT §168, non commité).
- 2026-12-08 : plantage au démarrage « attempt to write a readonly database » corrigé (journal d'une écriture coupée rejoué sans clé, RAPPORT §199).
- 2026-12-08 : onglets lents — base du poste en mode WAL (une lecture n'attend plus la synchronisation) et lectures de la base hors du fil de l'interface (`HorsFilInterface`), RAPPORT §200. À vérifier dans l'application réelle ; index, purge et calculs mis en cache seulement si des écrans restent lents.
- 2026-12-10 : œil sur l'écran de verrouillage (remasqué après 10 s et après chaque essai) ; paquets Microsoft passés en 10.0.16 (faille GHSA-47j5-f64q-w7xc), RAPPORT §201.
- 2026-12-10 : faille Microsoft.Bcl.Cryptography (GHSA-jhxf-6qff-p2jg) corrigée côté serveur, RAPPORT §202.
- 2026-12-10 : notifications flottantes communes (succès 4 s, erreur avec Réessayer), appliquées à Élèves, RAPPORT §203.
- 2026-12-10 : notifications sur Classes, Enseignants et Finances (retour après chaque action en modale), RAPPORT §204.
- 2026-12-10 : notifications sur Matières, Notes, Stages, Examens, Emploi du temps, Documents, Signature, RAPPORT §205.
- 2026-12-10 : « Annuler » 8 s après archivage (Élèves, Classes, Matières, Stages), RAPPORT §206.
- 2026-12-10 : notifications sur toutes les créations, modifications et suppressions (formulaires Nouveau, Paramètres, Notes, Utilisateurs, Présences), RAPPORT §207.
- 2026-12-11 : carte scolaire refaite (couleur libre, logo filigrane/en-tête, SVG, numéro à tirets, contact parent) et tests instables réparés, RAPPORT §208.
- 2026-12-11 : Réessayer branché (inscriptions, utilisateurs, appel, identité), Annuler sur la liste Enseignants, Statistiques, animation des notifications, suite Client stable (3370/3370), RAPPORT §209.
- 2026-12-11 : Tâche 5 — flèche ← et Alt+← avec historique des écrans du menu, RAPPORT §210.
- 2026-12-11 : fils d'Ariane cliquables sur les 9 écrans où ils étaient inertes, RAPPORT §211.
- 2026-12-11 : fil d'Ariane du tableau de bord enseignant, tests de la fiche élève indépendants de l'ordre, RAPPORT §211.
- 2026-12-13 : années scolaires sans doublon, étape 1 (règle serveur, identifiant d'année, fusion en synchronisation), RAPPORT §212.
- 2026-12-13 : menu latéral, la position est gardée d'un écran à l'autre et l'onglet actif est montré, RAPPORT §213.
- 2026-12-13 : script de démo sans doublon d'années et requête d'inventaire en lecture seule, RAPPORT §214.
- 2026-12-13 : formulaire « Nouvelle année scolaire » pré-rempli avec l'année suivante, RAPPORT §215.
- 2026-12-14 — Bouton « Créer l'année » réactivé après chargement (RAPPORT §216).
- 2026-12-14 — Vérification des écrans qui mélangent les années et du verrou de clôture (RAPPORT §217).
- 2026-12-14 — Étape 1 : statut d'année calculé, une seule année en préparation, Refermer/Rouvrir (RAPPORT §218).
- 2026-12-14 — Classes : bouton « Préparer {année suivante} » aligné sur le statut calculé (RAPPORT §219).
- 2026-12-14 — BoutonTests stables ; recommandation matricule facultatif et changement de classe, maquette (RAPPORT §220).
- 2026-12-14 — Matricule facultatif et corrigeable (manuel), cartes sans numéro repris (RAPPORT §221).
- 2026-12-15 : §221 testé (Client, Api, migrations poste) ; garde-fou LogoCarteEnTete
- 2026-12-15 : §222 matricules manquants (bouton Règles), refus serveur en automatique, test carte en double
- 2026-12-15 — Changement de classe depuis la fiche élève : même inscription, frais au tarif du niveau, notes non déplacées, motif au journal (RAPPORT §223).
- 2026-12-15 — Changement de classe, suites : notes de l'ancienne classe comptées au bulletin (poste et serveur), capacité revérifiée au serveur, message des frais précis, année clôturée testée (RAPPORT §224).
- 2026-12-15 — Changement de classe, refus et notes : le refus du serveur nomme l'élève, le détail des notes dit « (4e A) », la fenêtre n'avertit plus que d'un changement de niveau (RAPPORT §224 suite).
- 2026-12-15 — La fenêtre « Changer de classe » nomme les matières dont les notes ne compteront plus ; l'écran des anomalies affiche le nom de l'élève ou de l'enregistrement au lieu d'un identifiant ; tests du poste isolés de la vraie base (RAPPORT §225).
- 2026-12-15 — Les tests du poste écrivent toujours dans un dossier temporaire (garde au chargement des 2 projets de tests, 2 tests de garde) ; suppression de la base de développement à faire par l'utilisateur (RAPPORT §226).
- 2026-12-15 — Carte scolaire v2 : recommandation et 7 maquettes, en attente de validation, rien de codé (RAPPORT §227).
- 2026-12-15 — Carte scolaire v3 : en-tête officiel du bulletin, étiquettes Nom / Prénom(s), lieu de naissance, « Valable jusqu'au », QR de 16 mm avec sa marge ; 7 maquettes, refusées comme la v2 : la carte actuelle reste la référence (RAPPORT §228).
- 2026-12-15 — Carte scolaire : à côté de la photo, plus de bloc réduit à 72 % ; la seconde valeur d'une paire peut descendre à 6 pt (matricule « WZF-2026-0001 », « Guidan Roumdji »), le cachet est décalé de 1,5 mm pour ne rien recouvrir ; 2 tests (RAPPORT §229).
- 2026-12-16 — Carte scolaire : rendu §229 validé comme dessin de référence ; points de la recommandation v2 validés sur cette carte (sans son dessin), page publique confirmée ; domaine du QR à fournir par l'utilisateur ; téléphone du parent à trancher (RAPPORT §227).
- 2026-12-16 — Carte scolaire, partie 1 : téléphone du parent retiré ; logo toujours en haut à gauche (filigrane en plus, au choix) ; domaine du QR `verification.geniesofte.com` (pour la partie 2) ; nouvel onglet Paramètres › Carte scolaire (12 teintes, couleurs du logo, « Autre couleur… », filigrane, aperçu avec élèves pièges, carte d'essai). Rien de commité (RAPPORT §230).
- 2026-12-16 — Carte scolaire, partie 2 : code court de 8 caractères (sans 0, O, 1, I, L) sous le QR, QR vers `verification.geniesofte.com/c/{école}/{code}`, code d'école donné par le serveur, carte possible sans matricule, vérification au poste par lien, code ou ancien QR. Rien de commité (RAPPORT §231).
- 2026-12-16 — Carte scolaire, partie 3 : page publique de vérification par téléphone (valide, annulée, expirée, introuvable), sans script, limitée à 60 demandes par minute et par adresse ; mise en service du domaine à faire. Rien de commité (RAPPORT §232).
- 2026-12-16 — Carte scolaire, partie 4 : planche A4 avec école, classe et numéro de feuille, consigne « Taille réelle » et trait de contrôle de 5 cm ; question avant impression pour les élèves sans photo. Suites complètes vertes, après correction d'un défaut de la partie 2 : un très vieux fichier de poste ne s'ouvrait plus. Rien de commité (RAPPORT §233).
- 2026-12-17 — Paramètres : le bouton « Ajouter le niveau » se réactive à la fin du chargement ; une année passée (clôturée) peut se créer ; le « Certificat de nationalité » par défaut est archivé, aucune pièce n'est imposée. Rien de commité (RAPPORT §234).
- 2026-12-17 — Bulletins : « Générer » était grisé parce que la session (8 h) avait expiré, et l'écran disait « Hors ligne ». Le bandeau et le pied du menu disent maintenant « Session expirée », et « Se reconnecter » apparaît directement. Rien de commité (RAPPORT §235).
- 2026-12-17 — Classes : une classe ne peut plus être dans un autre cycle que son niveau (création, poste hors ligne, API, synchronisation). « Nouvelle classe » ne propose que les niveaux du cycle choisi. « Préparer l'année suivante » refuse une classe mal rangée avant d'écrire. « Jardin d'enfants » est ajouté au module Classes. 3 anciennes classes de la base de développement sont à corriger via « Modifier ». Rien de commité (RAPPORT §236).
- 2026-12-17 — Classes : deux classes ne peuvent plus porter le même nom dans une année, même écrit autrement (3e A = 3ème A = 3 ème A = Troisième A) ; contrôle dans « Nouvelle classe », sur le poste hors ligne, dans l'API, à la synchronisation et dans « Préparer l'année suivante ». Base de dev : 2 doublons, tous deux à CSP Les Génies (« 3ème A » ×2, « 3ème B »/« 3 ème B »), à archiver ou renommer. Les niveaux, filières et matières ne sont pas contrôlés côté API ni synchronisation : prochaine correction proposée. Rien de commité (RAPPORT §237).
- 2026-12-17 — Bulletins : le bas du bulletin (blocs Conduite à Observations, cadre du chef, pied) tombe au même endroit pour chaque élève, à l'écran, à l'impression, en PDF et en Word ; cadre du chef compact, sans « Visa des parents » ; explications de calcul, « Version N » et « Page 1 / 1 » retirés ; une information par ligne dans l'en-tête ; cercle du cachet à l'écran seulement ; Word : hauteurs exactes, case du cachet calée en haut (LibreOffice coupait « Proviseur ») ; 8 tests de stabilité ; tests Avalonia : course entre threads (570 échecs au hasard) fermée par une fixture d'assemblage ; maquettes envoyées pour validation. Commité et poussé : 6754f61 (RAPPORT §238).
- 2026-12-20 — Bulletins : en-tête sans e-mail ni agrément (collège : lieu et téléphone en bas à droite, au niveau du nom de l'école ; pro : sous le nom) ; colonne « SIGNATURE du professeur » ; le tableau des notes descend jusqu'aux blocs du bas avec des lignes vides, quel que soit le nombre de matières, même une seule ; place d'un vrai cachet de 4 cm en collège et en pro ; écran, impression, PDF et Word ; commité et poussé (RAPPORT §239).
- 2026-12-21 — Notes & bulletins : une classe vidée par un changement de classe n'efface plus les synthèses (refus clair côté serveur), « Générer » masqué si aucun élève, « Voir » garde les bulletins des élèves partis (« passé en … »), message technique « POST /api/… » retiré. Commité (0773139) (RAPPORT §240).
- 2026-12-21 — Paramètres : « Carte scolaire » devient un sous-onglet d'Académique (entre Types d'évaluation et Bulletins), même enregistrement que l'Identité ; carte : données centrées et aérées sur la hauteur de la photo, sur toutes les cartes ; boutons d'aperçu gardés. Commité (0773139) (RAPPORT §241).
- §242 Bulletins : synchro immédiate après génération, « Générer » ne reste plus affiché. Commité (0773139).
- §243 Finances : date limite recopiée sur les frais facturés avant elle, le retard s'affiche. Commité (4041839).
- §244 Bulletins adaptatifs : sans lignes vides, page pleine de 2 à 16 matières (écran, PDF, Word). Commité (4041839).
- §245 Audit de sécurité (étapes 1 à 4) : faille du service de mise à jour corrigée (copie lancée en SYSTEM depuis ProgramData), packages mineurs à jour, procédure poste volé et contrôles serveur ajoutés. Commité (9e4c771).
- §246 Classes de l'année préparée mêlées à l'année en cours (deux « 3ème A ») : emploi du temps, « Nouveau créneau », présences, recherche rapide et notes limités à l'année affichée. Commité (59c6eb9).
- §247 Examens : bandeau du haut réécrit en clair (« La liste n'est pas envoyée automatiquement »), « (UC-023) » retiré. Commité (a4b9567).
- §248 Version du poste passée à 1.1.0 pour la deuxième livraison (à construire avec -VersionMinimale 1.0.0). Non commité.
