using FluentValidation;

namespace GenieSoft.Application.Enseignants.Commands.ChangerStatutActifEnseignant;

public sealed class ChangerStatutActifEnseignantValidator : AbstractValidator<ChangerStatutActifEnseignantCommand>
{
    public ChangerStatutActifEnseignantValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EnseignantId).NotEmpty();
    }
}
