# Licence par appareil — empêcher la copie du client desktop sans déclaration

## Contexte

GenieSoft passe à un modèle commercial : chaque établissement s'abonne et
consomme l'Api via son client desktop installé localement. Le client est
volontairement hors-ligne d'abord (base SQLite locale, synchronisation
différée) — toute l'architecture existante (RAPPORT.md) part de ce principe.

Demande explicite du propriétaire du produit : « on veut pas qu'on copie le
logiciel sur d'autres ordinateurs sans nous en parler ». Un établissement
abonné pourrait aujourd'hui copier tout le dossier d'installation sur N
postes supplémentaires sans que rien ne le détecte ni ne le signale.

**Constat technique vérifié dans le code** (`GestionnaireAppareil.cs`) :
l'identifiant d'appareil actuel (`Appareil.Id`, utilisé pour le tag des
changements de synchro, les conflits, le journal de synchro — ne JAMAIS y
toucher) est un GUID aléatoire persisté dans un simple fichier texte
(`appareil-id.txt`) à côté de la base locale. Copier le dossier d'installation
copie cet identifiant avec — le serveur voit alors « le même appareil », pas
un nouveau. Ce mécanisme ne protège donc pas du tout contre la copie : il
faut un signal dérivé du matériel, qui ne voyage pas avec une simple copie
de fichiers.

## Décisions déjà actées (discussion avec l'utilisateur)

1. **Rigueur du blocage** : un appareil non autorisé fonctionne pendant un
   délai de grâce, puis se bloque si personne ne l'a validé.
2. **Quota de postes** : pas de chiffre fixé maintenant. Validation manuelle
   de chaque nouvel appareil par l'opérateur (vous), avec un champ quota
   déjà présent dans le modèle (vide = illimité) pour activer une limite
   automatique plus tard sans reconstruire le mécanisme.
3. **Tolérance hors-ligne** : un appareil déjà autorisé continue de
   fonctionner hors-ligne tant que sa dernière confirmation de licence
   réussie date de moins de 14 jours — cohérent avec l'esprit « offline-first »
   déjà en place partout ailleurs dans ce client.

## Décision supplémentaire à valider explicitement (découle de la sécurité déjà actée pour le dashboard)

Le dashboard de contrôle (`dashboard-controle/`, spec du 2026-10-11) se
connecte à Postgres via le rôle `dashboard_lecture`, **lecture seule**, et
n'a qu'UNE seule exception d'écriture déjà acceptée : l'amorçage d'un
établissement, via `POST /api/amorcage/etablissement` protégé par une clé
secrète dédiée (`X-Cle-Amorcage`), jamais appelé depuis le navigateur,
toujours serveur à serveur (`ServiceRelaisAmorcage.cs`).

Valider/refuser un appareil est une ÉCRITURE. Pour ne pas rouvrir la
connectivité que cette isolation a justement fermée, "Autoriser"/"Refuser"
depuis le dashboard suit **exactement le même patron** : un nouvel endpoint
étroit sur l'Api, protégé par une **nouvelle clé dédiée** distincte de celle
de l'amorçage (`X-Cle-Dashboard-Appareils`), appelé serveur à serveur par
le backend du dashboard, jamais depuis le navigateur du dashboard.

**Conséquence importante, à valider** : les propres utilisateurs de
l'établissement (y compris son Administrateur) ne pourront **jamais**
auto-valider un nouvel appareil via leur propre compte/jeton JWT — sinon
l'établissement pourrait copier le logiciel puis s'auto-approuver lui-même,
ce qui annule entièrement la protection. Seul l'opérateur du SaaS (vous),
depuis le dashboard, valide ou refuse un appareil. Aucune permission RBAC
n'est donc ajoutée au système Utilisateur/Rôle existant pour cette action —
elle vit entièrement dans le canal dashboard-vers-Api à clé dédiée, comme
l'amorçage.

## Portée V1

**Dans le périmètre :**
1. Empreinte matérielle calculée côté client, envoyée à chaque enregistrement
   d'appareil, comparée à celle déjà connue.
2. Statut de licence par appareil (`EnAttente` / `Autorise` / `Refuse`),
   délai de grâce pour un nouvel appareil, blocage à l'expiration.
3. Dashboard : liste des appareils en attente, actions "Autoriser"/"Refuser".
4. Client : écran de blocage clair si l'appareil n'est pas autorisé (plutôt
   qu'une erreur réseau brute), tolérance hors-ligne de 14 jours pour un
   appareil déjà autorisé.
5. Champ quota sur l'établissement, présent mais non appliqué automatiquement
   en V1 (toujours validation manuelle, quel que soit le nombre d'appareils).

**Hors périmètre V1, à ne pas inclure :**
- Grille tarifaire par paliers de nombre de postes (le champ quota existe,
  son application automatique n'est pas construite).
- Auto-révocation d'un appareil resté inactif longtemps.
- Notification email/SMS à l'opérateur quand un appareil attend validation
  (visible seulement dans le dashboard pour l'instant).
- Empreinte matérielle multi-plateforme exhaustive (voir ci-dessous — un
  repli degradé suffit pour les plateformes non prioritaires).

## Empreinte matérielle

Calculée à l'exécution, jamais mise en cache dans un fichier à côté de la
base locale (ce serait reproduire exactement le défaut actuel). Hash SHA-256
de la concaténation de deux identifiants stables :

- **Windows** (plateforme cible réelle de déploiement, voir `GenieSoft-
  Windows.zip`) : `MachineGuid` (`HKLM\SOFTWARE\Microsoft\Cryptography`,
  stable tant que Windows n'est pas réinstallé) + numéro de série du volume
  système (`GetVolumeInformation` sur `C:\`).
- **Linux/macOS** (environnement de développement/tests, pas la cible de
  déploiement) : repli sur `/etc/machine-id` (Linux) ou l'UUID matériel
  `ioreg` (macOS) ; si indisponible, repli sur un GUID généré une fois et
  mis en cache (même mécanisme que l'`Appareil.Id` actuel) — pas de vraie
  protection sur ces plateformes, acceptable puisqu'elles ne sont pas la
  cible commerciale.

Non infalsifiable (un utilisateur déterminé peut modifier son registre),
mais élimine le cas trivial visé : copier un dossier d'installation sur un
autre PC.

## Modèle de données

### `Appareil` (`GenieSoft.Domain.Entities.Appareil`, étendu)

Nouveaux champs :
- `EmpreinteMaterielle` (`string?`, `HasMaxLength(128)`) — hash hex SHA-256,
  nullable pour les appareils déjà enregistrés avant ce chantier (mis à jour
  au prochain contact).
- `StatutLicence` (nouvel enum `StatutLicenceAppareil { EnAttente, Autorise,
  Refuse }`, défaut `EnAttente` à la création).
- `DateDebutAttente` (`DateTime?`) — horodatage du dernier passage à
  `EnAttente` (création OU détection d'empreinte différente) ; sert de
  référence au délai de grâce. `null` uniquement pour les lignes déjà
  existantes avant ce chantier, traitées comme "jamais en attente" (voir
  migration de rattrapage ci-dessous).
- `DateValidation` (`DateTime?`) — horodatage de la dernière validation/refus
  par l'opérateur, traçabilité uniquement.

Nouvelle méthode Domain :
```csharp
public void EnregistrerContact(string empreinteMaterielle, DateTime maintenant)
{
    if (EmpreinteMaterielle is not null && EmpreinteMaterielle != empreinteMaterielle)
    {
        StatutLicence = StatutLicenceAppareil.EnAttente;
        DateDebutAttente = maintenant;
    }
    EmpreinteMaterielle = empreinteMaterielle;
    MarquerModifie(maintenant);
}

public void Valider(DateTime maintenant)
{
    StatutLicence = StatutLicenceAppareil.Autorise;
    DateValidation = maintenant;
    MarquerModifie(maintenant);
}

public void Refuser(DateTime maintenant)
{
    StatutLicence = StatutLicenceAppareil.Refuse;
    DateValidation = maintenant;
    MarquerModifie(maintenant);
}
```

Règle de blocage (évaluée côté Api, jamais côté client seul) :
```csharp
public bool EstBloque(DateTime maintenant, TimeSpan delaiDeGrace) => StatutLicence switch
{
    StatutLicenceAppareil.Refuse => true,
    StatutLicenceAppareil.EnAttente => DateDebutAttente is { } debut && maintenant - debut > delaiDeGrace,
    StatutLicenceAppareil.Autorise => false,
    _ => false,
};
```
**Délai de grâce : 72 heures.** Choisi pour couvrir un week-end/jours fériés
sans bloquer un établissement en plein fonctionnement avant que l'opérateur
ait pu traiter la demande.

### `Etablissement` (étendu)

- `MaxAppareils` (`int?`, nullable = illimité) — posé maintenant, jamais lu
  par la logique de blocage en V1 (voir Hors périmètre). Évite une 2e
  migration le jour où une grille tarifaire par paliers est décidée.

### Migration de rattrapage (données existantes)

Les lignes `Appareil` déjà en base (établissements déjà onboardés avant ce
chantier) reçoivent `StatutLicence = Autorise`, `DateValidation = date de la
migration`, `EmpreinteMaterielle = null` — traitées comme déjà de confiance
(elles existaient avant ce mécanisme, aucune raison de les bloquer
rétroactivement). Leur empreinte sera capturée au premier contact suivant via
`EnregistrerContact`, sans déclencher de retour à `EnAttente` (la garde
`EmpreinteMaterielle is not null` ci-dessus l'empêche explicitement).

## Flux détaillé

### 1. Enregistrement d'appareil (existant, étendu)

`CreerAppareilCommand`/`CreerAppareilHandler` (`Application/Appareils/
Commands/CreerAppareil/`), appelé à chaque cycle de synchronisation
(`MoteurSynchronisation.SynchroniserAsync`), déjà idempotent :
- Nouveau paramètre `EmpreinteMaterielle` (string, requis depuis le client
  à jour ; un ancien client non mis à jour n'en envoie pas — traité comme
  une empreinte vide, jamais comparée à `null`, voir note ci-dessous).
- Appareil inexistant → création avec `StatutLicence = EnAttente`,
  `DateDebutAttente = maintenant`.
- Appareil existant → `appareil.EnregistrerContact(empreinte, maintenant)`.
- **Retour de l'endpoint changé** : `POST /api/appareils` ne renvoie plus
  seulement le `Guid` de l'appareil, mais un petit DTO
  `EnregistrementAppareilResultatApi(Guid AppareilId, StatutLicenceApi
  Statut, DateTime? BloqueDepuisLe)` — le client en a besoin immédiatement
  après chaque enregistrement pour décider s'il continue ou s'affiche en
  bloqué, sans round-trip supplémentaire.

Note sur un ancien client non mis à jour : tant qu'aucune empreinte n'est
jamais envoyée, `EmpreinteMaterielle` reste `null` indéfiniment pour cet
appareil → `EnregistrerContact` ne déclenche jamais de retour à `EnAttente`
(garde sur `is not null`) → aucune régression pour un poste qui n'a pas
encore mis à jour son client. Un appareil ainsi "jamais empreinté" reste au
statut qu'il avait (généralement `Autorise` via la migration de rattrapage).

### 2. Détection d'une copie

Un appareil déjà connu qui se présente un jour avec une empreinte
**différente** de celle stockée (hors premier contact, voir note ci-dessus)
repasse en `EnAttente` avec un nouveau délai de grâce — que ce soit une
copie du dossier d'installation sur un autre PC, ou un changement matériel
légitime (disque remplacé). Les deux cas méritent la même chose : un nouveau
regard de l'opérateur, pas un blocage immédiat ni un passage silencieux.

### 3. Validation par l'opérateur (dashboard de contrôle)

Nouvel endpoint sur `GenieSoft.Api`, même patron que `AmorcageController` :

```
PUT /api/appareils/{id}/statut-licence
Header: X-Cle-Dashboard-Appareils: <secret dédié>
Corps: { "Statut": "Autorise" | "Refuse" }
```

- `[AllowAnonymous]` + `[EnableRateLimiting("dashboard-appareils")]`,
  comparaison à temps constant de la clé (`CryptographicOperations.
  FixedTimeEquals`, copié du patron `AmorcageController`), jamais appelé
  depuis le navigateur.
- Log `LogWarning` à chaque validation/refus (même raisonnement que
  l'amorçage : une activité inhabituelle ici doit se voir vite).
- Nouvelle commande `ChangerStatutLicenceAppareilCommand`/`Handler`
  (`Application/Appareils/Commands/ChangerStatutLicenceAppareil/`), appelle
  `appareil.Valider(maintenant)` ou `appareil.Refuser(maintenant)` selon le
  corps de la requête.

Dashboard (`dashboard-controle/DashboardControle.Web`) :
- `ServiceLectureDashboard.ObtenirAppareilsAsync` étendu pour lire aussi
  `statut_licence`/`date_debut_attente` (toujours via le rôle
  `dashboard_lecture`, lecture seule — aucun changement à cette isolation).
- Nouveau `ServiceRelaisValidationAppareil` (même forme que
  `ServiceRelaisAmorcage.cs`) pour l'appel serveur à serveur ci-dessus.
- Page Établissement : les appareils en `EnAttente` sont mis en évidence,
  avec deux boutons "Autoriser"/"Refuser" qui appellent ce relais.

### 4. Application du blocage côté client

Après chaque appel à `POST /api/appareils` (donc à chaque cycle de synchro
et une fois au démarrage, si en ligne) :
- Le client met à jour localement (`ParametreLocal`, déjà utilisé pour ce
  type d'état) : `DerniereConfirmationLicenceStatut` (Autorise/EnAttente/
  Refuse) et `DerniereConfirmationLicenceDate = maintenant`.
- Si la réponse indique un blocage (`BloqueDepuisLe` non nul) → le client
  affiche un écran dédié "Poste non autorisé — contactez le support" à la
  place de l'écran principal (même mécanisme de remplacement que l'écran de
  connexion qui gate déjà l'accès à `MainViewModel`), avant toute autre
  action.

### 5. Tolérance hors-ligne

Au démarrage, si le client ne peut pas contacter l'Api (pas de réseau) :
- Il relit `DerniereConfirmationLicenceStatut`/`Date` en local.
- Si le dernier statut connu était `Autorise` ET que
  `maintenant - DerniereConfirmationLicenceDate < 14 jours` → démarrage
  normal, aucune interruption (cohérent avec le reste de l'app hors-ligne).
- Sinon (jamais confirmé en ligne, dernier statut autre qu'`Autorise`, ou
  délai de 14 jours dépassé sans reconnexion) → écran de blocage, avec un
  message distinct ("reconnectez ce poste à internet pour continuer")
  plutôt que "poste non autorisé" (cas différent, pas une accusation).

## Tests prioritaires

1. **Domain** (`Appareil.cs`) : `EnregistrerContact` déclenche bien le
   retour à `EnAttente` sur empreinte différente, jamais sur le premier
   contact (`EmpreinteMaterielle` initialement `null`) ; `EstBloque` pour
   chacun des 3 statuts, aux bornes du délai de grâce (71h59 vs 72h01).
2. **Application** : `CreerAppareilHandler` propage bien l'empreinte et le
   nouveau statut dans sa réponse ; `ChangerStatutLicenceAppareilHandler`
   valide/refuse correctement.
3. **Api** : le nouvel endpoint refuse une clé invalide/manquante (401,
   comme l'amorçage) ; limite de débit déclenchée après N tentatives.
4. **Client** : l'écran de blocage s'affiche bien sur réponse "bloqué" ;
   le calcul de tolérance hors-ligne aux bornes (13j23h vs 14j01h) ; un
   appareil jamais empreinté ne régresse jamais vers `EnAttente`.
5. **Dashboard** : `ServiceLectureDashboard` lit bien le nouveau statut via
   `dashboard_lecture` (lecture seule, aucun changement de rôle Postgres) ;
   `ServiceRelaisValidationAppareil` envoie la bonne clé, jamais appelé
   depuis le navigateur (test déjà existant sur `ServiceRelaisAmorcage` à
   dupliquer).

## Points pour relecture avant de passer au plan d'implémentation

- Confirmer le délai de grâce de 72h (nouvel appareil) et 14 jours (hors
  ligne, appareil déjà autorisé) — valeurs choisies par défaut, à ajuster si
  besoin.
- Confirmer que les administrateurs d'établissement ne doivent JAMAIS
  pouvoir auto-valider un appareil (sinon la protection perd son sens) —
  déduit de la demande initiale, pas explicitement redemandé.
- Confirmer le nom du nouvel en-tête/clé secrète (`X-Cle-Dashboard-
  Appareils`) et son stockage (variable d'environnement séparée de
  `X-Cle-Amorcage`, même mécanisme).

## Addendum 2026-10-13 — corrections suite à la revue finale de branche

L'implémentation des 11 tâches a été relue individuellement (propre) puis
relue dans son ensemble (revue finale de branche) : l'assemblage a révélé
4 défauts critiques qui annulent une partie de la protection visée. Décisions
actées avec l'utilisateur pour les corriger, avant fusion :

### C1 + C2 — Un poste neuf ou non-admin ne doit jamais rester bloqué pour toujours

Défaut constaté : l'appareil n'était enregistré côté serveur que par la
boucle de synchronisation, qui ne démarre qu'APRÈS avoir réussi la
vérification de licence au login — un poste jamais vu par le serveur (404)
était donc traité comme "hors ligne" et bloqué sans jamais pouvoir
s'enregistrer. De plus, la lecture du statut exigeait la permission
`appareil.consulter`, dont l'attribution dépend de la configuration RBAC
propre à chaque établissement — un poste utilisé uniquement par un rôle
non-admin pouvait rester bloqué indéfiniment.

**Décision** : fusionner enregistrement et vérification de licence en un
seul appel, fait à CHAQUE connexion (pas seulement la première), accessible
à tout utilisateur authentifié de l'établissement — aucune permission
métier requise, seule la revendication `etablissement_id` du jeton JWT sert
de frontière. Ce n'est pas une action sur les données de l'établissement,
c'est une vérification du poste lui-même.

### C3 — Un administrateur d'établissement ne doit jamais pouvoir auto-valider son appareil

Défaut constaté : `Appareil` figure dans `EntitesSynchronisables`, donc
`POST /api/sync/push` (permission `synchronisation.pousser`, que
l'Administrateur possède) applique n'importe quel champ par réflexion —
y compris `StatutLicence`, `EmpreinteMaterielle`, `DateDebutAttente`,
`DateValidation` — sans liste blanche. Un établissement pouvait donc
pousser un changement positionnant son propre appareil à `Autorise`,
contournant entièrement le contrôleur dashboard-only.

**Décision** : ces champs (et `Etablissement.MaxAppareils`, pour protéger
le futur quota) deviennent des champs serveur-autoritaires, retirés
silencieusement de toute charge utile poussée par un client — même
mécanisme que le retrait déjà existant du champ `EtablissementId` usurpé.

### C4 — Deux copies actives simultanément doivent être détectées, pas juste la copie totale

Défaut constaté : `Appareil.EnregistrerContact` réinitialisait le statut
ET le délai de grâce du poste PRINCIPAL à chaque empreinte différente reçue.
Deux machines alternant leurs synchronisations sous le même `AppareilId`
(exactement le scénario de copie visé) maintenaient donc le délai de grâce
perpétuellement repoussé — l'appareil n'était jamais bloqué. Un `Refuse` de
l'opérateur était lui aussi annulé par la synchronisation suivante d'une
empreinte différente.

**Décision actée avec l'utilisateur** (option "lier l'empreinte, re-valider
si changement") : le poste principal (`EmpreinteMaterielle`/`StatutLicence`/
`DateDebutAttente`/`DateValidation`) n'est plus jamais modifié par une
empreinte différente de la sienne. Une empreinte différente alimente un
second emplacement dédié (`EmpreinteSecondaire`/`StatutSecondaire`/
`DateDebutAttenteSecondaire`/`DateValidationSecondaire`), avec son propre
cycle "en attente → délai de grâce → bloqué", évalué indépendamment par
rapport à l'empreinte de l'appelant. `Refuse` devient permanent (plus
jamais réinitialisé par une synchronisation ultérieure, sur l'un ou
l'autre emplacement). Si l'opérateur autorise l'empreinte secondaire,
elle est PROMUE : elle devient la nouvelle empreinte principale (le
système ne sait pas laquelle des deux machines est "la vraie" — il sait
seulement qu'une seule à la fois peut être liée). Limite acceptée pour V1 :
une troisième empreinte distincte simultanée n'est pas finement gérée (un
seul emplacement secondaire) ; elle est traitée comme bloquée par défaut
tant qu'aucun opérateur n'a statué.

Conséquence sur l'évaluation du blocage : `EstBloque` doit aussi se fermer
par défaut ("fail closed") si `StatutLicence = EnAttente` et
`DateDebutAttente` est `null` (cas d'une ligne `Creation` poussée sans ce
champ, maintenant de toute façon bloqué par le retrait C3 ci-dessus, mais
défendu en profondeur) — utiliser `DateCreation` comme repli.

### Importants (à corriger avant fusion, non bloquants seuls)

- Le pont de rattrapage `MarquerAjoutLicenceAppareilSiDejaPresente`
  (`GenieSoftLocalDbContext.cs`) suppose qu'une base locale ancienne où
  `etablissement.max_appareils` existe déjà porte aussi déjà les 4 colonnes
  de licence sur `appareil` — faux pour une base créée par `EnsureCreated()`
  entre l'introduction d'`Appareil` dans le modèle local (2026-09-19) et
  celle d'`Etablissement` (Etape6 de `MigrationsLocales`, 2026-09-27) :
  `appareil` y existe déjà avec son ANCIEN schéma (jamais touché par aucune
  Étape), tandis que `etablissement` vient d'être recréé FRAÎCHEMENT depuis
  le modèle courant. À rattraper colonne par colonne avant de marquer la
  migration appliquée.
- `ConnexionViewModel.VerifierLicenceAppareilAsync` ne capture que
  `AppelApiEchoueException`/`HttpRequestException`/`TaskCanceledException`
  — une exception inattendue (JSON, SQLite) remonte et casse le login de
  façon peu claire.
- `GestionnaireEmpreinteMaterielle`'s repli en mémoire génère un nouveau
  GUID à CHAQUE DÉMARRAGE du processus (pas seulement en l'absence totale
  de mécanisme stable) — pire que l'ancien `appareil-id.txt` qu'il remplace.
  Doit renvoyer une chaîne vide (déjà traitée comme "rien à faire" par
  `EnregistrerContact`) plutôt qu'une valeur aléatoire changeante.
- Tests Api manquants pour `AppareilsLicenceController` (401 clé absente/
  invalide, 429 limite de débit) — prévus par la spec, jamais écrits.
