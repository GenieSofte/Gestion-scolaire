# VISION.md

> Document fixe. Rempli le 2026-11-04 à partir de l'existant (`PROMPT_Gestion_Scolaire.md`, `RAPPORT.md`, `PLAN/`, code).
> Les éléments marqués **« à valider »** ne figurent nulle part dans le projet : ce sont des propositions à confirmer.

## Résumé
GénieSchool est un logiciel de gestion scolaire pour les établissements du Niger (collèges, lycées, écoles de formation professionnelle) qui fonctionne entièrement **sans internet** sur les postes de l'école et se synchronise avec un serveur central dès qu'une connexion est disponible.

## Problème résolu
- Les écoles gèrent élèves, notes, bulletins, présences et paiements sur papier ou dans des tableurs : calculs de moyennes et de rangs faits à la main, erreurs, bulletins longs à produire, pas d'historique fiable.
- **La connexion internet est absente ou instable** dans beaucoup d'établissements : un logiciel « en ligne » classique est inutilisable plusieurs jours d'affilée.
- Plusieurs personnes (direction, secrétariat, comptable, enseignants) travaillent sur des postes différents : sans synchronisation, chacun a ses propres chiffres.
- Les paiements de scolarité (échéances, reçus, impayés) et les dépenses (dont les salaires des enseignants) sont difficiles à suivre et à contrôler.
- Les documents officiels (bulletins, reçus, certificats de scolarité, cartes scolaires) doivent porter le logo, la signature et le cachet de l'école.

Fréquence : quotidienne (appel, paiements, saisie des notes), avec des pics à chaque fin de période (bulletins, conseils de classe).

## Public cible
| Profil | Contexte d'usage | Niveau technique |
|---|---|---|
| **Directeur / administrateur** de l'établissement | Paramètres, comptes, validation des notes, bulletins, signature et cachet | Bureautique de base |
| **Secrétariat** | Inscriptions, élèves, documents, cartes scolaires | Bureautique de base |
| **Comptable** | Frais, échéanciers, paiements, reçus, dépenses, salaires | Bureautique de base |
| **Enseignant** | Saisie des notes et des présences de **ses** classes uniquement | Faible à moyen |
| **Vie scolaire** | Présences, incidents, sanctions | Faible à moyen |
| **Opérateur GénieSoft** (éditeur) | Dashboard de contrôle : création des écoles, licences des postes, suspension, support | Technique |

Postes : ordinateurs **Windows** de l'école, souvent partagés entre plusieurs personnes.

## Proposition de valeur
- **Hors ligne d'abord** : toute l'application marche sans internet (base locale chiffrée), jusqu'à 14 jours sans contact avec le serveur.
- **Adapté au système scolaire nigérien** : bulletins conformes aux deux modèles réels (collège/lycée avec composition et rang, formation professionnelle), mentions officielles par pays, cartes scolaires, matricules automatiques.
- **Calculs automatiques et traçables** : moyennes, coefficients, rangs, décisions ; neutralisation d'une note ou annulation d'une évaluation sans jamais rien supprimer ; journal d'audit.
- **Sécurité réelle** : droits vérifiés par le serveur (pas seulement des boutons masqués), chaque rôle ne reçoit que les données qu'il a le droit de voir.
- **Documents prêts à imprimer** en PDF et Word, avec logo, signature et cachet numériques.

## Critères de succès
Vérifiables aujourd'hui (tirés des exigences déjà écrites) :
- Toute fonctionnalité utilisable hors ligne ; reprise de la synchronisation sans perte quand internet revient.
- **Aucune nouvelle anomalie en quarantaine** après une synchronisation normale.
- Bulletins calculés automatiquement et identiques aux deux bulletins réels de référence (`PLAN/Bulletin`).
- Aucun message technique (exception, SQL, trace) affiché à l'utilisateur ; un message de succès et un message d'échec propres à chaque action.
- Chaque droit est vérifié côté serveur ; un rôle ne reçoit jamais de données hors de son périmètre.

À valider (objectifs du pilote, non écrits dans le projet) :
- Nombre d'écoles pilotes et date du pilote.
- Temps cible pour produire les bulletins d'une classe (par exemple : moins de 5 minutes).
- Taux d'adoption attendu (par exemple : 100 % des notes saisies dans le logiciel au 2e trimestre).

## Hors périmètre
- **Portails Élève et Parent** : écrans de maquette seulement, pas de comptes élèves ni parents à ce jour.
- **Applications mobile (Android, iOS) et web (Browser)** : projets présents dans la solution mais non livrés ni vérifiés.
- Paiement en ligne (mobile money, carte) : non prévu.
- Messagerie, SMS ou e-mails aux parents : non prévus.
- Gestion des ressources humaines complète (contrats, congés) : seuls le salaire prévu et le paiement des salaires existent.
- Mises à jour automatiques du logiciel : aujourd'hui, on réinstalle la nouvelle version.

## Contraintes majeures
- Fonctionnement hors ligne obligatoire, synchronisation en arrière-plan.
- Toute nouvelle table ou colonne doit être prise en charge par la synchronisation et migrée sans perte de données.
- Postes Windows, parfois anciens et partagés.
- Hébergement serveur sur Render (Api, dashboard, Postgres).
- Données personnelles d'enfants : chiffrement de la base locale, cadre légal du Niger (textes juridiques à faire relire par un juriste nigérien).
- Équipe de deux développeurs (Kader et Sidikou) assistés par IA.
- Budget et délai : **à valider**.
