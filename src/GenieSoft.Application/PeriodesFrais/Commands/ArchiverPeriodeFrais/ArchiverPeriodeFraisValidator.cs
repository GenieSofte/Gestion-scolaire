using FluentValidation;

namespace GenieSoft.Application.PeriodesFrais.Commands.ArchiverPeriodeFrais;

public sealed class ArchiverPeriodeFraisValidator : AbstractValidator<ArchiverPeriodeFraisCommand>
{
    public ArchiverPeriodeFraisValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.PeriodeFraisId).NotEmpty();
    }
}
