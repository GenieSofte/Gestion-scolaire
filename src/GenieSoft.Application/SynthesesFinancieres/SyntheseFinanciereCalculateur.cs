using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.SynthesesFinancieres;

public static class SyntheseFinanciereCalculateur
{
    public static (decimal TotalDu, decimal TotalPaye, decimal SoldeRestant, StatutPaiementEleve Statut) Calculer(IReadOnlyList<Echeancier> echeanciersEleve)
    {
        // Travail 1b : un frais annulé ou exonéré ne compte plus dans le dû (NetDu = 0) ; un frais archivé ne compte plus du tout.
        var (totalDu, totalPaye, soldeRestant) = SituationPaiement.Totaux(echeanciersEleve.Where(e => !e.EstSupprime).Select(e => (e.NetDu, e.MontantPaye)));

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
