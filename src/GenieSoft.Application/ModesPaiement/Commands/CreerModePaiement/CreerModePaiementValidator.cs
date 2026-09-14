using FluentValidation;

namespace GenieSoft.Application.ModesPaiement.Commands.CreerModePaiement;

public sealed class CreerModePaiementValidator : AbstractValidator<CreerModePaiementCommand>
{
    public CreerModePaiementValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(150);
    }
}
