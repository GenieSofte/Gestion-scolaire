---
name: project-foundation
description: "Méthode de démarrage et de suivi de projet full-stack basée sur 9 documents de référence (vision, design, spec technique, structure, conventions, tests, avancement, documentation, feuille de route). Utilise ce skill à chaque fois qu'un nouveau projet de développement démarre, qu'un projet existant n'a pas encore ce cadre documentaire, ou qu'une session de travail reprend un projet déjà suivi avec cette méthode. Déclencheurs : nouveau projet, démarre un projet, structure ce projet, reprends le projet, où en est le projet, initialise la méthode, ou tout signe que le projet manque de cadrage (prompts flous, conception incohérente, code qui casse d'une session à l'autre). Utilise aussi ce skill avant d'écrire la moindre ligne de code sur un projet qui a déjà un dossier docs/ créé avec cette méthode."
---

# Project Foundation

Une méthode en 9 documents pour transformer un développement piloté par prompts improvisés en un processus d'ingénierie reproductible. Le principe : on ne code jamais à l'aveugle. Chaque décision importante est écrite une fois, puis référencée — jamais réexpliquée oralement à chaque session.

## Pourquoi cette méthode existe

Sans cadre écrit, une IA de code invente les objectifs, l'architecture et les conventions au fil des prompts. Le résultat : des choix incohérents d'une session à l'autre, une conception qui part dans tous les sens, du code qui casse, et un développeur qui s'épuise à tout réexpliquer à chaque reprise. Les documents de ce skill éliminent ce problème en fixant une fois pour toutes le cadre stable du projet, et en maintenant une mémoire vivante de son avancement.

## Les deux catégories de documents

**Documents fixes** — rédigés une fois au démarrage, rarement modifiés. Ils forment le contrat que le code ne doit jamais violer.

| Fichier | Rôle |
|---|---|
| `VISION.md` | Objectif, cible, problème résolu, critères de succès, hors périmètre |
| `DESIGN.md` | Charte graphique, composants UI, wireframes, parcours utilisateur |
| `TECH_SPEC.md` | Stack technique, architecture, modèle de données, API |
| `STRUCTURE.md` | Arborescence exacte des dossiers et fichiers |
| `CONVENTIONS.md` | Principes d'ingénierie (DRY, KISS, YAGNI...) + règles concrètes de code |
| `TESTING.md` | Stratégie de tests, couverture attendue, Definition of Done, vérification visuelle |
| `AGENTS.md` | Rôles des agents, ce que chacun reçoit et rend, limites, conditions de passage |

**Documents vivants** — mis à jour en continu pendant le développement. Ils servent de mémoire persistante entre les sessions.

| Fichier | Rôle |
|---|---|
| `PROGRESS.md` | Fonctionnalités faites / en cours / restantes, bugs rencontrés |
| `DOCUMENTATION.md` | Fonctionnement réel du projet, installation, usage — toujours synchronisé avec le code |
| `ROADMAP.md` | Priorités, découpage en versions, répartition des tâches, recommandations |

Les templates vierges des 9 fichiers sont dans `templates/`. Ne jamais réécrire leur structure de zéro — toujours partir du template correspondant.

## Démarrer un nouveau projet

Quand l'utilisateur veut démarrer un nouveau projet avec cette méthode :

1. **Créer le dossier `docs/`** à la racine du projet et y copier les 6 templates fixes (`VISION.md`, `DESIGN.md`, `TECH_SPEC.md`, `STRUCTURE.md`, `CONVENTIONS.md`, `TESTING.md`) depuis `templates/`.
2. **Interviewer l'utilisateur** section par section pour remplir chaque document — ne jamais deviner un choix technique ou une cible utilisateur à sa place. Poser des questions concrètes (ex : "Qui utilise ce produit exactement ?", "Quelle stack front/back veux-tu ?").
3. **Ne jamais passer à `TECH_SPEC.md` avant que `VISION.md` soit validé** par l'utilisateur, et ne jamais commencer à coder avant que les 6 documents fixes soient remplis et confirmés. C'est l'ordre qui évite qu'un choix technique précède la compréhension du besoin.
4. **Créer ensuite les 3 documents vivants** (`PROGRESS.md`, `DOCUMENTATION.md`, `ROADMAP.md`) depuis leurs templates, avec un état initial ("Phase : démarrage — 0% complété").
5. Seulement à ce stade, commencer le développement.

## Reprendre un projet existant (chaque nouvelle session)

Au début de chaque session sur un projet déjà cadré par cette méthode :

1. Lire `PROGRESS.md` et `ROADMAP.md` pour savoir où le projet en est et quelle est la priorité en cours. Ne pas demander à l'utilisateur de réexpliquer l'avancement — c'est exactement ce que ces fichiers évitent.
2. Avant d'écrire du code, relire `TECH_SPEC.md`, `STRUCTURE.md` et `CONVENTIONS.md` pour respecter le cadre déjà établi plutôt que d'improviser une nouvelle convention.
3. Développer une tâche à la fois — jamais "développe toute la fonctionnalité X" en un seul bloc monolithique. Découper en incréments de la taille d'une pull request, valider avec l'utilisateur, puis continuer.
4. Écrire les tests selon `TESTING.md` au fur et à mesure, pas à la fin. Une fonctionnalité n'est jamais déclarée terminée sans respecter sa Definition of Done.
5. **À la fin de chaque tâche terminée**, mettre à jour dans la foulée, sans attendre qu'on le demande :
   - `PROGRESS.md` : déplacer la tâche vers "terminé", noter les bugs rencontrés et leur statut
   - `DOCUMENTATION.md` : si le fonctionnement ou l'installation du projet a changé
   - `ROADMAP.md` : si les priorités ont évolué suite à ce qui vient d'être développé
6. Faire un commit Git après chaque incrément stable — jamais un commit géant en fin de session.

## Principe de gestion du contexte

Ne jamais charger les 9 documents en même temps dans une session si ce n'est pas nécessaire. Règle de lecture :
- Démarrage de session → `PROGRESS.md` + `ROADMAP.md`
- Avant de coder une fonctionnalité → `TECH_SPEC.md` + `STRUCTURE.md` + `CONVENTIONS.md`
- Avant de coder une interface → `DESIGN.md` (états d'écran, textes des champs, anti-générique) + `design-system.md`
- Avant de lancer des agents → `AGENTS.md`
- Avant d'écrire des tests → `TESTING.md`
- En cas de doute sur le périmètre du projet → `VISION.md`

## Definition of Done (rappel transversal)

Une fonctionnalité n'est "terminée" que si, dans cet ordre : elle fonctionne pour le cas nominal, ses tests passent, ses cas d'erreur principaux sont gérés, `DOCUMENTATION.md` est à jour, le code respecte `CONVENTIONS.md`, et pour un écran modifié : ses 4 états existent, ses captures sont vues et le test de débordement passe. Ne jamais annoncer une fonctionnalité comme terminée dans `PROGRESS.md` si l'un de ces critères manque.
