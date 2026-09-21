using FluentValidation;

namespace GenieSoft.Application.Filieres.Commands.ModifierFiliere;

public sealed class ModifierFiliereValidator : AbstractValidator<ModifierFiliereCommand>
{
    public ModifierFiliereValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.FiliereId).NotEmpty();
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
    }
}
