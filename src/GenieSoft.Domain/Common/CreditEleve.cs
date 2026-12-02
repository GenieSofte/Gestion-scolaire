using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Common;

/// <summary>Crédit d'un élève (Finances, Travail 1b) : ce qu'il a payé au-delà de ce qu'il doit, frais par frais, moins ce qui lui a
/// déjà été rendu. Calculé, jamais enregistré : deux postes hors ligne ne peuvent pas le compter deux fois.</summary>
public static class CreditEleve
{
    public static decimal Disponible(IEnumerable<Echeancier> echeanciers, decimal dejaRembourse) =>
        echeanciers.Where(e => !e.EstSupprime).Sum(e => e.Credit) - dejaRembourse;
}
