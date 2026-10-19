using MediatR;

namespace GenieSoft.Application.CreneauxEdt.Commands.CreerCreneau;

public sealed record CreerCreneauCommand(
    Guid EtablissementId,
    Guid ClasseId,
    Guid MatiereId,
    Guid EnseignantId,
    Guid AnneeScolaireId,
    int JourSemaine,
    TimeSpan HeureDebut,
    TimeSpan HeureFin,
    string? Salle,
    Guid? UtilisateurId = null) : IRequest<Guid>;
