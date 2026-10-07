using FluentValidation;

namespace GenieSoft.Application.CategoriesDepense.Commands.ArchiverCategorieDepense;

public sealed class ArchiverCategorieDepenseValidator : AbstractValidator<ArchiverCategorieDepenseCommand>
{
    public ArchiverCategorieDepenseValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.CategorieDepenseId).NotEmpty();
    }
}
