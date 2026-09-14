using FluentValidation;

namespace GenieSoft.Application.StatutsEnseignants.Commands.CreerStatutEnseignant;

public sealed class CreerStatutEnseignantValidator : AbstractValidator<CreerStatutEnseignantCommand>
{
    public CreerStatutEnseignantValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(100);
    }
}
