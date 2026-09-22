using MediatR;

namespace GenieSoft.Application.TypesEvaluation.Commands.ArchiverTypeEvaluation;

public sealed record ArchiverTypeEvaluationCommand(Guid EtablissementId, Guid TypeEvaluationId, Guid? UtilisateurId) : IRequest<Unit>;
