using FluentValidation;

namespace GenieSoft.Application.Matieres.Commands.ReactiverMatiere;

public sealed class ReactiverMatiereValidator : AbstractValidator<ReactiverMatiereCommand>
{
    public ReactiverMatiereValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.MatiereId).NotEmpty();
    }
}
