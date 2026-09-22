using FluentValidation;

namespace GenieSoft.Application.Eleves.Commands.ModifierEleve;

public sealed class ModifierEleveValidator : AbstractValidator<ModifierEleveCommand>
{
    public ModifierEleveValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EleveId).NotEmpty();
        RuleFor(x => x.Prenom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Sexe).MaximumLength(10);
    }
}
