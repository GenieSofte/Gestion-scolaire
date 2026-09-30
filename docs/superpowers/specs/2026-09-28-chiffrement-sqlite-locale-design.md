# Chiffrement au repos de la base SQLite locale

## Contexte

`GenieSoftLocalDbContext.CreerOptions` ouvre aujourd'hui la base locale en
clair (`.UseSqlite($"Data Source={cheminFichier};Foreign Keys=False")`).
Cette base contient des données d'élèves mineurs (notes, absences,
sanctions, adresses), tous les paiements/échéanciers, et le jeton de
session en cache (`SessionAuthentificationLocale`) — recommandation
sécurité n°1 du rapport du collègue (`RAPPORT.md` §10.6) : un poste volé ou
oublié, ou une clé USB de sauvegarde qui traîne, expose tout en clair.

Client cible : Avalonia Desktop (.NET 10), déployé sur **Windows et
Linux** uniquement (pas macOS/iOS/Android/Browser à ce jour, malgré les
cibles de compilation présentes dans `Directory.Packages.props`).

## Décisions actées

- **Chiffrement** : SQLCipher, via `SQLitePCLRaw.bundle_e_sqlcipher` —
  remplace le provider `bundle_e_sqlite3` implicite du projet
  `GenieSoft.Client.Data` uniquement. `GenieSoft.Client.Data.Tests` reste
  en clair (voir section Tests).
- **Clé** : jamais stockée à côté du fichier qu'elle protège. Une clé de
  256 bits par poste, générée une seule fois, récupérée via le stockage
  sécurisé natif de l'OS.
- **Bases existantes non chiffrées** : pas de migration in-place. Une base
  non chiffrée détectée à l'ouverture est renommée
  (`.pre-chiffrement.bak`, jamais supprimée) et remplacée par une base
  neuve chiffrée, repeuplée par la synchronisation habituelle. Toute
  écriture locale non encore synchronisée à cet instant est perdue —
  compromis explicitement accepté à ce stade du projet (aucun poste réel
  n'a aujourd'hui de données locales non chiffrées qu'on ne peut pas se
  permettre de perdre).
- **Repli si le stockage sécurisé de l'OS est indisponible** (ex. Linux
  sans trousseau actif) : dégradation vers une clé dérivée d'un fichier
  local à permissions restreintes, plutôt que de bloquer le démarrage de
  l'application. Protection nettement plus faible dans ce cas précis —
  documentée comme telle, jamais présentée comme équivalente au stockage
  sécurisé de l'OS.

## Composants

### `IStockageCleSecurise` (interface, `GenieSoft.Client.Data`)

```csharp
public interface IStockageCleSecurise
{
    byte[]? Lire();
    void Ecrire(byte[] cle);
}
```

Une implémentation par mécanisme de stockage, testable indépendamment via
cette interface (fakes en test, jamais le vrai OS).

### `StockageCleWindows`

Utilise `System.Security.Cryptography.ProtectedData`
(`DataProtectionScope.CurrentUser`) pour chiffrer la clé de 256 bits
elle-même avant de l'écrire dans un petit fichier local
(`cle-chiffrement.dat`, dossier retourné par `DossierDonneesLocal.Resoudre()`
— même convention que `GestionnaireAppareil`). Le fichier chiffré par DPAPI
est illisible en dehors d'une session ouverte sous ce même compte Windows.

### `StockageCleLinuxSecretService`

Appelle le binaire externe `secret-tool` (paquet `libsecret-tools`) :
`secret-tool store --label="GénieSoft" application geniesoft cle-locale
<identifiant-poste>` pour écrire, `secret-tool lookup application
geniesoft cle-locale <identifiant-poste>` pour lire — sortie/entrée en
hexadécimal (la clé binaire n'est jamais passée en clair sur la ligne de
commande, seulement via stdin/stdout du processus). Absence du binaire,
timeout, ou code de sortie non nul : traité comme un échec de lecture/
écriture, jamais comme une exception qui remonte — la façade (section
suivante) retombe alors sur le repli.

### `StockageCleReplique` (repli, toutes plateformes)

Écrit la clé dans `cle-chiffrement-repli.dat` (dossier
`DossierDonneesLocal.Resoudre()`), permissions restreintes au compte
courant :
- Linux : `File.SetUnixFileMode(chemin, UnixFileMode.UserRead |
  UnixFileMode.UserWrite)` après écriture.
- Windows : ce chemin n'est atteint que si `StockageCleWindows` a
  lui-même échoué (cas très marginal, DPAPI étant natif à l'OS) — pas de
  restriction ACL supplémentaire au-delà de l'héritage NTFS par défaut du
  dossier utilisateur.

Écriture atomique (fichier temporaire puis `File.Move(overwrite: true)`),
même patron que `GestionnaireAppareil.ObtenirOuGenererId`.

### `StockageCleChiffrement` (façade statique, `GenieSoft.Client.Data`)

```csharp
public static class StockageCleChiffrement
{
    public static byte[] ObtenirOuGenererCle();
}
```

Sélectionne l'implémentation primaire selon `RuntimeInformation.
IsOSPlatform(OSPlatform.Windows)` / `OSPlatform.Linux`, avec repli
automatique et silencieux vers `StockageCleReplique` si `Lire()` renvoie
`null` ET qu'`Ecrire()` échoue (exception avalée, jamais remontée — même
philosophie de robustesse que le reste de la couche locale : une
protection plus faible ne doit jamais empêcher l'application de
fonctionner). Génère la clé (`RandomNumberGenerator.GetBytes(32)`) au tout
premier appel sur un poste neuf, la mémorise en statique pour le reste du
processus après la première lecture réussie (même convention que
`DossierDonneesLocal._memorise`).

## Intégration dans `GenieSoftLocalDbContext`

```csharp
public static DbContextOptions<GenieSoftLocalDbContext> CreerOptions(string cheminFichier)
{
    var cle = StockageCleChiffrement.ObtenirOuGenererCle();
    var cleHex = Convert.ToHexString(cle);
    return new DbContextOptionsBuilder<GenieSoftLocalDbContext>()
        .UseSqlite($"Data Source={cheminFichier};Foreign Keys=False;Password={cleHex}")
        .Options;
}
```

## Bascule (bases existantes non chiffrées)

Intégrée dans `CreerOptions`, avant de construire les options EF : si
`File.Exists(cheminFichier)`, une vérification légère (ouverture directe
`Microsoft.Data.Sqlite` avec la même chaîne de connexion + clé, tentative
d'une requête triviale sur `sqlite_master`) détecte si le fichier existant
n'est pas un fichier SQLCipher valide sous cette clé — cas d'une base
créée par une version antérieure de l'application, jamais chiffrée. Dans
ce cas : renommer le fichier (`geniesoft-local.db` → `geniesoft-local.db.
pre-chiffrement.bak`, jamais écrasé s'il existe déjà — suffixe numéroté en
repli) avant de retourner les options EF pointant vers le chemin
désormais libre. Le flux normal qui suit déjà chaque appel
(`EnsureCreated`/`MigrationsLocales.Appliquer`, dans
`OuvrirBaseParDefaut`) crée alors une base neuve chiffrée à
l'emplacement standard, sans changement de son côté.

## Tests

- `SQLitePCLRaw.bundle_e_sqlcipher` ajouté au `PackageReference` de
  `GenieSoft.Client.Data` uniquement (`Directory.Packages.props` du
  client, nouvelle entrée) — `GenieSoft.Client.Data.Tests` continue
  d'utiliser le provider en clair par défaut (`bundle_e_sqlite3`, via
  `Microsoft.EntityFrameworkCore.Sqlite` sans changement), pour rester
  rapide et simple : la majorité des tests existants (migrations locales,
  repositories, preuves de synchro bout-en-bout) n'ont pas besoin d'une
  vraie base chiffrée pour rester valides.
- **Un test dédié, isolé** (nouveau fichier, `Client.Data.Tests`) prouve
  concrètement le chiffrement : crée une base via le chemin de production
  (`GenieSoftLocalDbContext.CreerOptions` avec une vraie clé de test),
  vérifie qu'ouvrir ce même fichier avec le provider SQLite **non
  chiffré** échoue (`SqliteException`), puis qu'ouvrir avec la bonne clé
  réussit.
- `StockageCleReplique` et `StockageCleChiffrement` (façade, logique de
  sélection/repli) sont testés directement via `IStockageCleSecurise`
  (fakes en mémoire pour les implémentations primaires — jamais le vrai
  DPAPI/`secret-tool` en test automatisé).
- `StockageCleWindows`/`StockageCleLinuxSecretService` : pas testables en
  CI sans le vrai OS/trousseau actif. Vérifiées manuellement par
  l'utilisateur au moment de la vérification finale du lot, sur un vrai
  poste Windows et un vrai poste Linux — même limite déjà documentée pour
  d'autres lots de ce projet qui touchent au système d'exploitation réel
  (ex. vérification interactive GUI, jamais faite en CI).
- Test de bascule : une base non chiffrée pré-existante (créée à la main
  dans le test, hors du chemin SQLCipher) est bien renommée en
  `.pre-chiffrement.bak` et remplacée par une base neuve chiffrée et
  fonctionnelle après `CreerOptions` + `EnsureCreated`/`Appliquer`.

## Hors périmètre (rappel)

- Migration in-place d'une base existante non chiffrée (décidé : bascule
  par remplacement, pas de conversion en place).
- macOS/iOS/Android/Browser (aucun déploiement réel à ce jour malgré les
  cibles de compilation présentes).
- Rotation de clé, ré-chiffrement périodique.
- Réactivation des clés étrangères SQLite (`Foreign Keys=True`) —
  chantier séparé déjà identifié (`RAPPORT.md` §10.6), sans lien direct
  avec le chiffrement.
- Chiffrement du fichier de configuration `client.settings.json` ou du
  fichier `appareil-id.txt` — hors périmètre, aucune donnée sensible n'y
  vit (URL de l'API, identifiant d'établissement, identifiant d'appareil).

## Contraintes globales (héritées du reste du projet)

- Nommage français partout, TDD, un commit par tâche.
- Ne jamais toucher `src/GenieSoft.Client/GenieSoft.Client/ViewModels/`,
  `Views/`, `Controls/` — zone du collègue.
- Lancer uniquement les tests filtrés pertinents à chaque tâche.
- Aucune dégradation silencieuse de la protection ne doit jamais empêcher
  l'application de démarrer ou de fonctionner (principe déjà appliqué
  partout ailleurs dans la couche locale : un échec de mécanisme
  périphérique ne bloque jamais l'utilisateur).
