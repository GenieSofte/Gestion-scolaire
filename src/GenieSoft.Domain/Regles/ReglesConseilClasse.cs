namespace GenieSoft.Domain.Regles;

/// <summary>Règles du conseil de classe et des appréciations de matière (RAPPORT.md §121, lot 4 du §114.9). Fonctions pures : la MÊME règle sert à
/// l'écran (message sous le champ), au service local hors ligne et aux entités du Domaine, donc le même texte partout.</summary>
public static class ReglesConseilClasse
{
    public const string ChampAppreciation = "Appreciation";
    public const string ChampAppreciationGenerale = "AppreciationGenerale";
    public const string ChampMotifEcart = "MotifEcart";

    /// <summary>Appréciation d'une matière (§114.6.11) : 200 caractères au plus.</summary>
    public const int LongueurAppreciationMax = 200;

    public const int LongueurAppreciationGeneraleMax = 300;

    /// <summary>Motif d'un écart avec la proposition automatique : de 10 à 300 caractères (§114.6.11).</summary>
    public const int LongueurMotifEcartMin = 10;

    public const int LongueurMotifEcartMax = 300;

    public const int LongueurChoixMax = 80;

    /// <summary>Valide l'appréciation d'un enseignant sur un élève dans sa matière : facultative, 200 caractères au plus, sans balisage.</summary>
    public static ResultatValidation ValiderAppreciation(string? texte) =>
        ValiderTexteLibre(texte, LongueurAppreciationMax, ChampAppreciation, "L'appréciation");

    /// <summary>Valide l'appréciation générale du conseil de classe : facultative, 300 caractères au plus, sans balisage.</summary>
    public static ResultatValidation ValiderAppreciationGenerale(string? texte) =>
        ValiderTexteLibre(texte, LongueurAppreciationGeneraleMax, ChampAppreciationGenerale, "L'appréciation générale");

    /// <summary>Vrai si le choix retenu s'écarte de la proposition automatique (sans tenir compte de la casse ni des espaces) ; « rien » et « rien » ne
    /// s'écartent pas.</summary>
    public static bool EstEcart(string? propose, string? retenu) =>
        !string.Equals(TexteNormalise.Cle(propose), TexteNormalise.Cle(retenu), StringComparison.Ordinal);

    /// <summary>Valide le motif d'un écart : obligatoire dès qu'il y a un écart (de 10 à 300 caractères), sans objet sinon.</summary>
    public static ResultatValidation ValiderMotifEcart(bool ecart, string? motif)
    {
        var resultat = new ResultatValidation();
        if (!ecart)
        {
            return resultat;
        }

        var propre = TexteNormalise.Nettoyer(motif);
        if (propre.Length < LongueurMotifEcartMin)
        {
            resultat.AjouterErreur(ChampMotifEcart, $"Indiquez pourquoi ce choix diffère de la proposition ({LongueurMotifEcartMin} caractères au moins).");
        }
        else if (propre.Length > LongueurMotifEcartMax)
        {
            resultat.AjouterErreur(ChampMotifEcart, $"Le motif ne peut pas dépasser {LongueurMotifEcartMax} caractères.");
        }
        else if (TexteNormalise.ContientCaracteresInterdits(propre))
        {
            resultat.AjouterErreur(ChampMotifEcart, "Le motif ne peut contenir ni chevrons ni caractères de contrôle.");
        }

        return resultat;
    }

    /// <summary>Un choix dans une liste du modèle (conduite, travail, distinction, décision) : vide, ou l'un des libellés proposés.</summary>
    public static bool EstChoixValide(string? choix, IEnumerable<string> propositions)
    {
        var cle = TexteNormalise.Cle(choix);
        return cle.Length == 0 || propositions.Any(p => TexteNormalise.Cle(p) == cle);
    }

    private static ResultatValidation ValiderTexteLibre(string? texte, int max, string champ, string sujet)
    {
        var resultat = new ResultatValidation();
        var propre = TexteNormalise.Nettoyer(texte);
        if (propre.Length > max)
        {
            resultat.AjouterErreur(champ, $"{sujet} ne peut pas dépasser {max} caractères.");
        }
        else if (TexteNormalise.ContientCaracteresInterdits(propre))
        {
            resultat.AjouterErreur(champ, $"{sujet} ne peut contenir ni chevrons ni caractères de contrôle.");
        }

        return resultat;
    }
}
