using FluentValidation;

namespace GenieSoft.Application.EtablissementCycles.Commands.ActiverCycle;

public sealed class ActiverCycleValidator : AbstractValidator<ActiverCycleCommand>
{
    public ActiverCycleValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.Cycle).IsInEnum();
    }
}
