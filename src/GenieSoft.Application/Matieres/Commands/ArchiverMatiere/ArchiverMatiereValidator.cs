using FluentValidation;

namespace GenieSoft.Application.Matieres.Commands.ArchiverMatiere;

public sealed class ArchiverMatiereValidator : AbstractValidator<ArchiverMatiereCommand>
{
    public ArchiverMatiereValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.MatiereId).NotEmpty();
    }
}
