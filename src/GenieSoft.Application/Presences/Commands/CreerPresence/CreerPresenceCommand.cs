using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.Presences.Commands.CreerPresence;

public sealed record CreerPresenceCommand(
    Guid EtablissementId,
    Guid EleveId,
    Guid ClasseId,
    DateTime Date,
    StatutPresence Statut,
    Guid? MotifAbsenceId,
    Guid? EnregistrePar,
    Guid? MatiereId = null) : IRequest<Guid>;
