using FluentValidation;

namespace GenieSoft.Application.ElevesTuteurs.Commands.CreerEleveTuteur;

public sealed class CreerEleveTuteurValidator : AbstractValidator<CreerEleveTuteurCommand>
{
    public CreerEleveTuteurValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EleveId).NotEmpty();
        RuleFor(x => x.TuteurId).NotEmpty();
    }
}
