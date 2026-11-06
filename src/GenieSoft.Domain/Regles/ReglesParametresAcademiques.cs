namespace GenieSoft.Domain.Regles;

/// <summary>Règles des réglages académiques de l'établissement (RAPPORT.md §96, Phase 1) : seuil de passage de 0 à 20 par pas de
/// 0,25, délai de justification d'une absence en jours entiers de 0 à 365, capacité de classe de 1 à 500. Une valeur vide
/// (champ effacé) est refusée avec un message qui dit quoi saisir.</summary>
public static class ReglesParametresAcademiques
{
    public const string ChampSeuil = "Seuil";
    public const string ChampDelai = "Delai";
    public const string ChampCapacite = "Capacite";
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

    public const string ChampCoefficientConduite = "CoefficientConduite";

    /// <summary>Coefficient de la conduite automatique : vide (= 1), ou supérieur à 0 et au plus 20, à deux décimales.</summary>
    public static ResultatValidation ValiderCoefficientConduite(decimal? coefficient)
    {
        var resultat = new ResultatValidation();
        if (coefficient is not { } c)
        {
            return resultat;
        }

        if (c <= 0 || c > SeuilMax)
        {
            resultat.AjouterErreur(ChampCoefficientConduite, "Le coefficient de la conduite doit être supérieur à 0 et ne peut pas dépasser 20.");
        }
        else if (decimal.Round(c, 2) != c)
        {
            resultat.AjouterErreur(ChampCoefficientConduite, "Le coefficient de la conduite a deux décimales au plus.");
        }

        return resultat;
    }

    public const decimal SeuilMax = 20m;
    public const int DelaiMaxJours = 365;
    public const int CapaciteMin = 1;
    public const int CapaciteMax = 500;

    public static ResultatValidation Valider(decimal? seuil, decimal? delaiJours, decimal? capacite)
    {
        var resultat = new ResultatValidation();

        if (seuil is not { } s)
        {
            resultat.AjouterErreur(ChampSeuil, "Indiquez le seuil de passage (un nombre entre 0 et 20).");
        }
        else if (s < 0 || s > SeuilMax)
        {
            resultat.AjouterErreur(ChampSeuil, "Le seuil doit être compris entre 0 et 20.");
        }
        else if (s * 4 != decimal.Truncate(s * 4))
        {
            resultat.AjouterErreur(ChampSeuil, "Le seuil doit être un multiple de 0,25 (par exemple 9,75 ou 10).");
        }

        if (delaiJours is not { } d)
        {
            resultat.AjouterErreur(ChampDelai, "Indiquez le délai en jours (un nombre entier entre 0 et 365).");
        }
        else if (d != decimal.Truncate(d) || d < 0 || d > DelaiMaxJours)
        {
            resultat.AjouterErreur(ChampDelai, "Le délai doit être un nombre entier de jours compris entre 0 et 365.");
        }

        if (capacite is not { } c)
        {
            resultat.AjouterErreur(ChampCapacite, "Indiquez la capacité maximale d'une classe (un nombre entier entre 1 et 500).");
        }
        else if (c != decimal.Truncate(c) || c < CapaciteMin || c > CapaciteMax)
        {
            resultat.AjouterErreur(ChampCapacite, "La capacité doit être un nombre entier compris entre 1 et 500.");
        }

        return resultat;
    }
}
