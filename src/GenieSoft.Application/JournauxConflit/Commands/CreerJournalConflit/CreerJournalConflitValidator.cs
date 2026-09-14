using FluentValidation;

namespace GenieSoft.Application.JournauxConflit.Commands.CreerJournalConflit;

public sealed class CreerJournalConflitValidator : AbstractValidator<CreerJournalConflitCommand>
{
    public CreerJournalConflitValidator()
    {
        RuleFor(x => x.NomTable).NotEmpty().MaximumLength(100);
        RuleFor(x => x.EnregistrementId).NotEmpty();
    }
}
