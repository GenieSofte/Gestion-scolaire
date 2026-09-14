using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.EtablissementCycles.Commands.ActiverCycle;

public sealed record ActiverCycleCommand(Guid EtablissementId, Cycle Cycle) : IRequest<Guid>;
