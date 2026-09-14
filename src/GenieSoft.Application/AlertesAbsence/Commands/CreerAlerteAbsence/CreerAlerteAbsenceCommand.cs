using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.AlertesAbsence.Commands.CreerAlerteAbsence;

public sealed record CreerAlerteAbsenceCommand(Guid EtablissementId, Guid EleveId, TypeAlerte TypeAlerte, int? SeuilAtteint, string? Message) : IRequest<Guid>;
