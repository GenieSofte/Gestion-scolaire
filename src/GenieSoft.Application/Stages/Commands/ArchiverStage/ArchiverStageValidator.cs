using FluentValidation;

namespace GenieSoft.Application.Stages.Commands.ArchiverStage;

public sealed class ArchiverStageValidator : AbstractValidator<ArchiverStageCommand>
{
    public ArchiverStageValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.StageId).NotEmpty();
    }
}
