using FluentValidation;

namespace GenieSoft.Application.JournauxSynchronisation.Commands.EchouerSynchronisation;

public sealed class EchouerSynchronisationValidator : AbstractValidator<EchouerSynchronisationCommand>
{
    public EchouerSynchronisationValidator()
    {
        RuleFor(x => x.JournalSynchronisationId).NotEmpty();
    }
}
