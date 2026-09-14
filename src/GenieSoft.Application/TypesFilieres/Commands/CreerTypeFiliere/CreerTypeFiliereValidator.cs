using FluentValidation;

namespace GenieSoft.Application.TypesFilieres.Commands.CreerTypeFiliere;

public sealed class CreerTypeFiliereValidator : AbstractValidator<CreerTypeFiliereCommand>
{
    public CreerTypeFiliereValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
    }
}
