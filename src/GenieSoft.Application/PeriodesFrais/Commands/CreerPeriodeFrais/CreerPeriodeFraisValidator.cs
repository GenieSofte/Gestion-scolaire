using FluentValidation;

namespace GenieSoft.Application.PeriodesFrais.Commands.CreerPeriodeFrais;

public sealed class CreerPeriodeFraisValidator : AbstractValidator<CreerPeriodeFraisCommand>
{
    public CreerPeriodeFraisValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(150);
    }
}
