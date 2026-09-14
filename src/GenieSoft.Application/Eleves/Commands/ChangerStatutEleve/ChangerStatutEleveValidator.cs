using FluentValidation;

namespace GenieSoft.Application.Eleves.Commands.ChangerStatutEleve;

public sealed class ChangerStatutEleveValidator : AbstractValidator<ChangerStatutEleveCommand>
{
    public ChangerStatutEleveValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EleveId).NotEmpty();
        RuleFor(x => x.NouveauStatutId).NotEmpty();
        RuleFor(x => x.ChangePar).NotEmpty();
    }
}
