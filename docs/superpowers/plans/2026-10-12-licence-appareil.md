# Licence par appareil (anti-copie) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Empêcher qu'un établissement copie le client desktop sur des postes
supplémentaires sans en informer l'opérateur du SaaS, via une empreinte
matérielle, un statut de licence par appareil, un délai de grâce, et une
validation manuelle depuis le dashboard de contrôle.

**Architecture:** `Appareil` (Domain, déjà existant) gagne une empreinte
matérielle et un statut de licence (`EnAttente`/`Autorise`/`Refuse`). Chaque
cycle de synchronisation (déjà existant, `POST /api/appareils`) envoie
l'empreinte ; une empreinte différente de celle connue repasse l'appareil en
`EnAttente`. La vérification bloquante a lieu une seule fois, à la connexion
(`ConnexionViewModel`) : en ligne via un nouvel endpoint de lecture de statut
qui calcule le blocage côté serveur (délai de grâce 72h) ; hors ligne via
l'état mis en cache localement (tolérance 14 jours). La validation/le refus
d'un appareil se fait exclusivement depuis le dashboard de contrôle, via un
nouvel endpoint à clé secrète dédiée (même patron que l'amorçage) — jamais
via le compte JWT de l'établissement lui-même, sinon il pourrait
s'auto-approuver après une copie.

**Tech Stack:** .NET 10, EF Core (Postgres côté serveur, SQLite côté client
— deux historiques de migrations séparés), ASP.NET Core Minimal
RateLimiting, Avalonia (client desktop), ASP.NET Core Razor Pages
(dashboard de contrôle), xUnit v3 + Moq.

**Spec:** `docs/superpowers/specs/2026-10-12-licence-appareil-design.md`

## Global Constraints

- Nommage français partout (classes, méthodes, colonnes `snake_case` en base).
- TDD : écrire le test, le voir échouer, implémenter, le voir passer, committer.
- Un commit par tâche.
- **Toute migration touchant une classe de configuration partagée
  (`GenieSoft.Persistence.Commun/Configurations/*`) doit être générée DEUX
  FOIS** : `dotnet ef migrations add <nom> --project src/GenieSoft.Infrastructure
  --startup-project src/GenieSoft.Api` ET `dotnet ef migrations add <nom>
  --project src/GenieSoft.Client/GenieSoft.Client.Data` — sinon le client
  plante au démarrage avec `PendingModelChangesWarning` (RAPPORT.md §90,
  incident réel de ce même chantier). Si `dotnet ef` échoue avec "Build
  failed" alors que `dotnet build` réussit seul, c'est que le `dotnet` du
  PATH résout vers une autre version du SDK : relancer avec
  `PATH="/home/sidikou/.dotnet:$PATH" /home/sidikou/.dotnet/dotnet ef ...`.
- Délai de grâce "nouvel appareil non validé" avant blocage : **72 heures**.
- Délai de tolérance hors-ligne "appareil déjà autorisé" : **14 jours**.
- Les administrateurs d'établissement ne doivent JAMAIS pouvoir
  valider/refuser un appareil via leur propre compte JWT — cette action vit
  exclusivement dans le canal dashboard-vers-Api à clé secrète dédiée (même
  isolation que `AmorcageController`, voir
  `docs/superpowers/specs/2026-10-11-dashboard-controle-design.md`).
- Le rôle Postgres `dashboard_lecture` a déjà `GRANT SELECT` sur TOUTE la
  table `appareil` (pas colonne par colonne) — les nouvelles colonnes de ce
  chantier sont donc déjà lisibles par le dashboard sans migration SQL
  supplémentaire pour ce rôle. Ne pas en ajouter une par erreur.
- Tests filtrés uniquement à chaque tâche (`dotnet test <projet> --filter
  "FullyQualifiedName~<Nom>"`), jamais une suite complète sauf mention
  explicite.
- Jamais pousser vers un dépôt distant — donner les commandes à
  l'utilisateur, ne jamais les exécuter soi-même.
- Avant chaque commit : `git branch --show-current` pour confirmer qu'on est
  bien sur la branche attendue (le checkout est partagé avec l'utilisateur
  dans cette session — un commit a déjà atterri sur la mauvaise branche deux
  fois dans ce projet).
- Ne jamais toucher `src/GenieSoft.Client/GenieSoft.Client/ViewModels/`,
  `Views/`, `Controls/` sans que CE plan l'exige explicitement (il l'exige
  pour les tâches 9 et 10 ci-dessous, qui sont les seules autorisées à y
  toucher dans ce chantier).

---

### Task 1: Domain — `Appareil` gagne une empreinte et un statut de licence

**Files:**
- Create: `src/GenieSoft.Domain/Enums/StatutLicenceAppareil.cs`
- Modify: `src/GenieSoft.Domain/Entities/Appareil.cs`
- Modify: `src/GenieSoft.Domain/Entities/Etablissement.cs`
- Test: `tests/GenieSoft.Domain.Tests/Entities/AppareilTests.cs`

**Interfaces:**
- Produces: `GenieSoft.Domain.Enums.StatutLicenceAppareil` (`EnAttente`,
  `Autorise`, `Refuse`) ; `Appareil.EmpreinteMaterielle` (`string?`),
  `Appareil.StatutLicence` (`StatutLicenceAppareil`),
  `Appareil.DateDebutAttente` (`DateTime?`), `Appareil.DateValidation`
  (`DateTime?`) ; méthodes `Appareil.EnregistrerContact(string
  empreinteMaterielle, DateTime maintenant)`, `Appareil.Valider(DateTime
  maintenant)`, `Appareil.Refuser(DateTime maintenant)`, `Appareil.EstBloque
  (DateTime maintenant, TimeSpan delaiDeGrace)` (`bool`) ;
  `Etablissement.MaxAppareils` (`int?`, lecture seule en V1, jamais lu par
  aucune logique de blocage — champ posé pour une future grille tarifaire).

- [ ] **Step 1: Créer l'enum**

```csharp
namespace GenieSoft.Domain.Enums;

public enum StatutLicenceAppareil
{
    EnAttente,
    Autorise,
    Refuse,
}
```

- [ ] **Step 2: Écrire les tests qui échouent (ajouter à `AppareilTests.cs`, sous les tests existants)**

```csharp
[Fact]
public void Constructeur_initialise_le_statut_de_licence_a_EnAttente()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    Assert.Equal(StatutLicenceAppareil.EnAttente, appareil.StatutLicence);
    Assert.NotNull(appareil.DateDebutAttente);
    Assert.Null(appareil.EmpreinteMaterielle);
}

[Fact]
public void EnregistrerContact_memorise_lempreinte_au_premier_contact_sans_toucher_au_statut()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var maintenant = DateTime.UtcNow;

    appareil.EnregistrerContact("empreinte-abc", maintenant);

    Assert.Equal("empreinte-abc", appareil.EmpreinteMaterielle);
    Assert.Equal(StatutLicenceAppareil.EnAttente, appareil.StatutLicence);
}

[Fact]
public void EnregistrerContact_repasse_en_attente_si_lempreinte_change()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var premierContact = DateTime.UtcNow;
    appareil.EnregistrerContact("empreinte-abc", premierContact);
    appareil.Valider(premierContact);
    Assert.Equal(StatutLicenceAppareil.Autorise, appareil.StatutLicence);

    var deuxiemeContact = premierContact.AddDays(1);
    appareil.EnregistrerContact("empreinte-xyz-differente", deuxiemeContact);

    Assert.Equal(StatutLicenceAppareil.EnAttente, appareil.StatutLicence);
    Assert.Equal(deuxiemeContact, appareil.DateDebutAttente);
    Assert.Equal("empreinte-xyz-differente", appareil.EmpreinteMaterielle);
}

[Fact]
public void EnregistrerContact_ne_fait_rien_si_lempreinte_est_vide()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    appareil.EnregistrerContact("empreinte-abc", DateTime.UtcNow);
    appareil.Valider(DateTime.UtcNow);

    appareil.EnregistrerContact("", DateTime.UtcNow.AddDays(1));
    appareil.EnregistrerContact(null!, DateTime.UtcNow.AddDays(1));

    Assert.Equal(StatutLicenceAppareil.Autorise, appareil.StatutLicence);
    Assert.Equal("empreinte-abc", appareil.EmpreinteMaterielle);
}

[Fact]
public void Valider_passe_au_statut_Autorise_et_memorise_la_date()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var maintenant = DateTime.UtcNow;

    appareil.Valider(maintenant);

    Assert.Equal(StatutLicenceAppareil.Autorise, appareil.StatutLicence);
    Assert.Equal(maintenant, appareil.DateValidation);
}

[Fact]
public void Refuser_passe_au_statut_Refuse()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    appareil.Refuser(DateTime.UtcNow);
    Assert.Equal(StatutLicenceAppareil.Refuse, appareil.StatutLicence);
}

[Fact]
public void EstBloque_est_faux_si_autorise_peu_importe_le_temps_ecoule()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var maintenant = DateTime.UtcNow;
    appareil.Valider(maintenant);

    Assert.False(appareil.EstBloque(maintenant.AddYears(1), TimeSpan.FromHours(72)));
}

[Fact]
public void EstBloque_est_vrai_immediatement_si_refuse()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var maintenant = DateTime.UtcNow;
    appareil.Refuser(maintenant);

    Assert.True(appareil.EstBloque(maintenant, TimeSpan.FromHours(72)));
}

[Fact]
public void EstBloque_est_faux_en_attente_avant_le_delai_de_grace_et_vrai_apres()
{
    var appareil = new Appareil(Guid.NewGuid(), "Tablette", "android");
    var creation = DateTime.UtcNow;
    var delai = TimeSpan.FromHours(72);

    Assert.False(appareil.EstBloque(creation.Add(delai).AddMinutes(-1), delai));
    Assert.True(appareil.EstBloque(creation.Add(delai).AddMinutes(1), delai));
}
```

- [ ] **Step 3: Lancer les tests, confirmer l'échec**

```bash
/home/sidikou/.dotnet/dotnet test tests/GenieSoft.Domain.Tests/GenieSoft.Domain.Tests.csproj --filter "FullyQualifiedName~AppareilTests"
```
Attendu : échec de compilation (`StatutLicence`, `EnregistrerContact`, etc. n'existent pas encore).

- [ ] **Step 4: Implémenter dans `Appareil.cs`**

Ajouter après les propriétés existantes (`NomAppareil`, `TypeAppareil`,
`DerniereSync`) :

```csharp
public string? EmpreinteMaterielle { get; private set; }
public StatutLicenceAppareil StatutLicence { get; private set; }
public DateTime? DateDebutAttente { get; private set; }
public DateTime? DateValidation { get; private set; }
```

Dans **les deux constructeurs** (celui sans id fourni et celui avec id
fourni), après `DateCreation = DateTime.UtcNow;` dans le premier
constructeur (le second l'appelle via `: this(...)`, rien à y ajouter) :

```csharp
StatutLicence = StatutLicenceAppareil.EnAttente;
DateDebutAttente = DateCreation;
```

Ajouter les 4 méthodes, après `MarquerSynchronise` :

```csharp
/// <summary>Met à jour l'empreinte matérielle connue pour cet appareil — appelée à
/// chaque cycle de synchronisation (voir CreerAppareilHandler). Une empreinte vide
/// (ancien client non mis à jour) ne modifie rien. Une empreinte différente de celle
/// déjà connue (copie du dossier d'installation sur un autre poste, ou changement
/// matériel légitime) repasse l'appareil en attente avec un nouveau délai de grâce —
/// les deux cas méritent le même traitement : un nouveau regard de l'opérateur.</summary>
public void EnregistrerContact(string empreinteMaterielle, DateTime maintenant)
{
    if (string.IsNullOrWhiteSpace(empreinteMaterielle))
    {
        return;
    }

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

/// <summary>Un appareil refusé est toujours bloqué. Un appareil en attente est bloqué
/// seulement après <paramref name="delaiDeGrace"/> (72h en production) écoulées depuis
/// <see cref="DateDebutAttente"/> — le temps que l'opérateur traite la demande sans
/// interrompre un établissement en plein fonctionnement. Un appareil autorisé n'est
/// jamais bloqué par cette méthode.</summary>
public bool EstBloque(DateTime maintenant, TimeSpan delaiDeGrace) => StatutLicence switch
{
    StatutLicenceAppareil.Refuse => true,
    StatutLicenceAppareil.EnAttente => DateDebutAttente is { } debut && maintenant - debut > delaiDeGrace,
    _ => false,
};
```

Ajouter `using GenieSoft.Domain.Enums;` en haut du fichier si absent.

- [ ] **Step 5: Ajouter le champ sur `Etablissement.cs`**

Après `public int Version { get; private set; }` :

```csharp
/// <summary>Nombre maximal d'appareils autorisés pour cet établissement — `null` =
/// illimité (validation manuelle de chaque appareil dans tous les cas en V1, voir
/// docs/superpowers/specs/2026-10-12-licence-appareil-design.md). Jamais lu par la
/// logique de blocage en V1 : posé maintenant pour éviter une 2e migration le jour où
/// une grille tarifaire par paliers est décidée.</summary>
public int? MaxAppareils { get; private set; }
```

Aucune méthode pour le modifier en V1 (rien ne l'exige encore) — restera
`null` pour tout établissement tant qu'aucun code ne l'écrit, ce qui est le
comportement voulu.

- [ ] **Step 6: Lancer les tests, confirmer le succès**

```bash
/home/sidikou/.dotnet/dotnet test tests/GenieSoft.Domain.Tests/GenieSoft.Domain.Tests.csproj --filter "FullyQualifiedName~AppareilTests"
```
Attendu : PASS (18 tests au total : 9 existants + 9 nouveaux).

- [ ] **Step 7: Commit**

```bash
git branch --show-current
git add src/GenieSoft.Domain/Enums/StatutLicenceAppareil.cs src/GenieSoft.Domain/Entities/Appareil.cs src/GenieSoft.Domain/Entities/Etablissement.cs tests/GenieSoft.Domain.Tests/Entities/AppareilTests.cs
git commit -m "feat(domain): statut de licence et empreinte matérielle sur Appareil"
```

---

### Task 2: EF — mapping des nouveaux champs + migrations (serveur ET client)

**Files:**
- Modify: `src/GenieSoft.Persistence.Commun/Configurations/AppareilConfiguration.cs`
- Modify: `src/GenieSoft.Persistence.Commun/Configurations/EtablissementConfiguration.cs`
- Create: migration `src/GenieSoft.Infrastructure/Persistence/Migrations/*_AjoutLicenceAppareil.cs` (générée)
- Create: migration `src/GenieSoft.Client/GenieSoft.Client.Data/Migrations/*_AjoutLicenceAppareil.cs` (générée)

**Interfaces:**
- Consumes: `Appareil.EmpreinteMaterielle`/`StatutLicence`/`DateDebutAttente`/
  `DateValidation` et `Etablissement.MaxAppareils` (Task 1).
- Produces: colonnes `appareil.empreinte_materielle`, `appareil.statut_licence`,
  `appareil.date_debut_attente`, `appareil.date_validation`,
  `etablissement.max_appareils` — consommées par les requêtes SQL brutes du
  dashboard (Task 11) via ces mêmes noms de colonnes.

- [ ] **Step 1: Mapper les nouveaux champs**

Dans `AppareilConfiguration.cs`, après le mapping de `DerniereSync` :

```csharp
builder.Property(a => a.EmpreinteMaterielle).HasColumnName("empreinte_materielle").HasMaxLength(128);
builder.Property(a => a.StatutLicence).HasColumnName("statut_licence").HasConversion<string>().HasMaxLength(20).IsRequired();
builder.Property(a => a.DateDebutAttente).HasColumnName("date_debut_attente");
builder.Property(a => a.DateValidation).HasColumnName("date_validation");
```

Dans `EtablissementConfiguration.cs`, trouver où `Version` est mappé et
ajouter juste après :

```csharp
builder.Property(e => e.MaxAppareils).HasColumnName("max_appareils");
```

- [ ] **Step 2: Build pour vérifier que le mapping compile**

```bash
/home/sidikou/.dotnet/dotnet build src/GenieSoft.Persistence.Commun/GenieSoft.Persistence.Commun.csproj
```
Attendu : succès, 0 erreur.

- [ ] **Step 3: Générer la migration serveur**

```bash
PATH="/home/sidikou/.dotnet:$PATH" /home/sidikou/.dotnet/dotnet ef migrations add AjoutLicenceAppareil --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api
```

- [ ] **Step 4: Ajouter le rattrapage des lignes déjà existantes dans le `Up()` généré**

Ouvrir le fichier de migration généré par l'étape précédente
(`src/GenieSoft.Infrastructure/Persistence/Migrations/*_AjoutLicenceAppareil.cs`)
et ajouter, à la toute fin de la méthode `Up(MigrationBuilder
migrationBuilder)` (après les `AddColumn` générés automatiquement) :

```csharp
// Les appareils déjà enregistrés avant ce chantier existaient avant tout mécanisme
// de licence — traités comme déjà de confiance, jamais bloqués rétroactivement.
// EmpreinteMaterielle reste NULL : capturée au premier contact suivant, sans
// déclencher de retour à EnAttente (garde explicite dans Appareil.EnregistrerContact).
migrationBuilder.Sql(
    """
    UPDATE appareil SET statut_licence = 'Autorise', date_validation = now()
    WHERE statut_licence IS NULL OR statut_licence = 'EnAttente';
    """);
```

Attention : si le `AddColumn` généré pour `statut_licence` porte une valeur
par défaut (ex. `defaultValue: "EnAttente"` posée automatiquement par EF car
la propriété est `IsRequired()`), le `UPDATE` ci-dessus doit rester APRÈS ce
`AddColumn` dans l'ordre du fichier (c'est déjà le cas puisqu'on l'ajoute à
la fin) — sans quoi la colonne n'existerait pas encore au moment du `UPDATE`.

- [ ] **Step 5: Générer la migration client (SQLite locale) — NE PAS OUBLIER, voir Global Constraints**

```bash
PATH="/home/sidikou/.dotnet:$PATH" /home/sidikou/.dotnet/dotnet ef migrations add AjoutLicenceAppareil --project src/GenieSoft.Client/GenieSoft.Client.Data
```

Ouvrir le fichier généré (`src/GenieSoft.Client/GenieSoft.Client.Data/Migrations/*_AjoutLicenceAppareil.cs`)
et y ajouter le MÊME `migrationBuilder.Sql(...)` de rattrapage qu'à l'étape 4
(syntaxe SQLite identique ici, `now()` n'existe pas en SQLite : utiliser
`CURRENT_TIMESTAMP` à la place) :

```csharp
migrationBuilder.Sql(
    """
    UPDATE appareil SET statut_licence = 'Autorise', date_validation = CURRENT_TIMESTAMP
    WHERE statut_licence IS NULL OR statut_licence = 'EnAttente';
    """);
```

- [ ] **Step 6: Build les deux projets pour vérifier qu'aucun `PendingModelChangesWarning` ne reste**

```bash
/home/sidikou/.dotnet/dotnet build src/GenieSoft.Infrastructure/GenieSoft.Infrastructure.csproj
/home/sidikou/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client.Desktop/GenieSoft.Client.Desktop.csproj
```
Attendu : les deux réussissent, 0 erreur. Le second build serait l'endroit
où `PendingModelChangesWarning` se manifesterait au runtime si la migration
client avait été oubliée (voir RAPPORT.md §90) — mais un simple build ne le
détecte pas forcément : lancer aussi `dotnet run --project
src/GenieSoft.Client/GenieSoft.Client.Desktop` brièvement (puis fermer) pour
confirmer qu'aucune exception ne survient au démarrage.

- [ ] **Step 7: Commit**

```bash
git branch --show-current
git add src/GenieSoft.Persistence.Commun/Configurations/AppareilConfiguration.cs src/GenieSoft.Persistence.Commun/Configurations/EtablissementConfiguration.cs src/GenieSoft.Infrastructure/Persistence/Migrations/ src/GenieSoft.Client/GenieSoft.Client.Data/Migrations/
git commit -m "feat(persistence): migrations licence appareil (serveur + client)"
```

---

### Task 3: Application — `CreerAppareilCommand` capture l'empreinte matérielle

**Files:**
- Modify: `src/GenieSoft.Application/Appareils/Commands/CreerAppareil/CreerAppareilCommand.cs`
- Modify: `src/GenieSoft.Application/Appareils/Commands/CreerAppareil/CreerAppareilHandler.cs`
- Test: `tests/GenieSoft.Application.Tests/Appareils/CreerAppareilHandlerTests.cs`

**Interfaces:**
- Consumes: `Appareil.EnregistrerContact(string, DateTime)` (Task 1).
- Produces: `CreerAppareilCommand(Guid AppareilId, Guid EtablissementId,
  string NomAppareil, string TypeAppareil, string? EmpreinteMaterielle =
  null)` — le nouveau paramètre optionnel, consommé par le contrôleur
  (Task 5).

- [ ] **Step 1: Écrire les tests qui échouent**

Ajouter à `CreerAppareilHandlerTests.cs` :

```csharp
[Fact]
public async Task Handle_enregistre_lempreinte_sur_un_nouvel_appareil()
{
    var repoMock = new Mock<IAppareilRepository>();
    var uowMock = new Mock<IUnitOfWork>();
    var handler = new CreerAppareilHandler(repoMock.Object, uowMock.Object);
    var commande = new CreerAppareilCommand(Guid.NewGuid(), Guid.NewGuid(), "Tablette", "android", "empreinte-abc");

    await handler.Handle(commande, CancellationToken.None);

    repoMock.Verify(r => r.Ajouter(It.Is<Domain.Entities.Appareil>(a => a.EmpreinteMaterielle == "empreinte-abc")), Times.Once);
}

[Fact]
public async Task Handle_met_a_jour_lempreinte_dun_appareil_existant()
{
    var appareilId = Guid.NewGuid();
    var etablissementId = Guid.NewGuid();
    var appareilExistant = new Domain.Entities.Appareil(appareilId, etablissementId, "Tablette", "android");
    appareilExistant.EnregistrerContact("empreinte-abc", DateTime.UtcNow);
    var repoMock = new Mock<IAppareilRepository>();
    repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>()))
        .ReturnsAsync(appareilExistant);
    var uowMock = new Mock<IUnitOfWork>();
    var handler = new CreerAppareilHandler(repoMock.Object, uowMock.Object);
    var commande = new CreerAppareilCommand(appareilId, etablissementId, "Tablette", "android", "empreinte-xyz");

    await handler.Handle(commande, CancellationToken.None);

    Assert.Equal("empreinte-xyz", appareilExistant.EmpreinteMaterielle);
    uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
}

[Fact]
public async Task Handle_sans_empreinte_ne_modifie_rien_sur_un_appareil_existant()
{
    var appareilId = Guid.NewGuid();
    var etablissementId = Guid.NewGuid();
    var appareilExistant = new Domain.Entities.Appareil(appareilId, etablissementId, "Tablette", "android");
    appareilExistant.EnregistrerContact("empreinte-abc", DateTime.UtcNow);
    var repoMock = new Mock<IAppareilRepository>();
    repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>()))
        .ReturnsAsync(appareilExistant);
    var uowMock = new Mock<IUnitOfWork>();
    var handler = new CreerAppareilHandler(repoMock.Object, uowMock.Object);
    var commande = new CreerAppareilCommand(appareilId, etablissementId, "Tablette", "android");

    var id = await handler.Handle(commande, CancellationToken.None);

    Assert.Equal(appareilId, id);
    Assert.Equal("empreinte-abc", appareilExistant.EmpreinteMaterielle);
    // Idempotent comme avant : ni Ajouter ni EnregistrerAsync si rien ne change réellement.
    uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
}
```

- [ ] **Step 2: Lancer les tests, confirmer l'échec**

```bash
/home/sidikou/.dotnet/dotnet test tests/GenieSoft.Application.Tests/GenieSoft.Application.Tests.csproj --filter "FullyQualifiedName~CreerAppareilHandlerTests"
```

- [ ] **Step 3: Implémenter — `CreerAppareilCommand.cs`**

```csharp
using MediatR;

namespace GenieSoft.Application.Appareils.Commands.CreerAppareil;

public sealed record CreerAppareilCommand(
    Guid AppareilId, Guid EtablissementId, string NomAppareil, string TypeAppareil, string? EmpreinteMaterielle = null) : IRequest<Guid>;
```

- [ ] **Step 4: Implémenter — `CreerAppareilHandler.cs`**

Remplacer le corps de `Handle` :

```csharp
public async Task<Guid> Handle(CreerAppareilCommand request, CancellationToken ct)
{
    var maintenant = DateTime.UtcNow;

    // Idempotent : le client appelle cet endpoint à chaque cycle de synchronisation (jamais
    // seulement à la première fois), pour s'auto-réparer si son état local "déjà enregistré"
    // a été perdu (réinstallation, fichier local supprimé...). Un second appel avec le même
    // AppareilId ne doit jamais échouer ni dupliquer la ligne.
    var existant = await _appareils.ObtenirParIdAsync(request.AppareilId, request.EtablissementId, ct);
    if (existant is not null)
    {
        existant.EnregistrerContact(request.EmpreinteMaterielle ?? string.Empty, maintenant);
        await _uow.EnregistrerAsync(ct);
        return existant.Id;
    }

    var appareil = new Appareil(request.AppareilId, request.EtablissementId, request.NomAppareil, request.TypeAppareil);
    appareil.EnregistrerContact(request.EmpreinteMaterielle ?? string.Empty, maintenant);

    _appareils.Ajouter(appareil);
    await _uow.EnregistrerAsync(ct);

    return appareil.Id;
}
```

Attention à `Handle_sans_empreinte_ne_modifie_rien_sur_un_appareil_existant`
(Step 1) : ce test attend `Times.Never` sur `EnregistrerAsync` quand rien ne
change — mais le code ci-dessus l'appelle TOUJOURS pour un appareil
existant. Corriger en ne sauvegardant que si quelque chose a changé :

```csharp
if (existant is not null)
{
    var empreinteAvant = existant.EmpreinteMaterielle;
    existant.EnregistrerContact(request.EmpreinteMaterielle ?? string.Empty, maintenant);
    if (existant.EmpreinteMaterielle != empreinteAvant)
    {
        await _uow.EnregistrerAsync(ct);
    }
    return existant.Id;
}
```

- [ ] **Step 5: Lancer les tests, confirmer le succès**

```bash
/home/sidikou/.dotnet/dotnet test tests/GenieSoft.Application.Tests/GenieSoft.Application.Tests.csproj --filter "FullyQualifiedName~CreerAppareilHandlerTests"
```
Attendu : 5/5 (2 existants + 3 nouveaux).

- [ ] **Step 6: Commit**

```bash
git branch --show-current
git add src/GenieSoft.Application/Appareils/Commands/CreerAppareil/ tests/GenieSoft.Application.Tests/Appareils/CreerAppareilHandlerTests.cs
git commit -m "feat(application): CreerAppareilCommand capture l'empreinte matérielle"
```

---

### Task 4: Application — requête de statut de licence (lecture, utilisée à la connexion)

**Files:**
- Create: `src/GenieSoft.Application/Appareils/Queries/ObtenirStatutLicenceAppareil/ObtenirStatutLicenceAppareilQuery.cs`
- Create: `src/GenieSoft.Application/Appareils/Queries/ObtenirStatutLicenceAppareil/ObtenirStatutLicenceAppareilHandler.cs`
- Create: `src/GenieSoft.Application/Appareils/Queries/ObtenirStatutLicenceAppareil/StatutLicenceAppareilDto.cs`
- Test: `tests/GenieSoft.Application.Tests/Appareils/ObtenirStatutLicenceAppareilHandlerTests.cs`

**Interfaces:**
- Consumes: `Appareil.StatutLicence`/`EstBloque(DateTime, TimeSpan)` (Task 1).
- Produces: `StatutLicenceAppareilDto(StatutLicenceAppareil Statut, bool
  EstBloque)` ; `ObtenirStatutLicenceAppareilQuery(Guid AppareilId, Guid
  EtablissementId) : IRequest<StatutLicenceAppareilDto>` — consommé par le
  contrôleur (Task 5).

- [ ] **Step 1: Écrire le test qui échoue**

```csharp
using GenieSoft.Application.Appareils.Queries.ObtenirStatutLicenceAppareil;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Appareils;

public class ObtenirStatutLicenceAppareilHandlerTests
{
    [Fact]
    public async Task Handle_renvoie_le_statut_et_le_blocage_dun_appareil_refuse()
    {
        var appareilId = Guid.NewGuid();
        var etablissementId = Guid.NewGuid();
        var appareil = new Appareil(appareilId, etablissementId, "Tablette", "android");
        appareil.Refuser(DateTime.UtcNow);
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil);
        var handler = new ObtenirStatutLicenceAppareilHandler(repoMock.Object);

        var resultat = await handler.Handle(new ObtenirStatutLicenceAppareilQuery(appareilId, etablissementId), CancellationToken.None);

        Assert.Equal(StatutLicenceAppareil.Refuse, resultat.Statut);
        Assert.True(resultat.EstBloque);
    }

    [Fact]
    public async Task Handle_renvoie_non_bloque_pour_un_appareil_autorise()
    {
        var appareilId = Guid.NewGuid();
        var etablissementId = Guid.NewGuid();
        var appareil = new Appareil(appareilId, etablissementId, "Tablette", "android");
        appareil.Valider(DateTime.UtcNow);
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil);
        var handler = new ObtenirStatutLicenceAppareilHandler(repoMock.Object);

        var resultat = await handler.Handle(new ObtenirStatutLicenceAppareilQuery(appareilId, etablissementId), CancellationToken.None);

        Assert.Equal(StatutLicenceAppareil.Autorise, resultat.Statut);
        Assert.False(resultat.EstBloque);
    }

    [Fact]
    public async Task Handle_refuse_si_lappareil_est_introuvable()
    {
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Appareil?)null);
        var handler = new ObtenirStatutLicenceAppareilHandler(repoMock.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ObtenirStatutLicenceAppareilQuery(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None));
    }
}
```

- [ ] **Step 2: Lancer les tests, confirmer l'échec (fichiers inexistants)**

```bash
/home/sidikou/.dotnet/dotnet test tests/GenieSoft.Application.Tests/GenieSoft.Application.Tests.csproj --filter "FullyQualifiedName~ObtenirStatutLicenceAppareilHandlerTests"
```

- [ ] **Step 3: Implémenter**

`StatutLicenceAppareilDto.cs` :
```csharp
using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.Appareils.Queries.ObtenirStatutLicenceAppareil;

public sealed record StatutLicenceAppareilDto(StatutLicenceAppareil Statut, bool EstBloque);
```

`ObtenirStatutLicenceAppareilQuery.cs` :
```csharp
using MediatR;

namespace GenieSoft.Application.Appareils.Queries.ObtenirStatutLicenceAppareil;

public sealed record ObtenirStatutLicenceAppareilQuery(Guid AppareilId, Guid EtablissementId) : IRequest<StatutLicenceAppareilDto>;
```

`ObtenirStatutLicenceAppareilHandler.cs` :
```csharp
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Appareils.Queries.ObtenirStatutLicenceAppareil;

public sealed class ObtenirStatutLicenceAppareilHandler : IRequestHandler<ObtenirStatutLicenceAppareilQuery, StatutLicenceAppareilDto>
{
    /// <summary>72 heures : le temps que l'opérateur traite une nouvelle demande sans
    /// interrompre un établissement en plein fonctionnement (voir spec, section "Modèle
    /// de données").</summary>
    private static readonly TimeSpan DelaiDeGrace = TimeSpan.FromHours(72);

    private readonly IAppareilRepository _appareils;

    public ObtenirStatutLicenceAppareilHandler(IAppareilRepository appareils) => _appareils = appareils;

    public async Task<StatutLicenceAppareilDto> Handle(ObtenirStatutLicenceAppareilQuery request, CancellationToken ct)
    {
        var appareil = await _appareils.ObtenirParIdAsync(request.AppareilId, request.EtablissementId, ct);
        if (appareil is null)
            throw new RessourceReferenceeIntrouvableException("appareil");

        return new StatutLicenceAppareilDto(appareil.StatutLicence, appareil.EstBloque(DateTime.UtcNow, DelaiDeGrace));
    }
}
```

- [ ] **Step 4: Lancer les tests, confirmer le succès**

```bash
/home/sidikou/.dotnet/dotnet test tests/GenieSoft.Application.Tests/GenieSoft.Application.Tests.csproj --filter "FullyQualifiedName~ObtenirStatutLicenceAppareilHandlerTests"
```

- [ ] **Step 5: Commit**

```bash
git branch --show-current
git add src/GenieSoft.Application/Appareils/Queries/ObtenirStatutLicenceAppareil/ tests/GenieSoft.Application.Tests/Appareils/ObtenirStatutLicenceAppareilHandlerTests.cs
git commit -m "feat(application): requête de statut de licence d'un appareil"
```

---

### Task 5: Application — commande de validation/refus (utilisée par le dashboard)

**Files:**
- Create: `src/GenieSoft.Application/Appareils/Commands/ChangerStatutLicenceAppareil/ChangerStatutLicenceAppareilCommand.cs`
- Create: `src/GenieSoft.Application/Appareils/Commands/ChangerStatutLicenceAppareil/ChangerStatutLicenceAppareilHandler.cs`
- Test: `tests/GenieSoft.Application.Tests/Appareils/ChangerStatutLicenceAppareilHandlerTests.cs`

**Interfaces:**
- Consumes: `Appareil.Valider(DateTime)`/`Refuser(DateTime)` (Task 1).
- Produces: `ChangerStatutLicenceAppareilCommand(Guid AppareilId, Guid
  EtablissementId, bool Autoriser) : IRequest<Unit>` — consommé par le
  contrôleur (Task 6). `Autoriser = true` → `Valider` ; `false` → `Refuser`.

- [ ] **Step 1: Écrire les tests qui échouent**

```csharp
using GenieSoft.Application.Appareils.Commands.ChangerStatutLicenceAppareil;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Appareils;

public class ChangerStatutLicenceAppareilHandlerTests
{
    [Fact]
    public async Task Handle_autorise_lappareil()
    {
        var appareilId = Guid.NewGuid();
        var etablissementId = Guid.NewGuid();
        var appareil = new Appareil(appareilId, etablissementId, "Tablette", "android");
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new ChangerStatutLicenceAppareilHandler(repoMock.Object, uowMock.Object);

        await handler.Handle(new ChangerStatutLicenceAppareilCommand(appareilId, etablissementId, Autoriser: true), CancellationToken.None);

        Assert.Equal(StatutLicenceAppareil.Autorise, appareil.StatutLicence);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_lappareil()
    {
        var appareilId = Guid.NewGuid();
        var etablissementId = Guid.NewGuid();
        var appareil = new Appareil(appareilId, etablissementId, "Tablette", "android");
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new ChangerStatutLicenceAppareilHandler(repoMock.Object, uowMock.Object);

        await handler.Handle(new ChangerStatutLicenceAppareilCommand(appareilId, etablissementId, Autoriser: false), CancellationToken.None);

        Assert.Equal(StatutLicenceAppareil.Refuse, appareil.StatutLicence);
    }

    [Fact]
    public async Task Handle_refuse_si_lappareil_est_introuvable()
    {
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Appareil?)null);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new ChangerStatutLicenceAppareilHandler(repoMock.Object, uowMock.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ChangerStatutLicenceAppareilCommand(Guid.NewGuid(), Guid.NewGuid(), Autoriser: true), CancellationToken.None));
    }
}
```

- [ ] **Step 2: Lancer les tests, confirmer l'échec**

```bash
/home/sidikou/.dotnet/dotnet test tests/GenieSoft.Application.Tests/GenieSoft.Application.Tests.csproj --filter "FullyQualifiedName~ChangerStatutLicenceAppareilHandlerTests"
```

- [ ] **Step 3: Implémenter**

`ChangerStatutLicenceAppareilCommand.cs` :
```csharp
using MediatR;

namespace GenieSoft.Application.Appareils.Commands.ChangerStatutLicenceAppareil;

public sealed record ChangerStatutLicenceAppareilCommand(Guid AppareilId, Guid EtablissementId, bool Autoriser) : IRequest<Unit>;
```

`ChangerStatutLicenceAppareilHandler.cs` :
```csharp
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Appareils.Commands.ChangerStatutLicenceAppareil;

public sealed class ChangerStatutLicenceAppareilHandler : IRequestHandler<ChangerStatutLicenceAppareilCommand, Unit>
{
    private readonly IAppareilRepository _appareils;
    private readonly IUnitOfWork _uow;

    public ChangerStatutLicenceAppareilHandler(IAppareilRepository appareils, IUnitOfWork uow)
    {
        _appareils = appareils;
        _uow = uow;
    }

    public async Task<Unit> Handle(ChangerStatutLicenceAppareilCommand request, CancellationToken ct)
    {
        var appareil = await _appareils.ObtenirParIdAsync(request.AppareilId, request.EtablissementId, ct);
        if (appareil is null)
            throw new RessourceReferenceeIntrouvableException("appareil");

        var maintenant = DateTime.UtcNow;
        if (request.Autoriser)
        {
            appareil.Valider(maintenant);
        }
        else
        {
            appareil.Refuser(maintenant);
        }

        await _uow.EnregistrerAsync(ct);
        return Unit.Value;
    }
}
```

- [ ] **Step 4: Lancer les tests, confirmer le succès puis commit**

```bash
/home/sidikou/.dotnet/dotnet test tests/GenieSoft.Application.Tests/GenieSoft.Application.Tests.csproj --filter "FullyQualifiedName~ChangerStatutLicenceAppareilHandlerTests"
git branch --show-current
git add src/GenieSoft.Application/Appareils/Commands/ChangerStatutLicenceAppareil/ tests/GenieSoft.Application.Tests/Appareils/ChangerStatutLicenceAppareilHandlerTests.cs
git commit -m "feat(application): commande de validation/refus d'un appareil"
```

---

### Task 6: Api — endpoints (empreinte sur la création, statut en lecture, relais dashboard)

**Files:**
- Modify: `src/GenieSoft.Api/Controllers/AppareilsController.cs`
- Create: `src/GenieSoft.Api/Controllers/AppareilsLicenceController.cs`
- Modify: `src/GenieSoft.Api/Program.cs`
- Modify: `src/GenieSoft.Api/appsettings.json`
- Modify: `src/GenieSoft.Api/appsettings.Development.json`
- Test: `tests/GenieSoft.Api.Tests/AppareilsLicenceControllerTests.cs` (si le
  dossier `tests/GenieSoft.Api.Tests` contient déjà des tests de contrôleur
  équivalents — sinon lire `tests/GenieSoft.Api.Tests/PaiementsControllerTests.cs`
  en premier pour en reprendre le patron exact d'intégration, base de test,
  etc.)

**Interfaces:**
- Consumes: `CreerAppareilCommand` (Task 3), `ObtenirStatutLicenceAppareilQuery`
  (Task 4), `ChangerStatutLicenceAppareilCommand` (Task 5).
- Produces: `POST /api/appareils` accepte désormais `EmpreinteMaterielle`
  dans son corps ; `GET /api/appareils/{id}/statut-licence` (JWT,
  permission `appareil.consulter` déjà existante) ; `PUT
  /api/appareils/{id}/statut-licence` (clé secrète `X-Cle-Dashboard-Appareils`,
  jamais JWT) — consommés respectivement par `MoteurSynchronisation` (Task 7),
  `ConnexionViewModel` (Task 9) et le dashboard (Task 11).

- [ ] **Step 1: Lire le patron exact à reproduire**

Lire en entier `src/GenieSoft.Api/Controllers/AmorcageController.cs` —
c'est le patron exact à reproduire pour le nouvel endpoint à clé secrète
(comparaison à temps constant, `[AllowAnonymous]`, `[EnableRateLimiting]`,
log `LogWarning` à chaque écriture).

- [ ] **Step 2: Étendre `AppareilsController.Creer`**

Modifier le record `CreerAppareilRequeteApi` (ajouter un paramètre optionnel) :

```csharp
public sealed record CreerAppareilRequeteApi(Guid AppareilId, string NomAppareil, string TypeAppareil, string? EmpreinteMaterielle = null);
```

Modifier l'appel dans `Creer` :

```csharp
var commande = new CreerAppareilCommand(requete.AppareilId, _utilisateurCourant.EtablissementId!.Value, requete.NomAppareil, requete.TypeAppareil, requete.EmpreinteMaterielle);
```

Ajouter un nouvel endpoint de lecture dans la même classe
`AppareilsController` (après `Creer`) :

```csharp
/// <summary>Lit le statut de licence de l'appareil courant — appelé à la connexion
/// pour décider si le poste doit être bloqué. Requiert la permission "appareil.consulter"
/// (déjà existante, même permission que la liste des appareils).</summary>
/// <param name="id">Identifiant de l'appareil.</param>
/// <param name="ct">Jeton d'annulation.</param>
[HttpGet("{id:guid}/statut-licence")]
[RequierPermission("appareil.consulter")]
public async Task<ActionResult<StatutLicenceAppareilDto>> ObtenirStatutLicence(Guid id, CancellationToken ct)
{
    var resultat = await _mediateur.Send(new ObtenirStatutLicenceAppareilQuery(id, _utilisateurCourant.EtablissementId!.Value), ct);
    return Ok(resultat);
}
```

Ajouter en haut du fichier :
```csharp
using GenieSoft.Application.Appareils.Queries.ObtenirStatutLicenceAppareil;
```

- [ ] **Step 3: Créer le contrôleur du relais dashboard, `AppareilsLicenceController.cs`**

```csharp
using System.Security.Cryptography;
using System.Text;
using GenieSoft.Application.Appareils.Commands.ChangerStatutLicenceAppareil;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace GenieSoft.Api.Controllers;

/// <summary>Options de configuration pour la validation/le refus d'un appareil depuis le
/// dashboard de contrôle (clé secrète dédiée, distincte de celle de l'amorçage — voir
/// docs/superpowers/specs/2026-10-12-licence-appareil-design.md, section "Décision
/// supplémentaire à valider").</summary>
public sealed class DashboardAppareilsOptions
{
    public const string Section = "DashboardAppareils";

    public string CleSecrete { get; set; } = string.Empty;
}

/// <summary>Valide ou refuse un appareil — SEULE écriture possible sur la licence d'un
/// appareil. Jamais accessible via le compte JWT de l'établissement (sinon un
/// établissement pourrait copier le logiciel puis s'auto-approuver, ce qui annule la
/// protection) : appelé exclusivement, serveur à serveur, par le backend du dashboard
/// de contrôle, jamais depuis un navigateur. Même patron que AmorcageController.</summary>
[ApiController]
[Route("api/appareils")]
public sealed class AppareilsLicenceController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly DashboardAppareilsOptions _options;
    private readonly ILogger<AppareilsLicenceController> _logger;

    public AppareilsLicenceController(ISender mediateur, IOptions<DashboardAppareilsOptions> options, ILogger<AppareilsLicenceController> logger)
    {
        _mediateur = mediateur;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>Valide ou refuse un appareil. Retourne 401 si la clé est invalide ou
    /// manquante, 429 si la limite de débit est atteinte.</summary>
    /// <param name="etablissementId">Établissement propriétaire de l'appareil.</param>
    /// <param name="id">Identifiant de l'appareil.</param>
    /// <param name="cleDashboard">Clé secrète fournie via l'en-tête X-Cle-Dashboard-Appareils.</param>
    /// <param name="requete">Autoriser (true) ou refuser (false) l'appareil.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPut("{id:guid}/statut-licence/etablissement/{etablissementId:guid}")]
    [AllowAnonymous]
    [EnableRateLimiting("dashboard-appareils")]
    public async Task<ActionResult> ChangerStatutLicence(
        Guid etablissementId, Guid id,
        [FromHeader(Name = "X-Cle-Dashboard-Appareils")] string? cleDashboard,
        ChangerStatutLicenceRequeteApi requete,
        CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_options.CleSecrete) || cleDashboard is null ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(cleDashboard),
                Encoding.UTF8.GetBytes(_options.CleSecrete)))
        {
            _logger.LogWarning(
                "Tentative de changement de statut de licence avec clé invalide ou manquante depuis {AdresseIp}",
                HttpContext.Connection.RemoteIpAddress);
            return Unauthorized();
        }

        await _mediateur.Send(new ChangerStatutLicenceAppareilCommand(id, etablissementId, requete.Autoriser), ct);

        _logger.LogWarning(
            "Statut de licence changé pour l'appareil {AppareilId} (établissement {EtablissementId}) : {Statut}",
            id, etablissementId, requete.Autoriser ? "Autorisé" : "Refusé");

        return NoContent();
    }
}

/// <summary>Corps de la requête pour valider/refuser un appareil.</summary>
/// <param name="Autoriser">true = autorise l'appareil, false = le refuse.</param>
public sealed record ChangerStatutLicenceRequeteApi(bool Autoriser);
```

Note sur la route : `etablissementId` est passé dans l'URL (pas résolu via
`ICurrentUserService`, qui n'existe pas pour ce canal non authentifié par
JWT) — le dashboard le connaît déjà (il affiche les appareils d'un
établissement précis, lu via `dashboard_lecture`).

- [ ] **Step 4: Câbler les options + la limitation de débit dans `Program.cs`**

Après la ligne `builder.Services.Configure<GenieSoft.Api.Controllers.AmorcageOptions>(...)` :

```csharp
builder.Services.Configure<GenieSoft.Api.Controllers.DashboardAppareilsOptions>(
    builder.Configuration.GetSection(GenieSoft.Api.Controllers.DashboardAppareilsOptions.Section));
```

Après les deux lignes `limitationAmorcagePermitLimit`/`limitationAmorcageFenetreMinutes` :

```csharp
var limitationDashboardAppareilsPermitLimit = builder.Configuration.GetValue("LimitationDebit:DashboardAppareils:PermitLimit", 20);
var limitationDashboardAppareilsFenetreMinutes = builder.Configuration.GetValue("LimitationDebit:DashboardAppareils:FenetreMinutes", 10);
```

Dans le bloc `AddRateLimiter`, après `options.AddPolicy("amorcage", ...)` :

```csharp
options.AddPolicy("dashboard-appareils", httpContext => RateLimitPartition.GetFixedWindowLimiter(
    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "inconnu",
    factory: _ => new FixedWindowRateLimiterOptions
    {
        PermitLimit = limitationDashboardAppareilsPermitLimit,
        Window = TimeSpan.FromMinutes(limitationDashboardAppareilsFenetreMinutes),
        QueueLimit = 0,
    }));
```

- [ ] **Step 5: Ajouter les clés de configuration**

Dans `appsettings.json` (valeurs vides, remplies en production hors dépôt),
au même niveau que la section `"Amorcage"` :

```json
"DashboardAppareils": {
  "CleSecrete": ""
}
```

Dans `appsettings.Development.json`, même niveau que `"Amorcage"` :

```json
"DashboardAppareils": {
  "CleSecrete": "cle-dashboard-appareils-developpement-uniquement"
}
```

- [ ] **Step 6: Build pour vérifier**

```bash
/home/sidikou/.dotnet/dotnet build src/GenieSoft.Api/GenieSoft.Api.csproj
```
Attendu : succès, 0 erreur.

- [ ] **Step 7: Commit**

```bash
git branch --show-current
git add src/GenieSoft.Api/Controllers/AppareilsController.cs src/GenieSoft.Api/Controllers/AppareilsLicenceController.cs src/GenieSoft.Api/Program.cs src/GenieSoft.Api/appsettings.json src/GenieSoft.Api/appsettings.Development.json
git commit -m "feat(api): endpoints de licence d'appareil (statut + relais dashboard)"
```

---

### Task 7: Client.Data — empreinte matérielle + cache local de licence

**Files:**
- Modify: `src/GenieSoft.Client/Directory.Packages.props`
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoft.Client.Data.csproj`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/GestionnaireEmpreinteMaterielle.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client.Data/StockageLicence.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GestionnaireEmpreinteMaterielleTests.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/StockageLicenceTests.cs`

**Interfaces:**
- Produces: `GestionnaireEmpreinteMaterielle.Calculer() : string` (hash
  SHA-256 hex) ; `StockageLicence.LireAsync(GenieSoftLocalDbContext, CancellationToken)
  : Task<(string? Statut, DateTime? DerniereConfirmation)>` ;
  `StockageLicence.EcrireAsync(GenieSoftLocalDbContext, string statut,
  DateTime maintenant, CancellationToken) : Task` — consommés par
  `MoteurSynchronisation`/`ConnexionViewModel` (Tasks 8-9).

- [ ] **Step 1: Ajouter la dépendance (nécessaire pour lire le registre Windows)**

Dans `src/GenieSoft.Client/Directory.Packages.props`, ajouter une ligne près
des autres `PackageVersion` de `GenieSoft.Client.Data` (ex. juste après
`Microsoft.AspNetCore.DataProtection.Extensions`) :

```xml
<PackageVersion Include="Microsoft.Win32.Registry" Version="5.0.0" />
```

Dans `src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoft.Client.Data.csproj`,
ajouter dans le `ItemGroup` des `PackageReference` existants :

```xml
<PackageReference Include="Microsoft.Win32.Registry" />
```

- [ ] **Step 2: Écrire les tests qui échouent — `GestionnaireEmpreinteMaterielleTests.cs`**

```csharp
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class GestionnaireEmpreinteMaterielleTests
{
    [Fact]
    public void Calculer_renvoie_toujours_la_meme_valeur_sur_le_meme_poste()
    {
        var premier = GestionnaireEmpreinteMaterielle.Calculer();
        var second = GestionnaireEmpreinteMaterielle.Calculer();

        Assert.Equal(premier, second);
    }

    [Fact]
    public void Calculer_renvoie_une_chaine_non_vide()
    {
        Assert.False(string.IsNullOrWhiteSpace(GestionnaireEmpreinteMaterielle.Calculer()));
    }

    [Fact]
    public void Calculer_renvoie_un_hash_hexadecimal_de_64_caracteres()
    {
        // SHA-256 en hexadécimal minuscule : toujours 64 caractères, quelle que soit
        // la plateforme/le repli utilisé (registre Windows, /etc/machine-id, GUID de repli).
        var empreinte = GestionnaireEmpreinteMaterielle.Calculer();
        Assert.Equal(64, empreinte.Length);
        Assert.Matches("^[0-9a-f]{64}$", empreinte);
    }
}
```

- [ ] **Step 3: Lancer les tests, confirmer l'échec**

```bash
/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoft.Client.Data.Tests.csproj --filter "FullyQualifiedName~GestionnaireEmpreinteMaterielleTests"
```

- [ ] **Step 4: Implémenter `GestionnaireEmpreinteMaterielle.cs`**

```csharp
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace GenieSoft.Client.Data;

/// <summary>
/// Calcule une empreinte matérielle stable, RECALCULÉE À CHAQUE APPEL (jamais mise en
/// cache dans un fichier à côté de la base locale — ce serait reproduire exactement le
/// défaut de GestionnaireAppareil.appareil-id.txt, qui voyage avec une simple copie de
/// dossier et ne protège donc rien). Plateforme cible réelle de déploiement : Windows
/// (voir GenieSoft-Windows.zip) — MachineGuid, stable tant que Windows n'est pas
/// réinstallé. Linux/macOS (environnement de développement, pas la cible commerciale) :
/// repli dégradé sur /etc/machine-id ou un GUID mis en cache, sans vraie protection.
/// Non infalsifiable (un utilisateur déterminé peut modifier son registre) : élimine
/// seulement le cas trivial visé, copier un dossier d'installation sur un autre PC.
/// </summary>
public static class GestionnaireEmpreinteMaterielle
{
    public static string Calculer()
    {
        var source = LireSourceStable();
        var octets = SHA256.HashData(Encoding.UTF8.GetBytes(source));
        return Convert.ToHexStringLower(octets);
    }

    private static string LireSourceStable()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            try
            {
                using var cle = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
                if (cle?.GetValue("MachineGuid") is string machineGuid && !string.IsNullOrWhiteSpace(machineGuid))
                {
                    return machineGuid;
                }
            }
            catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException)
            {
                // Repli ci-dessous.
            }
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            try
            {
                if (File.Exists("/etc/machine-id"))
                {
                    var id = File.ReadAllText("/etc/machine-id").Trim();
                    if (!string.IsNullOrWhiteSpace(id))
                    {
                        return id;
                    }
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Repli ci-dessous.
            }
        }

        // Repli dégradé (macOS, ou Windows/Linux sans accès au premier moyen) : pas de
        // vraie protection, mais Calculer() doit toujours renvoyer une valeur stable sur
        // CE poste plutôt que d'échouer. Mémorisé en mémoire pour tout le processus — un
        // GUID DIFFÉRENT à chaque appel casserait la comparaison d'empreinte côté serveur
        // à chaque cycle de synchronisation.
        return _repliEnMemoire.Value;
    }

    private static readonly Lazy<string> _repliEnMemoire = new(() => Guid.NewGuid().ToString());
}
```

- [ ] **Step 5: Lancer les tests, confirmer le succès**

```bash
/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoft.Client.Data.Tests.csproj --filter "FullyQualifiedName~GestionnaireEmpreinteMaterielleTests"
```

- [ ] **Step 6: Écrire les tests qui échouent — `StockageLicenceTests.cs`**

Reprendre exactement le patron de `StockageCurseurTests.cs` (lire ce fichier
en premier pour le gabarit de `CheminTemporaire`/nettoyage si présent) :

```csharp
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class StockageLicenceTests
{
    private static string CheminTemporaire() => Path.Combine(Path.GetTempPath(), $"geniesoft-licence-{Guid.NewGuid()}.db");

    [Fact]
    public async Task LireAsync_renvoie_null_sur_une_base_neuve()
    {
        var chemin = CheminTemporaire();
        try
        {
            using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);

            var (statut, derniereConfirmation) = await StockageLicence.LireAsync(contexte, TestContext.Current.CancellationToken);

            Assert.Null(statut);
            Assert.Null(derniereConfirmation);
        }
        finally { Nettoyer(chemin); }
    }

    [Fact]
    public async Task EcrireAsync_puis_LireAsync_renvoie_la_valeur_ecrite()
    {
        var chemin = CheminTemporaire();
        try
        {
            using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
            var maintenant = new DateTime(2026, 10, 12, 10, 0, 0, DateTimeKind.Utc);

            await StockageLicence.EcrireAsync(contexte, "Autorise", maintenant, TestContext.Current.CancellationToken);
            var (statut, derniereConfirmation) = await StockageLicence.LireAsync(contexte, TestContext.Current.CancellationToken);

            Assert.Equal("Autorise", statut);
            Assert.Equal(maintenant, derniereConfirmation);
        }
        finally { Nettoyer(chemin); }
    }

    [Fact]
    public async Task EcrireAsync_appele_deux_fois_remplace_la_valeur_precedente()
    {
        var chemin = CheminTemporaire();
        try
        {
            using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);

            await StockageLicence.EcrireAsync(contexte, "EnAttente", DateTime.UtcNow, TestContext.Current.CancellationToken);
            var maintenant2 = DateTime.UtcNow.AddDays(1);
            await StockageLicence.EcrireAsync(contexte, "Autorise", maintenant2, TestContext.Current.CancellationToken);

            var (statut, derniereConfirmation) = await StockageLicence.LireAsync(contexte, TestContext.Current.CancellationToken);
            Assert.Equal("Autorise", statut);
            Assert.Equal(maintenant2, derniereConfirmation);
        }
        finally { Nettoyer(chemin); }
    }

    private static void Nettoyer(string chemin)
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        foreach (var f in new[] { chemin, chemin + "-wal", chemin + "-shm", chemin + "-journal" })
        {
            if (File.Exists(f)) File.Delete(f);
        }
    }
}
```

(Si `StockageCurseurTests.cs` utilise un patron de nettoyage différent de
celui esquissé ci-dessus, le reprendre à l'identique plutôt que celui-ci —
l'important est la cohérence avec les tests déjà existants dans ce même
dossier.)

- [ ] **Step 7: Lancer les tests, confirmer l'échec**

```bash
/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoft.Client.Data.Tests.csproj --filter "FullyQualifiedName~StockageLicenceTests"
```

- [ ] **Step 8: Implémenter `StockageLicence.cs`, même patron que `StockageCurseur.cs`**

```csharp
using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>
/// Persiste localement le dernier statut de licence confirmé en ligne (voir
/// ConnexionViewModel) dans <c>parametre_local</c>, pour la tolérance hors-ligne de 14
/// jours (docs/superpowers/specs/2026-10-12-licence-appareil-design.md) — même patron
/// que StockageCurseur pour le curseur de synchronisation.
/// </summary>
public static class StockageLicence
{
    public const string CleStatut = "licence_statut";
    public const string CleDerniereConfirmation = "licence_derniere_confirmation";

    public static async Task<(string? Statut, DateTime? DerniereConfirmation)> LireAsync(GenieSoftLocalDbContext contexte, CancellationToken ct)
    {
        var statut = await contexte.ParametresLocaux.AsNoTracking().SingleOrDefaultAsync(p => p.Cle == CleStatut, ct);
        var date = await contexte.ParametresLocaux.AsNoTracking().SingleOrDefaultAsync(p => p.Cle == CleDerniereConfirmation, ct);

        DateTime? derniereConfirmation = date?.Valeur is { } valeurDate &&
            DateTime.TryParse(valeurDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed)
            ? parsed
            : null;

        return (statut?.Valeur, derniereConfirmation);
    }

    public static async Task EcrireAsync(GenieSoftLocalDbContext contexte, string statut, DateTime maintenant, CancellationToken ct)
    {
        await EcrireParametreAsync(contexte, CleStatut, statut, ct);
        await EcrireParametreAsync(contexte, CleDerniereConfirmation, maintenant.ToString("o", CultureInfo.InvariantCulture), ct);
        await contexte.SaveChangesAsync(ct);
    }

    private static async Task EcrireParametreAsync(GenieSoftLocalDbContext contexte, string cle, string valeur, CancellationToken ct)
    {
        var parametre = await contexte.ParametresLocaux.SingleOrDefaultAsync(p => p.Cle == cle, ct);
        if (parametre is null)
        {
            contexte.ParametresLocaux.Add(new ParametreLocal(cle, valeur));
        }
        else
        {
            parametre.ChangerValeur(valeur);
        }
    }
}
```

- [ ] **Step 9: Lancer les tests, confirmer le succès puis commit**

```bash
/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoft.Client.Data.Tests.csproj --filter "FullyQualifiedName~StockageLicenceTests | FullyQualifiedName~GestionnaireEmpreinteMaterielleTests"
git branch --show-current
git add src/GenieSoft.Client/Directory.Packages.props src/GenieSoft.Client/GenieSoft.Client.Data/GenieSoft.Client.Data.csproj src/GenieSoft.Client/GenieSoft.Client.Data/GestionnaireEmpreinteMaterielle.cs src/GenieSoft.Client/GenieSoft.Client.Data/StockageLicence.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GestionnaireEmpreinteMaterielleTests.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/StockageLicenceTests.cs
git commit -m "feat(client-data): empreinte matérielle et cache local de licence"
```

---

### Task 8: Client.Data — `MoteurSynchronisation` envoie l'empreinte à chaque cycle

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client.Data/MoteurSynchronisation.cs:113,120-131`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/MoteurSynchronisationTests.cs` (si ce fichier
  n'existe pas, lire `GenieSoftLocalDbContextMigrationTests.cs` pour le patron
  de base de test SQLite jetable à reprendre, et chercher si un test
  d'intégration de `SynchroniserAsync` existe déjà ailleurs — l'étendre
  plutôt que dupliquer un harnais complet).

**Interfaces:**
- Consumes: `GestionnaireEmpreinteMaterielle.Calculer()` (Task 7).
- Produces: `MoteurSynchronisation` envoie désormais `EmpreinteMaterielle`
  dans son `POST /api/appareils` — aucun changement de signature publique,
  donc aucune interface nouvelle pour les tâches suivantes.

- [ ] **Step 1: Repérer le test existant qui couvre `EnregistrerAppareilAsync`**

```bash
grep -rn "EnregistrerAppareilAsync\|RequeteCreerAppareil" src/GenieSoft.Client/GenieSoft.Client.Data.Tests/
```

S'il existe un test qui vérifie le corps JSON envoyé à `api/appareils` (via
un `HttpMessageHandler` factice), l'étendre pour vérifier que le corps
contient désormais `EmpreinteMaterielle` non vide. S'il n'en existe aucun,
écrire-en un minimal :

```csharp
[Fact]
public async Task SynchroniserAsync_envoie_lempreinte_materielle_a_lenregistrement_de_lappareil()
{
    HttpRequestMessage? requeteAppareil = null;
    var handler = new HttpMessageHandlerFactice(requete =>
    {
        if (requete.RequestUri!.AbsolutePath == "/api/appareils")
        {
            requeteAppareil = requete;
        }
        // ... renvoyer les réponses minimales nécessaires pour les autres appels
        // (journaux-synchronisation/commencer, sync/pull, etc.) — reprendre le patron
        // déjà utilisé par les tests existants de MoteurSynchronisation pour ces appels.
    });
    using var client = new HttpClient(handler) { BaseAddress = new Uri("http://test/") };
    using var contexte = /* contexte SQLite jetable, voir patron existant */;
    var moteur = new MoteurSynchronisation(contexte);

    await moteur.SynchroniserAsync(Guid.NewGuid(), client, 0, CancellationToken.None);

    Assert.NotNull(requeteAppareil);
    var corps = await requeteAppareil!.Content!.ReadAsStringAsync();
    Assert.Contains("EmpreinteMaterielle", corps);
    Assert.DoesNotContain("\"EmpreinteMaterielle\":null", corps);
}
```

Ce test est volontairement esquissé avec un commentaire plutôt qu'un
harnais complet : le sous-agent qui exécute cette tâche DOIT d'abord lire
les tests `MoteurSynchronisation` déjà existants (`grep -rln
"MoteurSynchronisation" src/GenieSoft.Client/GenieSoft.Client.Data.Tests/`)
pour en reprendre le patron RÉEL de double/mock HTTP, plutôt que d'inventer
le sien — ce plan ne peut pas deviner ce patron sans l'avoir sous les yeux.

- [ ] **Step 2: Lancer le(s) test(s) ciblé(s), confirmer l'échec**

```bash
/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoft.Client.Data.Tests.csproj --filter "FullyQualifiedName~envoie_lempreinte"
```

- [ ] **Step 3: Implémenter — modifier `MoteurSynchronisation.cs`**

Ligne 113, remplacer :
```csharp
private sealed record RequeteCreerAppareil(Guid AppareilId, string NomAppareil, string TypeAppareil);
```
par :
```csharp
private sealed record RequeteCreerAppareil(Guid AppareilId, string NomAppareil, string TypeAppareil, string EmpreinteMaterielle);
```

Lignes 120-131, remplacer le corps de `EnregistrerAppareilAsync` :
```csharp
private static async Task EnregistrerAppareilAsync(Guid appareilId, HttpClient client, CancellationToken ct)
{
    try
    {
        var reponse = await client.PostAsJsonAsync(
            "api/appareils",
            new RequeteCreerAppareil(appareilId, Environment.MachineName, "Desktop", GestionnaireEmpreinteMaterielle.Calculer()),
            ct);
        reponse.EnsureSuccessStatusCode();
    }
    catch (Exception)
    {
    }
}
```

Cette méthode reste best-effort (toute exception avalée) : la décision de
blocage ne passe PAS par ce chemin (voir Task 9, qui vérifie le statut de
licence à la connexion séparément) — cette méthode ne fait QUE transmettre
l'empreinte pour que le serveur puisse détecter un changement de machine.

- [ ] **Step 4: Lancer les tests, confirmer le succès puis commit**

```bash
/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoft.Client.Data.Tests.csproj --filter "FullyQualifiedName~MoteurSynchronisation"
git branch --show-current
git add src/GenieSoft.Client/GenieSoft.Client.Data/MoteurSynchronisation.cs src/GenieSoft.Client/GenieSoft.Client.Data.Tests/
git commit -m "feat(client-data): MoteurSynchronisation envoie l'empreinte matérielle"
```

---

### Task 9: Client — service HTTP de statut de licence

**Files:**
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/IServiceLicenceAppareil.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceLicenceAppareil.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/Composition/EnregistrementServices.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceLicenceAppareilTests.cs`

**Interfaces:**
- Produces: `IServiceLicenceAppareil.ObtenirStatutAsync(Guid appareilId,
  CancellationToken ct) : Task<StatutLicenceApiDto>` ;
  `StatutLicenceApiDto(string Statut, bool EstBloque)` — consommé par
  `ConnexionViewModel` (Task 10).

**Note sur le patron HTTP client** : lire d'abord
`src/GenieSoft.Client/GenieSoft.Client/Services/ServiceAppareils.cs` et
`ServiceApiBase.cs` (classe de base dont héritent tous les services HTTP de
ce client — `CreerRequeteAuthentifiee`, `LireMessageErreurAsync`,
`AppelApiEchoueException`) pour reproduire exactement ce patron, pas en
inventer un nouveau.

- [ ] **Step 1: Écrire les tests qui échouent**

Reprendre le patron de test déjà utilisé pour `ServiceEcheanciers`/
`ServiceAppareils` (vérifier `src/GenieSoft.Client/GenieSoft.Client.Tests/`
pour un test HTTP existant sur un `ServiceApiBase`, ex. recherche de
`HttpMessageHandlerFactice` ou équivalent) :

```csharp
[Fact]
public async Task ObtenirStatutAsync_renvoie_le_statut_lu_depuis_lapi()
{
    // Reprendre le même double HTTP que les tests ServiceXxx déjà existants
    // (ex. ServiceEcheanciersTests si ce fichier existe, sinon chercher le
    // patron réel via grep avant d'écrire ce test).
    var service = /* ... */;

    var resultat = await service.ObtenirStatutAsync(Guid.NewGuid(), CancellationToken.None);

    Assert.Equal("Autorise", resultat.Statut);
    Assert.False(resultat.EstBloque);
}

[Fact]
public async Task ObtenirStatutAsync_leve_AppelApiEchoueException_si_lapi_refuse()
{
    // Même patron, réponse HTTP non-succès.
}
```

Le sous-agent qui exécute cette tâche DOIT d'abord lire un test HTTP déjà
existant dans ce dossier pour en reprendre le double HTTP réel — ce plan ne
peut pas deviner son nom exact sans l'avoir sous les yeux.

- [ ] **Step 2: Lancer les tests, confirmer l'échec**

```bash
/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ServiceLicenceAppareilTests"
```

- [ ] **Step 3: Implémenter**

`IServiceLicenceAppareil.cs` :
```csharp
using System;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

public interface IServiceLicenceAppareil
{
    Task<StatutLicenceApiDto> ObtenirStatutAsync(Guid appareilId, CancellationToken ct);
}
```

`ServiceLicenceAppareil.cs` :
```csharp
using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Statut de licence d'un appareil, tel que renvoyé par
/// GET /api/appareils/{id}/statut-licence.</summary>
public sealed record StatutLicenceApiDto(string Statut, bool EstBloque);

/// <summary>Appelle l'endpoint de lecture du statut de licence — utilisé exclusivement
/// par ConnexionViewModel pour décider si le poste doit être bloqué.</summary>
public sealed class ServiceLicenceAppareil : ServiceApiBase, IServiceLicenceAppareil
{
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<StatutLicenceApiDto> ObtenirStatutAsync(Guid appareilId, CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, $"api/appareils/{appareilId}/statut-licence");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<StatutLicenceApiDto>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Réponse vide de l'Api de statut de licence.");
    }
}
```

Si `ServiceApiBase`/`CreerRequeteAuthentifiee` a une signature différente de
celle supposée ici (vérifiée en Step de lecture ci-dessus), l'adapter à la
signature réelle plutôt qu'à celle de cet exemple.

- [ ] **Step 4: Enregistrer le service dans le conteneur DI**

Dans `EnregistrementServices.cs`, trouver la ligne qui enregistre
`IEcheancierRepository`/`ServiceEcheanciers` (ou tout autre `ServiceApiBase`
existant) et ajouter juste après, dans le même style :

```csharp
services.AddSingleton<IServiceLicenceAppareil, ServiceLicenceAppareil>();
```

- [ ] **Step 5: Lancer les tests, confirmer le succès puis commit**

```bash
/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ServiceLicenceAppareilTests"
git branch --show-current
git add src/GenieSoft.Client/GenieSoft.Client/Services/IServiceLicenceAppareil.cs src/GenieSoft.Client/GenieSoft.Client/Services/ServiceLicenceAppareil.cs src/GenieSoft.Client/GenieSoft.Client/Composition/EnregistrementServices.cs src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceLicenceAppareilTests.cs
git commit -m "feat(client): service HTTP de lecture du statut de licence"
```

---

### Task 10: Client (zone ViewModels/Views — autorisée pour cette tâche uniquement) — gate de connexion + écran de blocage

**Files:**
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Auth/ConnexionViewModel.cs`
- Modify: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Auth/AppareilBloqueViewModel.cs`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Views/Auth/AppareilBloqueView.axaml`
- Create: `src/GenieSoft.Client/GenieSoft.Client/Views/Auth/AppareilBloqueView.axaml.cs`
- Test: `src/GenieSoft.Client/GenieSoft.Client.Tests/ConnexionViewModelTests.cs` (étendre
  le fichier existant — lire son patron de double `ServiceAuthLocale`/mocks
  avant d'écrire quoi que ce soit)

**Interfaces:**
- Consumes: `IServiceLicenceAppareil.ObtenirStatutAsync` (Task 9),
  `StockageLicence.LireAsync`/`EcrireAsync` (Task 7),
  `GestionnaireAppareil.ObtenirOuGenererId` (déjà existant).
- Produces: `ConnexionViewModel.EstAppareilBloque` (`bool`),
  `ConnexionViewModel.MessageBlocageAppareil` (`string?`) — lus par
  `MainViewModel.SurConnexionReussie`.

**Avant de coder** : lire `ConnexionViewModel.cs` en entier (le fichier fait
moins de 220 lignes) pour comprendre exactement les deux chemins qui lèvent
`ConnexionReussie` (ligne ~170, connexion en ligne réussie ; ligne ~200,
connexion hors ligne via session en cache) et ce qu'ils ont déjà sous la
main à cet instant (contexte local ouvert ? `HttpClient` encore vivant ?
`AppareilId` déjà résolu ?).

- [ ] **Step 1: Écrire les tests qui échouent (étendre `ConnexionViewModelTests.cs`)**

```csharp
[Fact]
public async Task ConnexionAsync_bloque_si_lapi_renvoie_un_appareil_bloque()
{
    // Reprendre le constructeur de test déjà existant pour ConnexionViewModel, en y
    // injectant un IServiceLicenceAppareil factice qui renvoie EstBloque = true.
    var vm = CreerViewModel(/* ..., serviceLicence: new FakeServiceLicenceAppareil(estBloque: true) */);

    await vm.ConnexionCommand.ExecuteAsync(null);

    Assert.True(vm.EstAppareilBloque);
    Assert.NotNull(vm.MessageBlocageAppareil);
}

[Fact]
public async Task ConnexionAsync_nest_pas_bloque_si_lapi_renvoie_un_appareil_autorise()
{
    var vm = CreerViewModel(/* ..., serviceLicence: new FakeServiceLicenceAppareil(estBloque: false) */);

    await vm.ConnexionCommand.ExecuteAsync(null);

    Assert.False(vm.EstAppareilBloque);
}

[Fact]
public async Task ConnexionAsync_hors_ligne_tolere_une_derniere_confirmation_de_moins_de_14_jours()
{
    // Pré-remplir StockageLicence avec Statut="Autorise", DerniereConfirmation = maintenant - 10 jours,
    // simuler l'échec réseau (FakeServiceLicenceAppareil qui lève HttpRequestException), vérifier
    // que EstAppareilBloque reste false.
}

[Fact]
public async Task ConnexionAsync_hors_ligne_bloque_apres_14_jours_sans_confirmation()
{
    // Même scénario, DerniereConfirmation = maintenant - 15 jours -> EstAppareilBloque == true.
}
```

Le sous-agent DOIT d'abord lire le constructeur/les fakes déjà utilisés par
`ConnexionViewModelTests.cs` (ex. comment `ServiceAuthLocale` y est
substitué) pour écrire un `FakeServiceLicenceAppareil` dans le même style,
et pour savoir comment pré-remplir `StockageLicence` dans le contexte
SQLite de test déjà construit par ce fichier.

- [ ] **Step 2: Lancer les tests, confirmer l'échec**

```bash
/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ConnexionAsync_bloque | FullyQualifiedName~ConnexionAsync_hors_ligne | FullyQualifiedName~ConnexionAsync_nest_pas_bloque"
```

- [ ] **Step 3: Implémenter dans `ConnexionViewModel.cs`**

Ajouter les deux propriétés observables (près des autres `[ObservableProperty]`) :

```csharp
[ObservableProperty]
public partial bool EstAppareilBloque { get; set; }

[ObservableProperty]
public partial string? MessageBlocageAppareil { get; set; }
```

Ajouter une méthode privée, appelée juste avant CHAQUE
`ConnexionReussie?.Invoke(...)` (les deux occurrences, ligne ~170 et ~200) :

```csharp
/// <summary>Délai de tolérance hors-ligne pour un appareil déjà autorisé — voir
/// docs/superpowers/specs/2026-10-12-licence-appareil-design.md.</summary>
private static readonly TimeSpan DelaiToleranceHorsLigne = TimeSpan.FromDays(14);

private async Task VerifierLicenceAppareilAsync(GenieSoftLocalDbContext contexte, CancellationToken ct)
{
    var appareilId = GestionnaireAppareil.ObtenirOuGenererId(DossierDonneesLocal.Resoudre());
    var maintenant = DateTime.UtcNow;

    try
    {
        var statut = await _serviceLicence.ObtenirStatutAsync(appareilId, ct);
        await StockageLicence.EcrireAsync(contexte, statut.Statut, maintenant, ct);
        EstAppareilBloque = statut.EstBloque;
        MessageBlocageAppareil = statut.EstBloque
            ? "Ce poste n'est pas autorisé à utiliser GenieSoft. Contactez le support."
            : null;
    }
    catch (Exception e) when (e is AppelApiEchoueException or HttpRequestException or TaskCanceledException)
    {
        // Hors ligne (ou API indisponible) : repli sur la dernière confirmation connue.
        var (statutConnu, derniereConfirmation) = await StockageLicence.LireAsync(contexte, ct);
        var toujoursValide = statutConnu == "Autorise" && derniereConfirmation is { } date && maintenant - date < DelaiToleranceHorsLigne;

        EstAppareilBloque = !toujoursValide;
        MessageBlocageAppareil = toujoursValide
            ? null
            : "Reconnectez ce poste à internet pour continuer à utiliser GenieSoft.";
    }
}
```

Injecter `IServiceLicenceAppareil` dans le constructeur (ajouter un champ
privé `_serviceLicence`, suivre le patron d'injection déjà utilisé pour les
autres services de ce ViewModel) et appeler `await
VerifierLicenceAppareilAsync(contexte, ct);` juste avant chacun des deux
`ConnexionReussie?.Invoke(...)` — `contexte` est déjà ouvert à cet endroit
dans les deux chemins (vérifié à l'étape "Avant de coder" ci-dessus).

Ajouter en haut du fichier : `using GenieSoft.Client.Data;` (pour
`StockageLicence`/`GestionnaireAppareil`/`DossierDonneesLocal`/
`GenieSoftLocalDbContext`, si pas déjà importé).

- [ ] **Step 4: Créer l'écran de blocage — `AppareilBloqueViewModel.cs`**

```csharp
using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>Écran affiché à la place du tableau de bord quand
/// ConnexionViewModel.EstAppareilBloque est vrai — jamais de blocage sans message clair
/// (voir docs/superpowers/specs/2026-10-12-licence-appareil-design.md).</summary>
public sealed partial class AppareilBloqueViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string Message { get; set; } = string.Empty;

    public AppareilBloqueViewModel(string message) => Message = message;
}
```

`AppareilBloqueView.axaml.cs` (même gabarit que `ConnexionView.axaml.cs`) :
```csharp
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Auth;

public partial class AppareilBloqueView : UserControl
{
    public AppareilBloqueView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
```

`AppareilBloqueView.axaml` — lire d'abord `ConnexionView.axaml` pour le
gabarit exact de page (pas une modale, un écran plein, voir ses balises
racine) et reproduire la même structure avec un contenu minimal :

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:vm="using:GenieSoft.Client.ViewModels.Auth"
             x:Class="GenieSoft.Client.Views.Auth.AppareilBloqueView"
             x:DataType="vm:AppareilBloqueViewModel">
  <!-- Gabarit plein-écran, PAS une modale (voir ConnexionView.axaml pour la
       structure racine exacte à reproduire — ce fichier ne la devine pas). -->
  <StackPanel HorizontalAlignment="Center" VerticalAlignment="Center" Spacing="{DynamicResource Space4}">
    <TextBlock Classes="card-title" Text="Poste non autorisé" HorizontalAlignment="Center" />
    <TextBlock Classes="muted" TextWrapping="Wrap" MaxWidth="480" HorizontalAlignment="Center"
               Text="{Binding Message}" />
  </StackPanel>
</UserControl>
```

- [ ] **Step 5: Câbler la redirection dans `MainViewModel.cs`**

Dans `_ecranParCleNav` (dictionnaire des écrans canoniques par clé de
navigation, cherché près de `"tableau-de-bord"`/`"premiere-connexion"`),
ajouter une entrée `"appareil-bloque"` qui construit `new AppareilBloqueView
{ DataContext = new AppareilBloqueViewModel(_connexionAbonnee?.
MessageBlocageAppareil ?? "Ce poste n'est pas autorisé.") }` — suivre
exactement le patron des entrées voisines déjà présentes dans ce
dictionnaire (vérifier leur forme exacte en lisant le fichier avant
d'écrire celle-ci).

Dans `SurConnexionReussie` (ligne ~434), ajouter la vérification EN
PREMIER, avant le `if (SessionUtilisateur.DoitChangerMotDePasse)` existant :

```csharp
private void SurConnexionReussie(object? sender, EventArgs e)
{
    if (_connexionAbonnee?.EstAppareilBloque == true)
    {
        EcranSelectionne = _ecranParCleNav["appareil-bloque"];
        return;
    }

    _synchronisationArrierePlan.Demarrer();

    if (SessionUtilisateur.DoitChangerMotDePasse)
    {
        ContextePremiereConnexion.MotDePasseActuel = _connexionAbonnee?.MotDePasse;
        EcranSelectionne = _ecranParCleNav["premiere-connexion"];
        return;
    }

    EcranSelectionne = _ecranParCleNav["tableau-de-bord"];
}
```

Important : la synchro en arrière-plan (`_synchronisationArrierePlan.
Demarrer()`) ne démarre PAS si l'appareil est bloqué — cohérent avec
l'intention (un poste bloqué ne doit ni pousser ni tirer de données).

- [ ] **Step 6: Lancer les tests, confirmer le succès**

```bash
/home/sidikou/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests/GenieSoft.Client.Tests.csproj --filter "FullyQualifiedName~ConnexionViewModelTests"
```

- [ ] **Step 7: Build du client complet (XAML compilé, vérifie les deux nouveaux fichiers .axaml)**

```bash
/home/sidikou/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client/GenieSoft.Client.csproj
```
Attendu : succès, 0 erreur.

- [ ] **Step 8: Commit**

```bash
git branch --show-current
git add src/GenieSoft.Client/GenieSoft.Client/ViewModels/Auth/ src/GenieSoft.Client/GenieSoft.Client/ViewModels/MainViewModel.cs src/GenieSoft.Client/GenieSoft.Client/Views/Auth/AppareilBloqueView.axaml src/GenieSoft.Client/GenieSoft.Client/Views/Auth/AppareilBloqueView.axaml.cs src/GenieSoft.Client/GenieSoft.Client.Tests/ConnexionViewModelTests.cs
git commit -m "feat(client): bloque un poste non autorisé à la connexion"
```

---

### Task 11: Dashboard de contrôle — validation/refus d'un appareil

**Files:**
- Modify: `dashboard-controle/DashboardControle.Web/Services/ServiceLectureDashboard.cs`
- Create: `dashboard-controle/DashboardControle.Web/Services/ServiceRelaisValidationAppareil.cs`
- Modify: `dashboard-controle/DashboardControle.Web/Program.cs`
- Modify: `dashboard-controle/DashboardControle.Web/appsettings.json`
- Modify: `dashboard-controle/DashboardControle.Web/appsettings.Development.json`
- Modify: la page qui affiche les appareils d'un établissement (chercher
  via `grep -rln "ObtenirAppareilsAsync" dashboard-controle/DashboardControle.Web/Pages/`
  — probablement `Etablissement.cshtml`/`Etablissement.cshtml.cs`)
- Test: `dashboard-controle/DashboardControle.Web.Tests/ServiceRelaisValidationAppareilTests.cs`
  (même patron qu'un éventuel `ServiceRelaisAmorcageTests.cs` — le chercher
  d'abord via `find dashboard-controle -iname "*RelaisAmorcage*Tests*"`)

**Interfaces:**
- Consumes: `PUT /api/appareils/{id}/statut-licence/etablissement/{etablissementId}`
  (Task 6, clé `X-Cle-Dashboard-Appareils`).
- Produces : aucune nouvelle interface pour d'autres tâches (dernière tâche
  du plan).

- [ ] **Step 1: Étendre `ServiceLectureDashboard.ObtenirAppareilsAsync`**

Modifier le record `AppareilLecture` :
```csharp
public sealed record AppareilLecture(
    Guid AppareilId,
    string NomAppareil,
    string TypeAppareil,
    DateTime? DerniereSync,
    string StatutLicence,
    DateTime? DateDebutAttente);
```

Modifier la requête SQL et le mapping dans `ObtenirAppareilsAsync` :
```csharp
await using var commande = new NpgsqlCommand(
    "SELECT appareil_id, nom_appareil, type_appareil, derniere_sync, statut_licence, date_debut_attente " +
    "FROM appareil WHERE etablissement_id = @id AND NOT est_supprime ORDER BY nom_appareil",
    connexion);
commande.Parameters.AddWithValue("id", etablissementId);
await using var lecteur = await commande.ExecuteReaderAsync(ct);

var resultats = new List<AppareilLecture>();
while (await lecteur.ReadAsync(ct))
{
    resultats.Add(new AppareilLecture(
        lecteur.GetGuid(0), lecteur.GetString(1), lecteur.GetString(2),
        lecteur.IsDBNull(3) ? null : lecteur.GetDateTime(3),
        lecteur.GetString(4),
        lecteur.IsDBNull(5) ? null : lecteur.GetDateTime(5)));
}
return resultats;
```

(`statut_licence` est mappé côté Api avec `HasConversion<string>()` — lu ici
comme une simple chaîne, "EnAttente"/"Autorise"/"Refuse".)

Il n'y a aucun test à écrire d'abord pour ce Step : `ServiceLectureDashboard`
lit une vraie base Postgres (pas de double HTTP/mocké ici, voir son
commentaire de classe) — vérifier qu'un test d'intégration existant pour
cette classe tourne déjà contre une base de test réelle
(`grep -rln "ServiceLectureDashboard" dashboard-controle/DashboardControle.Web.Tests/`)
et l'étendre pour vérifier les deux nouvelles colonnes si un tel test existe ;
sinon, passer directement à la vérification manuelle du Step 5.

- [ ] **Step 2: Créer `ServiceRelaisValidationAppareil.cs`, même patron que `ServiceRelaisAmorcage.cs`**

```csharp
using Microsoft.Extensions.Options;

namespace DashboardControle.Web.Services;

public sealed class OptionsApiDashboardAppareils
{
    public const string Section = "ApiDashboardAppareils";

    public string UrlBase { get; set; } = string.Empty;
    public string CleSecrete { get; set; } = string.Empty;
}

/// <summary>Seule écriture possible sur la licence d'un appareil depuis ce dashboard —
/// relais serveur à serveur vers PUT /api/appareils/{id}/statut-licence/etablissement/
/// {etablissementId}, jamais appelé depuis le navigateur (même garde que
/// ServiceRelaisAmorcage).</summary>
public sealed class ServiceRelaisValidationAppareil
{
    private readonly HttpClient _client;
    private readonly OptionsApiDashboardAppareils _options;

    public ServiceRelaisValidationAppareil(HttpClient client, IOptions<OptionsApiDashboardAppareils> options)
    {
        _client = client;
        _options = options.Value;
    }

    public async Task ChangerStatutAsync(Guid etablissementId, Guid appareilId, bool autoriser, CancellationToken ct)
    {
        var requete = new HttpRequestMessage(
            HttpMethod.Put,
            $"{_options.UrlBase.TrimEnd('/')}/api/appareils/{appareilId}/statut-licence/etablissement/{etablissementId}")
        {
            Content = JsonContent.Create(new { Autoriser = autoriser }),
        };
        requete.Headers.Add("X-Cle-Dashboard-Appareils", _options.CleSecrete);

        var reponse = await _client.SendAsync(requete, ct);
        reponse.EnsureSuccessStatusCode();
    }
}
```

Ajouter `using System.Net.Http.Json;` en haut si absent.

- [ ] **Step 3: Câbler dans `Program.cs` et `appsettings*.json`**

Dans `Program.cs`, après les lignes qui enregistrent `OptionsApiAmorcage`/
`ServiceRelaisAmorcage` :
```csharp
builder.Services.Configure<OptionsApiDashboardAppareils>(builder.Configuration.GetSection(OptionsApiDashboardAppareils.Section));
builder.Services.AddHttpClient<ServiceRelaisValidationAppareil>();
```

Dans `appsettings.Development.json`, après la section `"ApiAmorcage"` :
```json
"ApiDashboardAppareils": {
  "UrlBase": "http://localhost:5139",
  "CleSecrete": "cle-dashboard-appareils-developpement-uniquement"
}
```
(Cette valeur de `CleSecrete` DOIT correspondre exactement à celle posée
dans `src/GenieSoft.Api/appsettings.Development.json` à la Task 6 — mêmes
deux fichiers, même valeur littérale, sinon 401 en développement.)

Dans `appsettings.json` :
```json
"ApiDashboardAppareils": {
  "UrlBase": "",
  "CleSecrete": ""
}
```

- [ ] **Step 4: Ajouter les boutons sur la page établissement**

Chercher la page qui affiche déjà les appareils (`ObtenirAppareilsAsync`) :
```bash
grep -rln "ObtenirAppareilsAsync" dashboard-controle/DashboardControle.Web/Pages/
```

Lire son `.cshtml`/`.cshtml.cs` en entier pour comprendre comment la liste
d'appareils est déjà affichée (probablement une boucle `@foreach` sur
`Model.Appareils`), puis :
- Dans le `.cshtml.cs` : injecter `ServiceRelaisValidationAppareil`, ajouter
  deux `OnPost` (ou handlers Razor Pages équivalents, suivre le patron déjà
  utilisé par le formulaire d'amorçage de ce même projet pour la convention
  exacte) : `OnPostAutoriserAppareilAsync(Guid appareilId)` et
  `OnPostRefuserAppareilAsync(Guid appareilId)`, chacun appelant
  `ChangerStatutAsync` puis redirigeant vers la même page (`RedirectToPage`)
  pour rafraîchir la liste.
- Dans le `.cshtml` : pour chaque appareil dont `StatutLicence ==
  "EnAttente"`, afficher un badge "En attente de validation" + deux
  boutons "Autoriser"/"Refuser" postant vers ces deux handlers avec
  `appareilId` en valeur cachée.

Ce Step ne fournit pas de code Razor exact : la structure réelle de cette
page (mise en page partagée, classes CSS déjà en place) doit être lue
d'abord — un gabarit inventé ici casserait la cohérence visuelle du reste
du dashboard sans l'avoir vue.

- [ ] **Step 5: Vérification manuelle**

```bash
/home/sidikou/.dotnet/dotnet build dashboard-controle/DashboardControle.Web/DashboardControle.Web.csproj
```
Attendu : succès. Lancer ensuite `dotnet run --project
dashboard-controle/DashboardControle.Web` et vérifier à l'œil que la page
établissement affiche bien les boutons pour un appareil en attente (créer
un appareil de test via `POST /api/appareils` avec un jeton valide si
nécessaire pour en avoir un à afficher).

- [ ] **Step 6: Commit**

```bash
git branch --show-current
git add dashboard-controle/DashboardControle.Web/Services/ServiceLectureDashboard.cs dashboard-controle/DashboardControle.Web/Services/ServiceRelaisValidationAppareil.cs dashboard-controle/DashboardControle.Web/Program.cs dashboard-controle/DashboardControle.Web/appsettings.json dashboard-controle/DashboardControle.Web/appsettings.Development.json dashboard-controle/DashboardControle.Web/Pages/
git commit -m "feat(dashboard): validation/refus d'un appareil en attente"
```

---

## Self-Review (effectué par l'auteur du plan, pas une tâche à exécuter)

**Couverture de la spec** :
- Empreinte matérielle → Task 7.
- Statut de licence + délai de grâce 72h → Task 1 (Domain) + Task 4 (requête).
- Détection de copie (empreinte différente) → Task 1 (`EnregistrerContact`) + Task 3/8 (envoi à chaque cycle).
- Validation/refus depuis le dashboard, clé dédiée, jamais JWT → Task 5, 6, 11.
- Blocage à la connexion + écran dédié → Task 9, 10.
- Tolérance hors-ligne 14 jours → Task 7 (`StockageLicence`) + Task 10 (`VerifierLicenceAppareilAsync`).
- Champ quota posé mais non appliqué → Task 1 (`Etablissement.MaxAppareils`).
- Migration client ET serveur → Task 2, rappelée explicitement en Global Constraints.

**Écart assumé par rapport à la spec d'origine** : la spec envisageait que
le blocage soit détecté en continu via le cycle de synchronisation
(`MoteurSynchronisation`/`EtatSynchronisation`). Ce plan simplifie
volontairement : le blocage n'est vérifié qu'à la connexion
(`ConnexionViewModel`), pas pendant une session déjà ouverte — un appareil
révoqué en cours de journée reste fonctionnel jusqu'au prochain démarrage.
Raison : `EnregistrerAppareilAsync` (`MoteurSynchronisation`) est
explicitement conçu comme best-effort, jamais bloquant pour le push/pull
réel (voir son commentaire de tête) ; faire porter le blocage par ce même
chemin aurait soit cassé cette garantie de résilience, soit exigé une
mécanique réactive (abonnement à `EtatLicence.Changed` depuis `AppShell`)
disproportionnée pour la V1. Si l'utilisateur veut un blocage réactif en
cours de session, ce sera une tâche séparée, après validation du
comportement "vérifié à la connexion" en usage réel.
