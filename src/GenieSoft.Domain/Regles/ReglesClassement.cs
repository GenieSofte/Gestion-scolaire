namespace GenieSoft.Domain.Regles;

/// <summary>Rang d'un élève : sa place, et s'il la partage avec au moins un autre élève.</summary>
public readonly record struct Rang(int Valeur, bool ExAequo);

/// <summary>Règles de classement et d'arrondi des bulletins (RAPPORT.md §114.6.2, lot 1 : F2, F4).
/// Fonctions pures, une seule source pour le serveur et le poste.
/// Avant, les égalités étaient départagées par l'identifiant de l'élève (un Guid aléatoire) : deux élèves
/// à 12,40 étaient classés 5e et 6e au hasard ; et les moyennes de matière étaient arrondies AVANT d'entrer
/// dans la moyenne générale, ce qui accumulait les erreurs d'arrondi.</summary>
public static class ReglesClassement
{
    /// <summary>Nombre de décimales affichées et enregistrées pour une moyenne.</summary>
    public const int Decimales = 2;

    /// <summary>Arrondi d'affichage et d'enregistrement : deux décimales, au plus proche (0,5 vers le haut).
    /// À n'appliquer qu'au résultat final, jamais à une valeur réutilisée dans un autre calcul.</summary>
    public static decimal Arrondir(decimal valeur) =>
        Math.Round(valeur, Decimales, MidpointRounding.AwayFromZero);

    /// <summary>Classement « olympique » : à égalité (après arrondi d'affichage, pour que deux moyennes
    /// affichées identiques aient le même rang), même rang et mention ex aequo, et le rang suivant est sauté
    /// (1, 2, 2, 4).</summary>
    public static IReadOnlyDictionary<TCle, Rang> Classer<TCle>(IEnumerable<(TCle Cle, decimal Valeur)> valeurs)
        where TCle : notnull
    {
        var tries = valeurs
            .Select(v => (v.Cle, Valeur: Arrondir(v.Valeur)))
            .OrderByDescending(v => v.Valeur)
            .ToList();

        var effectifParValeur = tries.GroupBy(v => v.Valeur).ToDictionary(g => g.Key, g => g.Count());
        var resultat = new Dictionary<TCle, Rang>();
        for (var i = 0; i < tries.Count; i++)
        {
            var valeurRang = i > 0 && tries[i].Valeur == tries[i - 1].Valeur
                ? resultat[tries[i - 1].Cle].Valeur
                : i + 1;
            resultat[tries[i].Cle] = new Rang(valeurRang, effectifParValeur[tries[i].Valeur] > 1);
        }

        return resultat;
    }

    /// <summary>Rang écrit en toutes lettres : « 1er » ou « 1re » selon le sexe (« F » = féminin), puis « 2e », « 3e »…</summary>
    public static string FormaterRang(int rang, string? sexe = null) =>
        rang == 1
            ? (string.Equals(sexe?.Trim(), "F", StringComparison.OrdinalIgnoreCase) ? "1re" : "1er")
            : $"{rang}e";
}
