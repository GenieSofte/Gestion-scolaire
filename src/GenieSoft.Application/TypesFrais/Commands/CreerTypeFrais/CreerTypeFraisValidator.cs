using FluentValidation;

namespace GenieSoft.Application.TypesFrais.Commands.CreerTypeFrais;

public sealed class CreerTypeFraisValidator : AbstractValidator<CreerTypeFraisCommand>
{
    public CreerTypeFraisValidator()
    {
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Code).MaximumLength(50);
        RuleFor(x => x.MontantDefaut).GreaterThan(0).When(x => x.MontantDefaut.HasValue);
    }
}
