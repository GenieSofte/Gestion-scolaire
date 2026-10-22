using System;
using System.Collections.Generic;
using System.Linq;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Classes;

/// <summary>
/// Résumé de la carte « Emploi du temps » de la fiche classe (Point 7.1 de l'audit) : le volume
/// horaire de la semaine et les jours occupés, calculés depuis les créneaux réels de la classe
/// (« 20 h de cours par semaine, du lundi au vendredi. »). Remplace le texte démonstratif figé.
/// Deux cours qui se recouvrent (un conflit, signalé ailleurs) ne comptent leur recouvrement qu'une
/// fois : le volume dit le temps réellement occupé, pas la somme des durées.
/// </summary>
public static class ResumeEmploiDuTempsClasse
{
    private static readonly string[] Jours = ["lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi", "dimanche"];

    public static string Rediger(IEnumerable<CreneauEdtApiDto> creneauxDeLaClasse)
    {
        var creneaux = creneauxDeLaClasse
            .Where(c => c.JourSemaine is >= 1 and <= 7 && c.HeureFin > c.HeureDebut)
            .ToList();
        if (creneaux.Count == 0)
        {
            return "Aucun cours programmé pour le moment.";
        }

        var total = creneaux.GroupBy(c => c.JourSemaine)
            .Aggregate(TimeSpan.Zero, (somme, jour) => somme + DureeOccupee(jour));
        var jours = creneaux.Select(c => c.JourSemaine).Distinct().Order().ToList();

        return $"{Volume(total)} de cours par semaine, {Phrase(jours)}.";
    }

    /// <summary>Durée couverte par les créneaux d'un jour, chaque instant compté une seule fois.</summary>
    private static TimeSpan DureeOccupee(IEnumerable<CreneauEdtApiDto> duJour)
    {
        var total = TimeSpan.Zero;
        var finCourante = TimeSpan.MinValue;

        foreach (var creneau in duJour.OrderBy(c => c.HeureDebut).ThenBy(c => c.HeureFin))
        {
            var debut = creneau.HeureDebut > finCourante ? creneau.HeureDebut : finCourante;
            if (creneau.HeureFin > debut)
            {
                total += creneau.HeureFin - debut;
                finCourante = creneau.HeureFin;
            }
        }

        return total;
    }

    /// <summary>« 20 h », « 1 h 30 », « 45 min ».</summary>
    private static string Volume(TimeSpan duree)
    {
        var minutes = (int)Math.Round(duree.TotalMinutes);
        var heures = minutes / 60;
        var reste = minutes % 60;

        return heures == 0 ? $"{reste} min"
            : reste == 0 ? $"{heures} h"
            : $"{heures} h {reste:00}";
    }

    /// <summary>« le lundi », « le lundi et le mardi », « du lundi au vendredi » (trois jours de suite ou
    /// plus, sans trou), sinon l'énumération « le lundi, le mercredi et le vendredi ».</summary>
    private static string Phrase(IReadOnlyList<int> jours)
    {
        var noms = jours.Select(j => $"le {Jours[j - 1]}").ToList();
        var consecutifs = jours[^1] - jours[0] == jours.Count - 1;

        if (jours.Count >= 3 && consecutifs)
        {
            return $"du {Jours[jours[0] - 1]} au {Jours[jours[^1] - 1]}";
        }

        return noms.Count == 1
            ? noms[0]
            : $"{string.Join(", ", noms.Take(noms.Count - 1))} et {noms[^1]}";
    }
}
