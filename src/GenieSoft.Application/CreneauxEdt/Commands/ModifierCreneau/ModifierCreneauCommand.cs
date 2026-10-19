using MediatR;

namespace GenieSoft.Application.CreneauxEdt.Commands.ModifierCreneau;

public sealed record ModifierCreneauCommand(
    Guid EtablissementId,
    Guid CreneauId,
    Guid MatiereId,
    Guid EnseignantId,
    int JourSemaine,
    TimeSpan HeureDebut,
    TimeSpan HeureFin,
    string? Salle,
    Guid? UtilisateurId = null) : IRequest<Unit>;
