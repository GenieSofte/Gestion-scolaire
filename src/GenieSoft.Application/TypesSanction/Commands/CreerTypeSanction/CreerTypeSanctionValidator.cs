using FluentValidation;

namespace GenieSoft.Application.TypesSanction.Commands.CreerTypeSanction;

public sealed class CreerTypeSanctionValidator : AbstractValidator<CreerTypeSanctionCommand>
{
    public CreerTypeSanctionValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(150);
    }
}
