using FluentValidation;

namespace GenieSoft.Application.Evaluations.Commands.ValiderEvaluation;

public sealed class ValiderEvaluationValidator : AbstractValidator<ValiderEvaluationCommand>
{
    public ValiderEvaluationValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EvaluationId).NotEmpty();
        RuleFor(x => x.ValidePar).NotEmpty();
    }
}
