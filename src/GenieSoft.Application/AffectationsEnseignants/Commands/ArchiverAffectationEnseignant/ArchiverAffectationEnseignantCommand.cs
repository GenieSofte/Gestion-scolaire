using MediatR;

namespace GenieSoft.Application.AffectationsEnseignants.Commands.ArchiverAffectationEnseignant;

public sealed record ArchiverAffectationEnseignantCommand(Guid EtablissementId, Guid AffectationEnseignantId) : IRequest<Unit>;
