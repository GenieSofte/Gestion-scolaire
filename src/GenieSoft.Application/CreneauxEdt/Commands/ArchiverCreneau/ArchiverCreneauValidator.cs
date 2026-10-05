using FluentValidation;

namespace GenieSoft.Application.CreneauxEdt.Commands.ArchiverCreneau;

public sealed class ArchiverCreneauValidator : AbstractValidator<ArchiverCreneauCommand>
{
    public ArchiverCreneauValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.CreneauId).NotEmpty();
    }
}
