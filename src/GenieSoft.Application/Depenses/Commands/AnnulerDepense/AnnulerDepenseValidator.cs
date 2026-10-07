using FluentValidation;

namespace GenieSoft.Application.Depenses.Commands.AnnulerDepense;

public sealed class AnnulerDepenseValidator : AbstractValidator<AnnulerDepenseCommand>
{
    public AnnulerDepenseValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.DepenseId).NotEmpty();
        RuleFor(x => x.MotifAnnulation).NotEmpty().WithMessage("Le motif d'annulation est obligatoire.").MaximumLength(250);
    }
}
