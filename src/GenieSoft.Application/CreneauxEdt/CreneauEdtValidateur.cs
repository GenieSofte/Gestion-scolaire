using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Application.CreneauxEdt;

/// <summary>
/// Un créneau ne peut pas être posé sur un moment où sa classe, son enseignant ou sa salle sont
/// déjà pris (Point 8.1 de l'audit). Même règle et mêmes phrases que
/// <c>DisponibiliteCreneaux</c> côté Client, qui est le chemin réellement exécuté par
/// l'application de bureau ; ce validateur sert l'Api. Une salle vide n'est jamais en conflit.
/// </summary>
public static class CreneauEdtValidateur
{
    private static readonly string[] Jours = ["lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi", "dimanche"];

    public static void VerifierAbsenceDeConflit(
        IReadOnlyList<CreneauEdt> creneauxExistants,
        Guid classeId,
        Guid enseignantId,
        int jourSemaine,
        Guid anneeScolaireId,
        TimeSpan heureDebut,
        TimeSpan heureFin,
        Guid? creneauIdAExclure,
        string? salle = null)
    {
        var salleSaisie = string.IsNullOrWhiteSpace(salle) ? null : salle.Trim();

        var voisins = creneauxExistants
            .Where(c => c.Id != creneauIdAExclure)
            .Where(c => c.AnneeScolaireId == anneeScolaireId && c.JourSemaine == jourSemaine)
            .Where(c => heureDebut < c.HeureFin && c.HeureDebut < heureFin)
            .OrderBy(c => c.HeureDebut)
            .ThenBy(c => c.HeureFin)
            .ToList();

        if (voisins.FirstOrDefault(c => c.ClasseId == classeId) is { } parClasse)
            throw new DomainException($"Cette classe a déjà un cours {Quand(parClasse)}.");

        if (voisins.FirstOrDefault(c => c.EnseignantId == enseignantId) is { } parEnseignant)
            throw new DomainException($"Cet enseignant a déjà un cours {Quand(parEnseignant)}.");

        if (salleSaisie is not null
            && voisins.FirstOrDefault(c => !string.IsNullOrWhiteSpace(c.Salle)
                && string.Equals(c.Salle.Trim(), salleSaisie, StringComparison.OrdinalIgnoreCase)) is { } parSalle)
            throw new DomainException($"La salle « {salleSaisie} » est déjà occupée {Quand(parSalle)}.");
    }

    private static string Quand(CreneauEdt creneau)
    {
        var jour = creneau.JourSemaine is >= 1 and <= 7 ? Jours[creneau.JourSemaine - 1] : $"le jour {creneau.JourSemaine}";
        return $"{jour} de {Heure(creneau.HeureDebut)} à {Heure(creneau.HeureFin)}";
    }

    private static string Heure(TimeSpan heure) => $"{(int)heure.TotalHours}h{heure.Minutes:00}";
}
