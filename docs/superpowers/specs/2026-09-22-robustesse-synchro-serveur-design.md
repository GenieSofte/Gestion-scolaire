# Robustesse de la synchro, de la base locale et du serveur — conception

**Statut** : à valider par l'utilisateur (2026-09-22). Décisions déjà prises avec lui : un seul chantier ; premier arrivé gagne, le second en quarantaine ; on touche 2 fichiers de services du projet client, aucun fichier d'interface ; mot de passe = changement par l'utilisateur + réinitialisation par un administrateur ; journal d'audit = paiements/annulations de reçu + comptes/mots de passe ; **hors périmètre** : domaine Examens, « mot de passe oublié » par e-mail/SMS, audit des connexions et des changements de statut d'élève.

## Contexte (vérifié dans le code, pas dans la doc)

1. **Un enregistrement refusé bloque un appareil pour toujours.** `PousserChangementsHandler` traite tout le lot dans une seule transaction ; la moindre exception (texte trop long, doublon `NumeroRecu`/`NomUtilisateur`, ligne qui référence un parent absent) annule le lot et renvoie 400/404/409/500. Le client (`MoteurSynchronisation`, `EnsureSuccessStatusCode`) lève, la boucle d'arrière-plan avale l'erreur, l'envoi est renvoyé à l'identique à chaque cycle, et **la réception n'a jamais lieu**. Aucun test ne couvre ce cas.
2. **La base locale ne sait pas évoluer.** `OuvrirBaseParDefaut` fait `EnsureCreated()` : sur un fichier existant il ne fait rien, donc toute table/colonne ajoutée dans une version ultérieure manque sur les postes installés (`no such table/column`, synchro qui s'arrête en silence, écran qui plante).
3. Le curseur de synchro n'existe qu'en mémoire (rechargement complet à chaque lancement) ; l'identifiant d'appareil est écrit sans protection dans le dossier d'installation (dossier en lecture seule → `MainViewModel` ne se construit plus) ; `ServiceElevesLocal.ChangerStatutAsync` ne crée pas l'`HistoriqueStatutEleve` que le serveur crée.
4. Environ 47 entités n'ont pas les contrôles de longueur/précision que leur configuration EF impose sur PostgreSQL (SQLite ne les impose pas) — cinquième récurrence de cette classe de bug.
5. Le serveur n'a ni changement ni réinitialisation de mot de passe (`Utilisateur.MotDePasseHash` n'est écrit que dans le constructeur) ; `JournalAudit` n'est écrit nulle part ; `AnnulerRecuCommand` n'a pas d'identifiant d'utilisateur.
6. **Angle mort de l'audit** : un paiement saisi hors ligne arrive par la synchro générique (`PousserChangementsHandler`), jamais par `CreerPaiementHandler`. Un audit posé seulement dans le handler ne verrait pas ces paiements.

## Architecture

### 1. Isolation par élément au push (serveur) — compatible anciens clients

- `PousserChangementsRequeteDto` gagne `int VersionProtocole = 1` (optionnel ; un ancien client qui ne l'envoie pas garde le comportement actuel, lot entier atomique). `ResultatChangementDto` gagne `string? Motif = null` (ajout, l'ancien client l'ignore).
- **Piège évité** : un ancien client traite tout statut autre que `"Conflit"` comme « envoyé » et marque la ligne envoyée. Si le serveur renvoyait `"Rejete"` à un ancien client, la ligne serait perdue sans trace. Le mode par élément n'est donc activé que si `VersionProtocole >= 2`.
- En mode 2 : chaque changement est traité dans un `try/catch` avec son propre `SaveChanges` ; en cas d'échec on vide le suivi (`IUnitOfWork.AbandonnerChangements()` → `ChangeTracker.Clear()`, nouvelle méthode sur `IUnitOfWork`/`EfUnitOfWork`, sinon les entités `Added` en échec seraient rejouées au `SaveChanges` suivant) et on renvoie `Statut = "Rejete"` avec un `Motif` court. Exceptions converties en rejet : `DomainException`, `RessourceReferenceeIntrouvableException`, `DbUpdateException` (unicité, clé étrangère), `NotSupportedException` (table inconnue), erreurs de désérialisation. Toute autre exception est convertie aussi en rejet avec motif (et journalisée côté serveur) : dans ce mode, un élément défectueux ne fait jamais perdre le lot.

### 2. Quarantaine (client, `Client.Data`)

- `ChangementSortant` gagne `NbTentatives` (int), `DerniereErreur` (string?), `EnQuarantaine` (bool), `DateQuarantaine` (DateTime?), et les méthodes `EnregistrerRejet(motif, maxTentatives)` / `MarquerRejete`.
- `MoteurSynchronisation` : lecture triée par `DateEnregistrement` (l'ordre compte : un parent doit arriver avant ses enfants), filtre `!EstEnvoye && !EnQuarantaine`, envoi avec `VersionProtocole = 2`, `FirstOrDefault` au lieu de `First` (un id inattendu ne doit plus faire échouer l'enregistrement). Sur `"Rejete"` : incrément de `NbTentatives`, mémorisation du motif ; **à 3 tentatives (`MaxTentatives`) l'élément passe en quarantaine**. Les échecs transitoires (un enfant arrivé avant son parent) se résolvent donc aux cycles suivants ; les échecs permanents (doublon) finissent en quarantaine sans jamais bloquer le reste.
- Ce mécanisme réalise la règle « premier arrivé gagne, le second en quarantaine » : le doublon est refusé par l'index unique, le second reste local, visible dans `changement_sortant` (`EnQuarantaine = 1`, `DerniereErreur`), rien n'est réécrit ni perdu.
- `ResultatSynchronisation` gagne `Rejetes` et `Ignores` (avec valeur par défaut, pour ne casser aucun appel existant).
- **Côté réception (même problème, miroir)** : appliquer un changement reçu qui viole un index unique local (le gagnant du doublon arrive alors que le perdant existe déjà localement) fait échouer le `SaveChanges` du pull et empêche le curseur d'avancer, donc bloque aussi. L'application se fait donc d'abord en un lot ; en cas d'échec, repli élément par élément avec `ChangeTracker.Clear()` sur les éléments en échec, comptés dans `Ignores` ; le curseur avance.
- Un état de quarantaine invisible ne sert à rien : `ServiceSynchronisationArrierePlan` (fichier client n°1) expose le dernier résultat (`DernierResultat`, propriété en lecture) et distingue désormais « réseau injoignable » de « rejet » (aujourd'hui tout est avalé sans distinction) ; il n'y a **aucune interface** : l'affichage revient au collègue.

### 3. Versions de schéma de la base locale (`Client.Data`)

- Nouvelle classe `MigrationsLocales`, appelée par `OuvrirBaseParDefaut` **et** utilisable par les tests (qui contournent `OuvrirBaseParDefaut`). Après `EnsureCreated`, lit `PRAGMA user_version` ; exécute les étapes numérotées `> user_version` dans une transaction `BEGIN IMMEDIATE` (l'interface et la boucle de synchro ouvrent la base en même temps ; relecture de `user_version` **dans** le verrou), puis fixe `user_version`.
- **Toutes les étapes sont idempotentes** : une base neuve créée par `EnsureCreated` à partir du nouveau modèle contient déjà les colonnes, et une base ancienne comme une neuve valent `user_version = 0`. Chaque étape teste `pragma_table_info` avant d'ajouter.
- Étape 1 : colonnes de quarantaine sur `changement_sortant` (noms PascalCase, cette table n'a pas de `HasColumnName`), table locale `parametre_local(Cle, Valeur)` (curseur), colonne `doit_changer_mot_de_passe` sur `utilisateur` (snake_case, table partagée). `HasDefaultValue(false)` côté modèle pour rester compatible.
- Le dossier de la base : on garde `AppContext.BaseDirectory` (déplacer le fichier casserait les installations existantes), avec repli sur `LocalApplicationData/GenieSoft` **uniquement si le dossier n'est pas inscriptible** (test d'écriture une fois). Un même assistant sert la base, l'identifiant d'appareil et le curseur.

### 4. Curseur, identifiant d'appareil, historique de statut

- Curseur : entité locale `ParametreLocal` (clé `curseur_synchronisation`), lu au début d'un cycle, écrit après l'application du pull. Une base remplacée remet le curseur à zéro, ce qui est correct. Câblage dans `ServiceSynchronisationArrierePlan` (fichier client n°1, sans changer son constructeur : `MainViewModel` le construit).
- `GestionnaireAppareil` : écriture atomique (fichier temporaire puis `File.Move(..., overwrite: true)`), `try/catch`, repli de dossier ; en dernier recours l'identifiant vit en mémoire pour la session plutôt que de faire planter la construction. Le contrat testé (générer, stable au 2ᵉ appel, régénérer si contenu invalide) est conservé.
- `ServiceElevesLocal.ChangerStatutAsync` (fichier client n°2) : lit l'ancien statut avant `ChangerStatut`, crée `HistoriqueStatutEleve(etablissementId, eleveId, ancienCode, nouveauCode, maintenant, SessionUtilisateur.UtilisateurId)` dans le même `SaveChanges` (donc dans la même sortie d'outbox), échoue avec une `DomainException` si un des deux statuts est introuvable localement plutôt que d'écrire un code vide.

### 5. Contrôles de longueur/précision sur toutes les entités

- Un assistant de domaine (`Garde.Longueur(valeur, max, nomChamp)` / `Garde.Montant(valeur, chiffres, decimales, nomChamp)`) évite 47 copies du même `if/throw`. Chaque entité applique ses limites **telles que lues dans sa configuration EF** (pas recopiées de mémoire), constructeur **et** méthodes de modification qui écrivent une colonne bornée (ex. `MotifAnnulation` de `Recu`/`Sanction`, `Statut` de `Presence`).
- Le tableau de correspondance (entité, champ, limite) sort d'un balayage du dossier des configurations ; un test paramétré par entité vérifie le bord (limite acceptée, limite + 1 refusée).
- Limite connue : la synchro construit les entités par réflexion, sans passer par les constructeurs. Ces contrôles protègent les saisies locales et les commandes serveur ; ils ne peuvent pas empêcher un rejet au push, c'est pour cela que la quarantaine existe.

### 6. Mot de passe (serveur)

- `Utilisateur` gagne `DoitChangerMotDePasse` (bool, nouvelle colonne → migration EF serveur **et** étape locale ci-dessus) et `ChangerMotDePasse(nouveauHash, maintenant)` / `ReinitialiserMotDePasse(hashTemporaire, maintenant)` (le second lève le verrouillage, remet les échecs à zéro, pose `DoitChangerMotDePasse = true`). Chaque méthode incrémente `Version` et appelle `MarquerModifie`, ce qui fait estampiller `MotDePasseHash` par l'intercepteur : le nouveau hash se propage aux appareils par la synchro normale (c'est nécessaire à la connexion hors ligne).
- Commande `ChangerMonMotDePasse(EtablissementId, UtilisateurId, AncienMotDePasse, NouveauMotDePasse)` : vérifie l'ancien mot de passe (un échec compte comme un échec de connexion : le verrouillage existant limite les essais), même règle de complexité que la création (minimum 12), refuse un nouveau identique à l'ancien, remet `DoitChangerMotDePasse = false`. Point d'entrée : utilisateur authentifié seulement.
- Commande `ReinitialiserMotDePasse(EtablissementId, UtilisateurCibleId, MotDePasseTemporaire, AdministrateurId)` : réutilise la permission déjà seedée et déjà accordée à l'administrateur `utilisateur.modifier` (aucun endpoint ne l'utilise aujourd'hui) — **évite une migration de seed** et le décalage des identifiants `RolePermission` calculés par index. L'utilisateur cible doit appartenir au même établissement.
- `AuthentifierUtilisateurResult` gagne `DoitChangerMotDePasse` (ajout, ignoré par un ancien client). Forcer le changement à l'écran est du ressort du collègue (écran « Première connexion »).
- **Surface de sécurité assumée** : le hash voyage vers tous les appareils de l'établissement (déjà le cas, voulu pour la connexion hors ligne) ; un appareil qui pousse un `MotDePasseHash` est accepté sans contrôle de politique côté serveur (déjà le cas, hors périmètre). La session en cours d'un utilisateur dont le mot de passe est réinitialisé n'est pas invalidée (le jeton reste valable jusqu'à son expiration).

### 7. Journal d'audit

- Constantes de domaine (`ModulesAudit`, `ActionsAudit`) plutôt que des chaînes libres ; les valeurs de module reprennent ceux des permissions (`paiement`, `recu`, `utilisateur`). `anciennes_valeurs`/`nouvelles_valeurs` sont des `jsonb` : on y écrit du JSON sérialisé, **jamais** un hash de mot de passe ni un mot de passe (l'audit consigne « mot de passe modifié par X », pas sa valeur).
- Écritures, dans la même transaction que l'action (un seul `EnregistrerAsync`) : `CreerPaiementHandler` (création), `AnnulerRecuHandler` (`AnnulerRecuCommand` gagne `UtilisateurId`, passé par le contrôleur), `CreerUtilisateurHandler` (la commande gagne `CreePar`), `ChangerMonMotDePasse`, `ReinitialiserMotDePasse`.
- `JournalAudit.UtilisateurId` est obligatoire alors que `EnregistrePar` est nullable : sans identifiant connu, l'audit est **omis** plutôt que de faire échouer le paiement.
- **Angle mort traité** : dans `PousserChangementsHandler`, à l'application d'une **création** de `paiement`/`recu`, une entrée d'audit est ajoutée (utilisateur = `EnregistrePar`/`EmisPar` de la ligne s'il existe, sinon l'utilisateur qui pousse ; `PousserChangementsCommand` gagne cet identifiant, passé par `SyncController`). Sans cela le journal donnerait l'impression de couvrir les paiements alors qu'il ignorerait tous ceux saisis hors ligne.
- `JournalAudit` est enregistré dans `EntitesSynchronisables` : ses lignes sont donc poussées/tirées vers les appareils. Conservé tel quel (hors périmètre), mais à savoir : le journal est lisible sur chaque appareil de l'établissement.
- Toujours **pas** de méthode de lecture : l'écran d'audit reste à construire (hors périmètre).

## Décisions que je prends, à confirmer ou refuser à la relecture

1. **3 tentatives** avant quarantaine (`MaxTentatives`), pas 1 : un enfant reçu avant son parent est un cas normal, pas un doublon.
2. **`DoitChangerMotDePasse` est inclus** (colonne serveur + local). Sans lui, un mot de passe temporaire donné par l'administrateur resterait le mot de passe définitif si l'utilisateur ne le change pas ; le coût est une migration EF serveur (à appliquer avec `dotnet ef database update`, comme la doc de démarrage l'indique) et une étape locale.
3. **Base locale non déplacée** ; repli seulement si le dossier n'est pas inscriptible.
4. **Audit des paiements hors ligne inclus** dans le handler de push (sinon l'audit est trompeur).
5. Ce chantier **ne fait pas** : résolution manuelle des éléments en quarantaine (aucun écran, aucune commande de « rejouer »/« abandonner » — les données restent lisibles dans `changement_sortant`), pagination du pull, invalidation des sessions, écriture d'audit hors des 5 handlers listés.

## Fichiers du projet client touchés (accord donné)

Uniquement `GenieSoft.Client/Services/ServiceSynchronisationArrierePlan.cs` et `ServiceElevesLocal.cs` — des services, aucune vue ni aucun ViewModel. Tout le reste est dans `Domain`, `Application`, `Api`, `Infrastructure` (dont une migration EF), `Persistence.Commun`, `Contracts`, `Client.Data` et les projets de tests.

## Tests (uniquement ceux utiles, filtrés)

Application.Tests (handlers avec doubles : rejet par élément, audit, mot de passe) ; Domain.Tests (gardes de longueur, méthodes de mot de passe) ; Client.Data.Tests : migration d'une **vraie base ancienne** (fichier SQLite créé avec l'ancien schéma, puis migré, colonnes présentes, idempotence sur base neuve, deux ouvertures concurrentes), quarantaine bout en bout (un doublon de reçu est rejeté 3 fois puis mis en quarantaine **et le reste de l'appareil se synchronise**), pull avec doublon. Aucune suite sans rapport n'est relancée ; le test de chronométrage instable est ignoré.
