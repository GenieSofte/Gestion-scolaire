namespace GenieSoft.Domain.Common;

/// <summary>La seule règle du retard (Finances, Travail 1d), partagée par le serveur (ObtenirEcheanciersHandler) et le poste
/// (StatutFinancierEleve). Calculée à chaque lecture, jamais enregistrée : elle reste juste sur un poste resté éteint un mois. Le retard
/// se compte en jours : un frais dû aujourd'hui n'est pas en retard avant demain.</summary>
public static class SituationPaiement
{
    public static bool EstEnRetard(decimal resteAPayer, DateTime? dateLimite, DateTime aujourdHui) =>
        resteAPayer > 0 && dateLimite is { } date && date.Date < aujourdHui.Date;

    /// <summary>Délai fixe (Travail 2, §3.9) : réglable seulement si une école le demande.</summary>
    public const int JoursAvantImpaye = 30;

    /// <summary>Impayé (Finances, Travail 2) : plus de 30 jours de retard. Calculé, jamais enregistré.</summary>
    public static bool EstImpaye(decimal resteAPayer, DateTime? dateLimite, DateTime aujourdHui) =>
        resteAPayer > 0 && dateLimite is { } date && (aujourdHui.Date - date.Date).TotalDays > JoursAvantImpaye;

    /// <summary>Le seul calcul des totaux d'un élève (Finances, Travail 4a) : fiche, liste des paiements, tableau de bord et serveur. Le dû est le
    /// net des frais actifs (un frais annulé ou exonéré vaut 0) ; le payé compte tout ce qui a été réglé, y compris sur un frais annulé ; le
    /// reste ne descend jamais sous 0 (l'excédent est un crédit).</summary>
    public static (decimal TotalDu, decimal TotalPaye, decimal Reste) Totaux(IEnumerable<(decimal NetDu, decimal Paye)> frais)
    {
        decimal du = 0m, paye = 0m;
        foreach (var (netDu, p) in frais)
        {
            du += netDu;
            paye += p;
        }

        return (du, paye, Math.Max(0m, du - paye));
    }
}
