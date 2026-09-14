using FluentValidation;

namespace GenieSoft.Application.Matieres.Commands.CreerMatiere;

public sealed class CreerMatiereValidator : AbstractValidator<CreerMatiereCommand>
{
    public CreerMatiereValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Code).MaximumLength(30);
    }
}
