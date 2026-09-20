using FluentValidation;

namespace GenieSoft.Application.Presences.Commands.ModifierPresence;

public sealed class ModifierPresenceValidator : AbstractValidator<ModifierPresenceCommand>
{
    public ModifierPresenceValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.PresenceId).NotEmpty();
    }
}
