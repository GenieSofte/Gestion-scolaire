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
