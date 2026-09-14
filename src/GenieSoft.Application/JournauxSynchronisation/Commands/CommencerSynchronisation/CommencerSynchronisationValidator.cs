using FluentValidation;

namespace GenieSoft.Application.JournauxSynchronisation.Commands.CommencerSynchronisation;

public sealed class CommencerSynchronisationValidator : AbstractValidator<CommencerSynchronisationCommand>
{
    public CommencerSynchronisationValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.AppareilId).NotEmpty();
    }
}
