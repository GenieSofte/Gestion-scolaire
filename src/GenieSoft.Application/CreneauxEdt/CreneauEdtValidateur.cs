using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Application.CreneauxEdt;

public static class CreneauEdtValidateur
{
    public static void VerifierAbsenceDeConflit(
        IReadOnlyList<CreneauEdt> creneauxExistants,
        Guid classeId,
        Guid enseignantId,
        int jourSemaine,
        Guid anneeScolaireId,
        TimeSpan heureDebut,
        TimeSpan heureFin,
        Guid? creneauIdAExclure)
    {
        var candidats = creneauxExistants
            .Where(c => c.Id != creneauIdAExclure)
            .Where(c => c.AnneeScolaireId == anneeScolaireId && c.JourSemaine == jourSemaine)
            .Where(c => c.ClasseId == classeId || c.EnseignantId == enseignantId);

        foreach (var candidat in candidats)
        {
            var chevauchement = heureDebut < candidat.HeureFin && candidat.HeureDebut < heureFin;
            if (!chevauchement)
                continue;

            if (candidat.ClasseId == classeId)
                throw new DomainException("La classe a déjà un créneau qui chevauche cet horaire ce jour-là.");
            if (candidat.EnseignantId == enseignantId)
                throw new DomainException("L'enseignant a déjà un créneau qui chevauche cet horaire ce jour-là.");
        }
    }
}
