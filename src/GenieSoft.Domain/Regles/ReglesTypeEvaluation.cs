using System.Text.RegularExpressions;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Domain.Regles;

public sealed record TypeEvaluationExistant(Guid Id, string Code, string Libelle, bool Systeme);

/// <summary>Règles de création et de renommage d'un type d'évaluation (RAPPORT.md §96, Phase 1). Le code est en MAJUSCULES, sans
/// espace, et unique y compris face aux types fournis par GénieSchool ; le libellé est unique sans casse ni accents. Le code d'un
/// type ne change jamais une fois créé (seul le libellé peut être renommé) : le faire dériver changerait le sens des évaluations
/// déjà saisies.</summary>
public static class ReglesTypeEvaluation
{
    public const string ChampCode = "Code";
    public const string ChampLibelle = "Libelle";

    public const int LongueurCodeMax = 50;
    public const int LongueurLibelleMax = 100;

    private static readonly Regex FormatCode = new(@"^[A-Z0-9][A-Z0-9_-]*$", RegexOptions.Compiled);

    public static string NormaliserCode(string? code) => TexteNormalise.Nettoyer(code).ToUpperInvariant();

    /// <summary>Code proposé d'après le libellé (« Travaux pratiques » → « TRAVAUX_PRATIQUES »).</summary>
    public static string SuggererCode(string? libelle) => TexteNormalise.CodeDepuisLibelle(libelle);

    /// <param name="verifierCode">Faux lors d'un renommage : le code existant est conservé, il n'est ni saisi ni contrôlé.</param>
    public static ResultatValidation Valider(
        string? code, string? libelle, IEnumerable<TypeEvaluationExistant> existants, Guid? ignorerId = null, bool verifierCode = true)
    {
        var resultat = new ResultatValidation();
        var autres = existants.Where(t => t.Id != ignorerId).ToList();

        if (verifierCode)
        {
            var codePropre = NormaliserCode(code);
            if (codePropre.Length == 0)
            {
                resultat.AjouterErreur(ChampCode, "Le code est obligatoire (ex. « TP »).");
            }
            else if (codePropre.Length > LongueurCodeMax)
            {
                resultat.AjouterErreur(ChampCode, $"Le code ne peut pas dépasser {LongueurCodeMax} caractères.");
            }
            else if (!FormatCode.IsMatch(codePropre))
            {
                resultat.AjouterErreur(ChampCode, "Le code ne peut contenir que des lettres, des chiffres, « - » et « _ » (sans espace ni accent).");
            }
            else
            {
                var cle = TexteNormalise.Cle(codePropre);
                var identique = autres.FirstOrDefault(t => TexteNormalise.Cle(t.Code) == cle);
                if (identique is not null)
                {
                    resultat.AjouterErreur(ChampCode, identique.Systeme
                        ? "Ce code est réservé à un type fourni par GénieSchool. Choisissez-en un autre."
                        : "Un type d'évaluation avec ce code existe déjà.");
                }
            }
        }

        var propre = TexteNormalise.Nettoyer(libelle);
        if (propre.Length == 0)
        {
            resultat.AjouterErreur(ChampLibelle, "Le libellé est obligatoire (ex. « Travaux pratiques »).");
        }
        else if (propre.Length > LongueurLibelleMax)
        {
            resultat.AjouterErreur(ChampLibelle, $"Le libellé ne peut pas dépasser {LongueurLibelleMax} caractères.");
        }
        else if (TexteNormalise.ContientCaracteresInterdits(propre))
        {
            resultat.AjouterErreur(ChampLibelle, "Le libellé contient des caractères non autorisés. Utilisez des lettres, des chiffres et des tirets.");
        }
        else if (autres.Any(t => TexteNormalise.Cle(t.Libelle) == TexteNormalise.Cle(propre)))
        {
            resultat.AjouterErreur(ChampLibelle, "Un type équivalent existe déjà.");
        }

        return resultat;
    }

    /// <summary>Catégorie déduite du code (RAPPORT.md §114.7) : « COMP… » → Composition, « EXA… » → Examen, « DEV… » ou
    /// « CC » → Devoir, « INT… » → Interrogation, « TP » ou « PRAT… » → Pratique, sinon « Autre » (à vérifier).</summary>
    public static CategorieEvaluation SuggererCategorie(string? code)
    {
        var propre = NormaliserCode(code);
        if (propre.StartsWith("COMP", StringComparison.Ordinal))
        {
            return CategorieEvaluation.Composition;
        }

        if (propre.StartsWith("EXA", StringComparison.Ordinal))
        {
            return CategorieEvaluation.Examen;
        }

        if (propre.StartsWith("DEV", StringComparison.Ordinal) || propre == "CC")
        {
            return CategorieEvaluation.Devoir;
        }

        if (propre.StartsWith("INT", StringComparison.Ordinal))
        {
            return CategorieEvaluation.Interrogation;
        }

        return propre == "TP" || propre.StartsWith("PRAT", StringComparison.Ordinal) ? CategorieEvaluation.Pratique : CategorieEvaluation.Autre;
    }
}
