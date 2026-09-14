using FluentValidation;

namespace GenieSoft.Application.AffectationsEnseignants.Commands.CreerAffectationEnseignant;

public sealed class CreerAffectationEnseignantValidator : AbstractValidator<CreerAffectationEnseignantCommand>
{
    public CreerAffectationEnseignantValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.EnseignantId).NotEmpty();
        RuleFor(x => x.ClasseId).NotEmpty();
        RuleFor(x => x.MatiereId).NotEmpty();
        RuleFor(x => x.AnneeScolaireId).NotEmpty();
        RuleFor(x => x.Coefficient).InclusiveBetween(0, 999.99m).When(x => x.Coefficient.HasValue);
        RuleFor(x => x.HeuresParSemaine).InclusiveBetween(0, 999.99m).When(x => x.HeuresParSemaine.HasValue);
    }
}
