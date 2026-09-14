using FluentValidation;

namespace GenieSoft.Application.MotifsAbsence.Commands.CreerMotifAbsence;

public sealed class CreerMotifAbsenceValidator : AbstractValidator<CreerMotifAbsenceCommand>
{
    public CreerMotifAbsenceValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(150);
    }
}
