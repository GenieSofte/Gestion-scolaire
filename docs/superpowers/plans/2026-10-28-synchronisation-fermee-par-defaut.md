# Synchronisation fermée par défaut — plan d'implémentation

> **Pour l'exécutant :** sous-compétence requise : superpowers:subagent-driven-development (recommandé) ou superpowers:executing-plans, tâche par tâche. Les étapes utilisent des cases à cocher (`- [ ]`).

**But :** à la poussée générique (`POST api/sync/push`), toute écriture sur une table est refusée sauf si une décision explicite l'autorise. Cette décision est soit un droit, soit « ouverte à tout compte connecté », pour chaque table et chaque opération.

**Architecture :** les décisions sortent de `PousserChangementsHandler` et vont dans une classe statique `DroitsPoussee`. Pour chaque table et chaque opération (`Creation` / `Modification`), elle donne `Refusee`, `Ouverte` ou une liste de droits (un seul suffit). Une table absente donne `Refusee`. Un test d'inventaire impose une décision écrite pour chacune des 73 tables synchronisées. Une table ajoutée plus tard sans décision fait donc échouer la suite, au lieu d'être ouverte en silence.

**Technique :** .NET 10 (`~/.dotnet/dotnet`, SDK 10.0.402 ; le `dotnet` du système est le SDK 8 et échoue), xUnit v3, Moq, EF Core. Les tests d'intégration utilisent PostgreSQL (fixture `PostgreSql`, Docker requis).

**Origine :** audit de sécurité du 2026-10-28 (journal de `COLLABORATEUR-DEMARRAGE.md`, `PLAN/PROGRESSION.md` « Audit de sécurité général »). Les étapes 1 et 2 sont faites (`a9b8ec9`, `e730d8e`). Ce plan est l'étape 3.

## Contraintes globales

- Ne jamais pousser vers origin. Commits locaux seulement, avec la ligne `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Indexer ses fichiers par chemin explicite, jamais `git add -A` ni `git commit -a`. Le poste a un dossier personnel chiffré qui fait paraître modifiés des fichiers intacts.
- Chaque commit est noté dans `COLLABORATEUR-DEMARRAGE.md` (section 7 journal, section 3 exception de zone) et dans `PLAN/PROGRESSION.md`.
- Les permissions sont celles de l'utilisateur **connecté au moment de la poussée** (`request.Permissions`). Ce choix est inchangé.
- Le protocole du poste est la version 2 (`MoteurSynchronisation`, `VersionProtocole: 2`) : un changement refusé devient « Rejeté » sans bloquer les autres.
- Le poste n'envoie jamais les suppressions définitives (`OutboxSaveChangesInterceptor` ne prend que `Added`/`Modified`). Les suppressions logiques (`MarquerSupprime`, `Restaurer`) arrivent comme des `Modification`.
- Une seule exécution filtrée des tests après chaque correction, sans relance « pour la stabilité ».
- Messages de refus en français, sur le modèle existant : « Vous n'avez pas la permission nécessaire pour synchroniser cette modification (table). Demandez à un administrateur de le faire. »

## Décisions par table (inventaire du 2026-10-28)

Inventaire fait dans le code du poste (`src/GenieSoft.Client`, hors tests). Il couvre les `new T(...)`, les fabriques `T.Methode(...)`, les méthodes d'entité appelées et `MarquerSupprime`/`Restaurer`. Les 29 tables déjà contrôlées dans les deux sens restent telles quelles.

### Déjà bloquées avant la liste (inchangé)
`appareil`, `utilisateur`, `utilisateurrole`, `role`, `rolepermission`, `permission`. `paiement` et `recu` restent refusés en modification.

### Tables qu'aucun chemin du poste n'écrit : `Refusee` en création et en modification
Elles s'écrivent par le serveur, en ligne, ou ne s'écrivent jamais. Leurs dépôts locaux (`Local*Repository.Ajouter`) n'ont aucun appelant.

`alerteabsence`, `autorisationsortie`, `baremenotation`, `bulletin` (création ; la génération est en ligne), `documenteleve`, `etablissement` (création : l'amorçage passe par le serveur), `historiquescolaire`, `incidentdisciplinaire`, `journalconflit`, `journalsynchronisation`, `lignebulletin`, `motifabsence`, `sanction`, `synthesebulletin`, `syntheseperiodeeleve`, `typedocument`, `typeincident`, `typesanction`.

### Créations à ouvrir avec un droit

| Table | Droits acceptés (un seul suffit) | Chemin légitime sur le poste |
|---|---|---|
| `eleve` | `eleve.creer` | `ServiceElevesLocal.CreerEleveAsync` (formulaire et import) |
| `enseignant` | `enseignant.creer` | `ServiceEnseignantsLocal.CreerEnseignantAsync` |
| `enseignantmatiere` | `enseignant.creer`, `enseignant.modifier` | création et modification d'un enseignant |
| `photoeleve` | `eleve.creer`, `eleve.modifier` | `ServicePhotoEleve.EnregistrerAsync` (nouvel élève, puis fiche) |
| `historiquestatuteleve` | `eleve.changer_statut` | `ServiceElevesLocal.ChangerStatutAsync` (ligne 97) |
| `presence` | `presence.creer` | `ServicePresencesLocal.CreerPresenceAsync` (l'appel) |
| `historiquepresence` | `presence.creer`, `presence.modifier`, `presence.justifier` | les trois méthodes d'écriture de `ServicePresencesLocal` |
| `journalauditnotes` | `note.creer`, `note.modifier`, `evaluation.modifier`, `evaluation.valider` | `ServiceNotesLocal`, `ServiceChoixNotesLocal` |

### Créations `Ouverte` (tout compte connecté)
- `journalaudit` : écrit par `JournalAuditDecisions.Ajouter` dans n'importe quel service. **Limite connue, à noter dans le journal** : le `UtilisateurId` d'une entrée poussée est déclaratif. Un poste trafiqué peut attribuer une entrée à un autre compte de la même école. Le corriger demanderait de signer les entrées sur le poste ; c'est hors de ce plan.
- `acceptationconditions` : déjà revalidée par `ValiderAcceptationConditions` (l'utilisateur de la ligne doit être l'appelant).

### Modifications à ouvrir avec un droit
| Table | Droits acceptés | Chemin légitime |
|---|---|---|
| `presence` | `presence.modifier`, `presence.justifier` | `ModifierPresenceAsync`, `JustifierAsync`. La règle de justification de `a9b8ec9` reste en plus. |

### Modifications `Refusee` (création seulement, aucune modification sur le poste)
`acceptationconditions`, `coefficientmatiere`, `documentgenere`, `elevetuteur`, `enseignantmatiere`, `etablissementcycleactif`, `etablissementtypeenseignementactif`, `historiquepresence`, `historiquestatuteleve`, `inscription`, `journalaudit`, `journalauditnotes`, `statuteleve`, `statutenseignant`, `tuteur`, `typefiliere`, ainsi que toutes les tables « jamais écrites » ci-dessus.

> La tâche 3 revérifie chacune de ces lignes par une recherche dans le code avant de figer la décision. Une seule modification légitime trouvée fait passer la table dans le tableau des droits, avec le droit que vérifie le service local.

---

### Tâche 1 : extraire les décisions dans `DroitsPoussee`, sans changer le comportement

**Fichiers :**
- Créer : `src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/DroitsPoussee.cs`
- Modifier : `src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/PousserChangementsHandler.cs` (les tableaux `PermissionsCreationParTable` et `PermissionsModificationParTable`, `ExigerPermissionDeSynchronisation`, `TablesDesDroits`, `TablesSansModificationDepuisUnPoste`)
- Modifier : `src/GenieSoft.Domain/Common/EntitesSynchronisables.cs` (ajout de `NomsDeTables`)
- Test : `tests/GenieSoft.Application.Tests/Synchronisation/DroitsPousseeTests.cs`

**Interfaces :**
- Produit :
  ```csharp
  public enum NatureDecisionPoussee { Refusee, Ouverte, ParDroits }
  public sealed record DecisionPoussee(NatureDecisionPoussee Nature, IReadOnlyList<string> Droits);
  public static class DroitsPoussee
  {
      public static DecisionPoussee Decision(string nomTable, string typeOperation);   // typeOperation : "Creation" ou autre = modification
      public static void Exiger(IReadOnlyList<string>? permissionsAppelant, string nomTable, string typeOperation); // lève DomainException
      public static IReadOnlyCollection<string> TablesDecidees(string typeOperation);
  }
  // EntitesSynchronisables
  public static IReadOnlyCollection<string> NomsDeTables { get; }
  ```

- [ ] **Étape 1 : écrire le test qui fige le comportement actuel.** Il porte sur un échantillon : `classe` en création → `ParDroits ["classe.creer"]` ; `eleve` en création → `Ouverte` (comportement actuel, la tâche 3 le change) ; `role` → `Refusee` ; `paiement` en modification → `Refusee`.
  ```csharp
  [Theory]
  [InlineData("classe", "Creation", NatureDecisionPoussee.ParDroits)]
  [InlineData("role", "Creation", NatureDecisionPoussee.Refusee)]
  [InlineData("paiement", "Modification", NatureDecisionPoussee.Refusee)]
  public void Decision_actuelle_preservee(string table, string operation, NatureDecisionPoussee attendue) =>
      Assert.Equal(attendue, DroitsPoussee.Decision(table, operation).Nature);
  ```
- [ ] **Étape 2 :** `~/.dotnet/dotnet test tests/GenieSoft.Application.Tests --filter "FullyQualifiedName~DroitsPousseeTests"`. Attendu : échec de compilation (`DroitsPoussee` n'existe pas).
- [ ] **Étape 3 :** déplacer les deux dictionnaires et les deux ensembles dans `DroitsPoussee`, en gardant leurs commentaires. Écrire `Decision` : table bloquée → `Refusee` ; table « paiement/reçu » en modification → `Refusee` ; présente dans le tableau → `ParDroits` ; **absente → `Ouverte` pour l'instant**. Le handler appelle `DroitsPoussee.Exiger`. Les deux `throw` dédiés (rôles, paiement/reçu) gardent leurs messages actuels.
- [ ] **Étape 4 :** lancer `PousserChangementsHandlerTests` et `DroitsPousseeTests`. Attendu : tous verts, 745 tests Application.
- [ ] **Étape 5 : commit** `refactor(sync): decisions de droits de la poussee dans DroitsPoussee`.

### Tâche 2 : le filet de sécurité, un test d'inventaire

**Fichiers :**
- Test : `tests/GenieSoft.Application.Tests/Synchronisation/DroitsPousseeTests.cs`
- Test : `tests/GenieSoft.Infrastructure.Tests/Synchronisation/DroitsPousseeCodesTests.cs`

- [ ] **Étape 1 : test d'inventaire.** Chaque table de `EntitesSynchronisables.NomsDeTables` doit avoir une décision **écrite** pour chacune des deux opérations : présente dans `TablesDecidees(op)`. La décision implicite « absente » ne compte pas.
  ```csharp
  [Theory]
  [InlineData("Creation")]
  [InlineData("Modification")]
  public void Chaque_table_synchronisee_a_une_decision_ecrite(string operation)
  {
      var sansDecision = EntitesSynchronisables.NomsDeTables.Except(DroitsPoussee.TablesDecidees(operation)).Order().ToArray();
      Assert.True(sansDecision.Length == 0, $"Tables sans décision en {operation} : {string.Join(", ", sansDecision)}");
  }
  ```
- [ ] **Étape 2 : test des codes de droit.** Il vit dans Infrastructure.Tests, qui voit le modèle EF. Chaque droit cité par `DroitsPoussee` doit exister dans les permissions semées, lues avec `contexte.Model.FindEntityType(typeof(Permission))!.GetSeedData()` sous la forme `module.action`. Une faute de frappe dans un code rendrait sinon la table refusée à tous.
- [ ] **Étape 3 :** lancer les deux tests. Attendu : le premier **échoue** et liste les 38 tables en création et les 41 en modification (environ ; la liste exacte est le rapport attendu). Le second passe.
- [ ] **Étape 4 :** ne pas commiter le test rouge seul ; il est commité avec la tâche 3.

### Tâche 3 : écrire toutes les décisions et fermer par défaut

**Fichiers :**
- Modifier : `DroitsPoussee.cs`
- Modifier : `tests/GenieSoft.Application.Tests/Synchronisation/PousserChangementsHandlerTests.cs`

- [ ] **Étape 1 : revérifier chaque modification « Refusee ».** Pour chaque table de la section « Modifications Refusee », lancer :
  ```bash
  SRC=$(find src/GenieSoft.Client -name '*.cs' -not -path '*Tests*' -not -path '*/Migrations/*' -not -path '*/obj/*')
  M=$(grep -oE "public void [A-Za-z]+" src/GenieSoft.Domain/Entities/<Type>.cs | awk '{print $3}' | paste -sd'|')
  grep -n -E "\.($M|MarquerSupprime|Restaurer)\(" $(grep -lw "<Type>" $SRC)
  ```
  Lire chaque occurrence et noter dans le commentaire de la décision le résultat : « aucune modification sur le poste (vérifié le …) » ou le chemin trouvé.
- [ ] **Étape 2 : tests de refus**, un `Theory` par catégorie dans `PousserChangementsHandlerTests`, sur le patron `Handle_refuse_toute_poussee_sur_les_roles_et_les_droits` (classe `Contexte`, `Assert.ThrowsAsync<DomainException>`, `Registre.Verify(Ajouter, Never)`) :
  - les 18 tables « jamais écrites », en création et en modification, même avec `etablissement.modifier` ;
  - les créations à droit : refus sans le droit, et un cas accepté avec le droit pour `eleve` et `presence` (avec un `ChangementEntrantDto` complet, sur le modèle de `CreationEleve`) ;
  - les modifications refusées : `inscription`, `coefficientmatiere`, `journalaudit` (un journal d'audit ne se réécrit pas).
- [ ] **Étape 3 :** lancer les tests. Attendu : les nouveaux échouent.
- [ ] **Étape 4 : implémenter.** Ajouter les décisions des tableaux ci-dessus dans `DroitsPoussee` et passer « absente » à `Refusee`. Mettre à jour le commentaire de tête : il disait qu'une table absente était acceptée « sans risque puisqu'aucun client ne poussera jamais ce cas ». Le remplacer par la règle « fermé par défaut » et la raison (poste trafiqué). Supprimer le commentaire périmé qui dit qu'« il n'existe pas de permission eleve.creer ni enseignant.creer ».
- [ ] **Étape 5 :** lancer les tests Application. Attendu : tout vert, inventaire compris. Corriger les anciens tests qui poussaient sans droit en leur donnant le droit qu'aurait un vrai poste (comme pour `paiement.creer` dans `e730d8e`), sans affaiblir ce qu'ils vérifient.
- [ ] **Étape 6 :** lancer une fois `tests/GenieSoft.Infrastructure.Tests --filter "FullyQualifiedName~PousserChangements"` (PostgreSQL). Attendu : vert.
- [ ] **Étape 7 : commit** `fix(sync): poussee fermee par defaut, une decision ecrite par table`.

### Tâche 4 : gardes locales sur les chemins qui n'en avaient pas

Sans elles, le poste honnête accepte l'écriture, puis la synchronisation la rejette : l'utilisateur voit une anomalie au lieu d'un refus clair au moment d'agir.

**Fichiers :**
- Modifier : `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceElevesLocal.cs` (`CreerEleveAsync` : `eleve.creer`)
- Modifier : `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEnseignantsLocal.cs` (`CreerEnseignantAsync` : `enseignant.creer`)
- Modifier : `src/GenieSoft.Client/GenieSoft.Client/Services/ServicePresencesLocal.cs` (`CreerPresenceAsync` : `presence.creer` ; `ModifierPresenceAsync` : `presence.modifier`)
- Modifier : `src/GenieSoft.Client/GenieSoft.Client/Services/ServicePaiementsLocal.cs` (`CreerPaiementAsync`, `CreerPaiementsAsync` : `paiement.creer`)
- Modifier : `src/GenieSoft.Client/GenieSoft.Client/Services/CodesPermission.cs` (ajouter les constantes manquantes : `EleveCreer`, `EnseignantCreer`, `PresenceCreer`, `PresenceModifier`)
- Test : `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceElevesLocalDroitsTests.cs`, `ServiceEnseignantsLocalDroitsTests.cs`, `ServicePresencesLocalDroitsTests.cs`, `ServicePaiementsLocalDroitsTests.cs`

- [ ] **Étape 1 : tests**, sur le patron de `ServiceClassesLocalDroitsTests` (`[Collection("État applicatif statique séquentiel")]`, `SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", [])`, message exact) :
  ```csharp
  [Fact]
  public async Task CreerEleveAsync_sans_la_permission_est_refuse()
  {
      ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
      SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);
      var ex = await Assert.ThrowsAsync<DomainException>(() => new ServiceElevesLocal().CreerEleveAsync(RequeteValide(), Ct));
      Assert.Equal("Vous n'avez pas le droit d'enregistrer un élève. Demandez à un administrateur de le faire.", ex.Message);
  }
  ```
  Écrire un test de refus par méthode gardée.
- [ ] **Étape 2 :** lancer les tests. Attendu : échec (aucune garde).
- [ ] **Étape 3 :** ajouter `GardeDroits.Exiger(CodesPermission.X, GardeDroits.MessageRefus("…"))` en première ligne de chaque méthode.
- [ ] **Étape 4 : chercher les tests existants cassés.** Ce sont les tests de ViewModel qui appellent ces services sans ouvrir de session avec le droit (`FinancesViewModelTests`, `ElevesNouveauViewModelTests`, `ImporterElevesViewModelTests`, `PresencesViewModelTests`…). Lancer `GenieSoft.Client.Tests` filtré sur ces classes, puis donner à leur session le droit du rôle qui fait réellement l'action.
- [ ] **Étape 5 : contrôler l'interface.** Les écrans qui proposent ces actions doivent les masquer ou les désactiver sans le droit. Lister les `PeutX` existants (`grep -n "Peut" ViewModels/Eleves/*.cs ViewModels/Presences/*.cs ViewModels/Finances/*.cs`). Si un bouton reste visible sans le droit, **ne pas modifier l'interface** : c'est la zone du collègue. Le noter dans le journal pour lui.
- [ ] **Étape 6 : commit** `fix(securite): gardes locales sur eleve, enseignant, presence et paiement`.

### Tâche 5 : preuve de bout en bout par l'Api

**Fichiers :**
- Test : `tests/GenieSoft.Api.Tests/SyncControllerDroitsTests.cs`, sur le modèle des tests Api qui obtiennent un jeton (`ObtenirJetonAdministrateurAsync` dans `UtilisateursControllerTests`)

- [ ] **Étape 1 :** écrire deux tests qui passent par le vrai `POST api/sync/push` et le vrai jeton :
  - un compte « Enseignant » pousse la création d'un `paiement` → résultat `Rejete` avec un motif de permission, et aucun paiement en base ;
  - le même compte pousse la création d'une `rolepermission` → `Rejete`.
- [ ] **Étape 2 :** lancer une fois. Attendu : vert, puisque les tâches 1 à 3 et `e730d8e` sont faites. Un test rouge ici signale un écart entre le handler et le contrôleur, par exemple des permissions mal transmises par `SyncController`.
- [ ] **Étape 3 : commit** `test(sync): refus de bout en bout d'une poussee non autorisee`.

### Tâche 6 : documentation

- [ ] Mettre à jour `COLLABORATEUR-DEMARRAGE.md` :
  - section 3 : passer l'exception à ✅ et ajouter la règle « **toute nouvelle table synchronisée exige une décision dans `DroitsPoussee`**, sinon le test d'inventaire échoue » ;
  - section 7 : les commits, la limite `journalaudit`, les écrans signalés à la tâche 4 étape 5.
- [ ] `PLAN/PROGRESSION.md` : étape 3 de l'audit → ✅.
- [ ] Commit `docs: synchronisation fermee par defaut (journal, progression, section 3)`, puis `git fetch -q . main:integration/fusion-2026-09-22`.

## Ce que ce plan ne couvre pas
- **Étape 4 de l'audit** : limite de débit par adresse réelle derrière Render (`X-Forwarded-For`). Ce sera un plan court, à part.
- **Contrôle champ par champ.** Un compte qui a le droit de modifier une table peut changer n'importe quel champ public, à part les champs réservés au serveur (`ChampsServeurAuthoritatifsParTable`). Pour aller plus loin, il faudrait une liste de champs par droit.
- **Signature des entrées du journal d'audit.**
