---
title: "Manuel d'utilisation de GénieSchool"
subtitle: "Logiciel de gestion scolaire — édition illustrée"
lang: fr
---

<!-- Source du manuel illustré (installeur/generer-manuel-pdf.sh). Les images de captures/ sont produites par
     installeur/generer-captures-manuel.sh : ne jamais les modifier à la main. Un numéro (1), (2)… du texte correspond à la pastille
     du même numéro sur l'image, défini dans src/GenieSoft.Client/GenieSoft.Client.GuideCaptures/Scenarios.cs. -->

## Comment lire ce manuel

Chaque fonctionnalité suit toujours le même plan :

| | |
|---|---|
| **Objectif** | ce que la fonctionnalité permet de faire, en une phrase |
| **L'écran** | une capture de l'écran réel, avec des pastilles numérotées |
| **Ce que vous voyez** | le rôle de chaque élément numéroté |
| **Étapes** | les gestes à faire, dans l'ordre, une action par étape |
| **Résultat attendu** | ce que vous devez voir quand tout s'est bien passé |
| **Bonnes pratiques, erreurs fréquentes, conseils** | pour gagner du temps et éviter les pièges |

Les mots en **gras** sont écrits exactement comme sur l'écran : cherchez-les tels quels.

::: {.conseil}
**Qui fait quoi ?** En haut de chaque fonctionnalité, l'étiquette « Pour » indique les rôles concernés. Un bouton que votre rôle
n'autorise pas n'apparaît simplement pas sur votre écran.
:::

## Premier lancement

### Rattacher le poste à votre école

::: {.fiche}
**Pour :** la personne qui installe GénieSchool **Durée :** 1 minute, une seule fois par ordinateur
:::

::: {.objectif}
Indiquer à un ordinateur neuf pour quelle école il va travailler.
:::

GénieSchool s'installe avec le même fichier dans toutes les écoles. C'est au premier lancement que l'ordinateur apprend à quelle
école il appartient, grâce au **code de l'école** (8 lettres et chiffres, par exemple `K7PM-4XQ2`). Ce code vous est communiqué par
GénieSoft ; il figure aussi sur la fiche de l'établissement.

**Étapes**

1. Vérifiez que l'ordinateur est connecté à Internet : **Cette étape nécessite une connexion Internet.**
2. Lancez GénieSchool. L'écran **Rattacher ce poste à votre école** s'affiche.
3. Saisissez le code de l'école, puis cliquez sur **Rechercher l'école**.
4. Lisez le nom affiché sous **École trouvée**. Si c'est bien votre école, cliquez sur **Oui, c'est mon école** ; sinon,
   **Ce n'est pas mon école — saisir un autre code**.
5. L'écran de connexion apparaît : connectez-vous avec votre identifiant et votre mot de passe.

::: {.resultat}
**Résultat attendu :** aux lancements suivants, GénieSchool ouvre directement l'écran de connexion. Les données de l'école se
téléchargent sur le poste à la première connexion.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *Le code n'est pas reconnu.* → Vérifiez chaque caractère, ou demandez le code à GénieSoft.
- *L'identifiant est refusé alors que le mot de passe est juste.* → Le poste est peut-être rattaché à une autre école : un poste
  ne travaille que pour une seule école.
- *« Poste non autorisé ».* → Un nouveau poste doit être autorisé par GénieSoft dans les 72 heures qui suivent son rattachement.
  Contactez GénieSoft.
:::

### Les mises à jour du logiciel

::: {.fiche}
**Pour :** tous **Durée :** quelques secondes
:::

::: {.objectif}
Garder GénieSchool à jour sans réinstaller.
:::

GénieSchool vérifie seul, au démarrage puis régulièrement, si une nouvelle version existe. Quand c'est le cas, un bandeau bleu
l'annonce : vous pouvez l'installer tout de suite ou à la fermeture du logiciel. Vos saisies sont envoyées au serveur avant
l'installation : rien n'est perdu.

::: {.conseil}
**Conseil :** seules les versions signées par GénieSoft sont acceptées. Un fichier venu d'ailleurs est refusé.
:::

## Élèves

### La liste des élèves

::: {.fiche}
**Pour :** Direction · Secrétariat · Enseignants (consultation) **Durée :** immédiate
:::

::: {.objectif}
Retrouver n'importe quel élève en quelques secondes, voir son statut, et ouvrir son dossier.
:::

![La liste des élèves](captures/eleves-liste.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | Menu **Élèves** | Ouvre cette liste depuis n'importe quel écran. Le menu actif est surligné. |
| 2 | Zone de recherche | Tapez un prénom, un nom ou un matricule : la liste se filtre à chaque lettre. |
| 3 | Filtres **Tous / Actifs / Inactifs** | Inactifs = dossiers archivés (élève parti, diplômé…). Par défaut, tous les élèves sont affichés. |
| 4 | Compteur | Nombre d'élèves affichés sur le total, après recherche et filtre. |
| 5 | Une ligne d'élève | Initiales, nom, matricule et statut. Un clic ouvre le volet de consultation. |
| 6 | **Inscrire un élève** | Inscrit un élève **déjà enregistré** dans une classe (nouvelle année, transfert). |
| 7 | **Nouvel élève** | Enregistre un élève qui n'existe pas encore dans GénieSchool. |

![Zoom : recherche, filtres et compteur](captures/eleves-liste-filtres.png){.zoom}

**Étapes pour trouver un élève**

1. Cliquez sur **Élèves** (1) dans le menu de gauche.
2. Tapez les premières lettres du nom ou du matricule dans la zone de recherche (2).
3. Cliquez sur la ligne de l'élève (5).

::: {.resultat}
**Résultat attendu :** le volet de consultation s'ouvre à droite, sans quitter la liste (voir la fonctionnalité suivante).
:::

::: {.bonne-pratique}
**Bonnes pratiques**

- Cherchez par **matricule** quand vous l'avez : il est unique, contrairement aux noms (deux « Aissata Moutari » peuvent exister).
- Laissez le filtre sur **Tous** : un élève archivé n'apparaît pas sous **Actifs**, ce qui donne l'impression qu'il a disparu.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *« L'élève n'apparaît pas. »* → Vérifiez le filtre (3) et effacez la recherche (2). Si le compteur (4) affiche « 0 sur… », le
  texte tapé ne correspond à aucun nom.
- *« Il manque des élèves saisis sur un autre poste. »* → Ils arrivent à la prochaine synchronisation : regardez l'indicateur en bas
  du menu (« Synchronisé à … »).
:::

::: {.conseil}
**Conseil :** la recherche générale **Rechercher… (Ctrl + K)**, en haut du menu, trouve un élève depuis n'importe quel écran.
:::

**Exporter la liste (PDF ou Excel).** Le bouton **Exporter**, en haut à droite, enregistre **exactement la liste affichée** :
avec le filtre d'une classe (bouton « Voir les élèves » d'une classe), seuls les élèves de cette classe sortent ; la recherche et
le filtre Actifs / Inactifs s'appliquent aussi. Si vous avez coché des élèves, seuls ceux-là sont exportés. Le menu dit ce qui va
sortir (« Exporter 42 élèves (6ème A) »), puis propose :

- **PDF à imprimer** : A4 paysage, en-tête de l'école, une ligne sur deux teintée, effectif et filles / garçons en fin de liste ;
- **Classeur Excel** : titres de colonnes figés avec filtres, vraies dates (triables), total en formules.

Les colonnes : N°, Matricule, Nom, Prénom, **Classe**, Sexe, Date de naissance, Âge, Lieu de naissance, Statut. La liste est triée
par classe puis par nom. Chaque export est noté au **Journal d'audit** : une liste d'élèves contient des données personnelles.

### Consulter un élève sans quitter la liste

::: {.fiche}
**Pour :** tous les rôles **Durée :** immédiate
:::

::: {.objectif}
Voir l'essentiel d'un élève (classe, âge, tuteur, situation financière) d'un coup d'œil, puis passer au suivant.
:::

![Le volet de consultation](captures/eleves-volet.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | Ligne sélectionnée | L'élève dont le volet affiche le résumé. |
| 2 | Résumé | Classe, âge, tuteur principal et son téléphone, situation financière (**À jour**, **En retard**, **Aucun frais**). |
| 3 | **Ouvrir la fiche complète** | Ouvre le dossier entier de l'élève. |
| 4 | **Archiver ce dossier** | Retire l'élève des effectifs en gardant tout son dossier. Un motif est demandé. |

**Étapes**

1. Dans la liste, cliquez sur l'élève.
2. Lisez le résumé (2). Pour un autre élève, cliquez simplement sur une autre ligne.
3. Pour tout voir, cliquez sur **Ouvrir la fiche complète** (3). Pour refermer le volet, cliquez sur la croix en haut à droite.

::: {.resultat}
**Résultat attendu :** le résumé change à chaque clic sur une ligne ; la liste reste visible derrière.
:::

::: {.bonne-pratique}
**Bonnes pratiques :** à l'accueil des parents, le volet suffit dans la plupart des cas (classe, contact, retard de paiement) : pas
besoin d'ouvrir la fiche.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *« J'ai archivé le mauvais élève. »* → Rien n'est perdu : filtre **Inactifs**, ouvrez l'élève, puis réactivez son dossier.
:::

### Enregistrer un nouvel élève

::: {.fiche}
**Pour :** Direction · Secrétariat **Durée :** 2 minutes environ
:::

::: {.objectif}
Créer le dossier d'un élève qui arrive pour la première fois dans l'établissement, avec son tuteur principal.
:::

![Le formulaire Nouvel élève](captures/eleves-nouveau.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | **Choisir une photo** | Photo d'identité de l'élève (JPG ou PNG, 5 Mo maximum). Elle sert sur la carte scolaire. |
| 2 | **Prénom** et **Nom** | Obligatoires (astérisque rouge). |
| 3 | Matricule | En numérotation automatique, le matricule que l'élève recevra est affiché d'avance. |
| 4 | **Classe** | Facultative : l'élève peut être inscrit plus tard par **Inscrire un élève**. |
| 5 | **Tuteur principal** | Facultatif : parent ou tuteur, lien avec l'élève, téléphone, payeur et contact d'urgence. |
| 6 | Compteur des champs obligatoires | Diminue à chaque champ obligatoire rempli. À zéro, l'enregistrement est possible. |
| 7 | **Inscrire l'élève** | Enregistre le dossier. **Annuler** revient à la liste sans rien enregistrer. |

**Étape 1 — Ouvrir le formulaire.** Dans la liste des élèves, cliquez sur **Nouvel élève** (en haut à droite).

**Étape 2 — Remplir l'identité.** Saisissez au minimum le prénom, le nom, la date de naissance et le statut. Le compteur (6) vous dit
combien de champs obligatoires il reste.

![Étape 2 : identité saisie, il reste 2 champs obligatoires](captures/eleves-nouveau-rempli.png)

**Étape 3 — Ajouter le tuteur (recommandé).** Prénom, nom, lien avec l'élève et téléphone ; cochez **Responsable du paiement** et
**Contact d'urgence** si c'est le cas.

**Étape 4 — Enregistrer.** Cliquez sur **Inscrire l'élève** (7).

::: {.resultat}
**Résultat attendu :** GénieSchool revient à la liste des élèves, où le nouvel élève apparaît aussitôt avec son matricule définitif.
:::

::: {.bonne-pratique}
**Bonnes pratiques**

- Recopiez l'orthographe exacte de l'acte de naissance : elle sera imprimée sur les bulletins, la carte et les certificats.
- Saisissez le tuteur dès maintenant : sans téléphone, l'école ne peut prévenir personne en cas d'absence ou d'urgence.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *Le bouton **Inscrire l'élève** ne fait rien.* → Un champ obligatoire est vide : regardez le compteur (6) et les champs marqués
  d'un astérisque.
- *« Ce matricule est déjà attribué à un autre élève. »* → Chaque matricule est unique : vérifiez que l'élève n'est pas déjà
  enregistré (recherche dans la liste) avant d'en créer un second.
- *Vous quittez l'écran en cours de saisie.* → GénieSchool vous demande de confirmer : rien n'est perdu sans votre accord.
:::

::: {.conseil}
**Conseil :** pour une rentrée avec beaucoup d'élèves, utilisez plutôt **Importer** (menu « … » de la liste) : choisissez la classe, déposez le fichier Excel ou CSV de la classe, corrigez les lignes signalées, puis cliquez sur « Créer N élèves ». Tout est vérifié avant d'être enregistré, et l'import peut être annulé pendant 7 jours.
fourni.
:::

### La fiche de l'élève

::: {.fiche}
**Pour :** tous les rôles (les actions dépendent du rôle) **Durée :** immédiate
:::

::: {.objectif}
Retrouver tout le dossier d'un élève au même endroit : identité, contacts, parcours, notes, présences, finances et documents.
:::

![La fiche de l'élève](captures/eleves-fiche.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | Onglets | **Vue d'ensemble**, **Notes**, **Présences**, **Finances**, **Documents** : chaque onglet ouvre une partie du dossier. |
| 2 | **Modifier** | Corrige l'identité de l'élève. Le menu « … » à côté donne les autres actions (carte scolaire, certificat…). |
| 3 | Informations personnelles | Naissance, sexe, classe actuelle, matricule (bouton de copie à côté), adresse. |
| 4 | Tuteurs et contacts | **Ajouter** crée un tuteur ; **Lier** rattache un tuteur déjà enregistré (parent d'un frère ou d'une sœur). |
| 5 | Statut du dossier | Statut actuel, son historique (qui l'a changé et quand) et **Archiver ce dossier**. |
| 6 | Alertes | Ce qui demande une action : paiement en retard, pièces obligatoires manquantes, élève non inscrit cette année. |
| 7 | Parcours de scolarité | Les classes suivies, année par année. |

**Étapes**

1. Dans la liste, cliquez sur l'élève, puis sur **Ouvrir la fiche complète**.
2. Lisez les **Alertes** (6) en premier : elles disent ce qui est à faire.
3. Passez d'un onglet à l'autre (1) pour les notes, les présences, les paiements ou les documents.

::: {.resultat}
**Résultat attendu :** le fil d'Ariane en haut (« Élèves › nom de l'élève ») montre où vous êtes ; un clic sur **Élèves** ramène à
la liste.
:::

::: {.bonne-pratique}
**Bonnes pratiques :** traitez les alertes à chaque passage sur une fiche ; une alerte « pièces manquantes » réglée tôt évite un
dossier incomplet en fin d'année.
:::

**Pièces du dossier (onglet Documents).** Quand la famille apporte un papier (acte de naissance, certificat de nationalité…),
ouvrez l'onglet **Documents** et cliquez sur **Marquer fournie** sur sa ligne : aucun fichier n'est à envoyer, il suffit d'avoir vu
le papier. La date et votre nom s'inscrivent dans les colonnes **Reçue le** et **Par**, et le compteur en haut à droite avance.
En cas d'erreur, **Annuler** sur la ligne, puis **Retirer** pour confirmer. Seuls le secrétariat et l'administration voient ces boutons ;
un dossier archivé se consulte seulement.

::: {.erreur}
**Erreurs fréquentes et solutions**

- *« Aucune inscription pour l'année en cours ».* → L'élève est enregistré mais n'a pas de classe cette année : **Inscrire un élève**
  depuis la liste.
- *Un tuteur est en double.* → Utilisez **Lier** plutôt qu'**Ajouter** quand le parent existe déjà pour un autre enfant.
:::

::: {.conseil}
**Conseil :** le bouton de copie à côté du matricule évite les fautes de frappe quand vous le recopiez ailleurs.
:::

## Enseignants

### La liste des enseignants

::: {.fiche}
**Pour :** Direction · Secrétariat **Durée :** immédiate
:::

::: {.objectif}
Retrouver un enseignant, voir s'il est actif, et ouvrir son dossier.
:::

![La liste des enseignants](captures/enseignants-liste.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | Menu **Enseignants** | Ouvre cette liste depuis n'importe quel écran. |
| 2 | Zone de recherche | Tapez un nom, un code enseignant ou une spécialité : la liste se filtre à chaque lettre. |
| 3 | Filtres **Tous / Actifs / Inactifs** | Inactifs = enseignants archivés (départ, fin de contrat). |
| 4 | Compteur | Nombre d'enseignants affichés sur le total. |
| 5 | Une ligne d'enseignant | Initiales, nom et statut. Un clic ouvre un résumé, d'où l'on passe à la fiche complète. |
| 6 | **Nouvel enseignant** | Enregistre un enseignant qui n'existe pas encore dans GénieSchool. |

**Étapes pour trouver un enseignant**

1. Cliquez sur **Enseignants** (1) dans le menu de gauche.
2. Tapez les premières lettres du nom, du code ou de la matière dans la zone de recherche (2).
3. Cliquez sur la ligne de l'enseignant (5), puis demandez la fiche complète dans le résumé qui s'ouvre.

::: {.resultat}
**Résultat attendu :** la fiche de l'enseignant s'ouvre ; le fil d'Ariane en haut (« Enseignants › nom ») ramène à la liste.
:::

::: {.bonne-pratique}
**Bonnes pratiques :** laissez le filtre sur **Tous** quand vous cherchez un ancien enseignant : un enseignant archivé n'apparaît
pas sous **Actifs**.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *« L'enseignant n'apparaît pas. »* → Vérifiez le filtre (3) et effacez la recherche (2).
- *Un enseignant saisi sur un autre poste manque.* → Il arrive à la prochaine synchronisation (« Synchronisé à … » en bas du menu).
:::

### Enregistrer un nouvel enseignant

::: {.fiche}
**Pour :** Direction · Secrétariat **Durée :** 2 minutes environ
:::

::: {.objectif}
Créer le dossier d'un enseignant et indiquer les matières qu'il enseigne, pour pouvoir ensuite l'affecter aux classes.
:::

![Le formulaire Ajouter un enseignant](captures/enseignants-nouveau.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | **Prénom** et **Nom** | Obligatoires (astérisque rouge). |
| 2 | **Code enseignant** | Facultatif, 50 caractères au plus (par exemple ENS-001). Il sert à retrouver l'enseignant dans la recherche. |
| 3 | **Matières enseignées** | Cochez chaque matière que l'enseignant peut enseigner. |
| 4 | **Ajouter l'enseignant** | Enregistre le dossier. **Annuler** revient à la liste sans rien enregistrer. |

**Étape 1 — Ouvrir le formulaire.** Dans la liste des enseignants, cliquez sur **Nouvel enseignant** (en haut à droite).

**Étape 2 — Remplir l'identité.** Saisissez le prénom et le nom (1), puis choisissez le **Statut** (obligatoire). Complétez si
possible le téléphone, la qualification, la spécialité et l'email.

**Étape 3 — Cocher les matières** (3).

**Étape 4 — Enregistrer.** Cliquez sur **Ajouter l'enseignant** (4).

::: {.resultat}
**Résultat attendu :** le message « … ajouté avec succès. » s'affiche en bas et le formulaire se vide : vous pouvez saisir
l'enseignant suivant. Cliquez sur **Annuler** pour revenir à la liste, où le nouvel enseignant apparaît.
:::

::: {.bonne-pratique}
**Bonnes pratiques**

- Donnez un code à chaque enseignant (ENS-001, ENS-002…) : c'est plus sûr qu'un nom pour le retrouver.
- Cochez toutes ses matières dès maintenant : une classe ne peut lui confier qu'une matière qu'il enseigne.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *« Le prénom est obligatoire. », « Le nom est obligatoire. » ou « Le statut est obligatoire. »* → Remplissez le champ signalé en
  rouge, puis cliquez de nouveau sur **Ajouter l'enseignant**.
- *« Le code enseignant ne doit pas dépasser 50 caractères. »* → Raccourcissez le code.
:::

::: {.conseil}
**Conseil :** pour plusieurs enseignants à la suite, restez sur le formulaire : il se vide après chaque ajout.
:::

### La fiche de l'enseignant

::: {.fiche}
**Pour :** Direction · Secrétariat (consultation : tous les rôles) **Durée :** immédiate
:::

::: {.objectif}
Voir tout le dossier d'un enseignant : identité, matières, classes, charge horaire, emploi du temps et ce qui reste à faire.
:::

![La fiche de l'enseignant](captures/enseignants-fiche.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | Onglets | **Vue d'ensemble** (le dossier) et **Documents** (contrat, diplômes : PDF, JPG ou PNG, 10 Mo au plus). |
| 2 | **Modifier** | Corrige l'identité, le statut ou les matières de l'enseignant. |
| 3 | **Archiver** | Retire l'enseignant des effectifs actifs en gardant tout son dossier. |
| 4 | Identité et contact | Code (bouton de copie à côté), statut contractuel, téléphone, email, qualification, spécialité. |
| 5 | Matières enseignées | Les matières cochées à l'enregistrement. |
| 6 | Statut du dossier | **Actif** : l'enseignant peut être affecté à des classes, des emplois du temps et des stages. |
| 7 | Alertes | Ce qui demande une action, par exemple des évaluations encore en brouillon dans Notes & bulletins. |

**Étapes**

1. Dans la liste, cliquez sur l'enseignant, puis ouvrez la fiche complète.
2. Lisez les **Alertes** (7) en premier.
3. Plus bas, **Classes et charge horaire** donne ses classes et ses heures par semaine ; à droite, **Emploi du temps** montre ses
   cours du jour.

::: {.resultat}
**Résultat attendu :** le fil d'Ariane en haut (« Enseignants › nom ») montre où vous êtes ; un clic sur **Enseignants** ramène à
la liste.
:::

::: {.bonne-pratique}
**Bonnes pratiques :** archivez un enseignant qui quitte l'école plutôt que de le laisser actif : il ne sera plus proposé dans les
classes et les emplois du temps, et son historique reste consultable.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *« J'ai archivé le mauvais enseignant. »* → Filtre **Inactifs** dans la liste, ouvrez sa fiche, puis réactivez-le.
:::

::: {.conseil}
**Conseil :** la carte **Rémunération** (bouton **Définir**) prépare le salaire de l'enseignant, payé ensuite depuis Finances,
onglet **Salaires**.
:::

## Classes

### La liste des classes

::: {.fiche}
**Pour :** Direction · Secrétariat (consultation : tous les rôles) **Durée :** immédiate
:::

::: {.objectif}
Voir toutes les classes de l'année, regroupées par cycle, avec leur titulaire, leur salle et leur effectif.
:::

![La liste des classes](captures/classes-liste.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | Menu **Classes** | Ouvre cette liste depuis n'importe quel écran. |
| 2 | Zone de recherche | Tapez le nom d'une classe ou d'un professeur. |
| 3 | Filtres **Toutes / Actives / Archivées** | Archivées = classes fermées, gardées pour l'historique. |
| 4 | Une carte de classe | Nom, salle, titulaire, et effectif (inscrits / effectif maximum) avec sa jauge. |
| 5 | **Voir la classe** | Ouvre la fiche de la classe. |
| 6 | **Dupliquer** suivi de l'année | Recopie les classes de l'année en cours dans l'année suivante (voir le conseil). |
| 7 | **Nouvelle classe** | Crée une classe. |

**Étapes pour ouvrir une classe**

1. Cliquez sur **Classes** (1) dans le menu de gauche.
2. Repérez la classe dans son cycle (Primaire, Collège, Lycée…) ou tapez son nom dans la recherche (2).
3. Cliquez sur **Voir la classe** (5).

::: {.resultat}
**Résultat attendu :** la fiche de la classe s'ouvre (fonctionnalité suivante).
:::

::: {.bonne-pratique}
**Bonnes pratiques :** surveillez la jauge d'effectif (4) à la rentrée : elle montre d'un coup d'œil les classes presque pleines.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *Le bouton **Dupliquer** est grisé.* → Passez la souris dessus : la raison s'affiche, par exemple « Aucune année scolaire ne suit
  2026-2027. Créez-la dans Paramètres › Académique. »
- *Une classe a disparu.* → Elle est peut-être archivée : filtre **Archivées** (3).
:::

::: {.conseil}
**Conseil :** à la rentrée, créez d'abord la nouvelle année dans **Paramètres › Académique**, puis utilisez **Dupliquer** (6) : les
classes déjà présentes dans la nouvelle année ne sont pas recréées, vous pouvez donc relancer sans risque de doublon.
:::

### La fiche de la classe

::: {.fiche}
**Pour :** tous les rôles (les actions dépendent du rôle) **Durée :** immédiate
:::

::: {.objectif}
Retrouver au même endroit tout ce qui concerne une classe : informations, matières et enseignants, appel du jour, emploi du temps,
élèves.
:::

![La fiche de la classe](captures/classes-fiche.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | **Modifier** | Change le nom, la salle, l'effectif maximum, les matières, les enseignants ou le professeur principal. |
| 2 | Informations générales | Cycle, niveau, effectif, salle, professeur principal, année scolaire. |
| 3 | Matières et enseignants | Chaque matière de la classe, son enseignant et son coefficient. |
| 4 | Présence aujourd'hui | Où en est l'appel du jour ; **Faire l'appel** l'ouvre directement. |
| 5 | Emploi du temps | Heures de cours par semaine ; **Voir l'emploi du temps complet**. |
| 6 | Alertes | Ce qui demande une action pour cette classe. |

**Étapes**

1. Dans la liste des classes, cliquez sur **Voir la classe**.
2. Vérifiez que chaque matière a un enseignant (3) : sans enseignant, aucune note ne peut être saisie dans cette matière.
3. Plus bas, **Élèves de la classe** liste les inscrits ; **Voir tous les élèves** les ouvre dans la liste des élèves.

::: {.resultat}
**Résultat attendu :** le fil d'Ariane en haut (« Classes › nom de la classe ») ramène à la liste d'un clic.
:::

::: {.bonne-pratique}
**Bonnes pratiques :** vérifiez les coefficients (3) avant la première évaluation : ils servent au calcul des moyennes des
bulletins.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *En saisie des notes : « Aucun enseignant n'est affecté à … pour … ».* → **Modifier** (1), puis choisissez l'enseignant de cette
  matière.
- *« Aucun enseignant n'a cette matière dans sa fiche. »* → La liste ne propose que les enseignants qui enseignent la matière.
  Ajoutez la matière dans la fiche de l'enseignant (Enseignants › Modifier), puis revenez.
- *« … n'est pas affecté à « … » dans la classe « … ». »* (emploi du temps) → Un créneau ne peut réunir qu'une matière et un
  enseignant affectés à cette classe. Faites d'abord l'affectation ici.
:::

## Notes & bulletins

### Saisir les notes d'une évaluation

::: {.fiche}
**Pour :** Enseignants · Direction **Durée :** 5 minutes par évaluation environ
:::

::: {.objectif}
Créer une évaluation (devoir, composition…) et saisir les notes de toute la classe au clavier, sans souris.
:::

![La saisie des notes](captures/notes-saisie.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | **Classe**, **Matière**, **Période** | Le contexte de saisie. À droite : l'enseignant de la matière et le nombre d'élèves. |
| 2 | Une évaluation | Nom, date, note maximale, poids, nombre de notes saisies (avec une fine barre) et état (**Brouillon**, **Verrouillée**…). Un clic l'ouvre. |
| 3 | **Ajouter une évaluation** | Crée une évaluation : type, intitulé, **poids dans la moyenne**, note maximale et date. |
| 4 | Recherche et raccourcis | Retrouve un élève ; rappelle les touches de saisie. |
| 5 | État de la note | **Absent · compte 0**, **Non noté** ou la note saisie. |
| 6 | **Notes / Vue d'ensemble** | Passe de la saisie d'une évaluation au tableau de toutes les évaluations de la période. **← Avancement**, au-dessus, ramène à l'avancement de toute la période. |
| 7 | **Verrouiller…** (ou **Enregistrer**) | L'action principale : **Enregistrer** pendant une saisie, puis **Verrouiller…** pour que l'évaluation compte dans le bulletin. |

**Étape 1 — Choisir le contexte.** Cliquez sur **Notes & bulletins**, onglet **Saisie des notes**, puis choisissez la classe, la
matière et la période (1).

**Étape 2 — Choisir ou créer l'évaluation.** Cliquez sur une évaluation existante (2) ou sur **Ajouter une évaluation** (3).

**Étape 3 — Saisir les notes.** Tapez la note de chaque élève : **Entrée** ou **↓** passe à l'élève suivant, **↑** revient au
précédent, **a** marque absent (compte 0), **n** laisse non noté.

**Étape 4 — Enregistrer.** Cliquez sur **Enregistrer** (7). Quand toutes les notes sont saisies, cliquez sur **Verrouiller…** (un
enseignant voit à la place **Soumettre pour validation…** : la direction valide ensuite).

::: {.resultat}
**Résultat attendu :** le compteur de l'évaluation (« 11/11 saisies ») se met à jour ; une fois verrouillée, l'évaluation passe à
**Verrouillée** et compte dans la moyenne officielle. La barre du bas donne la moyenne, la plus forte et la plus faible note, et la part
des notes ≥ 10/20.
:::

::: {.conseil}
**Le poids d'une évaluation.** Une évaluation de poids 2 compte deux fois : avec 10 (poids 1) et 16 (poids 2), la moyenne est
(10 + 16 × 2) ÷ 3 = 14. Une note sur 40 est d'abord ramenée sur 20 (30/40 = 15/20). Le poids ne se change que tant que
l'évaluation est en brouillon. Si votre école calcule une **moyenne simple**, le champ est grisé : les poids ne comptent pas.
:::

### La vue d'ensemble d'une matière

**Notes / Vue d'ensemble** montre toutes les évaluations de la matière sur la période, une colonne chacune.

- L'en-tête de colonne donne le barème et le poids (« /20 · ×2 ») et la date. Une évaluation annulée est grisée et barrée.
  **Un clic sur l'en-tête** ouvre « Modifier l'évaluation ».
- **Moyenne provisoire** compte toutes les évaluations non annulées ; **moyenne officielle**, celle du bulletin, seulement les
  verrouillées. Les deux sont calculées exactement comme le bulletin (mêmes composantes, mêmes poids).
- **Un clic sur une moyenne** ouvre « Comment cette moyenne est calculée » : chaque note ramenée sur 20, son poids, la moyenne de
  chaque partie (notes de classe, composition), puis la moyenne de la matière.
- Sous le tableau, une ligne de synthèse par évaluation : moyenne, plus forte, plus faible et part des notes ≥ 10/20.
- **Exporter en PDF** ou **Exporter en Excel** enregistre ce tableau tel qu'affiché.

::: {.bonne-pratique}
**Bonnes pratiques**

- Enregistrez avant de changer de classe ou d'évaluation.
- Ne verrouillez qu'une évaluation complète : ensuite, seules les corrections de la direction (neutraliser une note, annuler
  l'évaluation, avec motif) sont possibles.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *« Corrigez les notes signalées en rouge avant d'enregistrer. »* → Une note dépasse la note maximale ou n'est pas un nombre.
- *« Enregistrez vos modifications avant de verrouiller « … ». »* → Cliquez d'abord sur **Enregistrer**.
- *« « … » ne contient aucune note : il n'y a rien à verrouiller. »* → Saisissez les notes avant de verrouiller.
- *« Aucun enseignant n'est affecté à … pour … ».* → Affectez un enseignant à la matière dans la fiche de la classe.
:::

::: {.conseil}
**Conseil :** le menu « … » d'une ligne donne l'historique de la note : chaque changement, avec son auteur.
:::

### Importer les notes depuis Excel

::: {.fiche}
**Pour :** Enseignants · Direction **Durée :** 5 minutes environ
:::

::: {.objectif}
Remplir les notes de toute une classe dans Excel, puis les importer d'un coup, avec les mêmes règles que la saisie à l'écran.
:::

**Étape 1 — Télécharger le modèle.** Dans la saisie des notes, choisissez la classe, la matière et la période, puis cliquez sur
**Importer des notes (Excel)** sous la liste des évaluations. Cliquez sur **Télécharger le modèle**. Le fichier contient les élèves
de la classe et une colonne par évaluation, avec les notes déjà saisies. La direction peut cocher **Toutes les matières** : le fichier
a alors une feuille par matière. Les évaluations doivent exister avant : créez-les d'abord avec **Ajouter une évaluation**.

**Étape 2 — Remplir le modèle.** Dans chaque case : un nombre (12,5 ou 12.5 ; 14/20 est accepté), **ABS** pour un absent (compte 0),
**NN** ou **DISP** pour non noté (ne compte pas), ou rien (rien n'est enregistré). Vous pouvez trier les lignes ou en supprimer. Une
colonne marquée 🔒 est verrouillée : elle sera ignorée.

**Étape 3 — Vérifier.** Cliquez sur **Choisir le fichier rempli**. GénieSchool compare chaque case aux notes enregistrées : nouvelles,
identiques, **différentes** (ancienne → nouvelle) et **à corriger**. Corrigez une erreur directement dans la case. Pour une note
différente, l'ancienne est **gardée** sauf si vous cochez **Remplacer** ; **Remplacer toutes les différences** demande de taper leur
nombre pour confirmer.

**Étape 4 — Enregistrer.** Cliquez sur **Enregistrer N notes** : tout est enregistré d'un coup, ou rien. Tant que les évaluations ne
sont pas verrouillées, **Annuler cet import** remet les notes d'avant ; une note modifiée depuis l'import est gardée.

::: {.erreur}
**Erreurs fréquentes et solutions**

- *« Ce fichier a été modifié en dehors de GénieSchool »* → Les colonnes cachées du modèle ont été touchées, ou le fichier vient d'une autre école. Téléchargez un nouveau modèle.
- *« Ce fichier est celui de 5e B… »* → Choisissez la classe du fichier, ou téléchargez le modèle de la classe ouverte.
- *« … n'est pas dans la classe … : ignoré »* → Une ligne a été ajoutée à la main. Inscrivez l'élève, puis téléchargez un nouveau modèle.
- *« Des notes ont été modifiées depuis la vérification »* → Quelqu'un a saisi des notes entre-temps : déposez de nouveau le fichier.
- *« La clé de sécurité de l'école n'est pas encore sur ce poste »* → Synchronisez, puis réessayez.
:::

### Générer les bulletins

::: {.fiche}
**Pour :** Direction **Durée :** quelques minutes par classe
:::

::: {.objectif}
Calculer les moyennes et les rangs d'une période pour chaque classe, tenir le conseil de classe, puis consulter et exporter les
bulletins.
:::

![L'onglet Bulletins](captures/notes-bulletins.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | **Avancement de la période** et **Période** | Le trimestre ou le semestre traité, choisi dans la ligne de titre. |
| 2 | Les étapes | **Saisie → Validation → Bulletins → Conseil → Publiés** : le nombre de classes à chaque étape. Un clic filtre ; un second clic retire le filtre. Une phrase dit quoi faire ensuite. |
| 3 | La grille classes × matières | ✓ tout est verrouillé · ◐ en cours · ○ aucune évaluation · — matière non enseignée. Un clic ouvre la saisie de ce cours. Un enseignant ne voit que ses cours. |
| 4 | Statut | **Non généré**, **Générés**, **Publiés**… et, en clair, ce qui manque (« Sans évaluation : Anglais. »). |
| 5 | **Générer** ou **Voir** | L'action principale de la ligne. |
| 6 | Menu **⋯** | **Conseil de classe**, **Régénérer**, export PDF ou Word, impression. |

**Étapes**

1. Vérifiez que les évaluations de la période sont **verrouillées** : seules elles comptent.
2. Onglet **Bulletins** (1), choisissez la période (2).
3. Sur la ligne de la classe, cliquez sur **Générer** (5). Si la classe n'est pas complète, GénieSchool le dit et propose
   **Compléter d'abord** (conseillé) ou **Générer quand même** ; ce second choix est inscrit au journal.
4. Tenez le **Conseil de classe** (menu ⋯), puis **Voir** pour relire, publier et imprimer.

::: {.resultat}
**Résultat attendu :** la ligne de la classe affiche sa moyenne et son statut ; **Voir** devient l'action principale, et le menu ⋯ propose l'export et **Régénérer**.
:::

::: {.bonne-pratique}
**Bonnes pratiques :** générez quand toute la classe est complète ; après une correction, **Régénérez** : un bulletin déjà publié
passe alors à l'état « Corrigé ».
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *« Aucune évaluation n'est verrouillée pour … sur … : il n'y a rien à calculer. »* → Verrouillez les évaluations dans l'onglet
  **Saisie des notes**.
- *« La génération des bulletins demande une connexion. »* → Vos notes sont enregistrées sur le poste ; réessayez une fois connecté.
:::

::: {.conseil}
**Conseil :** si l'école bloque les bulletins en cas d'impayé, le message indique le montant restant : enregistrez le paiement dans
Finances, et le bulletin redevient disponible.
:::

### Comment les moyennes sont calculées

::: {.objectif}
Comprendre d'où vient chaque chiffre du bulletin, pour pouvoir le vérifier et l'expliquer à un parent.
:::

1. Chaque note est ramenée sur 20 (8 sur 10 devient 16 sur 20). **Absent** compte 0 ; une note non saisie est ignorée.
2. Moyenne de la matière (modèle collège / lycée) = (moyenne des notes de classe + moyenne de la composition) ÷ 2. S'il n'y a pas
   de composition, la matière prend la moyenne des notes de classe.
3. Points = moyenne de la matière × coefficient. (Dans une composante, chaque note compte autant de fois que le **poids** de son évaluation.)
4. Moyenne générale = total des points ÷ total des coefficients. Une matière sans aucune note est marquée **NC**.
5. Rang : les élèves à égalité ont le même rang, et le rang suivant est sauté (deux 2e, puis un 4e).

::: {.conseil}
**Conseil :** dans la vue d'ensemble d'une matière, un clic sur une moyenne montre son calcul pas à pas. L'aperçu du bulletin affiche aussi le détail de chaque moyenne (par exemple « 11,69 = 93,50 points ÷ 8 coefficients »).
Le guide **Comment GénieSchool calcule les bulletins**, fourni avec le logiciel, détaille chaque règle avec un exemple complet.
:::

## Présences

### Faire l'appel

::: {.fiche}
**Pour :** Enseignants · Vie scolaire · Direction **Durée :** 1 minute par classe
:::

::: {.objectif}
Noter en début de cours qui est présent, absent ou en retard.
:::

![Faire l'appel](captures/presences-appel.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | Onglet **Faire l'appel** | L'appel d'une classe pour une date. |
| 2 | **Classe**, **Date**, **Cours (optionnel)** | La classe, le jour (aujourd'hui par défaut) et, si vous le voulez, le cours précis. |
| 3 | Un élève | Nom et matricule. |
| 4 | **Présent / Absent / Retard** | Tous les élèves sont **Présent** au départ : ne touchez qu'aux absents et aux retards. |

**Étapes**

1. Cliquez sur **Présences**, onglet **Faire l'appel** (1).
2. Choisissez la classe (2) ; vérifiez la date.
3. Cliquez sur **Absent** ou **Retard** (4) pour les élèves concernés.
4. En bas de la liste, cliquez sur **Enregistrer l'appel**.

::: {.resultat}
**Résultat attendu :** le message « Appel enregistré : … présence(s) créée(s), … modifiée(s). » s'affiche ; la fiche de la classe
montre que l'appel du jour est fait.
:::

::: {.bonne-pratique}
**Bonnes pratiques :** faites l'appel dans les premières minutes du cours, et choisissez le cours (2) quand la classe a plusieurs
cours dans la journée.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *« Impossible d'enregistrer l'appel pour une date future. »* → Corrigez la date.
- *« Sélectionnez une classe et une date avant d'enregistrer. »* → Choisissez la classe (2).
- *« Aucun élève à enregistrer pour cette classe. »* → Aucun élève n'est inscrit dans cette classe cette année.
:::

### Le registre des absences

::: {.fiche}
**Pour :** Vie scolaire · Direction **Durée :** immédiate
:::

::: {.objectif}
Retrouver les absences et les retards, et justifier ceux pour lesquels la famille a donné un motif.
:::

![Le registre des absences](captures/presences-registre.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | Onglet **Registre des absences** | Toutes les absences et tous les retards enregistrés. |
| 2 | Zone de recherche | Un élève ou une classe. Dessous : filtres **Classe**, **Cours**, **Justification** (**Tous** par défaut, ou **En attente**), **Du** et **Au**. À droite, le nombre d'absences affichées. |
| 3 | **Réinitialiser les filtres** | Revient à la liste complète. |
| 4 | Type et justification | **Absence** ou **Retard** (avec le motif s'il est connu) ; **En attente**, **Justifiée** ou **Non justifiée**. |

**Étapes**

1. Cliquez sur **Présences**, onglet **Registre des absences** (1).
2. Retrouvez l'élève par la recherche (2) ou les filtres.
3. Sur sa ligne, ouvrez le menu « … » et choisissez **Marquer comme justifiée**.

::: {.resultat}
**Résultat attendu :** le message « … : absence marquée comme justifiée. » s'affiche et la ligne passe à **Justifiée**.
:::

::: {.bonne-pratique}
**Bonnes pratiques :** justifiez dès que la famille apporte le motif : passé le délai fixé par l'école, l'absence est signalée
« Délai dépassé » et seule la direction peut encore la justifier (la justification tardive est notée au journal d'audit).
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *La liste est vide.* → Un filtre est actif : **Réinitialiser les filtres** (3).
- *« … absence(s) n'ont pas pu être justifiées, le délai de justification étant dépassé … »* → Demandez à la direction.
:::

::: {.conseil}
**Conseil :** cochez plusieurs lignes, puis **Marquer comme justifiées** pour les traiter en une fois.
:::

## Finances

### Suivre les paiements

::: {.fiche}
**Pour :** Comptable · Direction **Durée :** immédiate
:::

::: {.objectif}
Voir d'un coup d'œil ce qui est encaissé et ce qui est en retard, et retrouver la situation de chaque élève.
:::

![L'écran Finances, onglet Paiements](captures/finances-liste.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | Indicateurs | **Paiements en retard**, **Encaissé**, **Reçus émis**, **Dépenses** et **Solde net**. Au-dessus, le bandeau **À encaisser cette année** résume l'encaissé, le reste et le retard ; en dessous, la ligne **Accordé aux familles** montre les réductions et les exonérations. |
| 2 | Onglets | **Paiements**, **Encaissements**, **Dépenses**, **Salaires**. |
| 3 | Zone de recherche | Un élève ou une classe. |
| 4 | Filtres **Tous / À jour / En retard / Impayé** | Ne montre que les élèves dans cette situation. |
| 5 | Une ligne d'élève | Classe, **Payé** (avec une barre de progression et le montant dû en dessous), **Reste**, prochaine échéance et statut. Le menu de la ligne propose **Voir la situation** : le détail de l'élève s'ouvre à droite. |
| 6 | **Ajouter un frais facultatif** | Facture un frais facultatif (cantine, transport…) à une classe ou à toute l'école. Les frais obligatoires, eux, sont facturés automatiquement. Seules les classes qui ont un tarif pour ce frais sont proposées. |

**Étapes pour trouver les retards**

1. Cliquez sur **Finances** dans le menu (le nombre à côté rappelle les paiements en retard).
2. Cliquez sur le filtre **En retard** (4).
3. Pour une classe seulement, choisissez-la dans **Toutes les classes**.

::: {.resultat}
**Résultat attendu :** la liste ne garde que les élèves en retard, avec le montant restant (**Reste**) et la date d'échéance.
:::

::: {.bonne-pratique}
**Bonnes pratiques :** consultez ce filtre chaque semaine ; un retard traité tôt évite un bulletin bloqué en fin de trimestre.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *Un élève n'a aucune ligne.* → Son niveau n'a pas de tarif : complétez les **Tarifs** (Paramètres › Frais de scolarité). Les
  frais obligatoires sont alors facturés automatiquement.
- *Les années passées manquent.* → Cochez **Inclure les années avant …**, ou choisissez l'année dans la barre latérale.

**Les statuts d'un élève :** **À jour** (vert), **En retard** dès qu'une date limite est dépassée (orange), **Impayé** après plus
de 30 jours de retard (rouge).
:::

### Enregistrer un paiement

::: {.fiche}
**Pour :** Comptable · Direction **Durée :** 1 minute
:::

::: {.objectif}
Encaisser un versement d'une famille et lui remettre un reçu.
:::

**Étape 1 — Ouvrir la fenêtre.** Dans **Finances**, cliquez sur **Enregistrer un paiement** (en haut à droite).

**Étape 2 — Choisir l'élève.** Tapez son nom, son prénom ou son matricule : ses **Échéances à régler** s'affichent, celles en
retard sont signalées.

**Étape 3 — Répartir l'argent.** Saisissez le **Montant remis par le parent**, puis cliquez sur **Répartir** : la somme règle les
échéances de la plus ancienne à la plus récente, jamais au-delà de ce qui est dû. Chaque ligne reste modifiable. Si le parent a
donné plus que ce que l'élève doit, le surplus s'affiche en rouge : rendez la monnaie ou corrigez le montant.

**Étape 4 — Compléter.** **Date du paiement**, mode de paiement (espèces, Mobile Money…) et, si besoin, un motif. Un seul reçu
est créé pour toutes les échéances réglées.

**Étape 5 — Enregistrer**, puis **Voir le reçu** pour l'imprimer ou l'exporter en PDF ou Word. Le reçu sort en **double sur une seule feuille A4** : la moitié du haut (« EXEMPLAIRE ÉCOLE ») reste à l'école, celle du bas (« EXEMPLAIRE PARENT ») est remise à la famille. Pliez puis découpez le long des pointillés « DÉCOUPER ICI ». Seul le comptable signe et appose le cachet.

::: {.resultat}
**Résultat attendu :** le solde de l'élève diminue dans la liste, et le reçu apparaît aussi dans **Documents**.
:::

::: {.bonne-pratique}
**Bonnes pratiques :** remettez toujours le reçu imprimé à la famille ; gardez le numéro proposé, il suit la numérotation de l'école.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *« Le numéro de reçu « … » est déjà utilisé. Générez-en un nouveau. »* → Laissez GénieSchool proposer le numéro.
- *Une échéance est fausse.* → Elle peut encore être corrigée (montant, date) tant qu'aucun paiement n'a été enregistré dessus.
- *Le reçu porte « DUPLICATA ».* → C'est normal dès la deuxième impression ou exportation du même reçu.
:::

::: {.conseil}
**Conseil :** les dépenses de l'école (eau, électricité…) s'enregistrent dans l'onglet **Dépenses** ; une dépense saisie par erreur
s'annule avec un motif et reste tracée.
:::

### Ce qui est accordé aux familles

Sous la barre de progression du bandeau **À encaisser cette année**, la ligne **Accordé aux familles** donne ce que l'école a
renoncé à encaisser :

| Élément | Ce qu'il compte |
|---|---|
| **Réductions** | Les remises sur les frais encore actifs, et le nombre d'élèves qui en ont une. |
| **Exonérations** | Les frais dont l'élève est exonéré, et le nombre d'élèves exonérés. Ce qui avait déjà été payé avant l'exonération n'y est pas : il apparaît en **Payé en trop (crédit)**. |

Ces montants **ne comptent pas dans le total** : **Encaissé + Reste à encaisser** donne toujours le montant global, au franc près.
Un frais **annulé** (erreur de saisie) n'apparaît nulle part : ce n'est pas une aide.

1. Cliquez sur **Réductions** ou sur **Exonérations**.
2. La liste ne garde que les élèves concernés ; une pastille rappelle le filtre. Cliquez sur sa croix, ou sur **Voir toute
   l'année**, pour revenir à la liste complète.

### Retrouver un encaissement

L'onglet **Encaissements** liste **les reçus** de l'année, **du plus récent au plus ancien** : c'est le journal de caisse.

![L'onglet Encaissements : les reçus groupés par mois, avec le sous-total à droite](captures/finances-encaissements.png)

| Élément | Rôle |
|---|---|
| **Période** | **Aujourd'hui**, **Cette semaine**, **Ce mois** (par défaut), **Mois précis** (choisissez le mois), **Toute l'année** ou **Dates…** (du … au …, dans l'année scolaire). |
| **Mode** | Espèces, Mobile Money… Un reçu payé de plusieurs façons porte la mention **Plusieurs modes**. |
| Recherche | Le nom d'un élève ou un numéro de reçu. |
| Ordre | **Plus récents en haut** ; cliquez pour mettre les plus anciens en haut. |
| **Total des lignes affichées** | La somme des reçus visibles, et leur nombre. Il suit toujours les filtres. |
| Groupes | **Aujourd'hui**, **Hier**, puis un jour par jour sur la semaine, puis un mois par mois. Le sous-total du groupe est à droite. |

Un clic sur une ligne ouvre le reçu : vous pouvez le réimprimer (**DUPLICATA**) ou l'annuler, selon vos droits. Le bouton retour
vous ramène à l'onglet **Encaissements**.

::: {.resultat}
**Résultat attendu :** en fin de journée, **Aujourd'hui** donne d'un coup d'œil ce qui est entré en caisse.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *« La date de début doit être avant la date de fin. »* → Inversez les deux dates.
- *« Choisissez des dates dans l'année scolaire… »* → Les dates doivent être entre le début et la fin de l'année choisie dans la
  barre latérale.
- *Un reçu barré avec **Annulé**.* → Il a été annulé : il reste visible pour le contrôle, mais il n'est pas compté dans le total.
- *L'onglet n'apparaît pas.* → Votre rôle ne permet pas de consulter les paiements.
:::

### Annuler un reçu

::: {.fiche}
**Pour :** Direction · Comptable (droit d'annuler un reçu) **Durée :** 1 minute
:::

::: {.objectif}
Défaire un paiement saisi par erreur, en gardant une trace.
:::

**Étapes**

1. Ouvrez le reçu (**Voir le reçu**), puis cliquez sur **Annuler ce reçu**.
2. Saisissez le motif (obligatoire) et retapez votre mot de passe.
3. Confirmez.

::: {.resultat}
**Résultat attendu :** tout le reçu est annulé, chaque échéance retrouve son reste à payer, et un avis d'annulation (**AN-** suivi
du numéro du reçu) est imprimé en rouge sur le reçu avec le motif.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *L'annulation est refusée.* → L'argent de ce reçu a déjà été remboursé : un reçu remboursé ne s'annule plus.
:::

### Réduire, exonérer ou annuler un frais

::: {.fiche}
**Pour :** Direction · Comptable **Durée :** 1 minute
:::

::: {.objectif}
Adapter ce qu'un élève doit payer : remise, bourse, dispense ou frais facturé par erreur.
:::

Ces gestes se font dans la fiche de l'élève, onglet **Finances**, avec le menu **…** de la ligne du frais. Chacun demande un motif
et reste inscrit dans l'historique de l'élève (date, auteur, avant et après).

| Geste | Quand l'utiliser | Effet |
|---|---|---|
| **Accorder une réduction** | Remise familiale, bourse partielle | L'élève paie moins. En FCFA ou **En pourcentage**. |
| **Exonérer l'élève** | Enfant du personnel, bourse complète | L'élève ne doit plus rien pour ce frais ; le frais reste visible. |
| **Annuler le frais** | Frais facturé par erreur | Le frais apparaît barré en bas de la fiche. |
| **Rétablir le frais** | Erreur d'exonération ou d'annulation | Le frais redevient dû. |

::: {.resultat}
**Résultat attendu :** les tuiles **Dû**, **Payé**, **Reste** et **Crédit** de la fiche sont recalculées. Un frais exonéré ou
annulé ne compte plus dans le reste à encaisser de l'école.
:::

::: {.conseil}
**Conseil :** si l'élève avait déjà payé, l'argent en trop devient un **Crédit**. Le bouton **Rembourser** de la tuile **Crédit**
rend cet argent à la famille (connexion Internet nécessaire).
:::

## Documents

### Retrouver et produire un document

::: {.fiche}
**Pour :** Secrétariat · Direction **Durée :** immédiate
:::

::: {.objectif}
Retrouver tout document déjà produit pour un élève (bulletin, reçu, carte, certificat) et établir un certificat de scolarité.
:::

![La liste des documents](captures/documents-liste.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | Zone de recherche | Un nom de document ou un élève. |
| 2 | **Tous les types** | Limite la liste à un type : bulletin, reçu, carte scolaire, certificat. |
| 3 | Compteur | Documents affichés sur le total. |
| 4 | Un document | Nom, type, élève concerné et sa classe, date. Les boutons de la ligne : **Voir**, ou pour un certificat **Télécharger** (PDF, Word) et **Imprimer**. |
| 5 | **Générer un document** | Établit un **Certificat de scolarité** pour un élève. |

**Étapes pour établir un certificat**

1. Cliquez sur **Documents**, puis sur **Générer un document** (5).
2. Choisissez l'élève, puis cliquez sur **Générer**.
3. Sur la nouvelle ligne, cliquez sur **Télécharger** ou **Imprimer**.

::: {.resultat}
**Résultat attendu :** le message « Le document a été généré avec succès. » s'affiche et le certificat apparaît dans la liste.
:::

::: {.bonne-pratique}
**Bonnes pratiques :** vérifiez l'identité de l'établissement (Paramètres › Identité) avant le premier certificat : elle est imprimée
en en-tête.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *« Sélectionnez un élève. »* → Choisissez l'élève avant **Générer**.
- *« … n'est inscrit(e) dans aucune classe : son certificat de scolarité ne peut pas être établi. »* → Inscrivez d'abord l'élève
  (Élèves › **Inscrire un élève**).
:::

::: {.conseil}
**Conseil :** les bulletins et les reçus se créent depuis **Notes & bulletins** et **Finances** ; ici, on les retrouve tous au même
endroit.
:::

## Paramètres

### L'identité de l'établissement

::: {.fiche}
**Pour :** Direction **Durée :** 5 minutes, une fois
:::

::: {.objectif}
Renseigner le nom, le logo et les coordonnées de l'école, imprimés sur les bulletins, les cartes scolaires et les certificats.
:::

![Paramètres, Identité](captures/parametres-identite.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | Menu des paramètres | **Établissement** (Identité, Académique, Frais de scolarité) et **Mon espace** (Compte et sécurité, Apparence). |
| 2 | **Choisir un logo** | PNG, JPG ou WEBP, 2 Mo au plus, réduit automatiquement. **Retirer le logo** l'enlève. |
| 3 | Informations générales | Nom de l'établissement (obligatoire), région, ville, téléphone, email. Secteur et pays sont fixés à la création. |

**Étapes**

1. Cliquez sur **Paramètres**, puis **Identité** (1).
2. Choisissez le logo (2) et complétez les informations (3).
3. Plus bas, vérifiez les **Mentions officielles** (intitulé de l'État, ministère de tutelle…), puis enregistrez.

::: {.resultat}
**Résultat attendu :** l'aperçu de l'en-tête dans **Mentions officielles** montre ce qui sera imprimé sur les documents.
:::

::: {.bonne-pratique}
**Bonnes pratiques :** utilisez un logo carré, sur fond clair : il reste lisible sur la carte scolaire.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *Le secteur ou le pays est faux.* → Ils ne se modifient pas ici : contactez GénieSoft.
:::

### Années scolaires et périodes

::: {.fiche}
**Pour :** Direction **Durée :** 5 minutes par an
:::

::: {.objectif}
Créer l'année scolaire et ses périodes de notation (trimestres ou semestres), sur lesquelles reposent les notes et les bulletins.
:::

![Paramètres, Académique](captures/parametres-academique.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | **Académique** | Les réglages pédagogiques de l'école. |
| 2 | Onglets | **Années scolaires**, **Règles**, **Niveaux et filières**, **Types d'évaluation**, **Bulletins**, **Pièces du dossier**, **Statuts des élèves**… |
| 3 | **Vos années** | Les années déjà créées (l'année **En cours** est signalée) et le formulaire **Nouvelle année scolaire**. |

**Étapes**

1. Cliquez sur **Paramètres**, puis **Académique** (1), onglet **Années scolaires** (2).
2. Sous **Nouvelle année scolaire** (3), saisissez la date de début et la date de fin ; le **Libellé** est proposé d'après les dates.
3. Cliquez sur **Créer l'année scolaire**.
4. Choisissez l'année dans **Vos années**, puis, à droite, ajoutez chaque période : nom, date de début, date de fin, et
   **Ajouter la période**.

::: {.resultat}
**Résultat attendu :** l'année apparaît dans **Vos années** et ses périodes à droite, sous **Périodes pédagogiques de …**.
:::

**Les trois états d'une année**

| État | Pastille | Ce qu'on peut faire |
|---|---|---|
| **En préparation** | bleue | Une année neuve. On la prépare : périodes, classes, tarifs. |
| **En cours** | verte | L'année de travail. Une seule année est en cours à la fois. |
| **Clôturée** | orange | Lecture seule. Seuls les paiements restent possibles, pour encaisser le reste dû. |

Le menu **…** d'une année propose, selon son état : **Ouvrir l'année**, **Clôturer l'année** (avec confirmation) ou
**Rouvrir l'année** (motif obligatoire). Ces gestes sont réservés à la direction et demandent une connexion Internet.

**Préparer l'année suivante :** le bouton **Préparer l'année suivante** crée la nouvelle année avec les mêmes classes (vides) et
les mêmes périodes, décalées d'un an.

**Changer d'année affichée :** cliquez sur l'année, en haut de la barre latérale, et choisissez-en une autre. Tout le logiciel
affiche alors cette année ; un bandeau orange rappelle quand elle est clôturée.

::: {.bonne-pratique}
**Bonnes pratiques :** préparez l'année suivante avant la rentrée, puis, le jour de la rentrée, clôturez l'ancienne et ouvrez la
nouvelle.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *Une période est refusée.* → Chaque période doit rester dans les dates de l'année.
- *« Cette année n'est pas encore arrivée sur le serveur. »* → Lancez une synchronisation, puis réessayez **Ouvrir l'année**.
- *« Le serveur ne connaît pas encore cette action ».* → Le serveur n'est pas à jour : contactez GénieSoft.
:::

::: {.conseil}
**Conseil :** les autres onglets, décrits ci-dessous, se règlent une fois pour toutes en début d'utilisation.
:::

### Les règles de l'établissement

::: {.fiche}
**Pour :** Direction (administrateur) **Durée :** 10 minutes, une fois
:::

::: {.objectif}
Fixer les règles qui s'appliquent à toute l'école : moyenne de passage, note de conduite, numérotation des matricules, délai de
justification des absences et blocage du bulletin en cas d'impayé.
:::

![Paramètres, Académique, Règles](captures/parametres-academique-regles.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | **Règles** | L'onglet des règles académiques. |
| 2 | Passage en classe supérieure | La moyenne annuelle minimale (sur 20, par pas de 0,25) proposée au conseil de classe pour le passage. |
| 3 | Conduite | La note de conduite donnée d'office à chaque élève, et son coefficient dans la moyenne générale. Vide : la conduite se note par des évaluations. |
| 4 | Numérotation des matricules | **Saisie manuelle** ou **Numérotation automatique** (préfixe, année, nombre de chiffres, premier numéro). |

**Étapes**

1. Cliquez sur **Paramètres**, **Académique**, puis l'onglet **Règles** (1).
2. Saisissez le seuil de passage (2), puis la note et le coefficient de conduite (3).
3. Plus bas, dans **Règles de fonctionnement**, réglez le **délai de justification d'une absence** et le **blocage du bulletin en cas
   d'impayé**.
4. Enregistrez avec la barre qui apparaît en bas de l'écran.
5. Pour la numérotation automatique (4) : choisissez le préfixe (ex. `UDO-`), l'année, le nombre de chiffres (4 donne 0001),
   puis **Activer la numérotation automatique** et confirmez.

::: {.resultat}
**Résultat attendu :** la pastille **Appliqué** s'affiche sous chaque règle ; le prochain élève inscrit reçoit son matricule tout
seul.
:::

::: {.bonne-pratique}
**Bonnes pratiques :** réglez ces règles avant la première saisie de notes. Un changement ne modifie jamais les données déjà
enregistrées : il vaut pour la suite.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *Les champs sont grisés.* → Seul un administrateur modifie les règles ; les autres comptes les consultent seulement.
- *« Repartir de 1 chaque année » n'est pas proposé.* → Il faut que l'année figure dans le matricule.
:::

### Niveaux et filières

::: {.fiche}
**Pour :** Direction (administrateur) **Durée :** 10 minutes, une fois
:::

::: {.objectif}
Déclarer les niveaux réellement ouverts dans l'école (CP, 6ème, Terminale…) et, pour l'enseignement professionnel, les filières.
Ce sont eux qui permettent de créer les classes et de fixer les tarifs.
:::

![Paramètres, Académique, Niveaux et filières](captures/parametres-academique-niveaux.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | **Niveaux et filières** | L'onglet des niveaux. |
| 2 | Un cycle | Jardin d'enfants, Primaire, Collège, Lycée, avec le nombre de niveaux créés. |
| 3 | Les niveaux du cycle | Chaque niveau, avec l'examen qui le termine (BEPC, CAP…) s'il y en a un. |
| 4 | Lycée | Les niveaux du lycée, y compris les niveaux professionnels (CAP Électricité…). |

**Étapes**

1. Cliquez sur **Paramètres**, **Académique**, puis **Niveaux et filières** (1).
2. Sous le cycle voulu (2), cliquez sur **Ajouter un niveau**, saisissez son nom (ex. `6ème`), puis **Ajouter le niveau**.
3. Enseignement professionnel : plus bas, créez d'abord un **type de filière** (ex. CFPT), puis vos filières (ex. Électricité) avec
   **Ajouter la filière**.

::: {.resultat}
**Résultat attendu :** le niveau apparaît dans son cycle (3) ; il est proposé dans **Nouvelle classe** et dans les **Tarifs**.
:::

::: {.bonne-pratique}
**Bonnes pratiques :** créez seulement les niveaux que l'école utilise vraiment : les listes restent courtes pour tout le monde.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *Un cycle est marqué « Cycle non activé ».* → Activez-le dans **Identité**, rubrique **Décisions définitives**.
- *Un niveau ne peut pas être archivé.* → Une classe l'utilise encore : archivez ou modifiez d'abord la classe.
:::

### Pièces du dossier

::: {.objectif}
Choisir les papiers que l'école demande aux familles. Ils apparaissent dans l'onglet **Documents** de chaque élève.
:::

Le tableau montre chaque pièce, si elle est **Obligatoire** ou **Facultative**, pour combien d'élèves elle est déjà fournie et son
origine. Le **Certificat de nationalité** est fourni par GénieSchool (cadenas) : il ne se modifie pas. Pour vos pièces :
**Modifier** (nom, obligatoire) sur place, ou **Retirer** de la liste ; ce qui a déjà été enregistré pour les élèves est conservé.
En bas, **Ajouter une pièce** : un nom, la case **Obligatoire**, puis **Ajouter la pièce**.

### Types d'évaluation

::: {.fiche}
**Pour :** Direction (administrateur) **Durée :** 2 minutes
:::

::: {.objectif}
Choisir les types proposés lors de la saisie des notes : devoir, composition, interrogation…
:::

![Paramètres, Académique, Types d'évaluation](captures/parametres-academique-evaluations.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | **Types d'évaluation** | L'onglet des types. |
| 2 | Les types existants | Ceux fournis par GénieSchool (non modifiables) et les vôtres (**Renommer**, **Archiver**). |
| 3 | Ajouter un type d'évaluation | Le formulaire pour en créer un nouveau. |
| 4 | **Libellé** et **Code** | Le nom affiché (ex. Travaux pratiques) et son code court (ex. TP), proposé d'après le libellé. |

**Étapes**

1. Cliquez sur **Paramètres**, **Académique**, puis **Types d'évaluation** (1).
2. Sous **Ajouter un type d'évaluation** (3), saisissez le libellé ; vérifiez le code proposé (4).
3. Cliquez sur **Ajouter le type**.

::: {.resultat}
**Résultat attendu :** le nouveau type est proposé dans **Notes & bulletins › Ajouter une évaluation**.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *Le code ne se modifie plus.* → C'est voulu : il est fixé à la création. Archivez le type et créez-en un autre si besoin.
:::

### Modèles de bulletin

::: {.fiche}
**Pour :** Direction (administrateur) **Durée :** 5 minutes
:::

::: {.objectif}
Choisir la présentation des bulletins (calcul de la moyenne, rang, colonnes) pour l'école et, si besoin, pour chaque niveau.
:::

![Paramètres, Académique, Bulletins](captures/parametres-academique-bulletins.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | **Bulletins** | L'onglet des modèles. |
| 2 | Les modèles | Chaque modèle et sa règle : moyenne des notes de classe et de la composition avec rang, ou moyenne des devoirs sans rang… |
| 3 | **· modèle par défaut** | Le modèle utilisé par toute l'école quand un niveau n'en a pas d'autre. |
| 4 | Modèle de chaque niveau | Pour donner un modèle différent à un niveau (ex. classes professionnelles). |

**Étapes**

1. Cliquez sur **Paramètres**, **Académique**, puis **Bulletins** (1).
2. Pour adapter un modèle fourni : **Dupliquer**, puis **Modifier** la copie (en-tête, rangs, colonnes, cases de conduite).
3. Cliquez sur **Utiliser par défaut** sur le modèle de l'école (3).
4. Si un niveau doit être différent, choisissez son modèle dans **Modèle de chaque niveau** (4).

::: {.resultat}
**Résultat attendu :** les prochains bulletins générés prennent le modèle du niveau de la classe.
:::

::: {.bonne-pratique}
**Bonnes pratiques :** générez un bulletin d'essai après chaque changement de modèle et relisez-le avant la publication.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *Le bouton Modifier n'apparaît pas.* → Les modèles fournis par GénieSchool ne se modifient pas : dupliquez-les d'abord.
- *« Définition illisible sur ce poste ».* → Le modèle vient d'une version plus récente du logiciel : mettez ce poste à jour.
:::

### Statuts des élèves et des enseignants

::: {.fiche}
**Pour :** Direction (administrateur) **Durée :** 2 minutes
:::

::: {.objectif}
Définir les situations possibles d'un dossier (Actif, Transféré, Diplômé…), utilisées à l'inscription et lors de l'archivage.
:::

![Paramètres, Académique, Statuts des élèves](captures/parametres-academique-statuts-eleves.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | **Statuts des élèves** | L'onglet des statuts d'élèves. |
| 2 | Un statut | Son nom et s'il compte **dans les effectifs** ou **hors effectifs**. |
| 3 | **Libellé** | Le nom du nouveau statut (ex. Transféré). |
| 4 | Hors effectifs / Dans les effectifs | Un élève hors effectifs n'est plus compté dans les classes ni dans les statistiques. |

![Paramètres, Académique, Statuts des enseignants](captures/parametres-academique-statuts-enseignants.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | **Statuts des enseignants** | L'onglet des statuts d'enseignants. |
| 2 | Les statuts | Actif, Détaché, En congé, Retraité… proposés dans **Nouvel enseignant**. |
| 3 | **Libellé** | Le nom du nouveau statut (ex. Vacataire). |
| 4 | **Ajouter le statut** | Enregistre le statut. |

**Étapes**

1. Cliquez sur **Paramètres**, **Académique**, puis **Statuts des élèves** ou **Statuts des enseignants**.
2. Saisissez le libellé ; pour un élève, choisissez **Hors effectifs** ou **Dans les effectifs**.
3. Relisez, puis cliquez sur **Ajouter le statut**.

::: {.resultat}
**Résultat attendu :** le statut est proposé à l'inscription et dans **Archiver / Réactiver**.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *Faute de frappe dans un statut.* → Un statut ne se renomme ni ne se supprime : relisez-le **avant** de l'ajouter.
:::

### Frais de scolarité : types de frais

::: {.fiche}
**Pour :** Direction, comptabilité (administrateur) **Durée :** 5 minutes, une fois
:::

::: {.objectif}
Lister ce que l'école facture : scolarité, inscription, cantine, transport… C'est la première étape avant les tarifs.
:::

![Paramètres, Frais de scolarité, Types de frais](captures/parametres-frais-types.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | **Types de frais** | L'onglet des types. |
| 2 | Les types existants | Chacun peut être **renommé** ou archivé ; un type archivé reste dans l'historique. |
| 3 | **Nom du type de frais** | De 2 à 60 caractères, différent des autres. |
| 4 | Ajouter un type de frais | Avec **Quand ce frais est-il payé ?** : **Payé à chaque période** (scolarité) ou **Payé une seule fois par an** (inscription). |

**Obligatoire ou facultatif.** Un type neuf est **facultatif** (badge violet) : il se facture à la demande, avec **Ajouter un frais
facultatif**. **Rendre obligatoire** (badge bleu, cadenas) le facture automatiquement à tous les élèves inscrits, d'après le tarif
de leur niveau ; il faut d'abord au moins un tarif. **Rendre facultatif** ne retire rien de ce qui est déjà facturé.

**Classes et dates limites.** Le menu du type ouvre **Classes et dates limites** : décochez une classe pour l'exclure de ce frais,
et fixez la date limite de paiement de chaque période. Passé cette date, l'élève passe **En retard**.

**Étapes**

1. Cliquez sur **Paramètres**, puis **Frais de scolarité**, onglet **Types de frais** (1).
2. Saisissez le nom (3) et choisissez s'il est payé à chaque période ou une fois par an (4).
3. Cliquez sur **Ajouter le type de frais**.

::: {.resultat}
**Résultat attendu :** le type devient une colonne de la grille des **Tarifs**.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *Deux types presque identiques (ex. « uniform » et « Uniforme »).* → Archivez le doublon ; une faute se corrige avec **Renommer**.
- *Un type restauré n'a plus de tarif.* → C'est voulu : saisissez à nouveau ses tarifs.
:::

### Frais de scolarité : rythmes de paiement

::: {.fiche}
**Pour :** Direction, comptabilité (administrateur) **Durée :** 2 minutes, une fois
:::

::: {.objectif}
Définir les échéances de paiement : trimestres, mensualités, année complète…
:::

![Paramètres, Frais de scolarité, Rythmes de paiement](captures/parametres-frais-rythmes.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | **Rythmes de paiement** | L'onglet des rythmes. |
| 2 | Les rythmes existants | 1er trimestre, 2e trimestre… Année complète. |
| 3 | **Nom de la période** | De 2 à 40 caractères (ex. Trimestre 1). |
| 4 | **Ajouter la période** | Enregistre le rythme. |

**Étapes**

1. Ouvrez **Frais de scolarité**, onglet **Rythmes de paiement** (1).
2. Saisissez le nom (3), puis **Ajouter la période** (4).

::: {.resultat}
**Résultat attendu :** le rythme apparaît dans le choix **Période** des **Tarifs**.
:::

::: {.conseil}
**Conseil :** la date limite de paiement se fixe dans **Types de frais**, menu du type, **Classes et dates limites**.
:::

### Frais de scolarité : tarifs par niveau

::: {.fiche}
**Pour :** Direction, comptabilité (administrateur) **Durée :** 15 minutes par an
:::

::: {.objectif}
Fixer le montant de chaque type de frais, niveau par niveau et période par période. C'est ce montant qui est facturé
automatiquement aux élèves du niveau.
:::

![Paramètres, Frais de scolarité, Tarifs](captures/parametres-frais-tarifs.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | Onglets des frais | **Tarifs**, **Types de frais**, **Rythmes de paiement**. |
| 2 | **Période** | Le rythme dont on saisit les tarifs. |
| 3 | **Type d'enseignement** | N'apparaît que si l'école a deux types ; une école est normalement soit générale, soit professionnelle. |
| 4 | Alerte | Le nombre de cases encore sans tarif pour cette période. |
| 5 | Un niveau | Une ligne par niveau, avec le nombre de tarifs manquants. |
| 6 | **Appliquer à tous** | Donne le même montant à tous les niveaux pour ce type de frais. |
| 7 | **Copier…** | Recopie les tarifs d'un autre niveau sur cette ligne. |

**Étapes**

1. Cliquez sur **Paramètres**, **Frais de scolarité**, onglet **Tarifs** (1).
2. Choisissez la période (2) et le type d'enseignement (3).
3. Cliquez sur une case **+** et saisissez le montant ; ou utilisez **Appliquer à tous** (6) pour toute une colonne. Une petite
   croix retire un montant.
4. Pour un niveau qui reprend les montants d'un autre : **Copier…** (7).
5. Passez à la période suivante et recommencez.

::: {.resultat}
**Résultat attendu :** l'alerte (4) disparaît quand toutes les cases ont un tarif ; les frais obligatoires sont facturés
automatiquement aux élèves de chaque niveau.
:::

::: {.bonne-pratique}
**Bonnes pratiques :** utilisez **Appliquer à tous** puis corrigez seulement les niveaux qui diffèrent : c'est plus rapide et
plus sûr.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *La grille est vide.* → Créez d'abord les niveaux (**Académique › Niveaux et filières**), les types de frais et les rythmes.
- *Un encadré parle de tarifs « hors matrice ».* → Ils n'ont pas de niveau : cliquez sur **Convertir** ou **Retirer**.
- *Le montant d'un élève est différent.* → Accordez-lui une réduction depuis sa fiche (onglet **Finances**).
- *J'ai changé un montant.* → Il vaut pour les nouveaux frais ; GénieSchool propose ensuite de mettre à jour les frais encore non
  payés.
:::

### Compte et sécurité

::: {.fiche}
**Pour :** Tous les utilisateurs (journal : administrateurs) **Durée :** 3 minutes
:::

::: {.objectif}
Voir son compte, changer son mot de passe, préparer des codes de secours, surveiller les postes de l'école et consulter le journal
de qui a fait quoi.
:::

![Paramètres, Compte et sécurité](captures/parametres-securite.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | **Compte et sécurité** | Votre espace personnel. |
| 2 | Mon compte | Identifiant, rôle, établissement et date de la dernière connexion. |
| 3 | Documents légaux | **Conditions d'utilisation** et **Politique de confidentialité**. |
| 4 | **Se déconnecter** | Ferme votre session sur ce poste. |
| 5 | **Mot de passe** | Changer votre mot de passe (valable sur tous les postes de l'école). |

**Changer son mot de passe**

1. Cliquez sur **Paramètres**, puis **Compte et sécurité** (1).
2. Dans **Mot de passe** (5), saisissez le mot de passe actuel, puis le nouveau deux fois.
3. Respectez les règles affichées : **12 caractères au moins**, différent de l'actuel, sans votre identifiant, sans répétition ni
   suite évidente.
4. Cliquez sur **Mettre à jour le mot de passe**.

**Préparer ses codes de secours**

Plus bas, la carte **Codes de secours** (elle demande une connexion Internet) :

1. Cliquez sur **Générer de nouveaux codes**.
2. Imprimez ou recopiez les codes et rangez-les en lieu sûr.
3. En cas d'oubli du mot de passe, l'écran de connexion permet d'en choisir un nouveau avec un de ces codes, sans l'aide de
   personne. Chaque code ne sert qu'une fois.

![Compte et sécurité, Postes de l'établissement](captures/parametres-securite-suite.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | Postes de l'établissement | Tous les ordinateurs et tablettes de l'école connus de ce poste. |
| 2 | Dernière synchronisation | Quand chaque poste a envoyé ses données pour la dernière fois. |
| 3 | Alerte | Un poste sans synchronisation depuis plus d'une semaine : ses saisies n'ont pas rejoint les autres postes. |

![Compte et sécurité, Journal d'audit](captures/parametres-securite-journal.png)

| N° | Élément | À quoi il sert |
|:-:|---|---|
| 1 | Journal d'audit | Qui a fait quoi et quand : connexions, paramètres, comptes, mots de passe. |
| 2 | Une entrée sensible | Exemple : un **échec de connexion**. Plusieurs échecs de suite méritent une vérification. |
| 3 | **Voir tout le journal** | Ouvre le journal complet. |

::: {.resultat}
**Résultat attendu :** après la mise à jour, un message confirme le changement ; le nouveau mot de passe sert dès la prochaine
connexion, sur tous les postes.
:::

::: {.bonne-pratique}
**Bonnes pratiques**

- Générez vos codes de secours dès le premier jour.
- Regardez les **Postes** chaque semaine : un poste en alerte doit être synchronisé.
- Ne partagez jamais votre compte : le journal enregistre chaque action sous votre nom.
:::

::: {.erreur}
**Erreurs fréquentes et solutions**

- *« Chargement impossible » sur les codes de secours.* → Le poste n'est pas connecté : vérifiez Internet, puis **Réessayer**.
- *Mot de passe oublié et pas de code de secours.* → Demandez à l'administrateur de l'école de le réinitialiser.
- *Le journal d'audit n'apparaît pas.* → Il est réservé aux administrateurs. Personne, même eux, ne peut le modifier ni l'effacer.
:::

::: {.conseil}
**L'administrateur principal :** le compte qui a créé l'école porte le badge **Administrateur principal**. Personne d'autre ne peut
changer son rôle, le désactiver ni réinitialiser son mot de passe. Pour céder sa place (départ, changement de direction), il ouvre sa
propre fiche dans **Utilisateurs**, menu **…**, puis **Transmettre le rôle d'administrateur principal**. Il choisit un autre
administrateur et confirme avec son mot de passe. Il reste administrateur.
:::
