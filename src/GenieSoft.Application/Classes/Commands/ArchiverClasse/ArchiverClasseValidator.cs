using FluentValidation;

namespace GenieSoft.Application.Classes.Commands.ArchiverClasse;

public sealed class ArchiverClasseValidator : AbstractValidator<ArchiverClasseCommand>
{
    public ArchiverClasseValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.ClasseId).NotEmpty();
    }
}
