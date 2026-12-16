# Incident : les tests écrivaient dans la base de développement

GenieSoft, 2026-12-15 (RAPPORT §225-§226). À relire avant de lancer des tests sur un projet, et à donner à l'IA qui travaille dessus.

## Le symptôme

- Chaque nouvelle école créée dans le Client se remplissait de données de tests.
- La base du poste (`~/.local/share/GenieSoft/geniesoft-local.db`) pesait 248 Mo.
- Preuve : la base a été modifiée à 15:24:58 ; la suite de tests de §224 s'est terminée à 15:25:03.

## Illustration

```text
AVANT : un seul dossier pour deux usages

  dotnet run   (le Client, le développeur)  ──┐
                                              ├──►  ~/.local/share/GenieSoft/
  dotnet test  (≈ 3 700 tests, lancés       ──┘     geniesoft-local.db, poste.json, preferences.json…
                par l'IA à chaque étape)

APRÈS : chacun le sien

  dotnet run   (le Client)                  ────►  ~/.local/share/GenieSoft/     jamais touché par les tests
  dotnet test  (chaque lancement)           ────►  /tmp/geniesoft-tests-XXXX/    neuf, effacé à la fin
                                                   un test échoue si ce n'est pas le cas
```

## Pourquoi c'est arrivé

Dans le code :

1. Le dossier des données est choisi à un seul endroit, `DossierDonneesLocal.Resoudre()` : le dossier du programme s'il contient déjà une
   base, sinon le dossier personnel de l'utilisateur. Rien n'était prévu pour les tests.
2. Les tests étaient compilés dans un dossier à part (`--artifacts-path`, pour ne pas gêner `dotnet run`). Sans base à côté d'eux, ils
   prenaient le dossier personnel, celui du Client. Au moins 36 fichiers de tests ouvraient ainsi la vraie base.
3. Aucun test ne vérifiait où les tests écrivaient : la pollution était silencieuse.

Côté IA (Claude Code) :

4. Elle a affirmé « les tests n'écrivent jamais dans ~/.local/share/GenieSoft » sans l'avoir vérifié. C'était faux.
5. Elle lançait les suites complètes à chaque étape, et chaque lancement ajoutait des données dans la base.
6. Sa première correction (§225) était une variable d'environnement (`XDG_DATA_HOME`) à poser à la main avant chaque lancement : Linux
   seulement, et rien n'empêche de l'oublier.

**À retenir** : une protection qu'il faut « penser à faire » finit par être oubliée. Elle doit être dans le code, et un test doit la vérifier.

## La solution (§226)

### 1. Une entrée réservée aux tests, là où le dossier est choisi

Elle crée un dossier temporaire neuf (Linux et Windows), le fixe pour tout le processus et l'efface à la fin. Elle refuse d'agir trop tard :
si le vrai dossier a déjà été choisi, quelque chose a peut-être déjà écrit dedans.

```csharp
public static string RedirigerPourTests()
{
    string dossier;
    lock (Verrou)
    {
        if (_memorise is not null)
            throw new InvalidOperationException($"Le dossier des données est déjà résolu ({_memorise}) : redirection trop tard.");
        dossier = _memorise = Directory.CreateTempSubdirectory("geniesoft-tests-").FullName;
    }
    AppDomain.CurrentDomain.ProcessExit += (_, _) =>
    {
        try { Directory.Delete(dossier, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } // fichier encore ouvert (Windows)
    };
    return dossier;
}
```

`Resoudre()` renvoie `_memorise` dès qu'il est fixé. Tout ce qui passe par lui suit sans autre changement : base, clés, rattachement,
préférences, sauvegardes, journaux. L'application n'appelle jamais cette méthode : rien ne change pour elle.

### 2. Appelée automatiquement avant le premier test

Chaque projet de tests du poste a un initialiseur de module. Il s'exécute au chargement du projet, avant tout test : personne n'a rien à
se rappeler.

```csharp
internal static class DossierDonneesDeTestInitialiseur
{
    [ModuleInitializer]
    public static void Initialiser() => DossierDonneesLocal.RedirigerPourTests();
}
```

Ailleurs : NUnit `[SetUpFixture]`, MSTest `[AssemblyInitialize]`, pytest `conftest.py`, Jest `setupFiles`.

### 3. Un test garde-fou dans chaque projet

Il échoue si un jour les tests visent de nouveau le dossier personnel : redirection supprimée, déplacée ou appelée trop tard.

```csharp
[Fact]
public void Les_tests_n_ecrivent_jamais_dans_le_dossier_de_l_utilisateur()
{
    var personnel = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GenieSoft");
    var dossier = DossierDonneesLocal.Resoudre();
    using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();

    Assert.StartsWith(Path.Combine(Path.GetTempPath(), "geniesoft-tests-"), dossier, StringComparison.Ordinal);
    Assert.False(dossier.StartsWith(personnel, StringComparison.Ordinal), $"Les tests visent le dossier de l'utilisateur : {dossier}");
    Assert.StartsWith(dossier, contexte.Database.GetDbConnection().DataSource, StringComparison.Ordinal);
}
```

### 4. Vérifier, puis nettoyer

1. Photographier le dossier personnel.
2. Lancer les suites complètes **sans** aucun réglage manuel.
3. Le photographier de nouveau. Aucune différence n'est attendue.

```bash
find ~/.local/share/GenieSoft -printf '%p|%s|%T@\n' | sort > avant.txt
env -u XDG_DATA_HOME dotnet test <projet de tests>
find ~/.local/share/GenieSoft -printf '%p|%s|%T@\n' | sort > apres.txt
diff avant.txt apres.txt && echo "inchangé"
ls -d /tmp/geniesoft-tests-* 2>/dev/null | wc -l   # 0 : le ménage de fin marche
```

Sous Windows, même principe :
`Get-ChildItem "$env:LOCALAPPDATA\GenieSoft" -Recurse | % { "$($_.FullName)|$($_.Length)|$($_.LastWriteTimeUtc.Ticks)" } | Sort-Object`.

Ensuite seulement, effacer le dossier pollué **en entier** : base, clés, `poste.json`, préférences, sauvegardes. Effacer la base seule
laisserait le poste rattaché à l'ancienne école. Au lancement suivant, le Client recrée tout et redemande le rattachement.

## Mesures pour un autre projet

Dès le premier test :

- Tous les chemins de données passent par **une seule** fonction : base, configuration, cache, journaux, clés. Jamais
  `Environment.GetFolderPath(...)` ni un chemin en dur ailleurs.
- Cette fonction a une redirection réservée aux tests. Elle est appelée **automatiquement** au démarrage des tests (initialiseur de module,
  fixture globale) et pointe vers un dossier temporaire neuf.
- Un test garde-fou échoue si les tests visent les vraies données.
- Côté serveur, chaque lancement de tests a sa propre base jetable (Testcontainers), jamais la base de développement. C'est déjà le cas ici
  pour PostgreSQL.
- Un script recrée les données de démonstration à la demande : la base de développement doit pouvoir être effacée sans regret.

Avant de laisser une IA lancer des tests sur la machine :

- Lui demander où les tests écrivent, et exiger une preuve : le code de redirection et le test garde-fou, pas une simple affirmation.
- Au premier lancement, photographier le dossier de données avant et après.
- Sauvegarder la base de développement si elle contient quelque chose d'important.
- Lui donner la règle ci-dessous.

Signes d'alerte :
- des données que personne n'a créées ;
- une base qui grossit toute seule ;
- un fichier de données modifié à l'heure d'un lancement de tests.

## Règle à donner à l'IA

À coller dans le `CLAUDE.md` du projet, ou dans `~/.claude/CLAUDE.md` pour qu'elle vaille dans tous les projets :

```markdown
## Tests et données réelles
- Les tests ne doivent JAMAIS lire ni écrire mes données réelles : base de développement, dossier de données de l'application
  (~/.local/share/<App>, %LOCALAPPDATA%\<App>), base serveur de développement.
- Avant de lancer une suite de tests pour la première fois, vérifier dans le code où elle écrit. Si elle peut toucher mes données :
  ne pas la lancer, me le dire.
- L'isolement se fait dans le code des tests (initialiseur, fixture), jamais avec une variable d'environnement à ne pas oublier.
- Un test doit échouer si les tests visent de nouveau mes données.
- Ne jamais affirmer que les tests sont isolés sans l'avoir vérifié.
- Ne jamais effacer ni « nettoyer » mes données sans mon accord.
```

## Limites chez nous

- Le dossier des impressions de bulletins ne passe pas par `DossierDonneesLocal`, donc il n'est pas redirigé. Aucun test n'y écrit
  aujourd'hui.
- La protection n'a été lancée que sous Linux. Sous Windows, le code est le même.
- La base serveur de développement (PostgreSQL) n'a pas été touchée. Une ancienne école peut y garder des données de tests envoyées par la
  synchronisation. Une nouvelle école sur un poste neuf ne devrait rien en recevoir (non vérifié).
- Chaque lancement de tests prend environ 1 minute de plus, pour créer une base neuve.
