using FluentValidation;

namespace GenieSoft.Application.Stages.Commands.ReactiverStage;

public sealed class ReactiverStageValidator : AbstractValidator<ReactiverStageCommand>
{
    public ReactiverStageValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.StageId).NotEmpty();
    }
}
