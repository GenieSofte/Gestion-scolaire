using FluentValidation;

namespace GenieSoft.Application.CategoriesDepense.Commands.CreerCategorieDepense;

public sealed class CreerCategorieDepenseValidator : AbstractValidator<CreerCategorieDepenseCommand>
{
    public CreerCategorieDepenseValidator()
    {
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(150);
    }
}
