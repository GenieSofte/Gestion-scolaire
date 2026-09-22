namespace GenieSoft.Application.Bulletins;

public static class BulletinCalculateur
{
    public sealed record LigneCalculee(Guid MatiereId, decimal MoyenneEleve, decimal MoyenneClasse, int RangMatiere);

    public static IReadOnlyDictionary<Guid, IReadOnlyList<LigneCalculee>> CalculerLignesParMatiere(
        IReadOnlyDictionary<Guid, IReadOnlyDictionary<Guid, decimal>> moyennesParEleveEtMatiere)
    {
        var matieres = moyennesParEleveEtMatiere.Values.SelectMany(m => m.Keys).Distinct().ToList();
        var resultat = moyennesParEleveEtMatiere.Keys.ToDictionary(eleveId => eleveId, _ => new List<LigneCalculee>());

        foreach (var matiereId in matieres)
        {
            var moyennesElevesPourMatiere = moyennesParEleveEtMatiere
                .Where(kv => kv.Value.ContainsKey(matiereId))
                .Select(kv => (EleveId: kv.Key, Moyenne: kv.Value[matiereId]))
                .ToList();

            if (moyennesElevesPourMatiere.Count == 0)
                continue;

            var moyenneClasse = Math.Round(moyennesElevesPourMatiere.Average(x => x.Moyenne), 2, MidpointRounding.AwayFromZero);

            var rangParEleve = moyennesElevesPourMatiere
                .OrderByDescending(x => x.Moyenne)
                .ThenBy(x => x.EleveId)
                .Select((x, index) => (x.EleveId, Rang: index + 1))
                .ToDictionary(x => x.EleveId, x => x.Rang);

            foreach (var (eleveId, moyenne) in moyennesElevesPourMatiere)
                resultat[eleveId].Add(new LigneCalculee(matiereId, moyenne, moyenneClasse, rangParEleve[eleveId]));
        }

        return resultat.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<LigneCalculee>)kv.Value);
    }

    public static decimal? CalculerMoyenneClasseGenerale(IReadOnlyCollection<decimal?> moyennesGenerales)
    {
        var valeurs = moyennesGenerales.Where(m => m.HasValue).Select(m => m!.Value).ToList();
        return valeurs.Count > 0 ? Math.Round(valeurs.Average(), 2, MidpointRounding.AwayFromZero) : null;
    }

    /// <summary>Appréciation dérivée d'une moyenne sur 20 — aucune règle officielle
    /// n'existe dans le projet (ni côté Domain, ni dans la maquette d'origine,
    /// qui affiche l'appréciation en texte libre par matière) : seuils standard
    /// francophones posés comme défaut d'équipe, ajustables plus tard.</summary>
    public static string CalculerAppreciation(decimal moyenne) => moyenne switch
    {
        >= 16m => "Félicitations",
        >= 14m => "Encouragements",
        >= 12m => "Satisfaisant",
        >= 10m => "Passable",
        _ => "Insuffisant",
    };
}
