using System.Globalization;

namespace GenieSoft.Domain.Regles;

/// <summary>Délai de justification d'une absence (RAPPORT.md §138) : une absence du <c>date</c> peut être justifiée jusqu'au
/// <c>date + délai</c> inclus. Au-delà, seul un utilisateur qui a le droit <c>presence.justifier_hors_delai</c> le peut encore.</summary>
public static class ReglesJustificationAbsence
{
    /// <summary>Dernier jour où la justification est encore dans le délai.</summary>
    public static DateTime DateLimite(DateTime dateAbsence, int delaiJours) => dateAbsence.Date.AddDays(delaiJours);

    public static bool EstHorsDelai(DateTime dateAbsence, int delaiJours, DateTime aujourdhui) =>
        aujourdhui.Date > DateLimite(dateAbsence, delaiJours);

    /// <summary>« Le délai de justification (5 jours) est dépassé pour l'absence du 12/10/2026 : il fallait la justifier au plus tard le 17/10/2026. »</summary>
    public static string MessageHorsDelai(DateTime dateAbsence, int delaiJours)
    {
        var fr = CultureInfo.GetCultureInfo("fr-FR");
        var jours = delaiJours > 1 ? $"{delaiJours} jours" : $"{delaiJours} jour";
        return $"Le délai de justification ({jours}) est dépassé pour l'absence du {dateAbsence.Date.ToString("dd/MM/yyyy", fr)} : "
            + $"il fallait la justifier au plus tard le {DateLimite(dateAbsence, delaiJours).ToString("dd/MM/yyyy", fr)}. "
            + "Seul un utilisateur autorisé (la direction) peut encore la justifier.";
    }
}
