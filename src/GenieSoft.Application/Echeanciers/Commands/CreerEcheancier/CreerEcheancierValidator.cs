using FluentValidation;

namespace GenieSoft.Application.Echeanciers.Commands.CreerEcheancier;

public sealed class CreerEcheancierValidator : AbstractValidator<CreerEcheancierCommand>
{
    public CreerEcheancierValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EleveId).NotEmpty();
        RuleFor(x => x.TypeFraisId).NotEmpty();
        RuleFor(x => x.PeriodeFraisId).NotEmpty();
        RuleFor(x => x.MontantTotal).GreaterThan(0);
        RuleFor(x => x.MontantReduction).GreaterThanOrEqualTo(0).LessThanOrEqualTo(x => x.MontantTotal);
        RuleFor(x => x.MotifReduction).NotEmpty().When(x => x.MontantReduction > 0);
        RuleFor(x => x.MotifReduction).MaximumLength(250);
    }
}
