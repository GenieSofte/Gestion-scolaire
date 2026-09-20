# Sous-projet 3 de l'étape 6 : brancher les ViewModels sur de vrais repositories locaux — conception

**Statut** : conception validée en dialogue avec l'utilisateur (2026-09-19), en attente de relecture avant passage à `writing-plans`.

## Contexte

C'est le troisième et dernier sous-projet de l'étape 6 de la feuille de route de synchronisation offline-first (voir `docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md`). Les sous-projets 1 (journalisation) et 2 (généralisation du registre à 57 entités, 6 lots) sont terminés et fusionnés dans `main`. Le registre de synchronisation couvre désormais l'intégralité du modèle de domaine ; il ne reste qu'à faire consommer ce registre par l'interface Avalonia elle-même, au lieu de continuer à parler HTTP directement.

### État réel du code, vérifié avant conception

**Le portage visuel des 41 ViewModels est déjà fait** (le chiffre "37" vient de la spec de portage d'origine ; 4 fichiers supplémentaires sont apparus depuis : `Inscriptions`, `TableauDeBordEnseignantViewModel`, et 2 outils de démo internes `GalerieTokensViewModel`/`PrimitivesGraphiquesDemoViewModel` à exclure du périmètre, plus `MainViewModel` qui est une coquille, pas un écran). Sur ces 41 :

- **14 fichiers (8 domaines) sont câblés en HTTP direct** vers l'Api réelle : `ConnexionViewModel` (auth), `ElevesListeViewModel`/`ElevesNouveauViewModel`, `ClassesListeViewModel`/`ClassesNouveauViewModel`, `EnseignantsListeViewModel`/`EnseignantsNouveauViewModel`, `MatieresListeViewModel`/`MatieresNouveauViewModel`, `PresencesViewModel`, `TableauDeBordViewModel`, `UtilisateursListeViewModel`/`UtilisateursNouveauViewModel`, `InscriptionsNouveauViewModel`. **Important** : les variantes "Fiche" de ces mêmes domaines (`ElevesFicheViewModel`, `ClassesFicheViewModel`, `EnseignantsFicheViewModel`, `MatieresFicheViewModel`, `UtilisateursFicheViewModel`) ne sont **pas** câblées, malgré un service HTTP disponible pour leur domaine — et pour cause (voir ci-dessous) : elles n'ont aucun moyen de savoir QUEL enregistrement afficher.

**Les écrans "Fiche" ne peuvent pas être câblés sur une vraie donnée précise dans ce sous-projet.** Vérifié sur `ElevesFicheViewModel` (représentatif des 5 autres) : le ViewModel n'a **aucun constructeur paramétré, aucun identifiant reçu** — tout son contenu est écrit en dur (élève de démonstration fixe "Aminata Souleymane"). Le commentaire du fichier confirme explicitement que **la navigation entre écrans avec transmission de paramètre est hors périmètre de la phase actuelle**, différée à plus tard dans la feuille de route. Câbler une Fiche sur un vrai enregistrement suppose de résoudre d'abord ce problème de navigation (comment l'écran Liste communique "quel enregistrement" à l'écran Fiche) — un problème distinct du branchement HTTP→local, non traité ici. **Décision** : les écrans Fiche restent hors périmètre de tout ce sous-projet (3a et suivants) tant que la navigation paramétrée n'existe pas ; ils resteront statiques.
- **27 fichiers restent sur des données statiques** — des listes/valeurs C# littérales dans le ViewModel, recopiées du prototype HTML, sans aucune source de données (pas de JSON, pas de fixture).

**Le seam d'interface existant a un problème d'incompatibilité de contrat.** Les écrans HTTP dépendent d'interfaces `GenieSoft.Client.Services.I<Entité>Repository` (contrat DTO, ex. `EleveApiDto`), implémentées par des classes `Service*` qui héritent de `ServiceApiBase`. Les repositories locaux qui existent déjà (`LocalUtilisateurRepository`, `LocalUtilisateurRoleRepository`, `LocalPermissionRepository`, `LocalUnitOfWork`, `LocalPasswordHasher`, `LocalDateTimeProvider`, tous dans `GenieSoft.Client.Data`) implémentent un contrat différent : `GenieSoft.Domain.Interfaces.*` (entités du domaine directement, pas de DTO) — le même contrat que les repositories EF serveur. Brancher un écran sur le local n'est donc pas un simple changement d'implémentation derrière la même interface : il faut un adaptateur.

**Ce patron d'adaptateur existe déjà et fonctionne : `ServiceAuthLocale`.** Cette classe (construite et testée à l'étape 5, mais jamais utilisée par défaut) implémente `IServiceAuthentification` — la **même interface** que `ServiceAuthentification` (HTTP) — mais compose en interne les repositories locaux (`LocalUtilisateurRepository` etc.) sur un `GenieSoftLocalDbContext`. C'est exactement le patron à généraliser aux 7 autres domaines déjà câblés et aux 27 non câblés : un `Service*Local` par domaine, implémentant la même interface `Client.Services.I<Entité>Repository` que la version HTTP, pour que le ViewModel n'ait jamais à changer.

**Il n'existe aucun conteneur d'injection de dépendances côté client.** Chaque écran est instancié directement en XAML (`<vm:ElevesListeViewModel />`), qui appelle un constructeur sans paramètre codant en dur `new ServiceEleves()`. Il n'y a pas non plus de logique conditionnelle en ligne/hors ligne quelque part à réutiliser. Ceci est traité comme une contrainte à respecter (pas de nouvelle abstraction à inventer), pas un problème à résoudre : une fois un domaine migré, son constructeur par défaut appelle simplement `new ServiceXxxLocal()` à la place de `new ServiceXxx()` — remplacement direct, pas de bascule à l'exécution. Le chemin HTTP devient du code mort domaine par domaine, pas supprimé activement dans ce sous-projet (nettoyage éventuel plus tard).

**Rien ne peuple la base locale ni ne déclenche la synchro en production aujourd'hui.** `MoteurSynchronisation.SynchroniserAsync` n'a aucun point d'appel hors des tests. `ServiceAuthLocale` n'est référencé nulle part en dehors de son propre fichier et de ses tests. `ConfigurationClient` n'a aucun concept de mode hors ligne (`ApiBaseUrl` est `required`). C'est la raison pour laquelle ce sous-projet inclut un minimum de plomberie de synchronisation (voir plus bas), plutôt que de la laisser entièrement à une étape 8 qui n'existe encore que sous forme de titre dans la feuille de route.

**La synchronisation elle-même exige un vrai JWT.** Vérifié : `SyncController.Pousser`/`Tirer` portent `[RequierPermission(...)]` (dérive d'`[Authorize]`) et lisent l'`EtablissementId` directement depuis la claim JWT `"etablissement_id"` (`CurrentUserService.EtablissementId`) — jamais depuis le corps de la requête. `MoteurSynchronisation` ne fait que recevoir un `HttpClient` déjà configuré par l'appelant ; il n'attache aucun en-tête lui-même. Il n'existe aujourd'hui **aucun mécanisme d'identification alternatif** (pas de clé d'appareil, pas de credential longue durée côté serveur). Conséquence directe sur la conception ci-dessous : on ne peut pas simplement "basculer l'auth par défaut sur le local" sans casser la synchro elle-même.

### Points de vigilance hérités du sous-projet 2, à trancher explicitement ici

Ce sous-projet est le point de convergence de tous les points de vigilance accumulés lots après lots — plusieurs documents (section 6quater à 6nonies de l'état du projet) disent explicitement "à trancher au sous-projet 3" :

1. `DocumentEleve.CheminFichier` / `Bulletin.CheminFichier` — chemins de fichiers locaux synchronisés sans mécanisme de transfert du fichier lui-même.
2. Absence de pagination sur `/api/sync/pull` — risque réel dès qu'un poste neuf tire des tables à forte cardinalité (`Note`, `JournalAuditNotes`, `SynthesePeriodeEleve`, `Paiement`, `Recu`, `Echeancier`, potentiellement `JournalAudit`).
3. Fusion dernier-écrivain-gagne sur des champs accumulateurs monétaires (`Echeancier.MontantPaye`/`Solde`, `SyntheseFinanciereEleve`) qui contourne le garde-fou du domaine.
4. Index uniques collision-prones sous écriture hors ligne concurrente (`Recu.NumeroRecu`, `Bulletin.Version`, `GabaritBulletin.par_defaut`).
5. `JournalAuditNotes`/`JournalAudit`/`JournalConflit` synchronisables sans traitement de confiance différencié ; `JournalConflit` réplique déjà réellement vers tous les appareils.
6. Lignes système sans `HasData` pour certaines entités hybrides — si une ligne système est créée sans `HasData`, aucune base cliente ne la recevra jamais.
7. `ApplicationDistanteEnCours` supprime l'enfilage Outbox pour tout un `SaveChanges`, pas entité par entité — devient un risque le jour où l'app (ViewModels) et le moteur de synchro partagent le même `DbContext`, ce qui arrive précisément dans ce sous-projet.
8. Horodatage des champs reçus par pull basé sur l'heure de réception locale, pas l'heure d'écriture serveur.

**Ce document ne résout pas tous ces points** — plusieurs (1, 3, 4, 5, 6, 8) sont des questions de conception fine par entité, hors du périmètre de la fondation décrite ici, et seront traités lot par lot au fil du câblage des écrans concernés, avec leur propre décision documentée à ce moment-là. Le point 2 (pagination) et le point 7 (granularité d'`ApplicationDistanteEnCours`) sont en revanche des risques **structurels** qui doivent être posés correctement dès la fondation (lot 3a), parce que toute la suite du sous-projet en hérite.

## Architecture

### 1. Authentification et cache du jeton JWT

**Décision** : la connexion reste en ligne par défaut ; le jeton obtenu est mis en cache localement pour permettre à la synchronisation de continuer à fonctionner en tâche de fond après une perte de réseau, et pour permettre une connexion de repli purement locale si l'app est relancée hors ligne.

Nouvelle table locale, **non synchronisée** (comme `ChangementSortant` — absente d'`EntitesSynchronisables`) : `SessionAuthentificationLocale` dans `GenieSoftLocalDbContext`, une seule ligne par poste (clé fixe ou dernière ligne), contenant : `Jeton` (string), `DateExpiration` (DateTime, extraite des claims JWT), `EtablissementId` (Guid), `UtilisateurId` (Guid). Écrite/remplacée à chaque connexion en ligne réussie.

**Flux de connexion (`ConnexionViewModel`)** :
1. L'utilisateur saisit ses identifiants, clique sur "Se connecter".
2. Tentative `ServiceAuthentification.SeConnecterAsync` (en ligne).
   - **Succès** → jeton obtenu, mis en cache dans `SessionAuthentificationLocale` (remplace toute ligne existante). Connexion réussie, accès à l'app.
   - **Échec avec réponse serveur explicite** (ex. 401 identifiants invalides) → afficher l'erreur telle quelle, **ne pas** tenter de repli local : le serveur a répondu, l'échec est authentique.
   - **Échec par indisponibilité réseau** (timeout, DNS, connexion refusée — à distinguer explicitement d'un rejet applicatif) → tenter le repli local à l'étape 3.
3. Repli local `ServiceAuthLocale.SeConnecterAsync` : valide les identifiants contre le hash stocké localement (`LocalUtilisateurRepository` + `LocalPasswordHasher`).
   - **Succès** → connexion réussie, accès à l'app. Le jeton en cache (`SessionAuthentificationLocale`), s'il existe et n'est pas expiré, est réutilisé par le moteur de synchro pour ses cycles en tâche de fond. S'il est expiré ou absent, l'app reste utilisable avec les données déjà synchronisées, mais la synchro reste inactive jusqu'au retour du réseau (pas d'erreur bloquante — juste rien à envoyer/recevoir tant qu'un jeton valide n'est pas disponible).
   - **Échec** (mauvais identifiants locaux, ou aucune donnée locale pour cet utilisateur — premier lancement jamais synchronisé) → afficher une erreur de connexion distincte ("réseau indisponible et identifiants locaux invalides ou absents").

**Hors périmètre de ce sous-projet, explicitement** : le rafraîchissement automatique d'un jeton sur le point d'expirer pendant que l'app tourne en ligne (aujourd'hui, un jeton expiré force silencieusement l'arrêt de la synchro jusqu'à la prochaine connexion en ligne réussie — comportement dégradé acceptable, pas un vrai refresh token).

### 2. Déclenchement de la synchronisation

**Décision** : synchro au démarrage de l'app (après connexion réussie, en ligne ou via repli local) **et** un déclenchement périodique en tâche de fond pendant que l'app tourne.

- Un identifiant d'appareil (`AppareilId`) doit être généré une fois et persisté localement (fichier ou table locale non synchronisée) au tout premier lancement, puis réutilisé à chaque synchro — aucun mécanisme de ce type n'existe aujourd'hui. **À vérifier pendant l'implémentation** : est-ce que `PousserChangementsHandler`/`TirerChangementsHandler` valident cet `AppareilId` contre une ligne `Appareil` existante côté serveur, ou s'agit-il d'un identifiant opaque non contraint ? Si validation nécessaire, créer la ligne `Appareil` (via l'endpoint existant `CreerAppareilHandler`) au premier lancement, avant la première synchro.
- Le service applicatif qui possède le cycle périodique (probablement une classe dédiée, ex. `ServiceSynchronisationArrierePlan`, vivant dans `GenieSoft.Client.Desktop` ou `GenieSoft.Client`, démarrée après une connexion réussie et arrêtée à la fermeture de l'app) doit gérer :
  - L'annulation propre à la fermeture de l'app (`CancellationToken`).
  - Les échecs réseau répétés **sans jamais faire planter l'app** — un cycle qui échoue se contente de réessayer au cycle suivant.
  - Le partage du `GenieSoftLocalDbContext` entre l'UI (ViewModels/repositories locaux) et le moteur de synchro — **c'est exactement le point de vigilance n°7 hérité** : `ApplicationDistanteEnCours` est un bool sur le `DbContext` entier, pas par entité. Si l'UI écrit dans le même contexte pendant qu'un cycle de synchro applique un pull, une écriture UI concurrente pourrait être marquée à tort comme "reçue du serveur" (ou l'inverse). **Décision retenue pour ce sous-projet** : le moteur de synchro utilise son **propre** `GenieSoftLocalDbContext` (nouvelle instance à chaque cycle, comme le font déjà les tests bout-en-bout), jamais celui utilisé par les ViewModels/repositories locaux de l'UI — évite la collision sans changer la granularité du flag. Les deux contextes pointent vers le même fichier SQLite ; SQLite gère la concurrence multi-connexions nativement.
  - La fréquence exacte du cycle périodique (ex. toutes les 5 minutes) est un paramètre à trancher au moment du plan de la Tâche 1 du lot 3a, pas figé ici.

### 3. Câblage d'un écran (patron reproductible)

Pour chaque domaine à migrer :
1. Créer `Service<Entité>Local` dans `GenieSoft.Client.Data` (ou un nouveau projet/dossier dédié si `GenieSoft.Client.Data` ne doit référencer aucune dépendance UI — à trancher à l'implémentation), implémentant la même interface `GenieSoft.Client.Services.I<Entité>Repository` que la version HTTP.
2. En interne, `Service<Entité>Local` compose les repositories locaux existants ou à créer (`Local<Entité>Repository` implémentant `GenieSoft.Domain.Interfaces.I<Entité>Repository`, patron déjà établi) sur un `GenieSoftLocalDbContext`, et mappe l'entité du domaine vers le DTO attendu par l'interface `Client.Services` (ex. `Eleve` → `EleveApiDto`).
3. Changer le constructeur par défaut du ou des ViewModel(s) du domaine : `new ServiceXxx()` → `new ServiceXxxLocal()`. Le constructeur paramétré (utilisé par les tests) ne change pas.
4. Écrire une preuve bout-en-bout par domaine migré, dans l'esprit de `SynchronisationBoutEnBoutTests.cs` : créer une donnée via le ViewModel/repository local, synchroniser, vérifier son arrivée sur un second contexte local — pas seulement un test unitaire du repository isolé.

### 4. Découpage en lots

Comme pour le sous-projet 2, ce sous-projet est lui-même trop grand pour un seul plan — découpage en lots, chacun avec son propre cycle spec-déjà-écrite → plan → implémentation (pas de nouvelle spec par lot, celle-ci sert de référence à tous) :

- **Lot 3a — Fondation** : `SessionAuthentificationLocale` + repli de connexion, génération/persistance de l'`AppareilId` (purement locale — vérifié : ni `PousserChangementsHandler` ni `TirerChangementsHandler` ne valident cet identifiant contre une ligne `Appareil` existante côté serveur, aucun appel serveur nécessaire pour ce lot), service de synchronisation en tâche de fond (démarrage + périodique, avec son propre `DbContext`), et le domaine Élèves câblé de bout en bout sur ses deux écrans fonctionnels (Liste + Nouveau — **Fiche exclue**, voir ci-dessus) comme preuve que tout le mécanisme fonctionne.
- **Lot 3b** : recâbler les 6 autres domaines déjà en HTTP vers le local (Liste/Nouveau uniquement, jamais Fiche) : Classes, Enseignants, Matières, Présences, Tableau de bord, Utilisateurs, Inscriptions.
- **Lots 3c et suivants** : les 27 écrans jamais câblés, groupés par domaine fonctionnel à l'écriture du plan de chaque lot (candidats de regroupement, à ajuster : Documents — Bulletin/CarteScolaire/Certificat/Documents/Recu ; Finances ; Notes ; Portails — Élève/Parent ; Divers/Admin — Etats/Examens/JournalAudit/Parametres/Statistiques/TableauDeBordEnseignant ; Auth restant — MotDePasseOublie/PremiereConnexion). **Emploi du temps (2 ViewModels) retiré de cette liste** — voir "Hors périmètre" ci-dessous : mêmes défaut et exclusion que les écrans Fiche.

Chaque lot suit le même patron que le sous-projet 2 : `brainstorming` (probablement "bounded" pour 3b et les lots suivants, une fois le mécanisme de 3a prouvé — sauf découverte contraire en cours de route), `writing-plans`, exécution via `subagent-driven-development`, revue finale, fusion.

## Tests

- Fondation (3a) : tests unitaires sur le repli de connexion (mock des deux services d'authentification, vérifier la logique de bascule réseau-vs-rejet) ; test d'intégration sur le service de synchronisation en tâche de fond (démarrage, arrêt propre, comportement sur échec réseau) ; preuve bout-en-bout sur le domaine Élèves complet.
- Chaque lot suivant (3b, 3c...) : au minimum une preuve bout-en-bout par domaine migré, suivant le patron déjà établi dans `SynchronisationBoutEnBoutTests.cs`.

## Hors périmètre de ce sous-projet (explicitement)

- Rafraîchissement automatique de jeton JWT proche de l'expiration.
- Mécanisme d'identification serveur alternatif au JWT (credential d'appareil longue durée) — retenu comme option B lors du choix d'architecture, non retenu ici.
- Écran "Conflits à résoudre" (étape 7).
- Flux UI dédié de premier lancement avec écran d'attente (étape 8) — ce sous-projet fait le minimum mécanique (génération d'`AppareilId`, premier pull via le cycle de synchro normal démarrant à curseur 0) sans écran dédié.
- Résolution définitive des points de vigilance 1, 3, 4, 5, 6, 8 listés plus haut — traités au cas par cas, lot par lot, au moment de câbler l'écran/domaine concerné.
- Navigation entre écrans avec transmission de paramètre (ex. "quel élève afficher sur cette Fiche") — absente de toute la phase actuelle, pas seulement de ce sous-projet. Conséquence directe : **tous les écrans "Fiche"** (Élèves, Classes, Enseignants, Matières, Utilisateurs) restent hors périmètre de ce sous-projet, à tous ses lots, tant que ce problème n'est pas résolu ailleurs dans la feuille de route.
- **`EmploiDuTempsViewModel` et `EmploiDuTempsEnseignantViewModel`** — découvert pendant le brainstorming du lot 3c (2026-09-20) : ces deux écrans ont exactement le même défaut que les écrans "Fiche" ci-dessus (aucun constructeur paramétré, contenu figé sur un seul enregistrement — une classe fixe "3ème A" pour l'un, un enseignant fixe "Zeinabou Moussa" pour l'autre — la grille d'emploi du temps elle-même est un `Grid` Avalonia fixe, pas un `ItemsControl` lié à des données). Même décision, même raison : hors périmètre de ce sous-projet, à tous ses lots, tant que la navigation paramétrée n'existe pas. **Différence notable avec les écrans Fiche** : côté données, l'infrastructure serveur existe déjà intégralement pour ce domaine (entité `CreneauEdt`, `ICreneauEdtRepository`/`EfCreneauEdtRepository`, contrôleur `api/creneaux-edt`, déjà enregistré dans `EntitesSynchronisables` depuis le lot 6 du sous-projet 2) — seule la couche client (repository local + service + écran) manque, mais l'écran lui-même reste bloqué par le même problème de navigation que les Fiche.
