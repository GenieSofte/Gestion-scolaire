# Journalisation des écritures serveur — conception

**Statut** : conception validée en dialogue avec l'utilisateur (2026-09-16), en
attente de relecture avant passage à `writing-plans`.

## Contexte

C'est le premier des trois sous-projets qui composent l'étape 6 de la
feuille de route de synchronisation offline-first (voir
`docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md`,
sections 3 et 6bis), les deux autres étant "généraliser le registre aux ~44
entités restantes" et "brancher les 37 ViewModels sur des repositories
locaux" — traités séparément, dans cet ordre, chacun avec son propre cycle
spec → plan → implémentation.

**Le trou identifié à l'étape 5** : seul `PousserChangementsHandler` (le
handler qui traite une poussée `POST /api/sync/push` venant d'un client)
écrit des lignes dans `ChangementServeur`, le journal append-only que
`TirerChangementsHandler` lit pour répondre à `GET /api/sync/pull`. Tout
handler Application qui crée ou modifie directement une entité
synchronisable via `GenieSoftDbContext` — `AmorcerEtablissementHandler`
(créé le premier utilisateur admin d'un établissement), `CreerUtilisateurHandler`,
`ChangerStatutEleveHandler`, etc. — ne journalise rien. Un utilisateur créé
côté serveur n'est donc **structurellement jamais synchronisable** vers un
poste client, ce qui rend l'authentification locale de l'étape 5 inutilisable
en pratique pour tout utilisateur qui n'a pas été créé hors-ligne au
préalable sur ce même poste.

## Décision validée : mécanisme de journalisation

**Un intercepteur EF Core générique** (`JournalisationServeurInterceptor`,
`GenieSoft.Infrastructure`), sur le même principe que
`HorodatageChampsInterceptor` (déjà en place, `GenieSoft.Persistence.Commun`) :
il s'exécute à chaque `SavingChanges`/`SavingChangesAsync` de
`GenieSoftDbContext`, inspecte le `ChangeTracker`, et journalise
automatiquement toute écriture pertinente — sans qu'aucun handler, existant
ou futur, n'ait à s'en préoccuper. Alternative écartée : faire appeler
explicitement `IChangementServeurRepository.Ajouter(...)` par chaque
handler — rejetée parce qu'un futur handler qui l'oublie recrée exactement
le même trou, silencieusement.

## Portée : quelles entités sont journalisées

**Uniquement les sous-types d'`EntiteEtablissement`** (aujourd'hui : `Eleve`,
`Utilisateur`, `UtilisateurRole`) qui sont aussi listés dans
`EntitesSynchronisables`. `ChangementServeur.EtablissementId` est une colonne
obligatoire — or `Permission` n'a pas d'établissement du tout, et
`Role`/`RolePermission` l'ont nullable (lignes système partagées). Ces trois
entités n'ont d'ailleurs pas besoin de ce mécanisme : elles sont déjà semées
identiquement sur le serveur ET sur chaque nouvelle base locale via
`HasData` (les mêmes configurations EF, partagées dans
`GenieSoft.Persistence.Commun`). Cette portée est cohérente avec la
vérification de cloisonnement multi-tenant déjà ajoutée à
`PousserChangementsHandler` lors de la revue finale de l'étape 5 (même
distinction : `EntiteEtablissement` avec établissement obligatoire vs
entités système).

## `JournalisationServeurInterceptor` — comportement détaillé

```csharp
namespace GenieSoft.Infrastructure.Persistence;

public sealed class JournalisationServeurInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Journaliser(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Journaliser(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void Journaliser(DbContext? contexte)
    {
        if (contexte is null)
        {
            return;
        }

        var maintenant = DateTime.UtcNow;
        var dejaJournalises = contexte.ChangeTracker.Entries<ChangementServeur>()
            .Where(e => e.State == EntityState.Added)
            .Select(e => (e.Entity.EtablissementId, e.Entity.NomTable, e.Entity.EnregistrementId))
            .ToHashSet();

        foreach (var entree in contexte.ChangeTracker.Entries<EntiteEtablissement>().ToList())
        {
            if (entree.State is not (EntityState.Added or EntityState.Modified))
            {
                continue;
            }

            var nomTable = entree.Entity.GetType().Name.ToLowerInvariant();
            if (EntitesSynchronisables.ObtenirType(nomTable) is null)
            {
                continue;
            }

            var cle = (entree.Entity.EtablissementId, nomTable, entree.Entity.Id);
            if (dejaJournalises.Contains(cle))
            {
                continue;
            }

            var typeOperation = entree.State == EntityState.Added ? "Creation" : "Modification";
            contexte.Add(new ChangementServeur(
                entree.Entity.EtablissementId, nomTable, entree.Entity.Id, typeOperation,
                Guid.NewGuid(), maintenant));
        }
    }
}
```

**Comment ça évite le doublon avec `PousserChangementsHandler`** (le point
le plus délicat de cette conception, creusé pendant le brainstorming) :
`PousserChangementsHandler` journalise déjà explicitement chaque changement
poussé, avec le VRAI `IdChangementClient` du client — indispensable pour la
déduplication en cas de re-poussée réseau
(`ExisteAvecIdChangementClientAsync`), et qu'un intercepteur générique ne
peut pas deviner puisqu'un seul `SaveChanges` peut regrouper plusieurs
changements poussés, chacun avec son propre `IdChangementClient`. Plutôt
qu'un mécanisme de suspension ad-hoc (un signal ambient que le handler
positionnerait avant `SaveChanges`), l'intercepteur **relit simplement le
`ChangeTracker` pour les lignes `ChangementServeur` déjà ajoutées dans le
MÊME `SaveChanges`** (celles que `PousserChangementsHandler` vient d'ajouter
via `_changementsServeur.Ajouter(...)` avant d'appeler
`_uow.EnregistrerAsync(ct)`) : si une ligne existe déjà pour
`(EtablissementId, NomTable, EnregistrementId)`, l'intercepteur ne journalise
pas une seconde fois. Aucune nouvelle interface, aucun état ambient — la
seule source de vérité est le `ChangeTracker` que l'intercepteur inspecte
déjà.

**Ordre d'enregistrement** : aucune dépendance avec `HorodatageChampsInterceptor`
(celui-ci alimente `HorodatagesChamps`, que ce nouvel intercepteur n'utilise
pas) — l'ordre des deux dans `.AddInterceptors(...)` n'a pas d'importance.

## Câblage (`DependencyInjection.cs`)

```csharp
services.AddDbContext<GenieSoftDbContext>(options => options
    .UseNpgsql(chaineConnexion)
    .AddInterceptors(new HorodatageChampsInterceptor(), new JournalisationServeurInterceptor()));
```

Un seul ajout à la liste existante d'intercepteurs — aucun autre changement
à `DependencyInjection.cs`.

## Tests

1. **Test Infrastructure ciblé** (`tests/GenieSoft.Infrastructure.Tests`,
   patron `[Collection("PostgreSql")]`/`PostgreSqlFixture` déjà utilisé
   partout dans ce projet) : ajouter un `Utilisateur` directement via
   `GenieSoftDbContext.Utilisateurs.Add(...)` (imitant ce que fait
   `AmorcerEtablissementHandler`) et `SaveChangesAsync`, puis vérifier
   qu'une ligne `ChangementServeur` correspondante existe.
2. **Test de non-régression** (`tests/GenieSoft.Application.Tests/Synchronisation/PousserChangementsHandlerTests.cs`) :
   vérifier qu'un changement poussé ne produit toujours qu'**une seule**
   ligne `ChangementServeur` (pas de doublon introduit par le nouvel
   intercepteur) — ce test nécessite un vrai `GenieSoftDbContext` (donc la
   fixture Postgres), pas les mocks actuels de ce fichier ; à écrire comme
   un test séparé, orienté intégration, plutôt que d'adapter les tests Moq
   existants.
3. **Preuve bout-en-bout** (extension de
   `SynchronisationBoutEnBoutTests.cs`, même patron que l'étape 5) : créer
   un établissement + un utilisateur via l'endpoint d'amorçage réel
   (`/api/amorcage/etablissement`, donc côté serveur, sans passer par le
   moteur de synchro client), puis faire synchroniser un appareil et
   vérifier qu'il reçoit cet utilisateur — la preuve concrète que le trou
   de l'étape 5 est comblé. C'est exactement le test que l'étape 5 avait dû
   remplacer par une approche push/pull faute de ce mécanisme (voir le
   ledger de l'étape 5) ; il redevient possible ici.

## Contraintes globales

1. Nommage français partout, cohérent avec l'existant.
2. TDD strict — logique de protocole, pas de transcription visuelle.
3. Aucune régression sur les suites existantes (`Application.Tests`,
   `Infrastructure.Tests`, `Api.Tests`, `Client.Data.Tests` — en particulier
   les deux faits bout-en-bout déjà en place, `Eleve` et `Utilisateur`).
4. Ne touche à rien côté client (`GenieSoft.Client.Data`,
   `OutboxSaveChangesInterceptor`) — ce sous-projet est strictement
   serveur.

## Hors périmètre (explicitement différé)

- Étendre la journalisation à `Permission`/`Role`/`RolePermission` — pas de
  besoin métier identifié, ces entités restent synchronisées uniquement via
  les seeds partagés (voir section "Portée" ci-dessus).
- Les deux autres sous-projets de l'étape 6 (généralisation du registre aux
  ~44 entités restantes, branchement des 37 ViewModels) — traités séparément.

## Auto-relecture

- **Lacunes** : le point le plus délicat (éviter le double-journal avec
  `PousserChangementsHandler`) a été creusé explicitement pendant le
  brainstorming et résolu sans nouvelle abstraction — aucune zone du
  dialogue n'est restée sans décision.
- **Cohérence interne** : la portée (sous-types d'`EntiteEtablissement`
  uniquement) est cohérente avec la vérification de cloisonnement
  multi-tenant déjà en place dans `PousserChangementsHandler` — même
  distinction, même raisonnement, pas de contradiction.
- **Portée** : ce document couvre uniquement la journalisation des
  écritures serveur ; il ne couvre pas la généralisation du registre ni le
  branchement des ViewModels — chacun aura sa propre spec.
- **Ambiguïté** : le choix du mécanisme anti-doublon (relecture du
  `ChangeTracker` vs signal de suspension ambient) était le point le plus
  susceptible d'interprétation double — tranché en faveur de la relecture
  du `ChangeTracker`, plus simple et sans nouvelle abstraction inter-couches.
