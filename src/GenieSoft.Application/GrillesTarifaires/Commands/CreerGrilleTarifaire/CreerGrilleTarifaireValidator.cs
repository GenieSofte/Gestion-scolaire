using FluentValidation;

namespace GenieSoft.Application.GrillesTarifaires.Commands.CreerGrilleTarifaire;

public sealed class CreerGrilleTarifaireValidator : AbstractValidator<CreerGrilleTarifaireCommand>
{
    public CreerGrilleTarifaireValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.TypeFraisId).NotEmpty();
        RuleFor(x => x.PeriodeFraisId).NotEmpty();
        RuleFor(x => x.Secteur).IsInEnum();
        RuleFor(x => x.TypeEnseignement).IsInEnum();
        RuleFor(x => x.Montant).GreaterThan(0);
        RuleFor(x => x.NiveauClasseId).NotEqual(Guid.Empty).When(x => x.NiveauClasseId.HasValue);
    }
}
