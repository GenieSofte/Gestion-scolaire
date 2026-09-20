using FluentValidation;

namespace GenieSoft.Application.Notes.Commands.EnregistrerNotesLot;

public sealed class EnregistrerNotesLotValidator : AbstractValidator<EnregistrerNotesLotCommand>
{
    public EnregistrerNotesLotValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EnregistrePar).NotEmpty();
        RuleFor(x => x.Notes).NotEmpty();
        RuleForEach(x => x.Notes).ChildRules(note =>
        {
            note.RuleFor(n => n.EvaluationId).NotEmpty();
            note.RuleFor(n => n.EleveId).NotEmpty();
            note.RuleFor(n => n.Valeur).GreaterThanOrEqualTo(0m).When(n => n.Valeur.HasValue);
        });
    }
}
