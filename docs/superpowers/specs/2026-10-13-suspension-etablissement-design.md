# Suspension d'un établissement — couper l'accès à l'Api depuis le dashboard

## Contexte

Le dashboard de contrôle (`dashboard-controle/`) affiche la liste des
établissements et, depuis le chantier licence-appareil, permet de
valider/refuser un appareil détecté. Il manque l'action la plus basique
pour gérer un client qui ne paie plus ou qui abuse du service : couper son
accès à l'Api depuis le dashboard, sans toucher à son compte JWT (qui reste
géré normalement côté établissement). C'était explicitement hors périmètre
de la V1 du dashboard (lecture seule + validation d'appareil uniquement) —
ce chantier l'ajoute.

## Décisions actées avec l'utilisateur

1. **Portée de la suspension** : coupe TOUT accès à l'Api (équivalent à
   désactiver l'abonnement), pas seulement les nouvelles connexions.
   Réversible (bouton "Réactiver").
2. **Expérience client** : un écran dédié "Établissement suspendu"
   (même principe que l'écran "poste non autorisé" déjà existant pour la
   licence appareil), affichant le motif.
3. **Session déjà ouverte** : vérifiée seulement à la PROCHAINE connexion
   (émission d'un nouveau jeton JWT) — même simplification architecturale
   que la licence appareil, pour la même raison : ne jamais faire porter un
   blocage par la boucle de synchronisation best-effort
   (`MoteurSynchronisation`), qui ne doit jamais être rendue bloquante. Un
   jeton déjà émis avant la suspension continue de fonctionner jusqu'à sa
   propre expiration ou la prochaine reconnexion explicite.
4. **Motif** : obligatoire à la suspension (texte libre, ex. "impayé"),
   affiché dans le dashboard et sur l'écran client.

## Architecture

**Point de contrôle unique : l'émission du jeton JWT**
(`AuthentifierUtilisateurHandler`). C'est le seul endroit où un utilisateur
obtient un accès à l'Api ; bloquer là suffit à satisfaire la décision 1
compte tenu de la décision 3 — aucune modification du pipeline
push/pull/sync générique, aucun middleware global supplémentaire.

`Etablissement` (Domain) gagne trois champs et deux méthodes :

```csharp
public bool EstSuspendu { get; private set; }
public string? MotifSuspension { get; private set; }
public DateTime? DateSuspension { get; private set; }

public void Suspendre(string motif, DateTime maintenant)
{
    if (string.IsNullOrWhiteSpace(motif))
        throw new DomainException("Le motif de suspension est obligatoire.");
    Garde.Longueur(motif, 500, "Le motif de suspension");

    EstSuspendu = true;
    MotifSuspension = motif;
    DateSuspension = maintenant;
    Version++;
    MarquerModifie(maintenant);
}

public void Reactiver(DateTime maintenant)
{
    EstSuspendu = false;
    MotifSuspension = null;
    DateSuspension = null;
    Version++;
    MarquerModifie(maintenant);
}
```

`AuthentifierUtilisateurHandler` charge l'`Etablissement` (via
`IEtablissementRepository.ObtenirParIdAsync`, déjà existant — nouvelle
dépendance au constructeur) et vérifie `EstSuspendu` **avant** la
vérification du mot de passe, exactement à la même position que la
vérification `!utilisateur.Actif` (même raisonnement : un compte/
établissement désactivé ne doit jamais fuiter si le mot de passe était
correct ou non). Lève une nouvelle `EtablissementSuspenduException(string
motif)`.

`GestionnaireExceptionsGlobalMiddleware` mappe cette exception vers
**403 Forbidden**, message `$"Établissement suspendu : {motif}"` — même
patron que `CompteDesactiveException` → 403 "Compte désactivé.", juste
avec le motif injecté dans le message pour que le client n'ait besoin
d'aucun DTO spécial (il affiche directement le texte du champ `erreur` de
la réponse JSON, déjà lu aujourd'hui par `LireMessageErreurAsync` côté
client pour fabriquer une `AppelApiEchoueException`).

**Validation/réactivation — exclusivement dashboard-vers-Api, clé
secrète dédiée NOUVELLE** (jamais le compte JWT de l'établissement
lui-même, et jamais la clé `X-Cle-Dashboard-Appareils` déjà utilisée pour
la licence appareil — cloisonnement du risque si une clé fuite, même
principe déjà appliqué entre `X-Cle-Amorcage` et `X-Cle-Dashboard-
Appareils`). Nouveau contrôleur `EtablissementsSuspensionController`,
même patron exact que `AppareilsLicenceController` : `[AllowAnonymous]` +
`[EnableRateLimiting(...)]`, comparaison à temps constant, `LogWarning`
sur toute tentative (réussie ou non).

```
PUT api/etablissements/{id:guid}/suspension
Header: X-Cle-Dashboard-Etablissements
Body: { "Suspendu": true, "Motif": "impayé" }   // ou { "Suspendu": false }
→ 204 si la clé est correcte, 401 sinon, 429 si limite de débit dépassée.
```

**Client desktop** : nouveau
`EtablissementSuspenduViewModel`/`EtablissementSuspenduView` (clone
structurel de `AppareilBloqueViewModel`/`AppareilBloqueView`, affichant le
motif reçu). `ConnexionViewModel.SeConnecter` distingue cette erreur 403
(texte commençant par "Établissement suspendu :") de l'échec de connexion
générique déjà géré, et route vers ce nouvel écran au lieu du message
d'erreur de connexion habituel. `MainViewModel` gagne une entrée de
navigation `"etablissement-suspendu"`, même mécanique que
`"appareil-bloque"`.

**Dashboard de contrôle** : `ServiceLectureDashboard` lit `est_suspendu`/
`motif_suspension`/`date_suspension` (déjà couvert par le `GRANT SELECT`
table-level existant du rôle `dashboard_lecture`, aucune migration SQL
supplémentaire pour ce rôle). Nouveau `ServiceRelaisSuspensionEtablissement`
(clone de `ServiceRelaisValidationAppareil`) appelle l'endpoint ci-dessus.
Page établissement : badge "Suspendu" + bouton "Réactiver" si
`EstSuspendu`, sinon un bouton "Suspendre" ouvrant un petit formulaire
avec le champ motif obligatoire (validation côté page : motif non vide
avant envoi, en plus de la validation Domain côté serveur).

## Modèle de données

Nouvelle migration `AjoutSuspensionEtablissement` — **générée deux fois**
(`GenieSoft.Infrastructure` pour Postgres, `GenieSoft.Client.Data` pour
SQLite), colonnes sur `etablissement` :
- `est_suspendu` BOOLEAN NOT NULL DEFAULT false
- `motif_suspension` TEXT NULL (longueur max 500)
- `date_suspension` TIMESTAMP NULL

Aucune valeur par défaut problématique à gérer (toutes les lignes
existantes sont `est_suspendu = false`, cohérent avec la valeur par défaut
du type `bool` et avec `Etablissement.Reactiver()`), donc pas de backfill
nécessaire.

**Pont de compatibilité des anciennes bases SQLite**
(`GenieSoftLocalDbContext.cs`/`MigrationsLocales.cs`) : `etablissement`
est déjà créée par `Etape6` de `MigrationsLocales` via `CreerTableSiAbsente`
depuis le modèle COURANT — donc une base assez ancienne pour passer par ce
pont aura déjà `est_suspendu`/`motif_suspension`/`date_suspension` dès sa
création par Etape6, avant même d'atteindre cette nouvelle migration. Même
risque que RAPPORT.md §90/les deux bugs déjà corrigés pendant le chantier
licence-appareil (`MarquerAjoutLicenceAppareilSiDejaPresente` et son
analogue pour l'empreinte secondaire) : il faut un garde analogue
(`MarquerAjoutSuspensionEtablissementSiDejaPresente`), vérifié colonne par
colonne via `pragma_table_info`, avant de marquer la migration appliquée —
à écrire en s'inspirant directement du code déjà corrigé pour
`AjoutEmpreinteSecondaireAppareil` (devenu inconditionnel : patcher
toujours, marquer toujours appliqué, puisque `etablissement` est garantie
présente à ce point de `MigrerOuCreer`).

## Gestion des erreurs

- Motif vide ou absent à la suspension → rejeté côté Domain
  (`DomainException`, 400) ET côté page dashboard (validation avant envoi,
  pour un retour immédiat sans aller-retour serveur).
- Clé `X-Cle-Dashboard-Etablissements` absente/invalide → 401, journalisé
  en `LogWarning` avec l'adresse IP, même patron que l'amorçage et la
  licence appareil.
- Un établissement déjà suspendu qui se fait "suspendre" à nouveau (motif
  différent) : `Suspendre` ré-écrase simplement le motif et la date — pas
  d'erreur, cohérent avec `Valider`/`Refuser` sur `Appareil` qui n'ont
  jamais non plus de garde "déjà dans cet état".
- Côté client, toute erreur Api inattendue pendant `SeConnecter` qui n'est
  PAS un 403 "Établissement suspendu" continue de suivre le chemin
  d'erreur de connexion déjà existant — pas de nouveau comportement pour
  les autres cas.

## Tests prioritaires

1. **Domain** : `Suspendre`/`Reactiver` — motif obligatoire, longueur
   max, l'état se pose/s'efface correctement, `Version` incrémenté.
2. **Application** : `AuthentifierUtilisateurHandler` — un établissement
   `EstSuspendu` lève `EtablissementSuspenduException` AVANT la
   vérification du mot de passe (donc même avec un mauvais mot de passe,
   c'est bien cette exception qui sort, pas `IdentifiantsInvalidesException`
   — comportement à choisir explicitement en implémentant : voir note
   ci-dessous) ; un établissement non suspendu authentifie normalement
   (pas de régression).
3. **Api** : `EtablissementsSuspensionController` — 401 clé absente/
   invalide, 429 limite de débit, 204 avec la bonne clé (même gabarit que
   `AppareilsLicenceControllerTests`/`AmorcageLimitationDebitTests`) ;
   `GestionnaireExceptionsGlobalMiddleware` traduit bien l'exception en
   403 avec le motif dans le message.
4. **Client** : l'écran dédié s'affiche bien sur une 403 "Établissement
   suspendu" ; toute autre erreur de connexion continue de suivre le
   chemin existant (pas de régression sur `ConnexionViewModelTests`
   déjà en place).
5. **Dashboard** : `ServiceLectureDashboard` lit bien les 3 nouvelles
   colonnes ; `ServiceRelaisSuspensionEtablissement` envoie la bonne clé,
   jamais appelé depuis le navigateur (test dupliqué du gabarit déjà
   existant pour les appareils).

## Décision déjà tranchée : ordre de vérification à l'authentification

La vérification `EstSuspendu` se place AVANT le mot de passe, par symétrie
avec `!Actif` (déjà le cas aujourd'hui). Conséquence acceptée : un
établissement suspendu obtient TOUJOURS "Établissement suspendu : {motif}"
en réponse de connexion, même avec un mauvais mot de passe — ce qui révèle
(comme `!Actif` le fait déjà) que le nom d'utilisateur existe. C'est le
compromis déjà accepté par le code existant pour `CompteDesactiveException` ;
ce chantier ne fait qu'étendre le même compromis à l'établissement entier.
Pas une régression de sécurité nouvelle — à documenter dans le plan pour
que l'implémenteur ne s'interroge pas en le découvrant, pas à retrancher.
