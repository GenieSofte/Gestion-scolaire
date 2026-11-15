namespace GenieSoft.Application.CreneauxEdt.Queries.ObtenirCreneaux;

public sealed record CreneauEdtDto(
    Guid Id, Guid ClasseId, Guid MatiereId, Guid EnseignantId, Guid AnneeScolaireId,
    int JourSemaine, TimeSpan HeureDebut, TimeSpan HeureFin, string? Salle, Guid? PeriodeEdtId = null);
