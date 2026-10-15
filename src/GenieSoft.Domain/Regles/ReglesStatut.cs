namespace GenieSoft.Domain.Regles;

public sealed record StatutExistant(string Code, string Libelle, bool Systeme);

/// <summary>Règles de création d'un statut d'élève ou d'enseignant (RAPPORT.md §96, Phase 1). Le code est DÉRIVÉ du libellé
/// (<see cref="TexteNormalise.CodeDepuisLibelle"/>) et jamais saisi ; deux libellés qui donnent le même code ou la même clé
/// normalisée sont des doublons.</summary>
public static class ReglesStatut
{
    public const string ChampLibelle = "Libelle";

    public const int LongueurLibelleMax = 100;

    public static ResultatValidation Valider(string? libelle, IEnumerable<StatutExistant> existants, string exemple)
    {
        var resultat = new ResultatValidation();
        var propre = TexteNormalise.Nettoyer(libelle);

        if (propre.Length == 0)
        {
            return resultat.AjouterErreur(ChampLibelle, $"Le libellé est obligatoire (ex. « {exemple} »).");
        }

        if (propre.Length > LongueurLibelleMax)
        {
            return resultat.AjouterErreur(ChampLibelle, $"Le libellé ne doit pas dépasser {LongueurLibelleMax} caractères.");
        }

        if (TexteNormalise.ContientCaracteresInterdits(propre))
        {
            return resultat.AjouterErreur(ChampLibelle, "Le libellé contient des caractères non autorisés. Utilisez des lettres, des chiffres et des tirets.");
        }

        var code = TexteNormalise.CodeDepuisLibelle(propre);
        if (code.Length == 0)
        {
            return resultat.AjouterErreur(ChampLibelle, "Ce libellé doit contenir au moins une lettre ou un chiffre.");
        }

        var cle = TexteNormalise.Cle(propre);
        if (existants.Any(s => s.Code == code || TexteNormalise.Cle(s.Libelle) == cle))
        {
            resultat.AjouterErreur(ChampLibelle, "Un statut équivalent existe déjà.");
        }

        return resultat;
    }
}
