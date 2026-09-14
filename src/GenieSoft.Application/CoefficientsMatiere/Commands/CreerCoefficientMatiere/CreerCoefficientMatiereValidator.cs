using FluentValidation;

namespace GenieSoft.Application.CoefficientsMatiere.Commands.CreerCoefficientMatiere;

public sealed class CreerCoefficientMatiereValidator : AbstractValidator<CreerCoefficientMatiereCommand>
{
    public CreerCoefficientMatiereValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.MatiereId).NotEmpty();
        RuleFor(x => x.NiveauClasseId).NotEmpty();
        RuleFor(x => x.AnneeScolaireId).NotEmpty();
        RuleFor(x => x.Coefficient).GreaterThan(0);
    }
}
