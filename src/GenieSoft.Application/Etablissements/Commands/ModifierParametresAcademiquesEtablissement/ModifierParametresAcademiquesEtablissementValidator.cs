using FluentValidation;

namespace GenieSoft.Application.Etablissements.Commands.ModifierParametresAcademiquesEtablissement;

public sealed class ModifierParametresAcademiquesEtablissementValidator : AbstractValidator<ModifierParametresAcademiquesEtablissementCommand>
{
    public ModifierParametresAcademiquesEtablissementValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.SeuilMoyennePassage).InclusiveBetween(0m, 20m);
        RuleFor(x => x.DelaiJustificationAbsenceJours).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CapaciteMaxClasse).GreaterThan(0);
        RuleFor(x => x.NoteConduiteParDefaut).InclusiveBetween(0m, 20m).When(x => x.NoteConduiteParDefaut.HasValue);
        RuleFor(x => x.CoefficientConduite).GreaterThan(0m).LessThanOrEqualTo(20m).When(x => x.CoefficientConduite.HasValue);
    }
}
