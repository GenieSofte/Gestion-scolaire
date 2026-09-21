using FluentValidation;

namespace GenieSoft.Application.GrillesTarifaires.Commands.ModifierGrilleTarifaire;

public sealed class ModifierGrilleTarifaireValidator : AbstractValidator<ModifierGrilleTarifaireCommand>
{
    public ModifierGrilleTarifaireValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.GrilleTarifaireId).NotEmpty();
        RuleFor(x => x.Montant).GreaterThan(0);
    }
}
