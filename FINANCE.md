# Réforme du module Finances

> **Objectif** : les frais s'appliquent tout seuls selon la classe, sans aucune assignation à la main, et chaque geste reste tracé.

Ce document décrit la réforme Finances : ce qui est fait, ce qui est décidé et ce qui reste à faire. Le détail technique de chaque livraison est dans `RAPPORT.md`.

---

## Cadre de travail (s'applique à tous les travaux)

### Rôle
Agis comme une équipe pluridisciplinaire de tout premier plan, réunie pour ce projet et travaillant en concertation permanente : directeur d'école, développeurs UI/UX seniors, développeurs spécialisés en sécurité, graphistes, designers produit, ergonomes et psychologues cognitifs, et experts en développement logiciel (architectes, développeurs .NET seniors, spécialistes en cybersécurité). Chacun a plusieurs décennies d'expérience dans des entreprises de rang mondial qui produisent des interfaces et des logiciels de référence.

Cette équipe décide des meilleurs choix (visuels, d'interaction, techniques).

### Contraintes à respecter
- Architecture hors ligne : SQLite avec synchronisation en arrière-plan.
- Bons principes, bonnes méthodes et bonnes pratiques, avec un accent sur la sécurité.
- Validation et rigueur sur tous les champs.

### Exigences
- Respecter le plan de travail `Gestion-scolaire/project-foundation`.
- Gestion d'erreurs personnalisée, avec un message d'erreur clair propre à chaque option.
- Jamais de message d'erreur technique affiché à l'utilisateur : uniquement des messages personnalisés et compréhensibles.
- Un message personnalisé quand l'action réussit, et un autre quand elle échoue.
- Interface adaptée à tous les types d'écran.


### Lancer les tests
| Cas | Où le lancer | Pourquoi |
|---|---|---|
| Tests ciblés : un seul projet ou un filtre (Domaine, Application, filtre Finances) | **Dans le chat** | 1 s à 2 min. Le résultat arrive tout de suite et on corrige dans la foulée. |
| Suites longues : tests du poste complets (~10 min), tests de données du poste (~22 min), toute la solution | **En arrière-plan** | Le chat coupe une commande après 10 minutes. En arrière-plan, rien n'est coupé, on continue à travailler, et on est prévenu à la fin. |

**Méthode :**
1. **Pendant le travail** : tests ciblés dans le chat, après chaque étape, par exemple `--filter "Echeancier|Paiement|Finances"`.
2. **Avant un commit** : la suite complète en arrière-plan, une seule fois.
3. **Le résultat est enregistré dans un fichier.** On n'en lit que la fin (réussites et échecs), pour ne pas encombrer la conversation.

**Pièges :**
- Ne jamais lancer deux suites complètes en même temps. Les tests de l'API démarrent chacun un PostgreSQL dans Docker, et le test de vitesse échoue déjà quand la machine est chargée.
- Pendant qu'une suite tourne en arrière-plan, ne pas lancer `dotnet build` dans le chat : les deux se disputent les mêmes fichiers compilés.

---

## 0. Reprise dans une nouvelle session

Copier le bloc ci-dessous tel quel dans une nouvelle session Claude Code pour qu'elle reprenne la réforme sans rien réexpliquer.

```text
Tu reprends la réforme du module Finances du projet GenieSoft (gestion scolaire, .NET 10, Avalonia, EF Core).
Poste hors ligne en SQLite, serveur PostgreSQL, synchronisation en arrière-plan par fusion champ par champ.

## À lire d'abord, dans cet ordre (sans rien modifier)
1. FINANCE.md à la racine : le cadre de travail (rôle, contraintes, exigences) et le plan complet
   de la réforme (principes, droits, Travaux 1 à 6, reports). Applique ce cadre à chaque réponse.
2. RAPPORT.md en entier, surtout §165 (audit, défaut H1) et §166 (Travail 1 livré).
3. Ta mémoire (MEMORY.md et project_finances_reforme.md).
4. git status et git diff --stat : le Travail 1 est dans le dépôt, NON commité.

## Où on en est
- Travail 1 (payé recalculé, états Actif/Annulé/Exonéré, crédit, remboursement en ligne sous verrou,
  réduction en FCFA entiers, date limite, règle commune DroitsFrais poste/serveur) : FAIT et testé, non commité.
  Derniers résultats : Domaine 1329/1329, Application 889/889, API 132/132, Finances du poste 87/87.
- Travail 2 (2a moteur + droit frais.parametrer, 2b grille « + », 2c types/exceptions/dates limites, 2d retard/impayé
  et badges, captures 3 largeurs) : FAIT et testé, non commité (RAPPORT §167). Limites listées au §167.
- Travaux 3 à 6 : recommandations écrites dans FINANCE.md, EN ATTENTE de validation. Ordre imposé : 3 → 4 → 5 → 6.
- Points à vérifier avant de coder (non vérifiés) :
  - colonnes de l'index ux_echeancier_frais_actif ;
  - AssignerFraisViewModel et ses appels ;
  - existence d'une version minimale du poste dans la synchronisation ;
  - poste et date de saisie enregistrés sur chaque paiement ;
  - compteur d'impressions des reçus.
- Tests en échec, sans lien avec Finances, en attente de décision de l'utilisateur :
  - PerformanceListeTests.LaPremiereMiseEnPageDeCinqCentsLignesEstRapide (seuil de vitesse) :
    ne change pas le seuil sans son accord ;
  - GenieSoftLocalDbContextMigrationTests.Fichier_ancien_en_retard_est_rattrape_puis_adopte : a échoué lors
    d'une suite complète, avant le correctif de MigrationsLocales (ux_echeancier_frais_actif) ;
    relance-le pour confirmer.

## Notions clés à respecter
- Une seule règle métier, écrite dans le domaine, appliquée par le poste ET revérifiée par le serveur.
- Jamais de doublon : identifiant calculé (élève + type + période + année) et reconnaissance par clé métier.
- Le passé ne se réécrit pas : on annule avec un motif, on ne supprime jamais.
- Payé, solde, crédit et retard sont calculés, jamais enregistrés. Un seul calculateur pour toutes les vues.
- FCFA entiers, sans centimes. États envoyés en JSON sous forme de nombres (enum).
- Droits : frais.reduire, frais.annuler, frais.rembourser, frais.parametrer.
  Remboursement et paiement par le crédit : en ligne seulement, sous verrou par élève.
- Toute action sensible est journalisée (qui, quand, quoi, avant/après).
- Messages : un message de réussite et un message d'échec par action, clairs, jamais techniques.
  Quatre états par écran (chargement, vide, erreur, contenu) ; une panne n'affiche jamais « 0 FCFA ».
- Écrans adaptés à 3 largeurs ; couleurs toujours doublées d'une icône et d'un texte.
- Pièges techniques :
  - dotnet ef côté serveur : ajouter --startup-project src/GenieSoft.Api ;
  - poste : toute nouvelle colonne ou tout nouvel index doit être exclu du pont des anciens fichiers
    dans MigrationsLocales.

## Comment agir
- Réponds TOUJOURS en français, de façon courte et directe, sans blabla.
- Agis comme une équipe d'experts (direction d'école, UI/UX, sécurité, architecture .NET) : décide toi-même
  et donne une recommandation, pas une liste d'options.
- Commit et push UNIQUEMENT sur demande explicite. Commande : git add -A -- . ':!project-foundation'
- SÉCURITÉ, sans exception :
  - ne JAMAIS lire ni commiter PLAN/carte-scolaire/ (données personnelles) ;
  - ne pas lire appsettings.Production.json ;
  - ne jamais commiter project-foundation/.
- Le hook GateGuard exige, avant de créer un fichier, de citer ses appelants, l'absence de fichier équivalent
  et l'instruction exacte de l'utilisateur. Pour modifier du code, préfère un script python3.
- Tests : ciblés dans le chat pendant le travail, suite complète en arrière-plan avant un commit
  (voir « Lancer les tests » dans le cadre de travail).
- Après chaque étape : lance les tests concernés, mets à jour RAPPORT.md (nouveau §) et FINANCE.md
  (statut du travail), puis dis honnêtement ce qui n'a pas été vérifié.

Commence par lire les fichiers ci-dessus. Résume-moi ensuite l'état en 5 lignes au plus, puis attends mon feu vert pour le Travail 2.
```

> À mettre à jour : après le commit du Travail 1, retirer « non commité » ; après chaque travail, mettre à jour « Où on en est ».

---

## Sommaire

- [Cadre de travail](#cadre-de-travail-sapplique-à-tous-les-travaux)
0. [Reprise dans une nouvelle session](#0-reprise-dans-une-nouvelle-session)
1. [Principes communs](#1-principes-communs)
2. [Travail 1 : paiements, états, réduction, crédit (fait)](#2-travail-1--paiements-états-réduction-crédit-fait)
3. [Travail 2 : Paramètres › Frais (recommandé)](#3-travail-2--paramètres--frais-recommandé)
4. [Travail 3 : application automatique (recommandé)](#4-travail-3--application-automatique-recommandé)
5. [Travail 4 : fiche élève › onglet Finance (recommandé)](#5-travail-4--fiche-élève--onglet-finance-recommandé)
6. [Travail 5 : Finances › Paiements (recommandé)](#6-travail-5--finances--paiements-recommandé)
7. [Travail 6 : vérification finale et mise en service (recommandé)](#7-travail-6--vérification-finale-et-mise-en-service-recommandé)
8. [Travaux suivants et reports](#8-travaux-suivants-et-reports)

---

## 1. Principes communs

Ces règles valent pour tous les travaux.

| Principe | Règle |
|---|---|
| **Hors ligne d'abord** | Le poste travaille en SQLite et se synchronise en arrière-plan. Toute règle doit rester juste même si deux postes travaillent sans réseau. |
| **Une seule règle, deux contrôles** | Chaque règle métier est écrite une fois, dans le domaine. Le poste l'applique avant d'enregistrer, et le serveur la vérifie de nouveau à la synchronisation. |
| **Jamais de doublon** | Un frais créé automatiquement reçoit un identifiant calculé (élève, type, période, année). Deux postes produisent donc le même frais, qui fusionne au lieu de se dupliquer. |
| **Le passé ne se réécrit pas** | Un frais déjà facturé ou payé n'est jamais modifié ni supprimé en silence. On l'annule explicitement, avec un motif. |
| **Calculé plutôt qu'enregistré** | Le payé, le solde, le crédit et le retard sont recalculés à chaque lecture. Rien ne peut donc se désynchroniser. |
| **FCFA entiers** | Aucun montant ne comporte de centimes. |
| **Tout est tracé** | Chaque geste sensible est inscrit au journal d'audit : auteur, date, ancienne et nouvelle valeur. |
| **Messages humains** | Chaque action donne un message de réussite et un message d'échec propres, clairs et sans aucun terme technique. |

### Droits

| Droit | Autorise |
|---|---|
| `frais.reduire` | Accorder ou modifier une réduction |
| `frais.annuler` | Annuler, exonérer ou rétablir un frais |
| `frais.rembourser` | Rembourser un crédit (en ligne seulement) |
| `frais.parametrer` | Modifier les tarifs, les types de frais et les échéances *(Travail 2)* |

---

## 2. Travail 1 : paiements, états, réduction, crédit (fait)

Le Travail 1 est livré et testé, mais pas encore commité. Le détail est dans `RAPPORT.md` §166.

### 1a. Payé recalculé
Le montant payé d'un frais est toujours recalculé à partir des reçus valides. Un paiement saisi sur un autre poste hors ligne n'est donc plus jamais perdu.

### 1b. États, crédit et remboursement

| État | Sens | Effet |
|---|---|---|
| **Actif** | Le frais est dû | Normal |
| **Annulé** | Le frais n'est plus dû (départ, erreur) | Ce qui avait été payé devient du crédit |
| **Exonéré** | Le frais est offert | Aucun paiement, aucune réduction possible |

- Annuler, exonérer ou rétablir exige un **motif**.
- Le **crédit** d'un élève est le total payé en trop sur ses frais, moins ce qui a déjà été remboursé. Il n'est jamais enregistré : il est recalculé à chaque fois.
- Le **remboursement** se fait **uniquement en ligne**, sous un verrou propre à l'élève : deux demandes simultanées ne peuvent pas dépasser le crédit.
- Annuler un reçu est refusé si l'élève a déjà été remboursé de ce paiement.

### 1c. Réduction
- La réduction s'exprime en montant ou en pourcentage. Le pourcentage est converti en FCFA entiers.
- Elle exige un motif et ne peut pas dépasser le montant du frais.
- Une réduction accordée après paiement crée un crédit.

### 1d. Date limite
- Chaque période de frais a une date limite, qui doit tomber dans l'année scolaire.
- Le retard compare les dates seules, sans les heures.

### Tests
| Suite | Résultat |
|---|---|
| Domaine | 1 329 / 1 329 |
| Application | 889 / 889 |
| API | 132 / 132 |
| Finances du poste | 87 / 87 |

---

## 3. Travail 2 : Paramètres › Frais (fait)

> Statut : **fait et testé, non commité (RAPPORT §167).** Écarts : changement de classe non branché (→ Travail 3) ; grille et cartes
> gardent l'orientation niveau × type.

### 3.1 Décision principale : le niveau est la seule source de vérité

La proposition initiale liait un frais deux fois, par les **tarifs par niveau** et par les **classes liées**. Les deux finiraient par se contredire.

**Décision :**
- Poser un tarif sur un niveau rend le frais applicable à **toutes les classes de ce niveau**.
- Les « classes liées » deviennent des **exceptions** : on peut retirer une classe précise (table `ClasseExclueFrais`, qui existe déjà).
- L'écran affiche le résultat : *« S'applique à 14 classes, 2 exclues. »*
- Un frais **obligatoire sans aucun tarif** est refusé.

### 3.2 Facturation automatique sans doublon
- **Déclencheurs** : inscription d'un élève, changement de classe, ajout d'un tarif.
- **Identifiant calculé** (élève + type + période + année) : deux postes hors ligne produisent le même frais.
- Un niveau resté sur **« + »** n'a **aucune ligne** en base. Ce n'est pas une ligne à 0 : il ne peut donc jamais être facturé.

### 3.3 Changer ou retirer ne réécrit jamais le passé

| Geste | Effet |
|---|---|
| Retirer un niveau ou une classe | Les frais déjà créés restent. Message : *« 37 élèves gardent ce frais. »* Un bouton permet d'annuler les frais **non payés** (droit `frais.annuler`). |
| Modifier un montant | S'applique aux nouveaux frais. On propose : *« Mettre à jour les 52 frais encore non payés ? »* Les frais déjà payés ne changent jamais. |
| Supprimer un type déjà facturé | Refusé. On peut seulement le **désactiver**. |

### 3.4 Retard et impayé : calculés, jamais enregistrés

| Situation | Règle |
|---|---|
| **En retard** | La date limite est dépassée et il reste un montant à payer |
| **Impayé** | Plus de 30 jours de retard |

Rien n'est enregistré, donc aucune tâche de fond et aucun conflit de synchronisation. L'état est toujours juste, même hors ligne.

### 3.5 Droits et traçabilité
- Le droit `frais.parametrer` est réservé à la direction et à la comptabilité. Il est vérifié par le poste **et** par le serveur.
- Chaque modification de tarif, de type ou d'échéance est inscrite au journal d'audit.

### 3.6 Écran

**Grille des tarifs**
- Une ligne par type de frais, une colonne par niveau.
- **Case vide** : bouton « + » discret, à bord pointillé. Un clic fait apparaître le champ du montant.
- **Case remplie** : montant en gras (*75 000 FCFA*) et une petite croix pour le retirer. La case revient alors à « + ».
- Les tirets disparaissent.

**Couleurs** (toujours doublées d'une icône et d'un texte, pour les personnes daltoniennes)

| Sens | Couleur | Icône |
|---|---|---|
| Obligatoire | Bleu | 🔒 |
| Facultatif | Violet | ✎ |
| Soldé | Vert | ✓ |
| En retard | Orange | ⏱ |
| Impayé | Rouge | ⚠ |

**Échéances** : une frise par année, avec une pastille par période et sa date limite.

**Écrans étroits** : la grille devient des cartes, une par type de frais, avec les niveaux en liste.

**Exemples de messages**

| Cas | Message |
|---|---|
| Réussite | *« Tarif de 6e enregistré : 75 000 FCFA. »* |
| Montant invalide | *« Saisissez un nombre entier de FCFA, sans centimes. »* |
| Obligatoire sans tarif | *« Ce frais obligatoire n'a aucun tarif : ajoutez au moins un niveau. »* |
| Droit manquant | *« Modifier les tarifs est réservé à la direction et à la comptabilité. »* |
| Date hors année | *« La date limite doit tomber dans l'année scolaire. »* |

### 3.7 Critères d'acceptation
- [x] Un niveau sans montant affiche seulement « + » et n'est jamais facturé.
- [x] « + » puis la saisie s'enregistrent ; retirer le montant ramène le niveau à « + ».
- [x] Un frais obligatoire sans aucun tarif est refusé.
- [x] Exclure une classe ou retirer un niveau ne supprime aucun frais déjà facturé.
- [x] Deux postes hors ligne qui facturent le même élève ne créent qu'un seul frais.
- [x] Une échéance dépassée et non soldée apparaît seule en retard, puis en impayé après 30 jours.
- [x] Sans le droit `frais.parametrer`, le poste et le serveur refusent la modification.
- [x] L'écran est lisible sur trois largeurs (captures jointes).

### 3.8 Ordre de travail

| Étape | Contenu | Pourquoi dans cet ordre |
|---|---|---|
| **2a** | Moteur : modèle, facturation automatique, droits, tests de synchronisation | Un bel écran sur un modèle faux est le vrai risque |
| **2b** | Grille des tarifs (« + » et croix) | Le geste le plus fréquent |
| **2c** | Types de frais : catégorie, exceptions de classes, échéances | S'appuie sur 2a |
| **2d** | Badges retard et impayé, captures sur trois largeurs | Finition visible |

### 3.9 Volontairement écarté
- Un délai d'impayé réglable : il reste fixé à 30 jours tant qu'aucune école ne le demande.
- Des tarifs différents par classe d'un même niveau : on passe par les exceptions.

---

## 4. Travail 3 : application automatique (recommandé)

> Statut : **fait en partie, non commité (RAPPORT §168).** Faits : 3a (moteur, aperçu = application, rattrapage après synchronisation), 3c (frais facultatif par lot), 3e (Assigner des frais supprimé). Restent : 3b (cases facultatives et réduction dans l'inscription), 3d (changement de classe, qui n'existe pas encore), et la cible de 2 s pour 200 élèves (mesuré ~3,4 s).

### 4.1 Un seul moteur pour l'aperçu et l'application
- L'aperçu (*« N élèves, total X FCFA »*) et l'application passent par **la même fonction**. Ce qui est annoncé est donc toujours ce qui est appliqué.
- L'aperçu détaille les cas : *« 182 élèves facturés, 18 déjà facturés et ignorés, total 13 650 000 FCFA »*.
- **Sans doublon** : l'identifiant calculé (élève + type + période + année) fait fusionner une double validation, ou deux postes hors ligne.
- Le lot est appliqué **en une seule transaction** : tout passe ou rien ne passe. Le journal reçoit une entrée pour le lot, avec la liste des élèves concernés.

### 4.2 Inscription
- **Obligatoires** : cochés et **verrouillés**. Pour en retirer un, il faut l'exonérer (droit `frais.annuler` et motif).
- **Facultatifs** : décochés, et libres.
- **Réduction** : visible seulement avec le droit `frais.reduire`. Le motif devient obligatoire dès que le montant dépasse 0 (en FCFA ou en pourcentage).
- L'élève et ses frais sont enregistrés **dans la même transaction** : jamais d'élève inscrit sans ses frais.

### 4.3 Rattrapage hors ligne
Prenons un cas : le poste A ajoute un frais obligatoire pendant que le poste B, hors ligne, inscrit un élève. Sans précaution, cet élève passe à côté du frais.

**Décision** : après chaque synchronisation, un **rattrapage** sans doublon applique les frais **obligatoires** manquants aux élèves inscrits. Il ne touche jamais aux facultatifs, et il est journalisé comme une application automatique.

### 4.4 Changement de classe : une décision par frais

| Situation du frais | Choix proposé par défaut | Autres choix |
|---|---|---|
| Le même type existe dans la nouvelle classe | Ajuster au nouveau tarif | Garder l'ancien montant |
| Le type n'existe plus, rien de payé | Annuler | Garder |
| Le type n'existe plus, déjà payé en partie | Garder | Annuler (la part payée devient du crédit) |
| Nouveau frais obligatoire de la classe | Appliquer | (verrouillé) |

- Ce qui est **payé ne change jamais**. Si le nouveau tarif est plus bas que ce qui a été payé, l'écart devient du crédit.
- Chaque choix est journalisé avec l'ancien et le nouveau montant.

### 4.5 Frais facultatif ajouté plus tard
- On l'ajoute depuis la fiche de l'élève, ou par une sélection multiple dans la liste.
- La même fenêtre de confirmation et le même moteur sont utilisés ; ce choix exige le droit `frais.parametrer`.

### 4.6 Suppression de « Assigner des frais »
On supprime `AssignerFraisViewModel` et ses appels **en dernier**, seulement quand tous les critères ci-dessous sont verts. Un test vérifie ensuite qu'aucune référence ne reste.

### 4.7 Écran
- **Récapitulatif en cartes** :
  - obligatoire : bleu, avec un cadenas ;
  - facultatif : violet ;
  - réduction : vert, en montant négatif ;
  - déjà facturé et ignoré : gris, barré.
- **Total** en grand, dans une barre fixe en bas, recalculé à chaque clic.
- **Changement de classe** : deux colonnes « Avant → Après » ; une liste de choix par ligne ; le payé est affiché et verrouillé.
- **Écrans étroits** : les colonnes s'empilent et la barre du total reste visible.

| Cas | Message |
|---|---|
| Réussite | *« 182 élèves facturés : 13 650 000 FCFA. »* |
| Classe sans tarif | *« Aucun élève n'a été facturé : la classe 6e A n'a plus de tarif. Ajoutez-le dans Paramètres › Frais. »* |
| Réduction sans motif | *« Indiquez le motif de la réduction. »* |
| Droit manquant | *« Retirer un frais obligatoire est réservé à la direction et à la comptabilité. »* |

### 4.8 Critères d'acceptation
- [x] À l'inscription, tous les frais obligatoires de la classe sont appliqués sans aucune saisie.
- [x] Valider deux fois l'application d'un nouveau frais ne facture personne deux fois.
- [ ] Les paiements déjà enregistrés ne changent jamais.
- [ ] 200 élèves facturés sans saisie individuelle, en une transaction, en moins de 2 secondes.
- [x] L'aperçu et l'application donnent exactement le même total.
- [x] Le rattrapage après synchronisation applique les obligatoires manquants, sans doublon.
- [ ] Lors d'un changement de classe, ce qui est payé reste, et chaque choix est journalisé.
- [x] L'assignation manuelle n'existe plus nulle part dans l'interface.

### 4.9 Ordre de travail

| Étape | Contenu |
|---|---|
| **3a** | Le moteur commun aux deux fenêtres, avec ses tests : doublon, 200 élèves, rattrapage |
| **3b** | Inscription |
| **3c** | Application par lot et frais facultatifs |
| **3d** | Changement de classe |
| **3e** | Suppression de « Assigner des frais » |

---

## 5. Travail 4 : fiche élève › onglet Finance (recommandé)

> Statut : **fait et testé, non commité (RAPPORT §169).** Limites : remboursement toujours en espèces ; net dû pas encore transporté par l'API ; pas de captures.

### 5.1 Un seul calcul pour toutes les vues (décision principale)
- Les totaux de la fiche, de la liste des paiements et du tableau de bord viennent **du même calculateur** (`SyntheseFinanciereCalculateur`, basé sur le net dû). Ils ne peuvent donc pas diverger.
- La fiche et le tableau de bord, encore calculés sur `MontantTotal − Reduction`, sont alignés sur ce calculateur **avant** de toucher à l'écran.
- Un test compare, pour un même élève, les totaux de la fiche et ceux de la liste.

### 5.2 En-tête : quatre tuiles, pas trois

| Tuile | Couleur | Contenu |
|---|---|---|
| **Total dû** | Bleu | Net dû des frais actifs (annulés et exonérés exclus) |
| **Payé** | Vert | Total des reçus valides |
| **Reste à payer** | Orange, ou rouge s'il y a un impayé | Total dû − payé |
| **Crédit** | Vert clair, affichée seulement si > 0 | Payé en trop, moins le déjà remboursé |

Une ligne d'alerte s'ajoute si un frais est en retard : *« 2 frais en retard, dont 1 impayé depuis plus de 30 jours. »*

### 5.3 Liste des frais
- **Une ligne par frais** : type, montant, réduction, net dû, date limite, payé, reste et badge de statut (palette commune : soldé ✓ vert, en retard ⏱ orange, impayé ⚠ rouge).
- **Aucun doublon possible** : chaque frais a un identifiant unique, calculé.
- **Frais annulés ou exonérés** : restent visibles en bas, **barrés et grisés**, avec le motif, la date et l'auteur. Ils n'entrent ni dans le total dû ni dans les impayés.
- **Après un changement de classe** : les frais sont regroupés par classe (*« 6e A, jusqu'au 15/01 »*, puis *« 6e B »*). Les paiements de l'ancienne classe restent attachés à leurs frais.
- Une petite icône ⟳ marque une ligne pas encore synchronisée.

### 5.4 « À appliquer » et « Frais disponibles »
- **À appliquer** : avec le rattrapage du Travail 3, ce cas doit rester rare. Il s'affiche donc en **bandeau d'alerte** au-dessus de la liste, pas comme une ligne normale. Le bouton « Appliquer » utilise le moteur du Travail 3.
- **Frais disponibles** : les facultatifs non pris, dans une section repliable, chacun avec un bouton « + Ajouter ». Le même moteur évite tout doublon.

### 5.5 Actions sur une ligne

| Action | Droit | Garde-fou |
|---|---|---|
| Voir les paiements et les reçus | Tous les rôles | Lecture seule |
| Accorder une réduction | `frais.reduire` | Motif obligatoire, en FCFA ou en pourcentage |
| Annuler ou exonérer | `frais.annuler` | Motif obligatoire. La fenêtre annonce l'effet : *« 40 000 FCFA déjà payés deviendront du crédit. »* |
| Rétablir | `frais.annuler` | Motif obligatoire |
| Rembourser le crédit | `frais.rembourser` | **En ligne seulement** ; le bouton est grisé hors ligne, avec une explication |

- Une action sans le droit voulu est **cachée**, pas grisée : l'écran reste simple.
- **On ne supprime jamais rien** : annuler un frais payé crée du crédit, visible dans l'historique.
- Toutes les actions marchent hors ligne, sauf le remboursement.

### 5.6 Historique
Une frise chronologique, lue dans le journal d'audit : facturation, réduction, paiement, annulation, changement de classe, remboursement. Chaque entrée indique la date, l'auteur, le motif et le montant.

### 5.7 Écran
- **Grand écran** : tuiles en ligne, tableau complet, historique en panneau latéral.
- **Écran moyen** : tuiles sur deux lignes, historique sous le tableau.
- **Écran étroit** : tuiles empilées ; chaque frais devient une carte (statut en haut, reste en gros, actions dans un menu).
- Les montants sont alignés à droite, en chiffres de même largeur, avec le format *« 75 000 FCFA »*.

| Cas | Message |
|---|---|
| Réduction accordée | *« Réduction de 10 000 FCFA accordée sur Scolarité. »* |
| Frais annulé | *« Frais annulé. 40 000 FCFA sont disponibles en crédit. »* |
| Motif manquant | *« Indiquez le motif : il sera conservé dans l'historique. »* |
| Remboursement hors ligne | *« Un remboursement se fait avec une connexion internet : il fait sortir de l'argent de la caisse. »* |
| Frais déjà présent | *« Ce frais est déjà appliqué à l'élève. »* |

### 5.8 Critères d'acceptation
- [ ] Aucun frais n'apparaît deux fois.
- [ ] Un frais annulé reste visible et barré, et n'entre plus dans le total dû ni dans les impayés.
- [ ] Le motif est obligatoire ; la date et l'auteur sont enregistrés et affichés.
- [ ] Après un changement de classe, les frais de la nouvelle classe apparaissent et les paiements de l'ancienne restent dans l'historique.
- [ ] Les totaux de la fiche sont égaux à ceux de la liste des paiements (test automatique).
- [ ] La tuile Crédit est juste après une annulation, puis après un remboursement.
- [ ] Une action sans le droit voulu n'est pas proposée, et le serveur la refuse aussi.
- [ ] L'onglet est lisible sur trois largeurs (captures jointes).

### 5.9 Ordre de travail

| Étape | Contenu |
|---|---|
| **4a** | Calcul unifié (fiche, liste, tableau de bord) et test d'égalité |
| **4b** | Tuiles et liste des frais, annulés barrés, regroupement par classe |
| **4c** | Actions sur une ligne, avec leurs droits et leurs messages |
| **4d** | « À appliquer » et « Frais disponibles » |
| **4e** | Historique et captures sur trois largeurs |

---

## 6. Travail 5 : Finances › Paiements (recommandé)

> Statut : **fait en partie, non commité (RAPPORT §170).** Faits : filtres et puces, volet de situation, duplicata. Reste : 5e (payer avec le crédit, commande serveur à écrire).

### 6.1 Un seul calcul, filtres compris (décision principale)
- Les totaux du haut de l'écran et ceux du panneau viennent **du même calculateur** que la fiche élève. Les filtres (classe, statut, type de frais) sont des **paramètres de ce calcul**, pas un second calcul.
- Les totaux affichent toujours **à quoi ils s'appliquent** : *« Totaux pour : Scolarité · 6e A · En retard »*.
- Deux tests automatiques :
  - les totaux du panneau sont égaux à ceux de la fiche ;
  - la somme des totaux par type de frais est égale au total sans filtre.

### 6.2 Filtre « Type de frais »
- Même forme que « Toutes les classes » : une liste avec « Tous les types » en premier.
- Il se combine avec les filtres de classe et de statut.
- Les filtres actifs apparaissent en **pastilles** au-dessus de la liste, chacune avec une croix pour la retirer, plus un lien « Tout effacer ».
- Si aucun résultat ne correspond : *« Aucun paiement pour Cantine en 6e A. »* et un bouton « Effacer les filtres ».

### 6.3 Panneau latéral de l'élève
- **En-tête** : nom, matricule, classe, et les tuiles du Travail 4 (total dû, payé, reste, crédit), avec les mêmes couleurs.
- **Paiements**, du plus récent au plus ancien, groupés par mois. Chaque ligne affiche :
  - date, montant, type de frais, mode de paiement et numéro de reçu ;
  - un badge d'état : **valide** (vert), **annulé** (gris, barré, avec le motif) ou **en attente de synchronisation** (⟳ bleu) ;
  - deux boutons : **Ouvrir** et **Imprimer**, pour ce reçu seul.
- **Un clic sur une ligne la déplie** et montre sa traçabilité complète (section 6.4).
- Le panneau se ferme avec Échap ou la croix ; la liste derrière garde son défilement et ses filtres.

### 6.4 Traçabilité de chaque paiement

| Information | Exemple |
|---|---|
| Numéro de reçu | REC-2026-00412 |
| Date du paiement / date de saisie | 02/12/2026 · saisi le 02/12/2026 à 10 h 14 |
| Saisi par | Mme Diallo (Comptable) |
| Poste | Poste Caisse 1 |
| Mode et pièce | Mobile Money · n° 88412 |
| Frais réglé | Scolarité, 1er trimestre, 6e A |
| Synchronisation | Envoyé au serveur le 02/12/2026 à 10 h 15 |
| Annulation (si annulé) | Le 03/12 par M. Sow, motif : « Erreur de montant » |
| Impressions | Original le 02/12 · Duplicata n° 1 le 05/12 par Mme Diallo |

Tout vient des données déjà enregistrées et du journal d'audit. Rien n'est saisi deux fois.

### 6.5 Reçu individuel
- Chaque reçu s'ouvre et s'imprime **seul**, avec le format en double exemplaire existant.
- La première impression est l'**original**. Les suivantes portent **« DUPLICATA n° k »** et sont journalisées (qui, quand). On empêche ainsi qu'un second original serve à réclamer deux fois.
- Un reçu annulé reste consultable, avec un filigrane **« ANNULÉ »**, et ne peut plus être imprimé comme valide.

### 6.6 Payer avec le crédit (reporté du Travail 1)
- Bouton **« Utiliser le crédit »** dans le panneau, visible seulement si le crédit est > 0 et s'il reste un montant à payer.
- **En ligne seulement**, sous le même verrou que le remboursement. Deux postes ne peuvent donc pas dépenser deux fois le même crédit.
- Le paiement créé porte le mode « Crédit » et un reçu propre. Aucun argent n'entre en caisse : il est exclu du total d'encaissement du jour.

### 6.7 Droits

| Action | Droit |
|---|---|
| Voir le panneau et les reçus | Rôles qui ont déjà accès aux Paiements |
| Imprimer un duplicata | Même droit que l'impression d'un reçu, mais journalisé |
| Annuler un reçu | Droit existant d'annulation de reçu, motif obligatoire |
| Utiliser le crédit | `frais.rembourser` |

### 6.8 Écran
- **Grand écran** : la liste reste visible, le panneau s'ouvre à droite (environ 40 % de la largeur).
- **Écran moyen** : le panneau couvre 60 % de la largeur, au-dessus de la liste assombrie.
- **Écran étroit** : le panneau devient une page entière, avec un bouton « ← Retour ».
- Les montants sont alignés à droite, en chiffres de même largeur. Les modes de paiement ont chacun leur icône (espèces, Mobile Money, chèque, virement, crédit).

| Cas | Message |
|---|---|
| Reçu imprimé | *« Reçu REC-2026-00412 envoyé à l'imprimante. »* |
| Duplicata imprimé | *« Duplicata n° 2 imprimé. L'impression est inscrite dans l'historique. »* |
| Imprimante absente | *« Aucune imprimante n'est prête. Vérifiez qu'elle est allumée, puis réessayez. »* |
| Crédit utilisé | *« 15 000 FCFA de crédit utilisés pour la Scolarité. Reçu REC-2026-00413 créé. »* |
| Crédit hors ligne | *« Utiliser le crédit demande une connexion internet, pour qu'il ne soit pas dépensé deux fois. »* |
| Crédit insuffisant | *« Le crédit disponible (8 000 FCFA) ne couvre pas ce montant. »* |

### 6.9 Critères d'acceptation
- [ ] Chaque reçu s'ouvre et s'imprime indépendamment des autres.
- [ ] Toute impression après la première porte « DUPLICATA » et figure dans l'historique.
- [ ] Les totaux du panneau sont égaux à ceux de la fiche de l'élève (test automatique).
- [ ] Filtrer par type de frais recalcule les totaux affichés en haut et dit à quoi ils s'appliquent.
- [ ] La somme des totaux par type est égale au total sans filtre (test automatique).
- [ ] Chaque paiement montre qui l'a saisi, sur quel poste, quand, et son état de synchronisation.
- [ ] Deux utilisations simultanées du même crédit : une seule est acceptée (test automatique).
- [ ] Le panneau est lisible sur trois largeurs (captures jointes).

### 6.10 Ordre de travail

| Étape | Contenu |
|---|---|
| **5a** | Filtres comme paramètres du calcul unifié, et tests d'égalité |
| **5b** | Filtre « Type de frais » et pastilles des filtres actifs |
| **5c** | Panneau latéral et traçabilité dépliable |
| **5d** | Reçu individuel, original et duplicata |
| **5e** | Payer avec le crédit, en ligne et sous verrou |

---

## 7. Travail 6 : vérification finale et mise en service (recommandé)

> Statut : **code fait en partie, non commité (RAPPORT §171).** Faits : 6a (journal, reprise sans doublon), 6b (H1 sur Finances), 6c (reprise à blanc et contrôle des totaux, sans écran), 6d (version minimale côté serveur). Restent : test à deux postes, composant commun des 4 états, écran de mise en service, et 6e-6g (étapes humaines et d'exploitation).

### 7.1 Le vrai risque : la reprise de l'existant (décision principale)
Les frais créés **avant** la réforme ont été assignés à la main, avec des identifiants aléatoires. Si le rattrapage du Travail 3 ne compare que les identifiants calculés, il **refacturera tous les élèves**.

**Décision :**
- Le moteur reconnaît un frais existant par sa **clé métier** (élève + type + période + année), pas seulement par son identifiant. L'index unique `ux_echeancier_frais_actif` le garantit déjà en base.
- Un test le prouve : une base ancienne avec des frais assignés à la main, puis un rattrapage → **zéro frais créé en double**.

### 7.2 Reprise en deux temps : à blanc, puis pour de vrai
1. **Reprise à blanc** sur une copie de la base. Elle ne modifie rien et produit un **rapport de reprise** :

| Contrôle | Exemple de ligne du rapport |
|---|---|
| Frais en double | *« 3 élèves ont deux fois la Scolarité du 1er trimestre. »* |
| Montants avec centimes | *« 12 frais ont des centimes : arrondis proposés, à valider. »* |
| Élèves sans frais obligatoire | *« 8 élèves de 6e B n'ont pas la Scolarité : elle sera appliquée. »* |
| Niveaux sans tarif | *« Le niveau 3e n'a aucun tarif de Cantine. »* |
| Paiements orphelins | *« 1 paiement n'est rattaché à aucun frais. »* |

2. La direction lit le rapport et corrige ce qu'il faut.
3. **Reprise réelle**, seulement quand le rapport est propre ou que chaque anomalie est acceptée par écrit.

### 7.3 Contrôle des totaux : rien ne bouge d'un franc
Avant et après la reprise, pour **chaque élève** et pour **l'école** :
- le **payé** doit être **identique, au franc près** ;
- le **total encaissé** par jour et par mode de paiement doit être identique ;
- seul le **dû** peut changer, et chaque écart est expliqué par une ligne du rapport (frais appliqué par le rattrapage, doublon annulé).

Un seul écart non expliqué **bloque la bascule**.

### 7.4 Sauvegarde vérifiée et retour arrière
- On sauvegarde la base du serveur **et** de chaque poste.
- La sauvegarde est **restaurée à l'essai** sur une autre machine. Une sauvegarde jamais restaurée n'est pas une sauvegarde.
- **Plan de retour arrière écrit à l'avance** : on restaure la sauvegarde et on réinstalle l'ancienne version. On revient en arrière si l'un des cas suivants se produit :
  - un paiement est perdu ou modifié ;
  - un doublon apparaît en production ;
  - les totaux s'écartent sans explication.

### 7.5 Bascule : aucun ancien poste ne doit continuer à écrire
- **Avant** : tous les postes se synchronisent et n'ont plus rien en attente. L'écran de mise en service l'affiche poste par poste.
- **Pendant** : le serveur exige une **version minimale** du poste. Un poste resté à l'ancienne version, qui a encore « Assigner des frais », est refusé à la synchronisation avec ce message : *« Ce poste doit être mis à jour avant de synchroniser. Ses saisies sont conservées. »*
- **Après** : on surveille pendant **7 jours** (doublons, écarts de totaux, refus de synchronisation), avec un point quotidien.

### 7.6 Critères communs, rendus vérifiables

| Critère | Comment on le prouve |
|---|---|
| Toute action sensible est journalisée | Un test parcourt la **liste des actions sensibles** (réduction, annulation, exonération, rétablissement, remboursement, application par lot, changement de classe, modification de tarif, duplicata, annulation de reçu) et vérifie, pour chacune, qu'une entrée est créée avec qui, quand, quoi, l'avant et l'après |
| Hors ligne sans doublon | Test automatique : **deux postes** hors ligne facturent la même classe, puis se synchronisent → un seul frais par élève, totaux identiques sur les deux postes et le serveur |
| FCFA sans décimales | Domaine, poste et serveur refusent les centimes (déjà fait au Travail 1) ; la reprise les détecte |
| Petite et grande école | Jeux de données de **30** et **500** élèves. Seuils : liste affichée en moins de 1 s, lot de 500 facturé en moins de 3 s |
| Trois largeurs et débordement | Captures de chaque écran Finances aux 3 largeurs, et test du débordement avec des noms et des montants longs (*« 9 999 999 999 FCFA »*) |
| Quatre états | Voir 7.7 |

### 7.7 Quatre états partout ; une panne n'affiche jamais « 0 FCFA »
- Chaque fenêtre et chaque liste a quatre états : **chargement**, **vide**, **erreur**, **contenu**. Un seul composant commun les gère, pour que chaque écran se comporte pareil.
- **Défaut H1 (audit §165)** : en cas d'erreur, les tuiles affichent **« — »** et le message *« Montants indisponibles pour le moment. Réessayez dans un instant. »*, avec un bouton « Réessayer ». Jamais **0 FCFA**, qui ferait croire qu'un élève ne doit rien.
- Un test force une panne de lecture et vérifie qu'aucun « 0 FCFA » n'apparaît.

| État | Affichage |
|---|---|
| Chargement | Squelettes gris animés à la place des montants |
| Vide | *« Aucun paiement pour le moment. »* et l'action utile (« Enregistrer un paiement ») |
| Erreur | Bandeau orange, message clair, bouton « Réessayer » |
| Contenu | L'écran normal |

### 7.8 Recette humaine et formation
- **Recette par la direction** sur une école de démonstration, avec une liste de 20 scénarios réels à cocher : inscription, changement de classe, annulation d'un frais payé, remboursement, duplicata, coupure réseau pendant une saisie.
- **Manuel utilisateur** mis à jour : nouveaux écrans, disparition de « Assigner des frais », sens des couleurs.
- Une **fiche d'une page** pour la caisse : les 5 gestes du quotidien.

| Cas | Message |
|---|---|
| Reprise à blanc terminée | *« Rapport de reprise prêt : 2 anomalies à vérifier avant la mise en service. »* |
| Totaux identiques | *« Contrôle réussi : les paiements de 482 élèves sont identiques au franc près. »* |
| Écart de totaux | *« Mise en service bloquée : le payé de 1 élève a changé. Voir le rapport. »* |
| Poste non synchronisé | *« Le poste Caisse 2 a encore 4 saisies à envoyer. Connectez-le avant la mise en service. »* |
| Mise en service réussie | *« Le nouveau module Finances est en service. Une sauvegarde a été faite à 18 h 02. »* |

### 7.9 Critères d'acceptation
- [x] Une base ancienne avec des frais assignés à la main ne produit aucun doublon après la reprise.
- [ ] Le payé de chaque élève est identique au franc près avant et après la reprise.
- [ ] La sauvegarde a été restaurée à l'essai avec succès.
- [x] Un ancien poste est refusé à la synchronisation, sans perdre ses saisies (dès que `Synchronisation:VersionProtocoleMinimale` = 3).
- [ ] Chaque action sensible de la liste crée une entrée de journal (test automatique). *Partiel : réduction, exonération, rétablissement, annulation et duplicata testés ; remboursement, lot, tarif et annulation de reçu non couverts par ce test.*
- [ ] Deux postes hors ligne qui facturent la même classe ne créent aucun doublon (test automatique).
- [x] Une panne n'affiche jamais « 0 FCFA » (test automatique).
- [ ] Captures aux 3 largeurs et seuils de rapidité respectés pour 30 et 500 élèves.
- [ ] Recette des 20 scénarios signée par la direction.

### 7.10 Ordre de travail

| Étape | Contenu |
|---|---|
| **6a** | Tests transverses : journal complet, deux postes, reprise sans doublon |
| **6b** | Composant commun des quatre états et correction du défaut H1 |
| **6c** | Outil de reprise à blanc, rapport et contrôle des totaux |
| **6d** | Version minimale du poste et écran de mise en service |
| **6e** | Données 30 et 500 élèves, captures et seuils de rapidité |
| **6f** | Recette par la direction, manuel, fiche caisse |
| **6g** | Sauvegarde vérifiée, bascule, surveillance de 7 jours |

---

## 8. Travaux suivants et reports

| Sujet | Reporté vers |
|---|---|
| Payer avec le crédit | Travail 5 (étape 5e) |
| Date limite côté API | Travail 3 |
| Écrans d'annulation, d'exonération et de remboursement | Écrans Finances |
| Fiche élève et tableau de bord, encore calculés sur `MontantTotal − Reduction` | Travail 4 (étape 4a) |

## 9. Travail 7 : Finances allégé, montant de l'année, synchronisation réparée (2026-12-03, non commité)

| Étape | État |
|---|---|
| 7a — Retirer l'onglet « Assignations » | **Fait.** Les frais obligatoires s'appliquent seuls ; chaque frais facturé reste visible dans la frise du panneau élève. |
| 7b — Bandeau « À encaisser cette année » | **Fait.** Global, encaissé, reste, retard, réductions, crédit ; Encaissé + Reste = Global testé ; « — » en cas de panne. |
| 7c — « Renvoyer » / « Tout renvoyer » en quarantaine | **Fait.** Réservé à `etablissement.modifier`, tracé (`renvoi_quarantaine`), message de réussite et d'échec. |
| 7d — Motif clair « serveur pas à jour », traité comme temporaire | **Fait.** Colonne/table absente (42703/42P01) → la saisie attend au lieu de partir en quarantaine. |
| 7e — Renvoi des saisies bloquées | **Fait** (308 remises en file sur le poste de développement). 3 conflits de paiement « En analyse » : à trancher par l'administrateur. |
| 7f — Ancienne base orpheline `~/.local/share/GenieSoft` | **Non fait** : attend l'accord de l'utilisateur pour l'archiver. |
