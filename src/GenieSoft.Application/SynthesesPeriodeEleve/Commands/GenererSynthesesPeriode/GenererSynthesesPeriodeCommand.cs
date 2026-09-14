using MediatR;

namespace GenieSoft.Application.SynthesesPeriodeEleve.Commands.GenererSynthesesPeriode;

public sealed record GenererSynthesesPeriodeCommand(Guid EtablissementId, Guid ClasseId, Guid PeriodeId) : IRequest<Unit>;
