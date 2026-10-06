using FluentValidation;

namespace GenieSoft.Application.NiveauxClasses.Commands.CreerNiveauClasse;

public sealed class CreerNiveauClasseValidator : AbstractValidator<CreerNiveauClasseCommand>
{
    public CreerNiveauClasseValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Cycle).IsInEnum();
        RuleFor(x => x.TypeExamenAssocie!.Value).IsInEnum().When(x => x.TypeExamenAssocie.HasValue);
    }
}
