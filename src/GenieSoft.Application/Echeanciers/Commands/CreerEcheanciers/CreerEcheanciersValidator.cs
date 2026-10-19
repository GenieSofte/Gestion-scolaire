using FluentValidation;

namespace GenieSoft.Application.Echeanciers.Commands.CreerEcheanciers;

public sealed class CreerEcheanciersValidator : AbstractValidator<CreerEcheanciersCommand>
{
    public CreerEcheanciersValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EleveId).NotEmpty();
        RuleFor(x => x.TypeFraisId).NotEmpty();
        RuleFor(x => x.MontantTotal).GreaterThan(0);
        RuleFor(x => x.MontantReduction).GreaterThanOrEqualTo(0).LessThanOrEqualTo(x => x.MontantTotal);
        RuleFor(x => x.MotifReduction).NotEmpty().When(x => x.MontantReduction > 0);
        RuleFor(x => x.MotifReduction).MaximumLength(250);
        RuleFor(x => x.Periodes).NotEmpty().WithMessage("Sélectionnez au moins une période.");
        RuleForEach(x => x.Periodes).ChildRules(periode => periode.RuleFor(p => p.PeriodeFraisId).NotEmpty());
    }
}
