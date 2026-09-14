using FluentValidation;

namespace GenieSoft.Application.CreneauxEdt.Commands.ModifierCreneau;

public sealed class ModifierCreneauValidator : AbstractValidator<ModifierCreneauCommand>
{
    public ModifierCreneauValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.CreneauId).NotEmpty();
        RuleFor(x => x.MatiereId).NotEmpty();
        RuleFor(x => x.EnseignantId).NotEmpty();
        RuleFor(x => x.JourSemaine).InclusiveBetween(1, 7);
        RuleFor(x => x.HeureFin).GreaterThan(x => x.HeureDebut);
        RuleFor(x => x.Salle).MaximumLength(100);
    }
}
