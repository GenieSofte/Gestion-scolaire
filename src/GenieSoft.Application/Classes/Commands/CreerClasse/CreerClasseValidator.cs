using FluentValidation;

namespace GenieSoft.Application.Classes.Commands.CreerClasse;

public sealed class CreerClasseValidator : AbstractValidator<CreerClasseCommand>
{
    public CreerClasseValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.NiveauClasseId).NotEmpty();
        RuleFor(x => x.AnneeScolaireId).NotEmpty();
        RuleFor(x => x.Cycle).IsInEnum();
        RuleFor(x => x.TypeEnseignement).IsInEnum();
        RuleFor(x => x.Capacite).GreaterThan(0).When(x => x.Capacite.HasValue);
        RuleFor(x => x.Salle).MaximumLength(100);
    }
}
