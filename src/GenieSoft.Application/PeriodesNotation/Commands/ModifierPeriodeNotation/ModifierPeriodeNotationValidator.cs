using FluentValidation;

namespace GenieSoft.Application.PeriodesNotation.Commands.ModifierPeriodeNotation;

public sealed class ModifierPeriodeNotationValidator : AbstractValidator<ModifierPeriodeNotationCommand>
{
    public ModifierPeriodeNotationValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.PeriodeNotationId).NotEmpty();
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(50);
        RuleFor(x => x.DateFin).GreaterThan(x => x.DateDebut);
    }
}
