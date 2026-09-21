using MediatR;

namespace GenieSoft.Application.PeriodesNotation.Commands.ModifierPeriodeNotation;

public sealed record ModifierPeriodeNotationCommand(Guid EtablissementId, Guid PeriodeNotationId, string Nom, DateTime DateDebut, DateTime DateFin) : IRequest<Unit>;
