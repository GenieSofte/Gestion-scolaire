using FluentValidation;

namespace GenieSoft.Application.TypesEvaluation.Commands.CreerTypeEvaluation;

public sealed class CreerTypeEvaluationValidator : AbstractValidator<CreerTypeEvaluationCommand>
{
    public CreerTypeEvaluationValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(100);
    }
}
