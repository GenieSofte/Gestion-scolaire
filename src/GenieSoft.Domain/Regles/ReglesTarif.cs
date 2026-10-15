namespace GenieSoft.Domain.Regles;

/// <summary>Règles d'un tarif (une ligne de la grille tarifaire : type de frais × période × niveau de classe → montant) — RAPPORT.md §100, Phase 1.
/// Le niveau de classe est OBLIGATOIRE pour toute nouvelle saisie : l'ancienne grille « tous niveaux » restait un repli silencieux qui masquait les
/// niveaux sans tarif. Les anciennes grilles sans niveau restent lisibles (et convertibles) ; elles ne peuvent simplement plus être créées.</summary>
public static class ReglesTarif
{
    public const string ChampMontant = "Montant";
    public const string ChampType = "Type";
    public const string ChampPeriode = "Periode";
    public const string ChampNiveau = "Niveau";

    /// <summary>Plafond BLOQUANT (en FCFA). La limite technique de la base (9 999 999 999,99) n'est pas une limite métier : au-delà de dix millions
    /// pour un seul frais, c'est presque certainement un zéro de trop. Valeur à confirmer avec le directeur (RAPPORT.md §100.7, H5).</summary>
    public const decimal MontantMaximum = 10_000_000m;

    /// <summary>Seuil d'AVERTISSEMENT (non bloquant) : le montant est enregistré, mais l'utilisateur est invité à vérifier.</summary>
    public const decimal MontantAlerte = 2_000_000m;

    /// <summary>Le montant seul (<see langword="null"/> = saisie absente ou illisible).</summary>
    public static ResultatValidation ValiderMontant(decimal? montant)
    {
        var resultat = new ResultatValidation();

        if (montant is null)
        {
            return resultat.AjouterErreur(ChampMontant, "Saisissez le montant en chiffres, sans point ni virgule (ex. 45000 ou 45 000).");
        }

        if (montant <= 0)
        {
            return resultat.AjouterErreur(ChampMontant, "Le montant doit être supérieur à 0 FCFA.");
        }

        if (montant != decimal.Truncate(montant.Value))
        {
            return resultat.AjouterErreur(ChampMontant, "Le montant s'exprime en FCFA entiers, sans centimes (ex. 45 000).");
        }

        if (montant > MontantMaximum)
        {
            return resultat.AjouterErreur(ChampMontant, $"Le montant ne peut pas dépasser {MontantsFcfa.Formater(MontantMaximum)}. Vérifiez le nombre de zéros.");
        }

        if (montant > MontantAlerte)
        {
            resultat.AjouterAvertissement(ChampMontant, $"Ce montant est élevé ({MontantsFcfa.Formater(montant.Value)}) : vérifiez qu'il n'y a pas un zéro de trop.");
        }

        return resultat;
    }

    /// <summary>Le tarif complet, champ par champ.</summary>
    public static ResultatValidation Valider(Guid? typeFraisId, Guid? periodeFraisId, Guid? niveauClasseId, decimal? montant)
    {
        var resultat = ValiderMontant(montant);

        if (typeFraisId is null || typeFraisId == Guid.Empty)
        {
            resultat.AjouterErreur(ChampType, "Choisissez le type de frais.");
        }

        if (periodeFraisId is null || periodeFraisId == Guid.Empty)
        {
            resultat.AjouterErreur(ChampPeriode, "Choisissez la période.");
        }

        if (niveauClasseId is null || niveauClasseId == Guid.Empty)
        {
            resultat.AjouterErreur(ChampNiveau, "Choisissez le niveau de classe concerné par ce tarif.");
        }

        return resultat;
    }
}
