using FluentValidation;
using GenieSoft.Application.ReferentielPays.Common;

namespace GenieSoft.Application.ReferentielPays.Commands.ModifierPays;

public sealed class ModifierPaysValidator : AbstractValidator<ModifierPaysCommand>
{
    public ModifierPaysValidator()
    {
        RuleFor(x => x.Code)
            .Must(c => CodePays.EstValide(c))
            .WithMessage("Le code du pays doit être son code ISO : deux ou trois lettres (ex. NE, ML).");
        RuleFor(x => x.Fiche).NotNull().WithMessage("La fiche du pays est obligatoire.").SetValidator(new FichePaysValidator());
    }
}
