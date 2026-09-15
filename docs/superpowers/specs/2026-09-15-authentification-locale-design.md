# Authentification locale (étape 5) — conception

**Statut** : conception validée en dialogue avec l'utilisateur (2026-09-15), en
attente de relecture avant passage à `writing-plans`.

## Contexte

Les étapes 1-4 de la feuille de route de synchronisation offline-first sont
terminées et prouvées bout-en-bout (voir
`docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md`,
section 6) : `EntiteBase` porte les 4 champs de synchro, `GenieSoft.Client.Data`
existe avec `GenieSoftLocalDbContext` (SQLite), les endpoints
`/api/sync/push`/`/api/sync/pull` existent côté serveur, et le moteur +
l'Outbox sont prouvés sur l'entité `Eleve` seule (un élève créé hors-ligne sur
un appareil arrive sur un second appareil après synchronisation).

L'étape 5 de la spec globale (`2026-09-11-synchronisation-offline-first-design.md`)
est "Auth locale (`ServiceAuthLocale`, réutilise l'algo
`AuthentifierUtilisateurHandler` contre SQLite)". En pratique, cette étape ne
peut pas être isolée : l'algorithme d'authentification lit `Utilisateur`,
`UtilisateurRole`, `Role`, `Permission` — aucune de ces tables n'existe
aujourd'hui dans `GenieSoftLocalDbContext`, qui ne contient que `Eleve`.
Officiellement, "généraliser le mécanisme à toutes les entités" est l'étape 6,
*après* l'auth locale — mais l'auth locale est irréalisable sans qu'au moins
ces 5 entités rejoignent le mécanisme de synchro en local. Cette conception
couvre donc, dans une seule étape :

1. La généralisation du mécanisme de synchro à `Eleve` + `Utilisateur` +
   `Role` + `Permission` + `UtilisateurRole` + `RolePermission` (6 tables).
2. L'authentification locale elle-même (`ServiceAuthLocale`).
3. Le rebranchement de `ConnexionViewModel` dessus.

Ce document ne couvre PAS la généralisation aux ~44 entités restantes
(étape 6, plan séparé) ni le flux UI de premier lancement d'un poste (réseau
obligatoire, pull initial, écran d'attente — différé, voir "Hors périmètre").

## Décisions validées avec l'utilisateur

1. **Périmètre élargi** : les 5 entités d'authentification rejoignent le
   mécanisme de synchro dans cette étape, pas à l'étape 6. Aucun travail
   jeté : ces 5 entités feront de toute façon partie de la généralisation
   finale.
2. **`ConnexionViewModel` est rebranché maintenant** sur `ServiceAuthLocale`,
   pas différé à l'étape 7 (câblage des 37 écrans). La connexion est l'unique
   chose qui doit marcher hors-ligne pour que le reste ait un sens — la
   brancher maintenant donne une preuve concrète, comme Eleve l'a été pour le
   moteur lui-même.
3. **Seul le mécanisme est prouvé**, pas le flux UX de premier lancement. Un
   test simule un poste déjà synchronisé une fois (comme la preuve de
   l'étape 4), puis authentifie hors-ligne dessus. La détection "base locale
   vide", le pull initial forcé au premier lancement, et l'UI qui va avec
   sont un travail séparé, différé.
4. **Le registre générique d'entités synchronisables est construit
   maintenant**, pas reporté à l'étape 6, pour éviter de refaire ce refactor
   sur ~44 entités plus tard. Alternative écartée : dupliquer le bloc
   `if (NomTable != "eleve") throw` 5 fois de plus (rapide mais jetable).

## Architecture — le registre générique d'entités synchronisables

**Le problème résolu** : `PousserChangementsHandler`/`TirerChangementsHandler`/
`MoteurSynchronisation` codent en dur `"eleve"` comme seule table acceptée
(`NotSupportedException` sinon). Il faut router 6 tables (bientôt ~50)
sans dupliquer la logique de création/lecture par entité.

**L'observation clé** : les 6 entités concernées (comme la quasi-totalité des
entités du Domain) suivent déjà la convention EF Core "constructeur privé sans
paramètre" (`private Eleve()`, `private Utilisateur()`, etc.), réservée à la
matérialisation. Cette convention permet une fabrique **vraiment générique**,
sans code de création par entité :

```csharp
// GenieSoft.Domain.Common — nouvelle méthode sur la classe existante
public static class FusionChampsHelper
{
    // ... AppliquerChangement(...) existant, inchangé ...

    public static EntiteBase CreerEtAppliquer(
        Type typeEntite, Guid id,
        IReadOnlyDictionary<string, JsonElement> champs,
        IReadOnlyDictionary<string, DateTime> horodatages)
    {
        var entite = (EntiteBase)Activator.CreateInstance(typeEntite, nonPublic: true)!;
        typeof(EntiteBase).GetProperty(nameof(EntiteBase.Id))!.SetValue(entite, id);
        AppliquerChangement(entite, champs, horodatages);
        return entite;
    }
}
```

Une entité neuve a `HorodatagesChamps = "{}"` : chaque champ entrant est donc
traité comme "jamais vu localement" par `AppliquerChangement` et appliqué —
**création et mise à jour deviennent le même chemin de code**, sans logique
séparée par entité à écrire ou maintenir.

**Le registre de types** :

```csharp
// GenieSoft.Domain.Common — nouveau
public static class EntitesSynchronisables
{
    private static readonly Dictionary<string, Type> Types = new()
    {
        ["eleve"] = typeof(Eleve),
        ["utilisateur"] = typeof(Utilisateur),
        ["role"] = typeof(Role),
        ["permission"] = typeof(Permission),
        ["utilisateur_role"] = typeof(UtilisateurRole),
        ["role_permission"] = typeof(RolePermission),
    };

    public static Type? ObtenirType(string nomTable) => Types.GetValueOrDefault(nomTable);
}
```

Seule source de vérité "quelles tables sont synchronisables" — complétée à
l'étape 6 sans toucher au reste.

**L'accès générique aux données** (nouvelle interface Domain, distincte des
repositories forts typés existants qui restent inchangés) :

```csharp
// GenieSoft.Domain.Common — nouveau
public interface IRegistreEntitesSynchronisables
{
    Task<EntiteBase?> ObtenirParIdAsync(string nomTable, Guid id, Guid etablissementId, CancellationToken ct);
    void Ajouter(string nomTable, EntiteBase entite);
}
```

Implémentée séparément par le serveur (`GenieSoftDbContext`, Infrastructure)
et le client (`GenieSoftLocalDbContext`, Client.Data), chacune via
`Set<TEntite>()` d'EF Core appelé par réflexion (`MakeGenericMethod`) à partir
du `Type` résolu par `EntitesSynchronisables.ObtenirType`. **N'existe qu'au
service du protocole de synchronisation** — `IEleveRepository`,
`IUtilisateurRepository`, etc. restent inchangés et continuent de servir le
reste de l'application normalement, sans jamais passer par ce registre.

`PousserChangementsHandler`, `TirerChangementsHandler` et
`MoteurSynchronisation` dépendent de `IRegistreEntitesSynchronisables` +
`EntitesSynchronisables` + `FusionChampsHelper.CreerEtAppliquer` au lieu du
`if (NomTable != "eleve")` actuel — un seul chemin pour les 6 tables.

## `ServiceAuthLocale` et la session

**Bug trouvé en concevant, à corriger avant de brancher quoi que ce soit** :
`SessionUtilisateur.EstConnecte` vaut aujourd'hui `Jeton is not null` — l'état
"connecté" est défini par la présence d'un JWT. Une session locale n'a pas de
JWT (spec : "pas de JWT... le JWT n'est demandé au serveur que lorsque le
moteur de synchronisation en a besoin"). Sans correction, tous les écrans qui
vérifient `SessionUtilisateur.EstConnecte` (Élèves, Classes, Enseignants...)
considéreraient l'utilisateur comme déconnecté après une connexion locale
réussie.

**Correction** : `EstConnecte` devient `UtilisateurId is not null`. `Jeton`
reste utilisable pour la connexion en ligne existante (Phase I, inchangée) et
vaut `null` pour une session locale.

**Démènagement de deux interfaces** : `IPasswordHasher` et
`IDateTimeProvider` vivent aujourd'hui dans
`GenieSoft.Application.Common.Interfaces`. Le client ne doit pas référencer
`GenieSoft.Application` (toute la pile MediatR/CQRS n'a rien à faire côté
client) pour deux interfaces sans rapport avec les commandes. Elles
déménagent vers `GenieSoft.Domain.Interfaces`, aux côtés d'`IUnitOfWork`,
`IEleveRepository`, etc. — refactor mécanique, usings à corriger dans
`AuthentifierUtilisateurHandler.cs`, `PasswordHasher.cs`,
`SystemDateTimeProvider.cs`, `DependencyInjection.cs`, et les tests qui les
mockent (au moins `PousserChangementsHandlerTests.cs`). Aucun changement de
comportement.

**`ServiceAuthLocale`** (nouveau, `GenieSoft.Client.Data`) implémente
`IServiceAuthentification` (l'interface posée par l'interface-seam) et
reproduit l'algorithme d'`AuthentifierUtilisateurHandler` à l'identique :
recherche par nom d'utilisateur + établissement, vérification verrouillage,
vérification compte actif, vérification du hash, enregistrement des
tentatives échouées/réussies, résolution rôles → permissions. Seule
différence : pas de génération de JWT, et `SessionUtilisateur.Ouvrir(jeton:
null, utilisateurId, nomComplet, permissions)` à la place.

Dépend des **mêmes interfaces Domain** qu'`AuthentifierUtilisateurHandler` —
`IUtilisateurRepository`, `IUtilisateurRoleRepository`, `IPermissionRepository`,
`IPasswordHasher`, `IDateTimeProvider`, `IUnitOfWork` — aucune nouvelle
interface pour la logique métier elle-même.

**Implémentations locales** (`GenieSoft.Client.Data`), miroirs directs des
implémentations serveur (`EfUtilisateurRepository`, `EfUnitOfWork`,
`PasswordHasher`) contre `GenieSoftLocalDbContext` au lieu de
`GenieSoftDbContext` :
- `LocalUtilisateurRepository : IUtilisateurRepository`
- `LocalUtilisateurRoleRepository : IUtilisateurRoleRepository`
- `LocalPermissionRepository : IPermissionRepository`
- `LocalUnitOfWork : IUnitOfWork`
- `LocalPasswordHasher : IPasswordHasher` (même package
  `Microsoft.Extensions.Identity.Core` que côté serveur — garantit que les
  hash restent vérifiables des deux côtés, aucune divergence d'algorithme
  possible)
- `LocalDateTimeProvider : IDateTimeProvider` (`DateTime.UtcNow`)

## Migrations et configurations partagées

Une seule migration serveur (`GeneraliserSynchronisationAuthentification`)
ajoute les 4 colonnes de synchro (`est_supprime`, `supprime_le`,
`supprime_par_id`, `horodatages_champs`) sur `utilisateur`, `role`,
`permission`, `utilisateur_role`, `role_permission` — même patron que la
migration `AjoutColonnesSynchronisationEleve` de l'étape 1. `GenieSoftDbContext`
retire ces 5 tables de sa liste "à ignorer" (introduite à l'étape 1
spécifiquement parce qu'`Eleve` était seule concernée).

Les 5 configurations EF existantes (`UtilisateurConfiguration`,
`RoleConfiguration`, `PermissionConfiguration`, `UtilisateurRoleConfiguration`,
`RolePermissionConfiguration`) déménagent de `GenieSoft.Infrastructure` vers
`GenieSoft.Persistence.Commun` — même décision que `EleveConfiguration` à
l'étape 1 — pour être réutilisables telles quelles par
`GenieSoftLocalDbContext`, qui gagne les 5 `DbSet` correspondants.

## Chemin de la base locale

Aucune convention n'existe encore pour "où vit le fichier SQLite de ce
poste" (les preuves de l'étape 4 utilisaient des fichiers temporaires
jetables). Convention retenue : `geniesoft-local.db`, à côté de
`client.settings.json` (`AppContext.BaseDirectory`) — même logique "propre à
ce poste", jamais commité (vit dans `bin/`, déjà git-ignoré dans son
ensemble).

## Rebranchement de `ConnexionViewModel`

`ConnexionViewModel` prend aujourd'hui `IServiceAuthentification` en
paramètre de constructeur, avec un constructeur parameterless
`: this(new ServiceAuthentification())`. Ce constructeur parameterless
devient `: this(new ServiceAuthLocale(...))`, `ServiceAuthLocale`
construisant lui-même ses dépendances locales (aucun conteneur d'injection de
dépendances n'existe dans l'application Avalonia — chaque `Service*`
parameterless construit déjà ses propres dépendances, `ServiceAuthLocale`
suit la même convention).

## Contraintes globales

1. Nommage français partout, cohérent avec l'existant.
2. TDD strict sur tout ce qui touche `EntitesSynchronisables`,
   `FusionChampsHelper.CreerEtAppliquer`, `IRegistreEntitesSynchronisables`,
   ses implémentations, et `ServiceAuthLocale` — logique métier/protocole,
   pas de la transcription visuelle.
3. Aucune régression sur les 8 écrans déjà câblés en HTTP réel (Phase I) ni
   sur le moteur de synchronisation prouvé sur `Eleve` (étapes 1-4).
4. Les repositories forts typés existants (`IEleveRepository`,
   `IUtilisateurRepository`, etc.) ne sont jamais remplacés par le registre
   générique — celui-ci sert exclusivement le protocole de synchronisation.

## Hors périmètre (explicitement différé)

- Le flux UI de premier lancement d'un poste (détection base locale vide,
  réseau obligatoire, pull initial forcé, écran d'attente).
- La généralisation aux ~44 entités restantes (étape 6) — le registre
  générique construit ici les accueillera sans changement de conception,
  juste des entrées supplémentaires dans `EntitesSynchronisables` et des
  migrations par entité.
- Toute politique de déconnexion automatique après expiration d'une session
  locale (aucune expiration n'existe côté serveur non plus aujourd'hui pour
  une session hors-ligne).

## Auto-relecture

- **Lacunes** : aucune section du dialogue de conception n'est restée sans
  décision explicite (périmètre, rebranchement de ConnexionViewModel,
  profondeur de la preuve, registre générique vs duplication — les 4
  décisions validées couvrent tout ce qui a été discuté).
- **Cohérence interne** : le registre générique (`IRegistreEntitesSynchronisables`)
  est utilisé UNIQUEMENT par le protocole de synchronisation, jamais par
  `ServiceAuthLocale` (qui utilise les repositories forts typés existants) —
  vérifié, aucune contradiction entre les deux mécanismes décrits.
- **Portée** : ce document couvre la généralisation à 6 tables + l'auth
  locale ; il ne couvre PAS le détail entité-par-entité de la généralisation
  complète (~44 entités restantes, étape 6) ni le flux de premier lancement
  — c'est le niveau de détail attendu d'une conception, pas d'un plan
  d'implémentation.
- **Ambiguïté** : le choix "usine générique dès maintenant" vs "duplication
  par entité, généricité reportée à l'étape 6" était le point le plus
  susceptible d'interprétation double — tranché explicitement avec
  l'utilisateur (usine générique), avec le compromis alternatif documenté et
  écarté.
