using MediatR;

namespace GenieSoft.Application.Stages.Commands.ArchiverStage;

public sealed record ArchiverStageCommand(Guid EtablissementId, Guid StageId, Guid? UtilisateurId) : IRequest<Unit>;
