using FluentValidation;

namespace GenieSoft.Application.Recus.Commands.AnnulerRecu;

public sealed class AnnulerRecuValidator : AbstractValidator<AnnulerRecuCommand>
{
    public AnnulerRecuValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.RecuId).NotEmpty();
        RuleFor(x => x.MotifAnnulation).NotEmpty().WithMessage("Le motif d'annulation est obligatoire.");
    }
}
