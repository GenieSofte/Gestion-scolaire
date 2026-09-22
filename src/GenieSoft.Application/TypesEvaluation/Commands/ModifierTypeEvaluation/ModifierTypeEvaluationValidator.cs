using FluentValidation;

namespace GenieSoft.Application.TypesEvaluation.Commands.ModifierTypeEvaluation;

public sealed class ModifierTypeEvaluationValidator : AbstractValidator<ModifierTypeEvaluationCommand>
{
    public ModifierTypeEvaluationValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.TypeEvaluationId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(100);
    }
}
