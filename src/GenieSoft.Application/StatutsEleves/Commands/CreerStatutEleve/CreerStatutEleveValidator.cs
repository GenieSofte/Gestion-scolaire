using FluentValidation;

namespace GenieSoft.Application.StatutsEleves.Commands.CreerStatutEleve;

public sealed class CreerStatutEleveValidator : AbstractValidator<CreerStatutEleveCommand>
{
    public CreerStatutEleveValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(100);
    }
}
