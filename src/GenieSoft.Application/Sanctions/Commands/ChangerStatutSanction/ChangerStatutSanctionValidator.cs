using FluentValidation;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.Sanctions.Commands.ChangerStatutSanction;

public sealed class ChangerStatutSanctionValidator : AbstractValidator<ChangerStatutSanctionCommand>
{
    public ChangerStatutSanctionValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.SanctionId).NotEmpty();
        RuleFor(x => x.MotifAnnulation)
            .NotEmpty()
            .When(x => x.NouveauStatut == StatutSanction.Annulee)
            .WithMessage("Le motif d'annulation est obligatoire lors de l'annulation d'une sanction.");
    }
}
