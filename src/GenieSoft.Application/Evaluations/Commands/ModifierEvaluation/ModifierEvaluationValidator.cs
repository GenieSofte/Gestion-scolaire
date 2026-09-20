using FluentValidation;

namespace GenieSoft.Application.Evaluations.Commands.ModifierEvaluation;

public sealed class ModifierEvaluationValidator : AbstractValidator<ModifierEvaluationCommand>
{
    public ModifierEvaluationValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EvaluationId).NotEmpty();
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(150);
        RuleFor(x => x.NoteMaximale).GreaterThan(0m).When(x => x.NoteMaximale.HasValue);
        RuleFor(x => x.Coefficient).GreaterThan(0m).When(x => x.Coefficient.HasValue);
    }
}
