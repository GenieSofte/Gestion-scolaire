using System;

namespace GenieSoft.Client.Services;

/// <summary>Dates en langage courant (RAPPORT.md §102, lot 1B) : « il y a 2 h » dit plus vite qu'« 15/10/2026 14:02 » si un poste est à jour ou silencieux depuis des jours.
/// Fonction pure : l'instant présent est fourni par l'appelant, donc testable sans horloge.</summary>
public static class DatesRelatives
{
    /// <summary>« à l'instant », « il y a 12 min », « il y a 3 h », « hier », « il y a 9 jours ». Une date dans le futur (horloge d'un poste en avance) se lit « à l'instant ».</summary>
    /// <param name="dateUtc">La date, en UTC (une date de Kind inconnu est lue comme UTC : c'est ainsi que la base locale la restitue).</param>
    public static string Depuis(DateTime dateUtc, DateTime maintenantUtc)
    {
        var ecart = maintenantUtc - DateTime.SpecifyKind(dateUtc, DateTimeKind.Utc);

        if (ecart < TimeSpan.FromMinutes(1))
        {
            return "à l'instant";
        }

        if (ecart < TimeSpan.FromHours(1))
        {
            return $"il y a {(int)ecart.TotalMinutes} min";
        }

        if (ecart < TimeSpan.FromDays(1))
        {
            return $"il y a {(int)ecart.TotalHours} h";
        }

        if (ecart < TimeSpan.FromDays(2))
        {
            return "hier";
        }

        return $"il y a {(int)ecart.TotalDays} jours";
    }

    /// <summary>« 15/10/2026 14:02 », en heure locale.</summary>
    public static string Absolue(DateTime dateUtc) => DateTime.SpecifyKind(dateUtc, DateTimeKind.Utc).ToLocalTime().ToString("dd/MM/yyyy HH:mm");
}
