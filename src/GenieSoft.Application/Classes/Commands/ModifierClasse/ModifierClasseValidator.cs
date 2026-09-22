using FluentValidation;

namespace GenieSoft.Application.Classes.Commands.ModifierClasse;

public sealed class ModifierClasseValidator : AbstractValidator<ModifierClasseCommand>
{
    public ModifierClasseValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.ClasseId).NotEmpty();
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Cycle).IsInEnum();
        RuleFor(x => x.Capacite).GreaterThan(0).When(x => x.Capacite.HasValue);
        RuleFor(x => x.Salle).MaximumLength(100);
    }
}
