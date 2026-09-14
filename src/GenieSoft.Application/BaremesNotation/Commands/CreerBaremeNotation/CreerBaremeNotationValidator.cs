using FluentValidation;

namespace GenieSoft.Application.BaremesNotation.Commands.CreerBaremeNotation;

public sealed class CreerBaremeNotationValidator : AbstractValidator<CreerBaremeNotationCommand>
{
    public CreerBaremeNotationValidator()
    {
        RuleFor(x => x.NoteMaximale).GreaterThan(0);
        RuleFor(x => x.RegleArrondi).MaximumLength(20);
    }
}
