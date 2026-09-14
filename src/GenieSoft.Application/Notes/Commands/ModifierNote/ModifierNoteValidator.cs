using FluentValidation;

namespace GenieSoft.Application.Notes.Commands.ModifierNote;

public sealed class ModifierNoteValidator : AbstractValidator<ModifierNoteCommand>
{
    public ModifierNoteValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.NoteId).NotEmpty();
        RuleFor(x => x.ModifiePar).NotEmpty();
        RuleFor(x => x.NouvelleValeur).GreaterThanOrEqualTo(0).When(x => x.NouvelleValeur.HasValue);
        RuleFor(x => x.Motif).MaximumLength(500);
    }
}
