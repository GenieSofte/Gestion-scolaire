using System.Globalization;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Bulletins;

/// <summary>Un élève de la classe. <paramref name="Classable"/> : inscrit et fiche active — seul un élève classable est
/// rangé et compté dans l'effectif ; un élève parti garde ses moyennes, sans rang (RAPPORT.md §114, F6).</summary>
public sealed record EleveCalcul(Guid Id, bool Classable, string? Sexe = null);

/// <summary>Une matière du niveau. <paramref name="Coefficient"/> null = non défini pour ce niveau (bloquant si la
/// matière a des évaluations).
/// <paramref name="Ordre"/> et <paramref name="Groupe"/> : place et groupe de la matière sur le bulletin (Paramètres ›
/// Matières) ; le moteur ne s'en sert pas pour calculer, il les rend à la ligne pour que le document les respecte.</summary>
public sealed record MatiereCalcul(Guid Id, string Nom, NatureMatiere Nature, decimal? Coefficient, int Ordre = 0, string? Groupe = null);

/// <summary>Une évaluation retenue pour le calcul. Barème et coefficient null = 20 et 1.</summary>
public sealed record EvaluationCalcul(
    Guid Id, Guid MatiereId, string Libelle, CategorieEvaluation Categorie, decimal? Bareme, decimal? Coefficient);

/// <summary>Une note : valeur, absence (compte 0) ou rien (non noté, exclu) — mêmes règles que <see cref="ReglesNote"/>.</summary>
public sealed record NoteCalcul(Guid EleveId, Guid EvaluationId, decimal? Valeur, bool Absent);

/// <summary><paramref name="NoteConduiteParDefaut"/> (spec 2026-11-06) : renseignée, chaque élève reçoit une conduite automatique, hors des
/// matières, qui vaut la note du conseil (<paramref name="NotesConduiteConseil"/>, plafonnée au défaut) ou le défaut, et compte dans le total
/// avec <paramref name="CoefficientConduite"/> (vide = 1) ; les matières de nature Conduite et leurs évaluations ne comptent plus.</summary>
public sealed record EntreeCalculBulletin(
    ReglesCalculBulletin Regles,
    IReadOnlyList<EleveCalcul> Eleves,
    IReadOnlyList<MatiereCalcul> Matieres,
    IReadOnlyList<EvaluationCalcul> Evaluations,
    IReadOnlyList<NoteCalcul> Notes,
    decimal? NoteConduiteParDefaut = null,
    IReadOnlyDictionary<Guid, decimal>? NotesConduiteConseil = null,
    decimal? CoefficientConduite = null);

/// <summary>Moyenne d'une composante pour un élève, sur 20 (null = aucune note dans cette composante).</summary>
public sealed record ComposanteCalculee(string Code, string Libelle, decimal? Moyenne);

/// <summary>Une ligne du bulletin. Les nombres sont EXACTS : l'arrondi ne se fait qu'à l'affichage.
/// <paramref name="NonClasse"/> : aucune note (« NC », distinct de 0). <paramref name="CompteDansTotal"/> : le coefficient
/// entre dans le total (faux pour une matière NC quand le modèle retire son coefficient).</summary>
public sealed record LigneMatiereCalculee(
    Guid MatiereId,
    string Nom,
    NatureMatiere Nature,
    IReadOnlyList<ComposanteCalculee> Composantes,
    decimal? Moyenne,
    bool NonClasse,
    decimal Coefficient,
    bool CompteDansTotal,
    decimal Points,
    Rang? Rang,
    string Detail,
    int Ordre = 0,
    string? Groupe = null,
    IReadOnlyList<ComposanteDetaillee>? Decomposition = null);

/// <summary>Une note dans le détail d'une moyenne : sur 20, avec le poids qu'elle a eu (Travail 21b : « Comment cette moyenne est calculée »).</summary>
public sealed record NoteDetaillee(Guid EvaluationId, string Libelle, decimal? Valeur, decimal Bareme, bool Absent, decimal SurVingt, decimal Poids);

/// <summary>Une composante telle que le moteur l'a calculée : ses notes, sa moyenne, son poids, et si elle entre dans la moyenne de la matière.
/// Produit par le moteur lui-même : l'écran l'affiche sans rien recalculer.</summary>
public sealed record ComposanteDetaillee(string Libelle, decimal Poids, decimal? Moyenne, bool Retenue, IReadOnlyList<NoteDetaillee> Notes);

/// <summary><paramref name="Conduite"/> : la conduite automatique (note de conduite par défaut de l'école), hors de
/// <paramref name="Lignes"/> mais comptée dans le total ; null quand l'école note la conduite par des évaluations.</summary>
public sealed record ResultatEleveCalcul(
    Guid EleveId,
    IReadOnlyList<LigneMatiereCalculee> Lignes,
    decimal TotalPoints,
    decimal TotalCoefficients,
    decimal? MoyenneGenerale,
    Rang? Rang,
    string? DistinctionProposee,
    string Detail,
    LigneMatiereCalculee? Conduite = null);

/// <summary>Moyenne de la classe, plus forte et plus faible, pour une matière (élèves classables notés).</summary>
public sealed record StatistiquesMatiere(Guid MatiereId, decimal? Moyenne, decimal? PlusForte, decimal? PlusFaible);

/// <summary>Résultat du calcul d'une classe pour une période. S'il y a une anomalie bloquante
/// (<see cref="MatieresSansCoefficient"/>), aucun élève n'est calculé : jamais de coefficient 1 en silence.</summary>
public sealed record ResultatCalculBulletin(
    IReadOnlyList<ResultatEleveCalcul> Eleves,
    IReadOnlyList<StatistiquesMatiere> Matieres,
    decimal? MoyenneClasse,
    decimal? PlusForte,
    decimal? PlusFaible,
    int Effectif,
    IReadOnlyList<string> MatieresSansCoefficient,
    IReadOnlyList<string> EvaluationsHorsComposante)
{
    public bool EstCalculable => MatieresSansCoefficient.Count == 0;

    public ResultatEleveCalcul? Eleve(Guid eleveId) => Eleves.FirstOrDefault(e => e.EleveId == eleveId);
}

/// <summary>Moteur de calcul unique des bulletins (RAPPORT.md §114.6.2) : fonctions pures du Domaine, la même règle sur le
/// poste (hors ligne : aperçu, conseil de classe, impression) et sur le serveur (validation officielle). Il remplace les
/// calculs recopiés dans <c>GenererSynthesesPeriodeHandler</c>, <c>BulletinCalculateur</c> et <c>CalculsNotes</c>.
/// <list type="bullet">
/// <item>Moyenne de matière = moyenne pondérée des composantes du modèle ; chaque composante = moyenne des évaluations de
/// ses catégories, notes ramenées sur 20 ; « Absent » compte 0, « Non noté » est exclu.</item>
/// <item>Conduite : toutes ses notes forment une seule moyenne, sans composantes.</item>
/// <item>Points = moyenne × coefficient ; moyenne générale = total des points ÷ total des coefficients.</item>
/// <item>Calcul exact, arrondi seulement à l'affichage ; rangs « olympiques » via <see cref="ReglesClassement"/>.</item>
/// </list></summary>
public static class MoteurBulletin
{
    public static ResultatCalculBulletin Calculer(EntreeCalculBulletin entree)
    {
        var regles = entree.Regles;
        var evaluationsParId = entree.Evaluations.ToDictionary(e => e.Id);
        var evaluationsParMatiere = entree.Evaluations.ToLookup(e => e.MatiereId);

        // Conduite automatique : une matière Conduite ferait double emploi, elle est écartée avec ses évaluations.
        var matieresRetenues = entree.NoteConduiteParDefaut.HasValue
            ? entree.Matieres.Where(m => m.Nature != NatureMatiere.Conduite).ToList()
            : entree.Matieres;

        var matieresSansCoefficient = matieresRetenues
            .Where(m => !m.Coefficient.HasValue && evaluationsParMatiere[m.Id].Any())
            .Select(m => m.Nom)
            .OrderBy(n => n, StringComparer.CurrentCulture)
            .ToList();

        var categoriesRetenues = regles.Composantes.SelectMany(c => c.Categories).ToHashSet();
        var evaluationsHorsComposante = entree.Evaluations
            .Where(e => entree.Matieres.Any(m => m.Id == e.MatiereId && m.Nature != NatureMatiere.Conduite))
            .Where(e => !categoriesRetenues.Contains(e.Categorie))
            .Select(e => e.Libelle)
            .Distinct()
            .ToList();

        if (matieresSansCoefficient.Count > 0)
        {
            return new ResultatCalculBulletin([], [], null, null, null, 0, matieresSansCoefficient, evaluationsHorsComposante);
        }

        // Une matière figure au bulletin dès qu'elle a un coefficient pour ce niveau.
        var matieres = matieresRetenues.Where(m => m.Coefficient.HasValue).ToList();
        var notesParEleve = entree.Notes
            .Where(n => evaluationsParId.ContainsKey(n.EvaluationId))
            .ToLookup(n => n.EleveId);

        var lignesParEleve = entree.Eleves.ToDictionary(
            e => e.Id,
            e => matieres.Select(m => CalculerLigne(regles, m, evaluationsParMatiere[m.Id].ToList(), notesParEleve[e.Id].ToList())).ToList());
        var conduites = entree.Eleves.ToDictionary(e => e.Id, e => LigneConduite(entree, e.Id));

        var classables = entree.Eleves.Where(e => e.Classable).Select(e => e.Id).ToHashSet();

        // Rangs et statistiques par matière, parmi les élèves classables notés dans la matière.
        var statistiques = new List<StatistiquesMatiere>();
        foreach (var matiere in matieres)
        {
            var moyennes = lignesParEleve
                .Where(kv => classables.Contains(kv.Key))
                .Select(kv => (EleveId: kv.Key, Ligne: kv.Value.First(l => l.MatiereId == matiere.Id)))
                .Where(x => x.Ligne.Moyenne.HasValue)
                .Select(x => (x.EleveId, Moyenne: x.Ligne.Moyenne!.Value))
                .ToList();

            statistiques.Add(moyennes.Count == 0
                ? new StatistiquesMatiere(matiere.Id, null, null, null)
                : new StatistiquesMatiere(matiere.Id, moyennes.Average(x => x.Moyenne), moyennes.Max(x => x.Moyenne), moyennes.Min(x => x.Moyenne)));

            if (!regles.RangParMatiere || matiere.Nature == NatureMatiere.Conduite)
            {
                continue;
            }

            var rangs = ReglesClassement.Classer(moyennes.Select(x => (x.EleveId, x.Moyenne)));
            foreach (var (eleveId, rang) in rangs)
            {
                var lignes = lignesParEleve[eleveId];
                var index = lignes.FindIndex(l => l.MatiereId == matiere.Id);
                lignes[index] = lignes[index] with { Rang = rang };
            }
        }

        var totaux = entree.Eleves.ToDictionary(e => e.Id, e => Totaliser(lignesParEleve[e.Id], conduites[e.Id]));

        var moyennesClassables = totaux
            .Where(kv => classables.Contains(kv.Key) && kv.Value.Moyenne.HasValue)
            .Select(kv => (EleveId: kv.Key, Moyenne: kv.Value.Moyenne!.Value))
            .ToList();
        var rangsGeneraux = regles.RangGeneral
            ? ReglesClassement.Classer(moyennesClassables.Select(x => (x.EleveId, x.Moyenne)))
            : new Dictionary<Guid, Rang>();

        var eleves = entree.Eleves.Select(e =>
        {
            var lignes = lignesParEleve[e.Id];
            var (points, coefficients, moyenne) = totaux[e.Id];
            var conduite = (conduites[e.Id] ?? lignes.FirstOrDefault(l => l.Nature == NatureMatiere.Conduite))?.Moyenne;
            return new ResultatEleveCalcul(
                e.Id,
                lignes,
                points,
                coefficients,
                moyenne,
                rangsGeneraux.TryGetValue(e.Id, out var rang) ? rang : null,
                ProposerDistinction(regles, moyenne, conduite),
                moyenne.HasValue
                    ? $"{Format(moyenne.Value)} = {Format(points)} points ÷ {ReglesNote.FormaterNombre(coefficients)} coefficients"
                    : "Aucune note : moyenne non calculée",
                conduites[e.Id]);
        }).ToList();

        return new ResultatCalculBulletin(
            eleves,
            statistiques,
            moyennesClassables.Count > 0 ? moyennesClassables.Average(x => x.Moyenne) : null,
            moyennesClassables.Count > 0 ? moyennesClassables.Max(x => x.Moyenne) : null,
            moyennesClassables.Count > 0 ? moyennesClassables.Min(x => x.Moyenne) : null,
            moyennesClassables.Count,
            [],
            evaluationsHorsComposante);
    }

    /// <summary>Les évaluations d'une période qui comptent au bulletin d'une classe (RAPPORT.md §224). Celles de la classe, et
    /// celles d'une autre classe où un élève de la classe a une note, dans une matière de la classe : un élève changé de classe
    /// en cours d'année garde ainsi ses notes, sans qu'elles bougent. Une évaluation sans note d'un élève ne compte pas pour lui :
    /// les autres élèves ne changent pas.</summary>
    public static bool EvaluationRetenue(
        Guid classeEvaluation, Guid matiere, IEnumerable<Guid> elevesNotes, Guid classeId, IReadOnlySet<Guid> matieresClasse, IReadOnlySet<Guid> elevesClasse) =>
        classeEvaluation == classeId || (matieresClasse.Contains(matiere) && elevesNotes.Any(elevesClasse.Contains));

    /// <summary>Moyenne annuelle à partir des moyennes générales des périodes, dans l'ordre de l'année (exactes de
    /// préférence). Null si le modèle n'en prévoit pas, si une période manque, ou en mode « toutes les notes » (l'appelant
    /// relance alors <see cref="Calculer"/> sur les évaluations de l'année).</summary>
    public static decimal? CalculerMoyenneAnnuelle(ReglesCalculBulletin regles, IReadOnlyList<decimal?> moyennesPeriodes)
    {
        if (moyennesPeriodes.Count == 0 || moyennesPeriodes.Any(m => !m.HasValue))
        {
            return null;
        }

        switch (regles.MoyenneAnnuelle)
        {
            case ModeMoyenneAnnuelle.MoyennePeriodes:
                return moyennesPeriodes.Average(m => m!.Value);
            case ModeMoyenneAnnuelle.Ponderee:
                var somme = 0m;
                var poidsTotal = 0m;
                for (var i = 0; i < moyennesPeriodes.Count; i++)
                {
                    var poids = i < regles.PoidsPeriodes.Count ? regles.PoidsPeriodes[i] : 1m;
                    somme += moyennesPeriodes[i]!.Value * poids;
                    poidsTotal += poids;
                }

                return poidsTotal > 0 ? somme / poidsTotal : null;
            default:
                return null;
        }
    }

    /// <summary>Décision proposée au conseil de classe : favorable à partir du seuil (celui du modèle, sinon celui des
    /// Paramètres académiques), défavorable en dessous. La valeur comparée est la valeur affichée (arrondie).</summary>
    public static string? ProposerDecision(ReglesCalculBulletin regles, decimal? moyenne, decimal seuilParametres)
    {
        if (!moyenne.HasValue)
        {
            return null;
        }

        var seuil = regles.SeuilDecision ?? seuilParametres;
        return ReglesClassement.Arrondir(moyenne.Value) >= seuil ? regles.LibelleDecisionFavorable : regles.LibelleDecisionDefavorable;
    }

    /// <summary>La plus haute distinction atteinte (moyenne affichée ≥ seuil, et conduite minimale si exigée), ou null.</summary>
    public static string? ProposerDistinction(ReglesCalculBulletin regles, decimal? moyenne, decimal? conduite)
    {
        if (!moyenne.HasValue)
        {
            return null;
        }

        var affichee = ReglesClassement.Arrondir(moyenne.Value);
        return regles.Distinctions
            .Where(d => affichee >= d.Seuil)
            .Where(d => !d.ConduiteMinimale.HasValue || (conduite.HasValue && ReglesClassement.Arrondir(conduite.Value) >= d.ConduiteMinimale.Value))
            .OrderByDescending(d => d.Seuil)
            .FirstOrDefault()?.Libelle;
    }

    /// <summary>Appréciation suggérée d'après l'échelle du modèle (le libellé du plus haut seuil atteint), ou null.</summary>
    public static string? SuggererAppreciation(PresentationBulletin presentation, decimal? moyenne) =>
        moyenne.HasValue
            ? presentation.EchelleAppreciation
                .Where(s => ReglesClassement.Arrondir(moyenne.Value) >= s.Seuil)
                .OrderByDescending(s => s.Seuil)
                .FirstOrDefault()?.Libelle
            : null;

    /// <summary>Nombre affiché sur un bulletin : deux décimales, virgule (« 10,99 »).</summary>
    public static string Format(decimal valeur) =>
        ReglesClassement.Arrondir(valeur).ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',');

    private static LigneMatiereCalculee CalculerLigne(
        ReglesCalculBulletin regles, MatiereCalcul matiere, IReadOnlyList<EvaluationCalcul> evaluations, IReadOnlyList<NoteCalcul> notesEleve)
    {
        var coefficient = matiere.Coefficient!.Value;
        var notesParEvaluation = notesEleve.ToLookup(n => n.EvaluationId);
        IReadOnlyList<ComposanteCalculee> composantes;
        decimal? moyenne;
        string detail;
        IReadOnlyList<ComposanteDetaillee> decomposition;

        if (matiere.Nature == NatureMatiere.Conduite)
        {
            composantes = [];
            var (m, d, n) = MoyenneEvaluations(regles.MoyenneComposante, evaluations, notesParEvaluation);
            moyenne = m;
            detail = d;
            decomposition = [new ComposanteDetaillee("Toutes les notes", 1m, m, m.HasValue, n)];
        }
        else
        {
            var calculees = regles.Composantes.Select(c =>
            {
                var (m, d, n) = MoyenneEvaluations(
                    regles.MoyenneComposante, evaluations.Where(e => c.Categories.Contains(e.Categorie)).ToList(), notesParEvaluation);
                return (Composante: new ComposanteCalculee(c.Code, c.Libelle, m), c.Poids, Detail: $"{c.Libelle} : {d}", Notes: n);
            }).ToList();
            composantes = calculees.Select(c => c.Composante).ToList();

            var retenues = regles.ComposanteAbsente == RegleComposanteAbsente.Ignoree
                ? calculees.Where(c => c.Composante.Moyenne.HasValue).ToList()
                : calculees;
            var poidsTotal = retenues.Sum(c => c.Poids);
            decomposition = calculees.Select(c => new ComposanteDetaillee(
                c.Composante.Libelle, c.Poids, c.Composante.Moyenne, retenues.Contains(c), c.Notes)).ToList();
            moyenne = calculees.Any(c => c.Composante.Moyenne.HasValue) && poidsTotal > 0
                ? retenues.Sum(c => (c.Composante.Moyenne ?? 0m) * c.Poids) / poidsTotal
                : null;

            detail = string.Join(" ; ", calculees.Select(c => c.Detail));
            if (moyenne.HasValue && retenues.Count > 1)
            {
                detail += $" ; moyenne = ({string.Join(" + ", retenues.Select(c => $"{Format(c.Composante.Moyenne ?? 0m)} × {ReglesNote.FormaterNombre(c.Poids)}"))}) ÷ {ReglesNote.FormaterNombre(poidsTotal)} = {Format(moyenne.Value)}";
            }
        }

        var nonClasse = !moyenne.HasValue;
        var compte = !nonClasse
            || (matiere.Nature != NatureMatiere.Facultative && regles.MatiereSansNote == RegleMatiereSansNote.CompteZero);
        var points = moyenne.HasValue ? moyenne.Value * coefficient : 0m;
        if (nonClasse)
        {
            detail = compte
                ? $"Aucune note : NC, compte 0 point (coefficient {ReglesNote.FormaterNombre(coefficient)} maintenu)"
                : "Aucune note : NC, coefficient retiré du total";
        }

        return new LigneMatiereCalculee(
            matiere.Id, matiere.Nom, matiere.Nature, composantes, moyenne, nonClasse, coefficient, compte, points, null, detail,
            matiere.Ordre, matiere.Groupe, decomposition);
    }

    /// <summary>Conduite automatique de l'élève quand l'école a une note par défaut : celle du conseil (jamais au-dessus du défaut), sinon
    /// le défaut, avec le coefficient de l'école (1 s'il est vide). Null sans note par défaut.</summary>
    private static LigneMatiereCalculee? LigneConduite(EntreeCalculBulletin entree, Guid eleveId)
    {
        if (entree.NoteConduiteParDefaut is not { } defaut)
        {
            return null;
        }

        var (note, origine) = entree.NotesConduiteConseil is { } conseil && conseil.TryGetValue(eleveId, out var fixee)
            ? (Math.Min(fixee, defaut), "fixée au conseil de classe")
            : (defaut, "note par défaut");
        var coefficient = entree.CoefficientConduite ?? 1m;
        return new LigneMatiereCalculee(
            Guid.Empty, "Conduite", NatureMatiere.Conduite, [], note, false, coefficient, true, note * coefficient, null, $"{Format(note)} ({origine})");
    }

    /// <summary>Moyenne sur 20 d'un ensemble d'évaluations pour un élève, avec son détail (« 9,00 (Devoir 1 : 9/20) »).</summary>
    private static (decimal? Moyenne, string Detail, IReadOnlyList<NoteDetaillee> Notes) MoyenneEvaluations(
        ModeMoyenneComposante mode, IReadOnlyList<EvaluationCalcul> evaluations, ILookup<Guid, NoteCalcul> notesParEvaluation)
    {
        var somme = 0m;
        var poids = 0m;
        var morceaux = new List<string>();
        var detaillees = new List<NoteDetaillee>();

        foreach (var evaluation in evaluations)
        {
            var note = notesParEvaluation[evaluation.Id].FirstOrDefault();
            if (note is null)
            {
                continue;
            }

            var bareme = evaluation.Bareme ?? ReglesNote.BaremeParDefaut;
            decimal surVingt;
            if (note.Absent)
            {
                surVingt = 0m;
                morceaux.Add($"{evaluation.Libelle} : absent (0)");
            }
            else if (note.Valeur is { } valeur)
            {
                surVingt = valeur / bareme * 20m;
                morceaux.Add($"{evaluation.Libelle} : {ReglesNote.FormaterNombre(valeur)}/{ReglesNote.FormaterNombre(bareme)}");
            }
            else
            {
                continue;
            }

            var coefficient = mode == ModeMoyenneComposante.Ponderee ? evaluation.Coefficient ?? 1m : 1m;
            somme += surVingt * coefficient;
            poids += coefficient;
            detaillees.Add(new NoteDetaillee(evaluation.Id, evaluation.Libelle, note.Absent ? null : note.Valeur, bareme, note.Absent, surVingt, coefficient));
        }

        return poids > 0
            ? (somme / poids, $"{Format(somme / poids)} ({string.Join(", ", morceaux)})", detaillees)
            : (null, "aucune note", detaillees);
    }

    /// <summary>Total des points et des coefficients, conduite automatique comprise. Sans aucune note dans les matières, pas de moyenne :
    /// la conduite seule n'en fait pas une.</summary>
    private static (decimal Points, decimal Coefficients, decimal? Moyenne) Totaliser(IReadOnlyList<LigneMatiereCalculee> lignes, LigneMatiereCalculee? conduite)
    {
        var comptees = lignes.Where(l => l.CompteDansTotal).ToList();
        if (conduite is not null)
        {
            comptees.Add(conduite);
        }

        var points = comptees.Sum(l => l.Points);
        var coefficients = comptees.Sum(l => l.Coefficient);
        var aUneNote = lignes.Any(l => !l.NonClasse);
        return (points, coefficients, aUneNote && coefficients > 0 ? points / coefficients : null);
    }
}
