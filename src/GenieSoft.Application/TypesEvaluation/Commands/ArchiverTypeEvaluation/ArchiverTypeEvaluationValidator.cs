using FluentValidation;

namespace GenieSoft.Application.TypesEvaluation.Commands.ArchiverTypeEvaluation;

public sealed class ArchiverTypeEvaluationValidator : AbstractValidator<ArchiverTypeEvaluationCommand>
{
    public ArchiverTypeEvaluationValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.TypeEvaluationId).NotEmpty();
    }
}
