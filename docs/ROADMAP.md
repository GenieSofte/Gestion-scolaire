# ROADMAP.md

> Document vivant — mis à jour par Claude Code quand les priorités évoluent suite au développement en cours.
> Créé le 2026-11-04. Les dates et volumes du pilote ne sont écrits nulle part dans le projet : ils sont marqués **« à valider »**.

## Vision à moyen terme
- **1 mois** : V1 installée dans les écoles pilotes sous Windows, serveur Render à jour, aucune anomalie de synchronisation (date et nombre d'écoles : à valider).
- **3 mois** : retours du pilote intégrés, photos et fichiers des élèves chiffrés et synchronisés, mises à jour du poste simplifiées.
- **6 mois** : ouverture à d'autres écoles ; portails Parent et Élève si le pilote le justifie.

## Priorités actuelles (ordre d'importance)
1. **Déployer l'état actuel sur Render** : poser les 3 clés du dashboard par usage (même valeur côté Api et dashboard), vérifier l'absence de valeurs « developpement-uniquement » ou « a-changer-immediatement », appliquer les migrations serveur (`RestreindreLectureEtablissementDashboard`, `InformationsEnseignant`, `SalairesEnseignants`), réinitialiser les postes enseignants (Y5).
2. **Installateur Windows** : compiler `GenieSchool.iss`, installer et désinstaller sur un vrai Windows, vérifier la connexion, la synchronisation et l'impression.
3. **Photos et fichiers des élèves** : les chiffrer avec la clé de la base locale, puis les synchroniser ; corriger la politique de confidentialité en attendant.
4. **Fin de la sécurité utile avant le pilote** : Y8 (auteur = compte connecté, maintenant possible grâce à Y11), Z11 (changement de mot de passe imposé côté serveur, après avoir réordonné le démarrage du poste), Z12 (re-hachage à la connexion).
5. **Retours visuels et navigation (validé le 2026-12-10)** : œil sur l'écran de verrouillage, notifications de succès et d'échec communes (`TraducteurErreurs`), « Annuler » après une suppression, flèche ← avec historique et fil d'Ariane complété.
6. **Textes juridiques** : compléter, faire relire par un juriste nigérien, contrat établissement et convention de pilote.

## Découpage en versions
**V1 (MVP — pilote)**
- Tout ce qui est terminé dans `PROGRESS.md` (14 points du cahier des charges, carte scolaire, salaires, sécurité corrigée).
- Installateur Windows essayé, déploiement Render à jour, migrations appliquées.
- Photos des élèves chiffrées (au minimum), textes juridiques relus.

**V2**
- Synchronisation des photos et fichiers des élèves entre postes.
- Mises à jour automatiques du poste, signature de code (certificat à acheter).
- Sécurité : déconnexion côté serveur et jeton renouvelable lié à l'appareil (Z8), fin de Y6, Y7, Y10, Y13, W3, W13, W15.
- Reprise des saisies d'un auteur qui ne revient jamais sur le poste (limite de Y11).
- Salaires : « reste à payer » pour un salaire horaire, contrôle du double paiement hors ligne.

**V3 (exploratoire, non priorisé)**
- Portails Parent et Élève réels (comptes, consultation des notes et paiements).
- Applications Android, iOS et web (projets déjà présents).
- Paiement en ligne (mobile money), notifications SMS.
- Clé de base protégée sous Linux et Mac (Z15), moteur SQLCipher récent (W6).
- Renommage des identifiants techniques `GenieSoft.*` (avec migration des clés).

## Répartition des tâches
Deux développeurs, par zones de fichiers pour éviter les collisions (règles dans `COORDINATION-EQUIPE.md`, mise en route dans `COLLABORATEUR-DEMARRAGE.md`) :
- **Kader** : audits et corrections écran par écran, Notes & bulletins, Finances, Documents, carte scolaire, rôles, sécurité (`AUDIT.md`).
- **Sidikou** : cœur de la synchronisation (registre, dépôts locaux, moteur), robustesse hors ligne, installateur, Y11, verrouillage d'inactivité, salaires des enseignants.
- Chacun pousse sur sa branche ; `main` reçoit les fusions. Mettre `COORDINATION-EQUIPE.md` à jour au début et à la fin de chaque lot.

## Recommandations (optionnel)
- Compléter le `.gitignore` (`*.db`, clés et session du poste, `.env`, `*.pfx`, `PLAN/carte-scolaire/`) — voir `STRUCTURE.md`.
- Mettre en place une intégration continue (CI) : compilation, tests par projet (Api classe par classe), `dotnet list package --vulnerable`, vérification des paquets mobile et web (S2).
- Une sauvegarde chiffrée et testée de Postgres sur Render (W11).
- Mesurer un avancement chiffré par version (nombre de tâches V1 faites / total) pour remplir l'« État global » de `PROGRESS.md`.

## Risques et dépendances
- **Pas d'essai réel sous Windows** à ce jour : installateur, DPAPI, impression.
- **Connexion internet des écoles** : délai de 14 jours hors ligne ; au-delà, poste bloqué jusqu'à reconnexion.
- **Données personnelles d'enfants** : photos non chiffrées, textes juridiques non relus.
- **Render** : configuration manuelle des variables ; une clé mal posée bloque le dashboard (401) ou le démarrage (S1).
- **Équipe de deux personnes** : collisions de fichiers si la coordination n'est pas tenue à jour.
- **Machine de développement lente** : suites de tests longues, Docker parfois figé.

## Critères de passage à l'étape suivante
Passage de la V1 (pré-pilote) au pilote quand :
- l'installateur est essayé sous Windows (installation, connexion, synchro, impression, désinstallation) ;
- Render tourne avec les dernières versions, migrations appliquées, clés par usage posées ;
- toutes les suites de tests passent ; aucune anomalie nouvelle en quarantaine sur une journée d'usage ;
- photos des élèves chiffrées ; textes juridiques relus ;
- une école pilote a reçu son compte (amorçage) et ses postes sont rattachés.
