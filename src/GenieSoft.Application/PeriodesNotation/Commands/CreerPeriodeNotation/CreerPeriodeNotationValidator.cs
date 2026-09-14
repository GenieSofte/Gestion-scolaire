using FluentValidation;

namespace GenieSoft.Application.PeriodesNotation.Commands.CreerPeriodeNotation;

public sealed class CreerPeriodeNotationValidator : AbstractValidator<CreerPeriodeNotationCommand>
{
    public CreerPeriodeNotationValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.AnneeScolaireId).NotEmpty();
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(50);
        RuleFor(x => x.DateFin).GreaterThan(x => x.DateDebut);
    }
}
