using FluentValidation;

namespace GenieSoft.Application.Presences.Commands.CreerPresence;

public sealed class CreerPresenceValidator : AbstractValidator<CreerPresenceCommand>
{
    public CreerPresenceValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EleveId).NotEmpty();
        RuleFor(x => x.ClasseId).NotEmpty();
    }
}
