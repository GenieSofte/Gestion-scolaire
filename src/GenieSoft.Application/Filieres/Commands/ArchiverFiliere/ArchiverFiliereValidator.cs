using FluentValidation;

namespace GenieSoft.Application.Filieres.Commands.ArchiverFiliere;

public sealed class ArchiverFiliereValidator : AbstractValidator<ArchiverFiliereCommand>
{
    public ArchiverFiliereValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.FiliereId).NotEmpty();
    }
}
