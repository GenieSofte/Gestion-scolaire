using FluentValidation;

namespace GenieSoft.Application.Paiements.Commands.CreerPaiement;

public sealed class CreerPaiementValidator : AbstractValidator<CreerPaiementCommand>
{
    public CreerPaiementValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EleveId).NotEmpty();
        RuleFor(x => x.EcheancierId).NotEmpty();
        RuleFor(x => x.Montant).GreaterThan(0);
        RuleFor(x => x.ModePaiementId).NotEmpty();
        RuleFor(x => x.NumeroRecu).NotEmpty().MaximumLength(50);
    }
}
