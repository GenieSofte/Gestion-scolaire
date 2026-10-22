using System;
using System.Collections.Generic;
using System.Linq;

namespace GenieSoft.Client.Services;

/// <summary>Ressource qui empêche de poser un créneau à un moment donné.</summary>
public enum RessourceCreneau
{
    Classe,
    Enseignant,
    Salle,
}

/// <param name="Existant">Le premier créneau (dans l'ordre horaire) qui occupe déjà la ressource.</param>
/// <param name="Message">Phrase destinée à l'utilisateur : la ressource, le jour et la plage horaire.</param>
public sealed record ConflitCreneau(RessourceCreneau Ressource, CreneauEdtApiDto Existant, string Message);

/// <summary>
/// Vérification de disponibilité d'un créneau d'emploi du temps (Point 8.1 de l'audit,
/// PLAN/RECOMMANDATIONS.md) : <b>classe, enseignant et salle</b> ne peuvent pas être pris deux fois
/// au même moment. Un créneau est un cours hebdomadaire récurrent de l'année scolaire : deux
/// créneaux se chevauchent s'ils sont de la même année, du même jour et que leurs plages se
/// recouvrent (deux plages qui se touchent — l'une finit quand l'autre commence — ne se chevauchent
/// pas). Une salle vide n'est jamais en conflit.
///
/// Une seule règle pour tous ceux qui en ont besoin : la modale de création/modification (message
/// en direct et enregistrement refusé), le service local qui écrit en base (dernier garde-fou, y
/// compris pour la duplication d'un jour) et la grille (bloc marqué en conflit).
/// </summary>
public static class DisponibiliteCreneaux
{
    private static readonly string[] Jours = ["lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi", "dimanche"];

    /// <summary>Les ressources déjà prises par <paramref name="existants"/> au moment décrit, au plus une
    /// entrée par ressource (classe, puis enseignant, puis salle). Vide si tout est libre.</summary>
    /// <param name="creneauAExclure">Le créneau en cours de modification, qui ne doit pas se gêner lui-même.</param>
    public static IReadOnlyList<ConflitCreneau> Rechercher(
        IEnumerable<CreneauEdtApiDto> existants,
        Guid classeId,
        Guid enseignantId,
        string? salle,
        Guid anneeScolaireId,
        int jourSemaine,
        TimeSpan heureDebut,
        TimeSpan heureFin,
        Guid? creneauAExclure = null)
    {
        var salleSaisie = string.IsNullOrWhiteSpace(salle) ? null : salle.Trim();

        var voisins = existants
            .Where(c => c.Id != creneauAExclure
                && c.AnneeScolaireId == anneeScolaireId
                && c.JourSemaine == jourSemaine
                && c.HeureDebut < heureFin && heureDebut < c.HeureFin)
            .OrderBy(c => c.HeureDebut)
            .ThenBy(c => c.HeureFin)
            .ToList();

        var conflits = new List<ConflitCreneau>();

        if (voisins.FirstOrDefault(c => c.ClasseId == classeId) is { } parClasse)
        {
            conflits.Add(new ConflitCreneau(RessourceCreneau.Classe, parClasse, $"Cette classe a déjà un cours {Quand(parClasse)}."));
        }

        if (voisins.FirstOrDefault(c => c.EnseignantId == enseignantId) is { } parEnseignant)
        {
            conflits.Add(new ConflitCreneau(RessourceCreneau.Enseignant, parEnseignant, $"Cet enseignant a déjà un cours {Quand(parEnseignant)}."));
        }

        if (salleSaisie is not null
            && voisins.FirstOrDefault(c => !string.IsNullOrWhiteSpace(c.Salle)
                && string.Equals(c.Salle.Trim(), salleSaisie, StringComparison.OrdinalIgnoreCase)) is { } parSalle)
        {
            conflits.Add(new ConflitCreneau(RessourceCreneau.Salle, parSalle, $"La salle « {salleSaisie} » est déjà occupée {Quand(parSalle)}."));
        }

        return conflits;
    }

    /// <summary>Pour chaque créneau de la liste qui en gêne un autre (ou que d'autres gênent), les
    /// phrases de conflit — absent du résultat si le créneau est libre de toute collision. Sert à
    /// marquer les blocs de la grille ; ne compare que des créneaux de la même année.</summary>
    public static IReadOnlyDictionary<Guid, string> ConflitsParCreneau(IEnumerable<CreneauEdtApiDto> creneaux)
    {
        var resultat = new Dictionary<Guid, string>();

        foreach (var duJour in creneaux.GroupBy(c => (c.AnneeScolaireId, c.JourSemaine)).Select(g => g.ToList()))
        {
            foreach (var creneau in duJour)
            {
                var conflits = Rechercher(
                    duJour, creneau.ClasseId, creneau.EnseignantId, creneau.Salle, creneau.AnneeScolaireId,
                    creneau.JourSemaine, creneau.HeureDebut, creneau.HeureFin, creneau.Id);
                if (conflits.Count > 0)
                {
                    resultat[creneau.Id] = string.Join(" ", conflits.Select(c => c.Message));
                }
            }
        }

        return resultat;
    }

    /// <summary>« 8h00 », « 14h15 » : l'heure telle qu'on la lit sur l'emploi du temps.</summary>
    internal static string FormaterHeure(TimeSpan heure) => $"{(int)heure.TotalHours}h{heure.Minutes:00}";

    private static string Quand(CreneauEdtApiDto creneau)
    {
        var jour = creneau.JourSemaine is >= 1 and <= 7 ? Jours[creneau.JourSemaine - 1] : $"le jour {creneau.JourSemaine}";
        return $"{jour} de {FormaterHeure(creneau.HeureDebut)} à {FormaterHeure(creneau.HeureFin)}";
    }
}
