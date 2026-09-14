using FluentValidation;

namespace GenieSoft.Application.JournauxSynchronisation.Commands.TerminerSynchronisation;

public sealed class TerminerSynchronisationValidator : AbstractValidator<TerminerSynchronisationCommand>
{
    public TerminerSynchronisationValidator()
    {
        RuleFor(x => x.JournalSynchronisationId).NotEmpty();
        RuleFor(x => x.EnregistrementsPousses).GreaterThanOrEqualTo(0);
        RuleFor(x => x.EnregistrementsTires).GreaterThanOrEqualTo(0);
    }
}
