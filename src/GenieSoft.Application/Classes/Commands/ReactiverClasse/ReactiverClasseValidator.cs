using FluentValidation;

namespace GenieSoft.Application.Classes.Commands.ReactiverClasse;

public sealed class ReactiverClasseValidator : AbstractValidator<ReactiverClasseCommand>
{
    public ReactiverClasseValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.ClasseId).NotEmpty();
    }
}
