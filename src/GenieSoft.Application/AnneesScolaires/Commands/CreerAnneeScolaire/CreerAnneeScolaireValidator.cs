using FluentValidation;

namespace GenieSoft.Application.AnneesScolaires.Commands.CreerAnneeScolaire;

public sealed class CreerAnneeScolaireValidator : AbstractValidator<CreerAnneeScolaireCommand>
{
    public CreerAnneeScolaireValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.Libelle).NotEmpty().MaximumLength(50);
        RuleFor(x => x.DateFin).GreaterThan(x => x.DateDebut);
    }
}
