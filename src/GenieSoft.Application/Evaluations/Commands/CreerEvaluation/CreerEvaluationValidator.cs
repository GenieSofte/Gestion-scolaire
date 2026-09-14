using FluentValidation;

namespace GenieSoft.Application.Evaluations.Commands.CreerEvaluation;

public sealed class CreerEvaluationValidator : AbstractValidator<CreerEvaluationCommand>
{
    public CreerEvaluationValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.PeriodeId).NotEmpty();
        RuleFor(x => x.ClasseId).NotEmpty();
        RuleFor(x => x.MatiereId).NotEmpty();
        RuleFor(x => x.EnseignantId).NotEmpty();
        RuleFor(x => x.TypeEvaluationId).NotEmpty();
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(150);
        RuleFor(x => x.NoteMaximale).GreaterThan(0).When(x => x.NoteMaximale.HasValue);
        RuleFor(x => x.Coefficient).GreaterThan(0).When(x => x.Coefficient.HasValue);
    }
}
