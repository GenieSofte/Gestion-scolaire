using MediatR;

namespace GenieSoft.Application.Stages.Commands.ReactiverStage;

public sealed record ReactiverStageCommand(Guid EtablissementId, Guid StageId) : IRequest<Unit>;
