using FluentValidation;

namespace GenieSoft.Application.Paiements.Commands.CreerPaiements;

public sealed class CreerPaiementsValidator : AbstractValidator<CreerPaiementsCommand>
{
    public CreerPaiementsValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EleveId).NotEmpty();
        RuleFor(x => x.ModePaiementId).NotEmpty();
        RuleFor(x => x.Lignes).NotEmpty().WithMessage("Sélectionnez au moins un échéancier.");
        RuleForEach(x => x.Lignes).ChildRules(ligne =>
        {
            ligne.RuleFor(l => l.EcheancierId).NotEmpty();
            ligne.RuleFor(l => l.Montant).GreaterThan(0);
            ligne.RuleFor(l => l.NumeroRecu).NotEmpty().MaximumLength(50);
        });
    }
}
