using FluentValidation;

namespace GenieSoft.Application.Evaluations.Commands.SoumettreEvaluation;

public sealed class SoumettreEvaluationValidator : AbstractValidator<SoumettreEvaluationCommand>
{
    public SoumettreEvaluationValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EvaluationId).NotEmpty();
        RuleFor(x => x.SoumisPar).NotEmpty();
    }
}
