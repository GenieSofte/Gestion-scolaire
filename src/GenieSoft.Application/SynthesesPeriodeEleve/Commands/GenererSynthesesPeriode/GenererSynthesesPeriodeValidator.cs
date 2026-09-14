using FluentValidation;

namespace GenieSoft.Application.SynthesesPeriodeEleve.Commands.GenererSynthesesPeriode;

public sealed class GenererSynthesesPeriodeValidator : AbstractValidator<GenererSynthesesPeriodeCommand>
{
    public GenererSynthesesPeriodeValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.ClasseId).NotEmpty();
        RuleFor(x => x.PeriodeId).NotEmpty();
    }
}
