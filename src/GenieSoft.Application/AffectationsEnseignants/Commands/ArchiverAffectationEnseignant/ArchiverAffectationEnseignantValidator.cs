using FluentValidation;

namespace GenieSoft.Application.AffectationsEnseignants.Commands.ArchiverAffectationEnseignant;

public sealed class ArchiverAffectationEnseignantValidator : AbstractValidator<ArchiverAffectationEnseignantCommand>
{
    public ArchiverAffectationEnseignantValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.AffectationEnseignantId).NotEmpty();
    }
}
