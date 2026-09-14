using FluentValidation;

namespace GenieSoft.Application.JournauxConflit.Commands.ChangerStatutJournalConflit;

public sealed class ChangerStatutJournalConflitValidator : AbstractValidator<ChangerStatutJournalConflitCommand>
{
    public ChangerStatutJournalConflitValidator()
    {
        RuleFor(x => x.ConflitId).NotEmpty();
    }
}
