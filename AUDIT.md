# Audit de sécurité — GenieSoft

**Date :** 2026-10-30
**Étapes faites :** 1 à 4 sur 4 (balayage, synchronisation, authentification, poste et bases)
**Branche :** `integration/fusion-2026-09-22`

> Ce fichier rassemble tout ce que l'audit trouve. Chaque constat porte sa gravité, sa preuve et la correction proposée.
> Les étapes 2 à 4 (revue du code par zone) le complèteront.

---

## Ce que couvre l'étape 1, et ce qu'elle ne couvre pas

| Contrôle | Outil | Couvre |
|---|---|---|
| Configuration de l'agent Claude Code | AgentShield (`/ecc:security-scan`) | `.claude/settings.json`, hooks, serveurs MCP, skills |
| Paquets NuGet vulnérables | `dotnet list package --vulnerable --include-transitive` | Tous les projets, dépendances indirectes comprises |
| Secrets écrits en clair | Recherche dans les fichiers suivis par Git **et dans tout l'historique** | `appsettings*`, code, configuration |
| Démarrage et clés côté serveur | Lecture de `Program.cs` et des contrôleurs protégés par clé | Validation des clés au démarrage |

**Limite importante :** AgentShield n'analyse **que la configuration de l'agent IA**, pas le code de l'application.
Un balayage automatique ne trouve pas les failles de logique : droits contournés, données d'un établissement visibles par un autre, etc.
Elles demandent une **revue du code par zone** (étapes 2 à 4, plus bas).

---

## Résumé

| Gravité | Étape 1 | Étape 2 | Étape 3 | Étape 4 | Total |
|---|---|---|---|---|---|
| Critique | 0 | 0 | 0 | 0 | 0 |
| Haute | 1 | 3 | 2 | 2 | 8 |
| Moyenne | 3 | 6 | 8 | 9 | 26 |
| Faible (dont hypothèses) | 2 | 4 | 6 | 7 | 19 |

**Note AgentShield :** A (94/100) — Secrets 100, Permissions 70, Hooks 100, MCP 100, Agents 100.

**Aucun paquet NuGet vulnérable** connu sur les 18 projets vérifiables (3 projets mobiles et web non vérifiables ici, voir S2).
AgentShield, relancé une seconde fois, donne le même résultat : A (94/100), 4 constats.
**Aucun secret de production** trouvé, ni dans les fichiers actuels ni dans l'historique Git.

---

## Constats

### A1 — Aucune liste d'interdictions pour l'agent IA · HAUTE
- **Fichier :** `.claude/settings.json`
- **Source :** AgentShield (fait du scanner)
- **Constat :** le fichier autorise des commandes, mais n'en interdit aucune explicitement.
- **Risque :** un agent IA qui lit un contenu piégé (fichier téléchargé, page web, commentaire) pourrait être poussé à lancer une commande dangereuse que rien n'interdit. Exemples : effacer des fichiers, pousser de force sur Git, lire les clés.
- **Correction :** ajouter une section `deny`, par exemple `rm -rf`, `git push --force`, `git reset --hard`, lecture des fichiers `.env` et `appsettings.Production.json`.
- **Correction automatique :** non, à valider.

### A2 — Règle d'autorisation trop large : `Bash(dotnet build *)` · MOYENNE
- **Fichier :** `.claude/settings.json`
- **Source :** AgentShield
- **Constat :** les deux règles `Bash(dotnet build *)` et `Bash(~/.dotnet/dotnet build *)` se recouvrent. L'une rend l'autre inutile.
- **Risque :** faible en pratique. Le `*` autorise n'importe quels arguments à `dotnet build`.
- **Correction :** garder une seule des deux règles.

### A3 — Doublon inverse de la même règle · MOYENNE
- **Fichier :** `.claude/settings.json`
- **Source :** AgentShield
- **Constat et correction :** les mêmes que pour A2, constatés dans l'autre sens.

### A4 — Aucun hook de sécurité avant l'exécution d'un outil · MOYENNE
- **Fichier :** `.claude/settings.json` (projet)
- **Source :** AgentShield
- **Constat :** aucun hook `PreToolUse` n'est défini **dans le projet**.
- **À nuancer :** le plugin ECC installé côté utilisateur en ajoute déjà (par exemple GateGuard, qui a demandé de justifier les commandes pendant cette session). Le risque réel est donc plus faible que ne l'indique le scanner.
- **Correction :** facultative. On peut déclarer dans le projet un hook qui bloque les commandes destructrices, pour qu'il s'applique à tout collaborateur, même sans ECC.

### S1 — Clés et mot de passe de développement commités · FAIBLE
- **Fichiers :**
  - `src/GenieSoft.Api/appsettings.Development.json` ;
  - `dashboard-controle/DashboardControle.Web/appsettings.Development.json` ;
  - présents aussi dans l'historique Git.
- **Constat :** ces deux fichiers contiennent :
  - les clés JWT, d'amorçage et des deux tableaux de bord, de la forme « …-developpement-uniquement » ;
  - le mot de passe de la base PostgreSQL locale (`localhost:5433`), écrit en clair pour deux comptes : `geniesoft` et `dashboard_lecture` (lecture seule) ;
  - des valeurs explicitement réservées au développement.
- **Fichiers de production :** `appsettings.Production.json` laisse toutes les clés **vides**, ce qui est correct (elles viennent des variables d'environnement).
- **Risque :** faible. Il devient réel si quelqu'un réutilise ces valeurs en production, ou si l'environnement est mal réglé (`ASPNETCORE_ENVIRONMENT=Development` sur un serveur).
- **Correction proposée :** au démarrage, refuser toute clé contenant « developpement-uniquement » quand l'environnement n'est pas `Development`.

### S2 — Trois projets mobiles et web non vérifiés · FAIBLE (limite de l'audit)
- **Projets :** `GenieSoft.Client.Browser`, `GenieSoft.Client.iOS` et `GenieSoft.Client.Android`.
- **Constat :** leurs paquets n'ont pas pu être vérifiés : les charges de travail `wasm-tools` et `android` ne sont pas installées sur ce poste.
- **Correction :** lancer `dotnet workload restore`, puis refaire la vérification, ou la confier à l'intégration continue.

---

## Points forts constatés (information)

- **I1 — Clés des accès protégés : refus par défaut.** Amorçage, tableaux de bord et récupération assistée refusent l'accès si leur clé est vide. La comparaison se fait en temps constant (`CryptographicOperations.FixedTimeEquals`), ce qui empêche de deviner la clé caractère par caractère.
- **I2 — Clé du jeton de connexion contrôlée au démarrage.** Le serveur refuse de démarrer si `Jwt:CleSecrete` est absente ou fait moins de 32 caractères.
- **I3 — Jeton révocable.** Chaque jeton est revérifié (`ValidationTamponSecurite`) : un changement de mot de passe ou une désactivation invalide les sessions ouvertes.
- **I4 — Aucun paquet NuGet vulnérable** connu, dépendances indirectes comprises.
- **I5 — Aucun secret de production** dans le dépôt ni dans son historique.

---

## Projets vérifiés pour les paquets

| Projet | Résultat |
|---|---|
| GenieSoft.Api | ✅ aucun paquet vulnérable |
| GenieSoft.Application | ✅ |
| GenieSoft.Domain | ✅ |
| GenieSoft.Infrastructure | ✅ |
| GenieSoft.Persistence.Commun | ✅ |
| GenieSoft.Contracts | ✅ |
| GenieSoft.Client | ✅ |
| GenieSoft.Client.Data | ✅ |
| GenieSoft.Client.Desktop | ✅ |
| GenieSoft.Client.Tests | ✅ |
| GenieSoft.Client.Data.Tests | ✅ |
| GenieSoft.Client.Browser / iOS / Android | ⚠️ non vérifiables ici (S2) |
| Tests serveur (Domain, Application, Infrastructure, Persistence.Commun, Api) | ✅ |
| DashboardControle.Web et DashboardControle.Web.Tests (tableau de bord) | ✅ |

---

## Suite de l'audit : revue du code par zone

L'étape 1 ne voit pas les failles de logique. Ordre recommandé, du plus risqué au moins risqué :

| Étape | Zone | Outil | Ce qu'on cherche |
|---|---|---|---|
| 2 | Synchronisation (push et pull) | agent `ecc:security-reviewer` | Contournement des droits, fuite entre établissements, données forgées |
| 3 | Authentification et comptes | agent `ecc:security-reviewer` | Mots de passe, jeton, verrouillage, mot de passe oublié, limitation de débit |
| 4 | Poste local et base de données | agents `ecc:security-reviewer`, `ecc:database-reviewer` et `ecc:silent-failure-hunter` | SQLite chiffrée, gardes de droits, requêtes, erreurs avalées en silence |

Chaque constat de ces étapes sera ajouté ici, avec sa preuve (fichier et ligne), sa gravité et sa correction.

---

## Étape 2 — Synchronisation (push et pull)

**Méthode :**
- revue du code par l'agent `ecc:security-reviewer`, en lecture seule ;
- contre-vérification dans le code des constats 1 à 4 (marqués « vérifié ») ;
- les autres sont « vérifiés par l'agent » : preuves citées, non revues ligne à ligne.

**Fichiers :**
- `PousserChangementsHandler.cs` (P)
- `DroitsPoussee.cs` (D)
- `TirerChangementsHandler.cs` (T)
- `FusionChampsHelper.cs` (F)
- `MoteurSynchronisation.cs`
- `ChangementSortant.cs`

**Couverture des droits :**
- les 73 tables synchronisées ont toutes une décision explicite : aucune n'est ouverte par oubli ;
- `role`, `permission`, `rolepermission`, `utilisateur`, `utilisateurrole` et `appareil` sont fermées au push.

**Le vrai point faible :**
- la fusion générique écrit les champs par réflexion et contourne les règles du domaine (validation, verrous, bornes) ;
- chaque droit de table est un « OU » : la permission la plus faible ouvre toutes les transitions de la table.

### Synthèse

| # | Gravité | Constat | Statut |
|---|---|---|---|
| Y1 | **Haute** | Création sur un identifiant déjà existant d'une autre école : la ligne de l'autre école descend ensuite au pull | Vérifié (il faut connaître l'identifiant) |
| Y2 | **Haute** | Verrou des évaluations contourné : un enseignant peut valider lui-même son évaluation, modifier les notes d'une évaluation validée, neutraliser une note | Vérifié |
| Y3 | **Haute** | Horodatages du poste non bornés : une date future gèle un champ pour toujours, sans erreur | Vérifié |
| Y4 | Moyenne | Pull : signature et cachet officiels, photos d'élèves et clé de contrôle des cartes descendent sur tous les postes, quel que soit le rôle | Vérifié |
| Y5 | Moyenne | Pull : notes, présences et bulletins de **toutes** les classes descendent chez un enseignant (seul l'écran les cache) | Vérifié par l'agent |
| Y6 | Moyenne | Pull : `MotDePasseHash` et `TamponSecurite` envoyés (sa ligne ; toutes les lignes pour un administrateur) | Vérifié par l'agent (choix à arbitrer) |
| Y7 | Moyenne | Règles du domaine non rejouées : paiement ou reçu à montant ≤ 0, synthèse financière forgée, bornes de l'établissement contournées | Vérifié par l'agent |
| Y8 | Moyenne | Journal d'audit falsifiable : création ouverte à tous, auteur lu dans la charge utile ; appréciations et historiques hors périmètre enseignant | Vérifié par l'agent |
| Y9 | Moyenne | Déni de service : aucune limite de débit, de taille de lot ni de volume sur `api/sync` | Vérifié par l'agent |
| Y10 | Faible | Champs de base forgeables (`EstSupprime`, `SupprimeParId`, dates) : archiver avec le seul droit « modifier » | Vérifié par l'agent |
| Y11 | Faible à moyenne | File d'attente du poste non liée à son auteur : un compte peut faire pousser ses changements avec les droits du suivant | Hypothèse |
| Y12 | Faible | Curseur du pull : une ligne peut être sautée si deux enregistrements se terminent dans le désordre | Hypothèse |
| Y13 | Faible | Divers : idempotence sans empreinte, pull ouvert si `Permissions` est nul, messages d'erreur internes renvoyés, quarantaine qui compte les erreurs passagères comme définitives | Vérifié par l'agent |

### Y1 — Création sur l'identifiant d'une autre école · HAUTE
- **Preuve dans le code :**
  - P:314 cherche l'entité par identifiant seul ;
  - si elle existe déjà, P:335 répond « Appliqué » sans vérifier son établissement ;
  - un `ChangementServeur` est quand même enregistré au nom de l'école de l'attaquant ;
  - au pull, T:97 recharge l'entité par identifiant et l'envoie (T:103-107) sans contrôler qu'elle appartient à l'école qui la demande.
- **Attaque :** un compte de l'école A ayant un droit de création pousse une « création » vide avec l'identifiant d'un élève de l'école B. Au pull suivant, il reçoit la fiche complète de l'élève de B.
- **Limite :** les identifiants sont des GUID aléatoires, donc difficiles à deviner. Mais le secret d'un identifiant n'est pas une protection suffisante entre écoles.
- **Un test existant valide ce comportement :** `PousserChangementsHandlerTests.cs` lignes 1387-1401.
- **Correction :**
  - au push, si l'entité existe et appartient à une autre école, refuser avec le même message que « introuvable » ;
  - ne pas enregistrer de `ChangementServeur` pour une création qui n'a rien créé ;
  - au pull, en défense supplémentaire, ignorer toute entité d'une autre école.

### Y2 — Verrou des évaluations contourné au push · HAUTE
- **Preuve dans le code :**
  - D:160 ouvre `note` à `note.modifier`, `note.creer` ou `evaluation.valider`, et D:162 ouvre `evaluation` à `evaluation.modifier`, `evaluation.soumettre` ou `evaluation.valider` ;
  - l'enseignant détient `evaluation.modifier`, `evaluation.soumettre`, `note.creer` et `note.modifier` ;
  - P ne contrôle jamais l'état de l'évaluation : aucune mention de `StatutEvaluation` ;
  - les voies classiques de l'API, elles, refusent la modification d'une note d'une évaluation validée.
- **Attaque :** sur son propre cours, un enseignant peut :
  - pousser `Statut = Validee` et valider lui-même son évaluation ;
  - rouvrir une évaluation validée ;
  - modifier les notes après validation ;
  - neutraliser une note ;
  - mettre une note supérieure au barème.
- **Correction :**
  - après la fusion, refuser toute note d'une évaluation validée ou annulée, sauf la neutralisation, qui exige `evaluation.valider` ;
  - pour une évaluation, exiger la permission qui correspond au changement de statut (soumise : `evaluation.soumettre`, validée : `evaluation.valider`) ;
  - refuser tout statut inconnu ;
  - appliquer `ReglesNote.Valider` à la note poussée.

### Y3 — Horodatages non bornés · HAUTE
- **Preuve dans le code :** F:44 applique un champ si son horodatage est plus récent que l'actuel. P ne compare jamais ces horodatages à l'heure du serveur.
- **Effet :**
  - un horodatage en 9999 rend le champ impossible à modifier ensuite, depuis n'importe quel poste, et sans aucune erreur : le statut renvoyé reste « Fusionne » ;
  - c'est vrai aussi pour `EstSupprime`, si bien qu'une ligne archivée ne peut plus être restaurée ;
  - **même sans malveillance**, un poste dont l'horloge est en avance (pile de la carte mère usée) gèle tout ce qu'il modifie.
- **Correction :**
  - au push, ramener tout horodatage futur à l'heure du serveur (tolérance de quelques minutes) ;
  - côté poste, appliquer le même plafond au pull.

### Y4 — Visuels, photos et clé des cartes descendent sur tous les postes · MOYENNE
- **Preuve dans le code :** `visuelofficiel` et `photoeleve` sont absents de `PermissionsLectureParTable` (T:25-59). Le champ `Etablissement.CleVerificationCarte` descend avec la table `etablissement`.
- **Risque :** un comptable ou un enseignant récupère sur son poste l'image de la signature et du cachet, ainsi que la clé qui contrôle les cartes. Il a alors de quoi fabriquer de faux documents ou de fausses cartes valides.
- **Correction :**
  - `visuelofficiel` : réserver aux droits de signature ou d'émission de carte ;
  - `photoeleve` : exiger `eleve.consulter` ;
  - `CleVerificationCarte` : ne l'envoyer qu'aux comptes qui émettent des cartes, ce qui demande un filtrage par champ.

### Y5 à Y13 — corrections proposées (résumé)
- **Y5** : appliquer au pull le même périmètre qu'au push pour un enseignant. Il faudra réinitialiser les postes enseignants.
- **Y6** :
  - ne jamais envoyer `TamponSecurite` ni les compteurs de verrouillage ;
  - retirer le hash du mot de passe des lignes des autres comptes ;
  - envisager un vérificateur dérivé pour la connexion hors ligne.
- **Y7** :
  - rejouer les règles du domaine après la fusion ;
  - en priorité : `Montant > 0` pour les paiements et les reçus, synthèse financière recalculée par le serveur, bornes de l'établissement, valeurs d'énumération valides.
- **Y8** :
  - pour `journalaudit`, imposer `UtilisateurId` égal au compte connecté ;
  - vérifier que l'auteur déclaré d'un paiement appartient à l'école ;
  - étendre le périmètre enseignant aux appréciations, à l'historique des présences et au journal des notes ;
  - borner la taille des textes.
- **Y9** :
  - plafonner le nombre de changements par requête (200 à 500) et la taille d'une requête ;
  - limiter le débit par compte et par école ;
  - au pull, dédoublonner les lignes ;
  - côté poste, envoyer par lots.
- **Y10** :
  - ne jamais accepter `Id`, `DateCreation`, `DateModification`, `SupprimeLe` ni `SupprimeParId` d'un poste ;
  - exiger le droit « archiver » pour changer `EstSupprime`.
- **Y11** : enregistrer l'auteur de chaque changement en attente, et ne pousser que ceux du compte connecté.
- **Y12** : relire une marge avant le curseur, ou dédoublonner côté poste.
- **Y13** :
  - refuser un `IdChangementClient` vide ;
  - fermer le pull quand `Permissions` est nul ;
  - remplacer les messages d'erreur internes par un message générique ;
  - ne pas mettre en quarantaine sur une erreur passagère.

### Protections solides constatées (étape 2)
- Tables sensibles fermées au push, et refus par défaut d'une table sans décision, avec un test qui le vérifie.
- **Établissement :**
  - une modification visant une autre école est bloquée, avec le même message que « introuvable » ;
  - l'établissement est forcé à la création et retiré à la modification.
- **Champs gardés par le serveur :** licence, suspension, clé des cartes, verrou des matricules, lien entre compte et fiche enseignant.
- **Périmètre enseignant** revérifié avant et après la fusion, à partir des affectations du serveur.
- **Interdits ou revalidés :**
  - paiements et reçus non modifiables depuis un poste ;
  - acceptation des conditions limitée à sa propre ligne ;
  - justification d'absence soumise à son droit ;
  - carte, visuel, photo et matricule revalidés.
- **Idempotence** limitée à l'école ; la permission est contrôlée avant elle.
- **Poste :** HTTPS obligatoire ; base locale chiffrée (SQLCipher), clé scellée par le compte Windows.

---

## Étape 3 — Authentification et sessions

Revue du code en lecture seule (agent de sécurité). **Z1 et Z2 revérifiés à la main dans le code** ; les autres constats sont ceux de l'agent, avec preuves citées, non relus ligne à ligne.

### Points forts
- API fermée par défaut (politique de repli « connecté », 10 portes anonymes figées par `ProtectionParDefautTests`).
- École (`etablissement_id`) lue uniquement dans le jeton signé.
- Hachage Identity v3, même réponse 401 pour compte inconnu / verrouillé / mauvais mot de passe, faux hachage pour compte inconnu.
- JWT validé (signature, émetteur, audience, durée), clé ≥ 32 caractères exigée au démarrage.
- Tampon de sécurité revérifié à chaque requête (mot de passe changé, compte désactivé, rôle changé → jeton invalidé).
- Codes de secours 60 bits, usage unique, comparaison en temps constant.
- Dashboard : TOTP, cookies HttpOnly/Secure/SameSite=Strict, HSTS.
- Client : base SQLCipher scellée par DPAPI (Windows), aucune session ne stocke mot de passe ni jeton, HTTPS imposé.
- Secrets de production vides dans le dépôt.

### Constats

| # | Gravité | Constat | Statut |
|---|---|---|---|
| Z1 | Haute | Dashboard : anti-force-brute inefficace (cookie « étape 2 » rejouable après 5 codes faux, aucun verrou sur le compte opérateur, `ForwardLimit` = 1 alors que Render a 3 relais) | Vérifié (`Pages/Verification.cshtml.cs:52-64`, `Program.cs:102-108`) |
| Z2 | Haute | Verrouillage des comptes école contourné par requêtes parallèles : `Version` jeton de concurrence → seule la 1re tentative ratée est comptée | Vérifié par lecture (`Utilisateur.cs:81-92`, `UtilisateurConfiguration.cs:25`), non exécuté |
| Z3 | Moyenne | Compteur d'échecs jamais remis à zéro à l'expiration du verrou : 1 requête / 15 min bloque un admin indéfiniment (codes de secours compris) | Vérifié |
| Z4 | Moyenne | Amorçage : mot de passe admin saisi par l'opérateur GénieSoft, jamais à changer | Vérifié |
| Z5 | Moyenne | Aucune trace d'audit des connexions, verrouillages, changements de rôle, désactivations | Vérifié |
| Z6 | Moyenne | Une seule clé statique `DashboardEtablissements` : suspension, pays **et** réinitialisation de n'importe quel admin d'école ; nom d'opérateur libre | Vérifié |
| Z7 | Moyenne | Suspension d'une école sans effet sur les jetons déjà émis (jusqu'à 8 h 05) | Vérifié |
| Z8 | Moyenne | Pas de déconnexion serveur ni de refresh, jeton 8 h non lié à l'appareil, licence appliquée seulement par le client | Vérifié |
| Z9 | Moyenne | « Rester connecté » coché par défaut, 30 jours, sans verrouillage d'inactivité (poste partagé) | Vérifié |
| Z10 | Moyenne | Hors ligne : accès jusqu'à 14 jours après révocation ; hachés de tous les comptes sur les postes (= Y6) | Vérifié (arbitrage) |
| Z11 | Faible | Serveur : règle de mot de passe = longueur 12 seulement, pas de maximum, `DoitChangerMotDePasse` non appliqué côté serveur | Vérifié |
| Z12 | Faible | PBKDF2 100 000 itérations, pas de ré-hachage | Vérifié |
| Z13 | Faible | `ClockSkew` 5 min, algorithmes non épinglés, `appsettings.Development.json` dans l'image Docker (≈ S1) | Vérifié |
| Z14 | Faible | Compte verrouillé répond sans calcul de haché → énumération par le temps | Hypothèse |
| Z15 | Faible | Hors Windows, trousseau de clés de la base en clair | Vérifié |
| Z16 | Faible | Conteneurs en root, pas de HSTS sur l'API, codes de secours sans poivre | Vérifié |

### Corrections recommandées (résumé)
- **Z1** : dashboard derrière Cloudflare Access ou liste d'IP ; compteur d'échecs global + verrou ; liste serveur des étapes 2 brûlées ; `ForwardLimit = 3` ; mot de passe opérateur ≥ 16.
- **Z2** : incrément atomique (`ExecuteUpdateAsync`) ou `catch (DbUpdateConcurrencyException)` qui compte l'échec ; limite par compte ; IPv6 par /64 ; test de 20 connexions parallèles. Même correction dans changement de mot de passe, codes de secours, réinitialisation.
- **Z3** : remise à zéro à l'expiration, délai progressif, compteur séparé pour les codes de secours.
- **Z4** : mot de passe généré par l'API avec `doitChangerMotDePasse: true`.
- **Z5** : lignes d'audit pour connexion / échec / verrou / rôle / statut, journaux structurés.
- **Z6** : une clé par capacité, validation d'entropie au démarrage, notification à l'école lors d'une récupération assistée.
- **Z7** : vérifier la suspension dans `OnTokenValidated` (cache 30-60 s) ou renouveler les tampons de l'école.
- **Z8** : `POST /api/auth/logout`, jeton court + refresh haché lié à l'appareil, revendication `appareil_id` vérifiée contre la licence.
- **Z9** : décoché par défaut, 8-12 h, verrouillage d'inactivité.
- **Z10** : tolérance 3-7 jours, ne descendre que le haché du compte connecté.
- **Z11-Z16** : `ReglesMotDePasse.Valider` côté serveur, max 128, jeton restreint si changement imposé ; 210 000 itérations + ré-hachage ; `ClockSkew` 30 s, `HS256` ; haché factice si verrouillé ; Keychain/libsecret ; `USER` non root, HSTS API.

---

## Étape 4 — Poste local et bases de données

Revue du code en lecture seule (agent de sécurité), sous Linux : tout ce qui touche à Windows (DPAPI, ACL, `%TEMP%`) est déduit. **W1, W3 et W10 revérifiés à la main** ; les autres constats sont ceux de l'agent, avec preuves citées.

### Points forts
- Base locale : clé aléatoire 256 bits, scellée par DPAPI, migration en clair → chiffré atomique.
- Données dans `%LOCALAPPDATA%`, programme dans `Program Files`, manifeste `asInvoker`.
- Aucun SQL brut côté serveur ; côté client, SQL brut sur constantes seulement ; dashboard paramétré.
- Pas de `TypeNameHandling`, `BinaryFormatter` ni analyse XML (pas de XXE).
- Photos et visuels officiels bornés (5 Mo, 60 Mpx lus dans l'en-tête), réencodés (EXIF/GPS retirés), stockés dans la base chiffrée.
- Pas d'auto-update, donc pas de canal de mise à jour attaquable ; HTTPS imposé.
- `dashboard_lecture` en `NOLOGIN`, vues agrégées pour élèves et administrateurs.

### Constats

| # | Gravité | Constat | Statut |
|---|---|---|---|
| W1 | Haute | Dump Postgres `.backups/geniesoft_dev_avant_fusion_statuts_20261004_160211.dump` (≈ 1,2 Mo, `utilisateur` avec hachés, ≈ 2000 élèves) commité (`3a3a703`) et poussé sur `origin/main` et `origin/integration/fusion-2026-09-22` ; `.backups/` absent de `.gitignore` | Vérifié ; nature des données (démo ?) et visibilité du dépôt à confirmer. Nuance I5 |
| W2 | Haute | La base locale n'est pas une frontière de confiance : le compte Windows peut l'ouvrir, modifier hachés / rôles locaux, se connecter hors ligne en admin ; JWT mis en cache en base | Vérifié par lecture, non exécuté |
| W3 | Moyenne | Clé de base perdue (mot de passe Windows réinitialisé, profil recréé) : poste inutilisable, saisies non poussées perdues ; une nouvelle clé est générée sans vérifier qu'une base existe (`ChiffrementBaseLocale.cs:85-91`) | Vérifié |
| W4 | Moyenne | Codes de secours et bulletins en PDF clair dans `%TEMP%`, purgés seulement au prochain usage | Vérifié |
| W5 | Moyenne | Injection de formules dans les exports CSV (`ChamperCsv` × 7, aucun traitement de `= + - @`) | Vérifié |
| W6 | Moyenne | Moteur natif SQLCipher 4.5.2 / SQLite 3.39.2 (2022) | Vérifié (version) |
| W7 | Moyenne | Signature de l'installateur facultative, pas de version minimale exigée, runtime mis à jour seulement par réinstallation | Vérifié |
| W8 | Moyenne | Dossier d'installation au choix : s'il est inscriptible, exe / DLL / `client.settings.json` détournables | Hypothèse |
| W9 | Moyenne | `dashboard_lecture` a `SELECT` sur toute la table `etablissement`, `cle_verification_carte` comprise | Vérifié |
| W10 | Moyenne (dév.) | `docker-compose.yml` publie Postgres sur toutes les interfaces (`5433:5432`), superutilisateur, mot de passe commité | Vérifié |
| W11 | Moyenne | Pas de RLS, rôle applicatif unique, aucune procédure de sauvegarde versionnée, `SSL Mode` non fixé | Partiellement vérifié |
| W12 | Faible | Migrations locales : pas de copie avant `Migrate()`, ponts marqués appliqués sans condition | Vérifié |
| W13 | Faible | Logo décodé sans borne de taille ; plafond 60 Mpx ≈ 700 Mo de pic | Vérifié |
| W14 | Faible | `CheminSur` (photos) ne refuse pas `:` (formes Windows `C:x`, flux NTFS) | Hypothèse |
| W15 | Faible | Journal des plantages : `exception.ToString()` en clair 30 jours | Vérifié |
| W16 | Faible | `GardeDroits.Autorise` autorise tout sans session ouverte | Vérifié |
| W17 | Faible | Ancien SQLite en clair supprimé sans écrasement ; exports sans avertissement | Vérifié |
| W18 | Faible | Mot de passe du certificat en ligne de commande, `a-changer-immediatement-en-production` non refusé au démarrage | Vérifié |

### Corrections recommandées (résumé)
- **W1** : décider si les données sont réelles (si oui, réinitialiser les mots de passe) ; `git rm` + purge de l'historique (`git filter-repo`) avec force-push coordonné ; ajouter `.backups/`, `*.dump` à `.gitignore` et `.dockerignore`.
- **W2** : jeton signé asymétriquement vérifiable hors ligne, ne plus descendre les hachés (Y6), lier chaque changement en attente à son auteur (Y11), serveur seul juge (Y2, Y7, Y8, Y10), comptes Windows individuels.
- **W3 / W12** : ne jamais régénérer la clé si une base existe ; écran « base illisible » qui met le fichier de côté et resynchronise ; copie avant migration ; `PRAGMA integrity_check`.
- **W4** : purge au démarrage et à l'arrêt, dossier sous `%LOCALAPPDATA%`, presse-papiers vidé après 60 s.
- **W5** : un seul assistant CSV qui préfixe `'` aux textes commençant par `= + - @ \t \r`.
- **W6** : bundle SQLCipher récent, contrôle de version du natif en CI.
- **W7 / W8** : signature obligatoire en Release, SHA-256 publié, version minimale exigée par l'API, `DisableDirPage=yes`.
- **W9** : vue de colonnes à la place des `GRANT SELECT` sur tables entières.
- **W10** : `127.0.0.1:5433:5432`, mot de passe dans un `.env` non commité.
- **W11** : rôles migrations / exécution séparés, `SSL Mode=Require`, sauvegardes chiffrées testées, RLS en défense en profondeur.
- **W13-W18** : borne pixels/octets avant décodage, `Path.GetFileName(nom) == nom`, journal sans messages métier, refus par défaut sans session, avertissement d'export.

---

## Suivi des corrections (2026-10-31)

| Constat | État | Où |
|---|---|---|
| W1 | Clos : dump retiré du suivi, `.backups/` et `*.dump` ignorés. Données fictives et dépôt privé : l'historique est conservé tel quel (décision du 2026-10-31) | `.gitignore`, `.dockerignore` |
| W10 | Corrigé : Postgres de dév publié sur `127.0.0.1` seulement | `docker-compose.yml` |
| Y1 | Corrigé : liens vers une autre école refusés (`6f2d10e`) ; création sur l'identifiant d'une fiche d'une autre école refusée, et le tirage n'envoie jamais une ligne d'une autre école | `PousserChangementsHandler`, `TirerChangementsHandler` |
| Y2 | Corrigé (`e428fa5`) | `PousserChangementsHandler` |
| Y3 | Corrigé : horodatage au-delà de 5 min dans le futur ramené à l'heure du serveur | `PousserChangementsHandler.BornerHorodatagesFuturs` |
| Z1 | Corrigé : adresse réelle derrière les relais (`e8ea933`), étape 2 brûlée côté serveur, verrou global 10 échecs / 15 min | dashboard `RegistreDoubleAuthentification` |
| Z2 | Corrigé : échec compté par un UPDATE atomique (20 échecs simultanés = 20 comptés, test Postgres) | `EfCompteurEchecsConnexion` |
| Z3 | Corrigé : compteur remis à zéro à l'expiration du verrou | `Utilisateur.EnregistrerEchecConnexion`, `EfCompteurEchecsConnexion` |
| Z4 | Corrigé : mot de passe d'amorçage temporaire (changement imposé, 72 h, délai validé) et règle `ReglesMotDePasse` appliquée | `AmorcerEtablissement*` |
| Z5 | Corrigé : connexion réussie, échec et tentative sur un compte verrouillé tracés dans le journal d'audit de l'école (changements de rôle et désactivations l'étaient déjà) | `AuthentifierUtilisateurHandler`, `ActionsAudit` |
| Z6 | Corrigé : une clé par capacité (`CleSuspension`, `CleReferentielPays`, `CleRecuperation`), repli sur `CleSecrete` tant qu'elles ne sont pas posées ; alerte au démarrage sous 32 caractères. Reste : notification de l'école lors d'une récupération assistée | `DashboardEtablissementsOptions`, `OptionsApiDashboardEtablissements` |
| Z7 | Corrigé : jeton refusé dès que l'école est suspendue | `ValidationTamponSecurite` |
| Z12 | Partiel : 210 000 itérations pour tout nouveau haché ; les anciens restent vérifiables. Reste : ré-hachage à la connexion | `PasswordHasher` |
| Z13 | Corrigé : `ClockSkew` 30 s, seul `HS256` accepté ; `appsettings.Development.json` inoffensif hors dév. grâce à S1 | `Program.cs` |
| Z14 | Corrigé : un compte verrouillé fait quand même la vérification du haché (même temps de réponse) | `AuthentifierUtilisateurHandler` |
| Z15 | Différé : trousseau du système (Keychain, libsecret) hors Windows ; le poste de production est sous Windows (DPAPI) | — |
| Z16 | Partiel : HSTS sur l'API hors dév., conteneurs Api et dashboard lancés en utilisateur non root (`USER $APP_UID`). Reste : poivre des codes de secours | `Program.cs`, `Dockerfile` |
| Y4 | Corrigé : `visuelofficiel` réservé aux droits d'impression ou de signature, `photoeleve` à `eleve.consulter`, `CleVerificationCarte` aux droits d'émission de carte (filtrage par champ) | `TirerChangementsHandler` |
| Y5 | Corrigé : au pull, un enseignant ne reçoit évaluations, notes, présences, bulletins, synthèses, appréciations et décisions que de ses classes. Postes enseignants existants : réinitialiser pour effacer l'ancien surplus | `TirerChangementsHandler.DansLePerimetreAsync` |
| Y6 | Partiel : `TamponSecurite`, `TentativesEchec` et `VerrouilleJusquA` ne descendent plus. Le haché des autres comptes descend encore vers l'administrateur (connexion hors ligne d'un poste partagé) | `TirerChangementsHandler.ChampsReserves` |
| Y7 | Partiel : montant > 0 pour paiements et reçus, valeurs d'énumération inconnues refusées. Reste : synthèse financière recalculée, bornes de l'établissement | `PousserChangementsHandler.VerifierReglesMetier` |
| Y8 | Partiel : l'auteur d'une ligne du journal, d'un paiement ou d'un reçu doit être un compte de l'école ; périmètre enseignant déjà étendu (appréciations, historique, journal des notes). Reste : imposer le compte connecté (dépend de Y11), borner les textes | `PousserChangementsHandler.VerifierAuteurDansLEcoleAsync` |
| Y9 | Corrigé : 5000 changements au plus par envoi, poste qui envoie par lots de 500, limite de 600 requêtes par minute et par compte sur `api/sync` (corps borné à 30 Mo par Kestrel) | `SyncController`, `Program.cs`, `MoteurSynchronisation` |
| Y10 | Partiel : `Id`, `DateCreation`, `DateModification`, `SupprimeLe`, `SupprimeParId` jamais lus d'un poste ; date et auteur de l'archivage posés par le serveur. Reste : droit « archiver » distinct pour `EstSupprime` (le protocole ne distingue pas encore l'archivage) | `PousserChangementsHandler` |
| Y11 | Différé : lier chaque changement en attente à son auteur demande une colonne et une migration de la base du poste | — |
| Y12 | Différé : un délai de lecture retarderait tous les postes ; la bonne correction lit la visibilité des transactions Postgres | — |
| Y13 | Partiel : changement sans identifiant refusé, erreurs internes masquées au poste. Reste : pull fermé quand `Permissions` est nul (sert aux tests internes), quarantaine | `PousserChangementsHandler` |
| A1 | Corrigé : liste `deny` (suppressions, push forcé, `reset --hard`, `.env`, `appsettings.Production.json`, `PLAN/carte-scolaire`) | `.claude/settings.json` |
| A2, A3 | Non retenu : les deux règles visent deux binaires différents (`dotnet` du système et `~/.dotnet`, utilisé par un collaborateur) | — |
| A4 | Non retenu pour l'instant : les hooks du plugin ECC couvrent déjà ce poste | — |
| S1 | Corrigé : l'Api et le dashboard refusent de démarrer hors `Development` si un réglage contient « developpement-uniquement » | `Program.cs` (Api, dashboard) |
| S2 | À faire en CI : `dotnet workload restore` puis vérification des paquets Browser, iOS, Android | — |
| W3 | Partiel : une base chiffrée dont la clé a disparu est renommée `.illisible-<date>` avant toute nouvelle clé ; le poste repart vide et se resynchronise. Reste : écran qui l'explique, copie avant migration (W12), `PRAGMA integrity_check` | `ChiffrementBaseLocale.MettreDeCoteBaseSansCle` |
| W4 | Corrigé : PDF d'impression sous `%LOCALAPPDATA%\GenieSoft`, purgés au démarrage et à l'arrêt. Reste : presse-papiers vidé après 60 s | `FichiersImpressionBulletins`, `App.axaml.cs` |
| W5 | Corrigé : un seul assistant `ChampCsv` (7 exports) préfixe `'` aux textes commençant par `= + - @` tabulation ou retour chariot | `Utilitaires/ChampCsv.cs` |
| W9 | Corrigé : `dashboard_lecture` lit toutes les colonnes d'`etablissement` sauf `cle_verification_carte` (migration). Une colonne ajoutée plus tard doit lui être accordée explicitement | `20261031120000_RestreindreLectureEtablissementDashboard` |
| W18 | Partiel : la valeur `a-changer-immediatement…` est refusée au démarrage hors `Development` (Api et dashboard). Reste : mot de passe du certificat hors ligne de commande | `Program.cs` |
| Y11 | Corrigé : chaque saisie en attente porte son auteur (`changement_sortant.AuteurId`) et ne part qu'avec son jeton ; une saisie liée à une création retenue attend avec elle ; le pied de barre latérale le signale. Lignes d'avant la mise à jour : auteur inconnu, envoyées par la personne connectée | `MoteurSynchronisation.SansSaisiesRetenues` |
| W2 | Différé (architecture) : jeton vérifiable hors ligne, comptes Windows individuels. En partie couvert par Y6 et par le serveur seul juge (Y2, Y7, Y8, Y10) | — |
| W6 | Différé : `SQLitePCLRaw.bundle_e_sqlcipher` n'est plus maintenu ; remplacer le moteur natif demande un changement de fournisseur et des essais sur Windows | — |
| W7, W8 | Différé : signature obligatoire et version minimale exigée relèvent de la chaîne de publication (certificat, Inno Setup) | — |
| W11 | Différé (infrastructure Render) : rôles séparés, `SSL Mode=Require`, sauvegardes chiffrées testées | — |
| W12, W17 | Différés (faibles) : copie avant migration locale, effacement sûr de l'ancien SQLite | — |
| W13 | Partiel : logo refusé au-delà de 10 Mo avant décodage. Reste : borne en pixels lue dans l'en-tête | `PreparateurLogo` |
| W14 | Corrigé : nom de photo refusé s'il contient « : » ou n'est pas un simple nom de fichier | `ServicePhotoEleve.CheminSur` |
| W15 | Partiel : journal des plantages gardé 7 jours au lieu de 30 | `JournalErreursFatales` |
| W16 | Non retenu : refuser par défaut sans session bloquerait l'amorçage et les tests ; le serveur revérifie chaque écriture | — |
| Z8 | Différé (chantier) : déconnexion serveur, jeton court + refresh lié à l'appareil. La révocation par tampon (changement de mot de passe, rôle, suspension) couvre déjà une partie du besoin | — |
| Z9 | Corrigé : « Rester connecté » décoché par défaut, session gardée 12 h au lieu de 30 jours. Reste : verrouillage d'inactivité | `ConnexionViewModel`, `ServiceSessionPersistante` |
| Z10 | Décidé (2026-10-31) : la tolérance hors ligne reste à 14 jours, pour les écoles mal connectées. Hachés des autres comptes : voir Y6 | — |
| Z11 | Partiel : règle `ReglesMotDePasse` au changement de mot de passe côté serveur, identifiant ≤ 100 et mot de passe ≤ 1024 caractères à la connexion ; changement imposé toujours non appliqué côté serveur (le poste appelle licence et synchro avant l'écran de changement : un refus le déconnecterait) | `ChangerMonMotDePasseValidator` |

## Ordre de correction proposé

1. **W1** (immédiat) : dump de base commité et poussé — trancher la nature des données, purger l'historique, ignorer `.backups/`.
2. **W10** : Postgres de dév limité à `127.0.0.1`.
3. **Y1, Y2 et Y3** (synchronisation, hautes) : frontière entre écoles, verrou des évaluations, horodatages bornés.
4. **Z1 et Z2** (authentification, hautes) : accès au dashboard restreint, compteurs d'échecs atomiques.
5. **Z4, Z6, Z7** : mot de passe admin généré, clés par capacité, suspension appliquée aux jetons.
6. **Y4 et Y5** : ne plus faire descendre la signature, le cachet, les photos, la clé des cartes ni les notes hors périmètre.
7. **Y7, Y8 et Y10** : rejouer les règles du domaine et protéger les champs de base et l'audit.
8. **Y9** : limites de débit et de taille sur `api/sync`.
9. **A1** : liste d'interdictions de l'agent (5 minutes, gain immédiat).
10. **S1** : refus des clés de développement hors environnement de développement.
11. **A2 et A3** : nettoyage des règles en double.
12. **S2** : vérifier les paquets des projets mobiles et web.
13. **A4** : hook de sécurité dans le projet (facultatif).

---

## Commandes lancées

```bash
npx --yes ecc-agentshield scan --path . --format markdown          # balayage npx, local
dotnet list <projet>.csproj package --vulnerable --include-transitive
git ls-files | grep …            # fichiers de configuration et secrets suivis
git log --all -p -- '*appsettings*' '*.env*'   # historique, valeurs masquées
```
