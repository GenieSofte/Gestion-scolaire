using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.Presences.Commands.ModifierPresence;

public sealed record ModifierPresenceCommand(
    Guid EtablissementId,
    Guid PresenceId,
    StatutPresence Statut,
    Guid? MotifAbsenceId) : IRequest<Unit>;
