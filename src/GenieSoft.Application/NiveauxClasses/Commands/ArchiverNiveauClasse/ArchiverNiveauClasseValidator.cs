using FluentValidation;

namespace GenieSoft.Application.NiveauxClasses.Commands.ArchiverNiveauClasse;

public sealed class ArchiverNiveauClasseValidator : AbstractValidator<ArchiverNiveauClasseCommand>
{
    public ArchiverNiveauClasseValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.NiveauClasseId).NotEmpty();
    }
}
