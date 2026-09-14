using MediatR;

namespace GenieSoft.Application.Sanctions.Commands.CreerSanction;

public sealed record CreerSanctionCommand(
    Guid EtablissementId,
    Guid IncidentId,
    Guid EleveId,
    Guid TypeSanctionId,
    DateTime? DateDebut,
    DateTime? DateFin,
    Guid? DecidePar) : IRequest<Guid>;
