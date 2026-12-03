using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Regles;

/// <summary>Termes d'un frais qui demandent un droit particulier, pris avant un changement.</summary>
public sealed record TermesFrais(decimal Reduction, decimal? Pourcentage, string? MotifReduction, EtatEcheancier Etat, string? MotifEtat)
{
    public static TermesFrais De(Echeancier e) => new(e.MontantReduction, e.PourcentageReduction, e.MotifReduction, e.Etat, e.MotifEtat);
}

/// <summary>Une seule règle des droits sur un frais (Finances, Travail 1b), appliquée par le poste avant d'enregistrer et revérifiée
/// par le serveur à la synchronisation : les deux ne peuvent pas diverger. Réduire exige frais.reduire ; annuler, exonérer ou
/// rétablir exige frais.annuler. Une création compte comme un changement depuis rien (<paramref name="avant"/> null).</summary>
public static class DroitsFrais
{
    public const string Reduire = "frais.reduire";
    public const string Annuler = "frais.annuler";

    /// <summary>Finances, Travail 2 : modifier les tarifs, les types de frais, les périodes et les dates limites.</summary>
    public const string Parametrer = "frais.parametrer";

    public static void Exiger(Func<string, bool> aLeDroit, Echeancier apres, TermesFrais? avant)
    {
        if (ReductionChangee(apres, avant) && !aLeDroit(Reduire))
            throw new DomainException("Accorder une réduction est réservé à la direction et à la comptabilité.");
        var etatChange = avant is null ? apres.Etat != EtatEcheancier.Actif : avant.Etat != apres.Etat || avant.MotifEtat != apres.MotifEtat;
        if (etatChange && !aLeDroit(Annuler))
            throw new DomainException("Annuler ou exonérer un frais est réservé à la direction et à la comptabilité.");
    }

    public static bool ReductionChangee(Echeancier apres, TermesFrais? avant) => avant is null
        ? apres.MontantReduction > 0
        : avant.Reduction != apres.MontantReduction || avant.Pourcentage != apres.PourcentageReduction || avant.MotifReduction != apres.MotifReduction;
}
