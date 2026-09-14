using FluentValidation;

namespace GenieSoft.Application.CreneauxEdt.Commands.CreerCreneau;

public sealed class CreerCreneauValidator : AbstractValidator<CreerCreneauCommand>
{
    public CreerCreneauValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.ClasseId).NotEmpty();
        RuleFor(x => x.MatiereId).NotEmpty();
        RuleFor(x => x.EnseignantId).NotEmpty();
        RuleFor(x => x.AnneeScolaireId).NotEmpty();
        RuleFor(x => x.JourSemaine).InclusiveBetween(1, 7);
        RuleFor(x => x.HeureFin).GreaterThan(x => x.HeureDebut);
        RuleFor(x => x.Salle).MaximumLength(100);
    }
}
