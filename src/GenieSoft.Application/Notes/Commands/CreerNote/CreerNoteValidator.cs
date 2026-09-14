using FluentValidation;

namespace GenieSoft.Application.Notes.Commands.CreerNote;

public sealed class CreerNoteValidator : AbstractValidator<CreerNoteCommand>
{
    public CreerNoteValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EvaluationId).NotEmpty();
        RuleFor(x => x.EleveId).NotEmpty();
        RuleFor(x => x.CreePar).NotEmpty();
        RuleFor(x => x.Valeur).GreaterThanOrEqualTo(0).When(x => x.Valeur.HasValue);
    }
}
