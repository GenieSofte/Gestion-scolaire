using FluentValidation;

namespace GenieSoft.Application.PeriodesNotation.Commands.ArchiverPeriodeNotation;

public sealed class ArchiverPeriodeNotationValidator : AbstractValidator<ArchiverPeriodeNotationCommand>
{
    public ArchiverPeriodeNotationValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.PeriodeNotationId).NotEmpty();
    }
}
