using FluentValidation;

namespace GenieSoft.Application.AnneesScolaires.Commands.ArchiverAnneeScolaire;

public sealed class ArchiverAnneeScolaireValidator : AbstractValidator<ArchiverAnneeScolaireCommand>
{
    public ArchiverAnneeScolaireValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.AnneeScolaireId).NotEmpty();
    }
}
