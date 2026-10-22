using System.Text.RegularExpressions;

namespace GenieSoft.Domain.Regles;

public sealed record FiliereExistante(Guid Id, string Nom, Guid TypeFiliereId);

public sealed record TypeFiliereExistant(string Code, string Nom, bool Systeme);

/// <summary>Règles des filières professionnelles et de leurs types (RAPPORT.md §96, Phase 1) : noms propres et uniques (une filière
/// est unique DANS son type), code de type en majuscules sans espace et unique y compris face aux types fournis par GénieSchool.</summary>
public static class ReglesFiliere
{
    public const string ChampNom = "Nom";
    public const string ChampCode = "Code";
    public const string ChampType = "TypeFiliere";

    public const int LongueurNomFiliereMax = 150;
    public const int LongueurCodeTypeMax = 50;
    public const int LongueurNomTypeMax = 100;

    private static readonly Regex FormatCode = new(@"^[A-Z0-9][A-Z0-9_-]*$", RegexOptions.Compiled);

    public static ResultatValidation ValiderFiliere(string? nom, Guid? typeFiliereId, IEnumerable<FiliereExistante> existantes, Guid? ignorerId = null)
    {
        var resultat = new ResultatValidation();

        if (typeFiliereId is null || typeFiliereId == Guid.Empty)
        {
            resultat.AjouterErreur(ChampType, "Choisissez d'abord un type de filière (ou créez-en un).");
        }

        var propre = TexteNormalise.Nettoyer(nom);
        if (propre.Length == 0)
        {
            resultat.AjouterErreur(ChampNom, "Le nom est obligatoire (ex. « Électricité »).");
        }
        else if (propre.Length > LongueurNomFiliereMax)
        {
            resultat.AjouterErreur(ChampNom, $"Le nom ne peut pas dépasser {LongueurNomFiliereMax} caractères.");
        }
        else if (TexteNormalise.ContientCaracteresInterdits(propre))
        {
            resultat.AjouterErreur(ChampNom, "Le nom contient des caractères non autorisés. Utilisez des lettres, des chiffres et des tirets.");
        }
        else if (typeFiliereId is { } type
                 && existantes.Any(f => f.Id != ignorerId && f.TypeFiliereId == type && TexteNormalise.Cle(f.Nom) == TexteNormalise.Cle(propre)))
        {
            resultat.AjouterErreur(ChampNom, $"Une filière nommée {propre} existe déjà dans ce type.");
        }

        return resultat;
    }

    public static ResultatValidation ValiderTypeFiliere(string? code, string? nom, IEnumerable<TypeFiliereExistant> existants)
    {
        var resultat = new ResultatValidation();
        var liste = existants.ToList();

        var codePropre = TexteNormalise.Nettoyer(code).ToUpperInvariant();
        if (codePropre.Length == 0)
        {
            resultat.AjouterErreur(ChampCode, "Le code est obligatoire (ex. « CFPT »).");
        }
        else if (codePropre.Length > LongueurCodeTypeMax)
        {
            resultat.AjouterErreur(ChampCode, $"Le code ne peut pas dépasser {LongueurCodeTypeMax} caractères.");
        }
        else if (!FormatCode.IsMatch(codePropre))
        {
            resultat.AjouterErreur(ChampCode, "Le code ne peut contenir que des lettres, des chiffres, « - » et « _ » (sans espace ni accent).");
        }
        else
        {
            var identique = liste.FirstOrDefault(t => TexteNormalise.Cle(t.Code) == TexteNormalise.Cle(codePropre));
            if (identique is not null)
            {
                resultat.AjouterErreur(ChampCode, identique.Systeme
                    ? "Ce code est réservé à un type fourni par GénieSchool. Choisissez-en un autre."
                    : "Un type de filière avec ce code existe déjà.");
            }
        }

        var nomPropre = TexteNormalise.Nettoyer(nom);
        if (nomPropre.Length == 0)
        {
            resultat.AjouterErreur(ChampNom, "Le nom est obligatoire (ex. « Formation prof. courte »).");
        }
        else if (nomPropre.Length > LongueurNomTypeMax)
        {
            resultat.AjouterErreur(ChampNom, $"Le nom ne peut pas dépasser {LongueurNomTypeMax} caractères.");
        }
        else if (TexteNormalise.ContientCaracteresInterdits(nomPropre))
        {
            resultat.AjouterErreur(ChampNom, "Le nom contient des caractères non autorisés. Utilisez des lettres, des chiffres et des tirets.");
        }
        else if (liste.Any(t => TexteNormalise.Cle(t.Nom) == TexteNormalise.Cle(nomPropre)))
        {
            resultat.AjouterErreur(ChampNom, "Un type de filière équivalent existe déjà.");
        }

        return resultat;
    }
}
