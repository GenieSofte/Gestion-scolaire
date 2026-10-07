using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.SynthesesFinancieres;

public static class SyntheseFinanciereCalculateur
{
    public static (decimal TotalDu, decimal TotalPaye, decimal SoldeRestant, StatutPaiementEleve Statut) Calculer(IReadOnlyList<Echeancier> echeanciersEleve)
    {
        var totalDu = echeanciersEleve.Sum(e => e.MontantTotal - e.MontantReduction);
        var totalPaye = echeanciersEleve.Sum(e => e.MontantPaye);
        var soldeRestant = Math.Max(0m, totalDu - totalPaye);

        StatutPaiementEleve statut;
        if (totalDu == 0m || totalPaye == 0m)
            statut = StatutPaiementEleve.AJour;
        else if (totalPaye >= totalDu)
            statut = StatutPaiementEleve.Solde;
        else
            statut = StatutPaiementEleve.Partiel;

        return (totalDu, totalPaye, soldeRestant, statut);
    }
}
