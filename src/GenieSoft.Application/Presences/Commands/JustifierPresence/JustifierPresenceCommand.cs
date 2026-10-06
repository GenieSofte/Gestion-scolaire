using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.Presences.Commands.JustifierPresence;

public sealed record JustifierPresenceCommand(
    Guid EtablissementId, Guid PresenceId, StatutJustification NouveauStatut, Guid? UtilisateurId = null) : IRequest<Unit>;
