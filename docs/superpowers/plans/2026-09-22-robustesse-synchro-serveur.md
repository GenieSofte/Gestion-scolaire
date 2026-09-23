# Robustesse de la synchro, de la base locale et du serveur — Plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Un enregistrement refusé ne bloque plus jamais un appareil ; la base locale sait évoluer ; le serveur sait changer/réinitialiser un mot de passe et journaliser ce qui compte ; toutes les entités appliquent les limites que PostgreSQL leur impose.

**Architecture:** voir la spec. Isolation par élément au push (mode `VersionProtocole = 2`, anciens clients inchangés) + quarantaine côté client après 3 tentatives + versions de schéma SQLite (`PRAGMA user_version`, étapes idempotentes) + curseur/identifiant d'appareil protégés + gardes de longueur + mot de passe + audit.

**Spec:** `docs/superpowers/specs/2026-09-22-robustesse-synchro-serveur-design.md` (à lire en premier : elle porte les raisons de chaque choix ; ce plan ne les répète pas).

## Global Constraints

- Nommage français partout (classes, méthodes, variables, messages). Un commit par tâche. TDD pour toute logique.
- **Frontière du projet client (règle de l'utilisateur, non négociable)** : il est interdit de toucher à `src/GenieSoft.Client/GenieSoft.Client/` (ViewModels, Views, Controls, Converters…) **sauf exactement deux fichiers**, autorisés explicitement : `Services/ServiceSynchronisationArrierePlan.cs` et `Services/ServiceElevesLocal.cs` (Task 4). Tout le reste vit dans `Domain`, `Application`, `Api`, `Infrastructure`, `Persistence.Commun`, `Contracts`, `Client.Data` et les projets de tests. Chaque revue vérifie cette frontière avec `git diff --stat`.
- **SDK** : bare `dotnet` (8.0.425) pour tout ce qui est net8.0 (tous les projets ci-dessus). `~/.dotnet/dotnet` (10.0.301) uniquement pour compiler/tester le projet client `GenieSoft.Client` et `GenieSoft.Client.Tests` (Task 4).
- **Tests : uniquement les tests utiles, toujours avec `--filter`** (consigne de l'utilisateur). Jamais une suite entière « pour voir » : `Client.Data.Tests` prend ~4 min à cause des tests de bout en bout (Testcontainers PostgreSQL, Docker requis), `Infrastructure.Tests` ~1 min. Chaque tâche donne ses commandes exactes. Le test de chronométrage `PerformanceListeTests.LaPremiereMiseEnPageDeCinqCentsLignesEstRapide` est instable, sans rapport : ne pas le lancer, ne pas s'en soucier.
- **Compatibilité anciens clients** : tout ajout à un contrat (`Contracts`) est optionnel avec valeur par défaut ; ne jamais renommer ni retirer un membre existant.
- **Migration EF serveur** : une seule migration est créée dans ce chantier (Task 5, colonne `doit_changer_mot_de_passe`). Elle s'applique avec `dotnet ef database update --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api` (voir `COLLABORATEUR-DEMARRAGE.md`, section 2). Si l'outil `dotnet-ef` est absent, ne pas l'installer sans le dire : rapporter NEEDS_CONTEXT.
- Les rapports de tâche vont dans `.superpowers/sdd/<plan>/` (ignoré par git).

---

### Task 1: Isolation par élément au push (serveur + contrats)

**Files:**
- Modify: `src/GenieSoft.Contracts/Synchronisation/` — `PousserChangementsRequeteDto`, `ResultatChangementDto` (trouver les fichiers réels avec `grep -rn "record PousserChangementsRequeteDto\|record ResultatChangementDto" src/GenieSoft.Contracts`)
- Modify: `src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/PousserChangementsCommand.cs`, `PousserChangementsHandler.cs`
- Modify: `src/GenieSoft.Domain/Interfaces/IUnitOfWork.cs`, `src/GenieSoft.Infrastructure/Persistence/Repositories/EfUnitOfWork.cs`
- Modify: `src/GenieSoft.Api/Controllers/SyncController.cs` (transmettre `VersionProtocole`)
- Test: `tests/GenieSoft.Application.Tests/Synchronisation/PousserChangementsHandlerTests.cs`

**Interfaces:**
- Produces : `PousserChangementsRequeteDto(Guid AppareilId, IReadOnlyList<ChangementEntrantDto> Changements, int VersionProtocole = 1)` ; `ResultatChangementDto(Guid IdChangementClient, string Statut, Guid? JournalConflitId, string? Motif = null)` ; `PousserChangementsCommand(Guid EtablissementId, Guid AppareilId, IReadOnlyList<ChangementEntrantDto> Changements, int VersionProtocole = 1)` ; `IUnitOfWork.AbandonnerChangements() : void` ; nouveau statut `"Rejete"` (uniquement en mode ≥ 2). Consommés par la Task 3 (client) et la Task 7 (audit).

Contexte à lire avant d'écrire : le handler actuel traite tout dans une boucle avec **un seul** `_uow.EnregistrerAsync` à la fin (ligne ~134). En mode 1 (ancien client) ce comportement doit rester **strictement identique**. Le mode 2 traite chaque changement dans son propre `try/catch` + son propre `EnregistrerAsync`.

- [ ] **Step 1 : tests qui échouent (RED)** dans `PousserChangementsHandlerTests.cs` (lire le fichier d'abord : style Moq, fabriques existantes, constructeur `new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object)`) :
  1. *Mode 2, un élément en échec* : 3 changements de création ; le registre lève une exception (ex. `DomainException`) pour le 2ᵉ ; attendu : résultats `[Applique, Rejete, Applique]`, le `Motif` du 2ᵉ non vide, `uow.EnregistrerAsync` appelé 2 fois (les deux réussis) + `uow.AbandonnerChangements()` appelé 1 fois, aucune exception remontée.
  2. *Mode 2, tous réussis* : chaque changement est enregistré (`EnregistrerAsync` appelé N fois), statuts inchangés (`Applique`/`Fusionne`/`Conflit`).
  3. *Mode 1 inchangé* : avec `VersionProtocole = 1` (défaut) et un élément en échec, l'exception remonte comme avant, `EnregistrerAsync` n'est jamais appelé, `AbandonnerChangements` jamais appelé.
  4. *Mode 2, motif tronqué* : une exception dont le message dépasse 300 caractères donne un `Motif` de 300 caractères maximum.
  5. *Mode 2, annulation* : une `OperationCanceledException` n'est **pas** convertie en rejet (elle remonte).
  Lancer : `dotnet test tests/GenieSoft.Application.Tests --filter "FullyQualifiedName~PousserChangementsHandlerTests"` — attendu : échec de compilation ou de tests (les membres n'existent pas).

- [ ] **Step 2 : contrats et interface.** Ajouter les membres optionnels ci-dessus (à la fin de chaque record, avec valeur par défaut). Ajouter à `IUnitOfWork` : `void AbandonnerChangements();` et l'implémenter dans `EfUnitOfWork` par `_contexte.ChangeTracker.Clear();` (lire le fichier pour le nom réel du champ de contexte). Vérifier avec `grep -rn ": IUnitOfWork" src tests` s'il existe d'autres implémentations (fausses ou de test) à compléter.

- [ ] **Step 3 : handler.** Extraire le corps de la boucle actuelle dans une méthode privée `TraiterChangementAsync(PousserChangementsCommand request, ChangementEntrantDto changement, CancellationToken ct) : Task<ResultatChangementDto>` **sans changer sa logique** (déduplication par `ExisteAvecIdChangementClientAsync`, création/modification, conflit, `ChangementServeur`). Puis :

```csharp
public async Task<IReadOnlyList<ResultatChangementDto>> Handle(PousserChangementsCommand request, CancellationToken ct)
{
    var resultats = new List<ResultatChangementDto>();

    if (request.VersionProtocole < 2)
    {
        // Ancien client : lot atomique, comportement historique (une exception annule tout).
        foreach (var changement in request.Changements)
            resultats.Add(await TraiterChangementAsync(request, changement, ct));

        await _uow.EnregistrerAsync(ct);
        return resultats;
    }

    // Client à jour : chaque changement est isolé, un élément défectueux ne fait jamais perdre le lot.
    foreach (var changement in request.Changements)
    {
        try
        {
            resultats.Add(await TraiterChangementAsync(request, changement, ct));
            await _uow.EnregistrerAsync(ct);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _uow.AbandonnerChangements();
            _logger?.LogWarning(ex, "Changement {IdChangementClient} rejeté ({NomTable})", changement.IdChangementClient, changement.NomTable);
            resultats.Add(new ResultatChangementDto(changement.IdChangementClient, "Rejete", null, MotifCourt(ex)));
        }
    }

    return resultats;
}

private static string MotifCourt(Exception ex)
{
    var interne = ex;
    while (interne.InnerException is not null) interne = interne.InnerException;
    var message = interne.Message;
    return message.Length <= 300 ? message : message[..300];
}
```
Ajouter au constructeur un dernier paramètre optionnel `ILogger<PousserChangementsHandler>? logger = null` (les tests existants qui construisent le handler sans lui restent valides ; l'injection de dépendances fournit le vrai logger). **Important** : un élément déjà en échec n'a pas écrit son `ChangementServeur` (rien n'est sauvegardé), donc son nouvel envoi est retraité normalement.

- [ ] **Step 4 : contrôleur.** Dans `SyncController.Pousser`, transmettre `requete.VersionProtocole` à la commande. Ne rien changer d'autre (permissions, réponse).

- [ ] **Step 5 : tests au vert + compilation.**
  `dotnet test tests/GenieSoft.Application.Tests --filter "FullyQualifiedName~PousserChangementsHandlerTests"` puis `dotnet build src/GenieSoft.Api` (0 erreur ; vérifie qu'aucune autre implémentation d'`IUnitOfWork` n'est cassée). Ne pas lancer d'autre suite.

- [ ] **Step 6 : commit** — `feat(sync): isole chaque changement au push pour les clients à jour (mode VersionProtocole 2)`

---

### Task 2: Versions de schéma de la base locale, dossier de données, identifiant d'appareil protégé

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/ChangementSortant.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/ParametreLocal.cs`, `MigrationsLocales.cs`, `DossierDonneesLocal.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`, `GestionnaireAppareil.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/MigrationsLocalesTests.cs` (nouveau), `GestionnaireAppareilTests.cs` (compléter), `GenieSoftLocalDbContextTests.cs` (une vérification)

**Interfaces:**
- Produces : `ChangementSortant` avec `int NbTentatives`, `string? DerniereErreur`, `bool EnQuarantaine`, `DateTime? DateQuarantaine` et méthodes `EnregistrerRejet(string motif, int maxTentatives)` (incrémente ; à `>= maxTentatives` → `EnQuarantaine = true`, `DateQuarantaine = maintenant`), `Reinitialiser()` non nécessaire ; `ParametreLocal(string Cle, string Valeur)` (table locale `parametre_local`) ; `MigrationsLocales.Appliquer(GenieSoftLocalDbContext contexte)` ; `DossierDonneesLocal.Resoudre() : string` ; `GestionnaireAppareil.ObtenirOuGenererId(string dossier)` **conserve sa signature**.

Lire d'abord : `GenieSoftLocalDbContext.cs` (surtout `OuvrirBaseParDefaut`, ~ligne 133, et l'entrée `changement_sortant`, ~ligne 209), `ChangementSortant.cs`, `GestionnaireAppareil.cs` + ses tests. Les colonnes de `changement_sortant` sont en PascalCase (aucun `HasColumnName`), celles des tables partagées en snake_case.

- [ ] **Step 1 : tests qui échouent (RED)** — `MigrationsLocalesTests.cs` : (a) **base ancienne** : créer un fichier SQLite avec l'ancien schéma de `changement_sortant` en SQL brut (les 8 colonnes d'origine : `Id, NomTable, EnregistrementId, TypeOperation, ChampsJson, HorodatagesChampsJson, DateEnregistrement, EstEnvoye`), y insérer une ligne, appeler `MigrationsLocales.Appliquer`, vérifier via `pragma_table_info` que les 4 colonnes existent, que la ligne d'origine est intacte (`NbTentatives = 0`, `EnQuarantaine = 0`) et que `PRAGMA user_version` vaut la dernière version ; (b) **base neuve** (`EnsureCreated` du nouveau modèle) : `Appliquer` ne lève pas et ne duplique rien (idempotence) ; (c) **deux appels successifs** sur la même base : aucun effet le second ; (d) **concurrence** : deux tâches appelant `Appliquer` en parallèle sur une base ancienne aboutissent sans exception et avec un schéma correct ; (e) la table `parametre_local` existe après `Appliquer` sur une base ancienne. Compléter `GestionnaireAppareilTests` : écriture dans un dossier **inexistant/en lecture seule** ne lève pas et renvoie un Guid valide ; le fichier n'est jamais laissé à moitié écrit (le test peut vérifier l'absence de `.tmp` résiduel). `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~MigrationsLocalesTests|FullyQualifiedName~GestionnaireAppareilTests"`.

- [ ] **Step 2 : entités.** `ChangementSortant` : ajouter les propriétés (`{ get; private set; }`, `NbTentatives` par défaut 0) et `EnregistrerRejet` ; `MarquerEnvoye` inchangé. Créer `ParametreLocal` (`Cle` clé primaire string, `Valeur` string). Dans `GenieSoftLocalDbContext` : `DbSet<ParametreLocal> ParametresLocaux`, configuration de `parametre_local`, et sur `ChangementSortant` `HasDefaultValue(0)`/`HasDefaultValue(false)` pour que les bases créées par `EnsureCreated` et celles migrées restent compatibles.

- [ ] **Step 3 : `MigrationsLocales`.** Contrat exact :
  - Ouvre/utilise la connexion du contexte ; exécute en SQL brut. Étape numérotée `n` ⇒ `PRAGMA user_version = n` en fin de transaction.
  - **`BEGIN IMMEDIATE`** avant de lire `PRAGMA user_version` (relecture *dans* le verrou), `COMMIT` en fin, `ROLLBACK` sur exception. Deux processus/contextes concurrents ne doivent jamais appliquer deux fois une étape.
  - Chaque étape est **idempotente** : avant chaque `ALTER TABLE ... ADD COLUMN`, tester `SELECT COUNT(*) FROM pragma_table_info('<table>') WHERE name = '<colonne>'` ; `CREATE TABLE IF NOT EXISTS` pour les tables. (Une base neuve et une base ancienne valent toutes deux `user_version = 0`.)
  - Étape 1 : colonnes `NbTentatives INTEGER NOT NULL DEFAULT 0`, `DerniereErreur TEXT NULL`, `EnQuarantaine INTEGER NOT NULL DEFAULT 0`, `DateQuarantaine TEXT NULL` sur `"changement_sortant"` ; `CREATE TABLE IF NOT EXISTS "parametre_local" ("Cle" TEXT NOT NULL PRIMARY KEY, "Valeur" TEXT NOT NULL)` (vérifier les noms/types exacts que EF génère pour `ParametreLocal` dans la configuration que vous écrivez) ; index `IX_changement_sortant_EstEnvoye_EnQuarantaine`.
  - Une liste ordonnée `IReadOnlyList<(int Version, Action<DbConnection> Etape)>` pour que la Task 5 ajoute l'étape 2 sans toucher au mécanisme.

- [ ] **Step 4 : `DossierDonneesLocal` + `OuvrirBaseParDefaut`.** `Resoudre()` : renvoie `AppContext.BaseDirectory` s'il est inscriptible (test d'écriture d'un fichier temporaire supprimé aussitôt, résultat mémorisé pour la durée du processus) ; sinon `Environment.GetFolderPath(SpecialFolder.LocalApplicationData)/GenieSoft` (créé si besoin). **Ne pas déplacer un fichier existant** : si `geniesoft-local.db` existe déjà dans `AppContext.BaseDirectory`, on continue de l'utiliser. `OuvrirBaseParDefaut` : chemin via `DossierDonneesLocal`, puis `EnsureCreated()`, puis `MigrationsLocales.Appliquer(contexte)`. Les tests existants qui appellent `CreerOptions(chemin)` directement contournent tout cela : ne pas les modifier.

- [ ] **Step 5 : `GestionnaireAppareil`.** Écriture atomique (fichier `appareil-id.txt.tmp` puis `File.Move(tmp, destination, overwrite: true)`), dans un `try/catch` (`IOException`, `UnauthorizedAccessException`) : en cas d'échec d'écriture, renvoyer quand même le Guid généré (mémorisé pour la durée du processus, dictionnaire statique par dossier) au lieu de lever. Conserver le comportement testé : lit un Guid valide s'il existe, régénère si le contenu est invalide, stable au 2ᵉ appel.

- [ ] **Step 5 bis : `GenieSoftLocalDbContextTests`** : ajouter une vérification qu'une base neuve via `EnsureCreated` expose `parametre_local` et les 4 colonnes de quarantaine.

- [ ] **Step 6 : tests au vert + compilation.** Même commande de filtre qu'au Step 1 plus `FullyQualifiedName~GenieSoftLocalDbContextTests`, puis `dotnet build src/GenieSoft.Client/GenieSoft.Client.Data` (0 erreur). Ne pas lancer les tests de bout en bout.

- [ ] **Step 7 : commit** — `feat(client-data): versions de schéma SQLite, quarantaine (colonnes), dossier de données et identifiant d'appareil protégés`

---

### Task 3: Quarantaine et réception résiliente dans `MoteurSynchronisation`

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/MoteurSynchronisation.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/MoteurSynchronisationQuarantaineTests.cs` (nouveau, **sans Docker** : `HttpMessageHandler` factice) et un test de bout en bout ajouté à `SynchronisationBoutEnBoutTests.cs` (Docker/Testcontainers requis)

**Interfaces:**
- Consumes : Task 1 (`VersionProtocole`, `Motif`, statut `"Rejete"`), Task 2 (`ChangementSortant.EnregistrerRejet`, colonnes de quarantaine).
- Produces : `ResultatSynchronisation(int EnvoyesAvecSucces, int Recus, int Conflits, long NouveauCurseur, int Rejetes = 0, int Ignores = 0)` (**valeurs par défaut** : les appels/assertions existants restent valides) ; `MoteurSynchronisation.MaxTentatives = 3` (constante publique).

- [ ] **Step 1 : tests qui échouent (RED)** — `MoteurSynchronisationQuarantaineTests.cs` avec un `HttpClient` construit sur un `HttpMessageHandler` de test (réponse push et pull préfabriquées ; un `GET api/sync/pull` vide `{Changements:[], NouveauCurseur:N}`) et une base SQLite temporaire (`CreerOptions` + `EnsureCreated` + `MigrationsLocales.Appliquer`) :
  1. *Rejet compté, pas de quarantaine immédiate* : le serveur renvoie `Rejete` pour une ligne → `NbTentatives == 1`, `DerniereErreur` = le motif, `EnQuarantaine == false`, `EstEnvoye == false`, `Rejetes == 1`, **la réception (pull) a quand même eu lieu** (le handler de test enregistre l'appel `pull`).
  2. *Quarantaine à la 3ᵉ tentative* : trois cycles avec `Rejete` → `EnQuarantaine == true`, `DateQuarantaine` renseignée ; un 4ᵉ cycle **n'envoie plus** cette ligne (la requête push du 4ᵉ cycle ne la contient pas, ou n'a pas lieu si c'était la seule).
  3. *Le reste passe* : deux lignes, la première rejetée, la seconde `Applique` → seconde `EstEnvoye == true`, `EnvoyesAvecSucces == 1`, `Rejetes == 1`.
  4. *Ordre d'envoi* : trois lignes insérées avec des `DateEnregistrement` distinctes dans le désordre → la requête push les contient **triées par `DateEnregistrement`**.
  5. *Id inattendu* : le serveur renvoie un `IdChangementClient` inconnu → aucune exception, le résultat inconnu est ignoré.
  6. *Le client envoie `VersionProtocole = 2`* : vérifiable dans le corps de la requête.
  7. *Réception avec doublon local* : une ligne locale `Utilisateur` (`NomUtilisateur = "dup"`) existe ; le pull apporte un autre `Utilisateur` `"dup"` dans le même établissement (index unique local) ; attendu : pas d'exception, `Ignores == 1`, le curseur retourné est celui du serveur, un second élément valide du même pull est bien appliqué.
  `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~MoteurSynchronisationQuarantaineTests"`.

- [ ] **Step 2 : envoi.** Remplacer la lecture par `Where(c => !c.EstEnvoye && !c.EnQuarantaine).OrderBy(c => c.DateEnregistrement).ToListAsync(ct)` ; `new PousserChangementsRequeteDto(appareilId, changementsDto, VersionProtocole: 2)` ; traitement des résultats :

```csharp
foreach (var resultat in resultatPush.Resultats)
{
    var ligne = enAttente.FirstOrDefault(c => c.Id == resultat.IdChangementClient);
    if (ligne is null) continue;   // id inattendu : ignoré, jamais une exception

    if (resultat.Statut == "Rejete")
    {
        ligne.EnregistrerRejet(resultat.Motif ?? "Rejeté par le serveur.", MaxTentatives);
        rejetes++;
        continue;
    }

    ligne.MarquerEnvoye();
    if (resultat.Statut == "Conflit") conflits++; else envoyesAvecSucces++;
}
```
`EnsureSuccessStatusCode()` reste pour les erreurs globales (réseau, 401, 5xx) : **mais** un échec d'envoi ne doit plus empêcher la réception. Envelopper l'envoi dans un `try/catch (HttpRequestException)` : en cas d'échec de l'envoi on passe à la réception quand même, et on relance l'exception d'envoi **après** la réception pour que l'appelant sache que l'envoi a échoué. (Si la réception échoue aussi, l'exception de réception prime.) Documenter ce choix en un commentaire d'une ligne.

- [ ] **Step 3 : réception résiliente.** Sortir l'application d'un changement reçu dans une méthode privée `AppliquerChangementRecuAsync(...)`. Application en un lot puis, **si le `SaveChanges` lève** : `_contexte.ChangeTracker.Clear()`, puis reprise **élément par élément** (chaque élément : lecture, application, `SaveChanges` avec `ApplicationDistanteEnCours = true` maintenu pendant la sauvegarde, `try/catch` ; en cas d'échec `ChangeTracker.Clear()` et `ignores++`). Le curseur retourné est toujours `reponsePull.NouveauCurseur`. Le drapeau `ApplicationDistanteEnCours` doit rester posé **uniquement** autour des sauvegardes de réception, remis à `false` dans un `finally`.

- [ ] **Step 4 : `ResultatSynchronisation`** avec les deux nouveaux membres à valeur par défaut, `MaxTentatives` publique. Mettre à jour le retour final.

- [ ] **Step 5 : test de bout en bout (Docker)** ajouté à `SynchronisationBoutEnBoutTests.cs`, dans le style du fichier : deux reçus avec le **même `NumeroRecu`** sur deux appareils (A puis B), plus un élève créé sur B. A synchronise (son reçu passe), B synchronise : le reçu de B est rejeté (index unique `(EtablissementId, NumeroRecu)`), **l'élève de B arrive quand même sur le serveur** ; après 3 cycles le reçu de B est en quarantaine (`EnQuarantaine`), et un appareil C qui synchronise reçoit l'élève de B et le reçu de A. Semer les FK nécessaires (élève, etc.) comme le font les tests existants du fichier. Lancer **uniquement** : `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~Un_recu_en_double"` (nommer le test `Un_recu_en_double_est_mis_en_quarantaine_sans_bloquer_le_reste_de_l_appareil`). Vérifier que les tests de bout en bout existants qui assertent `EnvoyesAvecSucces`/`Conflits` restent valides en lançant seulement deux d'entre eux, ex. `--filter "FullyQualifiedName~Un_eleve_cree_hors_ligne_sur_un_appareil_arrive|FullyQualifiedName~Une_evaluation_et_sa_note"`.

- [ ] **Step 6 : compilation** `dotnet build src/GenieSoft.Client/GenieSoft.Client.Data` (0 erreur).

- [ ] **Step 7 : commit** — `feat(client-data): quarantaine après 3 rejets et réception résiliente aux doublons`

---

### Task 4: Curseur persisté, historique de statut côté client (les deux seuls fichiers autorisés du projet client)

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/StockageCurseur.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceSynchronisationArrierePlan.cs` **(autorisé)**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceElevesLocal.cs` **(autorisé)**
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/StockageCurseurTests.cs` ; tests existants de `ServiceSynchronisationArrierePlan` dans `GenieSoft.Client.Tests` (lire, adapter si le constructeur/les effets de bord changent — **le constructeur public ne doit pas changer** : `MainViewModel` l'instancie)

**Interfaces:**
- Consumes : `ParametreLocal`/`ParametresLocaux` (Task 2), `ResultatSynchronisation` (Task 3), `DossierDonneesLocal.Resoudre()` (Task 2).
- Produces : `StockageCurseur.LireAsync(GenieSoftLocalDbContext, CancellationToken) : Task<long>` (0 si absent ou illisible) et `EcrireAsync(GenieSoftLocalDbContext, long, CancellationToken)` ; clé `"curseur_synchronisation"` ; `ServiceSynchronisationArrierePlan.DernierResultat : ResultatSynchronisation?` et `DerniereErreur : string?` (propriétés en lecture, **aucun affichage**).

- [ ] **Step 1 : tests (RED)** `StockageCurseurTests` : lecture d'une base vide = 0 ; écrire puis relire = même valeur (y compris une valeur > `int.MaxValue`) ; écrire deux fois met à jour (une seule ligne) ; une valeur corrompue dans `parametre_local` (texte non numérique) se lit comme 0 sans lever ; le curseur ne recule jamais si on tente d'écrire une valeur inférieure à l'actuelle (règle : `max(actuel, nouveau)`, pour qu'un cycle tardif ne fasse pas revenir en arrière un curseur plus récent). `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~StockageCurseurTests"`.

- [ ] **Step 2 : `StockageCurseur`** (Client.Data, `long.TryParse` avec `CultureInfo.InvariantCulture`, upsert sur `ParametreLocal`).

- [ ] **Step 3 : `ServiceSynchronisationArrierePlan`** (lire le fichier entier d'abord). Modifications **limitées à** : (a) au début de chaque cycle, initialiser `_curseurActuel` depuis `StockageCurseur.LireAsync` s'il vaut encore 0 ; (b) après un `SynchroniserAsync` réussi, `StockageCurseur.EcrireAsync(contexte, resultat.NouveauCurseur, ct)` puis mise à jour du champ et de `DernierResultat` ; (c) le `catch` global n'avale plus tout sans trace : il alimente `DerniereErreur` (message) et distingue `HttpRequestException` (réseau/serveur) du reste, **sans changer** la politique « un cycle qui échoue n'interrompt pas la boucle » ; (d) l'identifiant d'appareil : `GestionnaireAppareil.ObtenirOuGenererId(DossierDonneesLocal.Resoudre())` au lieu de `AppContext.BaseDirectory` (sûr même si le dossier n'est pas inscriptible, grâce à la Task 2). Le constructeur public, `Demarrer()`, l'intervalle et l'arrêt restent identiques.

- [ ] **Step 4 : `ServiceElevesLocal.ChangerStatutAsync`** (lire le fichier, dont le commentaire qui reconnaît le manque). Dans **la même** `SaveChangesAsync` : lire `eleve.StatutEleveId`, résoudre l'ancien et le nouveau statut avec `LocalStatutEleveRepository.ObtenirParIdAsync` (lever `DomainException("Statut introuvable.")` si l'un des deux manque — jamais un code vide), appeler `eleve.ChangerStatut(...)`, puis `contexte.HistoriquesStatutsEleves.Add(new HistoriqueStatutEleve(etablissementId, eleveId, ancien.Code, nouveau.Code, maintenant, SessionUtilisateur.UtilisateurId))`. Mettre à jour le commentaire de la méthode (le manque n'existe plus). Ne toucher à aucune autre méthode du fichier.

- [ ] **Step 5 : test du service** : ajouter dans `GenieSoft.Client.Tests` (chercher un test existant de `ServiceElevesLocal` ; sinon créer `ServiceElevesLocalChangerStatutTests`) un test qui vérifie, sur une base SQLite temporaire, qu'après `ChangerStatutAsync` une ligne d'historique existe avec les bons codes ancien/nouveau **et** qu'une ligne d'outbox `historique_statut_eleve` a été créée. Si l'ouverture de la base par défaut (`OuvrirBaseParDefaut`, chemin fixe) rend le test intenable, ne pas contourner : le dire dans le rapport (NEEDS_CONTEXT) plutôt que de modifier davantage le projet client.

- [ ] **Step 6 : compilation et tests filtrés** `dotnet build src/GenieSoft.Client/GenieSoft.Client.Data` puis `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client` (0 erreur), puis `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~ServiceSynchronisationArrierePlan|FullyQualifiedName~ServiceElevesLocal"`. Vérifier avec `git diff --stat` qu'**aucun autre fichier** de `src/GenieSoft.Client/GenieSoft.Client/` n'a changé.

- [ ] **Step 7 : commit** — `feat(client): curseur de synchro persisté, résultat de synchro exposé et historique de statut d'élève hors ligne`

---

### Task 5: Mot de passe — domaine, persistance et migration

**Files:**
- Modify: `src/GenieSoft.Domain/Entities/Utilisateur.cs`
- Modify: `src/GenieSoft.Persistence.Commun/Configurations/UtilisateurConfiguration.cs`
- Create: migration EF dans `src/GenieSoft.Infrastructure/Persistence/Migrations/` (générée)
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/MigrationsLocales.cs` (étape 2)
- Test: `tests/GenieSoft.Domain.Tests/Entities/UtilisateurTests.cs`, `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/MigrationsLocalesTests.cs`

**Interfaces:**
- Produces : `Utilisateur.DoitChangerMotDePasse : bool` ; `Utilisateur.ChangerMotDePasse(string nouveauHash, DateTime maintenant)` ; `Utilisateur.ReinitialiserMotDePasse(string hashTemporaire, DateTime maintenant)`. Consommés par la Task 6.

- [ ] **Step 1 : tests (RED)** dans `UtilisateurTests.cs` (lire le style existant) : `ChangerMotDePasse` remplace `MotDePasseHash`, met `DoitChangerMotDePasse = false`, incrémente `Version`, renseigne `DateModification` ; refuse un hash vide/blanc (`DomainException`) ; refuse le même hash que l'actuel ; `ReinitialiserMotDePasse` remplace le hash, met `DoitChangerMotDePasse = true`, remet `TentativesEchec` à 0 et `VerrouilleJusquA` à null (un compte verrouillé redevient utilisable), incrémente `Version` ; refuse un hash vide ; un nouvel utilisateur a `DoitChangerMotDePasse == false`. `dotnet test tests/GenieSoft.Domain.Tests --filter "FullyQualifiedName~UtilisateurTests"`.

- [ ] **Step 2 : entité.** Lire `Utilisateur.cs` (propriétés `{ get; private set; }`, `Version++; MarquerModifie(...)` dans les méthodes existantes — **imiter exactement** ce patron, y compris pour le champ de verrouillage/échecs dont il faut lire les vrais noms). `MotDePasseHash` devient modifiable uniquement par ces deux méthodes ; le constructeur reste inchangé.

- [ ] **Step 3 : configuration EF.** Ajouter `DoitChangerMotDePasse` → colonne `doit_changer_mot_de_passe`, `IsRequired`, `HasDefaultValue(false)`. Générer la migration : `dotnet ef migrations add AjouterDoitChangerMotDePasse --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api` ; relire le fichier généré (colonne booléenne `NOT NULL DEFAULT false`, aucune autre modification parasite dans le `Up`/`Down` ni dans le snapshot).

- [ ] **Step 4 : étape locale 2** dans `MigrationsLocales` : `ALTER TABLE "utilisateur" ADD COLUMN "doit_changer_mot_de_passe" INTEGER NOT NULL DEFAULT 0` (idempotente, via `pragma_table_info`). Tests dans `MigrationsLocalesTests` : base ancienne **sans** la colonne → présente après `Appliquer`, ligne d'utilisateur existante intacte avec la valeur 0 ; idempotence ; une base à `user_version = 1` monte à 2 sans rejouer l'étape 1.

- [ ] **Step 5 : tests** `dotnet test tests/GenieSoft.Domain.Tests --filter "FullyQualifiedName~UtilisateurTests"` puis `dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~MigrationsLocalesTests"`, puis `dotnet build src/GenieSoft.Infrastructure` (0 erreur). **Ne pas lancer les tests d'Infrastructure/Api entiers** : la migration ne se valide de bout en bout qu'avec les tests de la Task 3 (Testcontainers applique les vraies migrations) ; lancer une seule fois `--filter "FullyQualifiedName~Un_eleve_cree_hors_ligne_sur_un_appareil_arrive_sur_un_2e_appareil_apres_synchro"` pour prouver que la migration s'applique sur PostgreSQL.

- [ ] **Step 6 : commit** — `feat(auth): DoitChangerMotDePasse, changement et réinitialisation au niveau du domaine, migration serveur et étape locale`

---

### Task 6: Mot de passe — commandes et endpoints

**Files:**
- Create: `src/GenieSoft.Application/Utilisateurs/Commands/ChangerMonMotDePasse/{Command,Validator,Handler}.cs`, `.../ReinitialiserMotDePasse/{Command,Validator,Handler}.cs`
- Modify: `src/GenieSoft.Application/Utilisateurs/Commands/AuthentifierUtilisateur/*` (résultat)
- Modify: `src/GenieSoft.Api/Controllers/UtilisateursController.cs`
- Test: `tests/GenieSoft.Application.Tests/Utilisateurs/ChangerMonMotDePasseHandlerTests.cs`, `ReinitialiserMotDePasseHandlerTests.cs`, complément à `AuthentifierUtilisateurHandlerTests` (si le fichier existe)

**Interfaces:**
- Consumes : Task 5. Produces : `ChangerMonMotDePasseCommand(Guid EtablissementId, Guid UtilisateurId, string AncienMotDePasse, string NouveauMotDePasse) : IRequest<Unit>` ; `ReinitialiserMotDePasseCommand(Guid EtablissementId, Guid UtilisateurCibleId, string MotDePasseTemporaire, Guid AdministrateurId) : IRequest<Unit>` ; `AuthentifierUtilisateurResult` gagne `bool DoitChangerMotDePasse = false` en dernier membre. Consommés par la Task 7 (audit).

Lire d'abord : `AuthentifierUtilisateurHandler`, `CreerUtilisateurHandler`/`Validator` (règle de complexité : `MinimumLength(12)`), les exceptions existantes (`IdentifiantsInvalidesException`, `CompteVerrouilleException`, `CompteDesactiveException`, `RessourceReferenceeIntrouvableException`, `ErreurValidationException`) et leur correspondance HTTP, `UtilisateursController`/`ICurrentUserService`, `IPasswordHasher` (`Hacher`, `Verifier`). Convention du projet : le contrôleur lit l'identifiant de l'utilisateur courant et le passe dans la commande ; les handlers n'injectent pas `ICurrentUserService`.

- [ ] **Step 1 : tests (RED)** — `ChangerMonMotDePasse` : réussite (ancien correct, nouveau ≥ 12 caractères et différent) → hash remplacé par `_hasher.Hacher(nouveau)`, `DoitChangerMotDePasse == false`, `EnregistrerAsync` appelé une fois ; **ancien incorrect → échec compté** (`EnregistrerEchecConnexion` avec les mêmes paramètres que la connexion : 5 échecs, 15 minutes — reprendre les constantes réelles du handler d'authentification, ne pas les recopier de mémoire), sauvegarde des compteurs **puis** `IdentifiantsInvalidesException` ; compte verrouillé → `CompteVerrouilleException` sans vérifier le mot de passe ; compte désactivé → `CompteDesactiveException` ; nouveau identique à l'ancien → `ErreurValidationException` ; utilisateur d'un autre établissement ou inconnu → `RessourceReferenceeIntrouvableException` ; le validateur refuse un nouveau < 12 caractères et un ancien vide. `ReinitialiserMotDePasse` : réussite → hash du temporaire, `DoitChangerMotDePasse == true`, verrouillage levé ; cible d'un **autre établissement** → `RessourceReferenceeIntrouvableException` (même erreur que « introuvable », pour ne pas révéler l'existence) ; temporaire < 12 → refusé ; l'administrateur peut réinitialiser son propre compte (autorisé, pas de règle spéciale). Authentification : succès → `DoitChangerMotDePasse` reflète l'utilisateur. `dotnet test tests/GenieSoft.Application.Tests --filter "FullyQualifiedName~MotDePasse|FullyQualifiedName~AuthentifierUtilisateurHandler"`.

- [ ] **Step 2 : commandes/validateurs/handlers** selon les tests. Ne **jamais** journaliser ni renvoyer un mot de passe ou un hash. Réponse `Unit`.

- [ ] **Step 3 : contrôleur** : `POST api/utilisateurs/moi/mot-de-passe` (utilisateur authentifié, **sans** `RequierPermission` : il modifie uniquement son propre compte, l'identifiant vient du jeton, jamais du corps) ; `POST api/utilisateurs/{id}/reinitialiser-mot-de-passe` avec `[RequierPermission("utilisateur.modifier")]` (permission déjà seedée et déjà accordée à l'administrateur : **aucune nouvelle permission, aucune migration de seed**). Corps = de simples records de requête (`ChangerMonMotDePasseRequeteApi(string AncienMotDePasse, string NouveauMotDePasse)`, `ReinitialiserMotDePasseRequeteApi(string MotDePasseTemporaire)`) documentés comme le reste du fichier. Vérifier comment les autres endpoints du contrôleur exigent l'authentification (attribut ou politique par défaut) et faire pareil ; s'il n'y a pas de politique par défaut, ajouter `[Authorize]` sur cette action.

- [ ] **Step 4 : résultat d'authentification** : ajouter `DoitChangerMotDePasse` (dernier membre, valeur par défaut) et le renseigner dans le handler ; le contrat JSON reste compatible avec un ancien client.

- [ ] **Step 5 : tests + compilation** : la commande du Step 1, puis `dotnet build src/GenieSoft.Api` (0 erreur). Si `tests/GenieSoft.Api.Tests` contient un test qui énumère les routes/permissions, lancer uniquement celui-là.

- [ ] **Step 6 : commit** — `feat(auth): changement de mot de passe par l'utilisateur et réinitialisation par un administrateur`

---

### Task 7: Journal d'audit (paiements, reçus, comptes) et angle mort de la synchro

**Files:**
- Create: `src/GenieSoft.Domain/Common/ModulesAudit.cs`, `ActionsAudit.cs` (constantes)
- Modify: `CreerPaiementHandler.cs`, `AnnulerRecuHandler.cs` + `AnnulerRecuCommand.cs` + `RecusController.cs`, `CreerUtilisateurHandler.cs` + `CreerUtilisateurCommand.cs` + `UtilisateursController.cs`, `ChangerMonMotDePasseHandler.cs`, `ReinitialiserMotDePasseHandler.cs` (Task 6), `PousserChangementsHandler.cs` + `PousserChangementsCommand.cs` + `SyncController.cs`
- Test: les fichiers de tests existants de chacun de ces handlers (`tests/GenieSoft.Application.Tests/...`), à mettre à jour (constructeurs)

**Interfaces:**
- Consumes : `IJournalAuditRepository.Ajouter(JournalAudit)` (seule méthode), `JournalAudit(Guid etablissementId, Guid utilisateurId, string action, DateTime horodatage, string? module = null, string? typeEntite = null, Guid? entiteId = null, string? anciennesValeurs = null, string? nouvellesValeurs = null)` (lève `DomainException` si `utilisateurId` est vide ou `action` blanc ; `action` ≤ 100, `module` ≤ 50, `typeEntite` ≤ 50 ; `anciennes/nouvelles_valeurs` sont des `jsonb` PostgreSQL : **JSON valide obligatoire**).
- Produces : `ModulesAudit` (`Paiement = "paiement"`, `Recu = "recu"`, `Utilisateur = "utilisateur"`), `ActionsAudit` (`Creation = "creation"`, `Annulation = "annulation"`, `ChangementMotDePasse = "changement_mot_de_passe"`, `ReinitialisationMotDePasse = "reinitialisation_mot_de_passe"`), `AnnulerRecuCommand` avec `Guid? UtilisateurId = null` en dernier membre, `CreerUtilisateurCommand` avec `Guid? CreePar = null`, `PousserChangementsCommand` avec `Guid? UtilisateurId = null`.

Modèle à suivre (le seul audit existant) : `ModifierNoteHandler` — dépôt d'audit injecté, valeur ancienne capturée **avant** la mutation, ligne d'audit ajoutée avant l'unique `_uow.EnregistrerAsync` (donc même transaction). Règle transversale : **si l'identifiant de l'utilisateur est inconnu (null/vide), l'audit est omis** (jamais un échec de l'action métier). Jamais de mot de passe ni de hash dans un champ d'audit : « mot de passe modifié par X » sans valeur.

- [ ] **Step 1 : tests (RED)**, par handler (doubles Moq de `IJournalAuditRepository`) : paiement créé avec `EnregistrePar` → une entrée `paiement`/`creation`/`TypeEntite = "Paiement"`/`EntiteId = paiement.Id`, `nouvellesValeurs` = JSON contenant montant, élève, échéancier ; sans `EnregistrePar` → aucune entrée et le paiement est quand même créé ; annulation de reçu avec `UtilisateurId` → entrée `recu`/`annulation` avec motif ; changement et réinitialisation de mot de passe → entrées `utilisateur`/… sans aucune valeur secrète (vérifier que le JSON ne contient ni le mot de passe ni le hash) ; création d'utilisateur avec `CreePar` → entrée `utilisateur`/`creation` (sans hash) ; **push** : une **création** `paiement` (et `recu`) appliquée par `PousserChangementsHandler` produit une entrée d'audit dont l'utilisateur est `EnregistrePar` (resp. `EmisPar`) lu dans `Champs` s'il est un Guid valide, sinon `UtilisateurId` de la commande, sinon aucune entrée ; une **modification**, une création d'une autre table, ou une création dont l'entité **existe déjà** (rejeu) n'audite rien ; en mode 2, un paiement rejeté n'est pas audité. `dotnet test tests/GenieSoft.Application.Tests --filter "FullyQualifiedName~CreerPaiementHandler|FullyQualifiedName~AnnulerRecuHandler|FullyQualifiedName~CreerUtilisateurHandler|FullyQualifiedName~MotDePasse|FullyQualifiedName~PousserChangementsHandler"`.

- [ ] **Step 2 : constantes** (classes statiques `public static class`, chaînes `const`).

- [ ] **Step 3 : handlers.** Injecter `IJournalAuditRepository` (et `IDateTimeProvider` là où le handler l'utilise déjà ; `CreerPaiementHandler`/`AnnulerRecuHandler` utilisent `DateTime.UtcNow` : ne pas refactorer, réutiliser leur `maintenant`). Mettre à jour **tous** les constructeurs dans les tests existants (rechercher `new CreerPaiementHandler(`, etc.). Contrôleurs : `RecusController.Annuler` passe `_utilisateurCourant.UtilisateurId` ; `UtilisateursController.Creer` passe `CreePar` ; `SyncController.Pousser` passe `UtilisateurId`. Les nouveaux paramètres de commandes sont **optionnels en dernière position**.

- [ ] **Step 3 bis : push.** Dans `TraiterChangementAsync`, **seulement** pour `TypeOperation == "Creation"` **et** `entiteExistante is null` **et** `NomTable` ∈ {`"paiement"`, `"recu"`}, après `_registre.Ajouter(nouvelleEntite)` : construire l'entrée d'audit ; utilisateur = valeur de `EnregistrePar`/`EmisPar` dans `changement.Champs` si `JsonValueKind.String` + `TryGetGuid` + non vide, sinon `request.UtilisateurId`, sinon pas d'audit ; `nouvellesValeurs` = JSON minimal (montant, identifiant d'élève) lu dans `Champs` — **uniquement des champs non secrets**. Le nom de table est en minuscules (`type.Name.ToLowerInvariant()` côté client) : vérifier la clé réelle utilisée par `EntitesSynchronisables` avant de comparer. Injecter `IJournalAuditRepository` dans le handler : l'ajouter comme paramètre du constructeur **avant** `logger` optionnel.

- [ ] **Step 4 : tests + compilation** : commande du Step 1, puis `dotnet build src/GenieSoft.Api` (0 erreur).

- [ ] **Step 5 : commit** — `feat(audit): journalise paiements, annulations de reçu et comptes, y compris les paiements poussés par la synchro`

---

### Task 8: Assistant `Garde` + contrôles de longueur/précision — lot A (entités A à H)

**Files:**
- Create: `src/GenieSoft.Domain/Common/Garde.cs`
- Modify: les entités listées ci-dessous dans `src/GenieSoft.Domain/Entities/`
- Test: `tests/GenieSoft.Domain.Tests/Entities/*Tests.cs` (compléter chaque fichier existant ; créer le fichier s'il n'existe pas) + `tests/GenieSoft.Domain.Tests/Common/GardeTests.cs`

**Interfaces:**
- Produces : `Garde.Longueur(string? valeur, int max, string nomChamp)` (lève `DomainException($"{nomChamp} ne peut pas dépasser {max} caractères.")` si `valeur is { Length: > max }` ; `null`/vide acceptés — les contrôles « obligatoire » restent dans les entités) ; `Garde.Montant(decimal valeur, int precision, int echelle, string nomChamp)` (lève si `Math.Abs(valeur)` dépasse `10^(precision-echelle) - 10^-echelle`, ex. `decimal(12,2)` → 9 999 999 999,99 ; `decimal(5,2)` → 999,99). Le message d'erreur est en français, **comme les contrôles déjà présents** dans `Evaluation.cs`/`Paiement.cs` (ne pas les réécrire : ceux qui existent déjà et sont corrects restent tels quels).

**Règle d'application (à suivre pour les Tasks 8, 9 et 10)** :
1. Pour **chaque** entité de la liste, lire son fichier `*Configuration.cs` dans `src/GenieSoft.Persistence.Commun/Configurations/` et relever **exactement** les `HasMaxLength(n)` et `HasColumnType("decimal(p,s)")` — **la liste ci-dessous vient d'un balayage et peut contenir une erreur ; la configuration fait foi**.
2. **Ne contrôler que les propriétés de type `string` (ou `string?`) et `decimal`/`decimal?`.** Les propriétés de type **enum** (`Statut`, `Cycle`, `TypeEnseignement`, `TypeInscription`, `StatutInscription`, `StatutPresence`, etc.) sont stockées en chaîne mais ne peuvent pas dépasser la limite : ne rien faire pour elles. Idem pour `Guid`, `DateTime`, `bool`, `int`.
3. Poser le contrôle dans le constructeur **avant toute affectation de champ** (même endroit que les contrôles existants) et dans chaque **méthode publique de modification** qui écrit une propriété bornée (ex. `Annuler(motif, …)` → `MotifAnnulation`). Lire chaque fichier en entier pour repérer ces méthodes.
4. Ne pas toucher aux entités dont les seuls champs bornés sont déjà contrôlés (`Eleve`, `Enseignant`, `Matiere`, `ModePaiement`, `Classe.Nom`, `Evaluation.Nom`, `Paiement`, `Recu` constructeur, `Utilisateur` nom/nom complet, `TypeEvaluation`… — vérifier en lisant, ne pas se fier à cette liste).
5. Test par entité (fichier de tests existant, même style) : pour chaque champ borné, **la limite exacte est acceptée et limite + 1 est refusée** (`Assert.Throws<DomainException>`), avec des valeurs valides pour tous les autres arguments. Pour une méthode de modification : même paire. Un `[Theory]` peut regrouper les champs d'une entité.
6. **Aucune modification de comportement** pour des valeurs valides : les constructeurs existants et les jeux de test existants (`HasData` des graines n'utilisent pas les constructeurs) doivent continuer à passer.

Liste du lot A (champ : limite d'après le balayage — **à revérifier dans la configuration**) : `AffectationEnseignant` (Coefficient et HeuresParSemaine decimal(5,2)) ; `AlerteAbsence` (TypeAlerte 30, Message 500 si ce sont des `string`) ; `AnneeScolaire` (Libelle 50) ; `Appareil` (NomAppareil 150, TypeAppareil 50) ; `AutorisationSortie` (Motif 500, NomPersonneAutorisee 150, Telephone 30) ; `BaremeNotation` (NoteMaximale decimal(5,2), RegleArrondi 20) ; `Bulletin` ; `Classe` (compléter ce qui manque, `Nom` est déjà contrôlé) ; `CoefficientMatiere` (Coefficient decimal(5,2)) ; `CreneauEdt` (Salle 100) ; `DocumentEleve` (CheminFichier 500) ; `DocumentGenere` (**déjà fait** : `TypeDocument` ; `CheminFichier` non modifiable) ; `Echeancier` (MontantPaye et Solde decimal(12,2) — **uniquement si une méthode publique les écrit avec une valeur non bornée par construction**, `AppliquerPaiement` borne déjà par `Solde` ; conclure et documenter dans le rapport) ; `EtablissementCycleActif` ; `Filiere` (Nom 150) ; `GabaritBulletin` (Nom 150) ; `HistoriqueScolaire` (AnneeScolaire 20, NomEtablissement 200, NiveauClasse 50, MoyenneGenerale decimal(5,2), Decision 200) ; `HistoriqueStatutEleve` (AncienStatut 50, NouveauStatut 50).

- [ ] **Step 1 : `GardeTests` (RED)** : longueur exacte acceptée / +1 refusée / `null` accepté ; `Montant(999.99m, 5, 2, "x")` accepté, `1000m` refusé, négatif symétrique, `Montant(9_999_999_999.99m, 12, 2, …)` accepté. `dotnet test tests/GenieSoft.Domain.Tests --filter "FullyQualifiedName~GardeTests"`.
- [ ] **Step 2 : `Garde`** puis GREEN.
- [ ] **Step 3 : entités du lot A** selon la règle ci-dessus, **une entité à la fois** : test RED de l'entité → contrôle → GREEN (lancer `--filter "FullyQualifiedName~<Entite>Tests"`).
- [ ] **Step 4 : régression ciblée** : `dotnet test tests/GenieSoft.Domain.Tests` **entier est acceptable ici** (≈ 0,5 s, aucune base) ; pas d'autre suite.
- [ ] **Step 5 : rapport** : tableau `entité / champ / limite lue dans la configuration / contrôle ajouté (constructeur, méthode) / ignoré parce que enum ou déjà contrôlé`.
- [ ] **Step 6 : commit** — `feat(domain): assistant Garde et bornes de longueur/précision, entités A à H`

---

### Task 9: Bornes — lot B (entités I à P)

**Files:** mêmes règles que la Task 8 (`Garde` existe désormais ; ne pas le modifier).

Liste du lot B (à revérifier dans les configurations) : `IncidentDisciplinaire` (Lieu 200) ; `Inscription` (aucune chaîne libre attendue : enums → sans doute rien à faire, le dire) ; `JournalAudit` (Action 100, Module 50, TypeEntite 50) ; `JournalAuditNotes` (Action 50, Motif 500, deux decimal(5,2)) ; `LigneBulletin` (NomMatiere 150, NomEnseignant 200, Appreciation 500, trois decimal(5,2)) ; `MotifAbsence` (Code 50, Libelle 150) ; `NiveauClasse` (Nom 50) ; `Note` (Valeur decimal(5,2)) ; `PeriodeFrais` (Code 50, Libelle 150) ; `PeriodeNotation` (Nom 50) ; `Permission` (Module 50, Action 50, Portee 50 — graines : contrôle de constructeur seulement, aucun impact sur `HasData`) ; `Presence` (JustificationStatut si `string`, sinon rien).

- [ ] **Step 1** : pour chaque entité, test RED → contrôle → GREEN (filtre par entité).
- [ ] **Step 2** : `dotnet test tests/GenieSoft.Domain.Tests` (entier acceptable, ≈ 0,5 s).
- [ ] **Step 3** : rapport au même format que la Task 8.
- [ ] **Step 4 : commit** — `feat(domain): bornes de longueur/précision, entités I à P`

---

### Task 10: Bornes — lot C (entités R à Z et compléments)

**Files:** mêmes règles que la Task 8.

Liste du lot C (à revérifier) : `Recu` (`MotifAnnulation` 250 dans `Annuler` — la seule méthode de modification ; constructeur déjà fait) ; `Role` (Code 50, Nom 100) ; `Sanction` (MotifAnnulation 500 dans la méthode d'annulation) ; `StatutEleve` et `StatutEnseignant` (Code 50, Libelle 100) ; `SyntheseBulletin` (deux decimal(5,2), CommentaireDirection 1000, Decision 500 si `string`) ; `SyntheseFinanciereEleve` (trois decimal(12,2), dans le constructeur **et** `Recalculer`) ; `SynthesePeriodeEleve` (MoyenneGenerale decimal(5,2)) ; `Tuteur` (Prenom 100, Nom 100, LienParente 50, Telephone 20) ; `TypeDocument` (Nom 100) ; `TypeEvaluation` (déjà partiellement fait : vérifier) ; `TypeFiliere` (Code 50, nom/libellé 100) ; `TypeFrais` (Nom 150, Code 50, MontantDefaut decimal(12,2)) ; `TypeIncident`, `TypeSanction` (Code 50, Libelle 150) ; `Utilisateur` (`Telephone` 30, `Email` 200 si ces propriétés existent et sont écrites par le constructeur ; ne pas toucher au mot de passe) ; `Evaluation` (compléter si un champ borné reste libre).

- [ ] **Step 1** : chaque entité, test RED → contrôle → GREEN (filtre par entité).
- [ ] **Step 2** : `dotnet test tests/GenieSoft.Domain.Tests` (entier acceptable) puis `dotnet build src/GenieSoft.Client/GenieSoft.Client.Data` et `dotnet build src/GenieSoft.Api` (0 erreur : les entités sont compilées par tous les projets).
- [ ] **Step 3** : rapport au même format ; y ajouter le **tableau récapitulatif des 3 lots** (nombre d'entités examinées / modifiées / ignorées et pourquoi) pour la revue finale.
- [ ] **Step 4 : commit** — `feat(domain): bornes de longueur/précision, entités R à Z et compléments`
