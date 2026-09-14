using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.Sanctions.Commands.ChangerStatutSanction;

public sealed record ChangerStatutSanctionCommand(
    Guid EtablissementId, Guid SanctionId, StatutSanction NouveauStatut, Guid? ValidePar, string? MotifAnnulation) : IRequest<Unit>;
