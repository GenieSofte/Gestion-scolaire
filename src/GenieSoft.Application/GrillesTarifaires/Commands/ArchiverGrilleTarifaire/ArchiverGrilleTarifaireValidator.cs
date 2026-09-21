using FluentValidation;

namespace GenieSoft.Application.GrillesTarifaires.Commands.ArchiverGrilleTarifaire;

public sealed class ArchiverGrilleTarifaireValidator : AbstractValidator<ArchiverGrilleTarifaireCommand>
{
    public ArchiverGrilleTarifaireValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.GrilleTarifaireId).NotEmpty();
    }
}
