using MediatR;

namespace GenieSoft.Application.PeriodesNotation.Commands.ArchiverPeriodeNotation;

public sealed record ArchiverPeriodeNotationCommand(Guid EtablissementId, Guid PeriodeNotationId, Guid? UtilisateurId) : IRequest<Unit>;
