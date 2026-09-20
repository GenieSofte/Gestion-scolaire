using FluentValidation;

namespace GenieSoft.Application.Matieres.Commands.ModifierMatiere;

public sealed class ModifierMatiereValidator : AbstractValidator<ModifierMatiereCommand>
{
    public ModifierMatiereValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.MatiereId).NotEmpty();
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Code).MaximumLength(30);
    }
}
