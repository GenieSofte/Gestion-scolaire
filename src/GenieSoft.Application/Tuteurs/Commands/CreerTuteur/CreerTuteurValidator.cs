using FluentValidation;

namespace GenieSoft.Application.Tuteurs.Commands.CreerTuteur;

public sealed class CreerTuteurValidator : AbstractValidator<CreerTuteurCommand>
{
    public CreerTuteurValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.Prenom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.TelephonePrincipal).NotEmpty().MaximumLength(20);
        RuleFor(x => x.LienParente).MaximumLength(50);
        RuleFor(x => x.TelephoneSecondaire).MaximumLength(20);
    }
}
