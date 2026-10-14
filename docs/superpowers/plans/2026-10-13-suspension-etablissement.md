# Suspension d'un établissement Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Ajouter au dashboard de contrôle l'action manquante "suspendre un
établissement" (couper tout accès à l'Api, réversible, avec motif
obligatoire), symétrique à ce qui existe déjà pour la validation d'un
appareil.

**Architecture:** `Etablissement` (Domain) gagne un statut `EstSuspendu`/
`MotifSuspension`/`DateSuspension`. Le SEUL point de contrôle est
l'émission du jeton JWT (`AuthentifierUtilisateurHandler`) : un
établissement suspendu ne peut plus se connecter, mais une session déjà
ouverte n'est jamais interrompue (boucle de synchro intouchée). La
suspension/réactivation se fait exclusivement depuis le dashboard de
contrôle via un nouvel endpoint à clé secrète dédiée — jamais via le
compte JWT de l'établissement.

**Tech Stack:** .NET 10, EF Core (Postgres côté serveur, SQLite côté
client — deux historiques de migrations séparés), ASP.NET Core Minimal
RateLimiting, Avalonia (client desktop), ASP.NET Core Razor Pages
(dashboard de contrôle), xUnit v3 + Moq.

**Spec:** `docs/superpowers/specs/2026-10-13-suspension-etablissement-design.md`

## Global Constraints

- Nommage français partout (classes, méthodes, colonnes `snake_case` en base).
- TDD : écrire le test, le voir échouer, implémenter, le voir passer, committer.
- Un commit par tâche.
- **Toute migration touchant une classe de configuration partagée
  (`GenieSoft.Persistence.Commun/Configurations/*`) doit être générée DEUX
  FOIS** : `PATH="/home/sidikou/.dotnet:$PATH" /home/sidikou/.dotnet/dotnet ef migrations add <nom>
  --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api` ET
  `PATH="/home/sidikou/.dotnet:$PATH" /home/sidikou/.dotnet/dotnet ef migrations add <nom>
  --project src/GenieSoft.Client/GenieSoft.Client.Data` — sinon le client
  plante au démarrage avec `PendingModelChangesWarning` (RAPPORT.md §90,
  incident réel déjà survenu sur ce projet).
- Utiliser `/home/sidikou/.dotnet/dotnet` pour tout build/test (le `dotnet`
  du PATH résout vers une version de SDK incompatible avec net10.0) ;
  préfixer `PATH="/home/sidikou/.dotnet:$PATH"` spécifiquement pour les
  commandes `dotnet ef`.
- `Etablissement.EstSuspendu` ne doit jamais pouvoir être levé/baissé via
  le compte JWT de l'établissement lui-même — exclusivement via le canal
  dashboard-vers-Api à clé secrète dédiée (**nouvelle** clé, distincte de
  `X-Cle-Dashboard-Appareils`).
- La vérification de suspension a lieu UNE SEULE FOIS, à l'émission du
  jeton JWT (`AuthentifierUtilisateurHandler`) — jamais dans la boucle de
  synchronisation (`MoteurSynchronisation`), ni via un middleware global
  appliqué à chaque requête. Une session déjà ouverte avant la suspension
  continue de fonctionner jusqu'à sa propre expiration ou une
  reconnexion explicite.
- Le rôle Postgres `dashboard_lecture` a déjà `GRANT SELECT` sur TOUTE la
  table `etablissement` (pas colonne par colonne) — les nouvelles colonnes
  de ce chantier sont donc déjà lisibles par le dashboard sans migration
  SQL supplémentaire pour ce rôle.
- Tests filtrés uniquement à chaque tâche (`dotnet test <projet> --filter
  "FullyQualifiedName~<Nom>"`), jamais une suite complète sauf mention
  explicite.
- Jamais pousser vers un dépôt distant, ni fusionner — donner les
  commandes à l'utilisateur, ne jamais les exécuter soi-même.
- Avant chaque commit : `git branch --show-current` pour confirmer la
  branche attendue (le checkout peut être partagé avec l'utilisateur).
- Ne jamais ajouter d'entrée dans `COLLABORATEUR-DEMARRAGE.md` pendant
  l'exécution de ce plan — une seule entrée consolidée à la fusion.
- Ne jamais toucher `src/GenieSoft.Client/GenieSoft.Client/ViewModels/`,
  `Views/`, `Controls/` sans que CE plan l'exige explicitement (il l'exige
  pour la Tâche 5 ci-dessous, seule autorisée à y toucher dans ce chantier).

---

### Task 1: Domain — Etablissement.Suspendre/Reactiver

**Files:**
- Modify: `src/GenieSoft.Domain/Entities/Etablissement.cs`
- Test: `tests/GenieSoft.Domain.Tests/Entities/EtablissementTests.cs` (fichier existant — y ajouter les tests ci-dessous, ne pas le recréer)

**Interfaces:**
- Consumes : rien de nouveau.
- Produces : 3 nouvelles propriétés (`EstSuspendu`, `MotifSuspension`,
  `DateSuspension`) et 2 nouvelles méthodes (`Suspendre(string motif,
  DateTime maintenant)`, `Reactiver(DateTime maintenant)`). Task 2
  (persistance), Task 3 (Application) et Task 6 (dashboard) en dépendent
  directement.

- [ ] **Step 1: Écrire les tests qui échouent**

Lire d'abord `tests/GenieSoft.Domain.Tests/Entities/EtablissementTests.cs`
en entier pour connaître le gabarit réel des tests déjà présents (comment
un `Etablissement` de test est construit), puis ajouter :

```csharp
[Fact]
public void Suspendre_pose_le_statut_le_motif_et_la_date()
{
    var etablissement = new Etablissement(Guid.NewGuid(), "École Test", Secteur.Prive);
    var maintenant = DateTime.UtcNow;
    var versionAvant = etablissement.Version;

    etablissement.Suspendre("Impayé", maintenant);

    Assert.True(etablissement.EstSuspendu);
    Assert.Equal("Impayé", etablissement.MotifSuspension);
    Assert.Equal(maintenant, etablissement.DateSuspension);
    Assert.Equal(versionAvant + 1, etablissement.Version);
}

[Fact]
public void Suspendre_refuse_un_motif_vide()
{
    var etablissement = new Etablissement(Guid.NewGuid(), "École Test", Secteur.Prive);
    Assert.Throws<DomainException>(() => etablissement.Suspendre("", DateTime.UtcNow));
    Assert.Throws<DomainException>(() => etablissement.Suspendre("   ", DateTime.UtcNow));
    Assert.Throws<DomainException>(() => etablissement.Suspendre(null!, DateTime.UtcNow));
}

[Fact]
public void Suspendre_refuse_un_motif_de_501_caracteres()
{
    var etablissement = new Etablissement(Guid.NewGuid(), "École Test", Secteur.Prive);
    var motif = new string('a', 501);
    Assert.Throws<DomainException>(() => etablissement.Suspendre(motif, DateTime.UtcNow));
}

[Fact]
public void Suspendre_accepte_un_motif_de_exactement_500_caracteres()
{
    var etablissement = new Etablissement(Guid.NewGuid(), "École Test", Secteur.Prive);
    var motif = new string('a', 500);
    etablissement.Suspendre(motif, DateTime.UtcNow);
    Assert.Equal(motif, etablissement.MotifSuspension);
}

[Fact]
public void Reactiver_efface_le_statut_le_motif_et_la_date()
{
    var etablissement = new Etablissement(Guid.NewGuid(), "École Test", Secteur.Prive);
    var maintenant = DateTime.UtcNow;
    etablissement.Suspendre("Impayé", maintenant);
    var versionApresSuspension = etablissement.Version;

    etablissement.Reactiver(maintenant.AddDays(1));

    Assert.False(etablissement.EstSuspendu);
    Assert.Null(etablissement.MotifSuspension);
    Assert.Null(etablissement.DateSuspension);
    Assert.Equal(versionApresSuspension + 1, etablissement.Version);
}

[Fact]
public void Constructeur_initialise_est_suspendu_a_faux()
{
    var etablissement = new Etablissement(Guid.NewGuid(), "École Test", Secteur.Prive);
    Assert.False(etablissement.EstSuspendu);
    Assert.Null(etablissement.MotifSuspension);
    Assert.Null(etablissement.DateSuspension);
}
```

(Adapter le constructeur `new Etablissement(...)` et l'enum `Secteur` à la
signature réelle trouvée dans le fichier — ne pas deviner si elle diffère
de celle montrée ci-dessus.)

- [ ] **Step 2: Lancer les tests, vérifier qu'ils échouent**

```bash
/home/sidikou/.dotnet/dotnet test tests/GenieSoft.Domain.Tests --filter "FullyQualifiedName~EtablissementTests"
```
Attendu : échec (membres `EstSuspendu`/`Suspendre`/`Reactiver` inexistants).

- [ ] **Step 3: Implémenter**

Dans `Etablissement.cs`, ajouter après `GenerationMatriculeAutomatique` :

```csharp
    public bool EstSuspendu { get; private set; }
    public string? MotifSuspension { get; private set; }
    public DateTime? DateSuspension { get; private set; }
```

Ajouter après `ModifierParametresAcademiques` :

```csharp
    /// <summary>Coupe tout accès à l'Api pour cet établissement — vérifié
    /// exclusivement à l'émission du jeton JWT (AuthentifierUtilisateurHandler),
    /// jamais en continu : une session déjà ouverte n'est jamais interrompue
    /// (voir docs/superpowers/specs/2026-10-13-suspension-etablissement-design.md).
    /// Jamais invoquée via le compte JWT de l'établissement lui-même — exclusivement
    /// depuis le dashboard de contrôle, à clé secrète dédiée.</summary>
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

- [ ] **Step 4: Lancer les tests, vérifier qu'ils passent**

```bash
/home/sidikou/.dotnet/dotnet test tests/GenieSoft.Domain.Tests --filter "FullyQualifiedName~EtablissementTests"
```

- [ ] **Step 5: Commit**

```bash
git branch --show-current
git add src/GenieSoft.Domain/Entities/Etablissement.cs tests/GenieSoft.Domain.Tests/Entities/EtablissementTests.cs
git commit -m "feat(domain): Etablissement.Suspendre/Reactiver"
```

### Task 2: Persistence — migrations + pont de compatibilité des anciennes bases

**Files:**
- Modify: `src/GenieSoft.Persistence.Commun/Configurations/EtablissementConfiguration.cs`
- Create: migration `AjoutSuspensionEtablissement` dans
  `src/GenieSoft.Infrastructure/Persistence/Migrations/` ET dans
  `src/GenieSoft.Client/GenieSoft.Client.Data/Migrations/`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextMigrationTests.cs`

**Interfaces:**
- Consumes : les 3 propriétés ajoutées par Task 1.
- Produces : colonnes `est_suspendu`/`motif_suspension`/`date_suspension`
  sur `etablissement`, dans les deux bases.

- [ ] **Step 1: Étendre EtablissementConfiguration.cs**

Ajouter après la ligne `MaxAppareils` :

```csharp
        builder.Property(e => e.EstSuspendu).HasColumnName("est_suspendu").IsRequired().HasDefaultValue(false);
        builder.Property(e => e.MotifSuspension).HasColumnName("motif_suspension").HasMaxLength(500);
        builder.Property(e => e.DateSuspension).HasColumnName("date_suspension");
```

(`HasDefaultValue(false)` requis : `etablissement` n'est pas vide au
moment où cette migration s'applique, même raison que `StatutLicence`
dans le chantier licence-appareil.)

- [ ] **Step 2: Générer les deux migrations**

```bash
git branch --show-current
PATH="/home/sidikou/.dotnet:$PATH" /home/sidikou/.dotnet/dotnet ef migrations add AjoutSuspensionEtablissement --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api
PATH="/home/sidikou/.dotnet:$PATH" /home/sidikou/.dotnet/dotnet ef migrations add AjoutSuspensionEtablissement --project src/GenieSoft.Client/GenieSoft.Client.Data
```

Vérifier dans les deux fichiers `Up()` générés : 3 `AddColumn`, aucun
`DropColumn`. Aucun backfill nécessaire (`est_suspendu` par défaut
`false` convient à toutes les lignes existantes).

- [ ] **Step 3: Ajouter le garde de pont dans GenieSoftLocalDbContext.cs**

Lire d'abord les gardes déjà existants (`MarquerAjoutLicenceAppareilSiDejaPresente`,
`MarquerAjoutEmpreinteSecondaireAppareilSiDejaPresente`, et la méthode
`MigrerOuCreer` qui les appelle) pour suivre EXACTEMENT le même style —
en particulier leur forme désormais INCONDITIONNELLE (patcher toujours
colonne par colonne via `pragma_table_info`, puis TOUJOURS marquer la
migration appliquée), corrigée pendant le chantier licence-appareil après
qu'un bug ait montré que la forme conditionnelle pouvait planter.
`etablissement` est garantie déjà présente à ce point de `MigrerOuCreer`
(créée par `Etape6` de `MigrationsLocales`, qui tourne toujours avant tout
garde) — plus simple que le cas `appareil`, une seule table, pas de
coordination entre deux tables.

Ajouter la méthode (même fichier) :

```csharp
    /// <summary>Même pont que les gardes licence-appareil ci-dessus : une base
    /// ancienne en retard, jamais rattrapée, a déjà etablissement (créée par Etape6)
    /// mais pas forcément avec les 3 colonnes de suspension si cette base a été
    /// rattrapée avant l'introduction de ce chantier. Patch colonne par colonne
    /// (idempotent), puis marque toujours la migration appliquée.</summary>
    private static void MarquerAjoutSuspensionEtablissementSiDejaPresente(GenieSoftLocalDbContext contexte, System.Data.Common.DbConnection connexion)
    {
        AjouterColonneSiAbsenteGenerique(connexion, "etablissement", "est_suspendu", "INTEGER NOT NULL DEFAULT 0");
        AjouterColonneSiAbsenteGenerique(connexion, "etablissement", "motif_suspension", "TEXT NULL");
        AjouterColonneSiAbsenteGenerique(connexion, "etablissement", "date_suspension", "TEXT NULL");

        var fournisseur = ((IInfrastructure<IServiceProvider>)contexte).Instance;
        var historique = fournisseur.GetRequiredService<IHistoryRepository>();
        var migrations = fournisseur.GetRequiredService<IMigrationsAssembly>();
        var migrationId = migrations.Migrations.Keys.Single(id => id.EndsWith("_AjoutSuspensionEtablissement", StringComparison.Ordinal));

        try
        {
            contexte.Database.ExecuteSqlRaw(historique.GetInsertScript(new HistoryRow(migrationId, "10.0.12")));
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19) // SQLITE_CONSTRAINT
        {
            // Même cas de concurrence que MarquerInitialCreateCommeDejaAppliquee.
        }
    }
```

(`AjouterColonneSiAbsenteGenerique` doit déjà exister — c'est le nom
donné pendant le chantier licence-appareil à l'ancien
`AjouterColonneAppareilSiAbsente` généralisé pour prendre un nom de
table en paramètre. Si le fichier réel porte encore l'ancien nom
`AjouterColonneAppareilSiAbsente` non généralisé — vérifier par lecture
directe du fichier avant d'écrire ce Step — généraliser cette méthode
exactement comme déjà fait pour `appareil`, en gardant son unique appelant
existant fonctionnel.)

Ajouter l'appel dans `MigrerOuCreer`, juste après l'appel existant à
`MarquerAjoutEmpreinteSecondaireAppareilSiDejaPresente(contexte, connexion);` :

```csharp
                    MarquerAjoutSuspensionEtablissementSiDejaPresente(contexte, connexion);
```

- [ ] **Step 4: Trouver et mettre à jour les compteurs de test**

```bash
grep -n "Assert.Equal(1[0-9]," src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextMigrationTests.cs
```

Identifier la valeur actuelle (déjà incrémentée plusieurs fois pendant le
chantier licence-appareil) et l'incrémenter de 1 partout où elle apparaît
dans ce fichier. Mettre à jour aussi le commentaire qui énumère les
migrations par nom s'il existe, en y ajoutant `AjoutSuspensionEtablissement`.

- [ ] **Step 5: Lancer les tests**

```bash
/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~GenieSoftLocalDbContextMigrationTests"
```

- [ ] **Step 6: Commit**

```bash
git branch --show-current
git add src/GenieSoft.Persistence.Commun/Configurations/EtablissementConfiguration.cs src/GenieSoft.Infrastructure/Persistence/Migrations/ src/GenieSoft.Client/GenieSoft.Client.Data/Migrations/ src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoftLocalDbContext.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextMigrationTests.cs
git commit -m "feat(persistence): migrations pour la suspension d'établissement"
```

### Task 3: Application — commandes de suspension/réactivation + vérification à l'authentification

**Files:**
- Create: `src/GenieSoft.Application/Common/Exceptions/EtablissementSuspenduException.cs`
- Create: `src/GenieSoft.Application/Etablissements/Commands/SuspendreEtablissement/SuspendreEtablissementCommand.cs`
- Create: `src/GenieSoft.Application/Etablissements/Commands/SuspendreEtablissement/SuspendreEtablissementHandler.cs`
- Create: `src/GenieSoft.Application/Etablissements/Commands/ReactiverEtablissement/ReactiverEtablissementCommand.cs`
- Create: `src/GenieSoft.Application/Etablissements/Commands/ReactiverEtablissement/ReactiverEtablissementHandler.cs`
- Modify: `src/GenieSoft.Application/Utilisateurs/Commands/AuthentifierUtilisateur/AuthentifierUtilisateurHandler.cs`
- Test: `tests/GenieSoft.Application.Tests/Utilisateurs/AuthentifierUtilisateurHandlerTests.cs` (fichier existant — y ajouter les tests, lire d'abord son gabarit réel de mocks/fakes)
- Test: `tests/GenieSoft.Application.Tests/Etablissements/` (nouveau dossier — suivre la convention déjà utilisée pour `tests/GenieSoft.Application.Tests/Appareils/ChangerStatutLicenceAppareilHandlerTests.cs`)

**Interfaces:**
- Consumes : `Etablissement.Suspendre`/`Reactiver` (Task 1).
- Produces : `SuspendreEtablissementCommand(Guid EtablissementId, string Motif) : IRequest<Unit>`,
  `ReactiverEtablissementCommand(Guid EtablissementId) : IRequest<Unit>` —
  consommés par Task 4 (Api). `EtablissementSuspenduException(string Motif)`
  — consommée par Task 4 (middleware d'exceptions).

- [ ] **Step 1: Exception**

```csharp
namespace GenieSoft.Application.Common.Exceptions;

/// <summary>Levée par AuthentifierUtilisateurHandler quand l'établissement de
/// l'utilisateur est suspendu — avant même la vérification du mot de passe, même
/// position que CompteDesactiveException (voir docs/superpowers/specs/
/// 2026-10-13-suspension-etablissement-design.md).</summary>
public sealed class EtablissementSuspenduException(string motif)
    : Exception($"Établissement suspendu : {motif}")
{
    public string Motif { get; } = motif;
}
```

- [ ] **Step 2: Écrire le test qui échoue, pour AuthentifierUtilisateurHandler**

Lire `tests/GenieSoft.Application.Tests/Utilisateurs/AuthentifierUtilisateurHandlerTests.cs`
en entier pour connaître le gabarit réel (quels mocks/fakes sont déjà
construits pour `IUtilisateurRepository`, `IUtilisateurRoleRepository`,
etc.), puis ajouter, EN SUIVANT CE MÊME GABARIT (adapter les noms de
variables/mocks ci-dessous à ceux réellement utilisés dans le fichier) :

```csharp
[Fact]
public async Task Handle_leve_EtablissementSuspenduException_si_etablissement_suspendu()
{
    var etablissement = new Etablissement(Guid.NewGuid(), "École Test", Secteur.Prive);
    etablissement.Suspendre("Impayé", DateTime.UtcNow);
    var etablissementsMock = new Mock<IEtablissementRepository>();
    etablissementsMock.Setup(e => e.ObtenirParIdAsync(etablissement.Id, It.IsAny<CancellationToken>()))
        .ReturnsAsync(etablissement);
    // ... construire le reste des mocks (utilisateurs, hasher, etc.) selon le gabarit du fichier,
    // avec un utilisateur existant, actif, mot de passe CORRECT, pour prouver que la
    // suspension est détectée AVANT la vérification du mot de passe.

    var handler = new AuthentifierUtilisateurHandler(/* ... dépendances existantes ..., */ etablissementsMock.Object);

    await Assert.ThrowsAsync<EtablissementSuspenduException>(
        () => handler.Handle(new AuthentifierUtilisateurCommand(/* ... */), CancellationToken.None));
}

[Fact]
public async Task Handle_leve_EtablissementSuspenduException_meme_avec_un_mauvais_mot_de_passe()
{
    // Même arrangement que le test ci-dessus, mais avec un MAUVAIS mot de passe dans la
    // commande — doit lever EtablissementSuspenduException, PAS IdentifiantsInvalidesException,
    // puisque la vérification de suspension précède la vérification du mot de passe
    // (compromis déjà accepté pour CompteDesactiveException, documenté dans la spec).
}
```

- [ ] **Step 3: Lancer les tests, vérifier qu'ils échouent**

```bash
/home/sidikou/.dotnet/dotnet test tests/GenieSoft.Application.Tests --filter "FullyQualifiedName~AuthentifierUtilisateurHandlerTests"
```

- [ ] **Step 4: Implémenter**

Dans `AuthentifierUtilisateurHandler.cs`, ajouter `IEtablissementRepository
_etablissements` au constructeur (nouveau paramètre, même style que les
autres dépendances déjà injectées), et dans `Handle`, juste après la
vérification `if (!utilisateur.Actif) throw new CompteDesactiveException();`
et AVANT la vérification du mot de passe :

```csharp
        var etablissement = await _etablissements.ObtenirParIdAsync(utilisateur.EtablissementId, ct);
        if (etablissement is { EstSuspendu: true })
            throw new EtablissementSuspenduException(etablissement.MotifSuspension ?? "motif non précisé");
```

Créer les deux commandes/handlers, même patron exact que
`ChangerStatutLicenceAppareilCommand`/`Handler` (lire ce fichier d'abord) :

```csharp
using MediatR;

namespace GenieSoft.Application.Etablissements.Commands.SuspendreEtablissement;

public sealed record SuspendreEtablissementCommand(Guid EtablissementId, string Motif) : IRequest<Unit>;
```

```csharp
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Etablissements.Commands.SuspendreEtablissement;

public sealed class SuspendreEtablissementHandler : IRequestHandler<SuspendreEtablissementCommand, Unit>
{
    private readonly IEtablissementRepository _etablissements;
    private readonly IUnitOfWork _uow;

    public SuspendreEtablissementHandler(IEtablissementRepository etablissements, IUnitOfWork uow)
    {
        _etablissements = etablissements;
        _uow = uow;
    }

    public async Task<Unit> Handle(SuspendreEtablissementCommand request, CancellationToken ct)
    {
        var etablissement = await _etablissements.ObtenirParIdAsync(request.EtablissementId, ct)
            ?? throw new GenieSoft.Application.Common.Exceptions.RessourceReferenceeIntrouvableException("etablissement");

        etablissement.Suspendre(request.Motif, DateTime.UtcNow);
        await _uow.EnregistrerAsync(ct);
        return Unit.Value;
    }
}
```

```csharp
using MediatR;

namespace GenieSoft.Application.Etablissements.Commands.ReactiverEtablissement;

public sealed record ReactiverEtablissementCommand(Guid EtablissementId) : IRequest<Unit>;
```

```csharp
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Etablissements.Commands.ReactiverEtablissement;

public sealed class ReactiverEtablissementHandler : IRequestHandler<ReactiverEtablissementCommand, Unit>
{
    private readonly IEtablissementRepository _etablissements;
    private readonly IUnitOfWork _uow;

    public ReactiverEtablissementHandler(IEtablissementRepository etablissements, IUnitOfWork uow)
    {
        _etablissements = etablissements;
        _uow = uow;
    }

    public async Task<Unit> Handle(ReactiverEtablissementCommand request, CancellationToken ct)
    {
        var etablissement = await _etablissements.ObtenirParIdAsync(request.EtablissementId, ct)
            ?? throw new GenieSoft.Application.Common.Exceptions.RessourceReferenceeIntrouvableException("etablissement");

        etablissement.Reactiver(DateTime.UtcNow);
        await _uow.EnregistrerAsync(ct);
        return Unit.Value;
    }
}
```

Écrire aussi, dans le nouveau dossier
`tests/GenieSoft.Application.Tests/Etablissements/`, un fichier de test
pour chacun de ces deux handlers, même gabarit que
`ChangerStatutLicenceAppareilHandlerTests.cs` (lire ce fichier et le
dupliquer en adaptant) : cas "établissement existant" (l'état change et
`EnregistrerAsync` est appelé une fois) et cas "établissement introuvable"
(lève `RessourceReferenceeIntrouvableException`).

- [ ] **Step 5: Lancer les tests, vérifier qu'ils passent**

```bash
/home/sidikou/.dotnet/dotnet test tests/GenieSoft.Application.Tests --filter "FullyQualifiedName~AuthentifierUtilisateurHandlerTests|FullyQualifiedName~EtablissementHandlerTests|FullyQualifiedName~SuspendreEtablissement|FullyQualifiedName~ReactiverEtablissement"
```

- [ ] **Step 6: Commit**

```bash
git branch --show-current
git add src/GenieSoft.Application/Common/Exceptions/EtablissementSuspenduException.cs src/GenieSoft.Application/Etablissements/ src/GenieSoft.Application/Utilisateurs/Commands/AuthentifierUtilisateur/AuthentifierUtilisateurHandler.cs tests/GenieSoft.Application.Tests/
git commit -m "feat(application): commandes de suspension/réactivation, vérifiées à l'authentification"
```

### Task 4: Api — endpoint dashboard à clé secrète dédiée + mapping d'exception

**Files:**
- Modify: `src/GenieSoft.Api/Middleware/GestionnaireExceptionsGlobalMiddleware.cs`
- Create: `src/GenieSoft.Api/Controllers/EtablissementsSuspensionController.cs`
- Modify: `src/GenieSoft.Api/Program.cs`
- Modify: `src/GenieSoft.Api/appsettings.json`
- Modify: `src/GenieSoft.Api/appsettings.Development.json`
- Create: `tests/GenieSoft.Api.Tests/EtablissementsSuspensionControllerTests.cs`

**Interfaces:**
- Consumes : `SuspendreEtablissementCommand`/`ReactiverEtablissementCommand`,
  `EtablissementSuspenduException` (Task 3).
- Produces : `PUT api/etablissements/{id:guid}/suspension` — consommé par
  Task 6 (dashboard).

- [ ] **Step 1: Mapping d'exception**

Dans `GestionnaireExceptionsGlobalMiddleware.cs`, ajouter dans le `switch`,
juste après la ligne `CompteDesactiveException => (StatusCodes.Status403Forbidden, "Compte désactivé.", false),` :

```csharp
                EtablissementSuspenduException es => (StatusCodes.Status403Forbidden, es.Message, false),
```

- [ ] **Step 2: Nouveau contrôleur, même patron qu'AppareilsLicenceController.cs**

Lire `src/GenieSoft.Api/Controllers/AppareilsLicenceController.cs` en
entier d'abord, puis créer :

```csharp
using System.Security.Cryptography;
using System.Text;
using GenieSoft.Application.Etablissements.Commands.ReactiverEtablissement;
using GenieSoft.Application.Etablissements.Commands.SuspendreEtablissement;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace GenieSoft.Api.Controllers;

/// <summary>Options de configuration pour la suspension/réactivation d'un établissement
/// depuis le dashboard de contrôle (clé secrète dédiée, distincte de celle des appareils —
/// voir docs/superpowers/specs/2026-10-13-suspension-etablissement-design.md).</summary>
public sealed class DashboardEtablissementsOptions
{
    public const string Section = "DashboardEtablissements";

    public string CleSecrete { get; set; } = string.Empty;
}

/// <summary>Suspend ou réactive un établissement — SEULE écriture possible sur ce statut.
/// Jamais accessible via le compte JWT de l'établissement (sinon un établissement
/// suspendu pourrait s'auto-réactiver) : appelé exclusivement, serveur à serveur, par le
/// backend du dashboard de contrôle, jamais depuis un navigateur. Même patron que
/// AppareilsLicenceController.</summary>
[ApiController]
[Route("api/etablissements")]
public sealed class EtablissementsSuspensionController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly DashboardEtablissementsOptions _options;
    private readonly ILogger<EtablissementsSuspensionController> _logger;

    public EtablissementsSuspensionController(ISender mediateur, IOptions<DashboardEtablissementsOptions> options, ILogger<EtablissementsSuspensionController> logger)
    {
        _mediateur = mediateur;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>Suspend ou réactive un établissement. Retourne 401 si la clé est invalide
    /// ou manquante, 429 si la limite de débit est atteinte.</summary>
    [HttpPut("{id:guid}/suspension")]
    [AllowAnonymous]
    [EnableRateLimiting("dashboard-etablissements")]
    public async Task<ActionResult> ChangerSuspension(
        Guid id,
        [FromHeader(Name = "X-Cle-Dashboard-Etablissements")] string? cleDashboard,
        ChangerSuspensionRequeteApi requete,
        CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_options.CleSecrete) || cleDashboard is null ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(cleDashboard),
                Encoding.UTF8.GetBytes(_options.CleSecrete)))
        {
            _logger.LogWarning(
                "Tentative de changement de suspension avec clé invalide ou manquante depuis {AdresseIp}",
                HttpContext.Connection.RemoteIpAddress);
            return Unauthorized();
        }

        if (requete.Suspendu)
        {
            if (string.IsNullOrWhiteSpace(requete.Motif))
                return BadRequest(new { erreur = "Le motif de suspension est obligatoire." });

            await _mediateur.Send(new SuspendreEtablissementCommand(id, requete.Motif), ct);
        }
        else
        {
            await _mediateur.Send(new ReactiverEtablissementCommand(id), ct);
        }

        _logger.LogWarning(
            "Suspension changée pour l'établissement {EtablissementId} : {Statut}",
            id, requete.Suspendu ? $"Suspendu ({requete.Motif})" : "Réactivé");

        return NoContent();
    }
}

/// <summary>Corps de la requête pour suspendre/réactiver un établissement.</summary>
/// <param name="Suspendu">true = suspend l'établissement (Motif obligatoire), false = le réactive.</param>
/// <param name="Motif">Motif de la suspension — obligatoire si Suspendu est true, ignoré sinon.</param>
public sealed record ChangerSuspensionRequeteApi(bool Suspendu, string? Motif = null);
```

- [ ] **Step 3: Wiring Program.cs + appsettings**

Lire `src/GenieSoft.Api/Program.cs` lignes 1-60 pour voir le wiring exact
de `DashboardAppareilsOptions`/la policy `"dashboard-appareils"`. Ajouter,
même style, immédiatement après ces lignes :

```csharp
builder.Services.Configure<GenieSoft.Api.Controllers.DashboardEtablissementsOptions>(
    builder.Configuration.GetSection(GenieSoft.Api.Controllers.DashboardEtablissementsOptions.Section));
```

```csharp
var limitationDashboardEtablissementsPermitLimit = builder.Configuration.GetValue("LimitationDebit:DashboardEtablissements:PermitLimit", 20);
var limitationDashboardEtablissementsFenetreMinutes = builder.Configuration.GetValue("LimitationDebit:DashboardEtablissements:FenetreMinutes", 10);
```

```csharp
    options.AddPolicy("dashboard-etablissements", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "inconnu",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limitationDashboardEtablissementsPermitLimit,
            Window = TimeSpan.FromMinutes(limitationDashboardEtablissementsFenetreMinutes),
            QueueLimit = 0,
        }));
```

(ajouté dans le même bloc `builder.Services.AddRateLimiter(options => { ... })`,
juste après la policy `"dashboard-appareils"` déjà présente.)

Dans `appsettings.json`, ajouter après le bloc `"DashboardAppareils"` :

```json
  "DashboardEtablissements": {
    "CleSecrete": ""
  },
```

et dans la section `"LimitationDebit"`, ajouter après le bloc
`"DashboardAppareils"` (lire le fichier pour voir sa forme exacte avant
d'insérer) :

```json
    "DashboardEtablissements": {
      "PermitLimit": 20,
      "FenetreMinutes": 10
    }
```

Dans `appsettings.Development.json`, ajouter après le bloc
`"DashboardAppareils"` :

```json
  "DashboardEtablissements": {
    "CleSecrete": "cle-dashboard-etablissements-developpement-uniquement"
  }
```

(Cette valeur EXACTE doit être reproduite à l'identique dans le
`appsettings.Development.json` du dashboard, Task 6 — cohérence
vérifiée par la relecture de cette tâche-là.)

- [ ] **Step 4: Tests Api**

Lire `tests/GenieSoft.Api.Tests/AmorcageLimitationDebitTests.cs` en entier
(gabarit déjà établi pour ce type d'endpoint) et dupliquer pour
`EtablissementsSuspensionController`/`DashboardEtablissementsOptions`/
en-tête `X-Cle-Dashboard-Etablissements`/policy `dashboard-etablissements`,
avec au minimum : 401 en-tête absent, 401 clé incorrecte, 429 au-delà de
la limite de débit configurée, 204 avec la bonne clé pour une suspension
(motif fourni) ET pour une réactivation, 400 si `Suspendu: true` sans motif.

- [ ] **Step 5: Lancer les tests**

```bash
/home/sidikou/.dotnet/dotnet test tests/GenieSoft.Api.Tests --filter "FullyQualifiedName~EtablissementsSuspension"
```

- [ ] **Step 6: Commit**

```bash
git branch --show-current
git add src/GenieSoft.Api/Middleware/GestionnaireExceptionsGlobalMiddleware.cs src/GenieSoft.Api/Controllers/EtablissementsSuspensionController.cs src/GenieSoft.Api/Program.cs src/GenieSoft.Api/appsettings.json src/GenieSoft.Api/appsettings.Development.json tests/GenieSoft.Api.Tests/EtablissementsSuspensionControllerTests.cs
git commit -m "feat(api): endpoint de suspension/réactivation d'établissement, clé dédiée"
```

### Task 5: Client — écran "Établissement suspendu"

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceAuthentification.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Auth/ConnexionViewModel.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Auth/EtablissementSuspenduViewModel.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Views/Auth/EtablissementSuspenduView.axaml`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Views/Auth/EtablissementSuspenduView.axaml.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/ViewModels/Auth/ConnexionViewModelTests.cs`

**Interfaces:**
- Consumes : `PUT`/réponse 403 de `POST api/auth/login` (Task 4, via le
  message d'erreur portant le préfixe "Établissement suspendu").
- Produces : rien consommé par une tâche ultérieure (dernière tâche
  côté client de ce chantier).

**Autorisation explicite requise pour cette tâche** (rappel du Global
Constraint "ne jamais toucher ViewModels/Views/Controls sans que ce plan
l'exige explicitement") : cette tâche y touche, c'est voulu.

- [ ] **Step 1: Nouvelle exception côté client**

Dans `ServiceAuthentification.cs`, ajouter après `ConnexionReseauIndisponibleException` :

```csharp
/// <summary>Levée spécifiquement quand l'Api refuse la connexion parce que
/// l'établissement est suspendu (403, message préfixé "Établissement suspendu").</summary>
public sealed class EtablissementSuspenduException(string message) : ConnexionEchoueeException(message);
```

Remplacer le bloc `if (!reponse.IsSuccessStatusCode)` de `SeConnecterAsync` par :

```csharp
        if (!reponse.IsSuccessStatusCode)
        {
            var erreur = await reponse.Content.ReadFromJsonAsync<ReponseErreur>(cancellationToken: ct);
            var message = erreur?.Erreur ?? "Connexion refusée par le serveur.";
            if (reponse.StatusCode == System.Net.HttpStatusCode.Forbidden
                && message.StartsWith("Établissement suspendu", StringComparison.Ordinal))
            {
                throw new EtablissementSuspenduException(message);
            }
            throw new ConnexionEchoueeException(message);
        }
```

- [ ] **Step 2: ConnexionViewModel — nouvel état et événement**

Lire `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Auth/ConnexionViewModel.cs`
en entier pour voir le gabarit exact de `EstAppareilBloque`/
`MessageBlocageAppareil`/`ConnexionReussie`. Ajouter, juste après ces
membres :

```csharp
    public event EventHandler? EtablissementSuspendu;

    [ObservableProperty]
    public partial bool EstEtablissementSuspendu { get; set; }

    [ObservableProperty]
    public partial string? MessageSuspensionEtablissement { get; set; }
```

Dans `SeConnecter`, ajouter un bloc `catch` POUR `EtablissementSuspenduException`
AVANT le `catch (ConnexionEchoueeException ex)` existant (l'ordre compte :
une classe dérivée doit être catchée avant sa base) :

```csharp
        catch (EtablissementSuspenduException ex)
        {
            MessageSuspensionEtablissement = ex.Message;
            EstEtablissementSuspendu = true;
            EtablissementSuspendu?.Invoke(this, EventArgs.Empty);
        }
        catch (ConnexionEchoueeException ex)
        {
            ErreurTitre = TitreErreurParDefaut;
            ErreurMessage = ex.Message;
            ErreurVisible = true;
        }
```

- [ ] **Step 3: Nouvel écran, clone exact d'AppareilBloqueViewModel/View**

Lire `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Auth/AppareilBloqueViewModel.cs`
et `src/GenieSoft.Client/GenieSoft.Client/Views/Auth/AppareilBloqueView.axaml`/
`.axaml.cs` en entier, puis créer les trois fichiers symétriques :

```csharp
using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>Écran affiché à la place de la connexion quand
/// ConnexionViewModel.EstEtablissementSuspendu est vrai — voir
/// docs/superpowers/specs/2026-10-13-suspension-etablissement-design.md.</summary>
public sealed partial class EtablissementSuspenduViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string Message { get; set; } = string.Empty;

    public EtablissementSuspenduViewModel(string message) => Message = message;
}
```

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:vm="using:GenieSoft.Client.ViewModels.Auth"
             x:Class="GenieSoft.Client.Views.Auth.EtablissementSuspenduView"
             x:DataType="vm:EtablissementSuspenduViewModel">
  <Border Background="{DynamicResource PaperBrush}">
    <StackPanel HorizontalAlignment="Center" VerticalAlignment="Center" Spacing="{DynamicResource Space4}">
      <TextBlock Classes="card-title" Text="Établissement suspendu" HorizontalAlignment="Center" />
      <TextBlock Classes="muted" TextWrapping="Wrap" MaxWidth="480" HorizontalAlignment="Center"
                 Text="{Binding Message}" />
    </StackPanel>
  </Border>
</UserControl>
```

```csharp
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Auth;

public partial class EtablissementSuspenduView : UserControl
{
    public EtablissementSuspenduView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
```

- [ ] **Step 4: MainViewModel — nouvel écran et abonnement à l'événement**

Lire `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs`
en entier, en particulier `ConstruireEcrans()`, `_ecranParCleNav`,
`OnEcranActuelChanged` (abonnement/désabonnement à `ConnexionReussie`) et
`SurConnexionReussie` — suivre EXACTEMENT le même câblage que "Poste
bloqué"/`EstAppareilBloque`, mais pour un événement DISTINCT
(`EtablissementSuspendu`) qui se déclenche DEPUIS `SeConnecter` lui-même
(avant toute connexion réussie), pas depuis `SurConnexionReussie`.

Dans `ConstruireEcrans()`, ajouter après l'entrée `"Poste bloqué"` :

```csharp
        new("Établissement suspendu", () => new EtablissementSuspenduView
        {
            DataContext = new EtablissementSuspenduViewModel(_connexionAbonnee?.MessageSuspensionEtablissement ?? "Cet établissement est suspendu. Contactez le support."),
        }),
```

Dans le constructeur, ajouter dans `_ecranParCleNav` après
`["appareil-bloque"] = TrouverEcran("Poste bloqué");` :

```csharp
            ["etablissement-suspendu"] = TrouverEcran("Établissement suspendu"),
```

Dans `OnEcranActuelChanged`, juste après le bloc qui désabonne/réabonne
`_connexionAbonnee.ConnexionReussie`, ajouter le même traitement pour le
nouvel événement :

```csharp
        if (_connexionAbonnee is not null)
        {
            _connexionAbonnee.EtablissementSuspendu -= SurEtablissementSuspendu;
        }
```

(à ajouter juste avant la ligne `_connexionAbonnee = (value as ConnexionView)?.DataContext as ConnexionViewModel;`)
et juste après le `if (_connexionAbonnee is not null) { _connexionAbonnee.ConnexionReussie += SurConnexionReussie; }` existant :

```csharp
        if (_connexionAbonnee is not null)
        {
            _connexionAbonnee.EtablissementSuspendu += SurEtablissementSuspendu;
        }
```

Ajouter la méthode, juste après `SurConnexionReussie` :

```csharp
    private void SurEtablissementSuspendu(object? sender, EventArgs e)
    {
        EcranSelectionne = _ecranParCleNav["etablissement-suspendu"];
    }
```

- [ ] **Step 5: Test**

Lire le gabarit de `FakeServiceAuthentification` déjà défini dans
`ConnexionViewModelTests.cs` (pas un fichier séparé) et y ajouter un cas
où la fausse implémentation lève `EtablissementSuspenduException`, pour
vérifier qu'après `SeConnecter`, `EstEtablissementSuspendu` est vrai et
`MessageSuspensionEtablissement` contient le message — même structure que
les tests déjà présents pour `EstAppareilBloque`.

- [ ] **Step 6: Lancer les tests**

```bash
/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~ConnexionViewModel"
```

- [ ] **Step 7: Commit**

```bash
git branch --show-current
git add src/GenieSoft.Client/GenieSoft.Client/Services/ServiceAuthentification.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/Auth/ConnexionViewModel.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/Auth/EtablissementSuspenduViewModel.cs src/GenieSoft.Client/GenieSoft.Client/Views/Auth/EtablissementSuspenduView.axaml src/GenieSoft.Client/GenieSoft.Client/Views/Auth/EtablissementSuspenduView.axaml.cs src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs src/GenieSoft.Client/GenieSoft.Client.Tests/ViewModels/Auth/ConnexionViewModelTests.cs
git commit -m "feat(client): écran dédié pour un établissement suspendu"
```

### Task 6: Dashboard — afficher et déclencher la suspension/réactivation

**Files:**
- Modify: `dashboard-controle/DashboardControle.Web/Services/ServiceLectureDashboard.cs`
- Create: `dashboard-controle/DashboardControle.Web/Services/ServiceRelaisSuspensionEtablissement.cs`
- Modify: `dashboard-controle/DashboardControle.Web/Pages/Etablissement.cshtml.cs`
- Modify: `dashboard-controle/DashboardControle.Web/Pages/Etablissement.cshtml`
- Modify: `dashboard-controle/DashboardControle.Web/Pages/Index.cshtml`
- Modify: `dashboard-controle/DashboardControle.Web/Program.cs`
- Modify: `dashboard-controle/DashboardControle.Web/appsettings.json`
- Modify: `dashboard-controle/DashboardControle.Web/appsettings.Development.json`
- Create: `dashboard-controle/DashboardControle.Web.Tests/ServiceRelaisSuspensionEtablissementTests.cs`

**Interfaces:**
- Consumes : `PUT api/etablissements/{id}/suspension` (Task 4).
- Produces : rien consommé par une tâche ultérieure (dernière tâche de ce
  chantier).

- [ ] **Step 1: Étendre la lecture**

Dans `ServiceLectureDashboard.cs`, étendre le record `EtablissementLecture` :

```csharp
public sealed record EtablissementLecture(
    Guid EtablissementId,
    string Nom,
    bool Actif,
    int NombreActifs,
    int NombreTotal,
    bool EstSuspendu,
    string? MotifSuspension,
    DateTime? DateSuspension);
```

Étendre la requête SQL de `ObtenirEtablissementsAsync` :

```csharp
            "SELECT e.etablissement_id, e.nom, e.actif, " +
            "COALESCE(n.nombre_actifs, 0), COALESCE(n.nombre_total, 0), " +
            "e.est_suspendu, e.motif_suspension, e.date_suspension " +
            "FROM etablissement e " +
            "LEFT JOIN dashboard_nombre_eleves n ON n.etablissement_id = e.etablissement_id " +
            "WHERE NOT e.est_supprime " +
            "ORDER BY e.nom"
```

(adapter la construction de la commande SQL — `NpgsqlCommand` avec une
chaîne concaténée ou un bloc `"""..."""` — à la forme réellement utilisée
dans le fichier, qui mélange les deux styles selon la méthode) et la
construction de l'enregistrement en lecture :

```csharp
            resultats.Add(new EtablissementLecture(
                lecteur.GetGuid(0), lecteur.GetString(1), lecteur.GetBoolean(2),
                lecteur.GetInt32(3), lecteur.GetInt32(4),
                lecteur.GetBoolean(5),
                lecteur.IsDBNull(6) ? null : lecteur.GetString(6),
                lecteur.IsDBNull(7) ? null : lecteur.GetDateTime(7)));
```

Ajouter une nouvelle méthode pour lire UN SEUL établissement (nécessaire
pour l'en-tête de la page de détail, qui n'affiche aujourd'hui que ses
appareils, jamais l'établissement lui-même) :

```csharp
    public async Task<EtablissementLecture?> ObtenirEtablissementAsync(Guid etablissementId, CancellationToken ct)
    {
        await using var connexion = new NpgsqlConnection(_chaineConnexion);
        await connexion.OpenAsync(ct);
        await using var commande = new NpgsqlCommand(
            "SELECT e.etablissement_id, e.nom, e.actif, " +
            "COALESCE(n.nombre_actifs, 0), COALESCE(n.nombre_total, 0), " +
            "e.est_suspendu, e.motif_suspension, e.date_suspension " +
            "FROM etablissement e " +
            "LEFT JOIN dashboard_nombre_eleves n ON n.etablissement_id = e.etablissement_id " +
            "WHERE e.etablissement_id = @id AND NOT e.est_supprime",
            connexion);
        commande.Parameters.AddWithValue("id", etablissementId);
        await using var lecteur = await commande.ExecuteReaderAsync(ct);

        if (!await lecteur.ReadAsync(ct))
            return null;

        return new EtablissementLecture(
            lecteur.GetGuid(0), lecteur.GetString(1), lecteur.GetBoolean(2),
            lecteur.GetInt32(3), lecteur.GetInt32(4),
            lecteur.GetBoolean(5),
            lecteur.IsDBNull(6) ? null : lecteur.GetString(6),
            lecteur.IsDBNull(7) ? null : lecteur.GetDateTime(7));
    }
```

- [ ] **Step 2: Relais, même patron que ServiceRelaisValidationAppareil.cs**

```csharp
using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace DashboardControle.Web.Services;

public sealed class OptionsApiDashboardEtablissements
{
    public const string Section = "ApiDashboardEtablissements";

    public string UrlBase { get; set; } = string.Empty;
    public string CleSecrete { get; set; } = string.Empty;
}

/// <summary>Seule écriture possible sur la suspension d'un établissement depuis ce
/// dashboard — relais serveur à serveur vers PUT /api/etablissements/{id}/suspension,
/// jamais appelé depuis le navigateur (même garde que ServiceRelaisValidationAppareil).</summary>
public sealed class ServiceRelaisSuspensionEtablissement
{
    private readonly HttpClient _client;
    private readonly OptionsApiDashboardEtablissements _options;

    public ServiceRelaisSuspensionEtablissement(HttpClient client, IOptions<OptionsApiDashboardEtablissements> options)
    {
        _client = client;
        _options = options.Value;
    }

    public async Task ChangerSuspensionAsync(Guid etablissementId, bool suspendu, string? motif, CancellationToken ct)
    {
        var requete = new HttpRequestMessage(
            HttpMethod.Put,
            $"{_options.UrlBase.TrimEnd('/')}/api/etablissements/{etablissementId}/suspension")
        {
            Content = JsonContent.Create(new { Suspendu = suspendu, Motif = motif }),
        };
        requete.Headers.Add("X-Cle-Dashboard-Etablissements", _options.CleSecrete);

        var reponse = await _client.SendAsync(requete, ct);
        reponse.EnsureSuccessStatusCode();
    }
}
```

- [ ] **Step 3: Page de détail — charger l'établissement, nouveaux handlers**

Dans `Etablissement.cshtml.cs`, injecter `ServiceRelaisSuspensionEtablissement`,
ajouter `public EtablissementLecture? Etablissement { get; private set; }`,
le peupler dans `OnGetAsync` (`Etablissement = await _service.ObtenirEtablissementAsync(id, ct);`,
avant ou après les lignes existantes), et ajouter :

```csharp
    public async Task<IActionResult> OnPostSuspendreAsync(Guid id, string motif, CancellationToken ct)
    {
        await _serviceSuspension.ChangerSuspensionAsync(id, suspendu: true, motif, ct);
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostReactiverEtablissementAsync(Guid id, CancellationToken ct)
    {
        await _serviceSuspension.ChangerSuspensionAsync(id, suspendu: false, motif: null, ct);
        return RedirectToPage(new { id });
    }
```

(nommer le nouveau handler de réactivation `OnPostReactiverEtablissementAsync`,
PAS `OnPostReactiverAsync`, pour qu'aucun nom de handler Razor Pages
n'entre en collision si un futur "réactiver un appareil" était ajouté un
jour — cohérent avec le suffixe déjà utilisé par les handlers d'appareil
existants, `...AppareilAsync`/`...AppareilSecondaireAsync`.)

- [ ] **Step 4: Page de détail — en-tête établissement**

Lire `Etablissement.cshtml` en entier (classes CSS/structure déjà en
place : `badge-attention`/`badge-succes`/`badge-erreur`/`badge-neutre`,
forme des `<form method="post" asp-page-handler="...">`) avant d'écrire ce
bloc. Ajouter, juste après le lien `"← Retour aux établissements"` et
avant le `<div class="entete-page"><h1>Appareils</h1></div>` existant, une
nouvelle carte :

```html
<div class="entete-page">
    <h1>@Model.Etablissement?.Nom</h1>
    @if (Model.Etablissement?.EstSuspendu == true)
    {
        <span class="badge badge-erreur">Suspendu</span>
    }
</div>
<div class="carte">
    @if (Model.Etablissement?.EstSuspendu == true)
    {
        <p>Motif : @Model.Etablissement.MotifSuspension</p>
        <p class="muted">Suspendu depuis le @Model.Etablissement.DateSuspension?.ToString("g")</p>
        <form method="post" asp-page-handler="ReactiverEtablissement">
            <input type="hidden" name="id" value="@Model.Etablissement.EtablissementId" />
            <button type="submit" class="bouton-primaire">Réactiver</button>
        </form>
    }
    else
    {
        <form method="post" asp-page-handler="Suspendre">
            <input type="hidden" name="id" value="@Model.Etablissement?.EtablissementId" />
            <label for="motif-suspension">Motif de la suspension</label>
            <input type="text" id="motif-suspension" name="motif" required />
            <button type="submit" class="bouton-primaire">Suspendre</button>
        </form>
    }
</div>
```

Ne pas inventer de classe CSS "danger" (aucune n'existe dans ce projet,
même constat déjà fait pour les boutons Autoriser/Refuser d'appareil) —
réutiliser `bouton-primaire` tel quel.

- [ ] **Step 5: Liste des établissements — badge**

Dans `Index.cshtml`, dans la colonne `<td>` du statut (celle qui affiche
déjà "Actif"/"Inactif"), ajouter juste après le `@if (etablissement.Actif) { ... } else { ... }`
existant :

```html
                        @if (etablissement.EstSuspendu)
                        {
                            <span class="badge badge-erreur">Suspendu</span>
                        }
```

- [ ] **Step 6: Wiring Program.cs + appsettings**

Lire `dashboard-controle/DashboardControle.Web/Program.cs` lignes
20-25 (wiring de `OptionsApiDashboardAppareils`/`ServiceRelaisValidationAppareil`)
et ajouter, même style :

```csharp
builder.Services.Configure<OptionsApiDashboardEtablissements>(builder.Configuration.GetSection(OptionsApiDashboardEtablissements.Section));
builder.Services.AddHttpClient<ServiceRelaisSuspensionEtablissement>();
```

Dans `appsettings.json`, ajouter après le bloc `"ApiDashboardAppareils"` :

```json
  "ApiDashboardEtablissements": {
    "UrlBase": "",
    "CleSecrete": ""
  }
```

Dans `appsettings.Development.json`, ajouter après le même bloc, avec
EXACTEMENT la même valeur de clé que celle posée côté Api à la Task 4 :

```json
  "ApiDashboardEtablissements": {
    "UrlBase": "http://localhost:5139",
    "CleSecrete": "cle-dashboard-etablissements-developpement-uniquement"
  }
```

- [ ] **Step 7: Test du relais**

Lire `dashboard-controle/DashboardControle.Web.Tests/ServiceRelaisValidationAppareilTests.cs`
en entier et dupliquer pour `ServiceRelaisSuspensionEtablissement` (même
patron de mocking du `HttpClient`), avec au minimum : la requête envoie
la bonne clé dans l'en-tête, le bon corps JSON pour une suspension et pour
une réactivation, et une réponse 401/429 devient une `HttpRequestException`
(`EnsureSuccessStatusCode`).

- [ ] **Step 8: Vérification manuelle**

```bash
/home/sidikou/.dotnet/dotnet build dashboard-controle/DashboardControle.Web/DashboardControle.Web.csproj
```
Attendu : succès.

- [ ] **Step 9: Commit**

```bash
git branch --show-current
git add dashboard-controle/DashboardControle.Web/ dashboard-controle/DashboardControle.Web.Tests/ServiceRelaisSuspensionEtablissementTests.cs
git commit -m "feat(dashboard): suspendre/réactiver un établissement"
```

---

## Self-Review (effectué par l'auteur du plan, pas une tâche à exécuter)

**Couverture de la spec** :
- `EstSuspendu`/`MotifSuspension`/`DateSuspension` + `Suspendre`/`Reactiver` → Task 1.
- Migration deux fois + pont de compatibilité → Task 2.
- Vérification unique à l'émission du jeton JWT, avant le mot de passe → Task 3.
- Clé secrète dédiée, jamais via le compte JWT de l'établissement → Task 4.
- Écran client dédié → Task 5.
- Motif obligatoire, affiché dans le dashboard, action de suspension/réactivation → Task 6.
- Session déjà ouverte jamais interrompue → aucune tâche ne touche
  `MoteurSynchronisation` ni n'ajoute de middleware global, conformément
  au Global Constraint.

**Cohérence des types entre tâches** : `SuspendreEtablissementCommand`
(Task 3) et `ChangerSuspensionRequeteApi`/`EtablissementsSuspensionController`
(Task 4) utilisent le même nom de champ `Motif` ; `ServiceRelaisSuspensionEtablissement.ChangerSuspensionAsync`
(Task 6) envoie `{ Suspendu, Motif }`, qui correspond exactement à
`ChangerSuspensionRequeteApi(bool Suspendu, string? Motif)` côté Api.
`EtablissementSuspenduException` existe en DEUX versions volontairement
distinctes (`GenieSoft.Application.Common.Exceptions`, Task 3, serveur ;
`GenieSoft.Client.Services`, Task 5, client) — jamais le même type,
jamais partagées, cohérent avec le fait que ce sont deux couches qui ne se
référencent jamais directement.
