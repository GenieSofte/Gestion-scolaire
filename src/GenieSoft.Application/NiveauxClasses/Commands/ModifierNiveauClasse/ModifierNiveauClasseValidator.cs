using FluentValidation;

namespace GenieSoft.Application.NiveauxClasses.Commands.ModifierNiveauClasse;

public sealed class ModifierNiveauClasseValidator : AbstractValidator<ModifierNiveauClasseCommand>
{
    public ModifierNiveauClasseValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.NiveauClasseId).NotEmpty();
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(50);
        RuleFor(x => x.TypeExamenAssocie!.Value).IsInEnum().When(x => x.TypeExamenAssocie.HasValue);
    }
}
