using FluentValidation;

namespace GenieSoft.Application.Echeanciers.Commands.ModifierEcheancier;

public sealed class ModifierEcheancierValidator : AbstractValidator<ModifierEcheancierCommand>
{
    public ModifierEcheancierValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EcheancierId).NotEmpty();
        RuleFor(x => x.MontantTotal).GreaterThan(0);
        RuleFor(x => x.MontantReduction).GreaterThanOrEqualTo(0).LessThanOrEqualTo(x => x.MontantTotal);
        RuleFor(x => x.MotifReduction).NotEmpty().When(x => x.MontantReduction > 0);
        RuleFor(x => x.MotifReduction).MaximumLength(250);
    }
}
