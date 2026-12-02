namespace GenieSoft.Domain.Common;

/// <summary>La seule règle du retard (Finances, Travail 1d), partagée par le serveur (ObtenirEcheanciersHandler) et le poste
/// (StatutFinancierEleve). Calculée à chaque lecture, jamais enregistrée : elle reste juste sur un poste resté éteint un mois. Le retard
/// se compte en jours : un frais dû aujourd'hui n'est pas en retard avant demain.</summary>
public static class SituationPaiement
{
    public static bool EstEnRetard(decimal resteAPayer, DateTime? dateLimite, DateTime aujourdHui) =>
        resteAPayer > 0 && dateLimite is { } date && date.Date < aujourdHui.Date;
}
