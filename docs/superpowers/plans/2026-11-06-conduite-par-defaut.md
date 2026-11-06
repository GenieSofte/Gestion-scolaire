# Note de conduite par défaut — plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal :** une note de conduite par défaut réglée une fois pour l'école, appliquée à chaque élève par le moteur des bulletins, que le conseil de classe peut seulement baisser avec un motif.

**Architecture :** le réglage vit sur `Etablissement`, la baisse sur `DecisionConseilClasse` ; le moteur (`MoteurBulletin`) reçoit le défaut et les notes du conseil en entrée et ignore alors les évaluations de conduite. Le poste (`ServiceApercuBulletin`) et le serveur (`GenererSynthesesPeriodeHandler`) lui passent les mêmes données ; le serveur rejoue les règles à la poussée.

**Tech Stack :** C# / .NET 10, EF Core (PostgreSQL serveur, SQLite poste), Avalonia, xUnit, Moq.

**Spec :** `docs/superpowers/specs/2026-11-06-conduite-par-defaut-design.md`

## Global Constraints

- Réglage `NoteConduiteParDefaut` : vide, ou de 0 à 20, deux décimales au plus. Vide = calcul identique à aujourd'hui.
- Note du conseil `NoteConduite` : de 0 au défaut, deux décimales au plus ; motif `MotifConduite` obligatoire (200 caractères au plus) ; une note égale au défaut est enregistrée vide, motif effacé.
- Calcul : moyenne de conduite = `min(note du conseil, défaut)` sinon le défaut ; les évaluations de la matière Conduite sont ignorées quand le défaut est rempli.
- Messages exacts : « L'école n'a pas de note de conduite par défaut : la conduite se note par des évaluations. », « La note de conduite doit être comprise entre 0 et {défaut}. », « La note de conduite a deux décimales au plus. », « Indiquez le motif de la baisse de conduite. », « Le motif de la baisse de conduite ne peut pas dépasser 200 caractères. », « La note de conduite par défaut doit être comprise entre 0 et 20. », « La note de conduite par défaut a deux décimales au plus. »
- Aucun nouveau code de permission. Décider = `bulletin.generer` ; réglage = `etablissement.modifier`.
- 38 migrations locales attendues après ce lot.
- `~/.dotnet/dotnet` ; pour `dotnet ef` : `export DOTNET_ROOT=$HOME/.dotnet PATH=$HOME/.dotnet:$PATH`.
- Commits locaux seulement, fichiers ajoutés par chemin explicite, message terminé par `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Après chaque commit : `git fetch -q . integration/fusion-2026-09-22:main`.
- Écrans de la zone de Saino Kader : exception écrite dans `COLLABORATEUR-DEMARRAGE.md` section 3 **avant** la tâche 6.

---

### Task 1 : Domaine — règles, réglage de l'école, décision du conseil

**Files :**
- Modify : `src/GenieSoft.Domain/Regles/ReglesConseilClasse.cs`, `src/GenieSoft.Domain/Regles/ReglesParametresAcademiques.cs`, `src/GenieSoft.Domain/Entities/Etablissement.cs`, `src/GenieSoft.Domain/Entities/DecisionConseilClasse.cs`
- Test : `tests/GenieSoft.Domain.Tests/Regles/ReglesConseilClasseTests.cs`, `tests/GenieSoft.Domain.Tests/Entities/DecisionConseilClasseTests.cs`, `tests/GenieSoft.Domain.Tests/Entities/EtablissementTests.cs`

**Interfaces — Produces :**
- `ReglesConseilClasse.ChampNoteConduite = "NoteConduite"`, `ChampMotifConduite = "MotifConduite"`, `LongueurMotifConduiteMax = 200`, `ResultatValidation ValiderNoteConduite(decimal? note, string? motif, decimal? defaut)`
- `ReglesParametresAcademiques.ChampNoteConduite = "NoteConduite"`, `ResultatValidation ValiderNoteConduiteParDefaut(decimal? note)`
- `Etablissement.NoteConduiteParDefaut : decimal?` ; `ModifierParametresAcademiques(..., DateTime maintenant, decimal? noteConduiteParDefaut = null)`
- `DecisionConseilClasse.NoteConduite : decimal?`, `MotifConduite : string?` ; constructeur `(..., Guid? auteurId, decimal? noteConduite = null, string? motifConduite = null, decimal? noteConduiteParDefaut = null)` ; `Enregistrer(..., Guid? auteurId, DateTime maintenant, decimal? noteConduite = null, string? motifConduite = null, decimal? noteConduiteParDefaut = null)`

- [ ] **Step 1 : tests qui échouent**

`ReglesConseilClasseTests.cs` (ajout) :

```csharp
    [Theory]
    [InlineData(null, null)]
    [InlineData(18.0, null)]
    public void Sans_note_ou_sans_defaut_rien_n_est_exige(double? note, double? defaut)
    {
        if (note is null)
            Assert.True(ReglesConseilClasse.ValiderNoteConduite(null, null, (decimal?)defaut).EstValide);
        else
            Assert.Equal("L'école n'a pas de note de conduite par défaut : la conduite se note par des évaluations.",
                ReglesConseilClasse.ValiderNoteConduite((decimal)note, "Motif", null).Erreur(ReglesConseilClasse.ChampNoteConduite));
    }

    [Theory]
    [InlineData(19, "La note de conduite doit être comprise entre 0 et 18.")]
    [InlineData(-1, "La note de conduite doit être comprise entre 0 et 18.")]
    [InlineData(12.345, "La note de conduite a deux décimales au plus.")]
    public void Une_note_hors_bornes_est_refusee(double note, string message) =>
        Assert.Equal(message, ReglesConseilClasse.ValiderNoteConduite((decimal)note, "Exclusion", 18m).Erreur(ReglesConseilClasse.ChampNoteConduite));

    [Fact]
    public void Une_baisse_demande_un_motif_de_200_caracteres_au_plus()
    {
        Assert.Equal("Indiquez le motif de la baisse de conduite.",
            ReglesConseilClasse.ValiderNoteConduite(14m, "  ", 18m).Erreur(ReglesConseilClasse.ChampMotifConduite));
        Assert.Equal("Le motif de la baisse de conduite ne peut pas dépasser 200 caractères.",
            ReglesConseilClasse.ValiderNoteConduite(14m, new string('x', 201), 18m).Erreur(ReglesConseilClasse.ChampMotifConduite));
        Assert.True(ReglesConseilClasse.ValiderNoteConduite(14m, "Exclusion de trois jours", 18m).EstValide);
    }
```

`DecisionConseilClasseTests.cs` (ajout) :

```csharp
    [Fact]
    public void Une_baisse_de_conduite_est_gardee_avec_son_motif()
    {
        var decision = new DecisionConseilClasse(Etablissement, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, null, null, Auteur,
            noteConduite: 14m, motifConduite: "  Exclusion de trois jours ", noteConduiteParDefaut: 18m);

        Assert.Equal(14m, decision.NoteConduite);
        Assert.Equal("Exclusion de trois jours", decision.MotifConduite);
    }

    [Fact]
    public void Une_note_egale_au_defaut_est_enregistree_vide()
    {
        var decision = new DecisionConseilClasse(Etablissement, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, null, null, Auteur,
            noteConduite: 18m, motifConduite: "Rien", noteConduiteParDefaut: 18m);

        Assert.Null(decision.NoteConduite);
        Assert.Null(decision.MotifConduite);
    }

    [Fact]
    public void Une_note_au_dessus_du_defaut_est_refusee()
    {
        var erreur = Assert.Throws<DomainException>(() => new DecisionConseilClasse(Etablissement, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            null, null, null, null, null, null, Auteur, noteConduite: 19m, motifConduite: "Exemplaire", noteConduiteParDefaut: 18m));

        Assert.Equal("La note de conduite doit être comprise entre 0 et 18.", erreur.Message);
    }

    [Fact]
    public void Enregistrer_sans_note_efface_la_baisse()
    {
        var decision = new DecisionConseilClasse(Etablissement, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, null, null, Auteur,
            noteConduite: 14m, motifConduite: "Exclusion", noteConduiteParDefaut: 18m);

        decision.Enregistrer(null, null, null, null, null, null, Auteur, Maintenant, noteConduite: null, motifConduite: "ignoré", noteConduiteParDefaut: 18m);

        Assert.Null(decision.NoteConduite);
        Assert.Null(decision.MotifConduite);
    }
```

`EtablissementTests.cs` (ajout ; reprendre la fabrique d'établissement déjà utilisée dans ce fichier, ici `new Etablissement(Guid.NewGuid(), "École", Secteur.Prive)`) :

```csharp
    [Fact]
    public void La_note_de_conduite_par_defaut_est_facultative_et_bornee()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "École", Secteur.Prive);

        etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow, 18m);
        Assert.Equal(18m, etablissement.NoteConduiteParDefaut);

        etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow, null);
        Assert.Null(etablissement.NoteConduiteParDefaut);

        Assert.Equal("La note de conduite par défaut doit être comprise entre 0 et 20.",
            Assert.Throws<DomainException>(() => etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow, 21m)).Message);
    }
```

- [ ] **Step 2 : vérifier l'échec**

Run : `~/.dotnet/dotnet test tests/GenieSoft.Domain.Tests --filter "FullyQualifiedName~ReglesConseilClasseTests|FullyQualifiedName~DecisionConseilClasseTests|FullyQualifiedName~EtablissementTests"`
Expected : échec de compilation (`ValiderNoteConduite`, `NoteConduite`, paramètre `noteConduiteParDefaut` inconnus).

- [ ] **Step 3 : implémentation**

`ReglesConseilClasse.cs`, après `LongueurChoixMax` :

```csharp
    public const string ChampNoteConduite = "NoteConduite";
    public const string ChampMotifConduite = "MotifConduite";

    public const int LongueurMotifConduiteMax = 200;

    /// <summary>Note de conduite fixée au conseil de classe (spec 2026-11-06) : facultative ; renseignée, elle exige un défaut d'école, reste entre 0 et ce
    /// défaut (le conseil ne peut que baisser), a deux décimales au plus et demande un motif. Le service et l'entité enregistrent vide une note égale au défaut.</summary>
    public static ResultatValidation ValiderNoteConduite(decimal? note, string? motif, decimal? defaut)
    {
        var resultat = new ResultatValidation();
        if (note is not { } n)
        {
            return resultat;
        }

        if (defaut is not { } d)
        {
            return resultat.AjouterErreur(ChampNoteConduite, "L'école n'a pas de note de conduite par défaut : la conduite se note par des évaluations.");
        }

        if (n < 0 || n > d)
        {
            return resultat.AjouterErreur(ChampNoteConduite,
                $"La note de conduite doit être comprise entre 0 et {d.ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))}.");
        }

        if (decimal.Round(n, 2) != n)
        {
            return resultat.AjouterErreur(ChampNoteConduite, "La note de conduite a deux décimales au plus.");
        }

        var propre = TexteNormalise.Nettoyer(motif);
        if (propre.Length == 0)
        {
            resultat.AjouterErreur(ChampMotifConduite, "Indiquez le motif de la baisse de conduite.");
        }
        else if (propre.Length > LongueurMotifConduiteMax)
        {
            resultat.AjouterErreur(ChampMotifConduite, $"Le motif de la baisse de conduite ne peut pas dépasser {LongueurMotifConduiteMax} caractères.");
        }
        else if (TexteNormalise.ContientCaracteresInterdits(propre))
        {
            resultat.AjouterErreur(ChampMotifConduite, "Le motif ne peut contenir ni chevrons ni caractères de contrôle.");
        }

        return resultat;
    }
```

(Si `ResultatValidation.AjouterErreur` ne renvoie pas l'objet, écrire `resultat.AjouterErreur(...); return resultat;`.)

`ReglesParametresAcademiques.cs`, après `ChampCapacite` :

```csharp
    public const string ChampNoteConduite = "NoteConduite";

    /// <summary>Note de conduite par défaut de l'école (spec 2026-11-06) : vide (la conduite se note par des évaluations), ou de 0 à 20 à deux décimales.</summary>
    public static ResultatValidation ValiderNoteConduiteParDefaut(decimal? note)
    {
        var resultat = new ResultatValidation();
        if (note is not { } n)
        {
            return resultat;
        }

        if (n < 0 || n > SeuilMax)
        {
            resultat.AjouterErreur(ChampNoteConduite, "La note de conduite par défaut doit être comprise entre 0 et 20.");
        }
        else if (decimal.Round(n, 2) != n)
        {
            resultat.AjouterErreur(ChampNoteConduite, "La note de conduite par défaut a deux décimales au plus.");
        }

        return resultat;
    }
```

`Etablissement.cs` : après `BlocageBulletinSiImpaye`, ajouter

```csharp
    /// <summary>Note de conduite donnée d'office à chaque élève (spec 2026-11-06) ; vide : la conduite se note par des évaluations.</summary>
    public decimal? NoteConduiteParDefaut { get; private set; }
```

et dans `ModifierParametresAcademiques`, ajouter le paramètre `decimal? noteConduiteParDefaut = null` après `DateTime maintenant`, la ligne `ReglesParametresAcademiques.ValiderNoteConduiteParDefaut(noteConduiteParDefaut).LeverSiInvalide();` avant les affectations, et `NoteConduiteParDefaut = noteConduiteParDefaut;` après `GenerationMatriculeAutomatique = ...`.

`DecisionConseilClasse.cs` : propriétés après `MotifEcart` :

```csharp
    /// <summary>Note de conduite baissée au conseil (spec 2026-11-06) ; vide : l'élève garde la note de conduite par défaut de l'école.</summary>
    public decimal? NoteConduite { get; private set; }
    public string? MotifConduite { get; private set; }
```

Constructeur : ajouter `decimal? noteConduite = null, string? motifConduite = null, decimal? noteConduiteParDefaut = null` après `Guid? auteurId` et les transmettre à `Appliquer`. `Enregistrer` : ajouter les trois mêmes paramètres après `DateTime maintenant`, transmis à `Appliquer`. `Appliquer` reçoit `decimal? noteConduite, string? motifConduite, decimal? noteConduiteParDefaut` en fin de liste et, après les `Garde.Longueur` existants :

```csharp
        if (noteConduite is { } note && noteConduiteParDefaut is { } defaut && note == defaut)
        {
            noteConduite = null;
        }

        ReglesConseilClasse.ValiderNoteConduite(noteConduite, motifConduite, noteConduiteParDefaut).LeverSiInvalide();
        NoteConduite = noteConduite;
        MotifConduite = noteConduite is null ? null : Vide(motifConduite);
```

- [ ] **Step 4 : vérifier le succès** — même commande que l'étape 2 : tous verts.
- [ ] **Step 5 : commit**

```bash
git add src/GenieSoft.Domain/Regles/ReglesConseilClasse.cs src/GenieSoft.Domain/Regles/ReglesParametresAcademiques.cs src/GenieSoft.Domain/Entities/Etablissement.cs src/GenieSoft.Domain/Entities/DecisionConseilClasse.cs tests/GenieSoft.Domain.Tests/Regles/ReglesConseilClasseTests.cs tests/GenieSoft.Domain.Tests/Entities/DecisionConseilClasseTests.cs tests/GenieSoft.Domain.Tests/Entities/EtablissementTests.cs
git commit -m "feat(conduite): note de conduite par defaut de l'ecole et baisse au conseil (domaine)"
```

### Task 2 : Moteur des bulletins

**Files :**
- Modify : `src/GenieSoft.Domain/Bulletins/MoteurBulletin.cs`
- Test : `tests/GenieSoft.Domain.Tests/Bulletins/MoteurBulletinTests.cs`

**Interfaces — Produces :** `EntreeCalculBulletin(..., IReadOnlyList<NoteCalcul> Notes, decimal? NoteConduiteParDefaut = null, IReadOnlyDictionary<Guid, decimal>? NotesConduiteConseil = null)`.

- [ ] **Step 1 : tests qui échouent** — dans la classe `Classe` du fichier de test, ajouter

```csharp
        public ResultatCalculBulletin Calculer(DefinitionModeleBulletin modele, decimal? conduiteParDefaut, IReadOnlyDictionary<Guid, decimal>? conduiteConseil = null) =>
            MoteurBulletin.Calculer(new EntreeCalculBulletin(modele.Calcul, Eleves, Matieres, Evaluations, Notes, conduiteParDefaut, conduiteConseil));
```

puis les tests :

```csharp
    /// <summary>Une matière à 12 (coefficient 2) et une conduite (coefficient 1) notée 9 par une évaluation.</summary>
    private static (Classe Classe, Guid Eleve) ClasseAvecConduite()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        var maths = classe.Matiere("Mathématiques", 2);
        classe.NoteSimple(eleve, maths, CategorieEvaluation.Devoir, 12);
        var conduite = classe.Matiere("Conduite", 1, NatureMatiere.Conduite);
        classe.Note(eleve, classe.Evaluation(conduite, CategorieEvaluation.Autre), 9);
        return (classe, eleve);
    }

    [Fact]
    public void Sans_conduite_par_defaut_le_calcul_ne_change_pas()
    {
        var (classe, eleve) = ClasseAvecConduite();

        var resultat = classe.Calculer(ModelesBulletinPrets.FormationProfessionnelle, null, new Dictionary<Guid, decimal> { [eleve] = 5m }).Eleve(eleve)!;

        Assert.Equal(9m, resultat.Lignes.Single(l => l.Nature == NatureMatiere.Conduite).Moyenne);
        Assert.Equal(11m, resultat.MoyenneGenerale); // (12×2 + 9) ÷ 3
    }

    [Fact]
    public void Avec_une_conduite_par_defaut_l_eleve_la_recoit_et_ses_notes_de_conduite_ne_comptent_pas()
    {
        var (classe, eleve) = ClasseAvecConduite();

        var resultat = classe.Calculer(ModelesBulletinPrets.FormationProfessionnelle, 18m).Eleve(eleve)!;

        var ligne = resultat.Lignes.Single(l => l.Nature == NatureMatiere.Conduite);
        Assert.Equal(18m, ligne.Moyenne);
        Assert.Equal("18,00 (note par défaut)", ligne.Detail);
        Assert.Equal(14m, resultat.MoyenneGenerale); // (12×2 + 18) ÷ 3
    }

    [Fact]
    public void La_note_du_conseil_remplace_le_defaut()
    {
        var (classe, eleve) = ClasseAvecConduite();

        var resultat = classe.Calculer(ModelesBulletinPrets.FormationProfessionnelle, 18m, new Dictionary<Guid, decimal> { [eleve] = 12m }).Eleve(eleve)!;

        var ligne = resultat.Lignes.Single(l => l.Nature == NatureMatiere.Conduite);
        Assert.Equal(12m, ligne.Moyenne);
        Assert.Equal("12,00 (fixée au conseil de classe)", ligne.Detail);
        Assert.Equal(12m, resultat.MoyenneGenerale);
    }

    [Fact]
    public void Une_note_du_conseil_ne_depasse_jamais_un_defaut_baisse_depuis()
    {
        var (classe, eleve) = ClasseAvecConduite();

        var resultat = classe.Calculer(ModelesBulletinPrets.FormationProfessionnelle, 16m, new Dictionary<Guid, decimal> { [eleve] = 17m }).Eleve(eleve)!;

        Assert.Equal(16m, resultat.Lignes.Single(l => l.Nature == NatureMatiere.Conduite).Moyenne);
    }

    [Fact]
    public void Un_niveau_sans_matiere_conduite_n_a_pas_de_conduite()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        classe.NoteSimple(eleve, classe.Matiere("Mathématiques", 2), CategorieEvaluation.Devoir, 12);

        var resultat = classe.Calculer(ModelesBulletinPrets.FormationProfessionnelle, 18m).Eleve(eleve)!;

        Assert.DoesNotContain(resultat.Lignes, l => l.Nature == NatureMatiere.Conduite);
        Assert.Equal(12m, resultat.MoyenneGenerale);
    }

    [Fact]
    public void La_conduite_retenue_compte_pour_une_distinction_a_conduite_minimale()
    {
        var (classe, eleve) = ClasseAvecConduite();
        classe.NoteSimple(eleve, classe.Matieres[0].Id, CategorieEvaluation.Devoir, 20); // mathématiques : 16 de moyenne
        var modele = ModelesBulletinPrets.CollegeLycee with
        {
            Calcul = College with { Distinctions = [new DefinitionDistinction("Félicitations", 14m, ConduiteMinimale: 14m)] },
        };

        Assert.Null(classe.Calculer(modele, 18m, new Dictionary<Guid, decimal> { [eleve] = 10m }).Eleve(eleve)!.DistinctionProposee);
        Assert.Equal("Félicitations", classe.Calculer(modele, 18m).Eleve(eleve)!.DistinctionProposee);
    }
```

- [ ] **Step 2 : vérifier l'échec** — `~/.dotnet/dotnet test tests/GenieSoft.Domain.Tests --filter "FullyQualifiedName~MoteurBulletinTests"` : échec de compilation (`EntreeCalculBulletin` n'a pas 7 paramètres).

- [ ] **Step 3 : implémentation** — dans `MoteurBulletin.cs` :

`EntreeCalculBulletin` devient

```csharp
/// <summary><paramref name="NoteConduiteParDefaut"/> (spec 2026-11-06) : renseignée, la matière Conduite vaut la note du conseil
/// (<paramref name="NotesConduiteConseil"/>, plafonnée au défaut) ou le défaut ; ses évaluations ne comptent plus.</summary>
public sealed record EntreeCalculBulletin(
    ReglesCalculBulletin Regles,
    IReadOnlyList<EleveCalcul> Eleves,
    IReadOnlyList<MatiereCalcul> Matieres,
    IReadOnlyList<EvaluationCalcul> Evaluations,
    IReadOnlyList<NoteCalcul> Notes,
    decimal? NoteConduiteParDefaut = null,
    IReadOnlyDictionary<Guid, decimal>? NotesConduiteConseil = null);
```

Dans `Calculer`, l'appel `CalculerLigne(regles, m, evaluationsParMatiere[m.Id].ToList(), notesParEleve[e.Id].ToList())` devient
`CalculerLigne(regles, m, evaluationsParMatiere[m.Id].ToList(), notesParEleve[e.Id].ToList(), ConduiteImposee(entree, e.Id))`.

Ajouter :

```csharp
    /// <summary>Conduite imposée à l'élève quand l'école a une note par défaut : celle du conseil (jamais au-dessus du défaut), sinon le défaut.</summary>
    private static (decimal Note, string Origine)? ConduiteImposee(EntreeCalculBulletin entree, Guid eleveId)
    {
        if (entree.NoteConduiteParDefaut is not { } defaut)
        {
            return null;
        }

        return entree.NotesConduiteConseil is { } conseil && conseil.TryGetValue(eleveId, out var note)
            ? (Math.Min(note, defaut), "fixée au conseil de classe")
            : (defaut, "note par défaut");
    }
```

`CalculerLigne` reçoit le paramètre `(decimal Note, string Origine)? conduiteImposee` en dernier ; la branche `if (matiere.Nature == NatureMatiere.Conduite)` devient

```csharp
        if (matiere.Nature == NatureMatiere.Conduite)
        {
            composantes = [];
            if (conduiteImposee is { } imposee)
            {
                moyenne = imposee.Note;
                detail = $"{Format(imposee.Note)} ({imposee.Origine})";
            }
            else
            {
                var (m, d) = MoyenneEvaluations(regles.MoyenneComposante, evaluations, notesParEvaluation);
                moyenne = m;
                detail = d;
            }
        }
```

- [ ] **Step 4 : vérifier le succès** — même commande : tous les tests de `MoteurBulletinTests` verts (anciens compris).
- [ ] **Step 5 : commit**

```bash
git add src/GenieSoft.Domain/Bulletins/MoteurBulletin.cs tests/GenieSoft.Domain.Tests/Bulletins/MoteurBulletinTests.cs
git commit -m "feat(conduite): le moteur des bulletins applique la conduite par defaut ou celle du conseil"
```

### Task 3 : Persistance et migrations

**Files :**
- Modify : `src/GenieSoft.Persistence.Commun/Configurations/EtablissementConfiguration.cs`, `src/GenieSoft.Persistence.Commun/Configurations/DecisionConseilClasseConfiguration.cs`, `src/GenieSoft.Client/GenieSoft.Client.Data.Tests/GenieSoftLocalDbContextMigrationTests.cs`
- Create : migrations `NoteConduiteParDefaut` (serveur et poste, générées)

- [ ] **Step 1 : configuration** — `EtablissementConfiguration.cs`, sous `seuil_moyenne_passage` :

```csharp
        builder.Property(e => e.NoteConduiteParDefaut).HasColumnName("note_conduite_par_defaut").HasColumnType("decimal(4,2)");
```

`DecisionConseilClasseConfiguration.cs`, sous `motif_ecart` :

```csharp
        builder.Property(d => d.NoteConduite).HasColumnName("note_conduite").HasColumnType("decimal(4,2)");
        builder.Property(d => d.MotifConduite).HasColumnName("motif_conduite").HasMaxLength(200);
```

- [ ] **Step 2 : migrations**

```bash
export DOTNET_ROOT=$HOME/.dotnet PATH=$HOME/.dotnet:$PATH
dotnet ef migrations add NoteConduiteParDefaut --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api
dotnet ef migrations add NoteConduiteParDefaut --project src/GenieSoft.Client/GenieSoft.Client.Data
```

Relire chaque migration : uniquement trois `AddColumn` (`note_conduite_par_defaut`, `note_conduite`, `motif_conduite`), toutes nullables, et leurs `DropColumn` dans `Down`.

- [ ] **Step 3 : nombre de migrations** — `GenieSoftLocalDbContextMigrationTests.cs` : `Assert.Equal(37, …)` devient `Assert.Equal(38, …)` aux 4 endroits.
- [ ] **Step 4 : vérifier** — `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Data.Tests --filter "FullyQualifiedName~GenieSoftLocalDbContextMigrationTests"` : vert.
- [ ] **Step 5 : commit** — `git add` des deux configurations, du test, et des fichiers de migration créés (chemins listés par `git status`), puis `git commit -m "feat(conduite): colonnes et migrations de la note de conduite"`.

### Task 4 : Serveur — réglage, synthèses officielles, poussée

**Files :**
- Modify : `src/GenieSoft.Api/Controllers/EtablissementController.cs`, `src/GenieSoft.Application/Etablissements/Commands/ModifierParametresAcademiquesEtablissement/ModifierParametresAcademiquesEtablissementCommand.cs`, `…Validator.cs`, `…Handler.cs`, `src/GenieSoft.Application/SynthesesPeriodeEleve/Commands/GenererSynthesesPeriode/GenererSynthesesPeriodeHandler.cs`, `src/GenieSoft.Application/Synchronisation/Commands/PousserChangements/PousserChangementsHandler.cs`, `src/GenieSoft.Infrastructure/DependencyInjection.cs`
- Create : `src/GenieSoft.Domain/Interfaces/IDecisionConseilClasseRepository.cs`, `src/GenieSoft.Infrastructure/Persistence/Repositories/EfDecisionConseilClasseRepository.cs`, `tests/GenieSoft.Application.Tests/Synchronisation/PousserChangementsConduiteTests.cs`
- Test : `tests/GenieSoft.Application.Tests/SynthesesPeriodeEleve/GenererSynthesesPeriodeHandlerTests.cs`

**Interfaces — Produces :** `IDecisionConseilClasseRepository.ObtenirParClassePeriodeAsync(Guid etablissementId, Guid classeId, Guid periodeId, CancellationToken ct) : Task<IReadOnlyList<DecisionConseilClasse>>` ; `GenererSynthesesPeriodeHandler(..., IGabaritBulletinRepository gabarits, IEtablissementRepository? etablissements = null, IDecisionConseilClasseRepository? decisions = null)` ; `PousserChangementsHandler(..., IControleReferencesEtablissement? references = null, IEtablissementRepository? etablissements = null)`.

- [ ] **Step 1 : tests qui échouent**

`GenererSynthesesPeriodeHandlerTests.cs` : `CreerHandler` reçoit trois paramètres facultatifs de plus, `IReadOnlyList<Matiere>? matieres = null, Etablissement? etablissement = null, IReadOnlyList<DecisionConseilClasse>? decisions = null` ; `matieresRepo` renvoie `matieres ?? new List<Matiere>()` ; le constructeur reçoit en plus

```csharp
            EtablissementRetourne(etablissement), DecisionsRetournees(decisions));
```

avec

```csharp
    private static IEtablissementRepository EtablissementRetourne(Etablissement? etablissement)
    {
        var repo = new Mock<IEtablissementRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);
        return repo.Object;
    }

    private static IDecisionConseilClasseRepository DecisionsRetournees(IReadOnlyList<DecisionConseilClasse>? decisions)
    {
        var repo = new Mock<IDecisionConseilClasseRepository>();
        repo.Setup(r => r.ObtenirParClassePeriodeAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(decisions ?? new List<DecisionConseilClasse>());
        return repo.Object;
    }

    /// <summary>Spec 2026-11-06 : avec une conduite par défaut, la note du conseil remplace les évaluations de conduite.
    /// Mathématiques 15 (coefficient 1), conduite baissée à 13 (coefficient 1) : moyenne générale 14.</summary>
    [Fact]
    public async Task Handle_applique_la_note_de_conduite_du_conseil()
    {
        var ctx = Contexte();
        var eleve = Guid.NewGuid();
        var maths = new Matiere(ctx.EtablissementId, "Mathématiques");
        var conduite = new Matiere(ctx.EtablissementId, "Conduite");
        var devoir = new Evaluation(ctx.EtablissementId, ctx.PeriodeId, ctx.ClasseId, maths.Id, Guid.NewGuid(), Guid.NewGuid(), "Devoir 1", DateTime.UtcNow, noteMaximale: 20);
        devoir.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
        devoir.Valider(Guid.NewGuid(), DateTime.UtcNow);
        var etablissement = new Etablissement(Guid.NewGuid(), "EPP test", Secteur.Prive);
        etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow, 18m);
        var decision = new DecisionConseilClasse(ctx.EtablissementId, eleve, ctx.ClasseId, ctx.PeriodeId, null, null, null, null, null, null, Guid.NewGuid(),
            noteConduite: 13m, motifConduite: "Exclusion de trois jours", noteConduiteParDefaut: 18m);
        var handler = CreerHandler(ctx, out var syntheses,
            inscriptions: [new Inscription(ctx.EtablissementId, eleve, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle)],
            evaluations: [devoir],
            notes: [new Note(ctx.EtablissementId, devoir.Id, eleve, valeur: 15m)],
            coefficients:
            [
                new CoefficientMatiere(ctx.EtablissementId, maths.Id, ctx.NiveauClasseId, ctx.AnneeScolaireId, 1m),
                new CoefficientMatiere(ctx.EtablissementId, conduite.Id, ctx.NiveauClasseId, ctx.AnneeScolaireId, 1m),
            ],
            matieres: [maths, conduite], etablissement: etablissement, decisions: [decision]);

        await handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None);

        syntheses.Verify(s => s.Ajouter(It.Is<GenieSoft.Domain.Entities.SynthesePeriodeEleve>(x => x.EleveId == eleve && x.MoyenneGenerale == 14m)), Times.Once);
    }
```

`PousserChangementsConduiteTests.cs` :

```csharp
using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Synchronisation;

/// <summary>Note de conduite poussée par un poste : la fusion contourne le constructeur, le serveur rejoue les bornes avec le défaut de l'école (spec 2026-11-06).</summary>
public class PousserChangementsConduiteTests
{
    private static readonly Guid EtablissementId = Guid.NewGuid();

    private static PousserChangementsHandler Handler(decimal? defaut)
    {
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var etablissement = new Etablissement(Guid.NewGuid(), "EPP test", Secteur.Prive);
        etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow, defaut);
        var etablissements = new Mock<IEtablissementRepository>();
        etablissements.Setup(e => e.ObtenirParIdAsync(EtablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);
        return new PousserChangementsHandler(new Mock<IRegistreEntitesSynchronisables>().Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object,
            etablissements: etablissements.Object);
    }

    private static async Task<string> Pousser(decimal? defaut, decimal? note, string? motif)
    {
        var valeurs = new Dictionary<string, object?>
        {
            [nameof(DecisionConseilClasse.EleveId)] = Guid.NewGuid(),
            [nameof(DecisionConseilClasse.ClasseId)] = Guid.NewGuid(),
            [nameof(DecisionConseilClasse.PeriodeId)] = Guid.NewGuid(),
            [nameof(DecisionConseilClasse.NoteConduite)] = note,
            [nameof(DecisionConseilClasse.MotifConduite)] = motif,
        };
        var changement = new ChangementEntrantDto(Guid.NewGuid(), "decisionconseilclasse", Guid.NewGuid(), "Creation",
            valeurs.ToDictionary(v => v.Key, v => JsonSerializer.SerializeToElement(v.Value)), valeurs.ToDictionary(v => v.Key, _ => DateTime.UtcNow));
        return Assert.Single(await Handler(defaut).Handle(
            new PousserChangementsCommand(EtablissementId, Guid.NewGuid(), [changement], Permissions: ["bulletin.generer"], VersionProtocole: 2),
            CancellationToken.None)).Statut;
    }

    [Fact]
    public async Task Une_baisse_avec_motif_est_appliquee() => Assert.Equal("Applique", await Pousser(18m, 14m, "Exclusion de trois jours"));

    [Fact]
    public async Task Une_note_au_dessus_du_defaut_est_rejetee() => Assert.Equal("Rejete", await Pousser(18m, 19m, "Exemplaire"));

    [Fact]
    public async Task Une_baisse_sans_motif_est_rejetee() => Assert.Equal("Rejete", await Pousser(18m, 14m, null));

    [Fact]
    public async Task Une_note_sans_defaut_d_ecole_est_rejetee() => Assert.Equal("Rejete", await Pousser(null, 14m, "Exclusion"));

    [Fact]
    public async Task Une_decision_sans_note_reste_appliquee() => Assert.Equal("Applique", await Pousser(null, null, null));
}
```

- [ ] **Step 2 : vérifier l'échec** — `~/.dotnet/dotnet test tests/GenieSoft.Application.Tests --filter "FullyQualifiedName~GenererSynthesesPeriodeHandlerTests|FullyQualifiedName~PousserChangementsConduiteTests"` : échec de compilation.

- [ ] **Step 3 : implémentation**

`IDecisionConseilClasseRepository.cs` :

```csharp
using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

/// <summary>Lecture des décisions du conseil de classe côté serveur (spec 2026-11-06) : les synthèses officielles y lisent la note de conduite.</summary>
public interface IDecisionConseilClasseRepository
{
    Task<IReadOnlyList<DecisionConseilClasse>> ObtenirParClassePeriodeAsync(Guid etablissementId, Guid classeId, Guid periodeId, CancellationToken ct);
}
```

`EfDecisionConseilClasseRepository.cs` :

```csharp
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfDecisionConseilClasseRepository : IDecisionConseilClasseRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfDecisionConseilClasseRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<DecisionConseilClasse>> ObtenirParClassePeriodeAsync(Guid etablissementId, Guid classeId, Guid periodeId, CancellationToken ct) =>
        await _contexte.DecisionsConseilClasse.AsNoTracking()
            .Where(d => d.EtablissementId == etablissementId && d.ClasseId == classeId && d.PeriodeId == periodeId && !d.EstSupprime)
            .ToListAsync(ct);
}
```

`DependencyInjection.cs`, à côté de `ISynthesePeriodeEleveRepository` : `services.AddScoped<IDecisionConseilClasseRepository, EfDecisionConseilClasseRepository>();`

`GenererSynthesesPeriodeHandler.cs` : champs `private readonly IEtablissementRepository? _etablissements; private readonly IDecisionConseilClasseRepository? _decisions;`, paramètres facultatifs `IEtablissementRepository? etablissements = null, IDecisionConseilClasseRepository? decisions = null` en fin de constructeur. Juste avant `var resultat = MoteurBulletin.Calculer(...)` :

```csharp
        // Conduite par défaut (spec 2026-11-06) : mêmes entrées que l'aperçu du poste, donc même chiffre.
        var noteConduiteParDefaut = _etablissements is null ? null : (await _etablissements.ObtenirParIdAsync(request.EtablissementId, ct))?.NoteConduiteParDefaut;
        IReadOnlyDictionary<Guid, decimal>? notesConduiteConseil = null;
        if (noteConduiteParDefaut is not null && _decisions is not null)
        {
            notesConduiteConseil = (await _decisions.ObtenirParClassePeriodeAsync(request.EtablissementId, request.ClasseId, request.PeriodeId, ct))
                .GroupBy(d => d.EleveId)
                .Select(g => g.OrderByDescending(d => d.DateModification ?? d.DateCreation).First())
                .Where(d => d.NoteConduite.HasValue)
                .ToDictionary(d => d.EleveId, d => d.NoteConduite!.Value);
        }
```

et l'appel devient `MoteurBulletin.Calculer(new EntreeCalculBulletin(modele.Definition.Calcul, …, notesPertinentes…ToList(), noteConduiteParDefaut, notesConduiteConseil))`.

Commande, validateur, handler et Api du réglage :
- `ModifierParametresAcademiquesEtablissementCommand` : paramètre `decimal? NoteConduiteParDefaut = null` en fin.
- Validateur : `RuleFor(x => x.NoteConduiteParDefaut).InclusiveBetween(0m, 20m).When(x => x.NoteConduiteParDefaut.HasValue);`
- Handler : `request.BlocageBulletinSiImpaye, request.GenerationMatriculeAutomatique, _horloge.Maintenant, request.NoteConduiteParDefaut);`
- Api : `ModifierParametresAcademiquesEtablissementRequeteApi(…, bool GenerationMatriculeAutomatique, decimal? NoteConduiteParDefaut = null)` et `requete.NoteConduiteParDefaut` passé à la commande ; compléter le commentaire XML de la route : « …mode de génération du matricule, note de conduite par défaut (vide = aucune) ».

`PousserChangementsHandler.cs` : champ `private readonly IEtablissementRepository? _etablissements;`, paramètre `IEtablissementRepository? etablissements = null` en fin de constructeur. Dans `VerifierReglesMetier`, ajouter

```csharp
            case Etablissement etablissement:
                ReglesParametresAcademiques.ValiderNoteConduiteParDefaut(etablissement.NoteConduiteParDefaut).LeverSiInvalide();
                break;
```

et la méthode, appelée juste après chacun des deux `VerifierReglesMetier(...)` (création et modification) par `await VerifierNoteConduiteAsync(request, nouvelleEntite, ct);` / `await VerifierNoteConduiteAsync(request, entite, ct);` :

```csharp
    /// <summary>Note de conduite d'une décision du conseil (spec 2026-11-06) : rejouée avec le défaut de l'école, lu sur le serveur. Sans dépôt
    /// d'établissement, aucun défaut n'est connu et toute note est refusée.</summary>
    private async Task VerifierNoteConduiteAsync(PousserChangementsCommand request, EntiteBase entite, CancellationToken ct)
    {
        if (entite is not DecisionConseilClasse { NoteConduite: not null } decision)
            return;

        var defaut = _etablissements is null ? null : (await _etablissements.ObtenirParIdAsync(request.EtablissementId, ct))?.NoteConduiteParDefaut;
        ReglesConseilClasse.ValiderNoteConduite(decision.NoteConduite, decision.MotifConduite, defaut).LeverSiInvalide();
    }
```

(Ajouter `using GenieSoft.Domain.Regles;` si absent.)

- [ ] **Step 4 : vérifier le succès** — même commande : verts, puis `~/.dotnet/dotnet test tests/GenieSoft.Application.Tests` complet et `~/.dotnet/dotnet build src/GenieSoft.Api`.
- [ ] **Step 5 : commit** — tous les fichiers ci-dessus par chemin ; `git commit -m "feat(conduite): reglage, syntheses officielles et poussee cote serveur"`.

### Task 5 : Poste — services

**Files :**
- Modify : `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEtablissement.cs`, `ServiceEtablissementLocal.cs`, `IConseilClasseRepository.cs`, `ServiceConseilClasseLocal.cs`, `ServiceApercuBulletin.cs`
- Test : `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/ServiceConseilClasseLocalTests.cs`

**Interfaces — Produces :**
- `EtablissementApiDto(..., string? CleVerificationCarte = null, decimal? NoteConduiteParDefaut = null)`
- `ModifierParametresAcademiquesEtablissementApiRequest(..., bool GenerationMatriculeAutomatique, decimal? NoteConduiteParDefaut = null)`
- `DecisionConseilApiDto(..., string? MotifEcart, decimal? NoteConduite = null, string? MotifConduite = null)` ; `DecisionConseilSaisie(..., string? MotifEcart, decimal? NoteConduite = null, string? MotifConduite = null)`
- `IConseilClasseRepository.CompterSanctionsAsync(Guid classeId, Guid periodeId, CancellationToken ct) : Task<IReadOnlyDictionary<Guid, int>>` (implémentation par défaut : vide)
- `ServiceApercuBulletin(..., IConseilClasseRepository conseil, IEtablissementRepository? etablissement = null)`

- [ ] **Step 1 : tests qui échouent** — `ServiceConseilClasseLocalTests.cs` (ajout) :

```csharp
    private static async Task DefinirConduiteParDefautAsync(Guid etablissementId, decimal? defaut)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = await contexte.Etablissements.SingleAsync(e => e.Id == etablissementId, Ct);
        etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow, defaut);
        await contexte.SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task Une_baisse_de_conduite_est_enregistree_relue_et_tracee()
    {
        var monde = await CreerMondeAsync(Direction);
        await DefinirConduiteParDefautAsync(monde.EtablissementId, 18m);

        await Conseil.EnregistrerDecisionsAsync(monde.ClasseId, monde.PeriodeId,
            [Saisie(monde.Aminata) with { NoteConduite = 14m, MotifConduite = "Exclusion de trois jours" }], Ct);

        var relue = Assert.Single(await Conseil.ObtenirDecisionsAsync(monde.ClasseId, monde.PeriodeId, Ct));
        Assert.Equal((14m, "Exclusion de trois jours"), (relue.NoteConduite, relue.MotifConduite));
        var audit = Assert.Single(await LireAuditAsync(monde.EtablissementId));
        Assert.Contains("NoteConduite", audit.NouvellesValeurs);
        Assert.Contains("Exclusion de trois jours", audit.NouvellesValeurs);
    }

    [Fact]
    public async Task Une_note_de_conduite_au_dessus_du_defaut_n_enregistre_rien()
    {
        var monde = await CreerMondeAsync(Direction);
        await DefinirConduiteParDefautAsync(monde.EtablissementId, 18m);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => Conseil.EnregistrerDecisionsAsync(monde.ClasseId, monde.PeriodeId,
            [Saisie(monde.Aminata) with { NoteConduite = 19m, MotifConduite = "Exemplaire" }], Ct));

        Assert.Equal("La note de conduite doit être comprise entre 0 et 18.", erreur.Message);
        Assert.Empty(await LireLignesConseilAsync(monde.EtablissementId));
    }

    [Fact]
    public async Task Les_sanctions_de_la_periode_sont_comptees_par_eleve()
    {
        var monde = await CreerMondeAsync(Direction);
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            var typeIncident = new TypeIncident($"I{Guid.NewGuid():N}"[..10], "Bagarre", false, monde.EtablissementId);
            var typeSanction = new TypeSanction($"S{Guid.NewGuid():N}"[..10], "Retenue", false, monde.EtablissementId);
            contexte.TypesIncident.Add(typeIncident);
            contexte.TypesSanction.Add(typeSanction);
            var incident = new IncidentDisciplinaire(monde.EtablissementId, monde.Aminata, typeIncident.Id, new DateTime(2026, 10, 5));
            contexte.IncidentsDisciplinaires.Add(incident);
            contexte.Sanctions.AddRange(
                new Sanction(monde.EtablissementId, incident.Id, monde.Aminata, typeSanction.Id, new DateTime(2026, 10, 6)),
                new Sanction(monde.EtablissementId, incident.Id, monde.Aminata, typeSanction.Id, new DateTime(2027, 1, 10)),   // hors période
                new Sanction(monde.EtablissementId, incident.Id, monde.Zeinabou, typeSanction.Id, new DateTime(2026, 10, 6))); // autre classe
            await contexte.SaveChangesAsync(Ct);
        }

        var comptes = await Conseil.CompterSanctionsAsync(monde.ClasseId, monde.PeriodeId, Ct);

        Assert.Equal(1, comptes[monde.Aminata]);
        Assert.False(comptes.ContainsKey(monde.Boubacar));
        Assert.False(comptes.ContainsKey(monde.Zeinabou));
    }
```

(Si `JournalAudit` nomme autrement ses valeurs sérialisées, utiliser la propriété réelle — lire `src/GenieSoft.Domain/Entities/JournalAudit.cs`.)

- [ ] **Step 2 : vérifier l'échec** — `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~ServiceConseilClasseLocalTests"` : échec de compilation.

- [ ] **Step 3 : implémentation**

`ServiceEtablissement.cs` : `EtablissementApiDto` reçoit `decimal? NoteConduiteParDefaut = null` après `CleVerificationCarte` (commentaire : « Note de conduite donnée d'office à chaque élève (spec 2026-11-06) ; null : la conduite se note par des évaluations. ») ; `ModifierParametresAcademiquesEtablissementApiRequest` reçoit `decimal? NoteConduiteParDefaut = null` en fin.

`ServiceEtablissementLocal.cs` :
- dans `ObtenirEtablissementAsync`, ajouter `etablissement.NoteConduiteParDefaut` comme dernier argument de `new EtablissementApiDto(...)` ;
- dans `ModifierParametresAcademiquesAsync` : après la validation existante, `ReglesParametresAcademiques.ValiderNoteConduiteParDefaut(requete.NoteConduiteParDefaut).LeverSiInvalide();` ; `aChange` reçoit `|| etablissement.NoteConduiteParDefaut != requete.NoteConduiteParDefaut` ; `ValeursReglages` reçoit le paramètre `decimal? conduite` et la clé `["NoteConduiteParDefaut"] = conduite` (les deux appels passent `etablissement.NoteConduiteParDefaut`, puis `requete.NoteConduiteParDefaut`) ; l'appel du domaine passe `DateTime.UtcNow, requete.NoteConduiteParDefaut`.

`IConseilClasseRepository.cs` : les deux records reçoivent `decimal? NoteConduite = null, string? MotifConduite = null` en fin ; l'interface reçoit

```csharp
    /// <summary>Sanctions non annulées de chaque élève de la classe sur les dates de la période (spec 2026-11-06), affichées au conseil de classe.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CompterSanctionsAsync(Guid classeId, Guid periodeId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<Guid, int>>(new Dictionary<Guid, int>());
```

`ServiceConseilClasseLocal.cs` :
- `ObtenirDecisionsAsync` : `new DecisionConseilApiDto(…, d.MotifEcart, d.NoteConduite, d.MotifConduite)` ;
- `EnregistrerDecisionsAsync` : après le contrôle de la période,
  `var defautConduite = (await contexte.Etablissements.AsNoTracking().FirstOrDefaultAsync(e => e.Id == etablissementId, ct))?.NoteConduiteParDefaut;`
  puis `decision.Enregistrer(…, par, maintenant, saisie.NoteConduite, saisie.MotifConduite, defautConduite)` et `new DecisionConseilClasse(…, par, saisie.NoteConduite, saisie.MotifConduite, defautConduite)` ;
- `Champs` reçoit `decimal? noteConduite, string? motifConduite` en fin, avec `["NoteConduite"] = noteConduite?.ToString(CultureInfo.InvariantCulture)` et `["MotifConduite"] = motifConduite` ; les quatre appels passent `decision.NoteConduite, decision.MotifConduite` (ou `null, null` pour l'état vide) ; ajouter `using System.Globalization;` ;
- nouvelle méthode :

```csharp
    public async Task<IReadOnlyDictionary<Guid, int>> CompterSanctionsAsync(Guid classeId, Guid periodeId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var periode = await contexte.PeriodesNotation.AsNoTracking().FirstOrDefaultAsync(p => p.Id == periodeId && p.EtablissementId == etablissementId, ct);
        if (periode is null)
            return new Dictionary<Guid, int>();

        var inscrits = (await contexte.Inscriptions.AsNoTracking()
                .Where(i => i.EtablissementId == etablissementId && i.ClasseId == classeId && !i.EstSupprime)
                .Select(i => i.EleveId)
                .ToListAsync(ct))
            .ToHashSet();
        var sanctions = await contexte.Sanctions.AsNoTracking()
            .Where(s => s.EtablissementId == etablissementId && !s.EstSupprime && s.Statut != StatutSanction.Annulee)
            .Select(s => new { s.EleveId, Date = s.DateDebut ?? s.DateCreation })
            .ToListAsync(ct);

        return sanctions
            .Where(s => inscrits.Contains(s.EleveId) && s.Date.Date >= periode.DateDebut.Date && s.Date.Date <= periode.DateFin.Date)
            .GroupBy(s => s.EleveId)
            .ToDictionary(g => g.Key, g => g.Count());
    }
```

(Ajouter `using GenieSoft.Domain.Enums;`.)

`ServiceApercuBulletin.cs` : champ `private readonly IEtablissementRepository? _etablissement;` et paramètre `IEtablissementRepository? etablissement = null` en fin de constructeur. Après `var modele = choix.Definition;` :

```csharp
        // Conduite par défaut (spec 2026-11-06) : mêmes entrées que les synthèses du serveur.
        var noteConduiteParDefaut = _etablissement is null ? null : (await _etablissement.ObtenirEtablissementAsync(ct)).NoteConduiteParDefaut;

        async Task<IReadOnlyDictionary<Guid, decimal>?> NotesConduite(Guid idPeriode)
        {
            if (noteConduiteParDefaut is null)
                return null;

            var decisions = idPeriode == periodeId ? tacheConseil.Result : await _conseil.ObtenirDecisionsAsync(classeId, idPeriode, ct);
            return decisions.Where(d => d.NoteConduite.HasValue).GroupBy(d => d.EleveId).ToDictionary(g => g.Key, g => g.First().NoteConduite!.Value);
        }
```

`Calculer(Guid idPeriode)` devient `Calculer(Guid idPeriode, IReadOnlyDictionary<Guid, decimal>? notesConduite)` et passe `noteConduiteParDefaut, notesConduite` en fin d'`EntreeCalculBulletin`. Appels : `var resultat = Calculer(periodeId, await NotesConduite(periodeId));` ; la moyenne annuelle construit `resultatsAnnee` par une boucle `foreach (var p in periodesAnnee) resultatsAnnee.Add(p.Id == periodeId ? resultat : Calculer(p.Id, await NotesConduite(p.Id)));`.

- [ ] **Step 4 : vérifier le succès** — même commande : verts ; puis `~/.dotnet/dotnet build src/GenieSoft.Client/GenieSoft.Client`.
- [ ] **Step 5 : commit** — fichiers ci-dessus ; `git commit -m "feat(conduite): services du poste (reglage, conseil, sanctions, apercu du bulletin)"`.

### Task 6 : Écran « Règles » (zone de Saino Kader)

**Files :**
- Modify : `COLLABORATEUR-DEMARRAGE.md` (section 3, exception écrite **d'abord**), `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Parametres/ReglesAcademiquesViewModel.cs`, `src/GenieSoft.Client/GenieSoft.Client/Views/Parametres/ReglesAcademiquesView.axaml`, `src/GenieSoft.Client/GenieSoft.Client.Tests/Parametres/AidesTestParametres.cs`
- Test : `src/GenieSoft.Client/GenieSoft.Client.Tests/ReglesAcademiquesViewModelTests.cs`

- [ ] **Step 1 : exception de zone** — section 3 de `COLLABORATEUR-DEMARRAGE.md`, en tête des exceptions :

```markdown
**EXCEPTION PONCTUELLE (2026-11-06, demandée par Sidikou) — en cours — note de conduite par défaut :**
`ReglesAcademiquesView`/`ReglesAcademiquesViewModel` (carte « Conduite »), `ConseilClasseView`/`ConseilClasseViewModel`/`LignesConseil`
(note de conduite, motif, absences non justifiées et sanctions), `AidesTestParametres` (faux établissement) et leurs tests. Spec :
`docs/superpowers/specs/2026-11-06-conduite-par-defaut-design.md`.
```

Commit séparé : `git add COLLABORATEUR-DEMARRAGE.md && git commit -m "docs(collaborateur): exception de zone pour la note de conduite"`.

- [ ] **Step 2 : tests qui échouent** — `AidesTestParametres.cs`, dans `ModifierParametresAcademiquesAsync` du faux : ajouter `NoteConduiteParDefaut = requete.NoteConduiteParDefaut,` dans le `with`. `ReglesAcademiquesViewModelTests.cs` (ajout) :

```csharp
    [Fact]
    public async Task La_note_de_conduite_par_defaut_se_charge_s_enregistre_et_s_efface()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Direction", [CodesPermission.EtablissementModifier]);
        var (vm, etab) = await CreerAsync(e => e.Etablissement = e.Etablissement with { NoteConduiteParDefaut = null });
        Assert.Null(vm.NoteConduiteParDefaut);

        vm.NoteConduiteParDefaut = 18m;
        await vm.EnregistrerReglesCommand.ExecuteAsync(null);

        Assert.Equal(18m, etab.DerniereModificationAcademique!.NoteConduiteParDefaut);
        Assert.Contains("note de conduite par défaut 18/20", vm.MessageSucces);

        vm.NoteConduiteParDefaut = null;
        await vm.EnregistrerReglesCommand.ExecuteAsync(null);

        Assert.Null(etab.DerniereModificationAcademique!.NoteConduiteParDefaut);
        Assert.Contains("note de conduite par défaut retirée", vm.MessageSucces);
    }

    [Fact]
    public async Task Une_note_de_conduite_hors_bornes_est_signalee_et_rien_n_est_enregistre()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Direction", [CodesPermission.EtablissementModifier]);
        var (vm, etab) = await CreerAsync();

        vm.NoteConduiteParDefaut = 25m;

        Assert.Equal("La note de conduite par défaut doit être comprise entre 0 et 20.", vm.NoteConduiteErreur);
        await vm.EnregistrerReglesCommand.ExecuteAsync(null);
        Assert.Empty(etab.ModificationsAcademiques);
    }
```

(Si la propriété du message de succès porte un autre nom dans `SectionParametresViewModelBase`, utiliser le nom réel.)

- [ ] **Step 3 : vérifier l'échec** — `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~ReglesAcademiquesViewModelTests"`.

- [ ] **Step 4 : implémentation** — `ReglesAcademiquesViewModel.cs` :
- `EtatEnregistre(decimal? Seuil, decimal? Delai, bool Blocage, decimal? Conduite)` ; `Instantane()` ajoute `NoteConduiteParDefaut` ;
- champs :

```csharp
    [ObservableProperty]
    public partial decimal? NoteConduiteParDefaut { get; set; }

    [ObservableProperty]
    public partial string? NoteConduiteErreur { get; set; }

    partial void OnNoteConduiteParDefautChanged(decimal? value) => SurSaisie(ReglesParametresAcademiques.ChampNoteConduite);

    public string AppliqueTexteConduite => "Appliqué aux bulletins : chaque élève reçoit cette note en conduite, que le conseil de classe peut baisser avec un motif.";
```

- chargement : `NoteConduiteParDefaut = etablissement.NoteConduiteParDefaut;` et `NoteConduiteErreur = null` avec les autres erreurs (chargement et annulation) ; annulation : `NoteConduiteParDefaut = etat.Conduite;` ;
- `AfficherErreurs` renvoie `bool` :

```csharp
    private bool AfficherErreurs(string? champ)
    {
        var resultat = Evaluer();
        var conduite = ReglesParametresAcademiques.ValiderNoteConduiteParDefaut(NoteConduiteParDefaut);
        if (champ is null or ReglesParametresAcademiques.ChampSeuil)
            SeuilErreur = resultat.Erreur(ReglesParametresAcademiques.ChampSeuil);
        if (champ is null or ReglesParametresAcademiques.ChampDelai)
            DelaiErreur = resultat.Erreur(ReglesParametresAcademiques.ChampDelai);
        if (champ is null or ReglesParametresAcademiques.ChampNoteConduite)
            NoteConduiteErreur = conduite.Erreur(ReglesParametresAcademiques.ChampNoteConduite);
        return resultat.EstValide && conduite.EstValide;
    }
```

  et l'enregistrement teste `if (!AfficherErreurs(null))` ;
- la requête passe `courant.GenerationMatriculeAutomatique, instantane.Conduite` ;
- `DecrireModifications` ajoute :

```csharp
        if (avant.Conduite != apres.Conduite)
            morceaux.Add(apres.Conduite is { } c
                ? $"note de conduite par défaut {c.ToString("0.##", CultureInfo.GetCultureInfo("fr-FR"))}/20"
                : "note de conduite par défaut retirée");
```

`ReglesAcademiquesView.axaml`, nouvelle carte juste après la carte « Passage en classe supérieure » :

```xml
    <!-- ===================== Conduite (spec 2026-11-06) ===================== -->
    <Border Classes="card card-pad">
      <StackPanel Spacing="{DynamicResource Space4}">
        <StackPanel Spacing="{DynamicResource Space1}">
          <TextBlock Classes="card-title" Text="Conduite" />
          <TextBlock Classes="xs" TextWrapping="Wrap" Text="La note de conduite que chaque élève reçoit d'office sur son bulletin." />
        </StackPanel>

        <StackPanel MaxWidth="480" HorizontalAlignment="Left" Spacing="{DynamicResource Space2}">
          <controls:Field Label="Note de conduite par défaut (sur 20)" Error="{Binding NoteConduiteErreur}"
                          Help="Laissez vide pour noter la conduite par des évaluations. Si vous la remplissez, chaque élève reçoit cette note, que le conseil de classe peut baisser. Chaque niveau doit avoir une matière Conduite avec un coefficient.">
            <NumericUpDown Value="{Binding NoteConduiteParDefaut}" Minimum="0" Maximum="20" Increment="0.5" FormatString="0.##"
                           ShowButtonSpinner="False" IsEnabled="{Binding EstFormulaireModifiable}"
                           AutomationProperties.Name="Note de conduite par défaut, sur 20" />
          </controls:Field>
          <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
            <controls:Badge Classes="success" Content="Appliqué" VerticalAlignment="Center" />
            <TextBlock Classes="xs" TextWrapping="Wrap" VerticalAlignment="Center" Text="{Binding AppliqueTexteConduite}" />
          </StackPanel>
        </StackPanel>
      </StackPanel>
    </Border>
```

- [ ] **Step 5 : vérifier le succès** — même commande : verts (anciens compris).
- [ ] **Step 6 : commit** — VM, vue, aide de test, tests ; `git commit -m "feat(conduite): reglage de la note de conduite dans Parametres > Regles"`.

### Task 7 : Fenêtre du conseil de classe (zone de Saino Kader)

**Files :**
- Modify : `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Modals/LignesConseil.cs`, `ConseilClasseViewModel.cs`, `src/GenieSoft.Client/GenieSoft.Client/Views/Modals/ConseilClasseView.axaml`
- Test : `src/GenieSoft.Client/GenieSoft.Client.Tests/ConseilClasseViewModelTests.cs`

- [ ] **Step 1 : tests qui échouent** — dans `FauxConseil`, ajouter

```csharp
        public Dictionary<Guid, int> Sanctions { get; } = [];

        public Task<IReadOnlyDictionary<Guid, int>> CompterSanctionsAsync(Guid classeId, Guid periodeId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyDictionary<Guid, int>>(Sanctions);
```

puis les tests :

```csharp
    private static void AvecConduite(Banc b) => b.Etablissement.Etablissement = b.Etablissement.Etablissement with { NoteConduiteParDefaut = 18m };

    [Fact]
    public async Task Sans_conduite_par_defaut_la_note_de_conduite_n_apparait_pas()
    {
        var banc = await OuvrirBancAsync(Direction);

        Assert.False(banc.Ligne(1).AConduiteParDefaut);
        Assert.Null(banc.Ligne(1).VersSaisie().NoteConduite);
    }

    [Fact]
    public async Task Avec_un_defaut_la_note_part_du_defaut_et_la_vie_scolaire_est_resumee()
    {
        var banc = await OuvrirBancAsync(Direction, b =>
        {
            AvecConduite(b);
            b.Conseil.Sanctions[b.Eleve(1)] = 1;
        });

        var moussa = banc.Ligne(1);
        Assert.True(moussa.AConduiteParDefaut);
        Assert.Equal(18m, moussa.NoteConduite);
        Assert.False(moussa.EstBaisseConduite);
        Assert.Equal("0 absence non justifiée · 1 sanction", moussa.ResumeVieScolaire);
        Assert.Null(moussa.VersSaisie().NoteConduite);
    }

    [Fact]
    public async Task Une_baisse_sans_motif_bloque_l_enregistrement_puis_part_avec_son_motif()
    {
        var banc = await OuvrirBancAsync(Direction, AvecConduite);
        var moussa = banc.Ligne(1);

        moussa.NoteConduite = 14m;
        await banc.Vm.EnregistrerConseilCommand.ExecuteAsync(null);

        Assert.True(moussa.EstBaisseConduite);
        Assert.Equal("Indiquez le motif de la baisse de conduite.", moussa.MotifConduiteErreur);
        Assert.Equal("Indiquez le motif de la baisse de conduite de Moussa Ali.", banc.Vm.MessageErreur);
        Assert.Empty(banc.Conseil.DecisionsEnregistrees);

        moussa.MotifConduite = "Exclusion de trois jours";
        await banc.Vm.EnregistrerConseilCommand.ExecuteAsync(null);

        var saisie = Assert.Single(banc.Conseil.DecisionsEnregistrees).Single(s => s.EleveId == banc.Eleve(1));
        Assert.Equal((14m, "Exclusion de trois jours"), (saisie.NoteConduite, saisie.MotifConduite));
    }

    [Fact]
    public async Task Une_note_au_dessus_du_defaut_est_refusee_sous_son_champ()
    {
        var banc = await OuvrirBancAsync(Direction, AvecConduite);
        var moussa = banc.Ligne(1);

        moussa.NoteConduite = 19m;
        await banc.Vm.EnregistrerConseilCommand.ExecuteAsync(null);

        Assert.Equal("La note de conduite doit être comprise entre 0 et 18.", moussa.NoteConduiteErreur);
        Assert.Empty(banc.Conseil.DecisionsEnregistrees);
    }

    [Fact]
    public async Task Une_baisse_deja_enregistree_est_reprise()
    {
        var banc = await OuvrirBancAsync(Direction, b =>
        {
            AvecConduite(b);
            b.Conseil.Decisions.Add(new DecisionConseilApiDto(Guid.NewGuid(), b.Eleve(1), Guid.NewGuid(), Guid.NewGuid(), null, null, "Encouragements", "Passe",
                null, null, NoteConduite: 12m, MotifConduite: "Absences répétées"));
        });

        var moussa = banc.Ligne(1);
        Assert.Equal((12m, "Absences répétées"), (moussa.NoteConduite, moussa.MotifConduite));
        Assert.True(moussa.EstBaisseConduite);
    }
```

- [ ] **Step 2 : vérifier l'échec** — `~/.dotnet/dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~ConseilClasseViewModelTests"`.

- [ ] **Step 3 : implémentation** — `LignesConseil.cs`, `LigneConseil` :
- constructeur : paramètres `decimal? noteConduiteParDefaut = null, int absencesNonJustifiees = 0, int sanctions = 0` en fin ; corps :

```csharp
        _noteConduiteParDefaut = noteConduiteParDefaut;
        NoteConduite = noteConduiteParDefaut is null ? null : enregistree?.NoteConduite ?? noteConduiteParDefaut;
        MotifConduite = enregistree?.MotifConduite ?? string.Empty;
        ResumeVieScolaire = $"{Compte(absencesNonJustifiees, "absence non justifiée", "absences non justifiées")} · {Compte(sanctions, "sanction", "sanctions")}";
```

- membres :

```csharp
    private readonly decimal? _noteConduiteParDefaut;

    /// <summary>L'école a une note de conduite par défaut (spec 2026-11-06) : la ligne propose la note de conduite et son motif.</summary>
    public bool AConduiteParDefaut => _noteConduiteParDefaut.HasValue;

    /// <summary>« 2 absences non justifiées · 1 sanction » sur la période : de quoi décider d'une baisse, jamais appliqué automatiquement.</summary>
    public string ResumeVieScolaire { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstBaisseConduite))]
    public partial decimal? NoteConduite { get; set; }

    [ObservableProperty]
    public partial string MotifConduite { get; set; }

    [ObservableProperty]
    public partial string? NoteConduiteErreur { get; set; }

    [ObservableProperty]
    public partial string? MotifConduiteErreur { get; set; }

    /// <summary>La note est sous le défaut : le motif devient visible et obligatoire.</summary>
    public bool EstBaisseConduite => _noteConduiteParDefaut is { } d && NoteConduite is { } n && n < d;

    partial void OnNoteConduiteChanged(decimal? value) => NoteConduiteErreur = null;

    partial void OnMotifConduiteChanged(string value) => MotifConduiteErreur = null;

    /// <summary>La note à enregistrer : vide quand elle vaut le défaut (ce n'est pas une baisse).</summary>
    private decimal? NoteConduiteRetenue => AConduiteParDefaut && NoteConduite != _noteConduiteParDefaut ? NoteConduite : null;

    private static string Compte(int n, string singulier, string pluriel) =>
        $"{n.ToString(CultureInfo.InvariantCulture)} {(n > 1 ? pluriel : singulier)}";
```

- `Valider()` :

```csharp
    public bool Valider()
    {
        AppreciationErreur = ReglesConseilClasse.ValiderAppreciationGenerale(AppreciationGenerale).Erreur(ReglesConseilClasse.ChampAppreciationGenerale);
        MotifErreur = ReglesConseilClasse.ValiderMotifEcart(EstEcart, MotifEcart).Erreur(ReglesConseilClasse.ChampMotifEcart);
        if (AConduiteParDefaut)
        {
            var conduite = NoteConduite is null
                ? null
                : ReglesConseilClasse.ValiderNoteConduite(NoteConduiteRetenue, MotifConduite, _noteConduiteParDefaut);
            NoteConduiteErreur = NoteConduite is null
                ? $"Indiquez la note de conduite (de 0 à {_noteConduiteParDefaut!.Value.ToString("0.##", CultureInfo.GetCultureInfo("fr-FR"))})."
                : conduite!.Erreur(ReglesConseilClasse.ChampNoteConduite);
            MotifConduiteErreur = conduite?.Erreur(ReglesConseilClasse.ChampMotifConduite);
        }

        return AppreciationErreur is null && MotifErreur is null && NoteConduiteErreur is null && MotifConduiteErreur is null;
    }
```

- `VersSaisie()` : ajouter en fin `NoteConduiteRetenue, NoteConduiteRetenue is null ? null : Nul(MotifConduite)` ;
- `using System.Globalization;`.

`ConseilClasseViewModel.cs`, `ChargerAsync` : ajouter `var tacheSanctions = _conseil.CompterSanctionsAsync(_classeId, _periodeId, ct);` au `Task.WhenAll`, puis `var defautConduite = tacheEtablissement.Result.NoteConduiteParDefaut;` et `var sanctions = tacheSanctions.Result;` ; la construction de `LigneConseil` reçoit en fin
`defautConduite, assiduite.Absences - assiduite.AbsencesJustifiees, sanctions.TryGetValue(calcul.EleveId, out var s) ? s : 0`.
Dans `EnregistrerConseilAsync`, le message d'erreur devient :

```csharp
            MessageErreur = premiere.MotifErreur is { } motif && motif.StartsWith("Indiquez pourquoi", StringComparison.Ordinal)
                ? $"Indiquez pourquoi {premiere.SujetEcart} {De(premiere.Nom)} diffère de la proposition."
                : premiere.MotifConduiteErreur is not null && premiere.NoteConduiteErreur is null && premiere.MotifErreur is null && premiere.AppreciationErreur is null
                    ? $"Indiquez le motif de la baisse de conduite {De(premiere.Nom)}."
                    : "Corrigez les champs signalés en rouge, puis réessayez.";
```

`ConseilClasseView.axaml`, dans le `StackPanel` de la ligne, entre le `Grid` des colonnes et le champ « Appréciation générale » :

```xml
                        <StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space3}" IsVisible="{Binding AConduiteParDefaut}">
                          <controls:Field Label="Conduite /20" Error="{Binding NoteConduiteErreur}" Width="140">
                            <NumericUpDown Value="{Binding NoteConduite}" Minimum="0" Maximum="20" Increment="0.5" FormatString="0.##"
                                           ShowButtonSpinner="False"
                                           IsEnabled="{Binding $parent[UserControl].((vm:ConseilClasseViewModel)DataContext).PeutDecider}"
                                           AutomationProperties.Name="Note de conduite sur 20" />
                          </controls:Field>
                          <TextBlock Classes="xs" Text="{Binding ResumeVieScolaire}" VerticalAlignment="Center" TextWrapping="Wrap" />
                        </StackPanel>
                        <controls:Field Label="Motif de la baisse de conduite" Error="{Binding MotifConduiteErreur}" IsRequired="True"
                                        IsVisible="{Binding EstBaisseConduite}">
                          <TextBox Text="{Binding MotifConduite}" MaxLength="200" TextWrapping="Wrap"
                                   IsEnabled="{Binding $parent[UserControl].((vm:ConseilClasseViewModel)DataContext).PeutDecider}"
                                   AutomationProperties.Name="Motif de la baisse de conduite" />
                        </controls:Field>
```

- [ ] **Step 4 : vérifier le succès** — même commande : verts (anciens compris).
- [ ] **Step 5 : commit** — VM, ligne, vue, tests ; `git commit -m "feat(conduite): note de conduite, motif et vie scolaire dans le conseil de classe"`.

### Task 8 : Vérification finale et journaux

- [ ] **Step 1 :** une seule exécution complète de chaque projet de tests : `tests/GenieSoft.Domain.Tests`, `tests/GenieSoft.Application.Tests`, `tests/GenieSoft.Api.Tests`, `src/GenieSoft.Client/GenieSoft.Client.Tests`, `src/GenieSoft.Client/GenieSoft.Client.Data.Tests` (long : en arrière-plan). Échecs connus préexistants dans Data.Tests : `Un_bareme_notation_personnalise…`, `Un_motif_absence_personnalise…`.
- [ ] **Step 2 : relecture en attaquant** — un poste trafiqué pousse une note au-dessus du défaut, une note sans motif, un défaut de 25, une note alors que l'école n'a pas de défaut : tous refusés (tests de la tâche 4). Un compte sans `bulletin.generer` ne pousse aucune décision (règle existante de `DroitsPoussee`).
- [ ] **Step 3 : balayage** — chercher les autres constructions d'`EntreeCalculBulletin` (`grep -rn "new EntreeCalculBulletin" src tests`) : chacune passe les nouvelles entrées ou reste volontairement sans conduite par défaut (à justifier).
- [ ] **Step 4 : journaux** — `COLLABORATEUR-DEMARRAGE.md` : section 3, exception marquée « ✅ fait (voir journal) » ; section 7, entrée datée (quoi, écrans de Saino Kader touchés, **38 migrations locales attendues**). `PLAN/PROGRESSION.md` : section « Note de conduite par défaut ». Commit `docs(journal): note de conduite par defaut`.
