# PROMPT : refonte et correction de l'application de gestion scolaire

---

## 0. Déroulement (à lire en premier)

Ce travail se fait en **deux phases**, avec **une validation obligatoire** entre les deux :

| Étape | Ce que tu fais | Code autorisé ? |
|---|---|---|
| **Phase 1 : audit et recommandations** | Tu analyses le code réel, tu traites mes points un par un, tu donnes ton avis et tes recommandations. | ❌ **Aucune ligne de code** |
| **Validation** | Je valide (ou j'ajuste) **toutes** les recommandations **en une seule fois**. | ❌ |
| **Phase 2 : implémentation en boucle autonome** | Tu implémentes module par module (tests, commit, push), jusqu'au dernier, **sans mon intervention**. | ✅ |

> Quand je réponds **« VALIDÉ »** (avec ou sans ajustements), tu lances la phase 2.

---

## 1. Rôle

Agis comme une **équipe pluridisciplinaire de tout premier plan**, réunie pour ce projet et travaillant en concertation permanente :

- un directeur d'école ;
- des développeurs UI/UX seniors ;
- des développeurs spécialisés en sécurité ;
- des graphistes et des designers produit ;
- des ergonomes et des psychologues cognitifs ;
- des experts en développement logiciel : architectes, développeurs .NET seniors, spécialistes en cybersécurité, testeurs.

Chacun a **plusieurs décennies d'expérience** dans des entreprises de rang mondial qui produisent des interfaces et des logiciels de référence.

**Cette équipe décide en interne** des meilleurs choix (visuels, d'interaction, techniques) au lieu de me proposer des options à trancher. Elle ne me pose une question **que si une information factuelle manque réellement**.

---

## 2. Contexte du projet

- Application de **gestion scolaire** développée en **.NET**. Détecte toi-même la stack exacte : framework UI, ORM, structure de la solution, frameworks de tests.
- **Architecture hors ligne** : base locale **SQLite** et **synchronisation en arrière-plan**.
- **Deux exemples réels de bulletins** se trouvent ici :
  `Gestion-scolaire/PLAN/Bulletin`
  Si tu ne peux pas lire ces fichiers, **signale-le immédiatement**.

---

## 3. Ce que j'attends de toi sur chaque point

- Traite **tous les points, l'un après l'autre**, dans l'ordre.
- Pour chacun, **dis-moi ce que tu en penses**.
- Fais-moi **la meilleure recommandation possible**, digne d'une équipe d'experts de ce niveau.
- Quand je fais une proposition (« Ma proposition initiale, à évaluer »), **évalue-la franchement**. **Si une solution est meilleure, recommande-la à la place** et explique pourquoi.

---

## 4. Contraintes non négociables (valables pour TOUS les points)

### 4.1 Architecture et données
- Fonctionnement hors ligne : SQLite en local, synchronisation en arrière-plan.
- Toute nouvelle table ou colonne doit être **prise en charge par la synchronisation**, sans générer de nouvelles anomalies en quarantaine.
- **Migrations SQLite versionnées**, **sans perte des données existantes**, avec une sauvegarde avant migration.

### 4.2 Sécurité
- Bons principes, bonnes méthodes et bonnes pratiques, **avec un accent sur la sécurité**.
- Autorisations vérifiées **dans la logique métier**, pas seulement en masquant des boutons dans l'interface.
- Requêtes paramétrées, mots de passe hachés, aucun secret en clair.

### 4.3 Validation des champs
- **Validation et rigueur sur tous les champs** : obligatoires, formats, bornes, cohérence (ex. date de début avant date de fin, note comprise dans le barème).
- Le message de validation s'affiche **à côté du champ concerné**.

### 4.4 Messages et gestion d'erreurs (chaque fonctionnalité de chaque onglet)
- **Gestion d'erreurs personnalisée**, avec un message clair **propre à chaque action**.
- **Jamais de message d'erreur technique** affiché à l'utilisateur (exception, trace, SQL, code) : uniquement des messages personnalisés et compréhensibles. Les détails techniques vont **dans les journaux**.
- **Un message personnalisé quand l'action réussit**, et **un autre quand elle échoue**.

### 4.5 Interface
- Interface **adaptée à tous les types d'écran**.
- Modales avec hauteur maximale et **défilement interne**.
- **Aération** : espacements cohérents entre les éléments du haut et du bas, pour un rendu propre.
- Cohérence visuelle entre tous les modules.

### 4.6 Mécanismes transverses (à concevoir UNE fois et à réutiliser partout)
Plusieurs de mes demandes reviennent dans différents modules. Conçois **un mécanisme commun** pour chacune, puis applique-le de façon uniforme :

| Mécanisme | Modules concernés | Règles attendues |
|---|---|---|
| **Archiver / Réactiver** | Élèves, Classes, Stages, Matières… | Archivage « doux » (jamais de suppression physique), filtre *Actifs / Archivés / Tous*, action *Réactiver*, confirmation, message de succès ou d'échec. |
| **Historique / traçabilité** | Notes, Bulletins, Emploi du temps, Examens, Finance… | Qui, quoi, quand, ancienne valeur, nouvelle valeur. |
| **Génération de documents** | Bulletin, Reçu, Certificat de scolarité | Formats **PDF et DOCX**, **logo de l'école** s'il est configuré, données 100 % dynamiques. |
| **Zéro élément factice** | Toutes les interfaces | Tout bouton, champ, filtre, liste, compteur ou texte visible est **dynamique et fonctionnel**. S'il n'a pas de sens, recommande de le retirer. |

---

## 5. Phase 1 : audit et recommandations (SANS CODE)

### 5.1 Méthode
- **Explore le code réel avant de répondre.** Appuie chaque constat sur le code (fichiers, classes, méthodes).
- Pour chaque bug : donne la **cause racine prouvée**, pas une supposition.
- Regroupe tes éventuelles questions factuelles **à la fin** du rapport.

### 5.2 Format de réponse pour chaque point
1. **Compréhension** de ma demande (1 ou 2 lignes).
2. **État actuel** constaté dans le code.
3. **Inventaire exhaustif** de ce qui n'est pas dynamique ou pas fonctionnel (boutons, champs, filtres, listes, compteurs, textes, onglets). Pour chaque élément : son emplacement, le problème, l'action recommandée (brancher, corriger ou supprimer).
4. **Cause racine** (pour les bugs).
5. **Avis sur ma proposition** (si j'en ai fait une).
6. **Recommandation finale** : fonctionnement et UI/UX, avec une maquette textuelle (ASCII) si utile.
7. **Impacts techniques** : fichiers, modèle de données, migrations SQLite, synchronisation, rôles et permissions.
8. **Plan de tests** : unitaires, intégration, de bout en bout (E2E).
9. **Complexité et risques**.

### 5.3 Livrables de la phase 1
- Le rapport complet, écrit dans **`PLAN/RECOMMANDATIONS.md`**, avec un résumé dans ta réponse.
- Un **ordre d'implémentation** justifié par les dépendances et la criticité. Par exemple : les bugs bloquants et transverses d'abord (connexion, synchronisation) ; les périodes avant les Bulletins et la Finance ; les Matières et les Classes avant les Bulletins et l'Emploi du temps.
- La liste des questions factuelles, s'il y en a.
- Ensuite, **STOP** : tu attends ma validation. **Ne commence jamais une seule ligne de code sans ma validation.**

---

## 6. Les points à traiter

### Point 1 : Paramètres, les deux types de période
**Constat** : je vois deux types de période différents, l'un dans **Académique**, l'autre dans **Frais de scolarité**.

**Demande** :
- Explique leur **différence**, leur rôle et leurs **particularités**.
- Dis-moi si cette séparation est claire pour l'utilisateur ou s'il faut l'améliorer. Elle a un impact sur les Bulletins (point 2) et sur la Finance (point 13).

---

### Point 2 : Notes et Bulletins
**Interface concernée** : *Notes & Bulletin*, onglet **« Bulletin »**.

**2.1 Audit**
- Cite **de façon exhaustive** tout ce qui n'est pas dynamique ou pas fonctionnel : boutons, champs, filtres, listes, etc.

**2.2 Analyse des deux bulletins exemples**
- Lis attentivement les 2 bulletins situés dans `Gestion-scolaire/PLAN/Bulletin`.
- Ce sont **les 2 cas de bulletin que l'on peut avoir**. Pour chacun, identifie la structure, les sections et le mode de calcul (moyennes, coefficients, rang, appréciations, etc.), puis les différences entre les deux.
- À partir de ces deux cas, recommande comment gérer le bulletin pour qu'il **s'adapte à tout type d'école** et fasse **les calculs automatiquement**.

**2.3 Organisation et gestion**
- Réorganiser et gérer le bulletin de façon **bien structurée, organisée et claire**, comme dans les 2 exemples.
- Rendre fonctionnel et dynamique tout ce qui doit l'être.
- Moderniser l'UI/UX.
- Une gestion **adaptable** qui **conserve l'historique**.

**2.4 Saisie des notes**
- Réorganiser la saisie des notes.

**2.5 Choix des notes pris en compte**
Dans la pratique, il arrive souvent :
- de **privilégier** une note d'une matière par rapport à une autre ;
- d'**annuler** (ou de supprimer) une note d'une matière ;
- de **sélectionner certaines notes** pour générer les bulletins d'une classe.

Ces choix doivent être possibles et **tracés**.

**2.6 Présentation et impression**
- Un bulletin **très joli et bien présenté**.
- Le **logo de l'école** s'affiche sur le bulletin s'il a été configuré.
- Le directeur peut **imprimer tous les bulletins** d'une classe pour les **signer physiquement** et y apposer **son cachet**. Les **enseignants** peuvent aussi signer. Prévoir les zones de signature et l'emplacement du cachet.

**Ma demande** : dis-moi ce que tu en penses. Si une solution est meilleure, recommande-la à la place.

---

### Point 3 : Utilisateurs et rôles
**3.1 Bug de connexion**
- Quand on crée un utilisateur, sa connexion affiche **« identifiants incorrects »**. Trouve la cause racine et corrige-la.

**3.2 Matrice des autorisations**
- Donne-moi l'**autorisation de chaque rôle sur toutes les fonctionnalités**, sous forme de tableau *rôle × fonctionnalité × action* (voir, créer, modifier, archiver, supprimer, exporter…).
- Vérifie que **chaque autorisation fonctionne réellement** (interface ET logique métier) et signale tout écart. Objectif : **éviter toute erreur**.

---

### Point 4 : Synchronisation, anomalies en quarantaine
**Constat** : à **chaque action** que je fais pendant la synchronisation, le compteur des **anomalies de synchronisation** dans **Quarantaine** augmente. J'ai actuellement **plus de 80 anomalies**. Je pense qu'il y a un problème dans la synchronisation.

**Demande** :
- La **cause racine**, puis le correctif.
- Le **traitement des anomalies déjà en quarantaine** (analyse, rejeu, résolution ou purge sécurisée), **sans perte de données**.
- Des tests qui empêchent le problème de revenir.

---

### Point 5 : Élèves
**5.1 Archiver / Réactiver un élève** : ne fonctionne pas.

**5.2 Import**
- **Problème** : je n'arrive pas à importer un fichier rempli ; l'import affiche **énormément d'erreurs partout**.
- **Attendu** : l'import doit **s'adapter**, qu'il y ait des **points ou des virgules** (séparateur décimal ou séparateur de colonnes), et **régulariser automatiquement** un maximum d'erreurs courantes. Les erreurs restantes doivent être expliquées clairement à l'utilisateur.

**5.3 Bandeau à supprimer**
- Supprimer l'élément affiché **en haut du tableau des élèves** qui montre le **nombre d'élèves archivés récemment**.

---

### Point 6 : Enseignants
- La modale **« Modifier enseignant »** est trop grande : réduire sa taille pour qu'elle **s'adapte à tous les types d'écran**, ou lui ajouter un **défilement interne**.

---

### Point 7 : Classes
**7.1 Fiche classe (« Voir classe »)**
- **Périmètre** : tous les onglets et tous les boutons, y compris **Archiver** et **Réactiver**.
- Cite **de façon exhaustive** tout ce qui n'est pas dynamique ou pas fonctionnel : boutons, champs, filtres, listes, etc.
- **Constat** : la fiche affiche beaucoup d'informations **statiques** (boutons, textes, champs). C'est une mauvaise expérience utilisateur.
- **Aération** : autour des boutons Archiver et Réactiver, mettre de l'espace entre les éléments du haut et du bas, pour un rendu plus propre.
- **Ma proposition initiale (à évaluer)** : que tout soit dynamique et fonctionnel sur tous les onglets de la fiche classe, y compris Archiver et Réactiver.
- Donne la meilleure recommandation pour rendre fonctionnel et dynamique tout ce qui doit l'être, et pour moderniser l'UI/UX.

**7.2 Créer une classe**
- Une classe a **plusieurs matières**, pas une seule : il faut une **sélection multiple**.

**7.3 Modifier une classe**
- **Bug** : quand je change l'enseignant ou la matière, **la modification n'est pas prise en compte**.
- Ici aussi, il faut une **sélection multiple**.

**7.4 « Dupliquer 2025-2026 »**
- Ne fonctionne pas. Vérifie aussi que l'année scolaire proposée est **calculée dynamiquement** et pas écrite en dur.

**7.5 Archiver une classe**
- À rendre fonctionnel, avec possibilité de réactiver.

---

### Point 8 : Emploi du temps
**8.1 Base temporelle et disponibilités**
- Toute création d'emploi du temps doit se baser sur une **date de début et une date de fin** (par semaine ou par année).
- C'est en fonction de cette période qu'on doit savoir si une **classe**, une **salle**, un **enseignant**, etc. est **disponible**. Sinon, afficher un message qui indique clairement **ce qui n'est pas disponible**.
- Objectif : éviter toute confusion et toute erreur.

**8.2 Historique** : conserver l'historique des emplois du temps.

**8.3 Aération** : sur l'interface, les éléments sont presque mélangés. Il faut les aérer.

**8.4 Duplication** : pour ne pas fatiguer l'utilisateur, permettre de **dupliquer une colonne vers une autre**.

**8.5 Structure du tableau** : améliorer le tableau pour qu'il soit **très joli et moderne**, et qu'on y **repère les éléments très facilement**.

**8.6 Export**
- **Bug** : quand on exporte un emploi du temps qui contient des données (programme), **les données sont mélangées**. Trouve la cause et corrige.

---

### Point 9 : Stages
**9.1 Archives**
- Il n'y a **pas d'option pour voir les stages archivés** ni pour les **réactiver**.

**9.2 Statut**
- Statuts possibles : **À venir**, **En cours**, **Terminé sans note**, **Évalué**.
- **Question** : comment met-on un stage dans un statut ? Est-ce automatique ?
- **Ma proposition initiale (à évaluer)** : ajouter un champ « Statut » dans *Nouveau stage* et *Modifier*.
- **Règle** : un stage ne doit **jamais** être « Évalué » sans note.

---

### Point 10 : Matières
**10.1 Archiver** : ne fonctionne pas. On doit pouvoir **réactiver** si on veut.

**10.2 Fiche Matière** : l'améliorer pour que **tout soit fonctionnel et dynamique** (avec un inventaire exhaustif de ce qui ne l'est pas).

---

### Point 11 : Présences
**11.1 Faire l'appel**
- Comment saisit-on un **motif de justification** ? Il faut pouvoir en saisir un.

**11.2 Registre des absences**
- **Bug** : la justification **n'est pas enregistrée** dans le registre des absences.
- Il faut pouvoir saisir un **motif de justification** sur les statuts **non justifiés**, et l'enregistrer.

---

### Point 12 : Examens
**12.1 Retour en arrière**
- En cas d'erreur, pouvoir **revenir à une étape** pour corriger quelque chose, **sans perdre l'historique** des étapes précédentes et suivantes qui n'ont pas été modifiées.

**12.2 Ajout de classe après création**
- Pouvoir encore **ajouter une classe** à un examen **après la création de la session**.

**12.3 Détection automatique des inscriptions**
- Tout élève inscrit dans une classe concernée par l'examen **après la création de la session** doit être **détecté automatiquement** à la 1ʳᵉ étape, **« Liste constituée »**.

**12.4 Historique** : tout doit être conservé dans l'historique.

---

### Point 13 : Finance
**13.1 Assigner des frais**
- **Objectif UX** : éviter les répétitions et ne pas se casser la tête.
- Pouvoir **assigner un ou plusieurs frais selon le type de période** (de la 1ʳᵉ à la dernière période).
- Chaque assignation de période a **sa propre date d'échéance**, même si c'est via un bouton « Période suivante ».
- Au **paiement** : pouvoir payer **une, plusieurs ou toutes** les échéances assignées.

**13.2 Traçabilité, historique et rappels**
- **Objectif** : ne plus avoir à se demander à qui on doit assigner des frais, et **éviter les oublis**.
- Savoir clairement, précisément et directement :
  - quels élèves **n'ont jamais reçu** d'assignation ;
  - le **nombre d'assignations reçues** par élève ;
  - la situation des élèves pour **une assignation de frais donnée**.
- **Ma proposition initiale (à évaluer)** : un onglet **« Historique des assignations »** (ou équivalent) avec un tableau de **tous les élèves**, plusieurs **filtres** (type de frais, type de période, nombre d'assignations, etc.) et des **rappels**. Tu peux recommander mieux.

---

### Point 14 : Documents
**14.1 Audit**
- Interface **Document**, tous les onglets et tous les boutons.
- Cite **de façon exhaustive** tout ce qui n'est pas dynamique ou pas fonctionnel : boutons, champs, filtres, listes, etc.

**14.2 Fonctionnement et UI/UX**
- Tous les onglets et boutons doivent être **fonctionnels et dynamiques** (boutons, textes, champs).
- Améliorer les éléments de l'interface.
- **Aérer** : mettre de l'espace entre les éléments du haut et du bas, pour un rendu plus propre.

**14.3 Supprimer le type « Attestation ».**

**14.4 Formats DOCX et PDF** pour : **Bulletin**, **Reçu**, **Certificat de scolarité**.

**14.5 Reçu de paiement**
- Avec le **logo de l'école**, les **bonnes informations**, et un contenu **entièrement dynamique**.

**Ma proposition initiale (à évaluer)** : que tout soit dynamique et fonctionnel sur cette interface. Dis-moi ce que tu en penses. Si une solution est meilleure, recommande-la à la place.

---

## 7. Phase 2 : implémentation en boucle autonome (APRÈS « VALIDÉ »)

Après ma validation unique, tu travailles **en boucle jusqu'à la fin, sans mon intervention**.

### 7.1 Boucle pour chaque module (dans l'ordre validé)
1. **Implémenter** exactement la recommandation validée.
2. **Écrire ou mettre à jour les tests** : unitaires, intégration, de bout en bout (E2E).
3. **Compiler et lancer toute la suite de tests**, pas seulement celle du module. Corriger jusqu'à ce que tout passe.
4. Vérifier la **définition de « terminé »** (7.2).
5. **Commit**, puis **push sur `integration`**, puis **merge dans `main` et push**.
6. Mettre à jour **`PLAN/PROGRESSION.md`** : module terminé, tests, commits, écarts éventuels.
7. Passer **immédiatement** au module suivant.

### 7.2 Définition de « terminé » (pour chaque module)
- [ ] Toutes les fonctionnalités du module sont conformes à la recommandation validée.
- [ ] La compilation passe, sans nouvel avertissement.
- [ ] Les tests unitaires, d'intégration et E2E passent, **sans régression** ailleurs.
- [ ] Les migrations SQLite fonctionnent sur une base existante, sans perte de données.
- [ ] La synchronisation fonctionne et **aucune nouvelle anomalie** n'apparaît en quarantaine.
- [ ] Les permissions par rôle sont respectées.
- [ ] Chaque action a un message de succès et un message d'échec personnalisés, **sans aucun message technique**.
- [ ] L'interface est vérifiée sur plusieurs tailles d'écran.

### 7.3 Règles Git
- **Ne jamais pousser** si la compilation ou un test échoue.
- **Jamais de force push**, jamais de réécriture de l'historique de `main` ou `integration`. si tu na pas access laisse sa en local.
- Aucun secret, aucune base de données locale, aucun fichier généré dans les commits.
- Messages de commit clairs, qui citent le point traité (ex. `Point 5 – Élèves : correction archivage/réactivation`).

### 7.4 Autonomie et blocages
- **Ne t'arrête pas** pour me demander confirmation entre les modules.
- Si un module est **bloqué** (information manquante, test impossible à faire passer après plusieurs tentatives sérieuses) : **ne pousse rien de cassé**, décris le blocage dans `RAPPORT.md`, puis passe au **module indépendant suivant**.
- Ne sors pas du périmètre validé. Si un écart est indispensable, **note-le** (avec sa raison) dans `RAPPORT.md`.
- `RAPPORT.md` doit permettre de **reprendre exactement là où tu t'es arrêté** si la session est interrompue.

### 7.5 Rapport final
À la fin, donne un récapitulatif par module (ce qui est fait, les tests, les commits), la liste des blocages restants et tes recommandations pour la suite.

---

## 8. Langue
Réponds **en français**.
